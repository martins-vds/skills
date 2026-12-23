---
name: migrating-java-to-django
description: "Master orchestrator for migrating Java applications to Python on the Django framework, with an Oracle→PostgreSQL database tier. Use this skill whenever the user wants to migrate, port, convert, rewrite, or modernize a Java/Spring/JEE codebase to Python/Django — even if they only say \"move this Java app to Python\", \"port our backend to Django\", \"get this Spring/Oracle app onto Django + PostgreSQL\", or \"modernize this legacy Java service\". Drives the whole job: deep codebase understanding, dependency-graph-aware planning, a strict user-approval gate, and small incremental build-test-validate increments. Prefer this skill over ad-hoc translation for any multi-file Java→Django migration. Do NOT use it for a database-only Oracle→PostgreSQL move with no Java/Django rewrite — route those to the oracle-to-postgres skills directly."
---

# Migrating Java Applications to Python / Django

## What this is

A master **orchestrator**. It does not transliterate files in isolation — it conducts a
disciplined, repeatable migration built on the methodology in
[references/methodology.md](references/methodology.md) (derived from the article *"Java-to-Python
Code Migration Using an AI-Powered Method"*) and on the sub-skills already installed in this
repository.

**Announce at start:** "I'm using the migrating-java-to-django skill to orchestrate this
migration."

## Operating principles

1. **Orchestrate, never reimplement.** Every capability below already exists as a skill. Invoke
   it. If you catch yourself hand-writing something a skill covers (planning, DB translation,
   verification), stop and invoke the skill.
2. **Understand before planning. Plan before touching code. Get approval before migrating.** The
   gates in Phases 1→2→3 are non-negotiable.
3. **Increments, not a big bang.** Migrate the smallest dependency-ordered slice that builds and
   tests green, then commit. Keep a working system at every step.
4. **Evidence over optimism.** A gate is "passed" only after its command runs in the current step.
5. **Reversible by default.** Work in an isolated branch/worktree; small commits; no destructive
   changes without validation and user consent. The original source (`SOURCE_DIR`, e.g. `old/`) is
   **read-only**; all new code lands in `OUTPUT_DIR` (e.g. `new/`).
6. **The knowledge graph is mandatory, graph-first, and your source of truth.** Before any planning
   or code, generate a complete knowledge graph of the source with the `understand-anything` plugin
   (`/understand <SOURCE_DIR>`) — **always**, regardless of codebase size, perceived complexity, or
   how complete the existing documentation looks. Thereafter the graph is your **primary interface**
   to the codebase: **query it first and as much as possible** (`/understand-explain`,
   `/understand-chat`) for code exploration, dependency analysis, call tracing, and locating
   components, and **base every decision on graph-derived relationships** — never code from
   assumptions, and never ignore the graph once it exists. **Trust the graph by default, but verify
   it** — it is authoritative, not infallible: cross-check it against the source when behavior is
   unexpected or an execution path has an unexplained gap, and when you find it wrong or incomplete,
   **correct the graph** (re-run/reconstruct `/understand`) and re-run any analysis built on the
   stale view (a discrepancy is critical — see Self-monitoring). **Read source files only when the graph
   genuinely cannot answer** (missing/incomplete data, or a critical detail to verify) — never out of
   habit or convenience (see the file-read gate in the guardrails). When the migration needs a
   technology you lack a skill for, locate one with `find-skills` or research-and-bundle it with
   `self-learning` (`/learn`) before proceeding.
7. **Learn from your own mistakes — a migration is long and repetitive.** Recall prior lessons with
   `lessons-learned` before planning and before each increment, and capture a new lesson whenever a
   gate catches a recurring issue, a transform needs a second attempt, the user corrects you, or a
   database behavioral diff bites. The same mistake recurring across increments means you skipped
   the memory loop.
8. **Follow the requested approach exactly — never assume cost, scale, or feasibility.** Do not
   decide an operation is "too heavy," "too expensive," "too large," or "impractical," and do not
   infer limits the user never stated. Never silently swap the requested method for a cheaper one,
   downsample inputs, skip files, batch, or approximate to "save time." If a **real, known** limit
   blocks the request (a tool/file cap, a context window, an API quota), **stop and surface it**,
   then ask how to proceed — *"there's a limit of N here; you asked for M; how would you like to
   proceed?"* Correctness and explicit user intent outrank inferred efficiency, every time. (This is
   why the graph in principle 6 runs regardless of size: "it's big" is never your call to optimize
   away.)
