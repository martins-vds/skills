---
name: migrating-blazor-to-react
description: "Master orchestrator for migrating a Blazor Server + Syncfusion (and MudBlazor) application to a React + TailwindCSS frontend backed by ASP.NET Core Web APIs, while preserving the existing C# domain models, services, application/business logic, EF Core data access, and SQL Server database. Syncfusion and MudBlazor are removed entirely and rebuilt in React + TailwindCSS — never ported or reused. Use this skill whenever the user wants to migrate, port, convert, modernize, split, or \"move\" a Blazor Server UI to React with an API backend — even if they only say \"turn our Blazor app into React\", \"separate the UI from the server\", \"expose our Blazor services as APIs and build a React SPA\", \"replace/remove Syncfusion/MudBlazor with React + Tailwind\", or \"get off the Blazor circuit\". Drives graph-first planning, incremental delivery and verification. Do NOT use it for a pure backend refactor with no React frontend, or for scaffolding a brand-new React app unrelated to an existing Blazor system."
---

# Migrating Blazor Server Applications to React + ASP.NET Core APIs

## What this is

A master **orchestrator**. It does not rewrite `.razor` files in isolation — it conducts a
disciplined, repeatable migration built on the methodology in
[references/methodology.md](references/methodology.md) (adapted from the
`migrating-java-to-django` skill's phase structure, sequencing, validation discipline, and
completeness controls) and on the sub-skills already installed in this repository
([references/repository-skills.md](references/repository-skills.md)).

**This is a technology migration within the same backend ecosystem, not a language rewrite.** The
C# domain models, services, application/business logic, EF Core data access, and SQL Server
database are **preserved and relocated/exposed** — never reinterpreted for its own sake. What
changes is the **UI layer** (Blazor Server + Syncfusion + MudBlazor → **React + TailwindCSS**) and
the **execution model** (a stateful server-side SignalR circuit → a React SPA talking to stateless
ASP.NET Core Web APIs).

**Syncfusion and MudBlazor are removed entirely — not ported.** The target UI is built with React +
TailwindCSS; no Syncfusion (Blazor *or* React) or MudBlazor component or package appears in the
migrated frontend, and there is no hybrid. Complex components that can't be fully rebuilt in an
increment become tracked React + Tailwind **placeholders**, never dropped screens. The Syncfusion
skills are used **for behavior analysis only**. This UI mandate is detailed in
[references/ui-migration-strategy.md](references/ui-migration-strategy.md).

**Announce at start:** "I'm using the migrating-blazor-to-react skill to orchestrate this
migration."

## Operating principles

1. **Orchestrate, never reimplement.** Every capability below already exists as a skill. Invoke
   it. If you catch yourself hand-writing something a skill covers (graphing, planning, API design,
   EF Core, React best practices, verification), stop and invoke the skill.
2. **Understand before planning. Plan before touching code. Get approval before migrating.** The
   gates in Phases 1→2→3 are non-negotiable.
3. **Increments, not a big bang.** Migrate the smallest dependency-ordered slice — typically one
   feature: its API endpoint(s) *and* its React screen(s) — that builds and tests green, then
   commit. Keep a working system at every step; the legacy Blazor app keeps running until its
   replacement is proven.
4. **Evidence over optimism.** A gate is "passed" only after its command runs in the current step.
5. **Reversible by default.** Work in an isolated branch/worktree; small commits; no destructive
   changes without validation and user consent. The original Blazor source (`SOURCE_DIR`) is
   **read-only**; all new code lands in `API_DIR` (ASP.NET Core Web API) and `FRONTEND_DIR` (React),
   with preserved C# logic relocated into a shared library (`SHARED_DIR`) only as the plan directs.
6. **The knowledge graph is mandatory, graph-first, and your source of truth.** Before any planning
   or code, generate a complete knowledge graph of the source with `understand`
   (`/understand <SOURCE_DIR>`) — **always**, regardless of codebase size, perceived complexity, or
   how complete the existing documentation looks. Thereafter the graph is your **primary interface**
   to the codebase: **query it first and as much as possible** (`understand-explain`,
   `understand-chat`) for component/service exploration, dependency analysis, call tracing, and
   locating UI↔backend relationships, and **base every decision on graph-derived relationships** —
   never code from assumptions, and never ignore the graph once it exists. **Trust the graph by
   default, but verify it** — it is authoritative, not infallible: cross-check it against the source
   when behavior is unexpected or an execution path has an unexplained gap, and when you find it
   wrong or incomplete, **correct the graph** (re-run `/understand`) and re-run any analysis built
   on the stale view (a discrepancy is critical — see Self-monitoring). **Read source files only
   when the graph genuinely cannot answer** (missing/incomplete data, or a critical detail to
   verify) — never out of habit or convenience (see the file-read gate in the guardrails). When the
   migration needs a technology you lack a skill for (a specific React/Tailwind library, a headless
   UI primitive, a charting/date lib), locate one with `find-skills` or research-and-bundle it with
   `self-learning` (`/learn`) before proceeding.
