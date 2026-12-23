# Blazor Server → React + ASP.NET Core API Translation Rules

This is the **fixed component** of the transformation contract (methodology §2). Apply Part A to
every UI transformation; Part B when a Blazor-Server execution-model concept must become an API
contract + client pattern; Part C to keep the data tier intact; Part D/E when rebuilding
Syncfusion/MudBlazor UI in React + TailwindCSS.

**Target UI stack: React + TailwindCSS. Syncfusion and MudBlazor are removed entirely — not ported
or reused** (principle 12; full rules in [ui-migration-strategy.md](ui-migration-strategy.md)). No
Syncfusion (Blazor *or* React) or MudBlazor component/package appears in the migrated frontend, and
there is no hybrid. Vendor references are **analysis-only** — they explain how a source component
*behaves* so the React + Tailwind rebuild is faithful; they never generate the implementation.

Unlike the `migrating-java-to-django` reference (which rewrote the language), **the C# backend is
preserved** — Parts C and much of B are about *exposing and relocating*, not rewriting. Reject any
transform that rewrites stable domain/service/EF Core logic without a plan-approved reason
(principle 10).

---

## Part A — UI-level rules (Blazor component → React component)

Deterministic. Applied uniformly so output is consistent and idiomatic React (function components +
hooks + TypeScript).

### Naming & files
- `PascalCase.razor` component → `PascalCase.tsx` React function component.
- `PascalCase` component/type names stay `PascalCase`; props and locals become `camelCase`.
- **Styling is TailwindCSS utility classes.** `Component.razor.css` scoped CSS → Tailwind utilities
  on the JSX (extract repeated patterns with `@apply` or small components); preserve the original
  scoping/visual result. No Syncfusion/MudBlazor CSS or theme packages in the target.
- One component per file; keep the feature-slice folder structure the plan defines.

### Component structure
| Blazor Server                             | React                                      |
| ----------------------------------------- | ------------------------------------------ |
| `.razor` markup + `@code { }`             | function component returning JSX + hooks   |
| `[Parameter] public T X { get; set; }`    | prop `x: T` (typed via `interface Props`)  |
| `[Parameter] public EventCallback<T> OnX` | callback prop `onX: (v: T) => void`        |
| `[CascadingParameter]`                    | value from React Context (`useContext`)    |
| `RenderFragment` / `ChildContent`         | `children: React.ReactNode` / render props |
| `@bind-Value="x"`                         | controlled input: `value={x}` + `onChange` |
| conditional markup `@if/@foreach`         | JSX `{cond && …}` / `{items.map(…)}`       |
| `@key`                                    | React `key` prop                           |

### Lifecycle & state
| Blazor Server                          | React                                                   |
| -------------------------------------- | ------------------------------------------------------- |
| `OnInitialized` / `OnInitializedAsync` | `useEffect(() => {…}, [])` (async via inner function)   |
| `OnParametersSet(Async)`               | `useEffect(…, [deps])` keyed on the changed props       |
| `OnAfterRender(Async)`                 | `useEffect` (after paint) / `useLayoutEffect`           |
| private fields as component state      | `useState` / `useReducer`                               |
| `StateHasChanged()`                    | implicit re-render on state set — remove explicit calls |
| `IDisposable`/`DisposeAsync`           | `useEffect` cleanup return                              |
| `IJSRuntime` interop                   | direct DOM/browser APIs or a ref + `useEffect`          |

### Data flow & side effects
- A component that called an `@inject`ed service inline now calls the **API** through a typed client
  (fetch/axios/React Query). Introduce explicit **loading / error / empty / success** states — these
  were implicit under server rendering and are now first-class UI (principle 9).
- Prefer a data-fetching library (e.g., TanStack Query) for server state; local UI state stays in
  `useState`. Follow `vercel-react-best-practices` for memoization, effect dependencies, and avoiding
  unnecessary re-renders.
- Cross-cutting client state (auth user, selected branch, culture) that was a cascading parameter or
  `AppState` becomes React Context or a small store — mirror the original scoping, don't broaden it.

