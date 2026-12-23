---
name: dotnet-coyote
description: Design, run and replay systematic .NET concurrency tests with Microsoft Coyote. Use for C# task interleavings, shared state, coalesced work, cancellation races, lost updates, binary rewriting, controlled scheduler failures and reproducible traces.
---

# Systematic concurrency testing

1. Identify the in-process safety or progress invariant and competing operations. Describe allowed race outcomes, not one preferred order. Keep database locking, multi-process coordination, real network timers and CPU memory ordering in appropriate independent tests.
2. Read [installation and rewriting](references/rewriting.md) before setup. Locate the repository's isolated runner, confirm runtime compatibility and verify rewritten test and application assemblies. Never deploy rewritten binaries.
3. Build a small [controlled scenario](references/scenarios.md) around real coordination logic. Establish a deliberate lost-update negative control to show the harness can detect and replay a bug. Keep it distinct from production failures.
4. Establish an exploration budget, seed, fair/unfair step limits and terminal checks. Keep uncontrolled operations and automatic fuzzing fallback visible as failures. Verify actual iterations and report early termination. A completed finite search means no failure observed within those bounds, not race freedom.
5. [Capture and replay](references/replay.md) failures before diagnosing them. Record invariant, target versions, assemblies, test entry point, settings, explored schedules, evidence paths and limitations. Retest the corrected behavior and retain ordinary regression coverage.
