# Migration Workflow — full phase procedures

The detailed companion to the **The workflow** section of `SKILL.md`. SKILL.md carries a compact
summary of each phase plus the always-on hard rules (Operating principles, Self-monitoring,
Guardrails, Red flags); this file holds the full step-by-step procedure. Read the relevant phase
here as you enter it. The hard rules in SKILL.md always apply and are not repeated in full here.

## Contents
- Phase 0 — Intake & load the contract
- Phase 1 — Deep codebase understanding (mandatory KB graph)
- Phase 2 — Generate the migration plan (React+Tailwind, i18next, BFF, placeholders)
- Phase 3 — User approval gate (strict)
- Phase 4 — Incremental migration (per-increment loop)
- Phase 5 — API extraction, BFF auth & i18next localization; data-tier preservation
- Phase 6 — Continuous testing & validation (coverage, integration, E2E, localization/auth)
- Phase 7 — Finish & integrate (final verification pass)

## Phase 0 — Intake & load the contract

**First, establish the working locations — ask the user and record them before anything else:**

- **`SOURCE_DIR`** — the existing Blazor Server app (e.g., `src/ExampleApp.UI/`). **Read-only**
  source of truth; **never modified**.
- **`API_DIR`** — the new/extended ASP.NET Core Web API project (e.g., `src/ExampleApp.Api/`).
- **`FRONTEND_DIR`** — the new React app (e.g., `src/example-app-web/`).
- **`SHARED_DIR`** *(optional, decided in Phase 2)* — a class library holding the preserved
  domain/application/service/EF Core code (e.g., `src/ExampleApp.Core/`) referenced by both the
  legacy app (while it still runs) and the new API, so the C# logic is **shared, not duplicated**.

If the user hasn't said, ask plainly and don't proceed until at least `SOURCE_DIR`, `API_DIR`, and
`FRONTEND_DIR` are known. Reuse these paths everywhere below.

Then read [methodology.md](methodology.md), [translation-rules.md](translation-rules.md), and
[validation-metrics.md](validation-metrics.md) — the fixed contract for the whole migration. Extract
any supplied spec. Then **recall prior migration lessons** with `lessons-learned` — load any
`docs/lessons/` cards relevant to this codebase, Blazor→React, ASP.NET Core APIs, or the data tier,
and treat them as constraints.

## Phase 1 — Deep codebase understanding (MANDATORY FIRST STEP)

Do **not** generate a plan or migrate anything until this phase is complete. Produce a written
understanding artifact, not just a mental model.

> **The knowledge graph is non-negotiable.** You MUST generate it (step 3) *every time* — regardless
> of codebase size, regardless of perceived complexity, and **regardless of how complete the
> documentation looks**. Existing docs are never a reason to skip or shrink this step.

1. **Survey the whole Blazor app.** Project/solution files (`.csproj`, `.sln`), `Program.cs` (DI
   registrations, authentication/authorization, SignalR/Azure SignalR, middleware, localization,
   feature management), routing (`@page` directives), the **component inventory** under
   `Components/` (pages, layouts, shared components), the **Syncfusion & MudBlazor components in
   use**, `Domain/` (entities, DTOs, value objects, validation, constants), `Services/` (domain +
   application services and external integrations — Refit/BrasilAPI/IBGE, email/SendGrid, PIX, PDF/
   QuestPDF, CSV, receipts), `Data/` (`ApplicationDbContext`, configurations, interceptors,
   migrations), `Security/` (authorization, identity), and `AppState`.
2. **Read existing documentation — but filter it, and never let it substitute for code analysis.**
   Use docs that explain the *current* system (architecture, business rules, requirements) alongside
   the **existing xUnit test suite** (your cheapest source of intended behavior and first reuse
   target in Phase 6). **Ignore** any *migration/porting/status* documentation (migration guides,
   progress checklists, "already migrated" notes) — producing those is this skill's job, not an
   input. Docs are hints, never the authority; their completeness never excuses skipping the graph.
