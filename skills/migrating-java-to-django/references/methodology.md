# Migration Methodology (derived from the article)

Source: *"Java-to-Python Code Migration Using an AI-Powered Method"* (Rajeswari, Ramyasri,
Mohana — IJETED, 2026). The article defines an LLM-driven, prompt-engineered translation
pipeline that converts single Java files into idiomatic Python. This skill **generalizes that
methodology from single-file translation to whole-application Java→Django migration** and adds
the database tier the article leaves as future work.

Read this file once at the start of a migration so the workflow phases trace back to a concrete,
repeatable method.

## 1. The five-stage pipeline (article §5)

The article's pipeline is:

> Input Acquisition → Prompt Engineering → LLM Inference → Streaming Output → Output Generation

Generalized for application migration, each stage maps to a workflow phase:

| Article stage      | Application-migration meaning                                    | Phase       |
| ------------------ | ---------------------------------------------------------------- | ----------- |
| Input Acquisition  | Ingest the codebase, resolve cross-file dependencies             | Phase 1     |
| Prompt Engineering | Build the transformation contract (rules + target Django design) | Phase 2     |
| LLM Inference      | Transform one increment at a time                                | Phase 4     |
| Streaming Output   | Per-increment build + test feedback loop                         | Phase 4 & 6 |
| Output Generation  | Commit validated Django modules to a working tree                | Phase 4 & 7 |

The key change: the article runs the pipeline **once per file**; this skill runs it **once per
increment**, where an increment is a small, dependency-ordered slice of the application.

## 2. The two-component transformation contract (article §3.3)

The article's accuracy comes from a fixed system prompt + a dynamic user prompt. Preserve that
two-part structure for every transformation:

- **Fixed component — translation rules.** The deterministic Java→Python/Django mapping rules in
  [translation-rules.md](translation-rules.md). Apply them to every increment so output stays
  consistent and Pythonic regardless of who/what performs the transformation.
- **Dynamic component — context.** The specific Java unit being migrated **plus its resolved
  dependencies** (class hierarchy, callers, schema, config). The article fenced a single file;
  for multi-file projects you MUST resolve dependencies first (article §9, now in scope — see §5).

## 3. The evaluation triad (article §3.4, §6.1)

The article scores every conversion on three independent metrics. This skill turns them into
**gates** every increment must pass — see [validation-metrics.md](validation-metrics.md):

1. **Syntactic correctness** — output parses/loads (`ast.parse`, `manage.py check`).
2. **Semantic equivalence** — Java golden output == Django output across normal, edge, and
   boundary inputs.
3. **Idiomatic quality** — PEP 8 + Django conventions, no Java-isms.

Reported article results (proposed LLM system): 96.7% syntactic, 86.7% semantic, 80.0% idiomatic
— far above the j2py rule-based transpiler (72/58/41) and a generic GPT-3.5 prompt (88/74/63).
The lesson encoded here: **domain-specific rules + validation gates beat generic translation.**

## 4. Complexity-ordered sequencing (article §3.1)

The article's five complexity categories become the **migration order**. Migrate the simplest,
most-depended-upon units first so later, riskier units build on a verified foundation:

| Order | Article category            | Typical application units                 |
| ----- | --------------------------- | ----------------------------------------- |
| 1     | Basic I/O & control flow    | constants, helpers, utilities, formatters |
| 2     | Data-structure manipulation | value objects, DTOs, enums                |
| 3     | Object-oriented programs    | domain entities → Django models           |
| 4     | Generics & Stream API       | services, business logic, query layers    |
| 5     | Algorithms                  | complex services, batch/scheduled jobs    |

Leaf nodes of the dependency graph (Phase 1) usually fall in categories 1–3; migrate them before
the categories 4–5 units that depend on them.

## 5. Extensions beyond the article (article §9 future work — now in scope)

The article explicitly lists these as future work. This skill treats them as required:

- **Multi-file dependency graph analyzer** — resolve class hierarchies and cross-file references
  *before* transforming any unit (Phase 1). The `understand-anything` plugin (`/understand`)
  generates this graph at `.understand-anything/knowledge-graph.json` via a tree-sitter + LLM
  pipeline; query it with `/understand-explain` and `/understand-chat`. Without it, the dynamic
  context is incomplete and semantic equivalence drops. It is **mandatory and code-derived** —
  generated every time regardless of how complete the documentation looks — and is the **primary
  source of truth** for all subsequent reasoning and code generation. Drive analysis **graph-first**:
  query the graph before reading source files, which are a secondary, gap-filling source only.
- **Automated unit-test generation for semantic equivalence** — generate mirrored tests on the
  Django side for every captured Java behavior (Phase 6).
- **Oracle → PostgreSQL database migration** — outside the article's scope entirely; delegated to
  the dedicated `*-oracle-to-postgres-*` skills (Phase 5).
- **On-demand learning of unfamiliar technology** — when a unit relies on a framework or library
  you lack a skill for, research it and bundle it as a reusable skill with `self-learning`
  (`/learn`) before transforming, so the knowledge persists across later increments.
- **Project-memory loop** — recall prior lessons before each phase/increment and capture new ones
  from mistakes, corrections, and bug fixes via `lessons-learned`, so efficacy compounds across a
  long, multi-increment migration instead of repeating the same errors.
- **Two-graph structural-equivalence validation** — generate a knowledge graph of the *migrated*
  system (not just the original) and compare the two as a mandatory post-migration completeness
  check (Gate 4), surfacing missing components, broken relationships, and dropped dependencies that
  sampled tests and coverage cannot. See [graph-comparison.md](graph-comparison.md).
- **High-fidelity capability accounting** — enumerate every capability (structural *and* implicit:
  side effects, error handling, config-driven branches, edge cases, "minor" features; **and, where
  the source has a UI, every screen, user flow, form, and state transition**) into a **fidelity
  ledger** and track each to migrated/deferred/replaced (deferrals & replacements justified and
  user-approved). UI is first-class — screens are graph nodes, flows are edges, validated end-to-end
  with `agent-browser`. Nothing is dropped implicitly; functional equivalence (and the full user
  experience) is validated, not assumed.
- **Externalized, living plan** — all reasoning, sequencing, and newly discovered tasks live in a
  continuously-updated plan (Phase-2 doc + fidelity ledger + TodoWrite), not in hidden agent memory.
  Updated immediately on any discovery/reorder/deferral/refactor, it keeps execution traceable and
  transferable so another agent can continue the work cold.
- **Trust but verify the graph** — the graph is the authoritative, primary source of truth, but not
  infallible. Cross-check it against the source, watch for missing nodes/relationships, incomplete
  flows, and inconsistent mappings, and on any discrepancy validate via code, reconstruct the graph,
  and re-run affected analyses. The graph is always used, never blindly trusted; errors in it are
  actively corrected so system understanding stays accurate and complete.
- **Final bidirectional verification pass** — a mandatory end-of-migration audit that refreshes both
  KB graphs and verifies high fidelity **top-down** (from the UI: screens, routes, workflows) *and*
  **bottom-up** (non-UI: jobs, batch, integrations, handlers, services), compares the two graphs,
  validates real external integrations, writes every gap into the repo plan as found, and emits a
  structured A–G report. Run **objectively** — migration-progress artifacts (completed/deferred
  lists, status reports, even the ledger's labels) are ignored as evidence and every capability is
  re-proven from code + graphs. Nothing from the original is silently left behind. See
  [final-verification.md](final-verification.md).

## 6. Known non-equivalence hotspots (article §6.4)

The article's semantic failures (13.3%) clustered around constructs with no direct Python
equivalent. Flag these during planning and write explicit tests for them:

- Java integer-overflow / fixed-width arithmetic (Python ints are unbounded).
- Thread-safe collection semantics and concurrency primitives.
- Checked-exception control flow.
- (Database tier) Oracle empty-string-as-NULL, refcursors, type coercion, `DATE` precision,
  collation/sort order — handled by the Oracle→PostgreSQL review skill.
