# Validate discovery independently

Check [Vitest Browser Mode](https://vitest.dev/guide/browser/) and installed CLI help. Type-check browser fixtures and changed unit fixtures explicitly if production TypeScript excludes them. Transpilation alone is not a type check.

1. Derive canonical test files from project discovery. Use fresh run-owned caches for collection and normal execution separately. A successful warmed run does not prove cold collection works.
2. For versions supporting runtime expansion, use local `vitest list --staticParse=false --json=...` with the appropriate project and file selectors. Check status and parse each expected new JSON file before proceeding. Validate nonempty expected inventories and unique project/file/full-case identities, including parameterized rows.
3. If collect-only imports leak mocked URLs across files, collect each browser file in a fresh process with its own cache and output. Limit concurrency by measured capacity. Verify each result belongs to that file, then merge and compare exact membership, not totals.
4. Retain ordinary combined unit/browser execution and complete coverage. Compare execution identities and skipped cases to discovery, and runtime source paths to coverage. Separate collection is not a substitute for combined execution. Report mismatches rather than silently dropping a file or accepting stale evidence.
