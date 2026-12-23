# Validation Metrics & Gates

Operationalizes the three evaluation dimensions (adapted from the reference migration) as **gates**
every increment must pass before it is marked complete, plus the post-migration completeness gate.
An increment that fails a gate is fixed or paused — never waved through.

Never claim a gate passed without running its command in the current step. Use the
`verification-before-completion` skill — evidence before assertions, always.

---

## Gate 1 — Syntactic correctness (it builds and loads)

**Definition:** the migrated frontend and API build, type-check, and load cleanly.

```bash
# React frontend
npm --prefix <FRONTEND_DIR> run build        # tsc + bundler build; must succeed
npm --prefix <FRONTEND_DIR> run lint          # ESLint clean (or only accepted warnings)

# No Syncfusion or MudBlazor must survive into the frontend (principle 12) — both must return nothing:
! grep -Rns --include=package.json -E '"@syncfusion/|mudblazor' <FRONTEND_DIR>
! grep -Rns -E "from '@syncfusion/" <FRONTEND_DIR>/src

# ASP.NET Core API (+ shared library)
dotnet build <API_DIR> --configuration Release
dotnet ef migrations list --project <SHARED_DIR-or-API_DIR>   # no *new* migration expected (DB preserved)
```

Pass = frontend builds & type-checks, API compiles, **no Syncfusion/MudBlazor dependency in the
frontend** (and no styled component-library like MUI/Ant swapped in for them by default), and no
unexpected/un-generated EF Core migration (schema is preserved — a new migration is a red flag unless
plan-approved).

---

## Gate 2 — Semantic equivalence (the core gate)

**Definition:** the migrated feature produces the same observable behavior as the Blazor original —
same API responses for the same inputs, and the same UI behavior, flow, validation, and state
transitions. This is the **golden-master** method.

Procedure per increment:

1. **Capture Blazor golden behavior — BEFORE migrating the slice.**
   - Run the existing xUnit tests for the services this slice uses; record inputs → outputs.
   - Where they don't exist, write characterization tests (`csharp-xunit`) to pin current behavior:
     normal, edge (empty/zero/null), and boundary cases, plus role/branch and soft-delete variants.
2. **Mirror the behavior on the new surface.**
   - **API:** for each captured case, write an integration/unit test asserting the endpoint returns
     the equivalent DTO/result (and the same authorization outcome). Because the underlying service
     is **preserved**, most behavior should match by construction — the test proves the endpoint +
     DTO mapping didn't change it.
   - **UI:** write component/hook tests and an `agent-browser` E2E scenario asserting the React
     screen reproduces the flow, fields, validation messages, and state transitions.
3. **Run and compare.**
   - All mirrored cases must match.
   - **Intentional** differences (a deliberately reworked flow, a replaced component) must be
     documented in the fidelity ledger and explicitly accepted by the user — never a silent pass.

```bash
dotnet test <API_TEST_DIR> -v minimal          # API + preserved-service tests
npm --prefix <FRONTEND_DIR> test               # React component/hook tests
# data-access + external-integration cases run against real services per the integration-test plan
```

Watch the methodology §7 hotspots: stateful-circuit behavior, real-time/auto-refresh, server-render
timing, inline service calls now crossing the network, cascading-parameter/auth rendering,
component-library feature gaps, validation duplication, and file/PDF/PIX/CSV/email flows.

For the full coverage-driven, graph-informed, real-dependency integration testing workflow, see
[testing-and-coverage.md](testing-and-coverage.md).

---

## Gate 3 — Idiomatic quality

**Definition:** idiomatic React and idiomatic ASP.NET Core — not a transliteration of Blazor.

```bash
npm --prefix <FRONTEND_DIR> run lint           # ESLint (react-hooks rules, etc.)
# formatter check (Prettier or the configured formatter)
dotnet format <API_DIR> --verify-no-changes    # or the repo's analyzer/style gate
```

Manual review — reject anti-patterns:
- **React + TailwindCSS:** class components where hooks fit; missing/incorrect `useEffect`
  dependencies; unnecessary re-renders / missing memoization on hot paths; prop-drilling where
  context fits; business logic in components that belongs behind the API; direct DOM manipulation
  where React state fits; untyped `any`; **any Syncfusion/MudBlazor import (or a styled
  component-library swapped in for them)**; ad-hoc inline styles/CSS where Tailwind utilities belong.
  Apply `ui-ux-pro-max` (Tailwind) and `vercel-react-best-practices`.
- **ASP.NET Core:** fat controllers with business logic (it belongs in the preserved services);
  serializing EF Core entities instead of DTOs; missing ProblemDetails; sync-over-async; missing
  `[Authorize]`; new N+1 queries introduced at the endpoint. Apply `aspnet-core`,
  `dotnet-best-practices`, and audit with `analyzing-dotnet-performance`.

Run `dotnet-design-pattern-review` for API/service-design-heavy increments.

---

## Gate 4 — Structural equivalence (post-migration completeness)

**Definition:** the migrated system (React frontend + ASP.NET Core API) reproduces every screen,
route, component, service call, endpoint, integration, and dependency of the Blazor original —
nothing silently dropped. Where Gate 2 proves *sampled behavior* and coverage proves *lines
exercised*, Gate 4 proves **completeness**, and it is the one check that can.

Generate graphs of the migrated system and **compare them against the source graph** (Phase 1). Map
deltas through the translation rules so legitimate transforms (`.razor`→`.tsx`, inline service call →
API endpoint, cascading parameter → context) are not false gaps, then surface the real ones: missing
components/screens, structural inconsistencies, broken relationships, missing dependencies. **Screens/
pages are nodes and navigation/user flows are edges** — confirm all screens exist, all flows are
preserved, and all UI↔API interactions are intact (validated end-to-end with `agent-browser`). Full
procedure: [graph-comparison.md](graph-comparison.md).

