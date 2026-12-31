#:package Microsoft.CodeAnalysis.CSharp@5.13.0
#:property PublishAot=false

// discover: write one shared file manifest with affected public API symbols.
// merge:    check coverage across each role's internal batches and collapse exact duplicates.
// The target repository never needs to restore or build.

using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

return new ReviewApplication(args).Run();

sealed class ReviewApplication(string[] args)
{
    static readonly string[] terminalStatuses = ["findings", "none", "not-applicable"];
    static readonly string[] immutableBaseFiles = ["manifest.json", "api-index.txt", "assignments.json", "brief.md", "result-template.json"];
    readonly string[] roles = ["naming", "types", "members", "extensibility", "exceptions", "usage", "patterns"];
    readonly JsonSerializerOptions json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public int Run()
    {
        try { return Execute(); }
        catch (Exception e) when (IsCommandError(e))
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }

    static bool IsCommandError(Exception e) =>
        e is ArgumentException or InvalidOperationException or IOException or JsonException;

    int Execute()
    {
        return args.FirstOrDefault() switch
        {
            "discover" => Discover(),
            "merge" => Merge(),
            "checkpoint" => Checkpoint(),
            _ => throw new ArgumentException(
                "usage: discover --base <ref> --brief <file> [--repo <dir>] [--head <ref>] [--path <dir>]... [--define <symbol>]...\n" +
                "       merge --run <run-folder> [--repo <dir>]\n" +
                "       checkpoint --run <run-folder> --role <role> --input <file>")
        };
    }

    string[] Options(string name) =>
        args.Index().Where(a => a.Item == name && a.Index + 1 < args.Length).Select(a => args[a.Index + 1]).ToArray();

    string Required(string name) => Options(name).LastOrDefault() ?? throw new ArgumentException($"{name} is required");

    static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    static string FileDigest(string file) => Digest(File.ReadAllBytes(file));
    string RunDir() => Path.GetFullPath(Required("--run"), Options("--repo").LastOrDefault() is { } repo ? Path.GetFullPath(repo) : Environment.CurrentDirectory);
    static string Text(JsonNode? node)
    {
        if (node is not JsonValue) return "";
        var value = (JsonValue)node;
        return value.TryGetValue(out string? text) ? text.Trim() : "";
    }

    static JsonNode[] Items(JsonNode? node)
    {
        if (node is not JsonArray) return [];
        return ((JsonArray)node).OfType<JsonNode>().ToArray();
    }

    static string Git(string directory, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : throw new InvalidOperationException($"git {string.Join(' ', arguments)}: {error.Result}");
    }

