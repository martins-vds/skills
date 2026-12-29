---
name: mutation-testing
description: "Plan, execute and troubleshoot mutation tests with Stryker.NET, StrykerJS or Python mutmut: analyze surviving or uncovered mutants, validate results, benchmark workers and improve behavioral tests. Use for mutation scores, unexpected timeouts, incremental remediation and certification. Also run a scoped mutmut check whenever Python tests, fixtures, parametrizations, snapshots or test helpers are added, modified or deleted, even when mutation testing is not mentioned. Not for API or data mutations such as GraphQL or TanStack Query."
---

# Mutation testing

For a routine Python test change, follow only the lightweight check in [mutmut](references/mutmut.md). Use the full workflow below for campaigns, certification and every Stryker run.

1. Read the project's policy, runner, native configuration and installed versions. Identify the requested change range or full inventory, test selection, mutators, grouping rules, exclusions, exact threshold comparator and reporting requirements. Use the existing wrapper. For Python use [mutmut](references/mutmut.md); do not apply Stryker flags or scoring rules to other engines.
2. Use `quality-run-preflight` if available. Otherwise record a private manifest of source, dependency, configuration and test hashes, expanded test identities, commands, workers, baseline and evidence paths. Prove the ordinary and instrumented baselines agree. Reject duplicate/dropped cases. Check activation with known breaking runtime and, where relevant, static mutants before trusting a new runner.
3. Read [Stryker.NET](references/stryker-dotnet.md), [StrykerJS](references/stryker-js.md) or [mutmut](references/mutmut.md) before launching. Configure local live and final reporting at startup. Preserve existing runs; do not restart just to attach reporters. Keep source-bearing reports local.
4. Pilot expensive runs within an agreed wall-time limit including setup. Sample each applicable cost class with final tests and timeouts. Estimate fixed overhead plus population divided by measured rate for each class. No completions means no defensible rate. Compare worker settings on identical cohorts, checking individual outcomes and isolated resources, not just speed.
5. Monitor completed mutant IDs and raw outcomes. Pause safely at budget, stalled progress, collisions or an impossible gate. Preserve logs, pending inventory and partial results. A pilot is not certification.
6. [Triage survivors and reconcile reports](references/outcomes.md). Before remediating or relaunching, apply the [campaign lessons](references/lessons.md): code shapes that create or hide survivors, batch remediation and performance traps. Return scope, engine/version, raw counts by status, policy calculation, missing evidence, verdict, report paths and next behavioral gap. Separate historical, diagnostic and current complete results.
