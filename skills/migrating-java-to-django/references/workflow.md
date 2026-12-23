# Migration Workflow — full phase procedures

The detailed companion to the **The workflow** section of `SKILL.md`. SKILL.md carries a compact
summary of each phase plus the always-on hard rules (Operating principles, Self-monitoring,
Guardrails, Red flags); this file holds the full step-by-step procedure. Read the relevant phase
here as you enter it. The hard rules in SKILL.md always apply and are not repeated in full here.

## Phase 0 — Intake & load the contract

**First, establish the two working locations — ask the user and record them before anything else:**

- **`SOURCE_DIR`** — where the original Java code lives (e.g., `old/`). This is the **read-only**
  source of truth and is **never modified** (see SKILL.md guardrails).
- **`OUTPUT_DIR`** — where the new Django project is written (e.g., `new/`). All generated code,
  migrations, and tests land here.

If the user hasn't said, ask plainly — *"Where is the Java source (read-only), and where should the
new Django code go?"* — and don't proceed until both are known. Reuse these paths everywhere below:
analyze with `/understand <SOURCE_DIR>`, and write all output into `OUTPUT_DIR`.

Then read [methodology.md](methodology.md), [translation-rules.md](translation-rules.md), and
[validation-metrics.md](validation-metrics.md). If the user supplied the article (or any spec) as a
PDF, extract it first with the `pdf` skill. These three files are the fixed contract for the whole
migration. Then **recall prior migration lessons** with `lessons-learned` — load any `docs/lessons/`
cards relevant to this codebase, Java→Django translation, or the Oracle→PostgreSQL tier, and treat
them as constraints so you don't repeat past mistakes.

## Phase 1 — Deep codebase understanding (MANDATORY FIRST STEP)

Do **not** generate a plan or migrate anything until this phase is complete. Produce a written
understanding artifact, not just a mental model.

> **The knowledge graph is non-negotiable.** You MUST generate it (step 3) *every time* — regardless
> of codebase size, regardless of perceived complexity, and **regardless of how complete the
> documentation looks**. Existing docs are never a reason to skip or shrink this step. The graph,
> derived primarily from the code itself, is the source of truth the rest of the migration reasons
> from.

1. **Survey the whole codebase.** Build/dependency files (`pom.xml`, `build.gradle`), package
   layout, entry points, frameworks (Spring? JEE? plain Java?), and persistence — JPA/Hibernate,
   JDBC, and any **MyBatis/iBatis mapper XML** (hand-written Oracle SQL is the highest-risk
   surface; inventory every mapper statement).
2. **Read existing documentation — but filter it, and never let it substitute for code analysis.**
   In `SOURCE_DIR` you **may** use docs that help you understand the *current* system — architecture
   descriptions, API docs, code explanations, design notes — alongside the **existing test suites**
   (your cheapest source of intended behavior and first reuse target in Phase 6). You **must ignore**
   any documentation about *migration or transformation* — porting guides, conversion playbooks,
   "how to adapt/convert this system," or skill/codegen instructions — because producing those is
   **this skill's job**, not an input to it. Treat documentation as a hint, never the authority: it
   must not replace, reduce, or outrank the code-derived analysis, and its apparent completeness is
   never a reason to skip the graph (step 3).
3. **Generate the knowledge base + dependency graph (MANDATORY).** Run `/understand <SOURCE_DIR>`
   (e.g., `/understand old/`) so it analyzes the read-only source as its working set. Run it from
   **outside** `SOURCE_DIR` so the generated `.understand-anything/` graph lands in your workspace,
   not inside the pristine source. The graph it writes to `.understand-anything/knowledge-graph.json`
   must be **comprehensive, internally consistent, and derived primarily from the code** (not
   inferred from documentation), and must represent the full structure of the codebase and the
   relationships between **files, classes, functions, modules, dependencies, and data flow where
   derivable**. Its tree-sitter + LLM pipeline extracts every file, class, function, import, and
   inheritance/call edge — the multi-file dependency graph and class-hierarchy resolution the
   article (§9) requires, generated for you instead of by hand. If the graph comes back partial or
   inconsistent, re-run/expand it before continuing — an incomplete graph is not an acceptable basis
   for migration. **Trust it by default, but verify as you go:** if later cross-checking, unexpected
   behavior, or an unexplained execution-path gap shows the graph is wrong/incomplete, validate via
   code, **reconstruct the graph** (`/understand` re-run), and re-run the affected analyses — treat
   discrepancies as critical, never ignore them. Then:
   - `/understand-domain` — extract business domains, flows, and steps; the raw material for
     mapping bounded contexts onto Django apps.
   - `/understand-onboard` — produce the written understanding artifact.
   - `/understand-chat "<question>"` — interrogate the graph while planning and migrating (e.g.,
     "what depends on `BillingService`?", "which classes hit Oracle directly?").
   Re-run `/understand` incrementally as the codebase changes — it only re-analyzes what moved.
   If the plugin is unavailable, fall back to building the graph by hand (extract `import`/
   `extends`/`implements`/field-type edges into an adjacency list) and use `find-skills` to locate
   a graph helper.