    static string SourceDigest(string root, string[] paths)
    {
        var listed = Git(root, ["ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", .. paths])
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !p.StartsWith(".api-review/", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Add(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            hash.AppendData(BitConverter.GetBytes(bytes.Length));
            hash.AppendData(bytes);
        }
        Add(Git(root, "rev-parse", "HEAD").Trim());
        Add(Git(root, ["diff", "--cached", "--binary", "HEAD", "--", .. paths]));
        foreach (var path in listed)
        {
            Add(path);
            var full = Path.Combine(root, path);
            Add(File.Exists(full) ? FileDigest(full) : "<deleted>");
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    static JsonObject ReadSeal(string run) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(run, "seal.json"))) as JsonObject
            ?? throw new JsonException("Invalid seal.json");

    List<string> CheckSeal(string run, JsonObject seal)
    {
        var root = Text(seal["root"]);
        if (root.Length == 0 || !Directory.Exists(root)) return ["source repository is unavailable"];
        var errors = ValidateSealStructure(seal);
        if (errors.Count > 0) return errors;
        errors.AddRange(CheckImmutableFiles(run, (JsonObject)seal["files"]!));
        if (Text(seal["head"]) == "working-tree") errors.AddRange(CheckSourceSnapshot(root, seal));
        return errors;
    }

    List<string> ValidateSealStructure(JsonObject seal)
    {
        if (!HasValidSealShape(seal))
            return ["invalid run seal"];
        if (!HasRequiredImmutableFiles((JsonObject)seal["files"]!))
            return ["invalid run seal: immutable file list differs"];
        if (!ValidSealPaths((JsonArray)seal["paths"]!))
            return ["invalid run seal: paths must be strings"];
        return [];
    }

    static bool HasValidSealShape(JsonObject seal) =>
        seal["files"] is JsonObject && seal["paths"] is JsonArray;

    bool HasRequiredImmutableFiles(JsonObject files)
    {
        var required = immutableBaseFiles
            .Concat(roles.Select(r => $"checklists/{r}.md")).ToHashSet(StringComparer.Ordinal);
        return required.SetEquals(files.Select(e => e.Key));
    }

    static bool ValidSealPaths(JsonArray paths) =>
        Items(paths).Length == paths.Count && Items(paths).All(p => Text(p).Length != 0);

    static List<string> CheckImmutableFiles(string run, JsonObject sealedFiles)
    {
        var errors = new List<string>();
        foreach (var entry in sealedFiles)
        {
            var path = Path.GetFullPath(entry.Key, run);
            if (!path.StartsWith(run + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || !File.Exists(path) || FileDigest(path) != Text(entry.Value))
                errors.Add("immutable run file changed or missing: " + entry.Key);
        }
        return errors;
    }

    static List<string> CheckSourceSnapshot(string root, JsonObject seal)
    {
        try
        {
            return SourceDigest(root, []) == Text(seal["source"])
                ? [] : ["source snapshot changed since discovery"];
        }
        catch (InvalidOperationException e)
        {
            return ["cannot verify source snapshot: " + e.Message];
        }
    }

    int Discover()
    {
        var repo = Path.GetFullPath(Options("--repo").LastOrDefault() ?? Environment.CurrentDirectory);

        var head = Options("--head").LastOrDefault();

        var root = Git(repo, "rev-parse", "--show-toplevel").Trim();
        var baseSha = Git(root, "merge-base", Required("--base"), head ?? "HEAD").Trim();
        var headSha = ResolveHead(root, head);
        var paths = Options("--path");
        var source = headSha is null ? SourceDigest(root, []) : "";
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: Options("--define"));
        var snapshot = new DiscoverySnapshot(root, baseSha, headSha, paths, parseOptions);
        var headFiles = snapshot.HeadFiles();
        var before = Extract.Api(snapshot.BaseFiles());
        var after = Extract.Api(headFiles);

        var symbols = new SortedDictionary<string, Symbol>(StringComparer.Ordinal);
        var helpers = new Queue<(Decl Decl, string Via)>();
        var mappedFiles = new HashSet<string>();
        CollectChanges(before, after, symbols, helpers, mappedFiles);
        if (helpers.Count > 0)
            TraceHelpers(new CallGraph(headFiles.Select(f => f.Root), after, parseOptions), helpers, symbols, mappedFiles);
        SetOverloads(after, symbols);

        var files = snapshot.Changed.Concat(symbols.Values.Select(s => s.File))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var unmapped = snapshot.UnmappedFiles(mappedFiles);
        var discovery = new DiscoveryOutput(root, baseSha, headSha, paths, source, files, unmapped, snapshot.Changed, after, symbols);
        var finalDir = PublishDiscovery(discovery);
        Console.WriteLine($"files={files.Length} symbols={symbols.Count} reviewers={roles.Length} unmapped={unmapped.Length} out={finalDir}");
        return 0;
    }

    static string? ResolveHead(string root, string? head) =>
        head is null ? null : Git(root, "rev-parse", "--verify", head + "^{commit}").Trim();

    sealed class DiscoverySnapshot
    {
        readonly string root;
        readonly string[] pathspec;
        readonly CSharpParseOptions options;
        readonly Dictionary<string, string> baseBlobs;
        readonly Dictionary<string, string>? headBlobs;
        readonly string[] headPaths;
        readonly Dictionary<string, string> contents;
        readonly Dictionary<string, SyntaxNode> trees = [];

        public HashSet<string> Changed { get; }

        public DiscoverySnapshot(string root, string baseSha, string? headSha,
            string[] paths, CSharpParseOptions options)
        {
            this.root = root;
            this.options = options;
            pathspec = ["--", .. paths];
            Changed = ChangedPaths(baseSha, headSha);
            baseBlobs = Blobs(baseSha);
            headBlobs = headSha is null ? null : Blobs(headSha);
            headPaths = HeadPaths();
            contents = BlobContents(root, SourceBlobIds());
        }

        static bool IsSource(string path) => path.EndsWith(".cs", StringComparison.CurrentCulture) && !path.EndsWith(".g.cs", StringComparison.CurrentCulture);
        static string[] Split(string text) => text.Split('\0', StringSplitOptions.RemoveEmptyEntries);

        Dictionary<string, string> Blobs(string commit) =>
            Split(Git(root, ["ls-tree", "-r", "-z", commit, .. pathspec]))
                .Select(line => (Meta: line.Split('\t')[0].Split(' '), Path: line[(line.IndexOf('\t', StringComparison.Ordinal) + 1)..]))
                .Where(x => x.Meta[1] == "blob")
                .ToDictionary(x => x.Path, x => x.Meta[2]);

        HashSet<string> ChangedPaths(string baseSha, string? headSha)
        {
            var changed = Split(Git(root, ["diff", "--name-only", "--no-renames", "-z", baseSha, .. headSha is null ? Array.Empty<string>() : [headSha], .. pathspec])).ToHashSet();
            if (headSha is null)
                changed.UnionWith(Split(Git(root, ["ls-files", "--others", "--exclude-standard", "-z", .. pathspec])));
            changed.RemoveWhere(p => p.StartsWith(".api-review/", StringComparison.CurrentCulture));
            return changed;
        }

        string[] HeadPaths() => headBlobs?.Keys.ToArray()
            ?? Split(Git(root, ["ls-files", "--cached", "--others", "--exclude-standard", "-z", .. pathspec]))
                .Distinct().Where(p => File.Exists(Path.Combine(root, p))).ToArray();

        string[] SourceBlobIds() =>
            baseBlobs.Where(b => IsSource(b.Key)).Select(b => b.Value)
                .Concat(headBlobs?.Where(b => IsSource(b.Key)).Select(b => b.Value) ?? []).Distinct().ToArray();

        // Keys include the path: a compilation needs one tree per file, even when two files are identical.
        SyntaxNode Parse(string key, Func<string> read) =>
            trees.TryGetValue(key, out var tree) ? tree : trees[key] = CSharpSyntaxTree.ParseText(read(), options).GetRoot();

        SyntaxNode Old(string path) => Parse($"{path}:{baseBlobs[path]}", () => contents[baseBlobs[path]]);

        SyntaxNode New(string path)
        {
            if (headBlobs is not null) return Parse($"{path}:{headBlobs[path]}", () => contents[headBlobs[path]]);
            return !Changed.Contains(path) && baseBlobs.ContainsKey(path) ? Old(path)
                : Parse("disk:" + path, () => File.ReadAllText(Path.Combine(root, path)));
        }

        public (string Path, SyntaxNode Root)[] HeadFiles() =>
            headPaths.Where(IsSource).Order().Select(p => (Path: p, Root: New(p))).ToArray();

        public IEnumerable<(string Path, SyntaxNode Root)> BaseFiles() =>
            baseBlobs.Keys.Where(IsSource).Order().Select(p => (p, Old(p)));

        public string[] UnmappedFiles(HashSet<string> mappedFiles) =>
            Changed.Where(p => IsSource(p) && !mappedFiles.Contains(p) && !Equivalent(p)).Order().ToArray();

        bool Equivalent(string path) =>
            baseBlobs.ContainsKey(path) && headPaths.Contains(path) && SyntaxFactory.AreEquivalent(Old(path), New(path));
    }

    sealed record DiscoveryOutput(string Root, string BaseSha, string? HeadSha, string[] Paths, string Source,
        string[] Files, string[] Unmapped, HashSet<string> Changed, Dictionary<string, Decl> After,
        SortedDictionary<string, Symbol> Symbols);

    string PublishDiscovery(DiscoveryOutput discovery)
    {
        // The script names the folder, so earlier or concurrent reviews can never share or overwrite results.
        var finalDir = Path.Combine(Path.GetFullPath(discovery.Root), ".api-review",
            $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{discovery.BaseSha[..7]}-{Guid.NewGuid():N}");
        var parent = Path.GetDirectoryName(finalDir)!;
        Directory.CreateDirectory(parent);
        var outDir = Path.Combine(parent, ".creating-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(outDir);
        try
        {
            WriteDiscoveryFiles(outDir, discovery);
            EnsureSourceUnchanged(discovery);
            Directory.Move(outDir, finalDir);
        }
        catch
        {
            if (Directory.Exists(outDir)) Directory.Delete(outDir, recursive: true);
            throw;
        }
        return finalDir;
    }

    static void EnsureSourceUnchanged(DiscoveryOutput discovery)
    {
        if (discovery.HeadSha is null && SourceDigest(discovery.Root, []) != discovery.Source)
            throw new InvalidOperationException("source changed during discovery; start a new run");
    }

    void WriteDiscoveryFiles(string outDir, DiscoveryOutput discovery)
    {
            File.WriteAllText(Path.Combine(outDir, ".gitignore"), "*\n");
            Directory.CreateDirectory(Path.Combine(outDir, "findings"));
            Directory.CreateDirectory(Path.Combine(outDir, "receipts"));
            Directory.CreateDirectory(Path.Combine(outDir, "checklists"));
            File.Copy(Path.GetFullPath(Required("--brief")), Path.Combine(outDir, "brief.md"), false);
            File.WriteAllText(Path.Combine(outDir, "result-template.json"), """
        {
          "role": "<role>",
          "status": "in-progress",
          "reason": "",
          "batches": [{
            "files": ["<manifest path>"],
            "reviewed": ["<manifest symbol id>"],
            "findings": [{
              "symbol": "<manifest or index symbol id>",
              "impact": "<caller impact>",
              "evidence": "<repository-relative path>:<line>",
              "evidenceRevision": "head",
              "compatibility": "source",
              "fix": "<smallest fix>",
              "verification": "<verification example>",
              "verificationStatus": "not-run",
              "guideline": "https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/"
            }],
            "openQuestions": []
          }]
        }
        """);
            var checklistDir = Path.GetFullPath(Options("--checklists").LastOrDefault() ?? "../references");
            foreach (var role in roles)
                File.Copy(Path.Combine(checklistDir, role + ".md"), Path.Combine(outDir, "checklists", role + ".md"), false);
            var assignments = roles.Select(role => new
            {
                Role = role,
                Manifest = "manifest.json",
                Brief = "brief.md",
                ResultTemplate = "result-template.json",
                Checklist = $"checklists/{role}.md",
                Result = $"findings/{role}.json"
            }).ToArray();
            File.WriteAllText(Path.Combine(outDir, "assignments.json"), JsonSerializer.Serialize(assignments, json));
            File.WriteAllLines(Path.Combine(outDir, "api-index.txt"),
                discovery.After.Values.Where(d => d.Public).OrderBy(d => d.Id, StringComparer.Ordinal).Select(d => $"{d.Id}\t{d.Signature}"));

            File.WriteAllText(Path.Combine(outDir, "manifest.json"), JsonSerializer.Serialize(new
            {
                Base = discovery.BaseSha,
                Head = discovery.HeadSha ?? "working-tree",
                Files = discovery.Files,
                Symbols = discovery.Symbols.Values,
                UnmappedFiles = discovery.Unmapped,
                OtherChangedFiles = discovery.Changed.Where(p => !p.EndsWith(".cs", StringComparison.CurrentCulture)).Order()
            }, json));
            string[] immutable = ["manifest.json", "api-index.txt", "assignments.json", "brief.md", "result-template.json", .. roles.Select(r => $"checklists/{r}.md")];
            File.WriteAllText(Path.Combine(outDir, "seal.json"), JsonSerializer.Serialize(new
            {
                Root = discovery.Root,
                Head = discovery.HeadSha ?? "working-tree",
                Paths = discovery.Paths,
                Source = discovery.Source,
                Files = immutable.ToDictionary(f => f, f => FileDigest(Path.Combine(outDir, f)))
            }, json));
    }

    static string? DeclarationChange(Decl? before, Decl? after)
    {
        if (before is null) return "added";
        if (after is null) return "removed";
        if (ContractChanged(before, after)) return "signature";
        return before.Body != after.Body ? "body" : null;
    }

    static bool ContractChanged(Decl before, Decl after) =>
        before.Signature != after.Signature || before.Public != after.Public;

    static bool IsPublic(Decl? decl) => decl?.Public == true;

    static void CollectChanges(Dictionary<string, Decl> before, Dictionary<string, Decl> after,
        SortedDictionary<string, Symbol> symbols, Queue<(Decl Decl, string Via)> helpers, HashSet<string> mappedFiles)
    {
        foreach (var id in before.Keys.Union(after.Keys))
        {
            before.TryGetValue(id, out var oldDecl);
            after.TryGetValue(id, out var newDecl);
            var change = DeclarationChange(oldDecl, newDecl);
            if (change is null) continue;
            if (!IsPublic(oldDecl) && !IsPublic(newDecl))
            {
                QueueHelper(helpers, oldDecl, newDecl);
                continue;
            }
            AddPublicChange(id, oldDecl, newDecl, change, symbols, mappedFiles);
        }
    }

    static void QueueHelper(Queue<(Decl Decl, string Via)> helpers, Decl? before, Decl? after)
    {
        var helper = after ?? before!;
        helpers.Enqueue((helper, helper.Id));
    }

    static void AddPublicChange(string id, Decl? before, Decl? after, string change,
        SortedDictionary<string, Symbol> symbols, HashSet<string> mappedFiles)
    {
        var wasPublic = IsPublic(before);
        var isPublic = IsPublic(after);
        change = PublicChangeKind(wasPublic, isPublic, change);
        var current = isPublic ? after! : before!;
        symbols[id] = new Symbol(id, change, current.Type, current.Name, current.File, current.Line,
            wasPublic ? before!.Signature : null, isPublic ? after!.Signature : null);
        AddMappedFiles(mappedFiles, before, after);
    }

    static string PublicChangeKind(bool wasPublic, bool isPublic, string change) =>
        !wasPublic ? "added" : !isPublic ? "removed" : change;

    static void AddMappedFiles(HashSet<string> mappedFiles, Decl? before, Decl? after) =>
        mappedFiles.UnionWith((before?.Files ?? []).Concat(after?.Files ?? []));

    static void TraceHelpers(CallGraph callGraph, Queue<(Decl Decl, string Via)> helpers,
        SortedDictionary<string, Symbol> symbols, HashSet<string> mappedFiles)
    {
        var seen = helpers.Select(h => h.Decl.Id).ToHashSet();
        while (helpers.TryDequeue(out var helper))
        {
            foreach (var caller in callGraph.Callers(helper.Decl))
            {
                var via = $"{caller.Id} -> {helper.Via}";
                if (caller.Public)
                {
                    mappedFiles.UnionWith(helper.Decl.Files);
                    symbols.TryAdd(caller.Id, new Symbol(caller.Id, "helper", caller.Type, caller.Name, caller.File,
                        caller.Line, caller.Signature, caller.Signature, helper.Via));
                }
                else if (seen.Add(caller.Id)) helpers.Enqueue((caller, via));
            }
        }
    }

    static void SetOverloads(Dictionary<string, Decl> after, SortedDictionary<string, Symbol> symbols)
    {
        var overloads = after.Values.Where(d => d.Public).ToLookup(d => (d.Type, d.Name), d => d.Id);
        foreach (var symbol in symbols.Values)
            symbol.Overloads = overloads[(symbol.Type, symbol.Name)].Where(i => i != symbol.Id).Order().ToArray();
    }

    static Dictionary<string, string> BlobContents(string root, string[] shas)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = root,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };
        start.ArgumentList.Add("cat-file");
        start.ArgumentList.Add("--batch");
        using var process = Process.Start(start)!;
        var writer = Task.Run(() =>
        {
            foreach (var sha in shas) process.StandardInput.Write(sha + "\n");
            process.StandardInput.Close();
        });
        using var stream = new BufferedStream(process.StandardOutput.BaseStream);
        var result = new Dictionary<string, string>();
        foreach (var sha in shas)
        {
            var header = new StringBuilder();
            for (int b; (b = stream.ReadByte()) != '\n';)
                header.Append(b < 0 ? throw new IOException("git cat-file ended early") : (char)b);
            var bytes = new byte[int.Parse(header.ToString().Split(' ')[2], CultureInfo.InvariantCulture)];
            stream.ReadExactly(bytes);
            stream.ReadByte();
            using var reader = new StreamReader(new MemoryStream(bytes));
            result[sha] = reader.ReadToEnd();
        }
        writer.Wait();
        process.WaitForExit();
        return result;
    }

    static List<string> ValidateResult(JsonObject result, string role, JsonObject manifest, JsonObject seal, HashSet<string> known, bool requireComplete)
        => new ResultValidator(result, role, manifest, seal, known, requireComplete).Validate();

    sealed class ResultValidator(JsonObject result, string role, JsonObject manifest, JsonObject seal, HashSet<string> known, bool requireComplete)
    {
        static readonly string[] validStatuses = ["findings", "none", "not-applicable", "blocked", "in-progress"];
        static readonly string[] incompleteStatuses = ["in-progress", "blocked"];
        static readonly string[] reasonStatuses = ["blocked", "not-applicable"];
        static readonly string[] compatibilityKinds = ["source", "binary", "behavior", "design"];
        readonly List<string> errors = [];
        readonly HashSet<string> expectedFiles = Items(manifest["files"]).Select(Text).ToHashSet(StringComparer.Ordinal);
        readonly HashSet<string> expectedSymbols = Items(manifest["symbols"]).Select(s => Text(s["id"])).ToHashSet(StringComparer.Ordinal);
        readonly HashSet<string> seenFiles = new(StringComparer.Ordinal);
        readonly HashSet<string> seenSymbols = new(StringComparer.Ordinal);
        readonly string status = Text(result["status"]);
        int count;

        public List<string> Validate()
        {
            ValidateStatus();
            if (result["batches"] is not JsonArray) { errors.Add("batches must be an array"); return errors; }
            foreach (var item in (JsonArray)result["batches"]!) ValidateBatch(item);
            ValidateFindingStatus();
            if (requireComplete) ValidateCoverage();
            return errors;
        }

        void ValidateStatus()
        {
            if (Text(result["role"]) != role) errors.Add("role does not match the file name");
            if (!validStatuses.Contains(status)) errors.Add("unknown status");
            ValidateStatusDetails();
        }

        void ValidateStatusDetails()
        {
            if (requireComplete && incompleteStatuses.Contains(status)) errors.Add("review is " + status);
            if (reasonStatuses.Contains(status) && Text(result["reason"]).Length == 0) errors.Add("status requires a reason");
        }

        void ValidateBatch(JsonNode? item)
        {
            if (item is not JsonObject) { errors.Add("batch must be an object"); return; }
            var batch = (JsonObject)item;
            ValidateBatchSchema(batch);
            ValidateBatchItems(batch, "files", expectedFiles, seenFiles);
            ValidateBatchItems(batch, "reviewed", expectedSymbols, seenSymbols);
            ValidateQuestions(batch);
            ValidateFindings(batch);
        }

        void ValidateBatchSchema(JsonObject batch)
        {
            foreach (var field in new[] { "files", "reviewed", "findings" })
                if (batch[field] is not JsonArray) errors.Add($"batch {field} must be an array");
        }

        void ValidateBatchItems(JsonObject batch, string field, HashSet<string> allowed, HashSet<string> seen)
        {
            if (batch[field] is not JsonArray) return;
            foreach (var value in (JsonArray)batch[field]!)
                ValidateBatchItem(value, field, allowed, seen);
        }

        void ValidateBatchItem(JsonNode? value, string field, HashSet<string> allowed, HashSet<string> seen)
        {
            var name = Text(value);
            if (name.Length == 0 || !allowed.Contains(name)) errors.Add($"unknown or invalid {field}: {name}");
            else seen.Add(name);
        }

        void ValidateQuestions(JsonObject batch)
        {
            if (!ValidQuestionsShape(batch["openQuestions"]))
                errors.Add("batch openQuestions must be an array");
            if (batch["openQuestions"] is JsonArray questions)
                foreach (var question in questions)
                    ValidateQuestion(question);
        }

        static bool ValidQuestionsShape(JsonNode? questions) => questions is null or JsonArray;

        void ValidateQuestion(JsonNode? question)
        {
            if (Text(question).Length == 0 || requireComplete) errors.Add("unresolved or invalid question: " + Text(question));
        }

        void ValidateFindings(JsonObject batch)
        {
            if (batch["findings"] is not JsonArray) return;
            foreach (var value in (JsonArray)batch["findings"]!)
                ValidateFindingItem(value);
        }

        void ValidateFindingItem(JsonNode? value)
        {
            count++;
            if (value is not JsonObject) { errors.Add("finding must be an object"); return; }
            ValidateFinding((JsonObject)value);
        }

        void ValidateFinding(JsonObject finding)
        {
            string[] required = ["symbol", "impact", "evidence", "evidenceRevision", "compatibility", "fix", "verification", "verificationStatus", "guideline"];
            if (required.Any(k => Text(finding[k]).Length == 0)) { errors.Add("finding needs " + string.Join(", ", required)); return; }
            ValidateFindingMetadata(finding);
            ValidateEvidence(finding);
        }

        void ValidateFindingMetadata(JsonObject finding)
        {
            if (!known.Contains(Text(finding["symbol"]))) errors.Add("unknown finding symbol: " + Text(finding["symbol"]));
            if (!compatibilityKinds.Contains(Text(finding["compatibility"]))) errors.Add("invalid compatibility");
            if (Text(finding["verificationStatus"]) != "not-run") errors.Add("verification status must be not-run; execution is not verified by this tool");
            ValidateGuideline(finding);
        }

        void ValidateGuideline(JsonObject finding)
        {
            if (!Uri.TryCreate(Text(finding["guideline"]), UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http"))
                errors.Add("invalid guideline URL");
        }

        void ValidateEvidence(JsonObject finding)
        {
            var revision = Text(finding["evidenceRevision"]);
            var match = Regex.Match(Text(finding["evidence"]), @"^(.+):([1-9][0-9]*)$");
            if (!match.Success || !IsEvidenceRevision(revision))
            {
                errors.Add("evidence must be path:line with base or head revision");
                return;
            }
            var relative = match.Groups[1].Value;
            var root = Text(seal["root"]);
            var full = EvidencePath(root, relative);
            if (full is null) return;
            ValidateEvidenceLine(root, relative, full, revision, match.Groups[2].Value);
        }

        static bool IsEvidenceRevision(string revision) => revision is "base" or "head";

        string? EvidencePath(string root, string relative)
        {
            var full = "";
            try { full = Path.GetFullPath(relative, root); }
            catch (Exception e) when (IsPathError(e))
            {
                errors.Add("evidence path is invalid: " + e.Message);
                return null;
            }
            if (Path.IsPathRooted(relative) || !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                errors.Add("evidence path is outside repository");
                return null;
            }
            return full;
        }

        static bool IsPathError(Exception e) => e is ArgumentException or NotSupportedException or PathTooLongException;

        void ValidateEvidenceLine(string root, string relative, string full, string revision, string lineText)
        {
            try
            {
                var content = ReadEvidence(root, relative, full, revision);
                if (!ContainsLine(content, lineText)) errors.Add("evidence line is out of bounds");
            }
            catch (Exception e) when (e is IOException or InvalidOperationException)
            {
                errors.Add("evidence cannot be read: " + e.Message);
            }
        }

        string ReadEvidence(string root, string relative, string full, string revision)
        {
            var commit = revision == "base" ? Text(manifest["base"]) : Text(manifest["head"]);
            return commit == "working-tree" ? File.ReadAllText(full) : Git(root, "show", $"{commit}:{relative}");
        }

        static bool ContainsLine(string content, string lineText)
        {
            var lines = content.Length == 0 ? 0 : content.Count(c => c == '\n') + (content.EndsWith('\n') ? 0 : 1);
            return int.TryParse(lineText, out var line) && line <= lines;
        }

        void ValidateFindingStatus()
        {
            if (status is "findings" or "none" or "not-applicable")
                if ((status == "findings") != (count > 0)) errors.Add("status contradicts findings");
        }

        void ValidateCoverage()
        {
            var missingFiles = expectedFiles.Except(seenFiles).ToArray();
            var missingSymbols = expectedSymbols.Except(seenSymbols).ToArray();
            if (missingFiles.Length > 0) errors.Add("unreviewed files: " + string.Join(", ", missingFiles));
            if (missingSymbols.Length > 0) errors.Add("unreviewed symbols: " + string.Join(", ", missingSymbols));
        }
    }

    int Checkpoint()
    {
        var run = RunDir();
        var role = Required("--role");
        if (!roles.Contains(role)) throw new ArgumentException("unknown role: " + role);
        var seal = ReadSeal(run);
        var errors = CheckSeal(run, seal);
        if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors));
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(run, "manifest.json"))) as JsonObject
            ?? throw new JsonException("invalid manifest");
        var known = File.ReadLines(Path.Combine(run, "api-index.txt")).Select(l => l.Split('\t')[0])
            .Concat(Items(manifest["symbols"]).Select(s => Text(s["id"]))).ToHashSet(StringComparer.Ordinal);
        var bytes = File.ReadAllBytes(Required("--input"));
        var history = Path.Combine(run, "history", role);
        Directory.CreateDirectory(history);
        var archive = Path.Combine(history, Guid.NewGuid().ToString("N") + ".json");
        using (var saved = new FileStream(archive, FileMode.CreateNew, FileAccess.Write)) saved.Write(bytes);
        var result = ReadCheckpoint(bytes, role, manifest, seal, known);
        var target = Path.Combine(run, "findings", role + ".json");
        var lockPath = Path.Combine(run, "findings", "." + role + ".lock");
        using var roleLock = new FileStream(lockPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            CheckCheckpointHistory(target, result);
            var temp = Path.Combine(run, "findings", "." + role + "-" + Guid.NewGuid().ToString("N") + ".tmp");
            using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) output.Write(bytes);
            File.Move(temp, target, true);
            var receipt = Path.Combine(run, "receipts", role + ".json");
            var receiptTemp = Path.Combine(run, "receipts", "." + role + "-" + Guid.NewGuid().ToString("N") + ".tmp");
            File.WriteAllText(receiptTemp, JsonSerializer.Serialize(new { Role = role, Hash = FileDigest(target), Archive = Path.GetFileName(archive) }, json));
            File.Move(receiptTemp, receipt, true);
        }
        finally { roleLock.Dispose(); File.Delete(lockPath); }
        Console.WriteLine($"checkpoint={target} archived={archive}");
        return 0;
    }

    static JsonObject ReadCheckpoint(byte[] bytes, string role, JsonObject manifest, JsonObject seal, HashSet<string> known)
    {
        var result = JsonNode.Parse(bytes) as JsonObject ?? throw new JsonException("checkpoint must be an object");
        var errors = ValidateResult(result, role, manifest, seal, known,
            terminalStatuses.Contains(Text(result["status"])));
        if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors));
        return result;
    }

    static void CheckCheckpointHistory(string target, JsonObject result)
    {
        if (!File.Exists(target)) return;
        var oldBatches = PreviousBatches(target);
        var newBatches = Items(result["batches"]);
        if (oldBatches.Length > newBatches.Length) throw new InvalidOperationException("checkpoint cannot remove earlier batches");
        for (var i = 0; i < oldBatches.Length; i++)
        {
            if (!SameCheckpointBatch(oldBatches[i], newBatches[i]))
                throw new InvalidOperationException("checkpoint cannot rewrite earlier batches");
        }
    }

    static JsonNode[] PreviousBatches(string target)
    {
        var previous = JsonNode.Parse(File.ReadAllText(target)) as JsonObject
            ?? throw new JsonException("previous checkpoint is invalid; preserved without replacement");
        return Items(previous["batches"]);
    }

    static bool SameCheckpointBatch(JsonNode oldNode, JsonNode newNode)
    {
        var oldBatch = (JsonObject)oldNode.DeepClone();
        var newBatch = (JsonObject)newNode.DeepClone();
        oldBatch.Remove("openQuestions");
        newBatch.Remove("openQuestions");
        return JsonNode.DeepEquals(oldBatch, newBatch);
    }

    int Merge()
    {
        var outDir = RunDir();
        var (seal, sealError) = TryReadSeal(outDir);
        if (seal is null) return FailRun(outDir, [sealError]);
        var sealErrors = CheckSeal(outDir, seal);
        if (sealErrors.Count > 0) return FailRun(outDir, sealErrors);
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, "manifest.json")))!;
        var known = File.ReadLines(Path.Combine(outDir, "api-index.txt")).Select(l => l.Split('\t')[0])
            .Concat(Items(manifest["symbols"]).Select(s => Text(s["id"]))).ToHashSet();
        var collector = new MergeCollector(outDir, manifest, seal, known);
        foreach (var role in roles)
            collector.Collect(role);
        var merged = MergeFindings(collector.Found);
        sealErrors = CheckSeal(outDir, seal);
        if (sealErrors.Count > 0) return FailRun(outDir, sealErrors);
        return WriteMerged(outDir, manifest, collector, merged);
    }

    int WriteMerged(string outDir, JsonNode manifest, MergeCollector collector, JsonObject[] merged)
    {
        File.WriteAllText(Path.Combine(outDir, "merged.json"), JsonSerializer.Serialize(new
        {
            Complete = collector.Gaps.Count == 0,
            Scope = "artifact-validation-only",
            OrchestrationVerified = false,
            Gaps = collector.Gaps,
            Coverage = collector.Coverage,
            Findings = merged,
            UnmappedFiles = manifest["unmappedFiles"],
            OtherChangedFiles = manifest["otherChangedFiles"]
        }, json));
        Console.WriteLine($"complete={(collector.Gaps.Count == 0 ? "true" : "false")} findings={merged.Length} gaps={collector.Gaps.Count}");
        return collector.Gaps.Count == 0 ? 0 : 2;
    }

    static (JsonObject? Seal, string Error) TryReadSeal(string outDir)
    {
        try { return (ReadSeal(outDir), ""); }
        catch (Exception e) when (e is IOException or JsonException)
        {
            return (null, "invalid or missing run seal: " + e.Message);
        }
    }

    int FailRun(string outDir, IEnumerable<string> errors)
    {
        File.WriteAllText(Path.Combine(outDir, "merged.json"), JsonSerializer.Serialize(new
        {
            Complete = false,
            Scope = "artifact-validation-only",
            OrchestrationVerified = false,
            Gaps = errors.Select(e => new { Role = "run", Reason = e }),
            Coverage = roles.Select(role => new { Role = role, Status = "unverified" }),
            Findings = Array.Empty<object>()
        }, json));
        return 2;
    }

    sealed class MergeCollector(string outDir, JsonNode manifest, JsonObject seal, HashSet<string> known)
    {
        readonly HashSet<string> expectedFiles = Items(manifest["files"]).Select(Text).ToHashSet(StringComparer.Ordinal);
        readonly HashSet<string> expectedSymbols = Items(manifest["symbols"]).Select(s => Text(s["id"])).ToHashSet(StringComparer.Ordinal);
        public List<object> Gaps { get; } = [];
        public List<object> Coverage { get; } = [];
        public List<(string Role, JsonObject Finding)> Found { get; } = [];

        void Gap(string role, string reason) => Gaps.Add(new { Role = role, Reason = reason });

        public void Collect(string role)
        {
            var file = Path.Combine(outDir, "findings", $"{role}.json");
            var result = ReadResult(role, file);
            if (result is null) return;
            CheckReceipt(role, file);
            foreach (var error in new ResultValidator(result, role, (JsonObject)manifest, seal, known, true).Validate()) Gap(role, error);
            CollectBatches(role, result);
        }

        JsonObject? ReadResult(string role, string file)
        {
            if (!File.Exists(file))
            {
                Gap(role, "missing result");
                AddEmptyCoverage(role, "missing");
                return null;
            }
            try { return JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? throw new JsonException("not an object"); }
            catch (JsonException e)
            {
                Gap(role, "invalid JSON: " + e.Message);
                AddEmptyCoverage(role, "invalid");
                return null;
            }
        }

        void AddEmptyCoverage(string role, string status) =>
            Coverage.Add(new { Role = role, Status = status, Batches = 0, ReviewedFiles = 0, TotalFiles = expectedFiles.Count, ReviewedSymbols = 0, TotalSymbols = expectedSymbols.Count });

        void CheckReceipt(string role, string file)
        {
            var receipt = Path.Combine(outDir, "receipts", role + ".json");
            try
            {
                var attestation = JsonNode.Parse(File.ReadAllText(receipt)) as JsonObject;
                if (!ReceiptMatches(role, file, attestation))
                    Gap(role, "checkpoint receipt does not match result");
            }
            catch (Exception e) when (e is IOException or JsonException)
            {
                Gap(role, "missing or invalid checkpoint receipt: " + e.Message);
            }
        }

        bool ReceiptMatches(string role, string file, JsonObject? attestation)
        {
            var archive = Text(attestation?["archive"]);
            return Text(attestation?["role"]) == role && Text(attestation?["hash"]) == FileDigest(file)
                && ArchiveMatches(role, file, archive);
        }

        bool ArchiveMatches(string role, string file, string archive)
        {
            var archived = Path.Combine(outDir, "history", role, archive);
            return archive.Length != 0 && Path.GetFileName(archive) == archive
                && File.Exists(archived) && FileDigest(archived) == FileDigest(file);
        }

        void CollectBatches(string role, JsonObject result)
        {
            var reviewedFiles = new HashSet<string>(StringComparer.Ordinal);
            var reviewedSymbols = new HashSet<string>(StringComparer.Ordinal);
            foreach (var batch in Items(result["batches"]))
                CollectBatch(role, batch, reviewedFiles, reviewedSymbols);
            Coverage.Add(new
            {
                Role = role,
                Status = Text(result["status"]),
                Batches = Items(result["batches"]).Length,
                ReviewedFiles = reviewedFiles.Intersect(expectedFiles).Count(),
                TotalFiles = expectedFiles.Count,
                ReviewedSymbols = reviewedSymbols.Intersect(expectedSymbols).Count(),
                TotalSymbols = expectedSymbols.Count
            });
        }

        void CollectBatch(string role, JsonNode batch, HashSet<string> reviewedFiles, HashSet<string> reviewedSymbols)
        {
            if (batch is not JsonObject) return;
            reviewedFiles.UnionWith(Items(batch["files"]).Select(Text));
            reviewedSymbols.UnionWith(Items(batch["reviewed"]).Select(Text));
            CollectBatchFindings(role, batch);
        }

        void CollectBatchFindings(string role, JsonNode batch)
        {
            foreach (var item in Items(batch["findings"]))
                if (item is JsonObject finding) Found.Add((role, finding));
        }
    }

    static JsonObject[] MergeFindings(List<(string Role, JsonObject Finding)> found) =>
        found
            .GroupBy(f => (Symbol: Text(f.Finding["symbol"]), Compatibility: Text(f.Finding["compatibility"]), Impact: Text(f.Finding["impact"])))
            .OrderBy(g => g.Key.Symbol, StringComparer.Ordinal)
            .Select(g =>
            {
                var finding = (JsonObject)g.First().Finding.DeepClone();
                finding["roles"] = new JsonArray(g.Select(f => f.Role).Distinct().Select(r => (JsonNode)r).ToArray());
                finding["reports"] = new JsonArray(g.Select(f => (JsonNode)new JsonObject
                {
                    ["role"] = f.Role,
                    ["finding"] = f.Finding.DeepClone()
                }).ToArray());
                // Different fixes for one failure may conflict, so the coordinator sees all of them.
                finding["fixes"] = new JsonArray(g.Select(f => Text(f.Finding["fix"])).Distinct().Select(x => (JsonNode)x).ToArray());
                return finding;
            }).ToArray();
}