7. **Learn from your own mistakes — a migration is long and repetitive.** Recall prior lessons with
   `lessons-learned` before planning and before each increment, and capture a new lesson whenever a
   gate catches a recurring issue, a component/endpoint needs a second attempt, the user corrects
   you, or a Blazor↔React behavioral diff bites. The same mistake recurring across increments means
   you skipped the memory loop.
8. **Follow the requested approach exactly — never assume cost, scale, or feasibility.** Do not
   decide an operation is "too heavy," "too expensive," "too large," or "impractical," and do not
   infer limits the user never stated. Never silently swap the requested method for a cheaper one,
   downsample inputs, skip screens/components, batch, or approximate to "save time." If a **real,
   known** limit blocks the request (a tool/file cap, a context window, an API quota), **stop and
   surface it**, then ask how to proceed — *"there's a limit of N here; you asked for M; how would
   you like to proceed?"* Correctness and explicit user intent outrank inferred efficiency, every
   time. (This is why the graph in principle 6 runs regardless of size: "it's big" is never your
   call to optimize away.)
9. **High fidelity — account for every capability; lose nothing silently.** The migration is
   high-fidelity: **every** capability of the original — business logic, side effects, data
   transformations, error handling, integration behavior, config-driven branches, edge cases,
   "minor" features, **and the UI/UX itself** (screens/pages, routes & navigation, forms/inputs,
   user actions, state transitions: loading/error/success/empty, data bindings, conditional/
   role-specific rendering, UI-driven workflows and validation, component interaction patterns) —
   must be identified, understood, mapped, and either migrated or **explicitly documented as
   deferred/replaced, with justification and user approval**. **UI is functional, not cosmetic:**
   never skip a screen because the backend exists, merge/simplify flows without documented
   justification, or assume the UI can be "recreated later." Enumerate capabilities from the graph
   (structural) *and* from behavioral hotspots/tests the graph can't represent (implicit), and track
   each in a **fidelity ledger** (source → target → status → evidence). Functional equivalence is
   *validated, not assumed*; "it's only a minor feature/edge case/screen" is never a reason to drop
   it.
10. **Preserve the backend; extract, don't rewrite.** The C# domain models, services, application
    services, business rules, EF Core mappings, FluentValidation validators, and SQL Server schema
    are the **behavioral source of truth** and are preserved with **minimal reinterpretation**. The
    migration *relocates* this logic (e.g., out of the Blazor UI project into a shared library) and
    *exposes* it through ASP.NET Core Web API endpoints — it does **not** redesign stable, working
    C#. Only the surface that was coupled to the Blazor rendering/circuit model (component
    code-behind calling services directly, `@inject`ed state, server-side navigation) is
    transformed into API calls. **The database is not migrated** — EF Core + SQL Server stays;
    unnecessary rewrites of domain/data logic are a red flag, not progress.
11. **Externalize the plan — no hidden state.** Keep an explicit, continuously-updated plan (the
    Phase-2 `writing-plans` checkbox doc + the fidelity ledger + TodoWrite) that always shows all
    tasks, their order, dependencies, and current progress. **The instant** you discover a new task,
    reorder work (do B before A), defer something, or refactor the approach, **write it down** —
    before continuing. Never hold decisions or "I'll do this later" intentions only in your head:
    every deferral records the task, the reason, and when/how it'll be addressed. The plan must be
    self-contained enough that **another agent could pick it up cold** and know what's done, what
    remains, and why.
