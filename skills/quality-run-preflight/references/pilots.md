# Pilot decisions

Separate build, instrumentation, baseline, discovery, startup, execution and cleanup. For each cost class record total population, completed outcomes and elapsed execution seconds. Estimate a fresh serial run as fixed costs plus the sum of each population divided by its measured rate. For example, 90 fast cases at 3/s and 10 slow cases at 0.1/s plus 20 seconds fixed cost give 150 seconds. Do not extrapolate from a class with zero completions. For overlapping workers use measured wall time for the whole pool, not summed CPU time.

Compare one and two workers on identical snapshots and cohorts before scaling. Compare individual outcomes, peak memory, database capacity, failures and elapsed time. Isolate ports, temporary files, caches, outputs and databases by run and worker. Never share mutable instrumentation targets. Record each option, decision, reason and evidence. A faster run with missing tests is invalid.

Pause safely at the budget, on stalled outcome counts, resource collisions or an unreachable gate. Record the phase and last real completion; CPU activity is not progress. Preserve owned resource IDs for cleanup, investigate logs and obtain approval for extensions. Do not kill unrelated processes, silently increase timeouts or restart unbounded work.
