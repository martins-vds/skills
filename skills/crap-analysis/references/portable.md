# Classical CRAP without a language-specific analyzer

Use this procedure for any language with reliable control-flow and coverage data. For example, pair a Java method complexity report with matching JaCoCo method line counters. Do not assume that a tool's count of statements, branches or cognitive complexity is cyclomatic complexity.

1. Inventory functions with a language-aware parser or compiler. Identify each by revision/build, module, normalized source path, qualified signature and source span. Distinguish overloads, generated wrappers, closures and conditional builds. Check source maps when working with generated code.
2. Obtain cyclomatic complexity `CC` per function using a documented language-aware analyzer. Without one, construct the function's control-flow graph with a single entry and a common exit. For one connected graph, count edges `E` and nodes `N`: `CC = E - N + 2`. Equivalently, start at 1 and add `outdegree - 1` for each branching node. A three-way split adds two. Count short-circuit paths and exceptions consistently with the chosen graph convention. Do not count keywords with a regex.
3. Use a successful instrumented test run of that build. Prefer the project's specified coverage basis; otherwise document executable-line coverage as the diagnostic choice. Count distinct covered executable lines divided by distinct executable lines **in that function**. Combine suites by union of hits on identical units, not by averaging percentages or summing repeated hits. Never substitute the project's rate or a flag saying the function was called.
4. Join the two inventories one-to-one. Reject stale, ambiguous or unmatched records. Require integer `CC >= 1` and integer counts `0 <= covered <= total` with `total > 0`. A measured `0/5` is zero coverage; `0/0`, missing data and invalid counts are unknown. For a documented percentage divide by 100 once; do not guess units or clamp invalid inputs. Request raw counts if rounding could change a verdict.
5. Compute separately for every valid function. Here `^` means exponentiation, not programming-language XOR:

```text
c = covered / total                    (real division)
CRAP = CC^2 * (1 - c)^3 + CC
```

For exact comparisons with integer counts, use a rational score:
`(CC * total^3 + CC^2 * (total - covered)^3) / total^3`.
Compare before rounding. At a hard maximum `T`, only scores greater than `T` fail; for an inclusive alert `>= T`, equality alerts. Report the metric and convention; native tools can use different coverage definitions.

Example: a graph with 12 edges and 9 nodes gives `CC = 5`. With 6 of 10 executable lines hit, `25 * 0.4^3 + 5 = 6.6`. At full coverage the score is 5; with no hits it is 30. A result outside `[CC, CC^2 + CC]` indicates an input or calculation error.

Keep nested function bodies separate from their enclosing function. If two executable bodies share a line and the report cannot distinguish them, obtain finer-grained coverage rather than crediting both. If suites provide only totals, request raw hit sets or a native merged report: overlap cannot be inferred from percentages.
