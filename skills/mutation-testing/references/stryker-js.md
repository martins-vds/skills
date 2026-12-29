# StrykerJS

Inspect the local runner, checker and [configuration](https://stryker-mutator.io/docs/stryker-js/configuration/). For a compatible npm installation:

```bash
npx --no-install stryker run --reporters progress,dots,html,json,event-recorder
```

Retain dots and `onMutantTested` events for live evidence; HTML and JSON are final reports. Give `eventReporter.baseDir` a unique configured path because startup can clean it. Do not use .NET's live HTML flags.

With Vitest, compare expanded `vitest list --staticParse=false --json=...` identities against the dry run. Use distinct scenario labels; whitespace trimming or abbreviated objects can collapse IDs. Verify nested tests actually ran: [Vitest 5 matching was fixed in StrykerJS 10.1.1](https://github.com/stryker-mutator/stryker-js/pull/6214). Reject covered survivors with `testsCompleted: 0`. In 10.1.1 a global `testFiles` filter can defeat static activation. Verify known breaking static and runtime canaries with actual `killedBy` tests, including browser cases when applicable.

Vitest browser collect-only can reuse mocked-module URLs across files and fail on a later real import. Collect browser inventories per file in separate processes and merge them. Verify that `vitest list` actually wrote its JSON, because it can exit zero after a bootstrap error. Size `dryRunTimeoutMinutes` from a measured instrumented baseline: large browser suites have needed about an hour.

[Workers](https://stryker-mutator.io/docs/stryker-js/parallel-workers/) are processes sharing sandbox files. Combine run identity with `STRYKER_MUTATOR_WORKER` for writable resources, use ephemeral ports, isolate Vite caches outside shared dependency links and exclude the entire temporary sandbox parent from recursive input discovery. Keep the checker enabled. Measure observed tester counts: released checker capacity can move to testers. Reproduce timeouts under controlled load before changing budgets.