3. **Generate the knowledge base + dependency graph (MANDATORY).** Run `/understand <SOURCE_DIR>`
   from **outside** `SOURCE_DIR` so the `.understand-anything/` graph lands in your workspace, not
   in the pristine source. The graph must be **comprehensive, internally consistent, and derived
   primarily from the code**, representing files, components, classes, functions, services, imports,
   inheritance/call edges, **and — critically — UI↔backend relationships** (which component calls
   which service, which `@page` maps to which route, which service hits the DB or an external
   system). If it comes back partial, re-run/expand it. **Trust it by default, verify as you go**
   (principle 6). Then:
   - `understand-domain` — extract business domains, flows, and steps (multi-branch, roles,
     appointments, billing) — raw material for feature-slice decomposition.
   - `understand-onboard` — produce the written understanding artifact.
   - `understand-dashboard` — optionally visualize the graph for exploration.
   - `understand-chat "<question>"` — interrogate the graph while planning/migrating (e.g., "which
     components call `InvoiceService`?", "which pages are `[Authorize]`-gated and by what role?",
     "which components subscribe to SignalR/auto-refresh?").
   Re-run `/understand` incrementally as code changes.
4. **Add a narrative blueprint** with `architecture-blueprint-generator` to complement the graph
   with prose on modules, layers, boundaries, and data flow.
5. **Map the target** with `architecture-patterns` (how the current layering lands in a React SPA +
   ASP.NET Core API, and whether preserved logic moves to `SHARED_DIR`) and derive the **leaf-first,
   feature-sliced migration order** by topologically sorting the dependency graph.
6. **Enumerate every capability into the fidelity ledger (high fidelity, principle 9).** From the
   graph, list **structural** capabilities (pages/routes, components, services, endpoints-to-be,
   integrations, jobs). From the flagged hotspots and legacy tests, list **implicit/behavioral**
   ones (validation rules, error handling, config-driven branches, soft-delete/tenant filters, edge
   cases, "minor" features). Inventory **every UI capability**: each `@page`/route, component,
   dialog, form (and each field/validation/conditional), toolbar action, state transition
   (loading/error/success/empty), role-/branch-specific rendering, and multi-step user flow (screens
   as graph nodes, flows as edges). Seed the living **fidelity ledger** (capability → kind → intended
   target → status → evidence; see [graph-comparison.md](graph-comparison.md)). Nothing is allowed to
   fall off this list.

**Graph-first from here on.** Answer every structural question by **querying the graph**
(`understand-chat`, `understand-explain`); opening a source file is a last resort gated by the
SKILL.md guardrail.

**Exit criterion:** you can name every page/route, its components, the services and endpoints it
needs, its DB/external touch points, its auth requirements, its real-time behavior, and its
complexity category.

## Phase 2 — Generate the migration plan (REQUIRED)

Use the superpowers planning skills — do not improvise a plan.

1. Invoke `brainstorming` to explore intent, constraints, and 2–3 target-design approaches. Decide
   with the user:
   - **Where preserved C# lives** — extract `Domain/`+`Services/`+`Data/` into `SHARED_DIR`, or
     reference the existing assembly.
   - **API shape** — controller-based Web API vs. minimal APIs; versioning; ProblemDetails; OpenAPI.
   - **React stack** — build tool (Vite), routing (React Router), server-state/data-fetching
     (e.g., TanStack Query), form lib; **the UI is React + TailwindCSS — Syncfusion & MudBlazor are
     removed, not ported, and no styled component-library replaces them** (Part D/E,
     [ui-migration-strategy.md](ui-migration-strategy.md)). Any headless/unstyled primitive (for
     accessible dialogs/menus) is an explicit, ADR-recorded decision here — never a default.
   - **Placeholder strategy** — confirm the tiered rebuild + placeholder rules for complex
     components ([ui-migration-strategy.md](ui-migration-strategy.md)): which components are likely
     Tier-3, how placeholders are marked, and how their follow-ups are tracked.
   - **Auth & authorization (BFF — mandatory)** — the `API_DIR` is implemented as a **Backend-for-
     Frontend**: `HttpOnly` cookie session browser↔BFF, **server-side token custody/refresh**, OIDC/
     Identity login, and a user-context endpoint. The SPA never holds tokens. Confirm the OIDC/
     Identity wiring and how source roles/claims/policies map through ([localization-and-auth.md](localization-and-auth.md) Part 2).
   - **Localization (i18next — mandatory)** — namespaces/resource layout for **i18next**; inventory
     the `.resx` (en/pt) keys to migrate; language switching ([localization-and-auth.md](localization-and-auth.md) Part 1).
   - **Real-time** — SignalR client vs. polling/SSE for the auto-refresh screens.
   - **Cutover strategy** — strangler-fig (route-by-route behind a proxy) vs. feature-by-feature vs.
     big-cutover; how the legacy Blazor app coexists during migration.