4. **Add a narrative blueprint** with `architecture-blueprint-generator` (`PROJECT_TYPE=Java`) to
   complement the graph with prose on modules, layers, boundaries, and data flow.
5. **Map the target** with `architecture-patterns` (does the source use clean/hexagonal/layered
   architecture, and how should that land in Django apps?) and `django-patterns` (canonical
   layout). Derive the **leaf-first migration order** by topologically sorting the dependency
   graph from step 3.
6. **Enumerate every capability into the fidelity ledger (high fidelity, principle 9).** From the
   graph, list the **structural** capabilities (entities, services, endpoints, jobs, integrations);
   from reading the flagged hotspots and the legacy tests, list the **implicit/behavioral** ones the
   graph can't represent — side effects, error-handling branches, data transformations,
   config-driven branches, edge cases, and "minor" features. **Where the source has a user-facing
   UI, also inventory every screen/page, navigation/user flow, form, state transition, data binding,
   and entry point** (screens as graph nodes, flows as edges). Seed a living **fidelity ledger**
   (capability → kind → intended target → status → evidence; see
   [graph-comparison.md](graph-comparison.md)). This is the master list nothing is allowed to fall
   off: every entry must end the migration as migrated, or deferred/replaced **with justification**.

**Graph-first from here on.** Once the graph exists, answer every structural question by **querying
it** (`/understand-chat`, `/understand-explain`) — dependencies, call paths, who-uses-what, component
location, inferred behavior. Querying the graph (repeatedly, different angles) is the default move
for all later analysis and for every increment in Phase 4; opening a source file is a **last resort**
gated by the SKILL.md guardrail.

**Exit criterion:** you can name every module, its dependencies, its tests, its database touch
points, and its complexity category (methodology §4).

## Phase 2 — Generate the migration plan (REQUIRED)

Use the superpowers planning skills — do not improvise a plan.

1. Invoke `brainstorming` to explore intent, constraints, and 2–3 target-design approaches
   (e.g., DRF API vs. server-rendered Django; app decomposition; strangler-fig vs. module-by-
   module). Get the user's design choice.
2. Invoke `writing-plans` to produce a bite-sized, checkbox plan saved under
   `docs/superpowers/plans/`. The plan **must** include:
   - **Codebase decomposition** — units in dependency-graph (leaf-first) and complexity order.
   - **Migration phases/increments** — each one small, buildable, testable.
   - **Java→Django component mapping** — per unit, citing
     [translation-rules.md](translation-rules.md) Part B.
   - **Oracle→PostgreSQL strategy** — schema, queries, stored procedures, data validation
     (Phase 5 skills).
   - **Testing & validation approach** — golden-behavior capture + mirrored tests + the three
     gates (Phase 6 / validation-metrics.md).
   - **Risk register** — article §6.4 hotspots and any unit flagged "no clean Django equivalent".

The plan is a **living document**, not a one-time artifact (principle 10): it stays the externalized
source of truth through execution. Every later discovery, reordering, deferral, or approach change is
written back into it immediately, so it always reflects all tasks, order, dependencies, and progress
and stays self-contained enough for another agent to continue cold.

## Phase 3 — User approval gate (STRICT)

Present the plan and **stop**. Do not migrate, scaffold, or modify code until the user explicitly
approves. This inherits the `brainstorming` HARD-GATE. If the user requests changes, return to
Phase 2. Record the approved plan as the baseline for self-monitoring.

## Phase 4 — Incremental migration (NO BIG BANG)

