# Cross-Cutting Standards — Localization (i18next) & Auth (BFF)

Two **mandatory, non-negotiable** architectural standards applied across the *entire* migrated
system, not per-screen afterthoughts. They are enforced in the plan (Phase 2), every increment
(Phase 4/5), the gates ([validation-metrics.md](validation-metrics.md)), the KB graph
([graph-comparison.md](graph-comparison.md)), and the final pass
([final-verification.md](final-verification.md)). No alternative implementation is permitted; a real
constraint is surfaced to the user, never silently worked around.

---

## Part 1 — Localization: `i18next` (mandatory)

### Why i18next
The Blazor app localizes with `IStringLocalizer<Translations>` + `.resx` (the repo ships
`Translations.resx` = en-US and `Translations.pt.resx` = pt-BR). That server-side mechanism does not
exist in a React SPA. **`i18next`** (with the `react-i18next` binding) is the mandated replacement: it
is the de-facto React i18n standard, supports structured JSON resources, namespacing, interpolation,
pluralization, and runtime language switching — matching the fidelity the `.resx` model provided.
Standardizing on one framework keeps every screen consistent and every string auditable.

### The mandate
- **Use `i18next` + `react-i18next`** for **all** frontend localization. Do **not** substitute another
  library (react-intl, LinguiJS, FormatJS, a custom hook, inline dictionaries, …) or hand-roll a
  mechanism.
- **Externalize every user-facing string** into i18next resource bundles (structured JSON, one per
  locale/namespace, e.g. `locales/en/common.json`, `locales/pt/common.json`). **No hardcoded UI text
  in `.tsx`** — components reference keys via `t('key')` / `<Trans>`.
- **Localize everything**, including elements easy to overlook: labels, buttons, menus, table
  headers, placeholders, tooltips, **validation errors**, **toast/notification messages**, dialog
  text, empty/error/loading states, date/number/currency formatting (via i18next + `Intl`), and
  dynamic/interpolated content. "Minor" elements are in scope.
- **Support the app's locales** (en-US + pt-BR at minimum — mirror what the source ships) and wire
  **runtime language switching** wherever the Blazor app allowed it (the repo has a `CultureService`).

### Migration strategy (map `.resx` → i18next)
1. From the graph + `Resources/`/`Localization/`, inventory **every** `.resx` key/value pair (both
   locales) and every `IStringLocalizer`/`@Loc["..."]` usage site — this is a fidelity-ledger set
   (kind = `localization`).
2. Generate i18next JSON bundles from the `.resx` data, **preserving keys and values** in both en and
   pt (don't drop or re-key strings; keep parity across locales — the repo's Self-Healing rule).
   Choose a namespace layout (e.g., per-feature) recorded in the plan.
3. As each screen is rebuilt, replace `@Loc["Key"]` with `t('ns:Key')`; wire `i18next` init,
   `I18nextProvider`, language detection, and the switcher.
4. Reproduce interpolation/pluralization the `.resx` strings implied (`string.Format` placeholders →
   i18next interpolation/`count`).

### Backend / validation / error-message localization fidelity
Localization that lives in the **backend** must be preserved and integrated, not lost at the boundary:
- **FluentValidation messages** and any server-produced user-facing text stay localized server-side
  (the server remains authoritative — [translation-rules.md](translation-rules.md) Part B). The BFF
  returns a **stable message key or a localized message honoring the request's locale** (e.g., an
  `Accept-Language` header the BFF forwards), and the React form maps it through i18next so the
  displayed text is consistent with client strings.
- Emails, PDFs, receipts, and other server-generated artifacts keep their existing localization —
  verify their locale selection still works through the API.

### Validation checklist (localization)
- **No hardcoded UI strings** remain in `.tsx` (grep for literal text in JSX; lint rule where
  feasible).
- **Every rendered UI path supports i18next** (provider mounted; components use `t`/`<Trans>`).
- **Every required key exists in every locale** (en + pt parity; no missing keys at runtime — enable
  i18next `saveMissing`/missing-key logging in dev to catch gaps).
- **Dynamic language switching** works end-to-end on the screens that had it.
- **Backend-originated messages** (validation/errors/notifications) render localized in the UI.

---

## Part 2 — Authentication & Authorization: BFF (mandatory)

### Why BFF (Backend-for-Frontend)
A public React SPA must **never** hold access/refresh tokens (XSS token theft, no secure storage).
The **BFF pattern** keeps all token custody server-side: the browser holds only a hardened,
`HttpOnly`+`Secure`+`SameSite` **cookie session**, and a trusted ASP.NET Core BFF exchanges that
session for tokens when calling downstream services. The app already ships the server-side pieces
(ASP.NET Identity, `Microsoft.Identity.Web`, OpenID Connect, JWT bearer), so a BFF is the natural,
secure landing model — and it preserves the server-authoritative authorization the Blazor app had.

### The mandate
- **All authentication and authorization flows go through the BFF.** The BFF is the ASP.NET Core
  boundary the React SPA talks to — **it is the `API_DIR` project** (same-origin), owning auth,
  session, token custody, and authorization enforcement.
- **The React frontend never manages tokens.** No access/refresh tokens in JS, `localStorage`,
  `sessionStorage`, or app state; the SPA authenticates by sending its cookie to the same-origin BFF.
  Do **not** implement client-side token acquisition/refresh, and do **not** bypass the BFF to call a
  downstream service directly.
- **Do not weaken or simplify authorization.** Every role/claim/policy check the Blazor app enforced
  is preserved.

### BFF architecture (ASP.NET Core)
- **Browser ↔ BFF:** cookie authentication (`HttpOnly`, `Secure`, `SameSite=Lax/Strict`) +
  antiforgery on unsafe verbs. The React app calls same-origin BFF endpoints with the cookie.
