#:package Microsoft.CodeAnalysis.CSharp@5.13.0
#:property PublishAot=false

// discover: write one shared file manifest with affected public API symbols.
// merge:    check coverage across each role's internal batches and collapse exact duplicates.
// The target repository never needs to restore or build.

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

string[] roles = ["naming", "types", "members", "extensibility", "exceptions", "usage", "patterns"];
var json = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

try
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
catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or JsonException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

string[] Options(string name) =>
    args.Index().Where(a => a.Item == name && a.Index + 1 < args.Length).Select(a => args[a.Index + 1]).ToArray();

string Required(string name) => Options(name).LastOrDefault() ?? throw new ArgumentException($"{name} is required");

string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
string FileDigest(string file) => Digest(File.ReadAllBytes(file));
string RunDir() => Path.GetFullPath(Required("--run"), Options("--repo").LastOrDefault() is { } repo ? Path.GetFullPath(repo) : Environment.CurrentDirectory);
string Text(JsonNode? node) => node is JsonValue v && v.TryGetValue(out string? s) ? s.Trim() : "";
JsonNode[] Items(JsonNode? node) => node is JsonArray a ? a.OfType<JsonNode>().ToArray() : [];

string Git(string directory, params string[] arguments)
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

string SourceDigest(string root, string[] paths)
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

JsonObject ReadSeal(string run) =>
    JsonNode.Parse(File.ReadAllText(Path.Combine(run, "seal.json"))) as JsonObject
        ?? throw new JsonException("Invalid seal.json");