9. **High fidelity — account for every capability; lose nothing silently.** The migration is
   high-fidelity: **every** capability of the original — business logic, side effects, data
   transformations, error handling, integration behavior, config-driven branches, edge cases,
   "minor" features, and — where the source has a user-facing UI — the **UI/UX itself** (screens/pages,
   navigation & user flows, forms/inputs, state transitions: loading/error/success, data bindings,
   conditional/user-specific rendering, UI-driven workflows) — must be identified, understood,
   mapped, and either migrated or **explicitly documented as deferred/replaced, with justification**.
   **UI is functional, not cosmetic:** never skip a screen because the backend exists, merge/simplify
   flows without documented justification, or assume the UI can be "recreated later." Enumerate
   capabilities from the graph (structural) *and* from the behavioral hotspots/tests the graph can't
   represent (implicit), and track each in a **fidelity ledger** (source → target → status →
   evidence). Functional equivalence is *validated, not assumed*; "it's only a minor feature/edge
   case/screen" is never a reason to drop it.
10. **Externalize the plan — no hidden state.** Keep an explicit, continuously-updated plan (the
    Phase-2 `writing-plans` checkbox doc + the fidelity ledger + TodoWrite) that always shows all
    tasks, their order, dependencies, and current progress. **The instant** you discover a new task,
    reorder work (do B before A), defer something, or refactor the approach, **write it down** —
    before continuing. Never hold decisions or "I'll do this later" intentions only in your head:
    every deferral records the task, the reason, and when/how it'll be addressed. The plan must be
    self-contained enough that **another agent could pick it up cold** and know what's done, what
    remains, and why — reasoning externalized, execution traceable, work transferable.

> Skill names below are the canonical identifiers (the skill directory names). Some platforms
> namespace the superpowers-family skills as `superpowers:<name>` — either form refers to the
> same skill.

## Orchestration map

The conductor's score — capability → skill, by phase. Invoke explicitly; do not inline these.