12. **The target UI stack is React + TailwindCSS — Syncfusion and MudBlazor are removed, not
    ported.** Every migrated screen/component is a React function component styled with TailwindCSS
    utilities. No Syncfusion (Blazor *or* React) or MudBlazor component or package survives into the
    migrated frontend; **no hybrid**, not even temporarily. Do not substitute another styled
    component library — build with React + Tailwind (any headless/unstyled primitive is an explicit,
    user-approved Phase-2 decision, never a default). Use the source and component documentation
    to understand behavior, not to shape the target implementation. When a complex component
    can't be fully rebuilt within an increment, create a React + Tailwind **placeholder** that
    preserves the screen, layout, and flow, clearly marks itself as refactoring-pending, and is
    tracked as a follow-up (principle 8: never skip UI for complexity). Full rules:
    [references/ui-migration-strategy.md](references/ui-migration-strategy.md).
13. **Standardized cross-cutting architecture — i18next localization + a BFF for auth.** Two
    mandatory, system-wide standards, enforced in every phase and gate: **(a) Localization uses
    `i18next`** (`react-i18next`) for *all* frontend text — every user-facing string (labels,
    messages, validation errors, notifications, "minor" elements) is externalized into i18next JSON
    resources, mapped from the source `.resx` (en-US + pt-BR) with key/value parity; **no hardcoded
    strings**, no alternative or custom i18n library. **(b) Authentication & authorization use the
    Backend-for-Frontend (BFF) pattern** — the ASP.NET Core `API_DIR` *is* the BFF: the React SPA
    holds **only an `HttpOnly` cookie session** and talks solely to the same-origin BFF, which owns
    OIDC/Identity login, **server-side token custody + refresh**, session, and authorization. The
    **frontend never handles tokens**; every protected operation goes through the BFF; and **every**
    role/claim/policy the Blazor app enforced is preserved at both the BFF endpoint and the service.
    No shortcut weakens authz or moves auth to the client. Full rules:
    [references/localization-and-auth.md](references/localization-and-auth.md).

## Orchestration map

The conductor's score — capability → repository skill, by phase. Invoke explicitly; do not inline
these. Full rationale and usage notes for each are in
[references/repository-skills.md](references/repository-skills.md).

| Phase | Capability | Skill(s) |
|-------|-----------|----------|
| 0 | Read any supplied spec/PDF | `fetch_webpage` / read tools (no `pdf` skill in this repo) |
| 0 | Recall prior migration lessons | `lessons-learned` |
| 1 | Knowledge base + structural/dependency graph of the Blazor source | `understand` — `/understand <SOURCE_DIR>` |
| 1 | Business domains, flows & bounded contexts | `understand-domain` |
| 1 | Onboarding artifact / query the graph | `understand-onboard`, `understand-chat` |
| 1 | Visualize the graph interactively | `understand-dashboard` |
| 1 | Architecture & stack blueprint (narrative) | `architecture-blueprint-generator` |
| 1 | Target architecture patterns (clean/hexagonal/layered) | `architecture-patterns` |
| 1 | **Understand (analysis-only)** how the source Syncfusion/MudBlazor components *behave* — never a migration target | Source markup, event handlers, component documentation and Blazor instructions |
| 2 | Explore intent, shape the target design | `brainstorming` |
| 2 | Write the bite-sized migration plan | `writing-plans` |
| 2 | Record significant architecture decisions | `create-architectural-decision-record` |
| 3 | **User approval gate** | this skill + `brainstorming` HARD-GATE |
| 4 | Isolated workspace | `using-git-worktrees` |
| 4 | Execute plan incrementally | `subagent-driven-development` (preferred) or `executing-plans` |
| 4 | Test-first per increment | `test-driven-development` |
| 4 | React + TailwindCSS component design, UX, and performance | `ui-ux-pro-max` (React/Tailwind/shadcn stack), `vercel-react-best-practices` |
| 4 | UI rebuild & placeholder strategy (React + Tailwind; Syncfusion/MudBlazor removed) | this skill — [references/ui-migration-strategy.md](references/ui-migration-strategy.md) |
| 4 | Official React / TailwindCSS / .NET docs | `microsoft-docs` |
| 4 | Resolve a unit's deps before transforming | `understand-explain`, `understand-chat` |
| 4 | Bootstrap runtime env / container best practices | `docker-expert` |
| 4 | Optimized Dockerfiles (build/runtime split) | `multi-stage-dockerfile` |
| 4 | Multi-service orchestration (React + API + SQL Server) | `docker-compose-orchestration` |
| 5 | ASP.NET Core Web API design (controllers/minimal APIs, DI, middleware, ProblemDetails, OpenAPI) | `aspnet-core` |
| 5 | Preserve/optimize EF Core data access (data tier stays) | `ef-core`, `optimizing-ef-core-queries` |
| 5 | Async correctness across the new API boundary | `csharp-async` |
| 5 | .NET best practices & performance auditing | `dotnet-best-practices`, `analyzing-dotnet-performance` |
| 5 | Auth via **BFF** (Blazor circuit/Identity/OIDC → ASP.NET Core BFF: cookie session, server-side token custody, authz) | `aspnet-core` (security & identity); this skill — [references/localization-and-auth.md](references/localization-and-auth.md) |
| 4/5 | **Localization** — map `.resx` (en/pt) → **i18next** JSON; externalize all strings | this skill — [references/localization-and-auth.md](references/localization-and-auth.md); `self-learning`/`microsoft-docs` for i18next |
| 5 | XML docs for the new public API surface | `csharp-docs` |
| 5 | NuGet package management for new projects | `nuget-manager` |
| 6 | Capture Blazor golden behavior | existing xUnit suite + `csharp-xunit` |
| 6 | Coverage measurement + gap-driven test loop | `dotnet-test-runner` + coverage collection |
| 6 | xUnit test authoring (API + preserved services) | `csharp-xunit` |
| 6 | Read-only review of test quality and flakiness | `test-review` |
| 6 | Test-data seeding for SQL Server integration tests | `db-seed` |
| 6 | Diagnose failures methodically | `systematic-debugging` |
| 6 | Prove claims before stating them | `verification-before-completion` |
| 6 | Change-impact / ripple analysis | `understand-diff` |
| 6 | End-to-end React UI / user-flow tests | `agent-browser`, `playwright-explore-website` |
| 7 | Graphs of the migrated system (post-migration) | `understand` — `/understand <FRONTEND_DIR>` *and* `/understand <API_DIR>` |
| 7 | Final high-fidelity verification pass (top-down + bottom-up, A–G report) | this skill — [references/final-verification.md](references/final-verification.md) |
| 7 | Structural-equivalence: compare source vs. migrated graphs | this skill — [references/graph-comparison.md](references/graph-comparison.md) |
| 7 | Code review (give/receive) + design-pattern review | `requesting-code-review`, `receiving-code-review`, `dotnet-design-pattern-review` |
| 7 | Integrate the branch | `finishing-a-development-branch` |
| 7 | Migration docs / README | `documentation-writer`, `create-readme` |
| * | Independent parallel work | `dispatching-parallel-agents` |
| * | Recall prior lessons; capture new ones from mistakes | `lessons-learned` |
| * | Find an existing skill for a gap | `find-skills` |
| * | Research & bundle a new skill for unfamiliar tech | `self-learning` — `/learn <topic>` |