List<string> CheckSeal(string run, JsonObject seal)
{
    var errors = new List<string>();
    var root = Text(seal["root"]);
    if (root == "" || !Directory.Exists(root)) return ["source repository is unavailable"];
    if (seal["files"] is not JsonObject sealedFiles || seal["paths"] is not JsonArray)
        return ["invalid run seal"];
    var required = new[] { "manifest.json", "api-index.txt", "assignments.json", "brief.md", "result-template.json" }
        .Concat(roles.Select(r => $"checklists/{r}.md")).ToHashSet(StringComparer.Ordinal);
    if (!required.SetEquals(sealedFiles.Select(e => e.Key)))
        return ["invalid run seal: immutable file list differs"];
    if (Items(seal["paths"]).Length != ((JsonArray)seal["paths"]!).Count
        || Items(seal["paths"]).Any(p => Text(p) == ""))
        return ["invalid run seal: paths must be strings"];
    foreach (var entry in sealedFiles)
    {
        var path = Path.GetFullPath(entry.Key, run);
        if (!path.StartsWith(run + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            || !File.Exists(path) || FileDigest(path) != Text(entry.Value))
            errors.Add("immutable run file changed or missing: " + entry.Key);
    }
    if (Text(seal["head"]) == "working-tree")
    {
        try
        {
            if (SourceDigest(root, []) != Text(seal["source"]))
                errors.Add("source snapshot changed since discovery");
        }
        catch (InvalidOperationException e) { errors.Add("cannot verify source snapshot: " + e.Message); }
    }
    return errors;
}

int Discover()
{
    var repo = Path.GetFullPath(Options("--repo").LastOrDefault() ?? Environment.CurrentDirectory);

    var head = Options("--head").LastOrDefault();

    var root = Git(repo, "rev-parse", "--show-toplevel").Trim();
    var baseSha = Git(root, "merge-base", Required("--base"), head ?? "HEAD").Trim();
    var headSha = head is null ? null : Git(root, "rev-parse", "--verify", head + "^{commit}").Trim();
    string[] pathspec = ["--", .. Options("--path")];
    var paths = Options("--path");
    var source = headSha is null ? SourceDigest(root, []) : "";
    var parseOptions = new CSharpParseOptions(LanguageVersion.Preview, preprocessorSymbols: Options("--define"));

    static bool IsSource(string path) => path.EndsWith(".cs") && !path.EndsWith(".g.cs");
    string[] Split(string text) => text.Split('\0', StringSplitOptions.RemoveEmptyEntries);

    Dictionary<string, string> Blobs(string commit) =>
        Split(Git(root, ["ls-tree", "-r", "-z", commit, .. pathspec]))
            .Select(line => (Meta: line.Split('\t')[0].Split(' '), Path: line[(line.IndexOf('\t') + 1)..]))
            .Where(x => x.Meta[1] == "blob")
            .ToDictionary(x => x.Path, x => x.Meta[2]);

    var changed = Split(Git(root, ["diff", "--name-only", "--no-renames", "-z", baseSha, .. headSha is null ? Array.Empty<string>() : [headSha], .. pathspec])).ToHashSet();
    if (headSha is null)
        changed.UnionWith(Split(Git(root, ["ls-files", "--others", "--exclude-standard", "-z", .. pathspec])));
    changed.RemoveWhere(p => p.StartsWith(".api-review/"));

    var baseBlobs = Blobs(baseSha);
    var headBlobs = headSha is null ? null : Blobs(headSha);
    var headPaths = headBlobs?.Keys.ToArray()
        ?? Split(Git(root, ["ls-files", "--cached", "--others", "--exclude-standard", "-z", .. pathspec]))
            .Distinct().Where(p => File.Exists(Path.Combine(root, p))).ToArray();

    var contents = BlobContents(root, baseBlobs.Where(b => IsSource(b.Key)).Select(b => b.Value)
        .Concat(headBlobs?.Where(b => IsSource(b.Key)).Select(b => b.Value) ?? []).Distinct().ToArray());
    var trees = new Dictionary<string, SyntaxNode>();
    SyntaxNode Parse(string key, Func<string> read) =>
        trees.TryGetValue(key, out var tree) ? tree : trees[key] = CSharpSyntaxTree.ParseText(read(), parseOptions).GetRoot();
    // Keys include the path: a compilation needs one tree per file, even when two files are identical.
    SyntaxNode Old(string path) => Parse($"{path}:{baseBlobs[path]}", () => contents[baseBlobs[path]]);
    SyntaxNode New(string path) => headBlobs is null
        ? !changed.Contains(path) && baseBlobs.ContainsKey(path) ? Old(path)
            : Parse("disk:" + path, () => File.ReadAllText(Path.Combine(root, path)))
        : Parse($"{path}:{headBlobs[path]}", () => contents[headBlobs[path]]);

    var headFiles = headPaths.Where(IsSource).Order().Select(p => (Path: p, Root: New(p))).ToArray();
    var before = Extract.Api(baseBlobs.Keys.Where(IsSource).Order().Select(p => (p, Old(p))));
    var after = Extract.Api(headFiles);

    var symbols = new SortedDictionary<string, Symbol>(StringComparer.Ordinal);
    var helpers = new Queue<(Decl Decl, string Via)>();
    var mappedFiles = new HashSet<string>();
    foreach (var id in before.Keys.Union(after.Keys))
    {
        before.TryGetValue(id, out var o);
        after.TryGetValue(id, out var n);
        var change = o is null ? "added" : n is null ? "removed"
            : o.Signature != n.Signature || o.Public != n.Public ? "signature"
            : o.Body != n.Body ? "body" : null;
        if (change is null) continue;
        var wasPublic = o?.Public == true;
        var isPublic = n?.Public == true;
        if (!wasPublic && !isPublic)
        {
            helpers.Enqueue((n ?? o!, (n ?? o!).Id));
            continue;
        }
        change = !wasPublic ? "added" : !isPublic ? "removed" : change;
        var current = isPublic ? n! : o!;
        symbols[id] = new Symbol(id, change, current.Type, current.Name, current.File, current.Line,
            wasPublic ? o!.Signature : null, isPublic ? n!.Signature : null);
        mappedFiles.UnionWith((o?.Files ?? []).Concat(n?.Files ?? []));
    }

    var seen = helpers.Select(h => h.Decl.Id).ToHashSet();
    var callGraph = helpers.Count > 0 ? new CallGraph(headFiles.Select(f => f.Root), after, parseOptions) : null;
    while (helpers.TryDequeue(out var helper))
    {
        foreach (var caller in callGraph!.Callers(helper.Decl))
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

    var overloads = after.Values.Where(d => d.Public).ToLookup(d => (d.Type, d.Name), d => d.Id);
    foreach (var symbol in symbols.Values)
        symbol.Overloads = overloads[(symbol.Type, symbol.Name)].Where(i => i != symbol.Id).Order().ToArray();

    var files = changed.Concat(symbols.Values.Select(s => s.File))
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

    // The script names the folder, so earlier or concurrent reviews can never share or overwrite results.
    var outDir = Path.Combine(Path.GetFullPath(root), ".api-review",
        $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{baseSha[..7]}-{Guid.NewGuid():N}");
    var parent = Path.GetDirectoryName(outDir)!;
    Directory.CreateDirectory(parent);
    var staging = Path.Combine(parent, ".creating-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(staging);
    Directory.Move(staging, outDir);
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
        after.Values.Where(d => d.Public).OrderBy(d => d.Id, StringComparer.Ordinal).Select(d => $"{d.Id}\t{d.Signature}"));

    var unmapped = changed.Where(p => IsSource(p) && !mappedFiles.Contains(p)
        && !(baseBlobs.ContainsKey(p) && headPaths.Contains(p) && SyntaxFactory.AreEquivalent(Old(p), New(p)))).Order().ToArray();
    File.WriteAllText(Path.Combine(outDir, "manifest.json"), JsonSerializer.Serialize(new
    {
        Base = baseSha,
        Head = headSha ?? "working-tree",
        Files = files,
        Symbols = symbols.Values,
        UnmappedFiles = unmapped,
        OtherChangedFiles = changed.Where(p => !p.EndsWith(".cs")).Order()
    }, json));
    if (headSha is null && SourceDigest(root, []) != source)
        throw new InvalidOperationException("source changed during discovery; start a new run");
    string[] immutable = ["manifest.json", "api-index.txt", "assignments.json", "brief.md", "result-template.json", .. roles.Select(r => $"checklists/{r}.md")];
    File.WriteAllText(Path.Combine(outDir, "seal.json"), JsonSerializer.Serialize(new
    {
        Root = root,
        Head = headSha ?? "working-tree",
        Paths = paths,
        Source = source,
        Files = immutable.ToDictionary(f => f, f => FileDigest(Path.Combine(outDir, f)))
    }, json));
    Console.WriteLine($"files={files.Length} symbols={symbols.Count} reviewers={roles.Length} unmapped={unmapped.Length} out={outDir}");
    return 0;
}

Dictionary<string, string> BlobContents(string root, string[] shas)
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
    var stream = new BufferedStream(process.StandardOutput.BaseStream);
    var result = new Dictionary<string, string>();
    foreach (var sha in shas)
    {
        var header = new StringBuilder();
        for (int b; (b = stream.ReadByte()) != '\n';)
            header.Append(b < 0 ? throw new IOException("git cat-file ended early") : (char)b);
        var bytes = new byte[int.Parse(header.ToString().Split(' ')[2])];
        stream.ReadExactly(bytes);
        stream.ReadByte();
        result[sha] = new StreamReader(new MemoryStream(bytes)).ReadToEnd();
    }
    writer.Wait();
    process.WaitForExit();
    return result;
}

List<string> ValidateResult(JsonObject result, string role, JsonObject manifest, JsonObject seal, HashSet<string> known, bool requireComplete)
{
    var errors = new List<string>();
    var expectedFiles = Items(manifest["files"]).Select(Text).ToHashSet(StringComparer.Ordinal);
    var expectedSymbols = Items(manifest["symbols"]).Select(s => Text(s["id"])).ToHashSet(StringComparer.Ordinal);
    var status = Text(result["status"]);
    if (Text(result["role"]) != role) errors.Add("role does not match the file name");
    if (status is not ("findings" or "none" or "not-applicable" or "blocked" or "in-progress")) errors.Add("unknown status");
    if (requireComplete && status is ("in-progress" or "blocked")) errors.Add("review is " + status);
    if (status is ("blocked" or "not-applicable") && Text(result["reason"]) == "") errors.Add("status requires a reason");
    var seenFiles = new HashSet<string>(StringComparer.Ordinal);
    var seenSymbols = new HashSet<string>(StringComparer.Ordinal);
    var count = 0;
    if (result["batches"] is not JsonArray batches) { errors.Add("batches must be an array"); return errors; }
    foreach (var item in batches)
    {
        if (item is not JsonObject batch) { errors.Add("batch must be an object"); continue; }
        foreach (var field in new[] { "files", "reviewed", "findings" })
            if (batch[field] is not JsonArray) errors.Add($"batch {field} must be an array");
        foreach (var (field, allowed, seen) in new[] {
            ("files", expectedFiles, seenFiles), ("reviewed", expectedSymbols, seenSymbols) })
        {
            if (batch[field] is not JsonArray values) continue;
            foreach (var value in values)
            {
                var name = Text(value);
                if (name == "" || !allowed.Contains(name)) errors.Add($"unknown or invalid {field}: {name}");
                else seen.Add(name);
            }
        }
        if (batch["openQuestions"] is not null && batch["openQuestions"] is not JsonArray)
            errors.Add("batch openQuestions must be an array");
        if (batch["openQuestions"] is JsonArray questions)
            foreach (var question in questions)
                if (Text(question) == "" || requireComplete) errors.Add("unresolved or invalid question: " + Text(question));
        if (batch["findings"] is not JsonArray findings) continue;
        foreach (var value in findings)
        {
            count++;
            if (value is not JsonObject finding) { errors.Add("finding must be an object"); continue; }
            string[] required = ["symbol", "impact", "evidence", "evidenceRevision", "compatibility", "fix", "verification", "verificationStatus", "guideline"];
            if (required.Any(k => Text(finding[k]) == "")) { errors.Add("finding needs " + string.Join(", ", required)); continue; }
            if (!known.Contains(Text(finding["symbol"]))) errors.Add("unknown finding symbol: " + Text(finding["symbol"]));
            if (Text(finding["compatibility"]) is not ("source" or "binary" or "behavior" or "design")) errors.Add("invalid compatibility");
            if (Text(finding["verificationStatus"]) != "not-run") errors.Add("verification status must be not-run; execution is not verified by this tool");
            if (!Uri.TryCreate(Text(finding["guideline"]), UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http"))
                errors.Add("invalid guideline URL");
            var revision = Text(finding["evidenceRevision"]);
            var match = Regex.Match(Text(finding["evidence"]), @"^(.+):([1-9][0-9]*)$");
            if (!match.Success || revision is not ("base" or "head"))
            {
                errors.Add("evidence must be path:line with base or head revision");
                continue;
            }
            var relative = match.Groups[1].Value;
            var root = Text(seal["root"]);
            var full = Path.GetFullPath(relative, root);
            if (Path.IsPathRooted(relative) || !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                errors.Add("evidence path is outside repository");
                continue;
            }
            try
            {
                var commit = revision == "base" ? Text(manifest["base"]) : Text(manifest["head"]);
                var content = commit == "working-tree" ? File.ReadAllText(full) : Git(root, "show", $"{commit}:{relative}");
                var lines = content.Length == 0 ? 0 : content.Count(c => c == '\n') + (content.EndsWith('\n') ? 0 : 1);
                if (!int.TryParse(match.Groups[2].Value, out var line) || line > lines) errors.Add("evidence line is out of bounds");
            }
            catch (Exception e) when (e is IOException or InvalidOperationException)
            {
                errors.Add("evidence cannot be read: " + e.Message);
            }
        }
    }
    if (status is "findings" or "none" or "not-applicable")
        if ((status == "findings") != (count > 0)) errors.Add("status contradicts findings");
    if (requireComplete)
    {
        var missingFiles = expectedFiles.Except(seenFiles).ToArray();
        var missingSymbols = expectedSymbols.Except(seenSymbols).ToArray();
        if (missingFiles.Length > 0) errors.Add("unreviewed files: " + string.Join(", ", missingFiles));
        if (missingSymbols.Length > 0) errors.Add("unreviewed symbols: " + string.Join(", ", missingSymbols));
    }
    return errors;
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
    var result = JsonNode.Parse(bytes) as JsonObject ?? throw new JsonException("checkpoint must be an object");
    errors = ValidateResult(result, role, manifest, seal, known,
        Text(result["status"]) is "findings" or "none" or "not-applicable");
    if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors));
    var target = Path.Combine(run, "findings", role + ".json");
    var lockPath = Path.Combine(run, "findings", "." + role + ".lock");
    using var roleLock = new FileStream(lockPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
    try
    {
        if (File.Exists(target))
        {
            var previous = JsonNode.Parse(File.ReadAllText(target)) as JsonObject
                ?? throw new JsonException("previous checkpoint is invalid; preserved without replacement");
            var oldBatches = Items(previous["batches"]);
            var newBatches = Items(result["batches"]);
            if (oldBatches.Length > newBatches.Length) throw new InvalidOperationException("checkpoint cannot remove earlier batches");
            for (var i = 0; i < oldBatches.Length; i++)
            {
                var oldBatch = (JsonObject)oldBatches[i].DeepClone();
                var newBatch = (JsonObject)newBatches[i].DeepClone();
                oldBatch.Remove("openQuestions");
                newBatch.Remove("openQuestions");
                if (!JsonNode.DeepEquals(oldBatch, newBatch)) throw new InvalidOperationException("checkpoint cannot rewrite earlier batches");
            }
        }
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

int Merge()
{
    var outDir = RunDir();
    JsonNode Read(string file) => JsonNode.Parse(File.ReadAllText(Path.Combine(outDir, file)))!;
    int FailRun(IEnumerable<string> errors)
    {
        File.WriteAllText(Path.Combine(outDir, "merged.json"), JsonSerializer.Serialize(new
        {
            Complete = false, Scope = "artifact-validation-only", OrchestrationVerified = false,
            Gaps = errors.Select(e => new { Role = "run", Reason = e }),
            Coverage = roles.Select(role => new { Role = role, Status = "unverified" }),
            Findings = Array.Empty<object>()
        }, json));
        return 2;
    }
    JsonObject seal;
    try { seal = ReadSeal(outDir); }
    catch (Exception e) when (e is IOException or JsonException)
    {
        return FailRun(["invalid or missing run seal: " + e.Message]);
    }
    var sealErrors = CheckSeal(outDir, seal);
    if (sealErrors.Count > 0) return FailRun(sealErrors);
    var manifest = Read("manifest.json");
    var known = File.ReadLines(Path.Combine(outDir, "api-index.txt")).Select(l => l.Split('\t')[0])
        .Concat(Items(manifest["symbols"]).Select(s => Text(s["id"]))).ToHashSet();
    var gaps = new List<object>();
    var found = new List<(string Role, JsonObject Finding)>();
    var expectedFiles = Items(manifest["files"]).Select(Text).ToHashSet(StringComparer.Ordinal);
    var expectedSymbols = Items(manifest["symbols"]).Select(s => Text(s["id"])).ToHashSet(StringComparer.Ordinal);
    var coverage = new List<object>();

    foreach (var role in roles)
    {
        void Gap(string reason) => gaps.Add(new { Role = role, Reason = reason });
        var file = Path.Combine(outDir, "findings", $"{role}.json");
        if (!File.Exists(file))
        {
            Gap("missing result");
            coverage.Add(new { Role = role, Status = "missing", Batches = 0, ReviewedFiles = 0, TotalFiles = expectedFiles.Count, ReviewedSymbols = 0, TotalSymbols = expectedSymbols.Count });
            continue;
        }
        JsonObject result;
        try { result = JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? throw new JsonException("not an object"); }
        catch (JsonException e)
        {
            Gap("invalid JSON: " + e.Message);
            coverage.Add(new { Role = role, Status = "invalid", Batches = 0, ReviewedFiles = 0, TotalFiles = expectedFiles.Count, ReviewedSymbols = 0, TotalSymbols = expectedSymbols.Count });
            continue;
        }

        var status = Text(result["status"]);
        var receipt = Path.Combine(outDir, "receipts", role + ".json");
        try
        {
            var attestation = JsonNode.Parse(File.ReadAllText(receipt)) as JsonObject;
            var archive = Text(attestation?["archive"]);
            var archived = Path.Combine(outDir, "history", role, archive);
            if (Text(attestation?["role"]) != role || Text(attestation?["hash"]) != FileDigest(file)
                || archive == "" || Path.GetFileName(archive) != archive
                || !File.Exists(archived) || FileDigest(archived) != FileDigest(file))
                Gap("checkpoint receipt does not match result");
        }
        catch (Exception e) when (e is IOException or JsonException)
        {
            Gap("missing or invalid checkpoint receipt: " + e.Message);
        }
        foreach (var error in ValidateResult(result, role, (JsonObject)manifest, seal, known, true)) Gap(error);
        var reviewedFiles = new HashSet<string>(StringComparer.Ordinal);
        var reviewedSymbols = new HashSet<string>(StringComparer.Ordinal);
        foreach (var batch in Items(result["batches"]))
        {
            if (batch is not JsonObject) continue;
            reviewedFiles.UnionWith(Items(batch["files"]).Select(Text));
            reviewedSymbols.UnionWith(Items(batch["reviewed"]).Select(Text));
            foreach (var item in Items(batch["findings"]))
            {
                if (item is JsonObject finding) found.Add((role, finding));
            }
        }
        coverage.Add(new
        {
            Role = role,
            Status = status,
            Batches = Items(result["batches"]).Length,
            ReviewedFiles = reviewedFiles.Intersect(expectedFiles).Count(),
            TotalFiles = expectedFiles.Count,
            ReviewedSymbols = reviewedSymbols.Intersect(expectedSymbols).Count(),
            TotalSymbols = expectedSymbols.Count
        });
    }

    var merged = found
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

    sealErrors = CheckSeal(outDir, seal);
    if (sealErrors.Count > 0) return FailRun(sealErrors);
    File.WriteAllText(Path.Combine(outDir, "merged.json"), JsonSerializer.Serialize(new
    {
        Complete = gaps.Count == 0,
        Scope = "artifact-validation-only",
        OrchestrationVerified = false,
        Gaps = gaps,
        Coverage = coverage,
        Findings = merged,
        UnmappedFiles = manifest["unmappedFiles"],
        OtherChangedFiles = manifest["otherChangedFiles"]
    }, json));
    Console.WriteLine($"complete={(gaps.Count == 0).ToString().ToLowerInvariant()} findings={merged.Length} gaps={gaps.Count}");
    return gaps.Count == 0 ? 0 : 2;
}

record Decl(string Id, string Type, string Name, string File, int Line, string Signature, string Body,
    SimpleNameSyntax[] Refs, SyntaxNode[] Nodes, string[] Modifiers, bool IsType)
{
    public bool Public { get; set; }
    public bool Private { get; set; }
    public HashSet<string> Files { get; init; } = [File];
}

// Binds names against the repository's own source so that unrelated members sharing a name are not callers.
class CallGraph
{
    readonly CSharpCompilation compilation;
    readonly ILookup<string, (Decl Decl, SimpleNameSyntax Node)> references;
    readonly ILookup<string, Decl> declarations;
    readonly Dictionary<SyntaxTree, SemanticModel> models = [];

    public CallGraph(IEnumerable<SyntaxNode> roots, Dictionary<string, Decl> decls, CSharpParseOptions options)
    {
        var implicitUsings = string.Concat(new[] { "", ".Collections.Generic", ".IO", ".Linq", ".Net.Http", ".Threading", ".Threading.Tasks" }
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
        for (var m = (symbol as IMethodSymbol)?.OverriddenMethod; m is not null; m = m.OverriddenMethod) yield return m.OriginalDefinition;
        for (var p = (symbol as IPropertySymbol)?.OverriddenProperty; p is not null; p = p.OverriddenProperty) yield return p.OriginalDefinition;
        if (symbol is INamedTypeSymbol || symbol.ContainingType is not { } type) yield break;
        foreach (var contract in type.AllInterfaces.SelectMany(i => i.GetMembers()))
            if (!contract.DeclaringSyntaxReferences.IsEmpty
                && SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(contract), symbol))
                yield return contract.OriginalDefinition;
    }

    IEnumerable<ISymbol> Bound(SimpleNameSyntax node)
    {
        SyntaxNode name = node;
        while (name.Parent is QualifiedNameSyntax q && q.Right == name || name.Parent is AliasQualifiedNameSyntax) name = name.Parent;
        SyntaxNode[] nodes = name.Parent is ObjectCreationExpressionSyntax creation && creation.Type == name ? [node, creation] : [node];
        foreach (var candidate in nodes)
        {
            var info = Model(candidate).GetSymbolInfo(candidate);
            foreach (var symbol in info.Symbol is { } s ? [s] : info.CandidateSymbols.AsEnumerable())
                yield return (symbol is IMethodSymbol { ReducedFrom: { } extension } ? extension : symbol).OriginalDefinition;
        }
    }

    public IEnumerable<Decl> Callers(Decl helper)
    {
        // Removed helpers only exist in base trees, so they have no symbol and rely on the fallback.
        var targets = helper.Nodes.Where(n => compilation.ContainsSyntaxTree(n.SyntaxTree))
            .Select(n => Model(n).GetDeclaredSymbol(n)).OfType<ISymbol>()
            .SelectMany(Reachable).ToHashSet(SymbolEqualityComparer.Default);
        // Names that fail to bind (external packages are not loaded) still count when they can only mean this helper.
        var unambiguous = declarations[helper.Name].Count() <= 1;
        foreach (var (caller, node) in references[helper.Name])
        {
            if (caller.Id == helper.Id) continue;
            var bound = Bound(node).ToArray();
            if (bound.Length > 0 ? bound.Any(targets.Contains)
                : unambiguous && (!helper.Private || caller.Type == helper.Type))
                yield return caller;
        }
    }
}

record Symbol(string Id, string Change, string Type, string Name, string File, int Line,
    string? Before, string? After, string? Via = null)
{
    public string[] Overloads { get; set; } = [];
}

static class Extract
{
    static string Tokens(params IEnumerable<SyntaxNode?> nodes) =>
        string.Join(' ', nodes.OfType<SyntaxNode>().SelectMany(n => n.DescendantTokens()).Select(t => t.Text).Where(t => t != ""));

    static string Words(params string[] parts) => string.Join(' ', parts.Where(p => p != ""));

    static string Compact(SyntaxNode node) => string.Concat(node.DescendantTokens().Select(t => t.Text));

    static string Modifiers(SyntaxTokenList modifiers) =>
        string.Join(' ', modifiers.Select(m => m.Text).Where(m => m is not ("partial" or "async")));

    static string Parameters(BaseParameterListSyntax? list) => string.Join(',', list?.Parameters.Select(p =>
        string.Concat(p.Modifiers.Select(m => m.Text).Where(m => m is "ref" or "out" or "in").Select(m => m + " "))
        + (p.Type is null ? "" : Compact(p.Type))) ?? []);

    public static Dictionary<string, Decl> Api(IEnumerable<(string Path, SyntaxNode Root)> files)
    {
        var decls = new Dictionary<string, Decl>(StringComparer.Ordinal);

        void Add(Decl decl)
        {
            if (!decls.TryGetValue(decl.Id, out var other)) { decls[decl.Id] = decl; return; }
            string Union(string a, string b) => string.Join(" | ", new[] { a, b }.SelectMany(x => x.Split(" | ")).Distinct().Order(StringComparer.Ordinal));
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

        foreach (var (path, root) in files)
        {
            void Declare(string id, string type, string name, SyntaxNode node, string signature, SyntaxTokenList modifiers,
                bool isType, params IEnumerable<SyntaxNode?> body)
            {
                var parts = body.OfType<SyntaxNode>().ToArray();
                var refs = parts.SelectMany(p => p.DescendantNodesAndSelf().OfType<SimpleNameSyntax>()).ToArray();
                Add(new Decl(id, type, name, path, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                    signature, Tokens(parts), refs, [node], modifiers.Select(m => m.Text).ToArray(), isType));
            }

            void Visit(SyntaxNode node, string scope)
            {
                string Qualify(string name) => scope == "" ? name : $"{scope}.{name}";
                switch (node)
                {
                    case BaseNamespaceDeclarationSyntax ns:
                        foreach (var member in ns.Members) Visit(member, Qualify(Compact(ns.Name)));
                        break;
                    case TypeDeclarationSyntax t:
                    {
                        var arity = t.TypeParameterList?.Parameters.Count ?? 0;
                        var id = Qualify(t.Identifier.Text + (arity > 0 ? $"`{arity}" : ""));
                        var signature = Words(Tokens(t.AttributeLists), Modifiers(t.Modifiers), t.Keyword.Text,
                            (t as RecordDeclarationSyntax)?.ClassOrStructKeyword.Text ?? "", t.Identifier.Text,
                            Tokens(t.TypeParameterList, t.ParameterList, t.BaseList), Tokens(t.ConstraintClauses));
                        Declare(id, id, t.Identifier.Text, t, signature, t.Modifiers, true);
                        if (t.ParameterList is not null)
                            Declare($"{id}.#ctor({Parameters(t.ParameterList)})", id, t.Identifier.Text, t,
                                "public " + Tokens(t.ParameterList), SyntaxFactory.TokenList(SyntaxFactory.Token(SyntaxKind.PublicKeyword)), false);
                        foreach (var member in t.Members) Visit(member, id);
                        break;
                    }
                    case EnumDeclarationSyntax e:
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
                        break;
                    }
                    case DelegateDeclarationSyntax d:
                    {
                        var arity = d.TypeParameterList?.Parameters.Count ?? 0;
                        var id = Qualify(d.Identifier.Text + (arity > 0 ? $"`{arity}" : ""));
                        Declare(id, id, d.Identifier.Text, d, Tokens(d), d.Modifiers, true);
                        break;
                    }
                    case MethodDeclarationSyntax m:
                    {
                        var prefix = m.ExplicitInterfaceSpecifier is { } x ? Compact(x) : "";
                        var arity = m.TypeParameterList?.Parameters.Count ?? 0;
                        Declare($"{scope}.{prefix}{m.Identifier.Text}{(arity > 0 ? $"`{arity}" : "")}({Parameters(m.ParameterList)})",
                            scope, m.Identifier.Text, m,
                            Words(Tokens(m.AttributeLists), Modifiers(m.Modifiers), Tokens(m.ReturnType, m.ExplicitInterfaceSpecifier),
                                m.Identifier.Text, Tokens(m.TypeParameterList, m.ParameterList), Tokens(m.ConstraintClauses)),
                            m.Modifiers, false, m.Body, m.ExpressionBody);
                        break;
                    }
                    case ConstructorDeclarationSyntax c:
                    {
                        var isStatic = c.Modifiers.Any(SyntaxKind.StaticKeyword);
                        Declare($"{scope}.{(isStatic ? "#cctor" : "#ctor")}({Parameters(c.ParameterList)})", scope, c.Identifier.Text, c,
                            Words(Tokens(c.AttributeLists), Modifiers(c.Modifiers), Tokens(c.ParameterList)),
                            c.Modifiers, false, c.Initializer, c.Body, c.ExpressionBody);
                        break;
                    }
                    case OperatorDeclarationSyntax o:
                        Declare($"{scope}.operator {o.OperatorToken.Text}({Parameters(o.ParameterList)})", scope, "operator " + o.OperatorToken.Text, o,
                            Words(Modifiers(o.Modifiers), Tokens(o.ReturnType, o.ParameterList)), o.Modifiers, false, o.Body, o.ExpressionBody);
                        break;
                    case ConversionOperatorDeclarationSyntax c:
                        Declare($"{scope}.{c.ImplicitOrExplicitKeyword.Text} operator {Compact(c.Type)}({Parameters(c.ParameterList)})", scope, "conversion", c,
                            Words(Modifiers(c.Modifiers), c.ImplicitOrExplicitKeyword.Text, Tokens(c.Type, c.ParameterList)), c.Modifiers, false, c.Body, c.ExpressionBody);
                        break;
                    case BasePropertyDeclarationSyntax p:
                    {
                        var (name, parameters, expression, initializer) = p switch
                        {
                            PropertyDeclarationSyntax x => (x.Identifier.Text, (BracketedParameterListSyntax?)null, x.ExpressionBody, (SyntaxNode?)x.Initializer),
                            IndexerDeclarationSyntax x => ("this[]", x.ParameterList, x.ExpressionBody, null),
                            EventDeclarationSyntax x => (x.Identifier.Text, null, (ArrowExpressionClauseSyntax?)null, null),
                            _ => ("", null, null, null)
                        };
                        var prefix = p.ExplicitInterfaceSpecifier is { } e ? Compact(e) : "";
                        var accessors = p.AccessorList?.Accessors;
                        var headers = accessors is null ? "get" : string.Join("; ", accessors.Value.Select(a =>
                            Words(Tokens(a.AttributeLists), Modifiers(a.Modifiers), a.Keyword.Text)));
                        Declare($"{scope}.{prefix}{name}{(parameters is null ? "" : $"({Parameters(parameters)})")}", scope, name, p,
                            Words(Tokens(p.AttributeLists), Modifiers(p.Modifiers), Tokens(p.Type, p.ExplicitInterfaceSpecifier), name,
                                Tokens(parameters), "{", headers, "}"),
                            p.Modifiers, false,
                            [expression, initializer, .. accessors?.SelectMany(a => new SyntaxNode?[] { a.Body, a.ExpressionBody }) ?? []]);
                        break;
                    }
                    case BaseFieldDeclarationSyntax f:
                        foreach (var v in f.Declaration.Variables)
                        {
                            var isConst = f.Modifiers.Any(SyntaxKind.ConstKeyword);
                            Declare($"{scope}.{v.Identifier.Text}", scope, v.Identifier.Text, v,
                                Words(Tokens(f.AttributeLists), Modifiers(f.Modifiers), f is EventFieldDeclarationSyntax ? "event" : "",
                                    Tokens(f.Declaration.Type), v.Identifier.Text, isConst ? Tokens(v.Initializer) : ""),
                                f.Modifiers, false, v.Initializer);
                        }
                        break;
                }
            }

            foreach (var member in ((CompilationUnitSyntax)root).Members) Visit(member, "");
        }

        // Compilers add a parameterless constructor until the first explicit one appears.
        var constructed = decls.Values.Where(d => d.Id.StartsWith(d.Type + ".#ctor(")).Select(d => d.Type).ToHashSet();
        foreach (var type in decls.Values.Where(d => d.IsType).ToArray())
        {
            var isClass = Regex.IsMatch(type.Signature, @"\b(class|record)\b") && !Regex.IsMatch(type.Signature, @"\brecord struct\b");
            if (!isClass || type.Modifiers.Contains("static") || constructed.Contains(type.Id)) continue;
            var access = type.Modifiers.Contains("abstract") ? "protected" : "public";
            decls[type.Id + ".#ctor()"] = new Decl(type.Id + ".#ctor()", type.Id, type.Name, type.File, type.Line, access, "", [], [], [access], false)
            {
                Files = type.Files
            };
        }

        // Parents first: a member is visible only when every containing type is.
        foreach (var decl in decls.Values.OrderBy(d => d.IsType ? d.Id.Length : int.MaxValue))
        {
            var split = decl.IsType ? decl.Id.LastIndexOf('.') : -1;
            var parentId = decl.IsType ? (split < 0 ? "" : decl.Id[..split]) : decl.Type;
            decls.TryGetValue(parentId, out var parent);
            var inInterface = parent is not null && Regex.IsMatch(parent.Signature, @"\binterface\b");
            var exposed = decl.Modifiers.Contains("public")
                || (decl.Modifiers.Contains("protected") && !decl.Modifiers.Contains("private"));
            var implicitlyPublic = (inInterface && !decl.Modifiers.Any(m => m is "private" or "internal"))
                || (!decl.IsType && Regex.IsMatch(decl.Id[decl.Type.Length..], @"^\.[\w<>,]+\.[\w]"));
            decl.Public = (exposed || implicitlyPublic) && (parent is null || parent.Public) && !decl.Id.Contains(".#cctor(");
            decl.Private = !decl.IsType && !decl.Public && !decl.Modifiers.Any(m => m is "internal" or "protected" or "public");
        }
        return decls;
    }
}
