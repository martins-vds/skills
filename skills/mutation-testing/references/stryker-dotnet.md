# Stryker.NET

Inspect the local tool manifest, project references and [configuration](https://stryker-mutator.io/docs/stryker-net/configuration/). Run per production owner with all relevant test projects. Example startup options from an owning project with a local tool:

```bash
dotnet stryker --test-project "$testProject" \
  --reporter dots --reporter progress --reporter html --reporter json --open-report:html
```

Preserve configured test projects rather than overriding a multi-project selection with this example. Capture dots for headless progress. In versions with live HTML, the viewer consumes mutant-tested server-sent events; the disk payload may remain pending. Observe the owned local stream or dots during execution, then reconcile final JSON. Do not enable dashboard or all reporters for local-only work. See [reporters](https://stryker-mutator.io/docs/stryker-net/reporters/).

`--concurrency` controls independent sessions, not xUnit collection behavior. Stryker.NET 5 VSTest run settings can serialize tests inside each session. Keep fixture ordering and isolation. Account for repeated testhost, JIT, host and database startup; static mutants may require broad selections.

Changed-code `File.cs{start..end}` selectors use zero-based UTF-16 character indices from the parser's half-open spans, not lines, UTF-8 bytes or report coordinates. Verify the installed filter's containment semantics.

Stryker.NET replaces assemblies in test outputs. Concurrent runs sharing `bin`/`obj` have deleted build outputs from under ordinary test runs. After an interruption, prove that the copied production DLL in each test output is clean before using `--no-build`; if unsure, rebuild the test project.

Compare concurrency 1 and 2 before scaling. For SQL workloads use disposable, run-owned databases with verified schema and reset semantics. Bound admission by actual database and memory capacity. Overlapping owner runs need separate builds, intermediates, test outputs, reports and database leases. If ownership is uncertain, run serially. Never clean an active lease.