| Phase | Capability | Skill(s) |
|-------|-----------|----------|
| 0 | Read the source article / any PDF spec | `pdf` |
| 1 | Knowledge base + structural/dependency graph of the source | `understand-anything` — `/understand <SOURCE_DIR>` |
| 1 | Business domains, flows & bounded contexts | `understand-anything` — `/understand-domain` |
| 1 | Onboarding artifact / query the graph | `understand-anything` — `/understand-onboard`, `/understand-chat` |
| 1 | Architecture & stack blueprint (narrative) | `architecture-blueprint-generator` |
| 1 | Target architecture patterns (clean/hexagonal/DDD/layered) | `architecture-patterns` |
| 1 | Read/understand Java structure & docs | `java-docs` |
| 2 | Explore intent, shape the target design | `brainstorming` |
| 2 | Write the bite-sized migration plan | `writing-plans` |
| 3 | **User approval gate** | this skill + `brainstorming` HARD-GATE |
| 4 | Isolated workspace | `using-git-worktrees` |
| 4 | Execute plan incrementally | `subagent-driven-development` (preferred) or `executing-plans` |
| 4 | Test-first per increment | `test-driven-development`, `django-tdd` |
| 4 | Django project layout, ORM, DRF | `django-patterns` |
| 4 | Auth / CSRF / permissions mapping | `django-security` |
| 4 | Scheduled jobs / async | `django-celery` |
| 4 | Resolve a unit's deps before transforming | `understand-anything` — `/understand-explain`, `/understand-chat` |
| 4 | Bootstrap runtime env / container best practices & image design | `docker-expert` |
| 4 | Optimized Dockerfiles (build/runtime split) | `multi-stage-dockerfile` |
| 4 | Multi-service orchestration (app + DB + cache + workers) | `docker-compose-orchestration` |
| 5 | DB migration risk + validation | `reviewing-oracle-to-postgres-migration` |
| 5 | PL/SQL → PL/pgSQL procedures | `migrating-oracle-to-postgres-stored-procedures` |
| 5 | Integration-test plan for data access | `planning-oracle-to-postgres-migration-integration-testing` |
| 5 | Defect reports for behavioral diffs | `creating-oracle-to-postgres-migration-bug-report` |
| 5 | Query review & tuning | `postgresql-code-review`, `postgresql-optimization` |
| 6 | Capture Java golden behavior | `java-junit` |
| 6 | Coverage measurement + gap-driven test loop | `pytest-coverage` |
| 6 | Full lint→test→security loop | `django-verification` |
| 6 | Diagnose failures methodically | `systematic-debugging`, `diagnose` |
| 6 | Prove claims before stating them | `verification-before-completion` |
| 6 | Performance hotspots | `python-performance-optimization` |
| 6 | Change-impact / ripple analysis | `understand-anything` — `/understand-diff` |
| 6 | End-to-end UI / user-flow tests (screens, flows, rendering, integration paths) | `agent-browser` |
| 6 | Integration-test plan for data access & external systems | `planning-oracle-to-postgres-migration-integration-testing` |
| 7 | Graph of the migrated system (post-migration) | `understand-anything` — `/understand <OUTPUT_DIR>` |
| 7 | Final high-fidelity verification pass (top-down + bottom-up, A–G report) | this skill — [references/final-verification.md](references/final-verification.md) |
| 7 | Structural-equivalence: compare source vs. migrated graph | this skill — [references/graph-comparison.md](references/graph-comparison.md) |
| 7 | Code review (give/receive) | `requesting-code-review`, `receiving-code-review` |
| 7 | Integrate the branch | `finishing-a-development-branch` |
| 7 | Migration docs | `documentation-writer` |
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
  p5 [label="Phase 5: DB migration\n(Oracle -> PostgreSQL)" shape=box];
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

Ask for and record **`SOURCE_DIR`** (read-only original, e.g. `old/`) and **`OUTPUT_DIR`** (new
Django code, e.g. `new/`); **don't proceed until both are known**. Read the three contract
references — [methodology](references/methodology.md), [translation-rules](references/translation-rules.md),
[validation-metrics](references/validation-metrics.md) — **and the full phase procedures in
[references/workflow.md](references/workflow.md)**; extract any PDF spec with `pdf`; then recall
relevant `lessons-learned` cards. *(Full steps: workflow.md → Phase 0.)*

### Phase 1 — Deep codebase understanding (MANDATORY FIRST STEP)

Do **not** plan or migrate until this is complete. Spine: **(1)** survey build & persistence —
incl. **MyBatis/iBatis** mappers (highest-risk Oracle SQL); **(2)** read docs but **filter them** —
use understanding docs, **ignore migration/porting/conversion docs**, and never let docs replace or
outrank code; **(3) generate the knowledge graph with `/understand <SOURCE_DIR>` — always,
regardless of size, complexity, or doc completeness** (run from outside `SOURCE_DIR`; comprehensive,
code-derived, internally consistent; re-run if partial); **(4)** add a narrative blueprint
(`architecture-blueprint-generator`); **(5)** map the target (`architecture-patterns`,
`django-patterns`) and derive the **leaf-first** order; **(6)** enumerate **every capability** —
structural (from the graph), implicit/behavioral (side effects, error handling, config-driven
branches, edge cases), *and* **UI** (every screen/page, user flow, and entry point where the source
has a UI) — seeding the **fidelity ledger** (principle 9) that tracks each to
migrated/deferred/replaced. **Graph-first from here on** (see guardrails).
*(Full steps: workflow.md → Phase 1.)*

