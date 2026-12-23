# Retain the failing schedule

Expose an unambiguous public static `Task` or `void` scenario with the Coyote `Test` attribute for [CLI exploration and replay](https://microsoft.github.io/coyote/get-started/using-coyote/). Verify flags with the pinned CLI. Example:

```bash
export COYOTE_CLI_TELEMETRY_OPTOUT=1
coyote test "$assembly" --method "$scenario" --iterations "$iterations" --seed "$seed" --max-steps "$steps" --fail-on-max-steps --outdir "$output"
coyote replay "$assembly" "$trace" --method "$scenario"
```

Match engine control settings and initialization. Use the pinned engine's report API (for example `TryEmitReports`) to retain the readable report and replayable trace locally with the exact rewritten build, configuration and tool versions. A seed alone is insufficient. Check the same invariant fails, not merely a nonzero exit. A deliberate negative control should reproduce its expected assertion. Never treat arbitrary failures as successful controls.

For watchdog failures separate host contention, slow fixture startup and unsupported operations from modeled deadlocks. Replay before classification; do not turn off deadlock checks or accept non-reproducible fallback as a pass.
