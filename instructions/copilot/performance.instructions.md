---
description: "Measure performance changes and preserve correctness under realistic load."
applyTo: "**/*.cs,**/*.java,**/*.py,**/*.js,**/*.jsx,**/*.ts,**/*.tsx,**/*.sql"
---

# Performance

- Identify the slow operation and choose a relevant metric before optimizing: latency, query count, allocations, transferred bytes or render time. Compare the same workload and inputs before and after. Separate cold startup from steady state.
- Bound work by design. Page large results with stable ordering, select only required data and avoid a remote call per row. Inspect the actual query plan before adding indexes.
- Keep asynchronous I/O nonblocking. Limit parallelism to measured capacity, propagate cancellation and release resources on failure. Check contention and error rates alongside throughput.
- Cache only with a defined key, freshness policy and invalidation behavior. Include identity and permission scope when results vary by caller. Verify that failed refreshes cannot publish partial data.
- Profile rendering before memoizing. For long lists, compare pagination or virtualization against keyboard navigation and accessibility requirements.
- Report the measurement method, units, sample size and trade-offs. When a representative benchmark is unavailable, label the expected improvement as a hypothesis.
