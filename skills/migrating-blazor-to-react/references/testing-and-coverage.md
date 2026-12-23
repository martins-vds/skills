# Coverage-Driven, Graph-Informed Testing (Phase 6)

The mandatory testing workflow for the new ASP.NET Core API, the preserved C# services, and the
React frontend. It is **measure-first** (coverage before tests), **graph-informed** (the knowledge
graph), **legacy-aware** (reuse the existing xUnit suite), and **integration-real** (real services —
SQL Server *and* every external system — via Docker Compose). Coverage spans **unit, integration,
and external-system interaction** tests, plus **end-to-end UI** tests. No test is written on
guesswork — every test traces to a measured coverage gap or a migrated legacy-test intent.

## Order of operations — never skip a step

```
1. MEASURE coverage first (API/services + React)  ── before generating any test
2. MAP each uncovered line to fn/component/endpoint/branch/path  ── grounded in the graph
3. LEARN from legacy tests (existing xUnit suite)  ── patterns, setup, assertions, edge cases
4. TRANSCRIBE + ADAPT relevant legacy tests to the new API/service surface
5. GENERATE new tests for the remaining uncovered lines/branches/paths (API, services, React)
6. INTEGRATION-test persistence against the real Docker-Compose SQL Server (seed as needed)
6b. INTEGRATION-test every external system (BrasilAPI/IBGE, email, PIX, PDF, CSV) against the real
    service Compose provides — data flows, request/response, errors, state sync (no mocks when real)
7. E2E-test every React screen & user flow with agent-browser against the running stack
8. RE-MEASURE; verify gaps shrank; repeat until coverage is maximized
```

Forbidden shortcuts (any one voids the workflow): generating tests before measuring; assuming
uncovered paths without evidence; claiming a coverage gain without re-running; skipping graph
queries; skipping legacy-test analysis; mocking the DB **or an external system** that Compose
provides for real; skipping seed updates that tests need; skipping E2E UI validation; declaring
coverage "enough" without measurement.

## 1. Measure coverage first (MANDATORY, before any test generation)

```bash
# API + preserved services (xUnit). Use dotnet-test-runner to detect platform/filters.
dotnet test <API_TEST_DIR> --collect:"XPlat Code Coverage" --results-directory test-results

# React frontend (the configured runner — e.g., Vitest/Jest)
npm --prefix <FRONTEND_DIR> run test -- --coverage
```

Generate a human-readable report (e.g., ReportGenerator for the .NET side) and identify uncovered
lines/branches. This step **must** happen before generating tests, and again before claiming any
coverage gain. Keep the loop fast by scoping to the module/feature you just migrated.

## 2. Iterative coverage loop

`measure → identify uncovered → generate targeted tests → re-measure → repeat`, until coverage is
maximized (highest realistic coverage for the increment). Do **not** generate before measuring,
assume gaps without evidence, or claim improvement without re-running coverage.

## 3. Identify & classify the gaps (explicit, traceable, evidence-backed)

Map every uncovered line to its **function / class / component / endpoint / execution path**, and
enumerate the **missing branches, edge cases, failure paths, error-handling scenarios, auth
outcomes, and integration paths**. Each gap must be explicit, traceable to a file:line in the
coverage report, and backed by actual output — never a hunch.

## 4. Ground every gap in the knowledge graph (graph-first — principle 6)

Query the graph extensively (`understand-explain <symbol>`, `understand-chat "<question>"`) to:
- **contextualize** each uncovered line — what calls it, what it calls, what it depends on;
- **locate** the corresponding new code and the indirect/branch-only execution paths;
- map **old ↔ new** relationships (old component/service → new endpoint + React screen) and
  **test ↔ code** mappings;
- identify **dependent services, external systems, and data flows** to reason about integration
  behavior across the new API boundary.

## 5. Learn from the legacy tests first (before writing any new test)

Analyze the **existing xUnit suite** — using the graph to correlate *old test → old code path →
equivalent new API/service path*. Extract reusable knowledge: test patterns, naming, setup
strategies (Test containers, fixtures), assertion styles, edge cases, integration scenarios, and
data-setup strategies. The existing suite (the repo already has a substantial one) is a **primary
learning source**, not an afterthought — and because the services are **preserved**, many of these
tests still apply almost verbatim to the code behind the new endpoints.

## 6. Transcribe + adapt legacy test cases

