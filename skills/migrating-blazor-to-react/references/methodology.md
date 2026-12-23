# Migration Methodology (adapted from `migrating-java-to-django`)

This skill reuses the **methodology, sequencing, validation discipline, completeness controls, and
workflow structure** of the repository's `migrating-java-to-django` skill, and adapts the
implementation details to a **Blazor Server + Syncfusion → React + ASP.NET Core Web APIs**
migration. It does **not** copy that skill blindly: the target technologies, the "preserve the
backend" stance, and the "database is not migrated" fact change what each phase does — but the
*process rigor* is deliberately identical.

Read this file once at the start of a migration so the workflow phases trace back to a concrete,
repeatable method.

## 1. Why the reference methodology applies (even across different tech)

`migrating-java-to-django` generalizes an LLM-driven, prompt-engineered translation pipeline
(*Input Acquisition → Prompt Engineering → LLM Inference → Streaming Output → Output Generation*)
from single-file translation to whole-application migration, and wraps it in seven phases with hard
gates. That **shape** — understand-first, plan, approve, increment, validate, compare graphs — is
technology-agnostic. We keep the shape and swap the payload.

| Reference pipeline stage | Blazor→React meaning                                                            | Phase       |
| ------------------------ | ------------------------------------------------------------------------------- | ----------- |
| Input Acquisition        | Ingest the Blazor app; resolve component↔service and UI↔backend dependencies    | Phase 1     |
| Prompt Engineering       | Build the transformation contract (translation rules + target React/API design) | Phase 2     |
| LLM Inference            | Transform one increment (feature slice: API endpoint + React screen)            | Phase 4     |
| Streaming Output         | Per-increment build + test feedback loop                                        | Phase 4 & 6 |
| Output Generation        | Commit validated React components + API endpoints to a working tree             | Phase 4 & 7 |

The key discipline carried over: the pipeline runs **once per increment**, where an increment is a
small, dependency-ordered slice — never a big-bang rewrite.

## 2. The two-component transformation contract (carried over)

The reference's accuracy comes from a **fixed** component (deterministic rules) + a **dynamic**
component (the specific unit + its resolved dependencies). Preserve that structure for every
transformation:

- **Fixed component — translation rules.** The Blazor→React and Blazor-Server→ASP.NET-Core-API
  mapping rules in [translation-rules.md](translation-rules.md). Apply them to every increment so
  output stays consistent and idiomatic.
- **Dynamic component — context.** The specific Blazor component/page/service being migrated **plus
  its resolved dependencies** (child components, injected services, cascading state, the endpoints
  it will call, the domain/EF Core types it touches) — pulled **from the knowledge graph first**,
  not from assumptions.

## 3. The evaluation triad → gates (adapted)

The reference scores every conversion on three metrics and turns them into gates. We keep three
equivalent gates plus the completeness gate — see [validation-metrics.md](validation-metrics.md):

1. **Syntactic correctness** — the React app builds/type-checks (`tsc`/`vite build`, ESLint) and the
   API compiles (`dotnet build`), with no un-generated EF Core migrations. (Reference: `ast.parse` /
   `manage.py check`.)
2. **Semantic equivalence** — the migrated feature produces the same observable behavior as the
   Blazor original: same API responses for the same inputs (golden-master on the preserved services)
   **and** the same UI behavior/flow/validation/state transitions. (Reference: Java golden output ==
   Django output.)
3. **Idiomatic quality** — idiomatic React (function components, hooks, no class-component
   Java-isms-equivalent, no prop-drilling anti-patterns) and idiomatic ASP.NET Core (thin
   controllers/minimal APIs, DTOs, ProblemDetails, DI). (Reference: PEP 8 + Django conventions.)
4. **Structural equivalence** — the migrated system reproduces every screen, route, service call,
   endpoint, integration, and dependency of the original; proven by comparing the source graph
   against the migrated graphs. (Reference: Gate 4 graph comparison.)

The lesson encoded: **domain-specific rules + validation gates beat generic translation.**