## The workflow

```dot
digraph migrate {
  rankdir=TB;
  p0 [label="Phase 0: Intake paths + load contract" shape=box];
  p1 [label="Phase 1: Deep codebase understanding\n(MANDATORY FIRST)" shape=box];
  p2 [label="Phase 2: Migration plan (REQUIRED)" shape=box];
  gate [label="Phase 3: USER APPROVAL GATE" shape=diamond style=filled fillcolor=gold];
  p4 [label="Phase 4: Incremental migration\n(per-increment gates)" shape=box];
  p5 [label="Phase 5: API extraction &\ndata-tier preservation" shape=box];
  p6 [label="Phase 6: Continuous testing & validation" shape=box];
  mon [label="Self-monitor:\non plan? tests green?" shape=diamond];
  p7 [label="Phase 7: Finish & integrate\n(Gate 4: graph comparison)" shape=box style=filled fillcolor=lightgreen];

  p0 -> p1 -> p2 -> gate;
  gate -> p4 [label="approved"];
  gate -> p2 [label="changes requested"];
  p4 -> p5 -> p6 -> mon;
  mon -> p4 [label="yes, more increments"];
  mon -> p2 [label="deviation -> replan"];
  mon -> p7 [label="all increments done"];
}
```

Each phase below is a **compact summary**; the full step-by-step procedure for every phase lives in
[references/workflow.md](references/workflow.md) — read the relevant section as you enter the phase.
The always-on hard rules (Operating principles above; Self-monitoring, Guardrails, and Red flags
below) apply throughout and are not repeated per phase.

### Phase 0 — Intake & load the contract