### Routing & navigation
| Blazor Server                       | React                                                                    |
| ----------------------------------- | ------------------------------------------------------------------------ |
| `@page "/route/{id:int}"`           | React Router route `"/route/:id"` + typed param parsing                  |
| `NavigationManager.NavigateTo(...)` | `useNavigate()`                                                          |
| `<NavLink>`                         | `<NavLink>` (react-router)                                               |
| `@attribute [Authorize(Roles=...)]` | client route guard **and** server-side `[Authorize]` on the API (Part B) |

### Forms & validation
- Blazor `EditForm` + `Blazored.FluentValidation` → a React form (e.g., React Hook Form) with
  client-side schema for UX, **but the server-side FluentValidation stays authoritative** (Part C).
  Surface BFF validation errors (ProblemDetails) back into the form, **localized via i18next** (map
  the server message/key through `t(...)` — see [localization-and-auth.md](localization-and-auth.md) Part 1).
- Reproduce every field, every validation message, every disabled/enabled rule, and every
  conditional field — these are fidelity-ledger UI capabilities.

### Localization (i18next — mandatory)
- `IStringLocalizer<Translations>` / `.resx` (en-US + pt-BR) → **`i18next` + `react-i18next`** (the
  mandated framework — no react-intl, no custom hook). Generate i18next JSON bundles from the `.resx`
  data, **preserving keys and values** in both locales; every key exists in en *and* pt (the repo's
  Self-Healing rule). Replace `@Loc["Key"]` with `t('ns:Key')` / `<Trans>`; wire the provider,
  language detection, and switching. **No hardcoded UI text** in `.tsx`. Full rules (mapping, dynamic
  switching, backend-message fidelity, validation): [localization-and-auth.md](localization-and-auth.md) Part 1.

### Output purity
- A generated component is **valid TSX only** — no leftover Razor directives, no half-migrated
  markup, no `@code` remnants. If a component can't be fully migrated (e.g., a missing library
  feature), stop and flag it (self-monitoring), don't emit a broken file.

---

## Part B — Execution-model rules (Blazor Server → ASP.NET Core Web API)

The migration-specific layer with **no analog in the reference** and the dominant source of
behavioral risk. Use the `aspnet-core` skill for the canonical API layout, DI, middleware,
ProblemDetails, OpenAPI, and auth; use `csharp-async` for async correctness across the new boundary.
**Authentication & authorization follow the mandatory BFF pattern** (the `API_DIR` is the BFF; the
SPA never holds tokens) — full rules in [localization-and-auth.md](localization-and-auth.md) Part 2.

| Blazor Server concept                                       | ASP.NET Core API + React equivalent                                                                                                                                                                                                                                                                    |
| ----------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Component calls `@inject IFooService` inline                | `FooController` action / minimal-API endpoint calling the **same** `IFooService`; React calls it over HTTP                                                                                                                                                                                             |
| Method returns a domain object to the razor markup          | endpoint returns a **DTO** (map domain → DTO); React consumes the DTO type                                                                                                                                                                                                                             |
| Server-held component state across interactions             | client state in React + stateless API requests                                                                                                                                                                                                                                                         |
| `StateHasChanged()` after a server mutation                 | API returns the updated resource; React updates its state/query cache                                                                                                                                                                                                                                  |
| SignalR **circuit** auto-refresh (e.g., agenda live update) | explicit **SignalR client** hub connection, or polling / SSE — chosen in Phase 2                                                                                                                                                                                                                       |
| `AuthenticationStateProvider` + cookie/circuit auth         | **BFF** auth (the `API_DIR` *is* the BFF): the SPA holds only an `HttpOnly` cookie; the BFF runs OIDC/Identity login, keeps **tokens server-side**, refreshes them, and exposes a user-context endpoint — the browser never sees a token ([localization-and-auth.md](localization-and-auth.md) Part 2) |
| `[Authorize(Roles/Policy)]` on a page                       | `[Authorize]` + the same policy/role on the **BFF endpoint** (**authoritative**) *and* the preserved service; a client route guard is UX only                                                                                                                                                          |
| server-side exception → error UI                            | API returns **ProblemDetails**; React maps it to error UI                                                                                                                                                                                                                                              |
| `HttpContext`/server services used in a component           | moved behind the endpoint; never exposed to the client                                                                                                                                                                                                                                                 |
| file download (`FileStreamResult`, QuestPDF/CSV)            | API endpoint streaming the file; React triggers the download                                                                                                                                                                                                                                           |
| long-running server work                                    | API endpoint (sync where fast) or background job + status endpoint; React polls/subscribes                                                                                                                                                                                                             |