## 4. Complexity-ordered, leaf-first sequencing (carried over)

Migrate the simplest, most-depended-upon units first so later, riskier units build on a verified
foundation. Topologically sort the Phase-1 dependency graph and migrate leaves first:

| Order | Reference category          | Blazor→React units                                                                                                                           |
| ----- | --------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------- |
| 1     | Basic I/O & control flow    | shared UI primitives, formatters, constants, display helpers                                                                                 |
| 2     | Data-structure manipulation | DTOs / view models → TypeScript types; enums                                                                                                 |
| 3     | Object-oriented programs    | leaf `.razor` components → React presentational components; the API endpoints for read-only lookups                                          |
| 4     | Generics & framework glue   | feature pages/routes; services exposed as API endpoints; forms + validation                                                                  |
| 5     | Algorithms / cross-cutting  | stateful/real-time screens (SignalR-driven), auth flows, complex Syncfusion components (scheduler, grid with server ops), export/print flows |

## 5. What changes vs. the reference — the Blazor→React deltas

The reference migrated **language + framework + database** (Java→Python, Spring/JEE→Django,
Oracle→PostgreSQL). This migration is narrower and the methodology is adapted accordingly:

- **Same backend language & ecosystem.** C# stays C#. Domain models, services, application services,
  business rules, FluentValidation, and EF Core mappings are **preserved with minimal
  reinterpretation** (principle 10). The reference's "translate every file" step becomes
  **"relocate & expose, don't rewrite."** Only the Blazor-rendering-coupled surface is transformed.
- **The database is NOT migrated.** There is no Oracle→PostgreSQL analog. EF Core + SQL Server stay.
  The reference's Phase 5 (DB migration) is **repurposed** as **Phase 5: API extraction &
  data-tier preservation** — the Blazor-Server-execution-model → REST-API-boundary transformation,
  interleaved with Phase 4. The dedicated DB skills (`ef-core`, `optimizing-ef-core-queries`,
  `db-seed`) are used for *preservation, testing, and optimization*, not migration.
- **The UI is the primary migration surface.** The reference treated UI as first-class but its main
  effort was backend translation. Here the frontend rewrite (Blazor + Syncfusion + MudBlazor →
  React) is the largest and riskiest surface, so the UI fidelity ledger, `agent-browser` E2E
  validation, and the component/behavior mapping rules are proportionally more central.
- **The execution model changes.** Blazor Server runs a stateful server-side SignalR *circuit*; the
  target is a stateless REST API + client-side React state. Server-side component state,
  `@inject`ed services called inline, server-driven navigation, and circuit-based auto-refresh must
  each become an explicit API contract + client-side pattern (see [translation-rules.md](translation-rules.md)
  Part B). This has **no analog** in the reference and is the dominant source of behavioral risk —
  flag it in the risk register.
- **Component-library removal is a first-class concern.** Syncfusion and MudBlazor are **removed
  entirely** and rebuilt in **React + TailwindCSS** — Syncfusion React is *not* a migration target.
  Use source markup and vendor documentation **only** to
  understand each source component's behavior so the rebuild is faithful. Complex components that
  can't be finished in an increment become tracked React + Tailwind **placeholders**, never dropped
  screens. The per-component rebuild approach, tiers, and placeholder rules are in
  [translation-rules.md](translation-rules.md) Parts D/E and
  [ui-migration-strategy.md](ui-migration-strategy.md).

## 6. Extensions carried over from the reference (all required here)

- **Multi-file dependency graph analyzer** — the `understand` skill (`/understand`) generates the
  graph at `.understand-anything/knowledge-graph.json`; query it with `understand-explain` /
  `understand-chat`. **Mandatory and code-derived**, generated every time regardless of doc
  completeness, and the **primary source of truth**. Drive analysis **graph-first**.
- **Automated test generation for semantic equivalence** — mirror captured Blazor behavior with new
  tests on the API + preserved services (Phase 6).