Ask for and record the working locations, and **don't proceed until they're known**:
- **`SOURCE_DIR`** — the existing Blazor Server app (read-only original, e.g., `src/ExampleApp.UI/`).
- **`API_DIR`** — the new/extended ASP.NET Core Web API project (e.g., `src/ExampleApp.Api/`).
- **`FRONTEND_DIR`** — the new React app (e.g., `src/example-app-web/`).
- **`SHARED_DIR`** *(optional, plan-driven)* — extracted domain/application/service class libraries
  the API references (e.g., `src/ExampleApp.Core/`), so preserved C# logic is shared, not
  duplicated.

Read the three contract references — [methodology](references/methodology.md),
[translation-rules](references/translation-rules.md), [validation-metrics](references/validation-metrics.md) —
**and the full phase procedures in [references/workflow.md](references/workflow.md)**; extract any
supplied spec; then recall relevant `lessons-learned` cards. *(Full steps: workflow.md → Phase 0.)*

### Phase 1 — Deep codebase understanding (MANDATORY FIRST STEP)

Do **not** plan or migrate until this is complete. Spine: **(1)** survey the Blazor app — project
layout, `Program.cs` (DI, auth, SignalR, middleware), routing (`@page`), the Syncfusion & MudBlazor
component inventory, `Domain/`, `Services/`, `Data/` (EF Core + `ApplicationDbContext`), `Security/`,
external integrations (Refit clients, email, PIX, PDF, CSV); **(2)** read docs but **filter them** —
use understanding docs, **ignore migration/porting/status docs**, and never let docs replace or
outrank code; **(3) generate the knowledge graph with `/understand <SOURCE_DIR>` — always,
regardless of size, complexity, or doc completeness** (run from outside `SOURCE_DIR`; comprehensive,
code-derived, internally consistent; re-run if partial), then `understand-domain`,
`understand-onboard`, and `understand-chat` to interrogate it; **(4)** add a narrative blueprint
(`architecture-blueprint-generator`); **(5)** map the target (`architecture-patterns`; React app
structure; ASP.NET Core API layering) and derive the **leaf-first, feature-sliced** order;
**(6)** enumerate **every capability** — structural (from the graph), implicit/behavioral (side
effects, validation, error handling, config-driven branches, edge cases), *and* **UI** (every
`@page`/route, component, form, dialog, state transition, role-specific rendering, user flow) —
seeding the **fidelity ledger** (principle 9). **Graph-first from here on.**
*(Full steps: workflow.md → Phase 1.)*

### Phase 2 — Generate the migration plan (REQUIRED)

Don't improvise a plan. `brainstorming` (2–3 target designs — e.g., where preserved C# logic lives;
API shape [controllers vs minimal APIs]; React stack [Vite + React Router; state/data-fetching
approach]; the **React + TailwindCSS** UI approach (Syncfusion & MudBlazor are **removed, not
ported** — see [ui-migration-strategy.md](references/ui-migration-strategy.md)); the **placeholder
strategy** for complex components; auth strategy for the SPA; strangler-fig vs feature-by-feature;
get the user's choice) → `writing-plans` (saved under `docs/superpowers/plans/`). The plan **must**
include: leaf-first, feature-sliced decomposition; small buildable increments (API endpoint + React
screen per slice); per-unit Blazor→React and Blazor-Server→API mapping
([translation-rules](references/translation-rules.md)); the backend-extraction &
data-tier-preservation strategy (Phase 5); the coverage-driven testing approach; and a **risk
register** (§ hotspots — stateful circuit behavior, complex-component rebuilds & placeholder
coverage, auth, real-time updates). Record key choices with `create-architectural-decision-record`.
*(Full steps: workflow.md → Phase 2.)*

### Phase 3 — User approval gate (STRICT)

Present the plan and **stop**. Do not migrate, scaffold, or modify code until the user explicitly
approves. This inherits the `brainstorming` HARD-GATE. If the user requests changes, return to
Phase 2. Record the approved plan as the baseline for self-monitoring.

### Phase 4 — Incremental migration (NO BIG BANG)