```bash
/understand <API_DIR>          # build the migrated API graph      (from outside the dir)
/understand <FRONTEND_DIR>     # build the migrated frontend graph  (from outside the dir)
# then run the source-vs-(API+frontend) crosswalk + gap classification per graph-comparison.md
```

Pass = every source component accounted for (preserved / legitimately transformed / fixed), **no**
unresolved missing component / relationship / dependency, **every fidelity-ledger capability marked
migrated/deferred/replaced (deferrals & replacements justified and user-approved)**, and every
intentional divergence documented. A failing comparison **blocks "migration complete."** Primarily
run in Phase 7; for large systems, compare per feature slice / bounded context as each finishes so
gaps surface early.

At end of migration, Gate 4 is run as part of the **final verification pass** — a bidirectional
(top-down UI + bottom-up non-UI) high-fidelity audit over freshly-refreshed source *and* migrated
graphs, emitting a structured A–G report. See [final-verification.md](final-verification.md).

---

## Gate 5 — Cross-cutting standards (localization + auth/authz)

**Definition:** the mandatory i18next-localization and BFF-auth standards (principle 13) hold for the
slice/system. Full rules: [localization-and-auth.md](localization-and-auth.md).

**Localization (i18next):**
```bash
# No hardcoded user-facing strings in JSX (spot-check; a lint rule is better) — review any hits:
grep -RnoE '>[A-Za-z][A-Za-z ,.!?]{2,}<' <FRONTEND_DIR>/src --include=*.tsx
# en/pt key parity — same key set in both locales (should print nothing):
diff <(jq -r 'paths(scalars)|join(".")' <FRONTEND_DIR>/**/locales/en/*.json | sort) \
     <(jq -r 'paths(scalars)|join(".")' <FRONTEND_DIR>/**/locales/pt/*.json | sort)
```
Manual/E2E: i18next provider mounted on every path; language switching works; backend
(validation/error) messages render localized. **No alternative i18n library.**

**Auth/authz (BFF):**
```bash
# No tokens handled in the browser (no JWT/refresh in JS or storage) — should be empty:
! grep -RniE "localStorage|sessionStorage|Bearer |access_token|refresh_token|jwt.?decode" <FRONTEND_DIR>/src
# The SPA calls only the same-origin BFF (no direct downstream/base-URL fetches) — review any hits:
grep -RnoE "https?://[^\"'`) ]+" <FRONTEND_DIR>/src | grep -viE "localhost|/bff/|/api/"
```
Manual/E2E: every protected op goes through the BFF; `[Authorize]`/policies on every BFF endpoint
*and* service; **role/claim/policy parity** with the source (graph-verified); login/logout/session/
expiry/refresh/401 behave correctly. **No client-managed tokens; no weakened authz.**

Pass = i18next-only localization with no hardcoded strings and en/pt parity; BFF-only auth with no
browser tokens; authorization enforced at BFF + service with full source parity.

---

## Per-increment gate function

```
1. Syntactic gate passes?     (frontend build + lint; API build; no unexpected EF migration)
2. Semantic gate passes?      (Blazor golden outputs == API/UI outputs, incl. edge/boundary/role)
3. Idiomatic gate passes?     (ESLint/format + dotnet format/analyzers + React/ASP.NET review)
4. Integration still green?   (real SQL Server + external services; auth enforced)
5. Cross-cutting gate passes? (i18next: no hardcoded strings, en/pt parity; BFF: no browser tokens, authz parity)
6. Full suite still green?    (no regression in previously-migrated slices)

=> all yes  : commit the increment (small, reversible commit)
   any no   : fix it; if it resists a second attempt, PAUSE and self-monitor
```

## Project-level acceptance (end of migration)

- Frontend builds and type-checks; API builds; the app runs under Docker Compose against the **real
  SQL Server**.
- **UI is React + TailwindCSS only** — no Syncfusion (Blazor *or* React) or MudBlazor
  component/package anywhere in the frontend, and no styled component-library swapped in for them
  (principle 12).
- **Every remaining placeholder is tracked** — each `placeholder` ledger row has a follow-up task in
  the repo plan, preserves its screen/flow, and is either completed to `migrated` or a documented,
  user-approved deferral; no placeholder is treated as done.
- Full test suite green; **coverage measured and maximized** on the new API, preserved services, and
  React code, with persistence paths exercised by **real-DB integration tests** and every external
  system integration-tested (see [testing-and-coverage.md](testing-and-coverage.md)).
- **Every React screen and user flow validated end-to-end** with `agent-browser`.
- **Gate 4 structural equivalence passes** — the migrated graphs compared against the source show no
  unresolved missing component, broken relationship, or dropped dependency (see
  [graph-comparison.md](graph-comparison.md)); the traceable mapping report is the completeness
  evidence.
- **Localization is i18next-only** — no hardcoded UI strings; every key has en + pt parity; language
  switching and backend-originated messages render localized (Gate 5; principle 13).
- **Auth is BFF-only** — the SPA holds no tokens (only the `HttpOnly` cookie), every protected
  operation goes through the BFF, and **authorization (role/claim/policy) has full source parity**,
  enforced at the BFF endpoint *and* the service (not just client route guards); soft-delete/tenant
  filters preserved (Gate 5; principle 13).
- Every accepted behavioral or structural difference has a logged, user-approved entry in the
  fidelity ledger.
