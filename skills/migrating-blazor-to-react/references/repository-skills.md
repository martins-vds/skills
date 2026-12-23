# Repository Skill Reuse

This migration **orchestrates existing repository skills** rather than reinventing their
capabilities (SKILL.md principle 1). This file is the discovery result required by the migration
brief: which skills in this repository are relevant, **why**, and **how** the migration uses each.
Prefer these over ad-hoc approaches; when a needed capability has **no** skill, locate one with
`find-skills` or research-and-bundle it with `self-learning` (`/learn`) before proceeding.

The single most important reused skill is the methodology reference itself:

- **`migrating-java-to-django`** — the **methodology template**. This skill's phase structure,
  sequencing, gates, graph-first discipline, fidelity ledger, graph comparison, and final
  verification pass are all **adapted from it** (see [methodology.md](methodology.md)). It is a
  reference for *process*, not for its Java/Python/Oracle implementation details.

## Knowledge-graph skills (mandatory, graph-first)

These power the mandatory KB-graph requirement and all graph-first reasoning (principle 6).

| Skill                               | Why relevant                                                             | How used                                                                                        |
| ----------------------------------- | ------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------- |
| `understand` (`/understand <path>`) | Generates the code-derived knowledge graph — the primary source of truth | Phase 1 on `SOURCE_DIR`; Phase 7 on `API_DIR` + `FRONTEND_DIR`; re-run on drift                 |
| `understand-domain`                 | Extracts business domains/flows/bounded contexts                         | Phase 1 — raw material for feature-slice decomposition (branches, roles, appointments, billing) |
| `understand-chat`                   | Natural-language querying of the graph                                   | Throughout — dependency/call/auth/real-time questions before touching code                      |
| `understand-explain`                | Deep explanation of a file/function/module                               | Per-increment dependency resolution (Phase 4)                                                   |
| `understand-diff`                   | Change-impact / ripple analysis of a diff                                | Phase 6 — blast radius before committing                                                        |
| `understand-onboard`                | Written understanding artifact                                           | Phase 1 deliverable                                                                             |
| `understand-dashboard`              | Interactive graph visualization                                          | Phase 1 exploration (optional)                                                                  |

## Architecture & planning skills

| Skill                                  | Why relevant                                   | How used                                                                         |
| -------------------------------------- | ---------------------------------------------- | -------------------------------------------------------------------------------- |
| `architecture-blueprint-generator`     | Narrative architecture/stack blueprint         | Phase 1 — complements the graph with prose on layers/boundaries                  |
| `architecture-patterns`                | Clean/hexagonal/layered target design          | Phase 1/2 — how preserved logic lands in `SHARED_DIR` + API; React app structure |
| `brainstorming`                        | Explore intent & 2–3 target designs; HARD-GATE | Phase 2 — API shape, React stack, component libs, auth, real-time, cutover       |
| `writing-plans`                        | Bite-sized checkbox plan (living doc)          | Phase 2 — the externalized migration plan under `docs/superpowers/plans/`        |
| `create-architectural-decision-record` | Record significant decisions                   | Phase 2 — component-library choice, auth model, `SHARED_DIR` extraction          |
| `using-git-worktrees`                  | Isolated workspace                             | Phase 4 — reversible, isolated migration branch                                  |
| `subagent-driven-development`          | Fresh subagent per increment + review          | Phase 4 — preferred execution model                                              |
| `executing-plans`                      | Single-session plan execution                  | Phase 4 — alternative to subagent-driven                                         |
| `dispatching-parallel-agents`          | Independent parallel work                      | Any phase — parallelizable, non-conflicting slices                               |

## Backend (ASP.NET Core API) & preserved-logic skills

The backend is **preserved and exposed**, not rewritten (principle 10) — these skills support the
API boundary and keep the preserved C# healthy.

| Skill                          | Why relevant                                                                                                    | How used                                                             |
| ------------------------------ | --------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------- |
| `aspnet-core`                  | Canonical Web API design (controllers/minimal APIs, DI, middleware, ProblemDetails, OpenAPI, SignalR, security) | Phase 5 — the authoritative API-extraction mechanism                 |
| `ef-core`                      | EF Core best practices (tracking, async, DTO projection)                                                        | Phase 5 — keep preserved data access correct across the new boundary |
| `optimizing-ef-core-queries`   | Fix N+1 / slow queries                                                                                          | Phase 5/6 — watch for new N+1s introduced by per-request endpoints   |
| `csharp-async`                 | Async correctness                                                                                               | Phase 5 — async all the way through the new API                      |
| `dotnet-best-practices`        | General .NET/C# quality                                                                                         | Gate 3 — idiomatic API/service code                                  |
| `analyzing-dotnet-performance` | Performance anti-pattern audit                                                                                  | Gate 3/6 — hot-path allocation/async review                          |
| `dotnet-design-pattern-review` | Design-pattern review                                                                                           | Phase 7 — API/service design review                                  |
| `csharp-docs`                  | XML documentation                                                                                               | Phase 5 — document the new public API surface                        |
| `nuget-manager`                | NuGet package management                                                                                        | Phase 4/5 — new API/frontend-adjacent packages                       |

## Frontend (React + TailwindCSS) skills

The migrated UI is **React + TailwindCSS** (Syncfusion & MudBlazor removed — principle 12). There is
no standalone TailwindCSS skill in the repo; `ui-ux-pro-max` carries the Tailwind/React/shadcn
guidance, and unfamiliar Tailwind/React patterns are researched with `self-learning` / `microsoft-docs`.

