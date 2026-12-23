---
name: typescript-crap
description: Analyze TypeScript and TSX CRAP scores with crap-typescript and Istanbul coverage. Use for production changes subject to risk gates, stale or missing coverage, N/A functions, monorepo path mismatches and complexity remediation.
---

# TypeScript risk analysis

1. Find the owning workspace, package manager, local analyzer, Node engine requirements, coverage provider, CI and hard threshold. A development target may be stricter than the gate. Do not assume ordinary coverage enforces CRAP; check plugin registration or an explicit CLI step.
2. Use `quality-run-preflight` when available. Otherwise freeze runtime files, config, dependencies, tests and expanded selections; verify a clean baseline and record evidence locations. Include runtime entry points and new files. Separate test setup, declarations and generated sandboxes from production using reviewed policy.
3. Generate fresh [coverage and scores](references/vitest-coverage.md). Failed collection invalidates reuse even if an older file is present. Check directory semantics first: crap-typescript 2.0.0 searches for `src` trees. For other layouts or uncertain discovery, pass the complete nonempty list of explicit workspace-relative runtime files, not their parent directory.
4. Reconcile normalized report paths and functions with the independent inventory. If methods are expected, an empty `methods` array or any missing method makes the result **incomplete**, even with exit 0 and `status: passed`. A skipped or `N/A` function is unknown, not a pass or a zero score.
5. Inspect both statement and branch coverage as well as complexity. For analyzers using the lower coverage fraction, exercising every statement may still leave a high-risk branch. Add observable missing cases or simplify cohesive decisions. Recollect after any relevant edit.

Report scope, suite membership, missing files/functions, threshold, exit code, worst functions and next action. Distinguish a measurement failure from a genuine high score. Never silently substitute partial coverage.
