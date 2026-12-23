---
description: "Report actionable, evidence-backed findings when asked to review changes."
applyTo: "**,.github/**"
---

# Code review

During a review, inspect the requested changes in context. Keep a read-only review separate from implementation.

- Identify the affected callers, stored data, public behavior and compatibility promises. Distinguish introduced regressions from unrelated pre-existing problems.
- Trace significant paths through success, failure and cancellation. Check authorization, data isolation, cleanup and retry behavior where relevant. For a migration, check how old and new versions coexist.
- Ask which incorrect behavior each changed test would detect. Flag missing coverage with a specific scenario and expected outcome, not a generic request for more tests.
- Lead with findings ordered by impact. For each, cite a precise location, triggering conditions, observed or predicted consequence and the smallest useful correction. Label assumptions and separate optional suggestions from defects.
- If there are no actionable findings, say so. State the scope inspected and any verification gaps; do not imply that unexecuted checks passed.

Optional skill: `test-review` for a dedicated read-only review of test quality.