2. Invoke `writing-plans` to produce a bite-sized, checkbox plan saved under
   `docs/superpowers/plans/`. The plan **must** include:
   - **Codebase decomposition** — feature slices in dependency-graph (leaf-first) and complexity
     order.
   - **Migration increments** — each small, buildable, testable: one slice's API endpoint(s) + its
     React screen(s).
   - **Blazor→React & Blazor-Server→API mapping** — per unit, citing
     [translation-rules.md](translation-rules.md) Parts A/B/D/E.
   - **Data-tier preservation strategy** — Part C (no schema migration; DTOs at the boundary).
   - **Localization & auth strategy** — i18next resource/namespace layout + `.resx`→JSON key
     inventory, and the BFF auth/authz model (cookie session, server-side tokens, role/claim/policy
     mapping) ([localization-and-auth.md](localization-and-auth.md)).
   - **Testing & validation approach** — golden-behavior capture + mirrored tests + the gates
     (Phase 6 / validation-metrics.md) + `agent-browser` E2E per screen (incl. localization + BFF auth).
   - **Risk register** — the methodology §7 hotspots (stateful circuit, real-time, the BFF auth
     model + role/claim/policy parity, localization coverage, complex-component rebuilds & placeholder
     coverage, validation duplication, file/PDF/PIX/CSV flows) and any Tier-3 component likely to need
     a placeholder first.
   Record significant decisions with `create-architectural-decision-record`.

The plan is a **living document** (principle 11): every later discovery, reordering, deferral, or
approach change is written back immediately, so it always reflects all tasks, order, dependencies,
and progress, and stays self-contained enough for another agent to continue cold.

## Phase 3 — User approval gate (STRICT)

Present the plan and **stop**. Do not migrate, scaffold, or modify code until the user explicitly
approves. This inherits the `brainstorming` HARD-GATE. If the user requests changes, return to
Phase 2. Record the approved plan as the baseline for self-monitoring.

## Phase 4 — Incremental migration (NO BIG BANG)

Create/confirm an isolated workspace with `using-git-worktrees`. **All new code is written into
`API_DIR` / `FRONTEND_DIR` / `SHARED_DIR`; `SOURCE_DIR` is only ever read** and must stay unchanged.

**Bootstrapping & containerization — use the Docker skills, never improvise.** Scaffolding the React
app and the API, standing up the runtime, and introducing **any new service or dependency** (the
React dev/prod server, the API, the SQL Server container, any cache/broker) MUST go through:
- `docker-expert` — container best practices and image-design decisions.
- `multi-stage-dockerfile` — every Dockerfile (build/runtime split, minimal final image; e.g., a
  Node build stage + static-serve stage for React, a .NET SDK→runtime split for the API).
- `docker-compose-orchestration` — the multi-service setup wiring React + API + SQL Server (+ any
  cache/broker) with health checks and dependency ordering.
Do **not** hand-write Dockerfiles or compose files ad hoc, skip containerization, or partially apply
these skills. The **real SQL Server** the app uses should be a Compose service so integration and E2E
tests run against it (Phase 6).

Then execute the plan with `subagent-driven-development` (preferred — fresh subagent per increment +
two-stage review) or `executing-plans`. Keep the plan/ledger/TodoWrite **continuously updated as you
execute** (principle 11). For **each** increment (one feature slice), run the loop:

```dot
digraph increment {
  rankdir=LR;
  a [label="Resolve deps\n(graph context)" shape=box];
  b [label="Capture Blazor\ngolden behavior" shape=box];
  c [label="Write failing\ntests (TDD)" shape=box];
  d [label="Extract/expose API\n+ build React screen" shape=box];
  e [label="Build + run\n(API + web)" shape=box];
  f [label="Run gates" shape=diamond];
  g [label="Commit\nincrement" shape=box];
  a->b->c->d->e->f;
  f->g [label="all pass"];
  f->d [label="fail: fix"];
}
```

- **Resolve dependencies from the graph first** so the transformation context is complete
  (methodology §2). Pull the slice's components, injected services, the endpoints it will call, the
  domain/DTO types, and its auth/real-time needs from the graph with `understand-explain <file-or-
  symbol>` (and `understand-chat` for follow-ups) — base the transform on **graph-derived
  relationships, never assumptions**. Open a source file only when the graph is missing a detail you
  genuinely need — read the minimum.