Create/confirm an isolated workspace with `using-git-worktrees`. **All new code is written into
`OUTPUT_DIR`; `SOURCE_DIR` is only ever read** (for golden behavior and reference) and must stay
unchanged.

**Bootstrapping & containerization — use the Docker skills, never improvise.** Scaffolding the Django
project shell, standing up any runtime environment, and introducing **any new service or dependency**
(the Django app, PostgreSQL, Redis/broker, Celery worker & beat, nginx, object storage, …) MUST go
through the specialized skills — they are the authoritative, standardized mechanism, not optional:
- `docker-expert` — container best practices and image-design decisions.
- `multi-stage-dockerfile` — every Dockerfile (build/runtime split, minimal final image).
- `docker-compose-orchestration` — the multi-service setup wiring app + DB + cache + workers with
  health checks and dependency ordering.
Do **not** hand-write Dockerfiles or `docker-compose.yml` ad hoc, skip containerization where it
applies, substitute a simpler/generic approach, or partially apply these skills while bypassing key
steps — even under time pressure or perceived complexity. Every new service/dependency (backend,
API, database, supporting infra) is containerized and folded into the **same** orchestration setup.
If you're unsure, these skills are still the default.

Then execute the plan with `subagent-driven-development` (preferred — fresh subagent per
increment + two-stage review) or `executing-plans` (single session). Keep the plan/ledger/TodoWrite
**continuously updated as you execute** (principle 10): tick off completed steps, and the instant an
increment reveals a new task, a reordering, a deferral, or an approach change, record it (task +
reason + when/how) before continuing — no hidden state, no undocumented "later." For **each**
increment, run the loop:

```dot
digraph increment {
  rankdir=LR;
  a [label="Resolve deps\n(graph context)" shape=box];
  b [label="Capture Java\ngolden behavior" shape=box];
  c [label="Write failing\nDjango tests (TDD)" shape=box];
  d [label="Transform\n(apply rules)" shape=box];
  e [label="Build +\nmigrate" shape=box];
  f [label="Run 3 gates" shape=diamond];
  g [label="Commit\nincrement" shape=box];
  a->b->c->d->e->f;
  f->g [label="all pass"];
  f->d [label="fail: fix"];
}
```

- **Resolve dependencies from the graph first** so the transformation context is complete
  (methodology §2). Pull the unit's resolved dependencies, callers, and a plain-English summary from
  the knowledge graph with `/understand-explain <file-or-symbol>` (and `/understand-chat` for
  follow-ups) — base the transform on **graph-derived relationships, never assumptions**. If you're
  unsure how a unit behaves or what depends on it, query the graph; do not guess. Open the unit's
  source file only when the graph is missing a detail you genuinely need (an exact literal, an
  algorithm body) — read the minimum, not the whole module.
- **Capture golden behavior** with `java-junit` / existing tests (validation-metrics Gate 2).
- **Test-first** with `test-driven-development` + `django-tdd` — see the test fail before writing
  the Django code.
- **Transform** by writing new Django code into `OUTPUT_DIR` (never edit `SOURCE_DIR`) per
  [translation-rules.md](translation-rules.md); `django-patterns`, `django-security`,
  `django-celery` for framework concepts.
- **Gate** every increment on [validation-metrics.md](validation-metrics.md) before committing.
  Small, reversible commits only.
- **Capture a lesson** with `lessons-learned` whenever an increment surprises you — a gate catches
  a recurring Java-ism, a missed dependency, a flaky pattern, or an Oracle→PostgreSQL behavioral
  diff. Recall relevant cards before the next increment so the fix transfers forward.

## Phase 5 — Database migration (Oracle → PostgreSQL)

Interleave with Phase 4 for data-access increments; never hand-roll it.

1. `reviewing-oracle-to-postgres-migration` — risk-assess the scope up front.
2. `migrating-oracle-to-postgres-stored-procedures` — PL/SQL → PL/pgSQL.
3. `planning-oracle-to-postgres-migration-integration-testing` — plan data-access tests.
4. Model the schema per [translation-rules.md](translation-rules.md) Part C (or `inspectdb` for
   legacy schemas).
5. **Data validation & consistency** — verify row counts, key types, and the article §6.4 / review
   hotspots (empty-string vs NULL, collation, coercion). Log every behavioral difference with
   `creating-oracle-to-postgres-migration-bug-report`; review queries with `postgresql-code-review`
   and `postgresql-optimization`.

