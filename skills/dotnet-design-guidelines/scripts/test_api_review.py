"""Black-box tests for api_review.cs. Requires git and the .NET 10+ SDK.

Run: python3 -m unittest discover -s skills/dotnet-design-guidelines/scripts
"""
import json
import os
import shutil
import subprocess
import tempfile
import unittest
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

SCRIPT = Path(__file__).with_name("api_review.cs")
ROLES = ["naming", "types", "members", "extensibility", "exceptions", "usage", "patterns"]


def run(*args, cwd):
    return subprocess.run(args, cwd=cwd, capture_output=True, text=True)


def tool(*args, cwd):
    if args and args[0] == "discover":
        args = (*args, "--checklists", str(SCRIPT.parent.parent / "references"),
                "--brief", str(SCRIPT.parent.parent / "SKILL.md"))
    return run("dotnet", "run", str(SCRIPT), "--", *args, cwd=cwd)


def run_folder(result):
    return Path(result.stdout.strip().rsplit(" out=", 1)[1])


class Repo(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.git("init", "-q", "-b", "main")
        self.git("config", "user.email", "t@example.com")
        self.git("config", "user.name", "t")

    def git(self, *args):
        result = run("git", *args, cwd=self.root)
        self.assertEqual(0, result.returncode, result.stderr)

    def write(self, path, text):
        target = self.root / path
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_text(text)

    def commit(self, files):
        for path, text in files.items():
            self.write(path, text)
        self.git("add", "-A")
        self.git("commit", "-qm", os.environ.get("TEST_COMMIT_MESSAGE", "base"), "--allow-empty")

    def discover(self, *extra):
        result = tool("discover", "--base", "HEAD", *extra, cwd=self.root)
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.out = run_folder(result)
        return json.loads((self.out / "manifest.json").read_text())

    def changes(self, manifest):
        return {s["id"]: s["change"] for s in manifest["symbols"]}


class DiscoverTests(Repo):
    def test_reports_public_signature_changes_and_ignores_private_and_formatting(self):
        self.commit({"src/Client.cs": """
namespace Lib;
public class Client
{
    public void Connect(int timeout) { }
    public void Old() { }
    public void Same()  { }
    private int _count;
}
internal class Hidden { public void M(int a) { } }
"""})
        self.write("src/Client.cs", """
namespace Lib;
public class Client
{
    public void Connect(int timeoutSeconds) { }
    public void Added() { }
    // comment only
    public void Same() {
    }
    private long _total;
}
internal class Hidden { public void M(int b) { } }
""")

        changes = self.changes(self.discover())

        self.assertEqual({
            "Lib.Client.Connect(int)": "signature",
            "Lib.Client.Old()": "removed",
            "Lib.Client.Added()": "added",
        }, changes)

    def test_reports_behavior_change_with_unchanged_signature(self):
        self.commit({"src/A.cs": "namespace L; public class A { public void Run() { } }"})
        self.write("src/A.cs",
                   "namespace L; public class A { public void Run() { throw new System.Exception(); } }")

        self.assertEqual({"L.A.Run()": "body"}, self.changes(self.discover()))

    def test_traces_changed_helper_to_public_callers(self):
        self.commit({
            "src/A.cs": "namespace L; public class A { public void Run() => Step(); "
                        "void Step() => Guard.Check(); public void Other() { } }",
            "src/G.cs": "namespace L; internal static class Guard { internal static void Check() { } }",
        })
        self.write("src/G.cs", "namespace L; internal static class Guard { "
                               "internal static void Check() { throw new System.Exception(); } }")

        manifest = self.discover()

        self.assertEqual({"L.A.Run()": "helper"}, self.changes(manifest))
        self.assertIn("Check", manifest["symbols"][0]["via"])

    def test_helper_tracing_does_not_confuse_same_named_members(self):
        other = ("internal static class Other { internal static void Check() { } } "
                 "public class B { public void Run() => Other.Check(); "
                 "public void Close(System.IDisposable d) => d.Dispose(); }")
        helper = ("internal sealed class Guard : System.IDisposable {{ internal static void Check() {{ {0} }} "
                  "public void Dispose() {{ {0} }} }} "
                  "public class A {{ public void Run() => Guard.Check(); "
                  "public void Use() {{ using var g = new Guard(); g.Dispose(); }} }}")
        self.commit({"src/G.cs": "namespace L; " + helper.format(""), "src/B.cs": "namespace L; " + other})
        self.write("src/G.cs", "namespace L; " + helper.format("throw new System.Exception();"))

        self.assertEqual({"L.A.Run()": "helper", "L.A.Use()": "helper"}, self.changes(self.discover()))

    def test_merges_partial_types_and_includes_new_untracked_files(self):
        self.commit({"src/A.cs": "namespace L; public partial class A { public A() { } }"})
        self.write("src/A.More.cs", "namespace L; public partial class A { public void More() { } }")

        self.assertEqual({"L.A.More()": "added"}, self.changes(self.discover()))

    def test_first_explicit_constructor_removes_implicit_one(self):
        self.commit({"src/A.cs": "namespace L; public class A { }"})
        self.write("src/A.cs", "namespace L; public class A { public A(int x) { } }")

        self.assertEqual({"L.A.#ctor()": "removed", "L.A.#ctor(int)": "added"},
                         self.changes(self.discover()))

    def test_interface_and_enum_members_are_public(self):
        self.commit({"src/A.cs": "namespace L; public interface I { void A(); } public enum E { X = 1 }"})
        self.write("src/A.cs", "namespace L; public interface I { void A(); void B(); } public enum E { X = 2 }")

        self.assertEqual({"L.I.B()": "added", "L.E.X": "signature"}, self.changes(self.discover()))

    def test_path_filter_limits_scope(self):
        self.commit({})
        self.write("src/A.cs", "namespace L; public class A { }")
        self.write("tests/T.cs", "namespace T; public class Tests { }")

        ids = self.changes(self.discover("--path", "src"))

        self.assertIn("L.A", ids)
        self.assertNotIn("T.Tests", ids)

    def test_one_file_manifest_is_shared_regardless_of_diff_size(self):
        self.commit({})
        files = [f"src/Type{i:03}.cs" for i in range(60)]
        for i, path in enumerate(reversed(files)):
            self.write(path, f"namespace L; public static class A{i} {{ public static void M() {{ }} }}")
        self.write("src/Notes.md", "Contract notes")

        manifest = self.discover()

        self.assertEqual(sorted([*files, "src/Notes.md"]), manifest["files"])
        self.assertNotIn("shards", manifest)
        self.assertFalse((self.out / "shards").exists())
        self.assertIn("L.A0.M()", (self.out / "api-index.txt").read_text())
        self.assertEqual(manifest["files"], self.discover()["files"])

    def test_manifest_includes_unchanged_affected_files_and_deleted_files(self):
        self.commit({
            "src/A.cs": "namespace L; public class A { public void Run() => G.Check(); }",
            "src/G.cs": "namespace L; internal static class G { internal static void Check() { } }",
            "src/Old.cs": "namespace L; public class Old { }",
        })
        self.write("src/G.cs", "namespace L; internal static class G { internal static void Check() { return; } }")
        (self.root / "src/Old.cs").unlink()

        self.assertEqual(["src/A.cs", "src/G.cs", "src/Old.cs"], self.discover()["files"])

    def test_run_folder_is_ignored_and_unmapped_changes_are_listed(self):
        self.commit({"src/A.cs": "namespace L; internal class A { void M() { } }", "src/L.csproj": "<a/>"})
        self.write("src/A.cs", "namespace L; internal class A { void M() { return; } }")
        self.write("src/L.csproj", "<b/>")

        manifest = self.discover()

        self.assertEqual(["src/A.cs"], manifest["unmappedFiles"])
        self.assertEqual(["src/L.csproj"], manifest["otherChangedFiles"])
        self.assertNotIn(".api-review", run("git", "status", "--porcelain", cwd=self.root).stdout)

    def test_bad_base_ref_fails(self):
        self.commit({})

        result = tool("discover", "--base", "nope", cwd=self.root)

        self.assertEqual(1, result.returncode)
        self.assertIn("nope", result.stderr)
        self.assertFalse((self.root / ".api-review").exists())

    def test_every_run_gets_its_own_folder_even_when_started_together(self):
        self.commit({})
        self.write("src/A.cs", "namespace L; public class A { }")
        self.discover()

        with ThreadPoolExecutor(4) as pool:
            results = list(pool.map(lambda _: tool("discover", "--base", "HEAD", cwd=self.root), range(4)))

        self.assertEqual([0] * 4, [r.returncode for r in results], [r.stdout + r.stderr for r in results])
        folders = {run_folder(r) for r in results} | {self.out}
        self.assertEqual(5, len(folders))
        self.assertEqual({(self.root / ".api-review").resolve()}, {f.parent.resolve() for f in folders})

    def test_discovery_prepares_seven_assignments_with_shared_manifest(self):
        self.commit({})
        self.write("src/A.cs", "namespace L; public class A { }")
        self.discover()

        assignments = json.loads((self.out / "assignments.json").read_text())

        self.assertEqual(ROLES, [a["role"] for a in assignments])
        self.assertEqual({"manifest.json"}, {a["manifest"] for a in assignments})
        self.assertEqual({"brief.md"}, {a["brief"] for a in assignments})
        self.assertEqual({"result-template.json"}, {a["resultTemplate"] for a in assignments})
        self.assertTrue((self.out / "brief.md").is_file())
        self.assertTrue((self.out / "result-template.json").is_file())
        self.assertEqual({f"checklists/{r}.md" for r in ROLES}, {a["checklist"] for a in assignments})
        self.assertTrue(all((self.out / a["checklist"]).is_file() for a in assignments))


class IsolationTests(Repo):
    def test_runs_when_installed_inside_a_repo_with_restrictive_build_settings(self):
        hostile = {
            "global.json": '{"sdk": {"version": "1.0.0", "rollForward": "disable"}}',
            "Directory.Build.props": "<Project><PropertyGroup><TreatWarningsAsErrors>true</TreatWarningsAsErrors>"
                                     "<TargetFramework>net1.0</TargetFramework></PropertyGroup></Project>",
            "Directory.Build.targets": '<Project><Target Name="Boom" BeforeTargets="Build">'
                                       '<Error Text="boom" /></Target></Project>',
            "Directory.Packages.props": "<Project><PropertyGroup><ManagePackageVersionsCentrally>true"
                                        "</ManagePackageVersionsCentrally></PropertyGroup></Project>",
        }
        installed = self.root / ".agents" / "skills" / "scripts"
        shutil.copytree(SCRIPT.parent, installed, ignore=shutil.ignore_patterns("*.py", "__pycache__"))
        self.commit(hostile)
        self.write("src/A.cs", "namespace L; public class A { }")

        result = run("dotnet", "run", "api_review.cs", "--", "discover", "--repo", str(self.root),
                     "--base", "HEAD", "--path", "src", "--checklists",
                     str(SCRIPT.parent.parent / "references"), "--brief",
                     str(SCRIPT.parent.parent / "SKILL.md"), cwd=installed)

        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.assertIn("L.A", self.changes(json.loads((run_folder(result) / "manifest.json").read_text())))


class MergeTests(Repo):
    def setUp(self):
        super().setUp()
        self.commit({})
        self.write("src/A.cs", "namespace L; public static class A { public static void M() { } }")
        self.manifest = self.discover()
        self.ids = [s["id"] for s in self.manifest["symbols"]]

    def result(self, role, **changes):
        batch = {"files": self.manifest["files"], "reviewed": self.ids,
                 "findings": changes.pop("findings", [])}
        if "reviewed" in changes:
            batch["reviewed"] = changes.pop("reviewed")
        data = {"role": role, "status": "none", "batches": [batch]}
        data.update(changes)
        target = self.out / "findings" / f"{role}.json"
        target.unlink(missing_ok=True)
        candidate = self.out / f"{role}-candidate.json"
        candidate.write_text(json.dumps(data))
        result = tool("checkpoint", "--run", str(self.out), "--role", role,
                      "--input", str(candidate), cwd=self.root)
        if result.returncode:
            target.write_text(json.dumps(data))

    def finding(self, **changes):
        data = {"symbol": "L.A.M()", "impact": "Callers break", "evidence": "src/A.cs:1",
                "evidenceRevision": "head", "compatibility": "source", "fix": "Keep it",
                "verification": "Compile a caller", "verificationStatus": "not-run",
                "guideline": "https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/"}
        data.update(changes)
        return data

    def merge(self):
        result = tool("merge", "--run", str(self.out), cwd=self.root)
        return result.returncode, json.loads((self.out / "merged.json").read_text())

    def test_complete_run_collapses_exact_duplicates_only(self):
        for role in ROLES:
            self.result(role)
        self.result("naming", status="findings", findings=[self.finding()])
        self.result("usage", status="findings",
                    findings=[self.finding(), self.finding(impact="Leaks")])

        code, merged = self.merge()

        self.assertEqual(0, code)
        self.assertTrue(merged["complete"])
        self.assertEqual("artifact-validation-only", merged["scope"])
        self.assertFalse(merged["orchestrationVerified"])
        self.assertEqual({"Callers break": ["naming", "usage"], "Leaks": ["usage"]},
                         {f["impact"]: f["roles"] for f in merged["findings"]})
        self.assertEqual(2, len(next(f for f in merged["findings"] if f["impact"] == "Callers break")["reports"]))

    def test_missing_blocked_and_invalid_results_are_incomplete(self):
        for role in ROLES[:-1]:
            self.result(role)
        self.result("types", status="blocked", reason="no evidence", reviewed=[])
        self.result("members", reviewed=[])
        self.result("usage", status="findings", findings=[self.finding(symbol="L.Nope")])
        self.result("naming", status="not-applicable", reviewed=[])
        (self.out / "findings" / "exceptions.json").write_text("not json")

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertEqual(
            {"patterns", "types", "members", "usage", "naming", "exceptions"},
            {g["role"] for g in merged["gaps"]})

    def test_seven_roles_can_choose_different_internal_batches(self):
        for i in range(3):
            self.write(f"src/B{i}.cs", f"namespace L; public static class B{i} {{ }}")
        self.manifest = self.discover()
        symbols = self.manifest["symbols"]
        for i, role in enumerate(ROLES):
            files = self.manifest["files"]
            groups = [files] if i % 2 else [[f] for f in reversed(files)]
            self.result(role, batches=[
                {"files": group, "reviewed": [s["id"] for s in symbols if s["file"] in group],
                 "findings": []}
                for group in groups
            ])

        code, merged = self.merge()

        self.assertEqual(0, code)
        self.assertTrue(merged["complete"])
        self.assertEqual(7, len(list((self.out / "findings").glob("*.json"))))
        self.assertEqual(ROLES, [c["role"] for c in merged["coverage"]])
        self.assertEqual([4] * 7, [c["reviewedFiles"] for c in merged["coverage"]])
        self.assertEqual([4, 1, 4, 1, 4, 1, 4], [c["batches"] for c in merged["coverage"]])

    def test_unfinished_role_missing_file_and_blanket_not_applicable_are_gaps(self):
        self.write("src/Notes.md", "Contract notes")
        self.manifest = self.discover()
        for role in ROLES:
            self.result(role)
        self.result("naming", status="in-progress")
        self.result("types", batches=[{"files": ["src/A.cs"], "reviewed": self.ids, "findings": []}])
        self.result("members", status="not-applicable", reason="No members", batches=[])
        self.result("usage", batches=[{"files": [*self.manifest["files"], "src/Unknown.cs"],
                                      "reviewed": self.ids, "findings": []}])

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertEqual({"naming", "types", "members", "usage"}, {g["role"] for g in merged["gaps"]})

    def test_unresolved_cross_batch_questions_prevent_clean_closure(self):
        for role in ROLES:
            self.result(role)
        self.result("exceptions", batches=[
            {"files": self.manifest["files"], "reviewed": self.ids, "findings": [],
             "openQuestions": ["Need the downstream exception contract."]}
        ])

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertEqual({"exceptions"}, {g["role"] for g in merged["gaps"]})
        self.assertIn("downstream exception contract", str(merged["gaps"]))

    def test_merge_fails_closed_when_manifest_or_source_changes(self):
        for role in ROLES:
            self.result(role)
        self.write("src/A.cs", "namespace L; public static class A { public static void M() { throw null; } }")
        code, merged = self.merge()
        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertIn("source", str(merged["gaps"]).lower())

        self.manifest = self.discover()
        self.ids = [s["id"] for s in self.manifest["symbols"]]
        for role in ROLES:
            self.result(role)
        (self.out / "manifest.json").write_text("{}")
        code, merged = self.merge()
        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertIn("manifest", str(merged["gaps"]).lower())

    def test_missing_seal_replaces_previous_complete_output_with_incomplete(self):
        for role in ROLES:
            self.result(role)
        code, merged = self.merge()
        self.assertEqual(0, code)
        self.assertTrue(merged["complete"])
        (self.out / "seal.json").unlink()

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertIn("seal", str(merged["gaps"]).lower())
        self.assertEqual(ROLES, [c["role"] for c in merged["coverage"]])
        self.assertTrue(all(c["status"] == "unverified" for c in merged["coverage"]))

    def test_scoped_review_detects_source_changes_outside_scope(self):
        self.write("shared/Dependency.cs", "namespace Shared; internal class Dependency { }")
        self.manifest = self.discover("--path", "src")
        self.ids = [s["id"] for s in self.manifest["symbols"]]
        for role in ROLES:
            self.result(role)
        self.write("shared/Dependency.cs", "namespace Shared; internal class Dependency { int value; }")

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertIn("source", str(merged["gaps"]).lower())

    def test_merge_rejects_bad_schema_and_unverified_evidence(self):
        for role in ROLES:
            self.result(role)
        self.result("naming", batches=[{"files": [*self.manifest["files"], None],
                                       "reviewed": self.ids, "findings": []}])
        self.result("types", status="blocked", reason="")
        self.result("usage", status="findings", findings=[
            self.finding(evidence="src/A.cs:999", compatibility="invented", guideline="invalid",
                         verificationStatus="passed")
        ])
        self.result("members", batches=[{"files": self.manifest["files"], "reviewed": self.ids + ["L.Nope"],
                                        "findings": []}])

        code, merged = self.merge()

        self.assertEqual(2, code)
        gaps = {g["role"] for g in merged["gaps"]}
        self.assertEqual({"naming", "types", "usage", "members"}, gaps)
        self.assertIn("evidence", str(merged["gaps"]).lower())

    def test_checkpoint_retains_history_and_rejects_regression(self):
        first = {"role": "naming", "status": "in-progress",
                 "batches": [{"files": self.manifest["files"], "reviewed": self.ids, "findings": []}]}
        candidate = self.out / "candidate.json"
        candidate.write_text(json.dumps(first))
        def checkpoint():
            return tool("checkpoint", "--run", str(self.out), "--role", "naming",
                        "--input", str(candidate), cwd=self.root)
        self.assertEqual(0, checkpoint().returncode)
        self.assertEqual(first, json.loads((self.out / "findings" / "naming.json").read_text()))
        candidate.write_text(json.dumps({**first, "status": "none"}))
        self.assertEqual(0, checkpoint().returncode)
        history = list((self.out / "history" / "naming").glob("*.json"))
        self.assertEqual(2, len(history))
        self.assertIn(first, [json.loads(p.read_text()) for p in history])
        candidate.write_text(json.dumps({**first, "batches": []}))
        self.assertNotEqual(0, checkpoint().returncode)
        self.assertEqual("none", json.loads((self.out / "findings" / "naming.json").read_text())["status"])

    def test_bad_checkpoint_is_archived_without_replacing_current_result(self):
        first = {"role": "naming", "status": "in-progress",
                 "batches": [{"files": [], "reviewed": [], "findings": []}]}
        candidate = self.out / "candidate.json"
        candidate.write_text(json.dumps(first))
        def checkpoint():
            return tool("checkpoint", "--run", str(self.out), "--role", "naming",
                        "--input", str(candidate), cwd=self.root)
        self.assertEqual(0, checkpoint().returncode)
        candidate.write_text("{bad json")

        self.assertNotEqual(0, checkpoint().returncode)
        self.assertEqual(first, json.loads((self.out / "findings" / "naming.json").read_text()))
        self.assertIn("{bad json", [p.read_text() for p in (self.out / "history" / "naming").glob("*.json")])

    def test_terminal_checkpoint_requires_complete_coverage(self):
        candidate = self.out / "candidate.json"
        candidate.write_text(json.dumps({"role": "naming", "status": "none", "batches": []}))

        result = tool("checkpoint", "--run", str(self.out), "--role", "naming",
                      "--input", str(candidate), cwd=self.root)

        self.assertNotEqual(0, result.returncode)
        self.assertFalse((self.out / "findings" / "naming.json").exists())

    def test_merge_rejects_direct_edits_after_checkpoint(self):
        for role in ROLES:
            self.result(role)
        target = self.out / "findings" / "naming.json"
        data = json.loads(target.read_text())
        data["batches"][0]["reviewed"] = []
        target.write_text(json.dumps(data))
        code, merged = self.merge()
        self.assertEqual(2, code)
        self.assertIn("checkpoint", str(merged["gaps"]).lower())

    def test_merge_rejects_missing_checkpoint_history(self):
        for role in ROLES:
            self.result(role)
        receipt = json.loads((self.out / "receipts" / "naming.json").read_text())
        (self.out / "history" / "naming" / receipt["archive"]).unlink()

        code, merged = self.merge()

        self.assertEqual(2, code)
        self.assertFalse(merged["complete"])
        self.assertIn("checkpoint", str(merged["gaps"]).lower())

    def test_committed_head_evidence_uses_commit_not_current_worktree(self):
        self.commit({"src/A.cs": "namespace L;\npublic static class A { public static void M() { } }\n"})
        self.write("src/A.cs", "not the committed content\n")
        result = tool("discover", "--base", "HEAD~1", "--head", "HEAD", cwd=self.root)
        self.assertEqual(0, result.returncode, result.stdout + result.stderr)
        self.out = run_folder(result)
        self.manifest = json.loads((self.out / "manifest.json").read_text())
        self.ids = [s["id"] for s in self.manifest["symbols"]]
        for role in ROLES:
            self.result(role)
        self.result("naming", status="findings", findings=[self.finding(evidence="src/A.cs:2")])

        code, merged = self.merge()

        self.assertEqual(0, code)
        self.assertTrue(merged["complete"])


if __name__ == "__main__":
    unittest.main()
