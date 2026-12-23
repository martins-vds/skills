# Final Migration Verification Pass (high-fidelity, bidirectional)

The exhaustive end-of-migration audit that proves the React + ASP.NET Core API system is
high-fidelity to the Blazor original — **nothing left behind**. It runs in Phase 7 *after* all
increments are migrated and per-increment gates are green, and it **extends Gate 4**: where
per-increment Gate 4 compares graphs as slices land, this pass re-verifies the *whole* system from
**two directions** and emits a structured report.

This is not a superficial review. Treat anything missing, partial, behaviorally changed, broken, or
uncertain as a **gap** — and write every gap into the repo plan the instant you find it.

## Sources: evidence vs. progress artifacts

**Authoritative evidence — the only basis for any conclusion:** the **Blazor codebase**, the
**React codebase**, the **ASP.NET Core API codebase**, the freshly-rebuilt **source / API / frontend
KB graphs**, and executable tests run against real services. Every finding must rest on observed
code, actual execution paths, and actual graph relationships.

**Non-binding — never evidence of correctness:** migration-*progress* artifacts — status reports,
"completed"/"done" checklists, deferred/"not implemented"/backlog lists, the many `*_SUMMARY.md` /
`*_FIXES.md` files in the repo root, sprint artifacts, internal "already done" notes, **and the
migration plan's / fidelity ledger's own status labels**. The plan and ledger are where you **record**
findings and continuity (§7) — an *output* of this pass, not an input that pre-confirms it. If
documentation and code/graph disagree, **code + graph win**.

## Objectivity — re-prove everything, ignore progress artifacts (mandatory)

Run this pass **objectively, from first principles**, as if *no prior validation guarantees exist and
no prior migration status is trustworthy* — every capability must be proven again. Actively resist
confirmation bias:

- ❌ "It's marked done, so it exists" → verify it exists *and* behaves correctly, in code + graph.
- ❌ "It's marked deferred, so missing is acceptable" → re-confirm the capability is genuinely absent
  *and* that the deferral was actually user-approved and documented; a label never excuses a gap.
- ❌ "It was already reviewed, so it needn't be re-checked" → re-validate from scratch.

**Independently re-discover** the inventory of screens, services, workflows, endpoints, jobs, and
integrations via fresh KB-graph queries + top-down UI traversal + bottom-up system analysis — do
**not** rely on any previously documented inventory. Every conclusion is evidence-based.

## 1. Rebuild ALL graphs first (mandatory, even if they exist)

Refresh understanding of the *current* state of all three codebases — stale graphs invalidate the
whole pass:

```bash
/understand <SOURCE_DIR>       # refresh the Blazor source graph
/understand <API_DIR>          # refresh the ASP.NET Core API graph
/understand <FRONTEND_DIR>     # refresh the React frontend graph   (all run from outside the dirs)
```

All graphs must capture **reachable and non-reachable** functionality, **UI and non-UI** components,
and the relationships among screens, routes, endpoints, services, business logic, integrations,
persistence, jobs, handlers, and external systems. Graphs are the **authoritative source of
understanding**, used **graph-first** — but apply **trust-but-verify** (principle 6): query them as
much as possible; if one looks incomplete/inconsistent, **verify the suspected gap in code**, and
treat a confirmed graph gap as a *finding* (record it in the report §A and the repo plan).

## 2. Top-down verification — from the UI (mandatory)

Enumerate from the **Blazor source graph** **every** screen, page, `@page` route, menu entry, user
workflow, and user-triggered action (form/command/button/search/submit/navigation/state transition).
For each, verify the React + API system preserves, **high-fidelity**:

- **UI fidelity:** screen existence, purpose, route/entry point, functionally-relevant layout
  behavior, inputs/actions/outputs, **error/success/loading/empty states**, navigation paths &
  transitions, data shown to the user, multi-screen workflows, role-/branch-driven UI behavior, and
  UI-triggered validation & business rules.