Isolated worktree (`using-git-worktrees`); **all new code → `API_DIR`/`FRONTEND_DIR`/`SHARED_DIR`;
`SOURCE_DIR` read-only**. **Bootstrapping and every new service/dependency (the React app, the API,
the SQL Server container, any cache/broker) go through `docker-expert` + `multi-stage-dockerfile` +
`docker-compose-orchestration` — the authoritative mechanism, never improvised.** Execute with
`subagent-driven-development` (preferred) or `executing-plans`. Per increment (one feature slice):
**resolve deps from the graph** (`understand-explain`; files only as a gated last resort) →
**capture Blazor golden behavior** (existing xUnit tests / characterization) → **failing tests first**
(`test-driven-development`) → **transform**: extract/expose the backend as an API endpoint (Phase 5)
and **rebuild** the screen in **React + TailwindCSS** — never reusing Syncfusion/MudBlazor; use a
tracked placeholder for a complex component that can't be finished this increment
([translation-rules](references/translation-rules.md),
[ui-migration-strategy](references/ui-migration-strategy.md);
`ui-ux-pro-max`/`vercel-react-best-practices`) → **run the gates**
([validation-metrics](references/validation-metrics.md)) → small reversible commit → **capture a
`lessons-learned`** card on any surprise. *(Full steps + increment diagram: workflow.md → Phase 4.)*

### Phase 5 — API extraction & data-tier preservation (Blazor Server → ASP.NET Core APIs)

The analog of the reference migration's database phase — but here the data tier is **preserved**, and
the transformation is the **UI-to-API boundary**. Delegated to `aspnet-core`, never hand-rolled;
interleaved with Phase-4 feature increments. Per slice: identify the server-side behavior a Blazor
component invoked (via the graph) → **expose it as an API endpoint** (controller or minimal API) with
request/response **DTOs** and serialization → wire **auth via the BFF** (the `API_DIR` *is* the BFF:
the SPA holds only an `HttpOnly` cookie session; the BFF owns OIDC/Identity login, **server-side
token custody/refresh**, and authorization — the frontend never handles tokens;
[localization-and-auth.md](references/localization-and-auth.md)) → **localize** the screen's text via
**i18next** (mapped from `.resx`, no hardcoded strings) → map **real-time** behavior (SignalR circuit
auto-refresh → a SignalR client or polling) → **preserve** the domain
models, services, application services, business rules, FluentValidation, EF Core mappings, and SQL
Server schema unchanged (relocate into `SHARED_DIR` if the plan says so; **do not rewrite** — see
principle 10). Review data access with `ef-core` / `optimizing-ef-core-queries` and async with
`csharp-async`. *(Full steps: workflow.md → Phase 5.)*

### Phase 6 — Continuous testing & validation (coverage-driven, graph-informed)

**Measure-first and evidence-based — never test on guesswork.** Spine: **measure coverage first**
(`dotnet-test-runner` with coverage collection) → **graph-map** each gap → **learn from + transcribe legacy
tests** (the existing xUnit suite — preserve intent) → **targeted tests** per uncovered path for the
new API + preserved services (`csharp-xunit`) → **read-only review** (`test-review`) → **real-dependency
integration via Docker Compose — no mocks — + seed updates** (`db-seed` for SQL Server) →
**re-measure** until maximized. Coverage spans **unit, integration, and external-system** tests:
every external system the source uses (Refit/BrasilAPI/IBGE, email/SendGrid, PIX, PDF, CSV) is
integration-tested against the real service Compose provides (or a faithful stand-in), never mocked
when real is available. **Validate every React screen and user flow end-to-end with `agent-browser`
/ `playwright-explore-website`** against the running Compose stack — including **localization**
(no hardcoded strings; en/pt key parity; language switching) and **BFF auth/authz** (no tokens in the
browser; every protected op via the BFF; role/claim/policy parity; login/logout/session/expiry) per
[localization-and-auth.md](references/localization-and-auth.md). Also: blast-radius via
`understand-diff`, diagnose with `systematic-debugging`, gate claims with
`verification-before-completion`. *(Full procedure:
[references/testing-and-coverage.md](references/testing-and-coverage.md); phase steps: workflow.md →
Phase 6.)*

### Phase 7 — Finish & integrate