## Phase 6 — Continuous testing & validation (coverage-driven, graph-informed)

Testing the new Django code is **measure-first and evidence-based** — never write tests on guesswork.
Follow the full procedure in [testing-and-coverage.md](testing-and-coverage.md); the mandatory spine:

1. **Measure coverage first** with the `pytest-coverage` skill — `pytest --cov=<module>
   --cov-report=annotate:cov_annotate`, then read `cov_annotate/` where lines starting with `!` are
   uncovered. Do this **before** generating any test, and re-run it before claiming any gain.
2. **Map every gap** (each `!` line) to its function/class/module/branch/path, **grounded in the
   knowledge graph** (`/understand-explain`, `/understand-chat`) — contextualize the line, find its
   dependents, data flows, and indirect/branch-only paths.
3. **Learn from the legacy tests first** — analyze the old codebase's tests (patterns, setup,
   assertions, edge cases, data setup), correlating old test→old code→new code via the graph, then
   **transcribe and adapt** the relevant ones to the new APIs/structure, preserving intent and
   semantic equivalence (Gate 2) — never blind-copying.
4. **Generate targeted tests** for the remaining uncovered lines/branches/paths — each justified by
   coverage data + graph + legacy behavior; no boilerplate, no target-less tests.
5. **Integration-test against the real database** — whenever Docker Compose provides DB services
   (the Phase-4 stack), exercise persistence against the **real** PostgreSQL, not mocks/in-memory
   (connections, schema, queries, transactions, failure modes). **Update the DB seed/setup** so
   those tests can actually run (sufficient, deterministic, repeatable, schema-aligned). Let the
   graph decide which integration tests and what DB state are needed; coordinate with
   `planning-oracle-to-postgres-migration-integration-testing`.
6. **Re-measure and repeat** until coverage is maximized; confirm uncovered areas shrank and
   persistence paths are exercised.
7. **UI & end-to-end user-flow tests (when the source has a UI)** — drive the running Docker-Compose
   stack with `agent-browser` to validate complete journeys (entry → navigation → action → result),
   multi-step workflows, error flows, edge cases, and data-driven UI: screens render, flows execute
   fully, data appears correctly, errors are handled, and UI-triggered integration paths (backend +
   external systems like ERP) are exercised against real services. Each validated flow is ledger
   evidence (testing-and-coverage.md §12).

Also: run `django-verification` (lint → test → security) frequently; check blast radius with
`/understand-diff` before committing; diagnose failures with `systematic-debugging` / `diagnose`
(never paper over a red test); and gate every completion claim through
`verification-before-completion`.

## Phase 7 — Finish & integrate

When all increments are migrated and Gates 1–3 are green:

1. **Final high-fidelity verification pass (MANDATORY)** — the exhaustive end-of-migration audit;
   follow [final-verification.md](final-verification.md). **Refresh both graphs** (`/understand
   <SOURCE_DIR>` *and* `/understand <OUTPUT_DIR>`, even if they exist), then verify the whole system
   **bidirectionally**: **top-down** from every screen/route/menu/workflow (UI fidelity + the
   backend/integration/persistence behavior those screens trigger) and **bottom-up** from every
   non-UI capability (scheduled/background jobs, batch, workers, integrations, ERP flows, message
   consumers/publishers, event handlers, startup logic, maintenance/CLI, non-screen APIs, indirect
   domain services, security/reconciliation/recovery paths). Run the Java↔Python **graph comparison**
   (Gate 4, [graph-comparison.md](graph-comparison.md)) as the core mechanism; apply trust-but-verify
   on any suspected graph gap; include **real external-system** integration validation via Compose;
   reconcile everything against the fidelity ledger so **nothing is left behind**; **write each gap
   into the repo plan as you find it** (tagged UI/non-UI, top-down/bottom-up, with sequencing +
   continuity notes); and emit the structured **A–G report**. Unresolved gaps block completion.
2. **Review** — `requesting-code-review` (and `postgresql-code-review` for the DB tier), then address
   feedback via `receiving-code-review`.
3. **Document** (optional) — a migration summary with `documentation-writer`.
4. **Integrate** — hand off to `finishing-a-development-branch` for merge/PR/cleanup.
5. **Capture end-of-migration `lessons-learned`** — the reusable patterns, pitfalls, and gotchas
   this migration surfaced — so the next service migrates faster.
