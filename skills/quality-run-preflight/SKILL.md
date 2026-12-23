---
name: quality-run-preflight
description: Plan, bound and verify mutation testing, CRAP analysis and complete coverage runs. Use before expensive quality jobs, changing worker counts, resuming partial runs, estimating runtime or accepting existing quality evidence. Not needed for ordinary focused unit tests.
---

# Establish what a run can prove

1. Read the requested scope, project policy, CI, tool manifests, scripts and runner configuration. Prefer the existing dry run or inventory command. Record missing capabilities before building new orchestration. Honor read-only requests: describe proposed commands without starting them.
2. Freeze a snapshot including eligible untracked files, configuration, generated inputs that affect execution, dependencies and toolchain versions. Identify source owners, runtime entry points, exclusions and test projects. Hash sorted relative paths **and** contents. Record expanded test identities by project, file and case, not just templates or counts. Compare actual selection membership separately: two identical file trees can select different tests.
3. Allocate a private, ignored output directory. Use the runner's manifest or start from [this template](assets/quality-run.template.json). Record sanitized commands, working directories, evidence paths and policy. Never record secrets or sensitive fixture contents. An empty field is unresolved; mark nonapplicable items with reasons.
4. Verify prerequisites, baseline tests, type checks and expected inventories. Check exit status **and** parse expected files from this run. Zero exit with missing JSON, duplicate IDs, unexpected exclusions or a failed shard blocks a full claim. For CRAP, verify coverage provenance before reuse.
5. For full mutation testing or other expensive work, agree on a finite pilot budget including setup. Follow project limits; absent a budget, propose one before starting costly work. Include cheap, host/database, browser and static workloads as applicable, retaining real filters, timeouts and reporters. See [pilot decisions](references/pilots.md).
6. Record readiness, measured costs and the decision before scaling. Keep raw reports, logs and a terminal status even on interruption. Recompare hashes, inventories and selections after execution. Changed inputs invalidate affected evidence; retain old counts only as history. Combine shards only when disjoint, complete and comparable on the same snapshot and test policy.

Return **ready / blocked / incomplete**, requested vs observed scope, blockers, budget and estimate, next command and evidence locations. Readiness is not a passing result.
