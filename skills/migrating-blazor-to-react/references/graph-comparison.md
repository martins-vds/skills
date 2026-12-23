# Source ↔ Migrated Knowledge-Graph Comparison (structural-equivalence validation)

The mandatory **post-migration** validation: prove the migration is *complete* — that nothing was
silently dropped — by comparing a knowledge graph of the original Blazor system against freshly
generated graphs of the migrated system (the ASP.NET Core API **and** the React frontend). Semantic
tests (Gate 2) prove *sampled behavior*; coverage proves *lines exercised*; **only this comparison
proves no screen, component, endpoint, relationship, or dependency went missing.** It is non-optional
and runs regardless of size, complexity, or how clean the suite looks.

## KB graph strategy (when graphs are generated, what they contain, how they're queried/compared)

- **Before migration (Phase 1):** generate the **source graph** of the Blazor app with
  `/understand <SOURCE_DIR>`. It must capture, as much as derivable: pages/routes (`@page`),
  components, layouts, services (domain + application + integrations), the EF Core model/`DbContext`,
  external integrations, **authentication/authorization flows** (roles ↔ policies ↔ pages/endpoints/
  services), **localization usage** (component ↔ i18n keys), and — critically — the **UI↔backend
  relationships** (component → injected service → DB/external), **data flows**, and **business-rule
  execution paths**. This is the primary source of truth for all planning (methodology §6, workflow
  Phase 1; auth/localization graph details in [localization-and-auth.md](localization-and-auth.md) Part 3).
- **During migration:** query the source graph **first and as much as possible** (`understand-chat`,
  `understand-explain`) to drive every increment; re-run `/understand <SOURCE_DIR>` if it drifts.
- **After migration (Phase 7 / Gate 4):** generate the **migrated graphs** — `/understand <API_DIR>`
  and `/understand <FRONTEND_DIR>` — and run the comparison below. The final verification pass
  ([final-verification.md](final-verification.md)) refreshes **all three** graphs first.
- **How they're compared:** through a translation-rule-aware **crosswalk** (below), not a naive
  node-for-node diff — every delta is classified **preserved**, **legitimately transformed**, or a
  true **GAP**.

## Why a naive diff fails (read this first)

A Blazor→React + API migration **legitimately** changes structure, so a raw node-for-node graph diff
is almost all false positives. Expected, *non-gap* transformations include:

- `Page.razor` → `Page.tsx` React route component; `@code` logic → hooks.
- `[Parameter]` → props; `[CascadingParameter]` → React context; `EventCallback` → callback props.
- inline `@inject IFooService` call → `FooController`/minimal-API endpoint + a React API-client call.
- `SfGrid`/`MudDataGrid` → a React + TailwindCSS table/grid rebuild (or a tracked placeholder).
- server-side `[Authorize]` page → `[Authorize]` endpoint + client route guard.
- preserved services/entities/`DbContext` → **unchanged**, possibly relocated to `SHARED_DIR`.

So the comparison operates on **semantic components and relationships mapped through the translation
rules** ([translation-rules.md](translation-rules.md)), **not** raw identifiers.

## The fidelity ledger (structural + behavioral + UI accounting)

The graph comparison proves no *component, relationship, or dependency* was dropped — but high
fidelity (principle 9) also requires that no *behavior* and no *UI capability* was lost, and many of
those aren't distinct graph nodes: side effects, error/validation branches, config-driven behavior,
edge cases, "minor" features, and UI state transitions. Track all of it in a **fidelity ledger** — a
living capability inventory, seeded in Phase 1 and reconciled here:

| Capability (source)                    | Kind       | Target counterpart                  | Status       | Evidence                          |
| -------------------------------------- | ---------- | ----------------------------------- | ------------ | --------------------------------- |
| `InvoiceService.CalculateTax()` rule   | behavioral | preserved service (unchanged)       | migrated     | Gate-2 test (legacy, still green) |
| `ClientService.Search()`               | structural | `ClientsController.Search` + DTO    | migrated     | API test + graph node             |
| Clients list → detail → edit flow      | UI         | React routes + screens              | migrated     | `agent-browser` E2E               |
| Agenda live auto-refresh (circuit)     | behavioral | SignalR client subscription         | migrated     | E2E + integration test            |
| `SfSchedule` week/month/timeline views | UI         | React + Tailwind calendar (rebuilt) | migrated     | E2E per view                      |
| `SfGrid` invoices (server paging)      | UI         | React + Tailwind table + API paging | placeholder  | E2E flow works; full grid tracked |
| MudBlazor theme/branding               | UI         | Tailwind theme (config tokens)      | migrated     | visual E2E                        |
| legacy X screen                        | UI         | (none)                              | **deferred** | documented + user-approved        |

- **Status** is one of: migrated / **placeholder** / deferred / replaced / dropped. A `placeholder`
  is a React + Tailwind stand-in that preserves the screen/flow, is clearly marked pending, and is
  tracked as a follow-up (not yet full fidelity — it must reach `migrated`, or a documented
  user-approved deferral, before completion). **deferred/replaced/dropped MUST carry a
  justification** and explicit user approval (logged via a `lessons-learned` card or an ADR).
- **Structural** capabilities are verified by the graph comparison; **behavioral** ones by
  golden-behavior tests (Gate 2, largely the preserved suite) plus their ledger entry; **UI** ones by
  `agent-browser` E2E evidence, not just a graph node.
- **UI capabilities are first-class:** every screen/page, navigation & user flow, form, state
  transition, data binding, and conditional/role-specific rendering is a ledger entry, represented in
  the graph as **nodes (screens)** and **edges (flows)** so the comparison verifies all screens exist,
  all flows are preserved, and all UI↔API interactions are intact.

## Step 1 — Generate all graphs

- **Source graph** already exists from Phase 1 (`/understand <SOURCE_DIR>`). If stale, refresh it.
- **Migrated graphs (NEW):** `/understand <API_DIR>` and `/understand <FRONTEND_DIR>`, each run from
  outside its directory. Same mandatory standard: comprehensive, internally consistent, code-derived;
  re-run if partial.
- Keep the artifacts side by side (e.g., `source-graph.json`, `api-graph.json`, `frontend-graph.json`)
  so the comparison is reproducible and auditable.

## Step 2 — Build the component crosswalk (graph-first)

Map each meaningful **source** node to its intended **target** counterpart(s) using the migration
plan and translation rules, querying all graphs (`understand-chat`, `understand-explain`):

| Source (Blazor)                                | Expected target                                                             | Carrier of the mapping |
| ---------------------------------------------- | --------------------------------------------------------------------------- | ---------------------- |
| `@page` route component                        | React Router route + screen component (`FRONTEND_DIR`)                      | plan + Part A          |
| child `.razor` component                       | React component (`FRONTEND_DIR`)                                            | Part A                 |
| inline `@inject` service call                  | API endpoint (`API_DIR`) + React API-client call                            | Part B                 |
| `@code` server logic coupled to UI             | React hook/state + API endpoint                                             | Part A/B               |
| `[Authorize]` page / `AuthorizeView`           | `[Authorize]` **BFF endpoint** + service check + client route guard (UX)    | Part B / auth Part 2   |
| `AuthenticationStateProvider` / OIDC / circuit | **BFF**: cookie session + server-side token custody + user-context endpoint | auth Part 2            |
| `IStringLocalizer` / `.resx` (en/pt)           | **i18next** JSON keys/namespaces (en + pt parity)                           | localization Part 1    |
| Syncfusion/MudBlazor component                 | React + TailwindCSS rebuild **or** tracked placeholder                      | Part D/E               |
| domain entity / service / `DbContext`          | **preserved** (unchanged; possibly in `SHARED_DIR`)                         | Part C                 |
| external integration (Refit/email/PIX/PDF/CSV) | preserved service behind an endpoint                                        | Part B/C               |
| navigation flow / menu                         | React Router routes + view transitions                                      | plan                   |

A source component with **no** target counterpart is the prime "missing component" signal.
**Preserved** backend nodes should appear essentially unchanged in the API/shared graph — if a
preserved service is *missing* from the migrated graphs, that is a gap (the API never wired it up).

