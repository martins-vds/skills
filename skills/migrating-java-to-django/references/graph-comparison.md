# Original ↔ Migrated Knowledge-Graph Comparison (structural-equivalence validation)

The mandatory **post-migration** validation: prove the migration is *complete* — that nothing was
silently dropped — by comparing a knowledge graph of the original system against a freshly generated
graph of the migrated system. Semantic tests (Gate 2) prove *sampled behavior*; coverage proves
*lines exercised*; **only this comparison proves no component, relationship, or dependency went
missing.** It is non-optional and runs regardless of size, complexity, or how clean the suite looks.

## Why a naive diff fails (read this first)

A Java→Django migration **legitimately** changes structure, so a raw node-for-node graph diff is
almost all false positives. Expected, *non-gap* transformations include:

- `PascalCase` types → `snake_case` modules/functions; getters/setters **removed** (attribute access).
- Java package → Django app; DAO/repository/`EntityManager` → model `Manager`/`QuerySet`.
- `@Service` class → `services.py` functions; `@RestController` → DRF `ViewSet`+`Serializer`.
- `@Scheduled`/Quartz → Celery task; JPA `@Entity` → `models.Model`.

So the comparison operates on **semantic components and relationships mapped through the translation
rules** ([translation-rules.md](translation-rules.md)), **not** raw identifiers. Every delta is
classified as **preserved**, **legitimately transformed** (rule-explained), or a true **GAP**.

## The fidelity ledger (structural + behavioral accounting)

The graph comparison proves no *component, relationship, or dependency* was dropped — but high
fidelity (principle 9) also requires that no *behavior* was lost, and many behaviors aren't distinct
graph nodes: side effects, error-handling branches, data transformations, integration behavior,
config-driven branches, edge cases, and "minor" features. Track all of it in a **fidelity ledger** —
a living capability inventory, seeded in Phase 1 and reconciled here:

| Capability (source)                     | Kind       | Target counterpart          | Status       | Evidence                   |
| --------------------------------------- | ---------- | --------------------------- | ------------ | -------------------------- |
| `InvoiceService.charge()` rounding rule | behavioral | `services.charge_invoice()` | migrated     | Gate-2 golden test         |
| nightly reconciliation `@Scheduled` job | structural | Celery beat task            | migrated     | graph node + test          |
| invoice list → detail navigation flow   | UI         | view + template + route     | migrated     | `agent-browser` E2E test   |
| empty-string-as-NULL read quirk         | behavioral | (accepted divergence)       | replaced     | bug-report + approval      |
| legacy SOAP export endpoint             | structural | (none)                      | **deferred** | documented + user-approved |

- **Status** is one of: migrated / deferred / replaced / dropped — and **deferred/replaced/dropped
  MUST carry a justification** and explicit user approval (logged via
  `creating-oracle-to-postgres-migration-bug-report` or a `lessons-learned` card).
- **Structural** capabilities are verified by the graph comparison (below); **behavioral** ones by
  golden-behavior tests (Gate 2) plus their ledger entry. Together they make functional equivalence
  *validated, not assumed*.
- **UI** capabilities (where the source has a UI) are first-class: every screen/page, navigation &
  user flow, form, state transition (loading/error/success), data binding, and conditional/
  user-specific rendering is a ledger entry. They are represented **in the graph** — screens/pages as
  **nodes**, navigation & transitions as **edges** — so the comparison verifies all screens exist,
  all flows are preserved, and all UI↔backend interactions are intact; and they are validated
  **end-to-end** with `agent-browser` (see [testing-and-coverage.md](testing-and-coverage.md)).

## Step 1 — Generate both graphs

- **Original graph** already exists from Phase 1 (`/understand <SOURCE_DIR>` →
  `.understand-anything/knowledge-graph.json`). If stale, refresh it.
- **Migrated graph (NEW):** run `/understand <OUTPUT_DIR>` (e.g., `/understand new/`) from outside
  `OUTPUT_DIR`, producing a second graph for the Django system. Same mandatory standard as the
  source graph: comprehensive, internally consistent, code-derived; re-run if partial.
- Keep the two graph artifacts side by side (e.g., `source-graph.json`, `target-graph.json`) so the
  comparison is reproducible and auditable.