All increments migrated and per-increment gates green. **First, run the final high-fidelity
verification pass (MANDATORY) — [references/final-verification.md](references/final-verification.md):**
refresh **all** KB graphs (`/understand <SOURCE_DIR>`, `/understand <API_DIR>`,
`/understand <FRONTEND_DIR>`, even if they exist), then verify the whole system from **two
directions** — **top-down** from every screen/route/workflow (React UI fidelity + the backend/
integration/persistence behavior those screens trigger) and **bottom-up** from every non-UI
capability (background jobs, scheduled tasks, integrations, email/PIX/PDF/CSV flows, event handlers,
startup logic, non-screen endpoints, domain services, security/authorization paths). Compare the
Blazor source graph against the React + API graphs (Gate 4,
[graph-comparison.md](references/graph-comparison.md)) for missing screens/routes/services/endpoints/
integrations/dependencies, broken flows, and orphaned functionality; apply **trust-but-verify**;
validate real external integrations via Compose; and **write every gap into the repo plan as you
find it**. Run it **objectively, from first principles** — ignore migration-*progress* artifacts
(completed/deferred lists, status reports, prior reviews, even the ledger's own status labels) and
re-prove every capability from code + graphs. Emit the structured **A–G report**. Unresolved gaps
block completion. Then: `requesting-code-review` (+ `dotnet-design-pattern-review`) → address
feedback via `receiving-code-review` → optional `documentation-writer` / `create-readme` summary →
`finishing-a-development-branch` for merge/PR/cleanup. **Capture end-of-migration `lessons-learned`.**
*(Full steps: workflow.md → Phase 7.)*

## Self-monitoring (RELIABILITY REQUIREMENT)

Continuously compare actual progress to the approved plan.

```dot
digraph monitor {
  q1 [label="Increment matches the plan?" shape=diamond];
  q2 [label="Tests failing repeatedly\n(>=2 attempts, same increment)?" shape=diamond];
  cont [label="Continue to next increment" shape=box];
  replan [label="PAUSE -> reassess -> update plan\n(re-confirm with user if scope changes)" shape=box];
  stop [label="STOP -> surface issue to user\nwith evidence; request guidance" shape=box style=filled fillcolor=salmon];
  q1 -> cont [label="yes"];
  q1 -> replan [label="no / deviation"];
  cont -> q2;
  q2 -> stop [label="yes"];
  q2 -> q1 [label="no"];
}
```

- **Deviation from plan** → pause, reassess, update the plan; if the change alters scope or
  approach, re-confirm with the user before continuing.
- **Update the plan the moment reality changes it.** New task discovered, work reordered, something
  deferred, or approach refactored → record it in the plan/ledger **immediately**, not "after this
  step." If you catch yourself thinking "I'll come back to this," that thought is the trigger to
  write a plan entry (task + reason + when/how) before moving on. Nothing important lives only in
  your head.
- **Repeated failures** (same increment failing after a second honest attempt) → stop, do **not**
  continue blindly. Surface the failure with evidence and request guidance.
- **Accumulating inconsistencies** (behavior mismatches, drift from the rules) → stop and resolve
  before proceeding.
- **A graph discrepancy is a critical signal, not noise.** If the code contradicts the graph,
  behavior is unexpected, or an execution path has an unexplained gap → validate via code
  inspection, **fix the graph** (re-run `/understand`), and re-run the analyses that relied on it
  before continuing. Never proceed on a graph you have evidence is wrong.
- **A real limit is a question, not a workaround.** If a tool/file/quota/context limit actually
  blocks the requested operation, STOP and surface it with the specifics — *"there's a limit of N;
  you asked for M; how do you want to proceed?"* — and wait for direction. Never silently scope
  down, sample, skip, or batch around it, and never infer a limit you haven't actually hit.
- **Every stop is a lesson.** When a deviation or repeated failure forces a pause, capture what
  went wrong and the prevention rule with `lessons-learned` before moving on.

## Execution constraints / guardrails

The **Operating Principles** above are binding throughout. These add the operational specifics they
reference (everything else — graph-first, no-assumptions, containerization, coverage/integration,
graph comparison, high fidelity, UI, backend preservation, externalized plan — lives in those
principles and the phase summaries, and is not repeated here):

- **File-read gate (graph-first).** The graph is the primary interface; raw files are a *secondary*
  source for deep inspection or gap-filling. **Before reading any source file:** (1) try to answer
  from the graph (`understand-explain`, `understand-chat`); (2) re-query from a different angle if
  the first answer is thin; (3) confirm the detail genuinely isn't derivable. Only then read — the
  minimum needed — and note why. Convenience, habit, or "raw code is easier" don't qualify. (A
  likely-wrong graph *is* a case the graph can't answer, so a verification read is justified — then
  fix the graph per principle 6.)
- **Safety & reversibility.** `SOURCE_DIR` is read-only — never modify the original Blazor app to
  "ease" the migration: read it freely, but write only to `API_DIR`/`FRONTEND_DIR`/`SHARED_DIR`/
  workspace (incl. graph artifacts). No destructive change without validation; hard-to-reverse
  actions (dropping DB objects, force-push, deleting source, removing the working Blazor app) need
  explicit user consent. No skipping gates to "save time"; prefer reversible, incremental edits over
  large rewrites.