- **Token custody & refresh:** the BFF runs the OIDC/Identity login (reuse `Microsoft.Identity.Web` /
  OpenIdConnect already present), **stores access/refresh tokens server-side** (in the auth session
  or a server token store), and **refreshes** them transparently. Tokens never reach the browser.
- **Downstream calls:** the BFF attaches the token when calling downstream APIs; here the preserved
  C# services are in-process, so the BFF endpoints call them directly (still enforcing authz). If a
  service is externalized, the BFF forwards with the token (a YARP/Duende-style BFF is acceptable).
- **Session management:** login, logout, sliding/absolute expiration, and revocation are the BFF's
  responsibility. Design it with `aspnet-core` (security & identity); research BFF specifics with
  `self-learning` (`/learn`) / `microsoft-docs` if needed.

### Migrating existing Blazor auth/authz → BFF (full fidelity)
From the graph, analyze the source model and **map every element** — nothing simplified or dropped:
- **AuthN:** `AuthenticationStateProvider`, cookie/circuit auth, `Microsoft.Identity.Web`/OIDC,
  Identity, and JWT bearer → BFF cookie session + server-side OIDC/token custody.
- **AuthZ:** every `[Authorize(Roles=…)]` / policy / `AuthorizeView` / requirement / handler
  (`Security/Authorization/`, `CustomAuthorizationService`) → BFF endpoint `[Authorize]`/policies +
  preserved service-level checks. **Roles, claims, policies, and the multi-branch/tenant context**
  are carried through unchanged.
- **User context & session:** the user identity, roles, claims, and selected branch the Blazor app
  held server-side → exposed to React via a BFF **user-context endpoint** (e.g., `GET /bff/user`) that
  returns identity/roles/claims for UI decisions. React **reads** this; it never decodes a token.

### Authorization at three layers (all enforced)
1. **UI-level** — protected routes, conditional rendering, and visibility in React, driven by the
   BFF user-context endpoint. **UX only — never the security boundary.**
2. **API/BFF-level** — `[Authorize]` + the same policies/roles on every BFF endpoint. **Authoritative.**
3. **Service-level** — business-rule authorization inside the preserved services (e.g., branch
   scoping, ownership) stays intact.

### UI integration with the BFF
- **Login/logout** via BFF endpoints (`/bff/login`, `/bff/logout`) that drive the OIDC flow and set/
  clear the cookie; React redirects, it does not perform the token dance.
- **Protected routes** gate on the BFF user-context (loading → authenticated → unauthorized states).
- **Session expiration:** on a `401` from the BFF, React clears client user state and redirects to
  login; silent refresh happens server-side in the BFF.
- **User-context propagation:** roles/claims/branch flow from the BFF endpoint into React context —
  the single source of client-side identity.

### Validation checklist (auth/authz)
- **Every protected operation goes through the BFF** (no direct SPA→downstream-service call; grep the
  frontend for non-BFF/base-URL fetches).
- **No tokens in the browser** (no JWT/refresh token in JS, storage, or network responses to the SPA;
  only the `HttpOnly` cookie).
- **Role/claim/policy parity** with the original — every source authorization check has an enforced
  BFF + service equivalent (verified via the graph, not assumed).
- **Session behavior** — login, logout, expiration, refresh, and unauthorized handling all behave
  correctly, validated end-to-end.

---

## Part 3 — KB-graph representation (auth, authz, localization)

These flows are **first-class graph content**, captured in the source graph (Phase 1) and the
migrated graphs (Phase 7), and reconciled by the comparison ([graph-comparison.md](graph-comparison.md)):
- **Authentication flows** — source: `AuthenticationStateProvider`/OIDC/Identity/circuit; target:
  browser → BFF cookie → OIDC/token custody. Nodes for login/logout/session endpoints; edges for the
  auth path.
- **Authorization relationships** — roles ↔ policies ↔ pages/endpoints/services; every source
  `[Authorize]`/`AuthorizeView`/policy maps to a BFF endpoint + service check (edges preserved).
- **Localization usage** — each component/screen → the i18next keys/namespaces it uses; each key →
  its en + pt values; backend-message localization edges.
- **UI ↔ BFF ↔ backend paths** — the SPA→BFF→service call chains (with auth), so the comparison can
  prove no protected path bypasses the BFF and no localized path lost its strings.

**Use the graph to validate:** no missing auth flow, no missing/weakened authorization enforcement
(a source check with no target equivalent is a gap), and no UI path that lost localization (a screen
with hardcoded strings or missing keys is a gap). These join the fidelity ledger as `localization`,
`auth`, and `authz` capability rows (status migrated/placeholder/deferred/replaced).

---

## Part 4 — Where this is enforced

| Concern                       | Plan (Phase 2)                            | Build (Phase 4/5)                                  | Gate (validation-metrics)                           | Graph/Final (Phase 7)                 |
| ----------------------------- | ----------------------------------------- | -------------------------------------------------- | --------------------------------------------------- | ------------------------------------- |
| Localization (i18next)        | choose namespaces; inventory `.resx` keys | externalize strings per screen; wire i18next       | Localization gate: no hardcoded strings, key parity | localization ledger + graph reconcile |
| Auth (BFF)                    | confirm BFF model; ADR                    | build BFF endpoints, cookie session, token custody | Auth gate: no browser tokens, all via BFF           | auth/authz ledger + graph reconcile   |
| AuthZ (roles/claims/policies) | map source model                          | enforce at BFF + services                          | AuthZ gate: role/claim/policy parity                | bottom-up authz sweep                 |
