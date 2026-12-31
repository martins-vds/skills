using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace ApiReview.Tests;

public sealed class ApiReviewTests
{
    private static readonly string[] Roles =
        ["naming", "types", "members", "extensibility", "exceptions", "usage", "patterns"];
    private static readonly string[] NamingAndUsage = ["naming", "usage"];

    [Fact]
    public void DocumentedFileAppCommandReceivesArgumentsFromScriptsDirectory()
    {
        var scripts = Path.GetFullPath("../../../../", AppContext.BaseDirectory);
        if (!File.Exists(Path.Combine(scripts, "api_review.cs")))
            scripts = Path.Combine(scripts, "scripts");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = scripts,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in new[] { "run", "api_review.cs", "--", "checkpoint", "--run", ".", "--role", "invalid" })
            start.ArgumentList.Add(argument);
        start.Environment["DOTNET_ROLL_FORWARD"] = "Major";
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.Equal(1, process.ExitCode);
        Assert.Contains("unknown role: invalid", error, StringComparison.Ordinal);
        Assert.DoesNotContain("appears to be a file-based app", output, StringComparison.Ordinal);
    }

    [Fact]
    public void UnknownCommandReportsUsage()
    {
        using var repo = new TestRepository();

        var result = TestRepository.Run("not-a-command");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("usage: discover", result.StandardError, StringComparison.Ordinal);
        Assert.Contains("merge --run", result.StandardError, StringComparison.Ordinal);
        Assert.Contains("checkpoint --run", result.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingCommandReportsUsage()
    {
        using var repo = new TestRepository();

        var result = TestRepository.Run();

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("usage: discover", result.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingOptionValuesReportTheRequiredOption()
    {
        using var repo = new TestRepository();

        var noRun = TestRepository.Run("checkpoint");
        var noRole = TestRepository.Run("checkpoint", "--run", repo.Root, "--role");

        Assert.Equal(1, noRun.ExitCode);
        Assert.Contains("--run is required", noRun.StandardError, StringComparison.Ordinal);
        Assert.Equal(1, noRole.ExitCode);
        Assert.Contains("--role is required", noRole.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckpointRejectsUnknownRoleBeforeReadingRunFiles()
    {
        using var repo = new TestRepository();

        var result = TestRepository.Run("checkpoint", "--run", repo.Root, "--role", "unknown");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("unknown role: unknown", result.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void RelativeRunPathUsesExplicitRepositoryDirectory()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var relativeRun = Path.GetRelativePath(repo.Root, run);
        var previousDirectory = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = Path.GetTempPath();
            var command = TestRepository.Run("merge", "--run", relativeRun, "--repo", repo.Root);

            Assert.Equal(2, command.ExitCode);
            Assert.Contains("complete=false", command.StandardOutput, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(run, "merged.json")));
        }
        finally { Environment.CurrentDirectory = previousDirectory; }
    }

    [Fact]
    public void DiscoveryFailureDoesNotPublishRunDirectory()
    {
        using var repo = new TestRepository();

        var result = TestRepository.Run("discover", "--base", "HEAD", "--brief", "missing.md", "--path", "src");

        Assert.Equal(1, result.ExitCode);
        Assert.Empty(Directory.GetDirectories(Path.Combine(repo.Root, ".api-review")));
    }

    [Fact]
    public void DiscoveryReportsFailedGitCommandForInvalidBase()
    {
        using var repo = new TestRepository();

        var result = TestRepository.Run("discover", "--base", "missing-ref");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("git merge-base missing-ref HEAD:", result.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveryCapturesChangedPublicMembersAndAffectedCallers()
    {
        using var repo = new TestRepository();

        var run = repo.Discover();
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(run, "manifest.json")))!.AsObject();
        var changes = manifest["symbols"]!.AsArray()
            .ToDictionary(symbol => symbol!["id"]!.GetValue<string>(), symbol => symbol!["change"]!.GetValue<string>());

        Assert.Equal("body", changes["Sample.Api.Run(int)"]);
        Assert.Equal("added", changes["Sample.Api.Added(int)"]);
        Assert.Contains("src/Api.cs", manifest["files"]!.AsArray().Select(file => file!.GetValue<string>()));
        Assert.Contains("Run", File.ReadAllText(Path.Combine(run, "api-index.txt")), StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveryWithExplicitHeadIgnoresLaterWorkingTreeChanges()
    {
        using var repo = new TestRepository();
        repo.Commit("reviewed head");
        repo.Write("src/Api.cs", "namespace Dirty; public class OnlyInWorkingTree {}");

        var command = TestRepository.Run("discover", "--base", "HEAD~1", "--head", "HEAD",
            "--brief", Path.Combine(repo.Root, "brief.md"),
            "--checklists", Path.GetFullPath("../../../../references", AppContext.BaseDirectory), "--path", "src");

        Assert.Equal(0, command.ExitCode);
        var run = command.StandardOutput.Split("out=", StringSplitOptions.RemoveEmptyEntries).Last().Trim();
        var manifest = ReadObject(Path.Combine(run, "manifest.json"));
        Assert.NotEqual("working-tree", manifest["head"]!.GetValue<string>());
        var symbols = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>()).ToArray();
        Assert.Contains("Sample.Api.Added(int)", symbols);
        Assert.DoesNotContain("Dirty.OnlyInWorkingTree", symbols);
    }

    [Fact]
    public void DiscoveryDistinguishesParameterPassingModesInPublicContracts()
    {
        using var repo = new TestRepository();
        repo.Write("src/PassingModes.cs", """
            namespace PassingModes;
            public class Api
            {
                public void Update(ref int input, out int output, in int limit) { output = input; }
            }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var ids = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>());

        Assert.Contains("PassingModes.Api.Update(ref int,out int,in int)", ids);
    }

    [Fact]
    public void DiscoveryIncludesProtectedButNotPrivateProtectedContracts()
    {
        using var repo = new TestRepository();
        repo.Write("src/Visibility.cs", """
            namespace Visibility;
            public class Api
            {
                protected void Extensible() {}
                private protected void AssemblyOnly() {}
            }
            public interface IContract
            {
                void PublicMember();
                internal void AssemblyMember();
            }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var ids = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>()).ToArray();

        Assert.Contains("Visibility.Api.Extensible()", ids);
        Assert.DoesNotContain("Visibility.Api.AssemblyOnly()", ids);
        Assert.Contains("Visibility.IContract.PublicMember()", ids);
        Assert.DoesNotContain("Visibility.IContract.AssemblyMember()", ids);
    }

    [Fact]
    public void DiscoveryExcludesStaticConstructorsFromPublicSurface()
    {
        using var repo = new TestRepository();
        repo.Write("src/StaticConstructor.cs", """
            namespace Initialization;
            public class Api { static Api() {} public Api() {} }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var ids = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>()).ToArray();

        Assert.Contains("Initialization.Api.#ctor()", ids);
        Assert.DoesNotContain("Initialization.Api.#cctor()", ids);
    }

    [Fact]
    public void DiscoveryExtractsNestedTypesAndDifferentMemberKinds()
    {
        using var repo = new TestRepository();
        repo.Write("src/Surface.cs", """
            namespace Surface;
            public class Container<T>
            {
                public const int Limit = 1;
                public event System.Action? Changed;
                public int Value { get; set; }
                public int this[int index] => index;
                public static Container<T> operator +(Container<T> x, Container<T> y) => x;
                public class Nested { public void Run() {} }
            }
            public enum Color { Red, Blue }
            public delegate void Handler(int value);
            """);

        var run = repo.Discover();
        var manifest = ReadObject(Path.Combine(run, "manifest.json"));
        var symbols = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>()).ToHashSet();

        Assert.Subset(symbols, new HashSet<string>
        {
            "Surface.Container`1", "Surface.Container`1.Limit", "Surface.Container`1.Changed",
            "Surface.Container`1.Value", "Surface.Container`1.this[](int)",
            "Surface.Container`1.operator +(Container<T>,Container<T>)", "Surface.Container`1.Nested",
            "Surface.Container`1.Nested.Run()", "Surface.Color.Red", "Surface.Color.Blue", "Surface.Handler"
        });
    }

    [Fact]
    public void DiscoveryExtractsBlockNamespacesStructsAndCustomEvents()
    {
        using var repo = new TestRepository();
        repo.Write("src/Legacy.cs", """
            namespace Legacy
            {
                public struct Value { public int Amount; }
                public class Events
                {
                    public event System.Action Changed { add {} remove {} }
                }
            }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var symbols = manifest["symbols"]!.AsArray().Select(s => s!["id"]!.GetValue<string>()).ToHashSet();

        Assert.Subset(symbols, new HashSet<string>
        {
            "Legacy.Value", "Legacy.Value.Amount", "Legacy.Events.Changed"
        });
    }

    [Fact]
    public void DiscoveryMergesPartialDeclarationsAndTracksChangesInEitherFile()
    {
        using var repo = new TestRepository();
        repo.Write("src/PartialA.cs", "namespace Partial; public partial class Widget { public void First() {} }");
        repo.Write("src/PartialB.cs", "namespace Partial; public partial class Widget { public void Second() {} }");
        repo.Commit("partial baseline");
        repo.Write("src/PartialB.cs", "namespace Partial; public partial class Widget { public void Second() { throw null; } }");

        var run = repo.Discover();
        var manifest = ReadObject(Path.Combine(run, "manifest.json"));
        var symbols = manifest["symbols"]!.AsArray()
            .ToDictionary(s => s!["id"]!.GetValue<string>(), s => s!["change"]!.GetValue<string>());

        Assert.Equal("body", symbols["Partial.Widget.Second()"]);
        Assert.DoesNotContain("Partial.Widget.First()", symbols.Keys);
        Assert.Contains("src/PartialB.cs", manifest["files"]!.AsArray().Select(f => f!.GetValue<string>()));
        var index = File.ReadAllText(Path.Combine(run, "api-index.txt"));
        Assert.Equal(1, index.Split('\n').Count(line => line.StartsWith("Partial.Widget\t", StringComparison.Ordinal)));
    }

    [Fact]
    public void DiscoveryReportsPublicSurfaceChangesButNotFormattingOrPrivateMembers()
    {
        using var repo = new TestRepository();
        repo.Write("src/SurfaceChanges.cs", """
            namespace Changes;
            public class Api { public void Connect(int timeout) {} public void Old() {} public void Same() {} private int count; }
            internal class Hidden { public void Run(int x) {} }
            """);
        repo.Commit("surface baseline");
        repo.Write("src/SurfaceChanges.cs", """
            namespace Changes;
            public class Api { public void Connect(int timeoutSeconds) {} public void Added() {} public void Same() { } private long total; }
            internal class Hidden { public void Run(int y) {} }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var changes = manifest["symbols"]!.AsArray()
            .Where(s => s!["id"]!.GetValue<string>().StartsWith("Changes.", StringComparison.Ordinal))
            .ToDictionary(s => s!["id"]!.GetValue<string>(), s => s!["change"]!.GetValue<string>());

        Assert.Equal(3, changes.Count);
        Assert.Equal("signature", changes["Changes.Api.Connect(int)"]);
        Assert.Equal("removed", changes["Changes.Api.Old()"]);
        Assert.Equal("added", changes["Changes.Api.Added()"]);
    }

    [Fact]
    public void DiscoveryReportsRemovalOfTheImplicitConstructor()
    {
        using var repo = new TestRepository();
        repo.Write("src/Constructor.cs", "namespace Constructors; public class Api {}");
        repo.Commit("constructor baseline");
        repo.Write("src/Constructor.cs", "namespace Constructors; public class Api { public Api(int value) {} }");

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var changes = manifest["symbols"]!.AsArray()
            .ToDictionary(s => s!["id"]!.GetValue<string>(), s => s!["change"]!.GetValue<string>());

        Assert.Equal("removed", changes["Constructors.Api.#ctor()"]);
        Assert.Equal("added", changes["Constructors.Api.#ctor(int)"]);
    }

    [Fact]
    public void DiscoveryTracesTransitiveHelpersAcrossFiles()
    {
        using var repo = new TestRepository();
        repo.Write("src/Caller.cs", "namespace Chain; public class Api { public void Run() => Step(); void Step() => Guard.Check(); }");
        repo.Write("src/Guard.cs", "namespace Chain; internal static class Guard { internal static void Check() {} }");
        repo.Commit("helper baseline");
        repo.Write("src/Guard.cs", "namespace Chain; internal static class Guard { internal static void Check() { throw null; } }");

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var caller = Assert.Single(manifest["symbols"]!.AsArray(), s => s!["id"]!.GetValue<string>() == "Chain.Api.Run()");

        Assert.Equal("helper", caller!["change"]!.GetValue<string>());
        Assert.Contains("Check", caller["via"]!.GetValue<string>(), StringComparison.Ordinal);
        Assert.Contains("src/Caller.cs", manifest["files"]!.AsArray().Select(f => f!.GetValue<string>()));
        Assert.Contains("src/Guard.cs", manifest["files"]!.AsArray().Select(f => f!.GetValue<string>()));
    }

    [Fact]
    public void DiscoveryLimitsUnboundPrivateHelperFallbackToItsDeclaringType()
    {
        using var repo = new TestRepository();
        repo.Write("src/RemovedHelper.cs", """
            namespace RemovedHelper;
            public class Api { public void Run() => Validate(); private void Validate() {} }
            public class Other { public void Run() => Validate(); }
            """);
        repo.Commit("helper baseline");
        repo.Write("src/RemovedHelper.cs", """
            namespace RemovedHelper;
            public class Api { public void Run() => Validate(); }
            public class Other { public void Run() => Validate(); }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var changes = manifest["symbols"]!.AsArray()
            .ToDictionary(s => s!["id"]!.GetValue<string>(), s => s!["change"]!.GetValue<string>());

        Assert.Equal("helper", changes["RemovedHelper.Api.Run()"]);
        Assert.DoesNotContain("RemovedHelper.Other.Run()", changes.Keys);
    }

    [Fact]
    public void DiscoveryTracesQualifiedConstructionOfChangedInternalType()
    {
        using var repo = new TestRepository();
        repo.Write("src/Qualified.cs", """
            namespace Qualified;
            internal sealed class Helper {}
            public class Api { public object Build() => new Qualified.Helper(); }
            """);
        repo.Commit("qualified baseline");
        repo.Write("src/Qualified.cs", """
            namespace Qualified;
            internal class Helper {}
            public class Api { public object Build() => new Qualified.Helper(); }
            """);

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var caller = Assert.Single(manifest["symbols"]!.AsArray(), s => s!["id"]!.GetValue<string>() == "Qualified.Api.Build()");

        Assert.Equal("helper", caller!["change"]!.GetValue<string>());
        Assert.Contains("Qualified.Helper", caller["via"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact]
    public void DiscoveryTracesInterfaceAndOverrideCallsWithoutConfusingUnrelatedNames()
    {
        using var repo = new TestRepository();
        const string initial = """
            namespace Trace;
            public interface IHook { void Run(); int Value { get; } }
            internal class Base : IHook
            {
                public virtual void Run() { }
                public virtual int Value => 0;
            }
            internal class Derived : Base
            {
                public override void Run() { }
                public override int Value => 0;
            }
            public class Other { public void Run() { } }
            public class Client
            {
                public void Call(IHook h) => h.Run();
                public int Read(IHook h) => h.Value;
                public void Unrelated(Other o) => o.Run();
            }
            """;
        repo.Write("src/Trace.cs", initial);
        repo.Commit("trace baseline");
        repo.Write("src/Trace.cs", initial
            .Replace("public override void Run() { }", "public override void Run() { throw null; }", StringComparison.Ordinal)
            .Replace("public override int Value => 0;", "public override int Value => 1;", StringComparison.Ordinal));

        var manifest = ReadObject(Path.Combine(repo.Discover(), "manifest.json"));
        var changes = manifest["symbols"]!.AsArray()
            .ToDictionary(s => s!["id"]!.GetValue<string>(), s => s!["change"]!.GetValue<string>());

        Assert.True(changes.ContainsKey("Trace.Client.Call(IHook)"), manifest.ToJsonString());
        Assert.Equal("helper", changes["Trace.Client.Call(IHook)"]);
        Assert.Equal("helper", changes["Trace.Client.Read(IHook)"]);
        Assert.DoesNotContain("Trace.Client.Unrelated(Other)", changes.Keys);
    }

    [Fact]
    public void MergeReportsMalformedEvidenceAsGapInsteadOfAborting()
    {
        using var repo = new TestRepository();
        repo.Write("src/contract.md", "updated\n");
        var run = repo.Discover();
        TestRepository.CheckpointNone(run, "naming");
        var file = Path.Combine(run, "findings", "naming.json");
        var result = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
        result["status"] = "findings";
        result["batches"]![0]!["findings"] = new JsonArray
        {
            new JsonObject
            {
                ["symbol"] = "Sample.Api.Run(int)",
                ["impact"] = "Invalid evidence must be reported as a gap.",
                ["evidence"] = "src/\0contract.md:1",
                ["evidenceRevision"] = "head",
                ["compatibility"] = "design",
                ["fix"] = "Reject invalid paths.",
                ["verification"] = "Merge the malformed result.",
                ["verificationStatus"] = "not-run",
                ["guideline"] = "https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/"
            }
        };
        SaveTamperedCheckpoint(run, "naming", result);

        var merge = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, merge.ExitCode);
        var merged = JsonNode.Parse(File.ReadAllText(Path.Combine(run, "merged.json")))!.AsObject();
        Assert.False(merged["complete"]!.GetValue<bool>());
        Assert.Contains(merged["gaps"]!.AsArray(), gap =>
            gap!["role"]!.GetValue<string>() == "naming"
            && gap["reason"]!.GetValue<string>().Contains("evidence path is invalid", StringComparison.Ordinal));
    }

    [Fact]
    public void CompleteReviewRequiresSevenMatchingCheckpoints()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        foreach (var role in Roles)
            TestRepository.CheckpointNone(run, role);

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(0, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.True(merged["complete"]!.GetValue<bool>());
        Assert.False(merged["orchestrationVerified"]!.GetValue<bool>());
        Assert.Empty(merged["gaps"]!.AsArray());
        Assert.Equal(Roles, merged["coverage"]!.AsArray().Select(c => c!["role"]!.GetValue<string>()));
        Assert.All(merged["coverage"]!.AsArray(), c =>
        {
            Assert.Equal(c!["totalFiles"]!.GetValue<int>(), c["reviewedFiles"]!.GetValue<int>());
            Assert.Equal(c["totalSymbols"]!.GetValue<int>(), c["reviewedSymbols"]!.GetValue<int>());
        });
    }

    [Fact]
    public void MissingReceiptAndChangedCheckpointRemainGaps()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        foreach (var role in Roles)
            TestRepository.CheckpointNone(run, role);
        File.Delete(Path.Combine(run, "receipts", "types.json"));
        File.AppendAllText(Path.Combine(run, "findings", "members.json"), " ");

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.False(merged["complete"]!.GetValue<bool>());
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "types" && g["reason"]!.GetValue<string>().Contains("receipt", StringComparison.Ordinal));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "members" && g["reason"]!.GetValue<string>().Contains("receipt", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("files-shape", "invalid run seal")]
    [InlineData("files-missing", "immutable file list differs")]
    [InlineData("paths-shape", "invalid run seal")]
    [InlineData("paths-null", "paths must be strings")]
    [InlineData("paths-empty", "paths must be strings")]
    [InlineData("paths-partial", "paths must be strings")]
    public void MergeFailsClosedForMalformedSeal(string mutation, string reason)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var path = Path.Combine(run, "seal.json");
        var seal = ReadObject(path);
        switch (mutation)
        {
            case "files-shape": seal["files"] = "invalid"; break;
            case "files-missing": seal["files"]!.AsObject().Remove("brief.md"); break;
            case "paths-shape": seal["paths"] = "invalid"; break;
            case "paths-null": seal["paths"] = new JsonArray((JsonNode?)null); break;
            case "paths-empty": seal["paths"] = new JsonArray(""); break;
            case "paths-partial": seal["paths"] = new JsonArray("src", ""); break;
        }
        File.WriteAllText(path, seal.ToJsonString());

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.False(merged["complete"]!.GetValue<bool>());
        Assert.Contains(merged["gaps"]!.AsArray(), g => g!["reason"]!.GetValue<string>().Contains(reason, StringComparison.Ordinal));
        Assert.All(merged["coverage"]!.AsArray(), c => Assert.Equal("unverified", c!["status"]!.GetValue<string>()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MergeReportsUnavailableSourceRepository(bool emptyPath)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var path = Path.Combine(run, "seal.json");
        var seal = ReadObject(path);
        seal["root"] = emptyPath ? "" : Path.Combine(repo.Root, "missing");
        File.WriteAllText(path, seal.ToJsonString());

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["reason"]!.GetValue<string>() == "source repository is unavailable");
    }

    [Fact]
    public void MergeReportsNonObjectSealAsInvalid()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        File.WriteAllText(Path.Combine(run, "seal.json"), "[]");

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["reason"]!.GetValue<string>().Contains("Invalid seal.json", StringComparison.Ordinal));
    }

    [Fact]
    public void MergeReportsMissingImmutableRunFile()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        File.Delete(Path.Combine(run, "brief.md"));

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["reason"]!.GetValue<string>() == "immutable run file changed or missing: brief.md");
    }

    [Fact]
    public void MergeReportsUnverifiableSourceSnapshot()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        Directory.Move(Path.Combine(repo.Root, ".git"), Path.Combine(repo.Root, ".git-disabled"));

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["reason"]!.GetValue<string>().Contains("cannot verify source snapshot", StringComparison.Ordinal));
    }

    [Fact]
    public void MergeReportsInvalidResultJson()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        TestRepository.CheckpointNone(run, "naming");
        File.WriteAllText(Path.Combine(run, "findings", "naming.json"), "{invalid");

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "naming" && g["reason"]!.GetValue<string>().Contains("invalid JSON", StringComparison.Ordinal));
        Assert.Equal("invalid", merged["coverage"]![0]!["status"]!.GetValue<string>());
    }

    [Fact]
    public void MergeReportsNonObjectCheckpointAsInvalid()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        TestRepository.CheckpointNone(run, "naming");
        File.WriteAllText(Path.Combine(run, "findings", "naming.json"), "[]");

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "naming" && g["reason"]!.GetValue<string>().Contains("not an object", StringComparison.Ordinal));
    }

    [Fact]
    public void MergeReportsNonObjectBatchesWithoutAborting()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        TestRepository.CheckpointNone(run, "naming");
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["batches"]!.AsArray().Add("not a batch");
        SaveTamperedCheckpoint(run, "naming", candidate);

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "naming" && g["reason"]!.GetValue<string>() == "batch must be an object");
    }

    [Theory]
    [InlineData("blocked")]
    [InlineData("in-progress")]
    public void MergeReportsIncompleteReviewStatus(string status)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = status;
        candidate["reason"] = "Further evidence is needed.";
        Assert.Equal(0, TestRepository.Checkpoint(run, "naming", candidate.ToJsonString()).ExitCode);

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["role"]!.GetValue<string>() == "naming" && g["reason"]!.GetValue<string>() == "review is " + status);
    }

    [Theory]
    [InlineData("manifest")]
    [InlineData("source")]
    [InlineData("seal")]
    public void SnapshotChangesFailClosed(string changed)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        foreach (var role in Roles)
            TestRepository.CheckpointNone(run, role);
        Assert.Equal(0, TestRepository.Run("merge", "--run", run).ExitCode);
        switch (changed)
        {
            case "manifest":
                File.WriteAllText(Path.Combine(run, "manifest.json"), "{}");
                break;
            case "source":
                repo.Write("src/contract.md", "modified after discovery\n");
                break;
            case "seal":
                File.Delete(Path.Combine(run, "seal.json"));
                break;
        }

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.False(merged["complete"]!.GetValue<bool>());
        Assert.Equal(Roles, merged["coverage"]!.AsArray().Select(c => c!["role"]!.GetValue<string>()));
        Assert.All(merged["coverage"]!.AsArray(), c => Assert.Equal("unverified", c!["status"]!.GetValue<string>()));
        Assert.NotEmpty(merged["gaps"]!.AsArray());
    }

    [Theory]
    [InlineData("stage")]
    [InlineData("commit")]
    [InlineData("rename-untracked")]
    public void MergeDetectsSnapshotChangesWithoutChangingFileContents(string change)
    {
        using var repo = new TestRepository();
        if (change == "rename-untracked")
            repo.Write("src/a-note.txt", "same contents");
        var run = repo.Discover();

        switch (change)
        {
            case "stage":
                repo.Stage("src/Api.cs");
                break;
            case "commit":
                repo.Commit("advance head");
                break;
            case "rename-untracked":
                File.Move(Path.Combine(repo.Root, "src/a-note.txt"), Path.Combine(repo.Root, "src/b-note.txt"));
                break;
        }

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(2, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Contains(merged["gaps"]!.AsArray(), g =>
            g!["reason"]!.GetValue<string>().Contains("source snapshot changed", StringComparison.Ordinal));
    }

    [Fact]
    public void DiscoveryAcceptsDeletedTrackedFilesInTheSnapshot()
    {
        using var repo = new TestRepository();
        File.Delete(Path.Combine(repo.Root, "src/contract.md"));

        var run = repo.Discover();

        var manifest = ReadObject(Path.Combine(run, "manifest.json"));
        Assert.Contains("src/contract.md", manifest["files"]!.AsArray().Select(f => f!.GetValue<string>()));
        var command = TestRepository.Run("merge", "--run", run);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        Assert.Equal(2, command.ExitCode);
        Assert.DoesNotContain(merged["gaps"]!.AsArray(), g => g!["role"]!.GetValue<string>() == "run");
    }

    [Fact]
    public void CheckpointPreservesEarlierBatchesAndArchivesInvalidInput()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        var first = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());
        Assert.Equal(0, first.ExitCode);
        candidate["status"] = "none";
        Assert.Equal(0, TestRepository.Checkpoint(run, "naming", candidate.ToJsonString()).ExitCode);

        candidate["status"] = "in-progress";
        candidate["batches"] = new JsonArray();
        var rewrite = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());
        var invalidJson = TestRepository.Checkpoint(run, "naming", "{invalid json");

        Assert.Equal(1, rewrite.ExitCode);
        Assert.Contains("cannot remove", rewrite.StandardError, StringComparison.Ordinal);
        Assert.Equal(1, invalidJson.ExitCode);
        Assert.Equal("none", ReadObject(Path.Combine(run, "findings", "naming.json"))["status"]!.GetValue<string>());
        var history = Directory.GetFiles(Path.Combine(run, "history", "naming"));
        Assert.Equal(4, history.Length);
        Assert.Contains(history, path => File.ReadAllText(path) == "{invalid json");
    }

    [Fact]
    public void IncompleteTerminalCheckpointDoesNotReplacePriorWork()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        Assert.Equal(0, TestRepository.Checkpoint(run, "naming", candidate.ToJsonString()).ExitCode);
        candidate["status"] = "none";
        candidate["batches"]![0]!["files"] = new JsonArray();

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("unreviewed files", command.StandardError, StringComparison.Ordinal);
        Assert.Equal("in-progress", ReadObject(Path.Combine(run, "findings", "naming.json"))["status"]!.GetValue<string>());
    }

    [Fact]
    public void CheckpointRejectsChangesToEarlierBatchContents()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        Assert.Equal(0, TestRepository.Checkpoint(run, "naming", candidate.ToJsonString()).ExitCode);
        candidate["batches"]![0]!["files"] = new JsonArray();

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("cannot rewrite earlier batches", command.StandardError, StringComparison.Ordinal);
        var saved = ReadObject(Path.Combine(run, "findings", "naming.json"));
        Assert.NotEmpty(saved["batches"]![0]!["files"]!.AsArray());
    }

    [Fact]
    public void CheckpointPreservesMalformedPreviousCheckpoint()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        TestRepository.CheckpointNone(run, "naming");
        var resultPath = Path.Combine(run, "findings", "naming.json");
        File.WriteAllText(resultPath, "[]");

        var command = TestRepository.Checkpoint(run, "naming", TestRepository.Candidate(run, "naming").ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("previous checkpoint is invalid; preserved without replacement", command.StandardError, StringComparison.Ordinal);
        Assert.Equal("[]", File.ReadAllText(resultPath));
    }

    [Fact]
    public void CheckpointRejectsChangedSealedInputBeforeSavingResult()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        File.WriteAllText(Path.Combine(run, "brief.md"), "changed");

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("immutable run file changed or missing: brief.md", command.StandardError, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "findings", "naming.json")));
    }

    [Fact]
    public void MergeKeepsDistinctImpactsAndRetainsDuplicateRoleReports()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        foreach (var role in Roles)
        {
            var candidate = TestRepository.Candidate(run, role);
            if (role is "naming" or "usage")
            {
                candidate["status"] = "findings";
                var findings = candidate["batches"]![0]!["findings"]!.AsArray();
                findings.Add(Finding("Callers cannot compile."));
                if (role == "usage") findings.Add(Finding("Callers lose data."));
            }
            Assert.Equal(0, TestRepository.Checkpoint(run, role, candidate.ToJsonString()).ExitCode);
        }

        var command = TestRepository.Run("merge", "--run", run);

        Assert.Equal(0, command.ExitCode);
        var merged = ReadObject(Path.Combine(run, "merged.json"));
        var findingsByImpact = merged["findings"]!.AsArray()
            .ToDictionary(f => f!["impact"]!.GetValue<string>());
        Assert.Equal(2, findingsByImpact.Count);
        var compileFinding = findingsByImpact["Callers cannot compile."]!;
        Assert.Equal(NamingAndUsage, compileFinding["roles"]!.AsArray().Select(r => r!.GetValue<string>()));
        Assert.Equal(2, compileFinding["reports"]!.AsArray().Count);
        Assert.Single(findingsByImpact["Callers lose data."]!["reports"]!.AsArray());
    }

    [Theory]
    [InlineData("symbol", "Missing.Symbol", "unknown finding symbol: Missing.Symbol")]
    [InlineData("compatibility", "invented", "invalid compatibility")]
    [InlineData("verificationStatus", "passed", "verification status must be not-run")]
    [InlineData("guideline", "not a URL", "invalid guideline URL")]
    [InlineData("evidence", "src/Api.cs:99999", "evidence line is out of bounds")]
    [InlineData("evidence", "../outside.cs:1", "evidence path is outside repository")]
    [InlineData("evidence", "src/missing.cs:1", "evidence cannot be read")]
    [InlineData("evidenceRevision", "unknown", "evidence must be path:line")]
    public void CheckpointRejectsInvalidFindingEvidenceAndMetadata(string field, string invalid, string error)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "findings";
        var finding = Finding("Caller impact.");
        finding[field] = invalid;
        candidate["batches"]![0]!["findings"]!.AsArray().Add(finding);

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains(error, command.StandardError, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "findings", "naming.json")));
        Assert.Single(Directory.GetFiles(Path.Combine(run, "history", "naming")));
    }

    [Theory]
    [InlineData("binary", "https://example.com/guidelines")]
    [InlineData("behavior", "https://example.com/guidelines")]
    [InlineData("design", "https://example.com/guidelines")]
    [InlineData("source", "http://example.com/guidelines")]
    public void CheckpointAcceptsSupportedFindingMetadata(string compatibility, string guideline)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "findings";
        var finding = Finding("Caller impact.");
        finding["compatibility"] = compatibility;
        finding["guideline"] = guideline;
        candidate["batches"]![0]!["findings"]!.AsArray().Add(finding);

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(0, command.ExitCode);
        var saved = ReadObject(Path.Combine(run, "findings", "naming.json"));
        Assert.Equal(compatibility, saved["batches"]![0]!["findings"]![0]!["compatibility"]!.GetValue<string>());
    }

    [Fact]
    public void UnresolvedQuestionsBlockTerminalCheckpointButRemainArchived()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]!["openQuestions"] = new JsonArray("Need a downstream caller.");
        Assert.Equal(0, TestRepository.Checkpoint(run, "naming", candidate.ToJsonString()).ExitCode);
        candidate["status"] = "none";

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("Need a downstream caller.", command.StandardError, StringComparison.Ordinal);
        Assert.Equal("in-progress", ReadObject(Path.Combine(run, "findings", "naming.json"))["status"]!.GetValue<string>());
    }

    [Fact]
    public void CheckpointRejectsNonArrayQuestions()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]!["openQuestions"] = "uncertain";

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("openQuestions must be an array", command.StandardError, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "findings", "naming.json")));
    }

    [Fact]
    public void CheckpointRejectsNonArrayBatches()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["batches"] = "not an array";

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("batches must be an array", command.StandardError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("blocked")]
    [InlineData("not-applicable")]
    public void CheckpointRequiresReasonForNonApplicableOrBlockedReview(string status)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = status;

        var rejected = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, rejected.ExitCode);
        Assert.Contains("status requires a reason", rejected.StandardError, StringComparison.Ordinal);
        candidate["reason"] = "No applicable contract in this assignment.";
        var accepted = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());
        Assert.Equal(0, accepted.ExitCode);
    }

    [Theory]
    [InlineData("files")]
    [InlineData("reviewed")]
    [InlineData("findings")]
    public void CheckpointRejectsNonArrayBatchFields(string field)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]![field] = "not an array";

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains($"batch {field} must be an array", command.StandardError, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(run, "findings", "naming.json")));
    }

    [Fact]
    public void CheckpointRejectsMismatchedRoleAndUnknownStatus()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "usage");
        candidate["status"] = "finished";

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("role does not match the file name", command.StandardError, StringComparison.Ordinal);
        Assert.Contains("unknown status", command.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckpointRejectsNonObjectBatchAndNonObjectFinding()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]!["findings"]!.AsArray().Add("not a finding");
        candidate["batches"]!.AsArray().Add("not a batch");

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("finding must be an object", command.StandardError, StringComparison.Ordinal);
        Assert.Contains("batch must be an object", command.StandardError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("findings", false)]
    [InlineData("none", true)]
    [InlineData("not-applicable", true)]
    public void CheckpointRejectsStatusContradictingFindings(string status, bool addFinding)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = status;
        candidate["reason"] = "Review reason.";
        if (addFinding)
            candidate["batches"]![0]!["findings"]!.AsArray().Add(Finding("Caller impact."));

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("status contradicts findings", command.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckpointRejectsFindingMissingRequiredMetadata()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "findings";
        var finding = Finding("Caller impact.");
        finding.Remove("fix");
        candidate["batches"]![0]!["findings"]!.AsArray().Add(finding);

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("finding needs symbol, impact, evidence", command.StandardError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("files", "unknown or invalid files")]
    [InlineData("reviewed", "unknown or invalid reviewed")]
    public void CheckpointRejectsItemsOutsideTheAssignment(string field, string error)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]![field]!.AsArray().Add("not-in-the-manifest");

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains(error + ": not-in-the-manifest", command.StandardError, StringComparison.Ordinal);
    }

    [Fact]
    public void CheckpointRequiresEveryAssignedSymbolForTerminalReview()
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["batches"]![0]!["reviewed"] = new JsonArray();

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("unreviewed symbols:", command.StandardError, StringComparison.Ordinal);
        Assert.Contains("Sample.Api.Run(int)", command.StandardError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("findings")]
    [InlineData("none")]
    [InlineData("not-applicable")]
    public void TerminalCheckpointRequiresCompleteFileCoverage(string status)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = status;
        candidate["reason"] = "Review reason.";
        candidate["batches"]![0]!["files"] = new JsonArray();
        if (status == "findings")
            candidate["batches"]![0]!["findings"]!.AsArray().Add(Finding("Caller impact."));

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Contains("unreviewed files:", command.StandardError, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CheckpointRejectsNonStringFileNames(bool objectValue)
    {
        using var repo = new TestRepository();
        var run = repo.Discover();
        var candidate = TestRepository.Candidate(run, "naming");
        candidate["status"] = "in-progress";
        candidate["batches"]![0]!["files"] = new JsonArray(objectValue ? new JsonObject() : JsonValue.Create(42));

        var command = TestRepository.Checkpoint(run, "naming", candidate.ToJsonString());

        Assert.Equal(1, command.ExitCode);
        Assert.Equal("unknown or invalid files: ", command.StandardError.TrimEnd('\r', '\n'));
    }

    private static JsonObject Finding(string impact) => new()
    {
        ["symbol"] = "Sample.Api.Run(int)",
        ["impact"] = impact,
        ["evidence"] = "src/Api.cs:1",
        ["evidenceRevision"] = "head",
        ["compatibility"] = "source",
        ["fix"] = "Keep the contract.",
        ["verification"] = "Compile a caller.",
        ["verificationStatus"] = "not-run",
        ["guideline"] = "https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/"
    };

    private static JsonObject ReadObject(string path) => JsonNode.Parse(File.ReadAllText(path))!.AsObject();

    private static void SaveTamperedCheckpoint(string run, string role, JsonObject result)
    {
        var bytes = Encoding.UTF8.GetBytes(result.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        var archiveName = "tampered.json";
        var history = Path.Combine(run, "history", role);
        File.WriteAllBytes(Path.Combine(history, archiveName), bytes);
        var resultPath = Path.Combine(run, "findings", role + ".json");
        File.WriteAllBytes(resultPath, bytes);
        var receipt = new JsonObject
        {
            ["role"] = role,
            ["hash"] = Convert.ToHexString(SHA256.HashData(bytes)),
            ["archive"] = archiveName
        };
        File.WriteAllText(Path.Combine(run, "receipts", role + ".json"), receipt.ToJsonString());
    }

    private sealed class TestRepository : IDisposable
    {
        private readonly string previousDirectory = Environment.CurrentDirectory;
        private readonly string temporaryDirectory = Path.Combine(Path.GetTempPath(), "api-review-test-" + Guid.NewGuid().ToString("N"));
        private readonly string briefPath;
        private readonly string checklistsPath = Path.GetFullPath("../../../../references", AppContext.BaseDirectory);

        public TestRepository()
        {
            Directory.CreateDirectory(temporaryDirectory);
            Root = temporaryDirectory;
            Environment.CurrentDirectory = Root;
            Git("init", "-q", "-b", "main");
            Git("config", "user.email", "api-review-test@example.invalid");
            Git("config", "user.name", "API review test");
            briefPath = Path.Combine(Root, "brief.md");
            File.WriteAllText(briefPath, "test brief");
            Write("src/contract.md", "initial\n");
            Write("src/Api.cs", BaseApiSource);
            Commit("base");
            Write("src/Api.cs", UpdatedApiSource);
        }

        public string Root { get; }

        public void Commit(string message)
        {
            Git("add", "-A");
            Git("commit", "-qm", message + "\n\nCo-authored-by: copilot-swe-agent[bot] <198982749+Copilot@users.noreply.github.com>");
        }

        public void Stage(string path) => Git("add", "--", path);

        private const string BaseApiSource = """
            using System;
            namespace Sample;
            public interface IHandler { void Execute(); }
            public enum Mode { First, Second = 4 }
            public record struct Point(int X);
            public delegate string Formatter(string input);
            public class Api : IHandler
            {
                public Api() { }
                public Api(string name) { Name = name; }
                public int Count { get; set; }
                public string Name { get => ""; private set => _name = value; }
                private string _name = "";
                public int this[int index] => index;
                public event EventHandler? Changed;
                public int ValueField;
                public const int Limit = 5;
                public int Run(int value) => Helper(value);
                private int Helper(int value) => value;
                void IHandler.Execute() { }
                public T Echo<T>(T value) where T : class => value;
                public static Api operator +(Api left, Api right) => new();
                public static explicit operator string(Api value) => value.Name;
                public class Nested { public void Call() { } }
            }
            """;

        private const string UpdatedApiSource = """
            using System;
            namespace Sample;
            public interface IHandler { void Execute(); }
            public enum Mode { First, Second = 4 }
            public record struct Point(int X);
            public delegate string Formatter(string input);
            public class Api : IHandler
            {
                public Api() { }
                public Api(string name) { Name = name; }
                public int Count { get; set; }
                public string Name { get => ""; private set => _name = value; }
                private string _name = "";
                public int this[int index] => index;
                public event EventHandler? Changed;
                public int ValueField;
                public const int Limit = 5;
                public int Run(int value) => Helper(value) + 1;
                public int Added(int timeout) => timeout;
                private int Helper(int value) => value + 1;
                void IHandler.Execute() { }
                public T Echo<T>(T value) where T : class => value;
                public static Api operator +(Api left, Api right) => new();
                public static explicit operator string(Api value) => value.Name;
                public class Nested { public void Call() { } }
            }
            """;

        public void Write(string relativePath, string content)
        {
            var path = Path.Combine(Root, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, content);
        }

        public string Discover()
        {
            var result = Run("discover", "--base", "HEAD", "--brief", briefPath,
                "--checklists", checklistsPath, "--path", "src");
            Assert.True(result.ExitCode == 0, $"discover failed: {result.StandardOutput}{result.StandardError}");
            var outputDirectory = result.StandardOutput.Split("out=", StringSplitOptions.RemoveEmptyEntries).Last().Trim();
            return outputDirectory;
        }

        public static JsonObject Candidate(string run, string role)
        {
            var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(run, "manifest.json")))!.AsObject();
            var files = new JsonArray(manifest["files"]!.AsArray().Select(file =>
                (JsonNode?)JsonValue.Create(file!.GetValue<string>())).ToArray());
            var symbols = new JsonArray(manifest["symbols"]!.AsArray().Select(symbol =>
                (JsonNode?)JsonValue.Create(symbol!["id"]!.GetValue<string>())).ToArray());
            return new JsonObject
            {
                ["role"] = role,
                ["status"] = "none",
                ["reason"] = "",
                ["batches"] = new JsonArray(new JsonObject
                {
                    ["files"] = files,
                    ["reviewed"] = symbols,
                    ["findings"] = new JsonArray(),
                    ["openQuestions"] = new JsonArray()
                })
            };
        }

        public static (int ExitCode, string StandardOutput, string StandardError) Checkpoint(string run, string role, string content)
        {
            var input = Path.Combine(run, role + "-candidate.json");
            File.WriteAllText(input, content);
            return Run("checkpoint", "--run", run, "--role", role, "--input", input);
        }

        public static void CheckpointNone(string run, string role)
        {
            var result = Checkpoint(run, role, Candidate(run, role).ToJsonString());
            Assert.True(result.ExitCode == 0, $"checkpoint failed: {result.StandardOutput}{result.StandardError}");
        }

        public static (int ExitCode, string StandardOutput, string StandardError) Run(params string[] arguments)
        {
            var app = Assembly.Load("ApiReview");
            var entryPoint = app.EntryPoint ?? throw new InvalidOperationException("The API review app has no entry point.");
            var oldOut = Console.Out;
            var oldError = Console.Error;
            using var output = new StringWriter();
            using var error = new StringWriter();
            try
            {
                Console.SetOut(output);
                Console.SetError(error);
                var exitCode = (int)(entryPoint.Invoke(null, [arguments]) ?? -1);
                return (exitCode, output.ToString(), error.ToString());
            }
            finally
            {
                Console.SetOut(oldOut);
                Console.SetError(oldError);
            }
        }

        private void Git(params string[] arguments)
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo("git")
            {
                WorkingDirectory = Root,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (var argument in arguments)
                process.StartInfo.ArgumentList.Add(argument);
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            Assert.True(process.ExitCode == 0, $"git {string.Join(' ', arguments)} failed: {output}{error}");
        }

        public void Dispose()
        {
            Environment.CurrentDirectory = previousDirectory;
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }
}
