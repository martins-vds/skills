# Vitest and crap-typescript

Locate the owning workspace, Node engine, package manager, coverage provider and local analyzer. Ordinary coverage does not enforce CRAP without a plugin or separate step. Check both statement and branch coverage: an analyzer using the lower fraction can flag fully executed statements with untested branches.

Check the installed [analyzer](https://github.com/fabian-barney/crap-typescript) and runner help. Example for npm with a Vitest coverage script, from the package directory:

```bash
npm run coverage -- --coverage.reporter=json --coverage.reporter=text
```

Verify the complete required suite, including browser projects, ran successfully and produced a new, parseable Istanbul `coverage/coverage-final.json`. A JSON summary lacks the function maps. Set `report` to a fresh path inside the project root but outside the directory cleaned by coverage; 2.0.0 rejects external output paths.

Check the installed CLI's directory rules. In 2.0.0, `app` can omit `app/new.ts` because directory discovery looks for `src` trees. Use a directory only if verified against the intended inventory. Otherwise pass each eligible file explicitly. Prefer the repository's runtime manifest, including untracked additions and excluding reviewed scaffolding and sandbox copies. Example for a package whose only runtime files are the two listed:

```bash
files=(app/new.ts app/views/Menu.tsx)
if ((${#files[@]} == 0)); then
    echo 'No runtime files selected; refusing implicit discovery' >&2
    exit 1
fi
npx --no-install crap-typescript --threshold "$limit" --format json --output "$report" "${files[@]}"
```

For changed scope, check `--changed` against an independent inventory; if a monorepo prefix appears twice, supply workspace-relative files instead. Check the CLI version's exit mapping (commonly 0 success, 1 execution error, 2 threshold exceeded), not rounded text.

Inspect a fresh, unfiltered JSON report. Compare each expected function's source path and location, not just totals. If expected functions are missing, reject even a passing report and retry with explicit files using the same verified coverage. A nonempty report can still omit files or list only skipped methods. Distinguish a verified scope with no analyzable functions from failed discovery; neither establishes a passing score.

For `N/A`, inspect source maps, path casing, duplicate files and function locations. V8 may attribute nested expression-bodied callbacks ambiguously. Compare native maps to the source. Prefer clear named blocks when appropriate, then remeasure; do not assign coverage by proximity or fabricate a passing value.