Guidance:
- **Thin controllers/endpoints, fat preserved services.** The endpoint validates input, calls the
  existing service, maps to a DTO, and returns. Business logic stays in the preserved services.
- **DTOs at the boundary, always.** Never serialize EF Core entities directly (avoids over-posting,
  lazy-loading, and cycle issues). Define request/response DTOs; map with a consistent approach.
- **Preserve validation.** FluentValidation validators move with their services (or into the API's
  request pipeline) and remain the source of truth; the React form mirrors them for UX only.
- **Preserve authorization semantics.** Every role/policy check a Blazor page enforced must be
  enforced on the corresponding endpoint — a client-side guard is never sufficient.
- **One feature slice = its endpoints + its React screen(s)**, migrated together so each increment is
  independently testable end-to-end.

---

## Part C — Data tier (PRESERVED — EF Core + SQL Server)

**Do not migrate the database and do not rewrite the data layer.** This is the sharpest departure
from the reference migration. The EF Core model, `ApplicationDbContext`, configurations, the
`SoftDeleteInterceptor`, migrations, and the SQL Server schema are **kept as-is** and referenced by
the new API.

| Need                                                          | Skill / action                                                                                                    |
| ------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------- |
| Keep/relocate the EF Core model & `DbContext`                 | move `Domain/` + `Data/` into `SHARED_DIR` (plan-driven) or reference the existing assembly; **no schema change** |
| Review query efficiency across the new API boundary           | `optimizing-ef-core-queries` (watch new N+1s from per-request endpoints)                                          |
| EF Core best practices (tracking, async, projections to DTOs) | `ef-core`                                                                                                         |
| Seed data for integration tests (SQL Server)                  | `db-seed`                                                                                                         |

