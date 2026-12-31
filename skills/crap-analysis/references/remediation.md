# Choose the intervention

- **Incomplete evidence:** fix discovery, build identity, coverage mapping or collection before changing production code. Do not remove an unmeasured function from scope to make a gate green.
- **Complexity floor:** classical CRAP cannot fall below cyclomatic complexity. If complexity alone violates policy, isolate cohesive decisions behind meaningful interfaces. Preserve behavior with regression tests first. Avoid artificial wrappers, test-only APIs and moving branches into unmeasured code.
- **Coverage gap:** inspect missed decisions and error paths. Add independent observable examples at the public boundary, using `behavior-focused-testing` if available. Do not assert implementation details merely to raise a number.
- **Both:** protect important failure cases, simplify, then collect again. Reconcile split or renamed functions and compare like-for-like scopes. Do not raise a threshold, weaken assertions or silently change coverage metrics.