- **No-UI behavior triggered from the UI:** API calls, business-logic execution in the preserved
  services, data reads/writes/updates/deletes (with soft-delete/tenant filters), integration calls
  to external systems (BrasilAPI/IBGE, email, PIX, PDF, CSV), real-time updates, persistence side
  effects, and notifications/exports/downloads.
- **UI stack & placeholders:** confirm each migrated screen is **React + TailwindCSS** with **no
  Syncfusion/MudBlazor** left in the frontend (principle 12), and that any screen still on a
  **placeholder** preserves its layout/flow, is clearly marked pending, and has a tracked follow-up
  task — a placeholder is an acknowledged gap toward full fidelity, never "done."
- **Localization & auth (principle 13):** confirm the screen is **i18next-localized** (no hardcoded
  strings; en/pt parity; language switching), that login/logout/protected-routes/session-expiry work
  through the **BFF**, that the browser holds **no token** (only the `HttpOnly` cookie), and that the
  screen's authorization (role/claim/policy visibility + access) matches the source and is enforced
  server-side ([localization-and-auth.md](localization-and-auth.md)).

Validate live with `agent-browser` against the running Docker-Compose stack (see
[testing-and-coverage.md](testing-and-coverage.md) §12). **Everything reachable from the UI is
high-fidelity mandatory scope** — nothing UI-reachable is "low priority."

## 3. Bottom-up verification — from non-UI functionality (mandatory)

Enumerate from the source graph **everything not reachable from any screen**: scheduled/background
work, batch processing, integrations, ERP/external-sourced flows, message/event handlers, startup
logic (`Program.cs` DI/middleware/auth wiring), maintenance utilities, file processing (PDF/CSV/PIX
generation), the **BFF auth/authz stack** (OIDC/Identity login, server-side token custody + refresh,
cookie session, every role/claim/policy enforced at BFF + service), **backend-originated localized
messages** (validation/errors/emails), soft-delete enforcement paths, non-screen API endpoints,
shared/domain services invoked only indirectly, persistence behavior & side effects, and monitoring/
reconciliation/recovery logic. For each, verify the migrated system preserves equivalent
**behavior, data handling, integration behavior, side effects, and operational intent** — most of
this is the **preserved C#**, so confirm it is still wired up and reachable through the API, not
orphaned.

Top-down and bottom-up are **both mandatory and independent** — doing one never excuses skipping the
other.

## 4. "Nothing left behind" — the fidelity bar

Every original capability must be *accounted for*: every screen, every user flow, every backend/
non-UI capability, every external integration, every meaningful business rule, side effect, and
execution path. Reconcile each against the **fidelity ledger** — but treat its
`migrated`/`deferred`/`replaced` labels as **claims to re-prove from code + graph, not evidence**:
confirm every `migrated` item actually exists and behaves, and that every `deferred`/`replaced` item
was genuinely user-approved. You MUST NOT treat anything as optional, incidental, cosmetic, low
value, or safe to omit **without explicit documented justification + user approval**. If it's
missing, partial, behaviorally changed, broken, or uncertain → it's a **gap**.

## 5. Compare the graphs (core mechanism, not optional)

Run the full source↔(API+frontend) comparison in [graph-comparison.md](graph-comparison.md) over the
whole system, hunting: missing screens / routes / workflows / components / services / endpoints /
handlers / jobs / integrations / persistence operations / dependencies / domain behaviors;
mismatched component relationships; broken end-to-end flows; orphaned functionality; and graph
inconsistencies that imply missing coverage. Map deltas through the translation rules so legitimate
transforms aren't false gaps. This comparison is a **core validation mechanism**.

## 6. Graph-first, verify in code only when necessary

Drive both sweeps from graph relationships; query the graphs as much as possible. Read files only to
verify a suspected gap, resolve ambiguity, or confirm missing behavior (the file-read gate). When a
graph appears to miss something: **(1)** note the graph gap, **(2)** verify it in code, **(3)**
reflect the finding in the final gap plan. Graph authoritative; trust but verify.

