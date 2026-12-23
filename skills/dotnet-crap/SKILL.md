---
name: dotnet-crap
description: Measure and reduce C# change risk with Crap4CSharp. Use for .NET CRAP scores, complexity and coverage gates, changed files spanning projects, missing methods or unexpected threshold failures. Use for production edits when the repository requires this check.
---

# C# change risk

CRAP combines cyclomatic complexity and uncovered behavior. A large value can indicate untested branches, a complex method even at full coverage, or both. Diagnose the inputs before changing code.

1. Inspect local tool manifests, SDK constraints, CI, thresholds and existing wrappers. Verify the installed CLI help rather than assuming a global version. Use `quality-run-preflight` if available; otherwise record scope, input hashes, selected tests, passing baseline, tool versions and evidence paths before execution.
2. Map each eligible production file to its compiling project using evaluated compile items, including linked files. Identify every contributing test project from references and coverage, including integration suites. A test project that cannot load the target cannot contribute. Distinguish a changed-only diagnostic from a complete gate including new files.
3. Run [one analysis per owner](references/crap4csharp.md). Verify file and method selection **before** collection and reconcile reported methods afterward. Treat missing owners, omitted files, failed collectors and unknown coverage as incomplete. Serialize invocations sharing instrumented outputs.
4. Rank methods by actual score and inspect uncovered decisions. Add independent boundary and failure tests via public behavior. If complexity dominates, separate cohesive decisions without changing the contract. Avoid test-only APIs, artificial wrapping and exclusions. Regenerate affected evidence after changes.

Report each owner, files, contributing suites, filters, threshold, exit status, missing evidence, highest-risk methods and next action. Do not average away a failing owner or infer success from a rounded score.