sealed record Decl(string Id, string Type, string Name, string File, int Line, string Signature, string Body,
    SimpleNameSyntax[] Refs, SyntaxNode[] Nodes, string[] Modifiers, bool IsType)
{
    public bool Public { get; set; }
    public bool Private { get; set; }
    public HashSet<string> Files { get; init; } = [File];
}

// Binds names against the repository's own source so that unrelated members sharing a name are not callers.
sealed class CallGraph
{
    static readonly string[] implicitNamespaces = ["", ".Collections.Generic", ".IO", ".Linq", ".Net.Http", ".Threading", ".Threading.Tasks"];
    readonly CSharpCompilation compilation;
    readonly ILookup<string, (Decl Decl, SimpleNameSyntax Node)> references;
    readonly ILookup<string, Decl> declarations;
    readonly Dictionary<SyntaxTree, SemanticModel> models = [];

    public CallGraph(IEnumerable<SyntaxNode> roots, Dictionary<string, Decl> decls, CSharpParseOptions options)
    {
        var implicitUsings = string.Concat(implicitNamespaces
            .Select(n => $"global using System{n};"));
        compilation = CSharpCompilation.Create("review",
            roots.Select(r => r.SyntaxTree).Append(CSharpSyntaxTree.ParseText(implicitUsings, options)),
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Select(p => MetadataReference.CreateFromFile(p)));
        references = decls.Values.SelectMany(d => d.Refs.Select(n => (Decl: d, Node: n))).ToLookup(x => x.Node.Identifier.ValueText);
        declarations = decls.Values.ToLookup(d => d.Name);
    }