## 7. Write gaps into the repo plan as you find them (mandatory)

Every discovery — missing functionality, new task, task dependency, sequencing change (do B before
A), follow-up work, anything affecting continuity — is written into the **repo migration plan
immediately**, as found. Nothing stays in transient reasoning, memory, or chat. The plan must be
durable and sufficient for **another agent/engineer to continue cold**, recording: the discovered
gaps; sequencing rationale; what was verified; what remains to fix; what depends on what; whether a
graph issue was found and how it was resolved; and for each gap, **UI vs non-UI** and **top-down vs
bottom-up**.

## 8. External systems & real integrations

Wherever the original depended on external systems — BrasilAPI/IBGE (Refit), SendGrid/MailKit email,
PIX/QR, QuestPDF, CSV, Azure SignalR, Application Insights — verify that functionality is preserved
high-fidelity, using **real** services via Docker Compose where available (see
[testing-and-coverage.md](testing-and-coverage.md) §8–9). Unit-test parity alone is **not**
sufficient when the original behavior involved real external dependencies.

## 9. No assumptions, no silent simplification

Do not: assume something is "too large/heavy" and silently simplify; skip the graph comparison
because the code looks complete; skip top-down because bottom-up was done (or vice-versa); assume
missing graph data means missing functionality (verify it); assume present code means correct
migrated behavior (verify it); **trust any migration-progress artifact as evidence** that a feature
exists, is correct, or is acceptably omitted; or treat prior documentation as proof verification is
unnecessary. A real tool/execution limit is surfaced clearly and the repo plan amended — never a
silent change of approach.

---

## Required output — structured report (sections A–G)

Produce the pass result in exactly these sections:

- **A. Graph Refresh Summary** — what was refreshed/rebuilt in the source, API, and frontend graphs;
  any inconsistencies or trust-but-verify findings.
- **B. Top-Down High-Fidelity Findings** — screen/workflow findings; missing/degraded UI fidelity;
  missing/degraded screen-triggered no-UI behavior.
- **C. Bottom-Up High-Fidelity Findings** — non-screen findings; missing/degraded background/
  integration/system/auth behavior; orphaned preserved services.
- **D. Source vs API+Frontend Graph Comparison Findings** — structural gaps; behavioral-mapping
  gaps; orphaned/missing components.
- **E. Repo Plan Updates Required** — every gap added to the repo plan; sequencing changes;
  dependencies & follow-ups; continuity notes for another agent.
- **F. Final Gap List** — every remaining issue, each classified by: UI fidelity · non-UI fidelity ·
  top-down · bottom-up · graph inconsistency · external-integration gap · **placeholder (incomplete
  migration)** · **removed-library leakage (Syncfusion/MudBlazor still present)** · **localization gap
  (hardcoded string / missing key / non-i18next)** · **auth/authz gap (browser token / BFF bypass /
  missing role-claim-policy enforcement)**.
- **G. Final High-Fidelity Assessment** — is the migration complete? what's still missing? what must
  be fixed before it's fully high-fidelity?

## Gate

The migration is **not** "complete" until this pass runs, all graphs are refreshed and compared,
top-down **and** bottom-up sweeps are done, UI **and** no-UI fidelity are validated (real external
integrations included), **the frontend is confirmed Syncfusion/MudBlazor-free (React + TailwindCSS
only) and every remaining placeholder is tracked with a follow-up task**, **localization is
i18next-only (no hardcoded strings, en/pt parity) and auth is BFF-only (no browser tokens, full
role/claim/policy parity enforced at BFF + service)**, every gap is in the repo plan, and §G can
honestly report no unresolved gap (or only user-approved, documented deferrals).
Every conclusion is **evidence-based** (code + graph + verified execution), never drawn from a
migration-progress artifact. A pass that surfaces unresolved gaps **blocks completion** — surface
them with evidence.