## Step 2 — Build the component crosswalk (graph-first)

Map each meaningful **source** node to its intended **target** counterpart using the migration plan
and translation rules, querying both graphs (`/understand-chat`, `/understand-explain`):

| Source (Java)              | Expected target (Django)                   | Carrier of the mapping |
| -------------------------- | ------------------------------------------ | ---------------------- |
| `@Entity` class            | `models.Model` subclass                    | plan + Part B          |
| DAO / repository method    | `Manager`/`QuerySet` method                | plan + Part B          |
| `@Service` method          | `services.py` function                     | plan + Part B          |
| `@RestController` endpoint | DRF view + `urls.py` route                 | plan + Part B          |
| `@Scheduled` job           | Celery task (+ beat)                       | plan + Part B          |
| JSP/JSF/Thymeleaf page     | Django template + view (or frontend route) | plan + Part B          |
| navigation flow / menu     | `urls.py` routes + view transitions        | plan                   |
| util/helper                | module function                            | Part A                 |

The crosswalk is the backbone of the comparison: a source component with **no** target counterpart
is the prime "missing component" signal.

## Step 3 — Detect the five gap classes

Cross-reference the graphs through the crosswalk and surface each, with evidence (source node →
expected target → found/not-found):

1. **Missing components** — a source class/function/module/endpoint/job **or screen/page** with no
   migrated counterpart.
2. **Structural inconsistencies** — counterpart exists but in the wrong layer/boundary (e.g., business
   logic that should be a service landed in a view; an entity merged/split unexpectedly).
3. **Broken relationships** — an edge present in the source (calls, inheritance, association, **or a
   navigation/user-flow transition**) with no equivalent edge in the target (e.g., `Invoice →
   Account` FK relationship not reproduced; a screen-to-screen flow that no longer connects).
4. **Missing dependencies** — a module/service/external dependency the source had that the target's
   graph doesn't show wired up (e.g., a queue producer, a cache client, a scheduled trigger, **or a
   UI↔backend data binding**).
5. **Behavioral-coverage gaps** — execution paths the source graph shows reaching the DB / crossing a
   service boundary that the **test/coverage** evidence (Phase 6) never exercises on the target.
   (Structural comparison *locates* these; Gate 2 + coverage *prove/refute* behavior.)

Then reconcile against the **fidelity ledger**: every behavioral capability (error handling, side
effects, config-driven branches, edge cases, "minor" features) **and every UI capability** (screen,
user flow, form, state transition, data binding) must have a ledger entry with a
migrated/deferred/replaced status — these are the losses a structural diff alone cannot see (UI
*rendering/state* behavior in particular needs `agent-browser` E2E evidence, not just a graph node).

## Step 4 — Classify, then resolve every delta

For each delta:

- **Preserved / legitimately transformed** → record the rule that explains it; no action.
- **GAP** → it is either:
  - **a defect** → fix it (migrate the missing component, restore the relationship/dependency, add
    the missing test) and re-run the comparison; or
  - **an intentional divergence** → document and get **explicit user approval**, logged via
    `creating-oracle-to-postgres-migration-bug-report` (DB tier) or a `lessons-learned` card.

No GAP is left silently unresolved. Output a **traceable mapping report** — every source component →
its target status (preserved / transformed / fixed / accepted-divergence) — so completeness is
auditable, not asserted. This report is the observability/debuggability artifact for the migration.

## Step 5 — Gate on it

Structural equivalence (Gate 4 in [validation-metrics.md](validation-metrics.md)) **passes only when**
every source component is accounted for in the crosswalk, no unresolved missing
component/relationship/dependency remains, **every fidelity-ledger capability has a
migrated/deferred/replaced status (deferrals/replacements justified and user-approved)**, and every
accepted divergence is documented. A failing comparison blocks "migration complete" — surface it
with evidence and the mapping report; never wave it through.

## When to run it

- **Primary:** Phase 7, once all increments are migrated and Gates 1–3 are green — the final
  completeness check before integration.
- **Incrementally (recommended for large systems):** after each bounded context finishes, compare
  just that context's sub-graphs so gaps surface early instead of all at the end.