    SemanticModel Model(SyntaxNode node) => models.TryGetValue(node.SyntaxTree, out var model)
        ? model : models[node.SyntaxTree] = compilation.GetSemanticModel(node.SyntaxTree);

    // A call through a base member or interface can reach the changed implementation.
    static IEnumerable<ISymbol> Reachable(ISymbol symbol)
    {
        yield return symbol;
        var overrides = OverriddenMembers(symbol).ToArray();
        foreach (var overridden in overrides) yield return overridden;
        var containingType = symbol.ContainingType;
        if (symbol is INamedTypeSymbol || containingType is null) yield break;
        foreach (var contract in ImplementedContracts(symbol, containingType, overrides)) yield return contract;
    }

    static IEnumerable<ISymbol> ImplementedContracts(ISymbol symbol, INamedTypeSymbol type, ISymbol[] overrides)
    {
        var implementations = overrides.Append(symbol.OriginalDefinition).ToHashSet(SymbolEqualityComparer.Default);
        foreach (var contract in type.AllInterfaces.SelectMany(i => i.GetMembers()))
            if (!contract.DeclaringSyntaxReferences.IsEmpty
                && type.FindImplementationForInterfaceMember(contract) is { } implementation
                && implementations.Contains(implementation.OriginalDefinition))
                yield return contract.OriginalDefinition;
    }