- **On-demand learning of unfamiliar technology** — when a React/TailwindCSS pattern or library (a
  charting lib, a headless accessibility primitive, a date/calendar lib) is unfamiliar, research and
  bundle it with `self-learning` (`/learn`) before transforming, so the knowledge persists across
  increments.
- **Project-memory loop** — recall prior lessons before each phase/increment and capture new ones
  from mistakes via `lessons-learned`.
- **Two-graph (here: three-graph) structural-equivalence validation** — generate graphs of the
  *migrated* system (`API_DIR` and `FRONTEND_DIR`) and compare them against the source graph as a
  mandatory post-migration completeness check (Gate 4). See [graph-comparison.md](graph-comparison.md).
- **High-fidelity capability accounting** — enumerate every capability (structural, implicit/
  behavioral, and every UI screen/flow/form/state transition) into a **fidelity ledger** and track
  each to migrated/deferred/replaced (deferrals & replacements justified and user-approved).
- **Externalized, living plan** — all reasoning, sequencing, and newly discovered tasks live in a
  continuously-updated plan, not hidden agent memory.
- **Trust but verify the graph** — authoritative and primary, but not infallible; cross-check
  against source, correct on discrepancy, re-run affected analyses.
- **Final bidirectional verification pass** — a mandatory end-of-migration audit (top-down from the
  UI + bottom-up from non-UI), graph-compared, ignoring migration-progress artifacts, emitting a
  structured A–G report. See [final-verification.md](final-verification.md).

## 7. Known non-equivalence hotspots (the Blazor→React analog of §6.4)

The reference flagged constructs with no clean target equivalent. The Blazor→React equivalents to
flag during planning and cover with explicit tests:

- **Stateful circuit behavior** — Blazor Server keeps per-user component state on the server across
  interactions; a React SPA is client-stateful + stateless-API. Any feature that relied on implicit
  server-held state, `StateHasChanged()` timing, or circuit reconnection needs an explicit client
  state + API contract.
- **Real-time / auto-refresh** — SignalR-circuit-driven live updates (e.g., calendar/agenda
  auto-refresh) must become an explicit SignalR client connection, polling, or SSE — the update
  path is no longer automatic.
- **Server-side rendering & prerender timing** — `OnInitializedAsync` server round-trips become
  client-side data fetching (loading/error states become explicit).
- **`@inject`ed service calls inline in components** — must become network calls; latency, error
  handling, and auth now cross a real boundary.
- **Auth model change (`AuthenticationStateProvider` → BFF)** — server-held identity/circuit auth
  becomes the **BFF pattern**: an `HttpOnly` cookie session, server-side token custody/refresh, and a
  user-context endpoint React reads. The browser never holds a token; role-based rendering is
  reproduced client-side for UX *and* enforced at the BFF endpoint + service. Every role/claim/policy
  is preserved with full parity ([localization-and-auth.md](localization-and-auth.md) Part 2).
- **Complex-component rebuilds** — a rich Syncfusion/MudBlazor component (grid with server ops,
  scheduler, charts, tree grid, pivot, file manager, rich-text editor) must be **rebuilt** in
  React + TailwindCSS, not swapped for another library. Treat each as its own fidelity-ledger unit;
  when it can't be finished in an increment, ship a tracked placeholder and complete it via
  progressive enhancement ([ui-migration-strategy.md](ui-migration-strategy.md)).
- **Validation duplication** — FluentValidation runs server-side (preserved) and must be mirrored or
  surfaced client-side for UX; keep the server as the source of truth (and localize surfaced messages
  via i18next).
- **Localization framework change (`.resx` → i18next)** — server-side `IStringLocalizer`/`.resx`
  becomes **i18next** JSON in the SPA; every string externalized with en/pt parity, no hardcoded
  text, and backend-originated messages surfaced localized ([localization-and-auth.md](localization-and-auth.md) Part 1).
- **File upload/download, PDF/PIX/CSV/email flows** — server-generated artifacts now delivered over
  HTTP; verify content and headers end-to-end.

Each hotspot is a fidelity-ledger row and a required test target (Gate 2 + `agent-browser` E2E).
