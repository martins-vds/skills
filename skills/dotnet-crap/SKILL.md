---
name: dotnet-crap
description: Measure and reduce C# change risk with Crap4CSharp. Use for .NET CRAP scores, complexity and coverage gates, changed files spanning projects, missing methods or unexpected threshold failures. Use for production edits when the repository requires this check.
---

# C# change risk

CRAP combines cyclomatic complexity and uncovered behavior. A large value can indicate untested branches, a complex method even at full coverage, or both. Diagnose the inputs before changing code.

1. Inspect local tool manifests, SDK constraints, CI, thresholds and existing wrappers. Verify the installed CLI help rather than assuming a global version. Use `quality-run-preflight` if available; otherwise record scope, input hashes, selected tests, passing baseline, tool versions and evidence paths before execution.
2. Map each eligible production file to its compiling project using evaluated compile items, including linked files. Identify every contributing test project from references and coverage, including integration suites. A test project that cannot load the target cannot contribute. Distinguish a changed-only diagnostic from a complete gate including new files.
3. Check [analyzer ownership](references/crap4csharp.md) before proposing commands. A linked file can compile into several assemblies even when the CLI infers just one project from its path. Crap4CSharp 1.1.0 has no production-owner selector; `--test-project` selects tests only. If ownership is ambiguous, report the affected file and owners as **blocked**, give MSBuild inspection commands instead of per-owner analyzer commands, and stop before collection unless a verified workflow can attribute each owner independently.
4. For unambiguous files, preview one analysis per owner. Verify the selected project, files and tests before collection and reconcile reported methods afterward. Treat missing owners, omitted files, failed collectors and unknown coverage as incomplete. Serialize invocations sharing instrumented outputs.
5. Rank methods by actual score and inspect uncovered decisions. Add independent boundary and failure tests via public behavior. If complexity dominates, separate cohesive decisions without changing the contract. Avoid test-only APIs, artificial wrapping and exclusions. Regenerate affected evidence after changes.

Report each owner, files, contributing suites, filters, threshold, exit status, missing evidence, highest-risk methods and next action. Do not average away a failing owner or infer success from a rounded score.