    static IEnumerable<ISymbol> OverriddenMembers(ISymbol symbol)
    {
        for (var method = (symbol as IMethodSymbol)?.OverriddenMethod; method is not null; method = method.OverriddenMethod)
            yield return method.OriginalDefinition;
        for (var property = (symbol as IPropertySymbol)?.OverriddenProperty; property is not null; property = property.OverriddenProperty)
            yield return property.OriginalDefinition;
    }

    static SyntaxNode BindingName(SimpleNameSyntax node)
    {
        SyntaxNode name = node;
        while (name.Parent is QualifiedNameSyntax q && q.Right == name || name.Parent is AliasQualifiedNameSyntax) name = name.Parent;
        return name;
    }

    IEnumerable<ISymbol> Bound(SimpleNameSyntax node)
    {
        var name = BindingName(node);
        SyntaxNode[] nodes = name.Parent is ObjectCreationExpressionSyntax creation && creation.Type == name ? [node, creation] : [node];
        foreach (var candidate in nodes)
            foreach (var symbol in BindingTargets(candidate))
                yield return symbol;
    }

    IEnumerable<ISymbol> BindingTargets(SyntaxNode candidate)
    {
        var info = Model(candidate).GetSymbolInfo(candidate);
        foreach (var symbol in info.Symbol is { } s ? [s] : info.CandidateSymbols.AsEnumerable())
        {
            yield return (symbol is IMethodSymbol { ReducedFrom: { } extension } ? extension : symbol).OriginalDefinition;
        }
    }

