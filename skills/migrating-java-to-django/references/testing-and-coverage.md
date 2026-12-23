# Coverage-Driven, Graph-Informed Testing (Phase 6)

The mandatory testing workflow for the new Django code in `OUTPUT_DIR`. It is **measure-first**
(`pytest-coverage`), **graph-informed** (the knowledge graph), **legacy-aware** (reuse the old
tests), and **integration-real** (real services — the database *and* any external systems — via Docker
Compose). Coverage spans **unit, integration, and external-system interaction** tests. No test is
ever written on guesswork — every test traces to a measured coverage gap or a migrated legacy-test
intent.

## Order of operations — never skip a step

```
1. MEASURE coverage first (pytest-coverage)  ── before generating any test
2. MAP each uncovered line to fn/class/module/branch/path  ── grounded in the graph
3. LEARN from legacy tests (old codebase)  ── patterns, setup, assertions, edge cases
4. TRANSCRIBE + ADAPT relevant legacy tests to the new code
5. GENERATE new tests for the remaining uncovered lines/branches/paths
6. INTEGRATION-test persistence against the real Docker-Compose DB (seed as needed)
6b. INTEGRATION-test every external system (ERP/APIs/services) against the real service Compose
    provides — data flows, request/response, errors, state sync (no mocks when it's available)
7. RE-MEASURE; verify gaps shrank; repeat until coverage is maximized
```

Forbidden shortcuts (any one voids the workflow): generating tests before measuring; assuming
uncovered paths without evidence; claiming a coverage gain without re-running; skipping graph
queries; skipping legacy-test analysis; mocking a DB **or external system** that Compose provides for
real; skipping seed updates that tests need; declaring coverage "enough" without measurement.

## 1. Measure coverage first — `pytest-coverage` (MANDATORY, before any test generation)

```bash
pytest --cov --cov-report=annotate:cov_annotate                                  # whole suite
pytest --cov=<module_name> --cov-report=annotate:cov_annotate                    # module-scoped
pytest tests/test_<module>.py --cov=<module_name> --cov-report=annotate:cov_annotate  # targeted
```

Review `cov_annotate/` — one annotated file per source file. **Lines starting with `!` are
uncovered.** 100%-covered files need no review. Use `--cov=<module>` and targeted test files to
keep the loop fast and focused on the increment you just migrated.

This step **must** happen before generating tests, and again before claiming any coverage gain.

## 2. Iterative coverage loop

`measure → identify uncovered → generate targeted tests → re-measure → repeat`, until coverage is
maximized (highest realistic coverage for the increment). Do **not** generate before measuring,
assume gaps without evidence, or claim improvement without re-running `pytest-coverage`.

## 3. Identify & classify the gaps (explicit, traceable, evidence-backed)

Map every `!` line to its **function / class / module / execution path**, and enumerate the
**missing branches, edge cases, failure paths, error-handling scenarios, and integration paths**.
Each gap must be explicit, traceable to a file:line in `cov_annotate/`, and backed by actual
coverage output — never a hunch.

## 4. Ground every gap in the knowledge graph (graph-first — principle 6)

Query the graph extensively (`/understand-explain <symbol>`, `/understand-chat "<question>"`) to:

- **contextualize** each uncovered line — what calls it, what it calls, what it depends on;
- **locate** the most relevant new code and the indirect/branch-only execution paths;
- map **old ↔ new** code relationships and **test ↔ code** mappings where derivable;
- identify **dependent services and data flows** to reason about integration behavior across
  boundaries.

Do not rely on shallow file inspection, skip graph queries when analyzing gaps, or generate tests
that aren't grounded in graph understanding.

## 5. Learn from the legacy tests first (before writing any new test)

Analyze the **old codebase's tests** — using the graph to correlate *old test → old impl path →
equivalent new code path*. Extract the reusable testing knowledge: test patterns, naming
conventions, setup strategies, assertion styles, edge cases, integration scenarios, and data-setup
strategies. The old suite is a **primary learning source**, not an afterthought.