### Phase 2 — Generate the migration plan (REQUIRED)

Don't improvise a plan. `brainstorming` (2–3 target designs; get the user's choice) → `writing-plans`
(saved under `docs/superpowers/plans/`). The plan **must** include: leaf-first decomposition, small
buildable increments, per-unit Java→Django mapping ([translation-rules](references/translation-rules.md)
Part B), the Oracle→PostgreSQL strategy, the coverage-driven testing approach, and a **risk register**
(§6.4 hotspots). *(Full steps: workflow.md → Phase 2.)*

### Phase 3 — User approval gate (STRICT)

Present the plan and **stop**. Do not migrate, scaffold, or modify code until the user explicitly
approves. This inherits the `brainstorming` HARD-GATE. If the user requests changes, return to
Phase 2. Record the approved plan as the baseline for self-monitoring.

### Phase 4 — Incremental migration (NO BIG BANG)

Isolated worktree (`using-git-worktrees`); **all new code → `OUTPUT_DIR`; `SOURCE_DIR` read-only**.
**Bootstrapping, every new service/dependency, and runtime setup go through `docker-expert` +
`multi-stage-dockerfile` + `docker-compose-orchestration` — the authoritative mechanism, never
improvised.** Execute with `subagent-driven-development` (preferred) or `executing-plans`. Per
increment: **resolve deps from the graph** (`/understand-explain`; files only as a gated last
resort) → **capture golden behavior** (`java-junit`) → **failing Django tests first** (`django-tdd`)
→ **transform** into `OUTPUT_DIR` ([translation-rules](references/translation-rules.md);
`django-patterns`/`django-security`/`django-celery`) → **run the 3 gates**
([validation-metrics](references/validation-metrics.md)) → small reversible commit → **capture a
`lessons-learned`** card on any surprise. *(Full steps + increment diagram: workflow.md → Phase 4.)*

### Phase 5 — Database migration (Oracle → PostgreSQL)

Delegated, never hand-rolled; interleave with Phase-4 data-access increments:
`reviewing-oracle-to-postgres-migration` (risk up front) → `migrating-oracle-to-postgres-stored-procedures`
(PL/SQL→PL/pgSQL) → `planning-oracle-to-postgres-migration-integration-testing`; model the schema
([translation-rules](references/translation-rules.md) Part C / `inspectdb`); validate data & the
§6.4 hotspots (empty-string/NULL, collation, coercion), logging diffs via
`creating-oracle-to-postgres-migration-bug-report` and reviewing with `postgresql-code-review` /
`postgresql-optimization`. *(Full steps: workflow.md → Phase 5.)*

### Phase 6 — Continuous testing & validation (coverage-driven, graph-informed)

**Measure-first and evidence-based — never test on guesswork.** Spine: **measure coverage first**
with `pytest-coverage` (`cov_annotate/`; `!` = uncovered) → **graph-map** each gap → **learn from +
transcribe legacy tests** (preserve intent) → **targeted tests** per uncovered path → **real-DB
integration via Docker Compose — no mocks — + seed updates** → **re-measure** until maximized.
Coverage spans **unit, integration, and external-system** tests: every external system the source
uses (ERP, APIs, brokers, services — identified via the graph + code) is integration-tested against
the **real** service Compose provides (data flows, request/response, error scenarios, state sync),
never mocked when real is available, never ignored. Also:
`django-verification`, blast-radius via `/understand-diff`, diagnose with
`systematic-debugging`/`diagnose`, and gate claims with `verification-before-completion`. **Where the
source has a UI, also validate end-to-end user flows with `agent-browser`** — screens render, flows
execute fully, data appears correctly, errors are handled, and UI-triggered integration paths
(backend + external systems like ERP) are exercised. *(Full
procedure: [references/testing-and-coverage.md](references/testing-and-coverage.md); phase steps:
workflow.md → Phase 6.)*