- **Behavioral source of truth is the Blazor original** (and its preserved C# services / EF Core /
  SQL Server). Intentional divergences are documented and user-approved, never silent.

## Stop conditions (red flags)

| Thought | Reality |
|---------|---------|
| "I'll just rewrite the components quickly" | Phase 1 understanding comes first. Always. |
| "I don't need approval for this part" | Phase 3 is strict. No migration without approval. |
| "Migrate everything, then test" | Big-bang is forbidden. Increment + gate + commit. |
| "I'll redesign the services while I'm here" | Preserve the backend (principle 10). Extract & expose; don't rewrite stable C#. |
| "I'll re-model the database for React" | The DB is **not** migrated. EF Core + SQL Server stay. |
| "The test is flaky, move on" | Repeated failure = stop + surface to user. |
| "No skill for this React library, I'll wing it" | `find-skills`; if none exists, `self-learning` (`/learn`). |
| "I hit this exact error last increment" | You skipped the memory loop — recall/capture with `lessons-learned`. |
| "I'll map the deps in my head / assume how this component behaves" | Query the graph (`understand-explain`/`-chat`); never code from assumptions. |
| "It's easier to just open the .razor file / read the code directly" | Graph is the primary interface; read files only via the file-read gate, then the minimum. |
| "The graph doesn't show it" / "the code contradicts the graph" | Trust but verify: inspect code, correct the graph, re-run affected analyses. |
| "The docs/README are thorough — I'll skip the graph" | Docs never outrank code or excuse skipping; build and verify against the graph, any size. |
| "There's a porting/migration guide in the repo — I'll follow it" | Ignore migration/transformation/status docs; producing those is this skill's job. |
| "It's huge/expensive — I'll sample, subset, or skip some screens" | No assumed limits, no downsampling. Do as asked; if a real limit blocks you, stop and ask. |
| "I'll just write a quick Dockerfile / compose by hand" | Bootstrapping & every new service go through the Docker skills, never hand-rolled. |
| "I wrote some tests, coverage is probably fine" | Measure first; uncovered paths drive the tests. |
| "I'll mock the DB / stub the ERP/email/PIX; unit tests are enough" | Integration-test the real services Compose provides — data, errors, state sync; no mocks when real. |
| "All increments migrated / tests pass — we're done" | Not until Gate 4: compare the migrated graphs vs the source; sampled tests can't prove completeness. |
| "Validated the screens, so the final pass is covered" | Final pass is bidirectional: top-down (UI) **and** bottom-up (non-UI jobs/integrations) are both mandatory. |
| "The plan says this was done/deferred" | Final pass is objective: progress labels are claims to re-prove from code + graphs, not evidence. |
| "It's a minor feature / edge case — I'll skip it" | High fidelity: every capability is migrated or documented deferred/replaced in the ledger. |
| "The backend's done — the React UI is cosmetic / comes later" | UI is first-class: inventory every screen & flow, validate with `agent-browser`; a missing screen is a missing capability. |
| "I'll merge/simplify these flows" | No silent flow changes — document, justify, get approval in the ledger. |
| "Syncfusion has a React version — I'll just port to that" | Syncfusion & MudBlazor are **removed**, not ported. Rebuild in React + TailwindCSS. |
| "I'll keep MudBlazor/Syncfusion for this one hard screen" | No hybrid — no old UI library or package survives into the target, not even temporarily. |
| "I'll swap Syncfusion for MUI/Ant to save time" | No styled component-library replacement by default; build with React + Tailwind (headless primitives only if user-approved in Phase 2). |
| "This grid/scheduler is too complex to rebuild now — I'll skip it" | Never skip: build a React + Tailwind **placeholder** that preserves layout/flow, marks itself pending, and tracks the rebuild task. |
| "I'll hardcode this label / use react-intl / a quick custom i18n" | Localization is **i18next only**; every string is externalized with en/pt key parity — no hardcoded text, no alternative library (principle 13). |
| "The SPA can hold the JWT / refresh the token in JS" | No tokens in the browser. Auth is **BFF-only**: `HttpOnly` cookie ↔ BFF; the BFF holds/refreshes tokens (principle 13). |
| "A client-side route guard is enough authorization" | AuthZ is enforced at the **BFF endpoint + service**; every source role/claim/policy is preserved. Client guards are UX only. |
| "I'll circle back / update the plan later" | No hidden state: record the task/reorder (task + reason + when/how) in the plan now. |
