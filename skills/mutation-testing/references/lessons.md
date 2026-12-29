# Lessons from long mutation campaigns

Engine-neutral lessons from repeated Stryker.NET, StrykerJS and mutmut campaigns. Engine specifics live in the engine references.

## Run management

- **Measure before committing.** A pilot that spends its whole budget in setup or initial tests has measured setup cost, not throughput. Report the stalled phase; do not extend the pilot silently or relaunch the same configuration.
- **Stop at an impossible gate.** Track the attainable ceiling ([outcomes](outcomes.md)) as outcomes arrive. Multi-hour runs were wasted after survivors plus uncovered mutants had already capped the score below the gate. Stop, preserve the checkpoint and remediate.
- **Order cheap and risky work first.** Fast-first ordering ended doomed cohorts in minutes rather than hours.
- **Per-module gates make small modules brittle.** Under a strict 98% gate, one survivor fails any module with 50 or fewer valid mutants. Treat small modules as requiring 100%, and expect a strong aggregate to hide a failing file.
- **Fix in module batches.** Reproduce the exact mutant, prove the regression is green on the original, then rerun every mutant of that module. Do not rerun a whole cohort after each single fix.
- **Evidence goes stale on any input change.** Source, dependency, configuration, test-file hashes and selected-test membership all count. Adding an already-hashed test to the selection still invalidates old scores. Keep superseded counts under explicitly historical labels.
- **Activity is not progress.** CPU use, startup logs and a live process prove nothing. Track completed mutant IDs.

## Code patterns that help

- **Fail closed with visible rejection.** A silent fallback hides mutants: a malformed scope that quietly widened to a broader scope is one example. An explicit validation error or denial is observable and killable.
- **Derive cache, memo and dedupe keys from the actual request inputs** (full scoped URL or every scope dimension). Then a test can change one dimension and observe stale or foreign data. That kills mutants that empty or shorten a key without asserting the key's structure.
- **Delete demonstrably redundant logic.** Default initializations overwritten before use, duplicate inner/outer guards, unused style classes and close-guards that the framework already enforces produced equivalent survivors. Removing them is an honest fix. Inventing invalid inputs to kill them is not.
- **Do not pass arguments equal to the callee's default.** Explicit `max_attempts=3` or `minimum_items=1` matching the default creates an equivalent mutant on every call site.
- **Prefer strong types and exhaustive matching.** Type checkers turn many mutants into compile rejects. Those are not kills, but fewer valid mutants remain for tests to handle.
- **Keep modules small and single-purpose.** Changed-code and per-module certification stays tractable when untouched methods do not share a file with changed ones.
- **Make guidance and errors assertable.** Survivors repeatedly hid in validation guidance, denial copy and accessible descriptions. Render them as text a user, or an accessibility query, can observe.
- **Make outputs exact.** Generated names, prefixes and formats need exact-output tests; loosely composed strings invite survivors.
- **Name boundaries explicitly.** Batch sizes, end-of-input, size limits and strict encodings gave cheap, meaningful kills once a test hit both sides.

## Code patterns that hurt

- **Module-level, static or import-time computation.** Engines must run broad test selections for these mutants (StrykerJS static mutants run the full suite), which limits mixing and dominates runtime. Move logic into functions.
- **Opaque identities**: random or initial IDs, remount keys, generated correlation tokens. Nothing observable distinguishes the mutation, so the survivor is permanent.
- **Duplicated defensive checks** that guard the same invariant at two layers. Each produces an equivalent survivor that stays in the denominator.
- **Inline style and presentation constants.** Many static mutants, no honest behavioral test. Do not copy tokens into assertions.
- **Diagnostic-only text and logging.** Message and log-literal mutants survive unless the text is contractual. Keep diagnostics thin, or assert only what callers depend on.
- **Behavior observable only through a slow boundary** (database, host, browser) without tests at that boundary. These show up as large uncovered counts.
- **Case-insensitive or permissive back ends hide mutants.** SQLite identifier case and lenient parsers make some substitutions equivalent. Know which survivors your storage makes indistinguishable.

## Test patterns

- **Help:**
  - Real query clients and HTTP boundaries.
  - Native browser interactions.
  - Independently derived expected values.
  - Changing one input dimension at a time.
  - Exact probes showing the regression fails under the specific mutant.
- **Hurt:**
  - Assertions on private keys or internal structure.
  - Tests of constants or copied tokens.
  - Mocks that succeed or fail regardless of the real boundary.
  - Parameterized cases whose display names collapse into duplicates.

## Performance

- **Separate the cost classes.** Report build/instrumentation, initial tests, coverage discovery, cold host/JIT/database startup, mutant execution and cleanup separately. Extrapolate per class.
- **Process-per-mutant engines repeat cold start.** Optimize fixture and host startup, and schema creation for disposable databases, before adding workers.
- **More workers was rarely faster on I/O-bound hosts.** Benchmark 1 against 2 on identical frozen cohorts and compare per-mutant outcomes. Two-worker browser or SQL runs failed or timed out where one worker completed. Count real worker processes; checkers can donate capacity to testers.
- **Shard by disjoint files, not by test filters.** Give each shard its own checkout/build output, reports and resources. Aggregate only the files each shard owns, combining raw counts.
- **Timeouts:** reproduce a timeout under the same load before changing budgets. Size the instrumented dry-run budget from measurement; a full instrumented baseline can take several times the ordinary suite.
- **Observe progress through live channels.** Use dots, event streams or a pseudo-terminal (`script --flush --return`) instead of final reports.