### Phase 7 — Finish & integrate

All increments migrated and Gates 1–3 green. **First, run the final high-fidelity verification pass
(MANDATORY) — [references/final-verification.md](references/final-verification.md):** refresh **both**
KB graphs (`/understand <SOURCE_DIR>` *and* `/understand <OUTPUT_DIR>`, even if they exist), then
verify the whole system from **two directions** — **top-down** from every screen/route/workflow (UI
fidelity + the no-UI behavior screens trigger) and **bottom-up** from every non-UI capability (jobs,
batch, integrations, ERP flows, handlers, APIs, services, security/recovery paths). Compare the Java
and Python graphs (Gate 4, [graph-comparison.md](references/graph-comparison.md)) for missing
screens/routes/services/jobs/integrations/dependencies, broken flows, and orphaned functionality;
apply **trust-but-verify** (confirm suspected graph gaps in code); validate real external
integrations via Compose; and **write every gap into the repo plan as you find it** (UI vs non-UI,
top-down vs bottom-up). Run it **objectively, from first principles** — ignore migration-*progress*
artifacts (completed/deferred lists, status reports, prior reviews, even the ledger's own status
labels) and re-prove every capability from code + graphs; a "done"/"deferred" label is a claim to
verify, never evidence. Emit the structured **A–G report**. Unresolved gaps block completion — nothing
is left behind. Then: `requesting-code-review` (+ `postgresql-code-review` for the DB tier) → address
feedback via `receiving-code-review` → optional `documentation-writer` summary →
`finishing-a-development-branch` for merge/PR/cleanup.
**Capture end-of-migration `lessons-learned`** so the next service migrates faster. *(Full steps:
workflow.md → Phase 7.)*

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
- **Repeated test failures** (same increment failing after a second honest attempt) → stop, do
  **not** continue blindly. Surface the failure with evidence and request guidance.
- **Accumulating inconsistencies** (golden mismatches, drift from the rules) → stop and resolve
  before proceeding.
- **A graph discrepancy is a critical signal, not noise.** If the code contradicts the graph,
  behavior is unexpected, or an execution path has an unexplained gap → validate via code
  inspection, **fix the graph** (re-run/reconstruct `/understand`), and re-run the analyses that
  relied on it before continuing. Never proceed on a graph you have evidence is wrong.
- **A real limit is a question, not a workaround.** If a tool/file/quota/context limit actually
  blocks the requested operation, STOP and surface it with the specifics — *"there's a limit of N;
  you asked for M; how do you want to proceed?"* — and wait for direction. Never silently scope
  down, sample, skip, or batch around it, and never infer a limit you haven't actually hit.
- **Every stop is a lesson.** When a deviation or repeated failure forces a pause, capture what
  went wrong and the prevention rule with `lessons-learned` before moving on — so the failure
  becomes reusable knowledge, not a cost you pay again next increment.

## Execution constraints / guardrails

The **Operating Principles** above are binding throughout. These add the operational specifics they
reference (everything else — graph-first, no-assumptions, containerization, coverage/integration,
graph comparison, high fidelity, UI, externalized plan — lives in those principles and the phase
summaries, and is not repeated here):

- **File-read gate (graph-first).** The graph is the primary interface; raw files are a *secondary*
  source for deep inspection or gap-filling. **Before reading any source file:** (1) try to answer
  from the graph (`/understand-explain`, `/understand-chat`); (2) re-query from a different angle if
  the first answer is thin; (3) confirm the detail genuinely isn't derivable. Only then read — the
  minimum needed — and note why. Convenience, habit, or "raw code is easier" don't qualify. (A
  likely-wrong graph *is* a case the graph can't answer, so a verification read is justified — then
  fix the graph per principle 6.)