## 6. Transcribe + adapt legacy test cases to the new code

Bring the relevant old test cases into the new codebase and **adapt** them to the new APIs, new
modules, refactored structures, changed service boundaries, and new persistence/configuration
mechanisms. **Preserve the original intent and semantic equivalence** (this is Gate 2's
golden-master in test form). Never blind-copy a legacy test that no longer fits the new
architecture — adapt it or it is invalid.

## 7. Generate new tests for the remaining uncovered paths

After transcription, generate **additional** tests, each targeting a *specific* uncovered line,
branch, or path from step 1. Justify every test by (a) the coverage data, (b) graph understanding,
and (c) legacy behavior where available. No generic boilerplate, no target-less tests, no
assumption-based tests.

## 8. Integration tests against the **real** database — MANDATORY when Compose provides one

Whenever Docker Compose provides DB services (the Phase-4 `docker-compose-orchestration` stack),
integration tests run against the **real** database — never mocks or in-memory replacements.

- **Detect** the DB services exposed by Compose; point pytest-django's `DATABASES` at that real
  PostgreSQL (e.g., a `test`-settings DB on the Compose `db` service); use `pytest.mark.django_db`
  and `--reuse-db` for speed. Coordinate with
  `planning-oracle-to-postgres-migration-integration-testing`.
- **Validate real interactions:** connection setup, schema usage, queries, transactions,
  persistence behavior, data retrieval & mutation, and failure scenarios tied to real DB behavior
  (constraint violations, deadlocks, timeouts, empty-string/NULL, collation/sort order).
- Never replace real-DB integration tests with mocked ones when a real DB is available, and never
  treat unit tests as a substitute for integration coverage of persistence behavior.

## 9. External-system integration tests — MANDATORY when the source talks to external systems

The DB is one boundary; production systems also call **ERPs, REST/SOAP APIs, message brokers, caches,
auth providers, file/object storage, and other services**. Integration coverage must include these,
not just persistence — coverage that exercises only isolated logic does not reflect real-world usage.

- **Identify every external system** the original uses, via the knowledge graph (`/understand-chat
  "which components call external systems / queues / remote APIs?"`) and code analysis (clients, SDKs,
  HTTP/SOAP calls, JMS/AMQP producers/consumers, connection config). Each becomes a fidelity-ledger
  entry and a required integration target — external systems are **never ignored**.
- **Use the real service when Compose provides it.** If the Docker-Compose stack exposes the external
  system (or a faithful stand-in like a real broker/an ERP sandbox container), test against it —
  **do not substitute a mock.** Mocks/stubs are allowed **only** when no real instance is available;
  when you must mock, document why in the test and the ledger, and prefer contract/wiremock-style
  fakes over hand-rolled stubs.
- **Validate the full interaction**, not just a happy-path call:
  - **Data flows** — ingestion *from* external systems and the **data-transformation pipelines** that
    process it; outbound payloads *to* them.
  - **Request/response behavior** — correct shapes, headers, auth, pagination, idempotency keys.
  - **Error scenarios** — timeouts, 4xx/5xx, malformed responses, retries/backoff, circuit-breaking,
    partial failures, and **downstream dependency** outages.
  - **State synchronization** — the local DB and the external system end in a consistent state after
    success *and* after failure/rollback (no orphaned/duplicated records, no lost updates).
- **Exercise real system boundaries end-to-end** — a flow that crosses app → DB → ERP (and back)
  runs as one integration test, including its failure paths. UI-triggered integration paths
  (§12) count here too.
- **Seed both sides** — update DB seed *and* any external-system fixture/sandbox state (§10) so the
  scenario is deterministic and repeatable.

## 10. Update DB seeding for testability — MANDATORY when a test needs data

When an integration test needs specific data conditions, **update the seed/setup** so the test can
actually run and pass against the real DB.