| Skill                         | Why relevant                                                                                   | How used                                                            |
| ----------------------------- | ---------------------------------------------------------------------------------------------- | ------------------------------------------------------------------- |
| `ui-ux-pro-max`               | **Primary UI skill** — React/**Tailwind**/shadcn stack guidance, layout, states, accessibility | Phase 4 — rebuild every screen in React + Tailwind; placeholder UIs |
| `vercel-react-best-practices` | React performance & correctness patterns                                                       | Phase 4 — hooks, memoization, data fetching, effect deps            |
| `microsoft-docs`              | Official React / TailwindCSS / .NET docs lookup (**not** for Syncfusion targets)               | Phase 4/5 — verify React/Tailwind & framework guidance              |

## Cross-cutting standards: localization (i18next) & auth (BFF) skills

The mandatory i18next localization and BFF auth standards (principle 13; full rules in
[localization-and-auth.md](localization-and-auth.md)) have **no dedicated skill in this repo**, so
they are driven by the skills below plus research. Never hand-roll these against the standard.

| Skill                                  | Why relevant                                                                                            | How used                                                                                             |
| -------------------------------------- | ------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `aspnet-core`                          | Canonical ASP.NET Core **security & identity** (OIDC, cookie auth, `[Authorize]`/policies, antiforgery) | Phase 5 — build the **BFF**: cookie session, server-side token custody/refresh, endpoint authz       |
| `self-learning` (`/learn`)             | Research & bundle unfamiliar tech                                                                       | Phase 2/4/5 — bundle **i18next** setup and the **BFF pattern** (e.g., Duende/YARP BFF) if unfamiliar |
| `microsoft-docs`                       | Official React / .NET / i18n docs                                                                       | Phase 4/5 — verify i18next + ASP.NET Core auth guidance                                              |
| `ui-ux-pro-max`                        | React/Tailwind patterns                                                                                 | Phase 4 — wire `react-i18next` provider, switcher, and localized components                          |
| `create-architectural-decision-record` | Record decisions                                                                                        | Phase 2 — ADR for the BFF model + i18next namespace layout                                           |

## Source-component behavior

Use the Phase-1 inventory, graph, source markup and event handlers to identify the features
actually used. Check the matching vendor documentation for implicit defaults such as grid
paging, scheduler recurrence and dialog focus. Do not install vendor skills or packages for
this step. Rebuild the observed contracts in React and TailwindCSS using
[translation rules](translation-rules.md) Parts D and E and the
[UI migration strategy](ui-migration-strategy.md).

## Testing, verification & review skills

| Skill                                              | Why relevant                           | How used                                        |
| -------------------------------------------------- | -------------------------------------- | ----------------------------------------------- |
| `test-driven-development`                          | Red→green per increment                | Phase 4/6 — failing tests before implementation |
| `csharp-xunit`                                     | xUnit authoring (the repo's framework) | Phase 6 — API + preserved-service tests         |
| `test-review`                                      | Read-only test quality review          | Phase 6 — check for test smells and flakiness   |
| `dotnet-test-runner`                               | Run/filter .NET tests, detect platform | Phase 6 — coverage measurement runs             |
| `db-seed`                                          | SQL Server (T-SQL) seed data           | Phase 6 — deterministic integration-test data   |
| `agent-browser`                                    | Browser automation for E2E             | Phase 6/7 — validate every React screen & flow  |
| `playwright-explore-website`                       | Playwright exploratory/QA testing      | Phase 6 — alternative/again for exploratory E2E |
| `systematic-debugging`                             | Methodical failure diagnosis           | Phase 6 — never paper over red tests            |
| `verification-before-completion`                   | Evidence before claims                 | Every gate & completion claim                   |
| `requesting-code-review` / `receiving-code-review` | Give/receive review                    | Phase 7 — pre-merge review loop                 |

## Containerization skills (integration & E2E prerequisite)

| Skill                          | Why relevant                            | How used                                                                           |
| ------------------------------ | --------------------------------------- | ---------------------------------------------------------------------------------- |
| `docker-expert`                | Container best practices / image design | Phase 4 — authoritative bootstrapping mechanism                                    |
| `multi-stage-dockerfile`       | Build/runtime-split Dockerfiles         | Phase 4 — React (Node build → static serve) + API (.NET SDK → runtime)             |
| `docker-compose-orchestration` | Multi-service wiring + health checks    | Phase 4 — React + API + **real SQL Server** (+ cache/broker) for integration & E2E |

## Documentation & memory skills

| Skill                            | Why relevant                    | How used                                             |
| -------------------------------- | ------------------------------- | ---------------------------------------------------- |
| `documentation-writer`           | Diátaxis migration docs         | Phase 7 (optional) — migration summary               |
| `create-readme`                  | Project README                  | Phase 7 (optional) — README for the new frontend/API |
| `lessons-learned`                | Capture/recall reusable lessons | Every phase — recall before, capture on surprise     |
| `finishing-a-development-branch` | Merge/PR/cleanup options        | Phase 7 — integrate the branch                       |

## Meta / gap-filling skills

| Skill                      | Why relevant                                      | How used                                                                                                |
| -------------------------- | ------------------------------------------------- | ------------------------------------------------------------------------------------------------------- |
| `find-skills`              | Discover an installed skill for a gap             | Any phase — before improvising                                                                          |
| `self-learning` (`/learn`) | Research & bundle a new skill for unfamiliar tech | Any phase — e.g., an unfamiliar React/Tailwind library, a headless UI primitive, or a charting/date lib |
| `using-superpowers`        | How to find & use skills                          | Session start — skill-discovery discipline                                                              |

## Prioritization rule

When a task is covered by a repository skill, **use the skill** — do not hand-roll planning, graphing,
API design, EF Core work, React best practices, containerization, testing, or verification. Only when
`find-skills` confirms no suitable skill exists, and `self-learning` can't reasonably bundle one, do
you proceed manually — and you surface that gap to the user rather than silently working around it.
