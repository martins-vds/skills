# Validation Metrics & Gates

Operationalizes the article's three evaluation dimensions (§3.4, §6.1) as **gates** every
increment must pass before it is marked complete. An increment that fails a gate is fixed or
paused — never waved through.

Never claim a gate passed without running its command in the current step. Use the
`verification-before-completion` skill — evidence before assertions, always.

---

## Gate 1 — Syntactic correctness

**Definition (article):** output parses without `SyntaxError`. Extended here to "loads and
system-checks cleanly under Django."

```bash
# Pure-Python parse check (article used ast.parse)
python -m py_compile path/to/module.py

# Django app loads and configuration is valid
python manage.py check

# Models and migrations are consistent
python manage.py makemigrations --check --dry-run
```

Pass = no `SyntaxError`, no system-check errors, no un-generated migrations.

---

## Gate 2 — Semantic equivalence (the core gate)

**Definition (article):** the migrated code produces identical outputs to the Java original
across the same inputs (normal, edge: empty/zero/null, boundary). This is the **golden-master**
method, extended from the article's 5-input comparison to whole units.

Procedure per increment:

1. **Capture Java golden behavior — BEFORE migrating the unit.**
   - Where JUnit tests exist, run them and record inputs → outputs.
   - Where they don't, write characterization tests with the `java-junit` skill to pin current
     behavior. Cover normal, edge (empty/zero/null), and boundary cases.
2. **Generate mirrored Django tests** (article §9 — automated unit-test generation).
   - For each Java case, write a pytest-django test asserting the same observable output. Use the
     `django-tdd` skill (red → green → refactor). The test is written and seen to fail *before*
     the Django implementation exists.
3. **Run and compare.**
   - All mirrored cases must match.
   - **Intentional** differences (e.g., Oracle integer-overflow, empty-string-as-NULL) must be
     documented via `creating-oracle-to-postgres-migration-bug-report` and explicitly accepted by
     the user — they are not silent passes.

```bash
pytest path/to/tests -q
# data-access increments also run against a real PostgreSQL per the integration-test plan
```

Watch the article §6.4 hotspots: integer overflow, thread-safe collections, checked-exception
flow, and (DB tier) empty-string/NULL, refcursors, timestamp/timezone, collation.

For the full coverage-driven, graph-informed, real-DB-integration testing workflow — measure first
with `pytest-coverage`, reuse/transcribe legacy tests, target uncovered paths, and seed real
databases — see [testing-and-coverage.md](testing-and-coverage.md).

---

## Gate 3 — Idiomatic quality

**Definition (article):** Pythonic/Django-idiomatic output, not transliterated Java.

```bash
ruff check path/to/module.py        # PEP 8 + common anti-patterns
black --check path/to/module.py     # formatting
```

Manual review — reject Java-isms:
- Leftover `get_x()` / `set_x()` instead of attribute access or `@property`.
- Manual index/iterator loops where a comprehension or generator fits.
- Verbose type casting; camelCase identifiers; `StringBuilder`-style concatenation.
- Raw SQL where the ORM is clear; logic in views that belongs in services/models.

Run the `django-verification` skill for the full lint → test → security loop, and
`postgresql-code-review` for any SQL/ORM-heavy increment.

---

## Gate 4 — Structural equivalence (post-migration completeness)

**Definition:** the migrated system reproduces every component, relationship, and dependency of the
original — nothing silently dropped. Where Gate 2 proves *sampled behavior* and coverage proves
*lines exercised*, Gate 4 proves **completeness**, and it is the one check that can.

Generate a knowledge graph of the migrated system (`/understand <OUTPUT_DIR>`) and **compare it
against the original graph** (Phase 1). Map deltas through the translation rules so legitimate
renames/transforms (PascalCase→snake_case, DAO→Manager, package→app) are not false gaps, then
surface the real ones: missing components, structural inconsistencies, broken relationships, missing
dependencies. **Where the source has a UI, screens/pages are nodes and navigation/user flows are
edges** — confirm all screens exist, all flows are preserved, and all UI↔backend interactions are
intact (validated end-to-end with `agent-browser`). Full procedure: [graph-comparison.md](graph-comparison.md).

```bash
/understand <OUTPUT_DIR>          # build the migrated-system graph (from outside OUTPUT_DIR)
# then run the source-vs-target crosswalk + gap classification per graph-comparison.md
```

Pass = every source component accounted for (preserved / legitimately transformed / fixed), **no**
unresolved missing component / relationship / dependency, **every fidelity-ledger capability marked
migrated/deferred/replaced (deferrals & replacements justified and user-approved)**, and every
intentional divergence documented. A failing comparison **blocks "migration complete."** Primarily
run in Phase 7; for large systems, compare per bounded context as each finishes so gaps surface early.

At end of migration, Gate 4 is run as part of the **final verification pass** — a bidirectional
(top-down UI + bottom-up non-UI) high-fidelity audit over freshly-refreshed Java *and* Python graphs,
emitting a structured A–G report. See [final-verification.md](final-verification.md).

---

## Per-increment gate function

```
1. Syntactic gate passes?     (py_compile + manage.py check + makemigrations --check)
2. Semantic gate passes?      (Java golden outputs == Django outputs, incl. edge/boundary)
3. Idiomatic gate passes?     (ruff + black + Django/PostgreSQL review)
4. Migrations apply cleanly?  (migrate on a scratch DB)
5. Full suite still green?    (no regression in previously-migrated increments)

=> all yes  : commit the increment (small, reversible commit)
   any no   : fix it; if it resists a second attempt, PAUSE and self-monitor
```

## Project-level acceptance (end of migration)

Track the article's three percentages across all migrated units as a scoreboard, plus:
- All Django migrations apply from an empty PostgreSQL database.
- Full pytest-django suite green; **coverage measured with `pytest-coverage` and maximized** on
  migrated modules, with persistence paths exercised by **real-DB integration tests** (see
  [testing-and-coverage.md](testing-and-coverage.md)).
- **Gate 4 structural equivalence passes** — the migrated-system graph compared against the original
  shows no unresolved missing component, broken relationship, or dropped dependency (see
  [graph-comparison.md](graph-comparison.md)); the traceable mapping report is the completeness
  evidence.
- `django-verification` security phase clean.
- Every accepted semantic or structural difference has a logged, user-approved bug report.
