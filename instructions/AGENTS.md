# Working in this repository

## Before editing

- Read the instructions for the affected directory. Check the README, manifests, lockfiles and CI for supported tools and commands rather than guessing from the language.
- Identify the requested outcome, the public contract it affects and how to verify it. Ask before making a consequential choice the existing requirements do not settle.
- Inspect the working tree. Preserve unrelated changes and follow the nearest working example. Treat generated artifacts as outputs: update their source and regenerate them with the project's tools.

## Making changes

- Make the smallest complete change. Update affected callers, documentation and examples together. Preserve compatibility unless the change explicitly requires a migration.
- Keep configuration outside application logic. Never put secrets, private records or real credentials in source, examples, logs or test fixtures.
- Validate inputs at trust boundaries. Enforce permissions where data is read or changed, not just where controls are displayed.
- Preserve meaningful errors and cancellation. Do not turn a failed operation into an empty result or apparent success.
- Prefer existing dependencies and conventions. Explain any new dependency or change to a public contract.

## Verifying and reporting

- For a behavior change, first demonstrate the missing behavior with a focused failing test. Confirm it fails for the intended reason, implement the change, then refactor with the test passing.
- Check observable outcomes against independent expectations. Avoid assertions tied to private structure, incidental call order or a copy of the implementation.
- Start with the narrowest relevant checks. Run the project's required formatting, type, build and quality checks before handoff. Do not lower thresholds, skip cases or broaden exclusions to get a pass.
- Report what changed, what was actually verified and what remains uncertain. Distinguish a failed check from one that could not run. Give the next concrete step for any blocker.
