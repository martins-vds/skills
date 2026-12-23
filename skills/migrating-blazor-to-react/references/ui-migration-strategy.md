# UI Migration Strategy — React + TailwindCSS (Syncfusion & MudBlazor removed)

The definitive UI-layer strategy for this migration. It supersedes any earlier guidance that
treated Syncfusion React (or a Material kit) as a migration *target*. Read it before Phase 2 design
and before every Phase-4 UI increment.

## The mandate (non-negotiable)

- **Target UI stack is React + TailwindCSS.** Every migrated screen and component is a React
  function component styled with **TailwindCSS utilities**.
- **Syncfusion and MudBlazor are removed entirely — not ported.** No Syncfusion component (Blazor
  *or* React), no MudBlazor component, and no `Syncfusion.*` / `MudBlazor` package appears in the
  migrated frontend. There is **no hybrid** — the target never mixes an old UI framework with the
  new one.
- **No component-library replacement by default.** Do not swap Syncfusion/MudBlazor for another
  styled component library (MUI, Ant, etc.). Build with React + Tailwind. If a project genuinely
  needs unstyled/headless primitives for accessibility (e.g., Radix, or shadcn/ui — copy-in
  Tailwind components, not a styled dependency), that is an **explicit Phase-2, user-approved**
  decision recorded in an ADR — never a default and never a Syncfusion-style dependency.
- **Vendor references are analysis-only.** Source markup and vendor documentation
  are used **solely to understand** how the source components behave — their features, interaction
  patterns, events, data contracts, and edge cases — so the React + Tailwind rebuild is
  high-fidelity. They **must not** generate Syncfusion-based implementations or influence the target
  architecture.

## Why this changed from the original skill

The original skill proposed mapping Syncfusion Blazor → Syncfusion React (a "natural 1:1 path") and
MudBlazor → a Material React kit. This update **removes that path**: the goal is to eliminate the
Syncfusion/MudBlazor dependency and standardize on React + TailwindCSS, so the migrated UI is
library-independent, easier to maintain, and free of licensing coupling. High fidelity is still
mandatory — the removal changes *how* we rebuild each component, not *whether* every screen, flow,
and interaction survives (principle 9). See [translation-rules.md](translation-rules.md) Parts D/E
for the concrete component-by-component approach.

## Component rewrite strategy

For each source component, work in this order:

1. **Understand the source (analysis-only).** From the knowledge graph, source markup and
   relevant component documentation, enumerate exactly
   what the component does: inputs/outputs, columns/fields, editing modes, filtering/sorting/paging,
   selection, validation, events/callbacks, templates, empty/loading/error states, and every
   user-triggered action and its backend call. Record each as a fidelity-ledger UI capability.
2. **Classify complexity** to choose the rebuild path:
   - **Tier 1 — simple** (buttons, inputs, cards, labels, layout, tabs, dialogs, toasts,
     dropdowns, date pickers, simple forms): rebuild **fully** in React + TailwindCSS now. These
     are not allowed to become placeholders.
   - **Tier 2 — moderate** (menus, toolbars, steppers, accordions, simple lists/tables with
     client-side sort/filter): rebuild fully in React + Tailwind now; use small, well-tested
     building blocks.
   - **Tier 3 — complex** (rich data grid with server ops, scheduler/calendar, charts, tree grid,
     pivot, file manager, rich-text editor): rebuild fully **if feasible in the increment**;
     otherwise create a **placeholder** (below) that preserves the flow and data, and track the
     full rebuild as an explicit follow-up task.
3. **Build with React + Tailwind** guided by `ui-ux-pro-max` (React/Tailwind/shadcn stack) and
   `vercel-react-best-practices`. Preserve every capability from step 1; wire data to the API
   ([translation-rules.md](translation-rules.md) Part B). Reproduce theme/branding, responsive
   breakpoints, and accessibility (labels/ARIA) with Tailwind.