- **Safety & reversibility.** `SOURCE_DIR` is read-only — never modify the original: read it freely,
  but write only to `OUTPUT_DIR`/workspace (incl. graph artifacts), and don't refactor the Java to
  ease porting. No destructive change without validation; hard-to-reverse actions (dropping
  tables/schemas, force-push, deleting source) need explicit user consent. No `--no-verify`, no
  skipping gates to "save time"; prefer reversible, incremental edits over large rewrites.
- **Behavioral source of truth is the Java original** (and, for the DB tier, Oracle). Intentional
  divergences are documented and user-approved, never silent.

## Stop conditions (red flags)

| Thought | Reality |
|---------|---------|
| "I'll just translate the files quickly" | Phase 1 understanding comes first. Always. |
| "I don't need approval for this part" | Phase 3 is strict. No migration without approval. |
| "Migrate everything, then test" | Big-bang is forbidden. Increment + gate + commit. |
| "I'll write the DB migration myself" | Delegate to the Oracle→PostgreSQL skills. |
| "The test is flaky, move on" | Repeated failure = stop + surface to user. |
| "No skill for this, I'll wing it" | `find-skills`; if none exists, `self-learning` (`/learn`) researches and bundles one. |
| "I hit this exact error last increment" | You skipped the memory loop — recall/capture with `lessons-learned`. |
| "I'll map the deps in my head / assume how this behaves" | Query the graph (`/understand-explain` / `-chat`); never code from assumptions. |
| "It's easier to just open the file / read the code directly" | Graph is the primary interface; read files only via the file-read gate, then the minimum. |
| "The graph doesn't show it" / "the code contradicts the graph" | Trust but verify: inspect the code, correct the graph, re-run affected analyses. |
| "The docs/README are thorough — I'll skip the graph" | Docs never outrank code or excuse skipping; build and verify against the graph, any size/complexity. |
| "There's a porting/migration guide in the repo — I'll follow it" | Ignore migration/transformation docs; generating those is this skill's job. |
| "It's huge/expensive — I'll sample, subset, or skip some" | No assumed limits, no downsampling. Do as asked; if a real limit blocks you, stop and ask. |
| "I'll batch/approximate/start small to save time" | No silent scope or method change; correctness over optimization; get approval first. |
| "I'll tweak the Java a little to ease porting" | `SOURCE_DIR` is read-only. Change `OUTPUT_DIR`, never the original. |
| "I'll just write a quick Dockerfile / compose by hand" | Bootstrapping & every new service/dep go through the Docker skills, never hand-rolled. |
| "I wrote some tests, coverage is probably fine" | Measure first with `pytest-coverage`; uncovered `!` lines drive the tests. |
| "I'll mock the DB / stub the ERP; unit tests are enough" | Integration-test the real services Compose provides (DB + external) — data, errors, state sync; no mocks when real. |
| "All increments migrated / tests pass — we're done" | Not until Gate 4: compare the migrated graph vs the original; sampled tests can't prove completeness. |
| "Validated the screens, so the final pass is covered" | Final pass is bidirectional: top-down (UI) **and** bottom-up (non-UI jobs/integrations) are both mandatory. |
| "The plan says this was done/deferred" | Final pass is objective: progress labels are claims to re-prove from code + graphs, not evidence. |
| "Already reviewed earlier, no need to recheck" | Re-validate from first principles; no prior status is trusted in the final pass. |
| "It's a minor feature / edge case — I'll skip it" | High fidelity: every capability is migrated or documented deferred/replaced in the ledger. |
| "The structural graph matches, so fidelity's fine" | Graph proves structure; the ledger + golden tests prove behavior. |
| "The backend's done — UI is cosmetic / comes later" | UI is first-class: inventory every screen & flow, validate with `agent-browser`; a missing screen is a missing capability. |
| "I'll merge/simplify these flows" | No silent flow changes — document, justify, get approval in the ledger. |
| "I'll circle back / update the plan later" | No hidden state: record the task/reorder (task + reason + when/how) in the plan now. |