    public IEnumerable<Decl> Callers(Decl helper)
    {
        // Removed helpers only exist in base trees, so they have no symbol and rely on the fallback.
        var targets = Targets(helper);
        // Names that fail to bind (external packages are not loaded) still count when they can only mean this helper.
        var unambiguous = declarations[helper.Name].Count() <= 1;
        foreach (var (caller, node) in references[helper.Name])
        {
            if (caller.Id == helper.Id) continue;
            if (IsCaller(helper, caller, node, targets, unambiguous))
                yield return caller;
        }
    }

    HashSet<ISymbol> Targets(Decl helper) =>
        helper.Nodes.Where(n => compilation.ContainsSyntaxTree(n.SyntaxTree))
            .Select(n => Model(n).GetDeclaredSymbol(n)).OfType<ISymbol>()
            .SelectMany(Reachable).ToHashSet(SymbolEqualityComparer.Default);

    bool IsCaller(Decl helper, Decl caller, SimpleNameSyntax node, HashSet<ISymbol> targets, bool unambiguous)
    {
        var bound = Bound(node).ToArray();
        return bound.Length > 0 ? bound.Any(targets.Contains)
            : unambiguous && (!helper.Private || caller.Type == helper.Type);
    }
}

sealed record Symbol(string Id, string Change, string Type, string Name, string File, int Line,
    string? Before, string? After, string? Via = null)
{
    public string[] Overloads { get; set; } = [];
}