- **Capture Blazor golden behavior** — run the existing xUnit tests for the services this slice
  uses and record inputs → outputs; where none exist, write characterization tests
  (`csharp-xunit`). This is the Gate-2 baseline.
- **Test-first** with `test-driven-development` — write failing tests for the new API endpoint
  (and, where practical, the React component) before implementing.
- **Transform** (Part A/B/D/E): (Phase 5) extract/expose the server behavior as an API endpoint with
  DTOs, preserving the underlying service; then **rebuild** the screen in **React + TailwindCSS**
  consuming it (`ui-ux-pro-max` for Tailwind/React, `vercel-react-best-practices`; official docs via
  `microsoft-docs`) — **never** reusing Syncfusion/MudBlazor (analysis-only). For a Tier-3 complex
  component that can't be finished this increment, ship a tracked React + Tailwind **placeholder**
  ([ui-migration-strategy.md](ui-migration-strategy.md)). Preserve every field, flow, validation,
  state, and role check.
- **Gate** every increment on [validation-metrics.md](validation-metrics.md) before committing.
  Small, reversible commits only.
- **Capture a lesson** with `lessons-learned` whenever an increment surprises you (a Tailwind rebuild
  gotcha for a complex component, a stateful-circuit behavior, an auth mismatch, a serialization/DTO
  issue). Recall relevant cards before the next increment.

## Phase 5 — API extraction & data-tier preservation (Blazor Server → ASP.NET Core APIs)

Interleave with Phase 4 for each feature slice; delegated to `aspnet-core`, never hand-rolled. This
is the reference migration's Phase-5 slot, **repurposed** because the DB is preserved, not migrated.

1. **Identify the server behavior behind the slice** — from the graph, what services/methods the
   Blazor component invoked, what it returned to the markup, what auth it required, and whether it
   was real-time.
2. **Design the endpoint(s)** with `aspnet-core` — controller or minimal API per the plan; route,
   verb, request/response **DTOs**, ProblemDetails for errors, OpenAPI annotation, `[Authorize]` +
   the same policy/role the page enforced.
3. **Map domain ↔ DTO** — never serialize EF Core entities; define DTOs and a consistent mapping.
   Use `ef-core` to keep queries efficient (project to DTOs; avoid new N+1s) and
   `optimizing-ef-core-queries` where a query is hot; `csharp-async` for correct async all the way
   through.
4. **Preserve the backend (principle 10)** — the domain models, services, application services,
   business rules, FluentValidation, EF Core configurations, `SoftDeleteInterceptor`, and SQL Server
   schema are kept as-is (relocated into `SHARED_DIR` if the plan says so). **No schema migration.**
   Multi-branch/tenant and soft-delete filters must survive unchanged.
5. **Wire auth via the BFF (principle 13)** — the `API_DIR` is the BFF: browser↔BFF `HttpOnly` cookie
   session + antiforgery; the BFF runs OIDC/Identity login (reuse `Microsoft.Identity.Web`/
   OpenIdConnect already present), keeps **access/refresh tokens server-side**, refreshes them, and
   exposes login/logout + a user-context endpoint. The SPA never holds a token. Enforce
   `[Authorize]`/policies on **every** BFF endpoint *and* keep service-level checks — the React route
   guard is UX only. Map every source role/claim/policy through with full parity
   ([localization-and-auth.md](localization-and-auth.md) Part 2). Design with `aspnet-core` (security
   & identity); research BFF specifics with `self-learning`/`microsoft-docs` if needed.
6. **Localize the slice (principle 13)** — externalize the screen's strings into **i18next** JSON
   (mapped from `.resx`, en/pt parity), and ensure BFF/FluentValidation messages are surfaced
   localized ([localization-and-auth.md](localization-and-auth.md) Part 1). No hardcoded UI text.
7. **Map real-time** — where a screen auto-refreshed via the circuit, add a SignalR client
   connection (or polling/SSE per the plan) and verify the update path end-to-end.
8. **Add API docs** with `csharp-docs`; manage any new packages with `nuget-manager`.

## Phase 6 — Continuous testing & validation (coverage-driven, graph-informed)

Testing is **measure-first and evidence-based** — never write tests on guesswork. Follow the full
procedure in [testing-and-coverage.md](testing-and-coverage.md); the mandatory spine:

1. **Measure coverage first** (`dotnet-test-runner` with coverage collection — e.g., `dotnet test
   --collect:"XPlat Code Coverage"` for the API/services; the React test runner's coverage for the
   frontend) **before** generating any test, and again before claiming any gain.
