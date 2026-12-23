# Vitest and crap-typescript

Check the installed [analyzer](https://github.com/fabian-barney/crap-typescript) and runner help. Example for npm with a Vitest coverage script, from the package directory:

```bash
npm run coverage -- --coverage.reporter=json --coverage.reporter=text
```

Verify the complete required suite, including browser projects, ran successfully and produced a new, parseable Istanbul `coverage/coverage-final.json`. A JSON summary lacks the function maps. Keep durable reports outside the directory cleaned by coverage.

```bash
npx --no-install crap-typescript --threshold "$limit" --format json --output "$report" "$runtimeRoot"
```

Use explicit production roots so sandbox copies cannot enter discovery. For changed scope, check `--changed` against an independent inventory; if a monorepo prefix appears twice, supply workspace-relative files instead. Preserve reviewed exclusions only. Check the CLI version's exit mapping (commonly 0 success, 1 execution error, 2 threshold exceeded), not rounded text.

For `N/A`, inspect source maps, path casing, duplicate files and function locations. V8 may attribute nested expression-bodied callbacks ambiguously. Compare native maps to the source. Prefer clear named blocks when appropriate, then remeasure; do not assign coverage by proximity or fabricate a passing value.