Rules:
- **No new migrations for the migration itself.** Schema changes are out of scope unless the plan
  explicitly calls one out (and then it's user-approved). The React/API layer adapts to the schema,
  not the reverse.
- **Project to DTOs in queries** where it avoids loading whole entities, but preserve the existing
  query semantics and soft-delete/tenant filters — these encode business rules.
- **Multi-branch / tenant filtering and soft-delete** behavior (repo business rules) must survive
  unchanged through the API; test them explicitly.
- Keep transactions (`SaveChangesAsync`, any `TransactionScope`/`atomic` usage) inside the preserved
  services — the API endpoint is a thin caller.

---

## Part D — Syncfusion Blazor → React + TailwindCSS (rebuild; Syncfusion is analysis-only)

**Do not port Syncfusion to Syncfusion React.** Each Syncfusion Blazor component is *removed* and
**rebuilt** as a React + TailwindCSS component. Use source markup and vendor documentation
**only to understand behavior** — features in use, interaction patterns,
events, data/CRUD contract, and edge cases — then reproduce that behavior with React + Tailwind. For
Tailwind/React component patterns use `ui-ux-pro-max` (React/Tailwind/shadcn stack) and
`vercel-react-best-practices`; research anything unfamiliar with `self-learning` / `microsoft-docs`.
Complexity tiers and the placeholder rule are in [ui-migration-strategy.md](ui-migration-strategy.md).

| Syncfusion Blazor (source)                            | React + TailwindCSS rebuild                                                                     | Tier |
| ----------------------------------------------------- | ----------------------------------------------------------------------------------------------- | ---- |
| `SfTextBox` / `SfNumericTextBox` / `SfMaskedTextBox`  | `<input>` + Tailwind + a small controlled wrapper (mask via a headless hook)                    | 1    |
| `SfDropDownList` / `SfComboBox` / `SfMultiSelect`     | Tailwind select/combobox (headless primitive only if approved)                                  | 1–2  |
| `SfDatePicker` / `SfDateRangePicker` / `SfTimePicker` | Tailwind date/time field (lightweight date lib for logic, Tailwind for UI)                      | 2    |
| `SfDialog` / popups                                   | Tailwind modal (focus-trap/ARIA via a headless primitive if approved)                           | 1    |
| `SfToast` / notifications                             | Tailwind toast + a small context/store                                                          | 1    |
| `SfTab` / `SfAccordion` / `SfStepper`                 | Tailwind tabs / accordion / stepper                                                             | 2    |
| `SfToolbar` / `SfMenu` / `SfContextMenu`              | Tailwind toolbar / menu                                                                         | 2    |
| `SfGrid` / DataGrid                                   | Tailwind table; sort/filter/page in React or via the API (Part B); build features incrementally | 3    |
| `SfTreeGrid` / `SfTreeView`                           | Tailwind tree / tree-table                                                                      | 3    |
| `SfSchedule` (Scheduler)                              | React calendar built with Tailwind (headless date/calendar lib for logic only)                  | 3    |
| `SfChart` / `SfAccumulationChart`                     | a charting lib rendered & styled to match (Tailwind for chrome)                                 | 3    |
| `SfRichTextEditor`, `SfPivotView`, `SfFileManager`, … | a focused React lib + Tailwind, or a tracked placeholder                                        | 3    |

Rules:
- **Behavior parity, rebuilt — not a component swap.** Reproduce the exact columns, editing modes,
  filtering/sorting/paging (client vs server), selection, toolbar actions, templates, events, and
  empty/loading/error states the Blazor component had. A grid that loses server-side paging or a
  scheduler that loses a view is a fidelity gap — track it.
- **Data:** Syncfusion `SfDataManager` / server operations → plain React data fetching against the new
  API endpoints (Part B), reproducing the same query/CRUD/paging contract. No `DataManager`/adaptor
  dependency in the target.
- **Templates & events** become React render props / callbacks; preserve every user-triggered action
  and its backend call.
- **Tier-3 components** that can't be fully rebuilt this increment become a React + Tailwind
  **placeholder** (renders real data where feasible, clearly marked pending, tracked as a follow-up)
  — never a dropped screen. See [ui-migration-strategy.md](ui-migration-strategy.md).
- Any headless/unstyled primitive library (for accessible dialogs/menus/combobox) is an explicit,
  user-approved Phase-2 decision — it is *not* a Syncfusion-style styled component library.

---

## Part E — MudBlazor → React + TailwindCSS

MudBlazor is **removed**, not replaced with another Material component library (no MUI / Ant by
default). Rebuild each MudBlazor component with React + TailwindCSS utilities, preserving behavior
and the visual/branding result.

| MudBlazor (source)               | React + TailwindCSS rebuild                                               |
| -------------------------------- | ------------------------------------------------------------------------- |
| `MudButton` / `MudIconButton`    | `<button>` + Tailwind (variants via class composition)                    |
| `MudTextField` / `MudSelect`     | `<input>` / `<select>` + Tailwind + label/error markup                    |
| `MudDataGrid` / `MudTable`       | Tailwind table (see Part D grid tiers)                                    |
| `MudDialog` / `MudMessageBox`    | Tailwind modal (headless focus-trap if approved)                          |
| `MudSnackbar`                    | Tailwind toast + context/store                                            |
| `MudCard` / `MudPaper`           | Tailwind card (`rounded`, `shadow`, `p-*`)                                |
| `MudGrid` / `MudItem` (layout)   | Tailwind grid/flexbox (`grid`, `flex`, `gap-*`)                           |
| `MudTabs` / `MudExpansionPanels` | Tailwind tabs / accordion                                                 |
| `MudAutocomplete`                | Tailwind combobox (headless primitive if approved)                        |
| `MudForm` + validation           | React form lib + client schema (server FluentValidation authoritative)    |
| `MudThemeProvider` / theming     | Tailwind theme (config tokens / CSS variables); preserve palette/branding |

Rules:
- **No hybrid, no library swap.** A screen that mixed MudBlazor and Syncfusion is rebuilt entirely in
  React + Tailwind — one consistent approach; record it in an ADR (`create-architectural-decision-record`).
- Preserve responsive breakpoints, density, and accessibility (labels, ARIA) with Tailwind — these
  are functional, not cosmetic.
- Reproduce theme/branding (colors, logo, typography) via Tailwind config so the migrated UI is
  visually faithful.