4. **Validate** the rebuilt (or placeholder) component end-to-end with `agent-browser`
   ([testing-and-coverage.md](testing-and-coverage.md) §12) and reconcile its ledger row.

## Placeholder strategy (for components that can't be fully migrated yet)

Placeholders exist so that **complexity never becomes a dropped feature** (requirement 8: no
shortcuts, no silent simplifications). A placeholder is a *temporary, honest stand-in* — never an
excuse to skip work.

**When a placeholder is allowed:** only for Tier-3 complex components that cannot be fully rebuilt
within the current increment. Tier-1/Tier-2 components are always fully built. A placeholder is
always paired with a tracked follow-up task and a fidelity-ledger row with status `placeholder`.

**What a placeholder MUST do:**
- **Exist as a real React + TailwindCSS component** on the correct route/screen — no blank page, no
  removed navigation entry.
- **Preserve layout and flow** — occupy the component's place in the screen so surrounding layout,
  navigation, and multi-step workflows still work.
- **Keep the user flow executable** — the user can still reach the screen, navigate away, and
  complete adjacent steps. Where practical, show the real data (e.g., render the grid's rows as a
  basic Tailwind table even if advanced grid features are stubbed) so the flow remains meaningful.
- **Clearly indicate refactoring-required status** — a visible, unambiguous marker (e.g., a
  Tailwind-styled banner/badge reading "Placeholder — full <feature> pending") so it is never
  mistaken for finished UI.
- **Wire the essential backend call where feasible** — a placeholder should still trigger the core
  API interaction it represents when doing so keeps the flow functional; if it can't yet, the
  missing interaction is recorded as part of the follow-up task.

**What a placeholder MUST NOT do:**
- silently omit a screen, a route, or a navigation entry;
- break an end-to-end user flow;
- pretend to be complete;
- embed Syncfusion/MudBlazor "just to fill the gap" (that reintroduces the removed dependency).

**Tracking:** every placeholder is (1) a fidelity-ledger row with status `placeholder` + the list
of not-yet-implemented capabilities, and (2) an explicit task in the repo migration plan (principle
11) with the reason and the plan to complete it. Placeholders are surfaced in the final verification
pass and the graph comparison — a placeholder is an *acknowledged, tracked* gap, never a hidden one.

## Progressive enhancement approach

Rebuild in escalating fidelity so the system is always working and continuously improving:

1. **Skeleton / placeholder** (Tier-3 only, when needed) — screen present, flow executable, data
   shown where feasible, clearly marked, tracked.
2. **Functional** — the component's behavior is fully reproduced in React + Tailwind: all
   inputs/actions/validation/states and backend calls work; the placeholder marker is removed and
   the ledger row flips to `migrated`.
3. **Polished** — accessibility, responsive behavior, theming/branding, empty/loading/error states,
   and interaction niceties are brought to parity with (or above) the original.

Each level is committed as a small, reversible increment and re-validated (gates +
`agent-browser`). A screen never regresses below "flow executable"; a Tier-3 placeholder is not
considered done until it reaches at least **Functional** and its ledger row is `migrated` (or a
documented, user-approved deferral).

## Graph & ledger integration (UI fidelity is auditable)

- **Source graph:** the original Syncfusion/MudBlazor components are represented as nodes and their
  screen/flow relationships as edges (Phase 1).
- **Target graph:** every source UI node must map to either a fully-built React + Tailwind component
  **or** a placeholder component node — both appear in the `FRONTEND_DIR` graph. A source UI node
  with **no** target node is a missing-component gap; a target node still in `placeholder` status is
  a tracked, incomplete-migration gap.
- **Graph comparison** ([graph-comparison.md](graph-comparison.md)) uses this to detect missing UI
  components, incomplete migrations, and placeholder coverage — every source screen/component is
  accounted for as migrated, placeholder (tracked), or deferred/replaced (justified + user-approved).
- The **final verification pass** ([final-verification.md](final-verification.md)) re-proves this
  objectively from code + graphs, ignoring any progress artifact.