static class Extract
{
    static string Tokens(params IEnumerable<SyntaxNode?> nodes) =>
        string.Join(' ', nodes.OfType<SyntaxNode>().SelectMany(n => n.DescendantTokens()).Select(t => t.Text).Where(t => t.Length != 0));

    static string Words(params string[] parts) => string.Join(' ', parts.Where(p => p.Length != 0));

    static string Compact(SyntaxNode node) => string.Concat(node.DescendantTokens().Select(t => t.Text));

    static string Modifiers(SyntaxTokenList modifiers) =>
        string.Join(' ', modifiers.Select(m => m.Text).Where(m => m is not ("partial" or "async")));

    static string Parameters(BaseParameterListSyntax? list) => string.Join(',', list?.Parameters.Select(p =>
        string.Concat(p.Modifiers.Select(m => m.Text).Where(m => m is "ref" or "out" or "in").Select(m => m + " "))
        + (p.Type is null ? "" : Compact(p.Type))) ?? []);

    public static Dictionary<string, Decl> Api(IEnumerable<(string Path, SyntaxNode Root)> files)
    {
        var decls = new Dictionary<string, Decl>(StringComparer.Ordinal);
        foreach (var (path, root) in files)
            new ApiVisitor(path, decls).Visit(root);
        AddImplicitConstructors(decls);
        SetVisibility(decls);
        return decls;
    }

    static void AddImplicitConstructors(Dictionary<string, Decl> decls)
    {
        // Compilers add a parameterless constructor until the first explicit one appears.
        var constructed = decls.Values.Where(d => d.Id.StartsWith(d.Type + ".#ctor(", StringComparison.CurrentCulture)).Select(d => d.Type).ToHashSet();
        foreach (var type in decls.Values.Where(d => d.IsType).ToArray())
        {
            if (!HasImplicitConstructor(type, constructed)) continue;
            var access = type.Modifiers.Contains("abstract") ? "protected" : "public";
            decls[type.Id + ".#ctor()"] = new Decl(type.Id + ".#ctor()", type.Id, type.Name, type.File, type.Line, access, "", [], [], [access], false)
            {
                Files = type.Files
            };
        }
    }

    static bool HasImplicitConstructor(Decl type, HashSet<string> constructed) =>
        Regex.IsMatch(type.Signature, @"\b(class|record)\b")
        && !Regex.IsMatch(type.Signature, @"\brecord struct\b")
        && !type.Modifiers.Contains("static") && !constructed.Contains(type.Id);

    static void SetVisibility(Dictionary<string, Decl> decls)
    {
        // Parents first: a member is visible only when every containing type is.
        foreach (var decl in decls.Values.OrderBy(d => d.IsType ? d.Id.Length : int.MaxValue))
        {
            decls.TryGetValue(ParentId(decl), out var parent);
            decl.Public = PubliclyVisible(decl, parent);
            decl.Private = PrivatelyVisible(decl);
        }
    }

    static bool PubliclyVisible(Decl decl, Decl? parent) =>
        (ExplicitlyVisible(decl) || ImplicitlyVisible(decl, parent))
        && (parent is null || parent.Public) && !decl.Id.Contains(".#cctor(", StringComparison.Ordinal);

    static bool PrivatelyVisible(Decl decl) =>
        !decl.IsType && !decl.Public && !decl.Modifiers.Any(m => m is "internal" or "protected" or "public");

    static string ParentId(Decl decl)
    {
        if (!decl.IsType) return decl.Type;
        var split = decl.Id.LastIndexOf('.');
        return split < 0 ? "" : decl.Id[..split];
    }

    static bool ExplicitlyVisible(Decl decl) =>
        decl.Modifiers.Contains("public") || (decl.Modifiers.Contains("protected") && !decl.Modifiers.Contains("private"));

    static bool ImplicitlyVisible(Decl decl, Decl? parent) =>
        IsInterfaceMember(decl, parent)
        || (!decl.IsType && Regex.IsMatch(decl.Id[decl.Type.Length..], @"^\.[\w<>,]+\.[\w]"));

    static bool IsInterfaceMember(Decl decl, Decl? parent) =>
        parent is not null && Regex.IsMatch(parent.Signature, @"\binterface\b")
        && !decl.Modifiers.Any(m => m is "private" or "internal");

    sealed class ApiVisitor(string path, Dictionary<string, Decl> decls) : CSharpSyntaxVisitor
    {
        string scope = "";

        string Qualify(string name) => scope.Length == 0 ? name : $"{scope}.{name}";
        static string GenericName(string name, TypeParameterListSyntax? parameters) =>
            name + (parameters?.Parameters.Count is > 0 ? $"`{parameters.Parameters.Count}" : "");

        void Add(Decl decl)
        {
            if (!decls.TryGetValue(decl.Id, out var other)) { decls[decl.Id] = decl; return; }
            static string Union(string a, string b) => string.Join(" | ", new[] { a, b }.SelectMany(x => x.Split(" | ")).Distinct().Order(StringComparer.Ordinal));
            decls[decl.Id] = other with
            {
                Signature = Union(other.Signature, decl.Signature),
                Body = Union(other.Body, decl.Body),
                Refs = [.. other.Refs, .. decl.Refs],
                Nodes = [.. other.Nodes, .. decl.Nodes],
                Modifiers = [.. other.Modifiers, .. decl.Modifiers],
                Files = [.. other.Files, .. decl.Files]
            };
        }

        void Declare(string id, string type, string name, SyntaxNode node, string signature, SyntaxTokenList modifiers,
            bool isType, params IEnumerable<SyntaxNode?> body)
        {
            var parts = body.OfType<SyntaxNode>().ToArray();
            var refs = parts.SelectMany(p => p.DescendantNodesAndSelf().OfType<SimpleNameSyntax>()).ToArray();
            Add(new Decl(id, type, name, path, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                signature, Tokens(parts), refs, [node], modifiers.Select(m => m.Text).ToArray(), isType));
        }