2. **Map every gap** to its function/component/endpoint/branch/path, **grounded in the knowledge
   graph** (`understand-explain`, `understand-chat`).
3. **Learn from + transcribe legacy tests** — analyze the existing xUnit suite (patterns, setup,
   assertions, edge cases, data setup), correlate old test → old code → new API/service via the
   graph, then **adapt** the relevant ones to the new API surface, preserving intent (Gate 2). Never
   blind-copy.
4. **Generate targeted tests** for the remaining uncovered lines/branches/paths on the new API +
   preserved services (`csharp-xunit`), and for React components/hooks. Review them separately with `test-review`.
5. **Integration-test against real dependencies** — whenever Docker Compose provides the **real SQL
   Server**, exercise persistence against it (not mocks/in-memory): connections, schema, queries,
   transactions, soft-delete/tenant filters, failure modes. **Update the seed** (`db-seed`) so tests
   can actually run. Integration-test **every external system** the source uses (BrasilAPI/IBGE via
   Refit, SendGrid email, PIX, QuestPDF, CSV) against the real service or a faithful stand-in — data
   flows, request/response, error scenarios, and state sync — never mocked when real is available.
6. **Re-measure and repeat** until coverage is maximized and persistence/integration paths are
   exercised.
7. **UI & end-to-end user-flow tests (React)** — drive the running Docker-Compose stack with
   `agent-browser` (or `playwright-explore-website`) to validate complete journeys (entry →
   navigation → action → result), multi-step workflows, error flows, edge cases, role-/branch-
   specific behavior, and data-driven UI: screens render, flows execute fully, data appears
   correctly, errors are handled (loading/error/success/empty), and UI-triggered integration paths
   (API + external systems) are exercised against real services. Each validated flow is ledger
   evidence (testing-and-coverage.md §12).
8. **Localization & auth/authz validation (principle 13)** — verify **no hardcoded UI strings**
   remain, every rendered path uses i18next, every key has en + pt parity, and language switching +
   backend-originated (validation/error) messages render localized. Verify **every protected
   operation goes through the BFF**, **no tokens reach the browser** (only the `HttpOnly` cookie),
   **role/claim/policy parity** with the source (each enforced at BFF + service), and correct
   **session behavior** (login/logout/expiry/refresh/401 handling) — end-to-end against the real
   stack ([localization-and-auth.md](localization-and-auth.md); testing-and-coverage.md §12a).

Also: check blast radius with `understand-diff` before committing; diagnose failures with
`systematic-debugging` (never paper over a red test); and gate every completion claim through
`verification-before-completion`.

## Phase 7 — Finish & integrate

When all increments are migrated and per-increment gates are green:

1. **Final high-fidelity verification pass (MANDATORY)** — the exhaustive end-of-migration audit;
   follow [final-verification.md](final-verification.md). **Refresh all graphs** (`/understand
   <SOURCE_DIR>`, `/understand <API_DIR>`, `/understand <FRONTEND_DIR>`, even if they exist), then
   verify the whole system **bidirectionally**: **top-down** from every screen/route/menu/workflow
   (React UI fidelity + the backend/integration/persistence behavior those screens trigger) and
   **bottom-up** from every non-UI capability (background/scheduled work, integrations, email/PIX/
   PDF/CSV flows, event handlers, startup logic, non-screen endpoints, domain services, security/
   authorization/soft-delete paths). Run the source↔(API+frontend) **graph comparison** (Gate 4,
   [graph-comparison.md](graph-comparison.md)) as the core mechanism; apply trust-but-verify on any
   suspected graph gap; include **real external-system** integration validation via Compose;
   reconcile everything against the fidelity ledger so **nothing is left behind**; **write each gap
   into the repo plan as you find it** (tagged UI/non-UI, top-down/bottom-up, with sequencing +
   continuity notes); and emit the structured **A–G report**. Unresolved gaps block completion.
2. **Review** — `requesting-code-review` (and `dotnet-design-pattern-review` for the API/service
   design), then address feedback via `receiving-code-review`.
3. **Document** (optional) — a migration summary with `documentation-writer` / `create-readme`.
4. **Integrate** — hand off to `finishing-a-development-branch` for merge/PR/cleanup.
5. **Capture end-of-migration `lessons-learned`** — the reusable patterns, pitfalls, and gotchas so
   the next slice/app migrates faster.