Bring the relevant old tests into the new structure and **adapt** them to the new API surface (call
the endpoint or the preserved service through its new location) while **preserving intent and
semantic equivalence** (Gate 2's golden-master in test form). Since the domain/services are
preserved, prefer keeping their existing tests running against them in `SHARED_DIR`, and add a thin
layer of API-level tests over the top. Never blind-copy a test that no longer fits.

## 7. Generate new tests for the remaining uncovered paths

After transcription, generate **additional** tests, each targeting a *specific* uncovered line,
branch, or path from step 1:
- **API tests** — endpoint routing, model binding/validation (ProblemDetails), DTO mapping,
  authorization outcomes (each role/policy the Blazor page enforced), and error paths.
- **Preserved-service tests** — any gap not already covered by the legacy suite.
- **React tests** — component rendering, hook behavior, form validation/state transitions, and
  error/loading/empty states; use `test-review` for read-only review (no assertion-free tests, no over-mocking,
  no snapshot-only coverage).

Justify every test by (a) coverage data, (b) graph understanding, (c) legacy behavior where
available. No boilerplate, no target-less tests.

## 8. Integration tests against the **real** SQL Server — MANDATORY when Compose provides one

Whenever Docker Compose provides SQL Server (the Phase-4 stack; the repo's existing tests already use
Test containers), integration tests run against the **real** database — never mocks or in-memory.

- Point the API's test configuration at the real SQL Server (Compose service or a Test container);
  reuse the DB across tests for speed where safe.
- **Validate real interactions:** connection setup, schema usage, queries, transactions, persistence
  behavior, data retrieval & mutation, and failure scenarios (constraint violations, timeouts). Crucially,
  verify **soft-delete** and **multi-branch/tenant filtering** behavior survives through the API
  unchanged — these are business rules.
- Never replace real-DB integration tests with mocked ones when a real DB is available.

## 9. External-system integration tests — MANDATORY when the source talks to external systems

The DB is one boundary; other examples include **BrasilAPI/IBGE (Refit)**, **SendGrid/MailKit
email**, **PIX/QR generation**, **QuestPDF/receipt generation**, and **CSV import/export**.
Integration coverage must include these, not just persistence.

- **Identify every external system** via the graph (`understand-chat "which components/services call
  external systems, Refit clients, email, or generate files?"`) and code. Each becomes a
  fidelity-ledger entry and a required integration target — never ignored.
- **Use the real service when Compose provides it** (or a faithful stand-in: a sandbox endpoint, a
  local SMTP/mail catcher, a fake HTTP server for the Refit clients). Mocks/stubs only when no real
  instance is available; document why in the test and the ledger.
- **Validate the full interaction**, not just a happy path:
  - **Data flows** — ingestion from external systems (CEP/address lookup, IBGE codes) and the
    transformations that process it; outbound payloads (email content, PIX payloads, PDF/CSV output).
  - **Request/response** — shapes, headers, auth, retries/backoff (the app uses Polly).
  - **Error scenarios** — timeouts, 4xx/5xx, malformed responses, partial failures.
  - **State synchronization** — DB and external side effects end consistent after success *and*
    failure/rollback.
- **Exercise boundaries end-to-end** — a flow that crosses React → API → service → DB/external (and
  back) runs as one integration test, including failure paths. UI-triggered integration paths (§12)
  count here too.

## 10. Update seeding for testability — MANDATORY when a test needs data

When an integration test needs specific data conditions, **update the seed/setup** (`db-seed` for
SQL Server) so the test can actually run and pass against the real DB.
- **Inspect** the existing seed/setup first (Test container init, fixtures, the repo's SQL init).
- **Add/modify** seed data so it is **sufficient**, **deterministic**, **repeatable**, and
  **schema-aligned**; cover reads, relational joins (multi-branch, clients↔guardians,
  appointments↔invoices), valid state transitions, and edge/error datasets.
- Never leave an integration test incomplete because data is missing, assume seed data exists without
  verifying, or bypass integration testing because the DB isn't seeded.

## 11. Let the graph drive the integration tests

Use the graph to identify **which services depend on the DB**, **which do data access**, **which
paths are reached only through DB-backed execution**, **which components call external systems**, and
**which old tests/data scenarios** to adapt. The graph guides *which* integration tests to write,
*what* state they require, and *which* flows demand real-persistence or real-external validation —
and it surfaces **untested integration paths** to close.

## 12. UI & end-to-end user-flow testing (React) — MANDATORY

UI is first-class functionality (principle 9), so every React screen and flow is validated
**end-to-end**, not assumed from backend tests. Use `agent-browser` (or `playwright-explore-website`)
to drive a real browser against the running Docker-Compose stack:

- **Derive scenarios from the fidelity ledger + graph** — every screen/route, navigation/user flow,
  and entry point has a ledger entry; the graph's screen-nodes and flow-edges say which journeys to
  exercise.
- **Validate complete journeys** — entry → navigation → action → result — including multi-step
  workflows (e.g., create client → schedule appointment → generate invoice), **error flows**, edge
  cases, and role-/branch-conditional UI. Assert screens **render correctly**, flows **execute
  fully**, data **appears correctly**, and errors are **handled** (loading/error/success/empty).
- **Cover UI-triggered integration paths** — a React action that calls the API (which calls a
  service/DB/external system) is exercised end-to-end against the real services Compose provides,
  never mocked when real is available.
- **Cover auth & authorization** — sign-in, token/session handling, and that role/branch-gated
  screens behave correctly *and* that the API rejects unauthorized calls (client guard + server
  enforcement).
- **Validate placeholders keep flows alive** — for any screen still on a React + Tailwind
  **placeholder**, assert the placeholder renders, is clearly marked pending, preserves navigation
  into and out of the screen, and does not break the surrounding multi-step flow (render real data
  where the placeholder wires it). A placeholder that breaks a flow or hides a navigation entry is a
  defect, not an acceptable interim state.
- **Record results as ledger evidence** — each validated flow updates its ledger row; a screen or
  flow that can't be exercised is a gap (fix it) or a documented, user-approved deferral.

## 12a. Localization & BFF-auth testing (principle 13) — MANDATORY

Both cross-cutting standards are tested, not assumed. Full rules:
[localization-and-auth.md](localization-and-auth.md).

**Localization (i18next):**
- **No hardcoded strings** — a lint/grep check over `.tsx` finds no literal user-facing text; every
  string resolves through `t(...)`/`<Trans>`.
- **Key parity & completeness** — every i18next key exists in **en and pt**; enable `saveMissing`/
  missing-key logging in test runs so any unresolved key fails.
- **Language switching** — E2E (`agent-browser`) toggles locale and asserts labels, messages,
  validation errors, and notifications all change; date/number/currency formats follow the locale.
- **Backend-originated messages** — a BFF/FluentValidation error renders localized in the UI.

**Auth/authz (BFF):**
- **No browser tokens** — assert no access/refresh token appears in JS, `localStorage`,
  `sessionStorage`, or responses to the SPA; only the `HttpOnly` cookie is set.
- **All protected ops via the BFF** — network assertions show the SPA calls only the same-origin BFF;
  a direct call to a downstream service is a failure.
- **Role/claim/policy parity** — for each source authorization rule, E2E as each role asserts the
  same allow/deny at the **UI, BFF endpoint, and service** (an authorized action works; an
  unauthorized one is blocked *by the server*, not just hidden).
- **Session behavior** — login, logout, session expiry → `401` → redirect-to-login, and silent
  server-side refresh all behave correctly; these run against the real BFF on the Compose stack.

## 13. Validate test completeness

Re-run coverage over the **combined** suite — transcribed legacy tests + new API/service/React tests
+ real-DB integration tests + external-system integration tests — and confirm:
- uncovered areas were measurably reduced;
- important code paths, **including persistence and every external-system interaction path**, are now
  exercised — use the graph to confirm no integration boundary is left untested.

## 14. No assumptions, no shortcuts (prohibition summary)

Never: skip coverage measurement; skip graph queries; skip legacy-test analysis; mock the DB **or an
external system** that Compose provides for real; skip seed updates valid tests require; skip E2E UI
validation; assume coverage is sufficient without measuring; or generate tests from guesswork. All
test generation must be **evidence-based, coverage-driven, graph-informed, integration-aware**, and
aligned with actual system behavior.

## 15. Behavioral guarantees (the contract)

- Coverage is **always measured first**.
- **Uncovered code paths drive all new test creation.**
- The **existing xUnit suite is a primary learning source** (transcribed + adapted; preserved-service
  tests largely still apply).
- The **knowledge graph is queried extensively** throughout, including to detect untested integration
  paths.
- **Integration tests run against the real SQL Server** when Docker Compose provides it.
- **Every external system (BrasilAPI/IBGE, email, PIX, PDF, CSV) is integration-tested against the
  real service** when available — data flows, request/response, errors, state sync — never mocked
  when real, never ignored.
- **Seeding is updated** when needed to make those tests executable and meaningful.
- **Every React screen and user flow is validated end-to-end** with `agent-browser` — rendering,
  full-flow execution, data display, error handling, auth, and UI-triggered integration paths.
- **Localization is tested** — no hardcoded strings, en/pt key parity, language switching, and
  localized backend messages (§12a).
- **BFF auth/authz is tested** — no browser tokens, all protected ops via the BFF, role/claim/policy
  parity enforced server-side, and session/expiry/refresh behavior (§12a).
- **Every generated test is intentional, justified, and traceable** to a coverage gap or a migrated
  legacy-test intent.
