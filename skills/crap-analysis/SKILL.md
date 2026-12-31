---
name: crap-analysis
description: Measure, calculate and reduce CRAP (Change Risk Anti-Patterns) scores in any language. Use for complexity and coverage risk, missing scores, threshold failures, C#/.NET or TypeScript/TSX production edits subject to quality gates, and manual scoring without a native analyzer. Use for every Python production edit, Python test change or Python test run even when CRAP is not requested. Covers Crap4CSharp, crap-typescript, pytest-crap and portable calculation.
---

# Measure change risk per function

CRAP combines cyclomatic complexity with the fraction of behavior not covered by tests. It prioritizes investigation; it does not prove correctness.

## Choose the right measurement

Read only the applicable references. In mixed repositories, evaluate each toolchain independently and keep the results separate.

| Scope | Required procedure |
| --- | --- |
| C# / .NET | [Crap4CSharp](references/dotnet.md): establish compiling owners before choosing tests. |
| TypeScript / TSX | [crap-typescript](references/typescript.md): reconcile runtime files and Istanbul function locations. |
| Python | [pytest-crap](references/python.md): include `--crap` even for routine scoped pytest runs; preserve the existing workflow. |
| Other languages or explicit manual calculation | [Portable calculation](references/portable.md): obtain matching function metrics and calculate the classical score. |

Prefer the repository's supported native analyzer. Never substitute a manual estimate for a required tool, failed collection or missing gate. Record the analyzer version, coverage metric, threshold, comparison operator and whether policy is advisory or blocking. Do not impose one language's defaults on another.

## Collect and validate

1. Check project instructions, existing runners, manifests and installed help. Use `quality-run-preflight` when available. Otherwise record the source revision and input hashes, dependency versions, configuration, included files, exclusions, suites, filters, baseline results, commands and evidence paths. Distinguish a focused diagnostic from a complete gate.
2. Establish an independent inventory of eligible production functions, including new files. Run the relevant tests and collect fresh coverage for the same build. Verify actual suite membership, collector success and exit status. Never let a stale report mask a failed run.
3. Match reported methods to the inventory. Missing owners, ambiguous mappings, unexpected empty reports, skipped functions and unknown coverage are **incomplete**, not zero risk. A valid empty scope is not applicable, not a measured pass.
4. Apply local policy to each score, not an average. Honor native exit semantics and full precision. Keep test failures, incomplete evidence and threshold violations distinct; report known violations even if other functions remain unmeasured.
5. Use [remediation](references/remediation.md) to select tests or refactoring. Regenerate affected evidence after changes.

Report scope and owners, commands, test counts, evidence paths, exclusions, incomplete items, threshold and exit status. List the highest-risk functions with complexity, coverage basis, score and concrete next action. State whether the result is a native gate, advisory finding or manual diagnostic.