## Step 3 — Detect the gap classes

Cross-reference the graphs through the crosswalk and surface each, with evidence (source node →
expected target → found/not-found):

1. **Missing components** — a source page/component/service/endpoint-to-be **or screen** with no
   migrated counterpart (a screen never rebuilt in React; a service never exposed by the API).
2. **Structural inconsistencies** — counterpart exists but in the wrong layer/boundary (e.g.,
   business logic that should stay in the preserved service landed in a controller or a React
   component; an entity reshaped unexpectedly).
3. **Broken relationships** — an edge present in the source (component→service call, page→page
   navigation, service→DB/external) with no equivalent edge in the target (e.g., a screen-to-screen
   flow that no longer connects; a React screen that never calls the endpoint it should).
4. **Missing dependencies** — a service/external dependency/real-time channel the source had that the
   target's graph doesn't show wired up (e.g., a SignalR auto-refresh, a Refit client, a UI↔API data
   binding, an auth policy).
5. **Behavioral / UI-coverage gaps** — execution paths the source graph shows reaching the DB /
   crossing a service boundary, or UI state transitions, that the **test/coverage/E2E** evidence
   (Phase 6) never exercises on the target. (Structural comparison *locates* these; Gate 2 +
   coverage + `agent-browser` *prove/refute* behavior.)
6. **Incomplete migrations (placeholder coverage)** — a target UI node that exists only as a
   **placeholder** (ledger status `placeholder`). Confirm every placeholder (a) has a corresponding
   node in the `FRONTEND_DIR` graph, (b) preserves the screen/flow, and (c) has a tracked follow-up
   task. A placeholder is an *acknowledged, tracked* gap toward full fidelity — never a hidden one;
   an untracked or flow-breaking placeholder is a defect.
7. **Removed-library leakage** — any Syncfusion (Blazor *or* React) or MudBlazor component/package
   still present in the `FRONTEND_DIR` graph. The target must be Syncfusion/MudBlazor-free (principle
   12); any such node is a gap to remove.

Then reconcile against the **fidelity ledger**: every behavioral and every UI capability must have a
migrated/placeholder/deferred/replaced status — these are the losses a structural diff alone cannot
see (UI rendering/state behavior in particular needs `agent-browser` E2E evidence). Every
`placeholder` must map to a tracked follow-up; no `placeholder` is treated as complete. **Every
source authorization check (role/claim/policy) must have an enforced BFF + service equivalent, and
every localized string a migrated i18next key** — a source auth check or localized path with no
target equivalent is a gap ([localization-and-auth.md](localization-and-auth.md) Part 3).

## Step 4 — Classify, then resolve every delta

For each delta:
- **Preserved / legitimately transformed** → record the rule that explains it; no action.
- **GAP** → it is either:
  - **a defect** → fix it (build the missing screen, expose the missing endpoint, restore the
    relationship/dependency, add the missing test) and re-run the comparison; or
  - **an intentional divergence** → document and get **explicit user approval**, logged via a
    `lessons-learned` card or an ADR.

No GAP is left silently unresolved. Output a **traceable mapping report** — every source component →
its target status (preserved / transformed / fixed / accepted-divergence) — so completeness is
auditable, not asserted.

## Step 5 — Gate on it

Structural equivalence (Gate 4 in [validation-metrics.md](validation-metrics.md)) **passes only when**
every source component is accounted for in the crosswalk, no unresolved missing component/
relationship/dependency remains, **every fidelity-ledger capability has a migrated/deferred/replaced
status (deferrals/replacements justified and user-approved) — any `placeholder` must be resolved to
`migrated` or a documented, user-approved deferral before this gate passes**, and every accepted
divergence is documented. A failing comparison blocks "migration complete" — surface it with evidence
and the mapping report; never wave it through.

## When to run it

- **Primary:** Phase 7, once all increments are migrated and per-increment gates are green — the
  final completeness check before integration, inside the final verification pass.
- **Incrementally (recommended for large systems):** after each feature slice / bounded context
  finishes, compare just that slice's sub-graphs so gaps surface early instead of all at the end.