        void VisitMembers(SyntaxList<MemberDeclarationSyntax> members, string nestedScope)
        {
            var previous = scope;
            scope = nestedScope;
            foreach (var member in members) Visit(member);
            scope = previous;
        }

        public override void VisitCompilationUnit(CompilationUnitSyntax node) => VisitMembers(node.Members, "");
        public override void VisitNamespaceDeclaration(NamespaceDeclarationSyntax node) => VisitMembers(node.Members, Qualify(Compact(node.Name)));
        public override void VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node) => VisitMembers(node.Members, Qualify(Compact(node.Name)));
        public override void VisitClassDeclaration(ClassDeclarationSyntax node) => VisitType(node);
        public override void VisitStructDeclaration(StructDeclarationSyntax node) => VisitType(node);
        public override void VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) => VisitType(node);
        public override void VisitRecordDeclaration(RecordDeclarationSyntax node) => VisitType(node);

        void VisitType(TypeDeclarationSyntax t)
        {
            var id = Qualify(GenericName(t.Identifier.Text, t.TypeParameterList));
            var signature = Words(Tokens(t.AttributeLists), Modifiers(t.Modifiers), t.Keyword.Text,
                (t as RecordDeclarationSyntax)?.ClassOrStructKeyword.Text ?? "", t.Identifier.Text,
                Tokens(t.TypeParameterList, t.ParameterList, t.BaseList), Tokens(t.ConstraintClauses));
            Declare(id, id, t.Identifier.Text, t, signature, t.Modifiers, true);
            if (t.ParameterList is not null)
                Declare($"{id}.#ctor({Parameters(t.ParameterList)})", id, t.Identifier.Text, t,
                    "public " + Tokens(t.ParameterList), SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)), false);
            VisitMembers(t.Members, id);
        }

        public override void VisitEnumDeclaration(EnumDeclarationSyntax e)
        {
            var id = Qualify(e.Identifier.Text);
            Declare(id, id, e.Identifier.Text, e,
                Words(Tokens(e.AttributeLists), Modifiers(e.Modifiers), "enum", e.Identifier.Text, Tokens(e.BaseList)), e.Modifiers, true);
            var (start, offset) = ("0", 0);
            foreach (var m in e.Members)
            {
                if (m.EqualsValue is { } value) (start, offset) = (Tokens(value.Value), 0);
                // The effective value matters: inserting a member silently renumbers later ones.
                Declare($"{id}.{m.Identifier.Text}", id, m.Identifier.Text, m,
                    Words(Tokens(m.AttributeLists), m.Identifier.Text, "=", start, offset == 0 ? "" : $"+ {offset}"),
                    SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)), false);
                offset++;
            }
        }

        public override void VisitDelegateDeclaration(DelegateDeclarationSyntax d)
        {
            var id = Qualify(GenericName(d.Identifier.Text, d.TypeParameterList));
            Declare(id, id, d.Identifier.Text, d, Tokens(d), d.Modifiers, true);
        }

        public override void VisitMethodDeclaration(MethodDeclarationSyntax m)
        {
            var prefix = m.ExplicitInterfaceSpecifier is { } x ? Compact(x) : "";
            Declare($"{scope}.{prefix}{GenericName(m.Identifier.Text, m.TypeParameterList)}({Parameters(m.ParameterList)})",
                scope, m.Identifier.Text, m,
                Words(Tokens(m.AttributeLists), Modifiers(m.Modifiers), Tokens(m.ReturnType, m.ExplicitInterfaceSpecifier),
                    m.Identifier.Text, Tokens(m.TypeParameterList, m.ParameterList), Tokens(m.ConstraintClauses)),
                m.Modifiers, false, m.Body, m.ExpressionBody);
        }

        public override void VisitConstructorDeclaration(ConstructorDeclarationSyntax c)
        {
            var isStatic = c.Modifiers.Any(SyntaxKind.StaticKeyword);
            Declare($"{scope}.{(isStatic ? "#cctor" : "#ctor")}({Parameters(c.ParameterList)})", scope, c.Identifier.Text, c,
                Words(Tokens(c.AttributeLists), Modifiers(c.Modifiers), Tokens(c.ParameterList)),
                c.Modifiers, false, c.Initializer, c.Body, c.ExpressionBody);
        }

        public override void VisitOperatorDeclaration(OperatorDeclarationSyntax o) =>
            Declare($"{scope}.operator {o.OperatorToken.Text}({Parameters(o.ParameterList)})", scope, "operator " + o.OperatorToken.Text, o,
                Words(Modifiers(o.Modifiers), Tokens(o.ReturnType, o.ParameterList)), o.Modifiers, false, o.Body, o.ExpressionBody);

        public override void VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax c) =>
            Declare($"{scope}.{c.ImplicitOrExplicitKeyword.Text} operator {Compact(c.Type)}({Parameters(c.ParameterList)})", scope, "conversion", c,
                Words(Modifiers(c.Modifiers), c.ImplicitOrExplicitKeyword.Text, Tokens(c.Type, c.ParameterList)), c.Modifiers, false, c.Body, c.ExpressionBody);

        public override void VisitPropertyDeclaration(PropertyDeclarationSyntax p) => VisitProperty(p, p.Identifier.Text, null, p.ExpressionBody, p.Initializer);
        public override void VisitIndexerDeclaration(IndexerDeclarationSyntax p) => VisitProperty(p, "this[]", p.ParameterList, p.ExpressionBody, null);
        public override void VisitEventDeclaration(EventDeclarationSyntax p) => VisitProperty(p, p.Identifier.Text, null, null, null);

        void VisitProperty(BasePropertyDeclarationSyntax p, string name, BracketedParameterListSyntax? parameters,
            ArrowExpressionClauseSyntax? expression, SyntaxNode? initializer)
        {
            var prefix = p.ExplicitInterfaceSpecifier is { } e ? Compact(e) : "";
            var accessors = p.AccessorList?.Accessors;
            var headers = accessors is null ? "get" : string.Join("; ", accessors.Value.Select(a =>
                Words(Tokens(a.AttributeLists), Modifiers(a.Modifiers), a.Keyword.Text)));
            Declare($"{scope}.{prefix}{name}{(parameters is null ? "" : $"({Parameters(parameters)})")}", scope, name, p,
                Words(Tokens(p.AttributeLists), Modifiers(p.Modifiers), Tokens(p.Type, p.ExplicitInterfaceSpecifier), name,
                    Tokens(parameters), "{", headers, "}"),
                p.Modifiers, false,
                [expression, initializer, .. accessors?.SelectMany(a => new SyntaxNode?[] { a.Body, a.ExpressionBody }) ?? []]);
        }

        public override void VisitFieldDeclaration(FieldDeclarationSyntax node) => VisitField(node);
        public override void VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) => VisitField(node);

        void VisitField(BaseFieldDeclarationSyntax f)
        {
            foreach (var v in f.Declaration.Variables)
            {
                var isConst = f.Modifiers.Any(SyntaxKind.ConstKeyword);
                Declare($"{scope}.{v.Identifier.Text}", scope, v.Identifier.Text, v,
                    Words(Tokens(f.AttributeLists), Modifiers(f.Modifiers), f is EventFieldDeclarationSyntax ? "event" : "",
                        Tokens(f.Declaration.Type), v.Identifier.Text, isConst ? Tokens(v.Initializer) : ""),
                    f.Modifiers, false, v.Initializer);
            }
        }
    }
}
