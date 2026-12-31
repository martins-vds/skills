---
description: "Write and maintain tests that detect observable regressions and produce trustworthy evidence."
applyTo: "**/test/**,**/tests/**,**/__tests__/**,**/*Tests.cs,**/*Test.cs,**/*Test.java,**/*Tests.java,**/*.test.*,**/*.spec.*,**/test_*.py,**/*_test.py"
---

# Testing

- Name the contract and the incorrect behavior the test must catch. For a fix, run the focused test before changing the implementation. A compilation error, missing dependency or broken fixture is not a reproduced defect.
- Derive expectations from requirements, worked examples or a known compatible artifact. For a boundary such as a discount starting at ten units, use independent totals for nine and ten. Do not compute both sides with the pricing helper.
- Test through a consumer: returned data, errors, persisted state, rendered behavior or required effects. A behavior-preserving refactor should not require new assertions.
- Use the real boundary when its semantics matter. Check rollback on a relational database and keyboard focus in a browser. When substituting a dependency, preserve relevant failure, timing, cancellation and state transitions.
- Keep cases independent. Isolate writable resources, control clocks and await observable milestones rather than sleeping. Include negative cases where incorrect success would matter.
- Check that the intended cases actually ran. For coverage or mutation claims, verify source and test selection, current inputs, complete reports and the project's thresholds. Missing results, zero applicable cases and interrupted runs do not establish a pass.

Optional skills: `behavior-focused-testing` for test design, `quality-run-preflight` for expensive runs, `crap-analysis` for function-level change risk and `mutation-testing` for survivor analysis.