- **Inspect** the existing seed/setup strategy first (fixtures, `factory_boy`, data migrations,
  management commands, Compose init SQL).
- **Add/modify** seed data so it is **sufficient** for the scenario, **deterministic**,
  **repeatable**, and **aligned with the real schema and app expectations**.
- Cover scenarios: existing records required for reads; relational data for joins/associations;
  valid state transitions; and edge-case / error-condition datasets.
- Never leave an integration test incomplete because data is missing, assume seed data exists
  without verifying, or bypass integration testing because the DB isn't seeded correctly.

## 11. Let the graph drive the integration tests

Use the knowledge graph to identify **which services depend on the DB**, **which modules do data
access**, **which code paths are reached only through DB-backed execution**, **which components call
external systems**, and **which old integration tests / data scenarios** to adapt. The graph guides
*which* integration tests to write, *what* DB and external-system state they require, and *which*
flows demand real-persistence or real-external-service validation — and it surfaces **untested
integration paths** (boundaries with no covering test) to close.

## 12. UI & end-to-end user-flow testing — when the source has a UI

UI is first-class functionality (principle 9), so where the source system has a user-facing UI its
screens and flows are validated **end-to-end**, not assumed from backend tests. Use the
`agent-browser` skill to drive a real browser against the running Docker-Compose stack:

- **Derive the scenarios from the fidelity ledger + graph** — every screen/page, navigation/user
  flow, and entry point has a ledger entry; the graph's screen-nodes and flow-edges say which
  journeys must be exercised.
- **Validate complete user journeys** — entry → navigation → action → result — including multi-step
  workflows, **error flows**, edge cases, and data-driven/conditional UI behavior. Assert that
  screens **render correctly**, flows **execute fully**, data **appears correctly**, and errors are
  **handled** (loading/error/success states).
- **Cover UI-triggered integration paths** — a UI action that calls backend services or external
  systems (e.g., an ERP) must be exercised end-to-end against the real services Compose provides,
  never mocked when the real service is available. These count toward integration coverage.
- **Record results as ledger evidence** — each validated flow updates its ledger row; a screen or
  flow that can't be exercised is a gap (fix it) or a documented, user-approved deferral.

## 13. Validate test completeness

Re-run `pytest-coverage` over the **combined** suite — transcribed legacy tests + newly generated
tests + real-DB integration tests + **external-system integration tests** — and confirm:

- uncovered areas were measurably reduced (fewer `!` lines than the previous run);
- important code paths, **including persistence paths and every external-system interaction path**,
  are now exercised — use the graph to confirm no integration boundary is left untested.

## 14. No assumptions, no shortcuts (prohibition summary)

Never: skip `pytest-coverage`; skip graph queries; skip legacy-test analysis; mock a DB **or external
system** that Compose provides for real; avoid seed updates that valid tests require; assume coverage
is sufficient without measuring; or generate tests from guesswork. All test generation must be
**evidence-based, coverage-driven, graph-informed, integration-aware**, and aligned with actual
system behavior.

## 15. Behavioral guarantees (the contract)

- Coverage is **always measured first** with `pytest-coverage`.
- **Uncovered code paths drive all new test creation.**
- The **old codebase's tests are a primary learning source** (transcribed + adapted).
- The **knowledge graph is queried extensively** throughout, including to detect untested
  integration paths.
- **Integration tests run against real databases** when Docker Compose provides them.
- **Every external system (ERP/APIs/services) is integration-tested against the real service** when
  available — data flows, request/response, error scenarios, and state synchronization — never mocked
  when real, never ignored.
- **Database seeding is updated** when needed to make those tests executable and meaningful.
- **UI screens and user flows are validated end-to-end** with `agent-browser` when the source has a
  UI — rendering, full-flow execution, data display, and error handling, including UI-triggered
  integration paths.
- **Every generated test is intentional, justified, and traceable** to a coverage gap or a
  migrated legacy-test intent.
