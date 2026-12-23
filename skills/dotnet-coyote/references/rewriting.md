# Isolate instrumentation

Check [installation](https://microsoft.github.io/coyote/get-started/install/) and [rewriting](https://microsoft.github.io/coyote/concepts/binary-rewriting/). Match the rewriting host to the target .NET major version. Inspect actual package contents: for example the published 1.7.11 CLI lacks a .NET 10 host. Do not roll an older host forward. If no compatible release exists, use an approved [source build](https://microsoft.github.io/coyote/get-started/build-source/) pinned by revision and verified checksum, with matching test packages and CLI in a private feed. Keep dependencies test-only.

Use an existing wrapper first. Otherwise build into fresh private intermediates and outputs. Keep the runtime config, dependencies and symbols together. Example rewrite configuration, substituting the actual absolute private path and explicit first-party names:

```json
{"AssembliesPath":"/private/run/bin","Assemblies":["Scenarios.dll","Worker.dll"]}
```

Set `COYOTE_CLI_TELEMETRY_OPTOUT=1`, disable engine telemetry, and run `coyote rewrite` with the configuration path. Without an output path this can rewrite in place. Never target ordinary builds, publish outputs, mutation sandboxes or third-party libraries. Fail immediately if rewriting fails. Verify rewriting of each intended assembly using the installed runtime's rewrite checks. Run xUnit against those exact outputs without rebuilding or restoring. Recheck detection and replay on upgrades.
