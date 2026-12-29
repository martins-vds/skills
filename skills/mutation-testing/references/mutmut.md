# Python mutmut

Requires Python 3.10+, pytest, mutmut 3 and `fork` support (POSIX, or WSL on Windows). On native Windows, explain that WSL is required rather than attempting an unsupported run.

## Lightweight check after Python test changes

Use this path when Python tests, fixtures, test helpers, parametrizations or snapshots are added, modified or deleted, including indirect changes. Do not trigger solely because production code changed unless the user asks for mutation analysis. Full campaigns and certification also follow the main skill's preflight and pilot steps.

1. **Inspect the project.** Reuse its package manager, virtual environment, pytest configuration and documented commands. Read the test diff, including deleted content. Preserve existing mutmut configuration in `pyproject.toml` or `setup.cfg`.
2. **Ensure mutmut is a development dependency.**
   - If it is missing, add it through the established package manager and development group, and update the lockfile.
   - Do not install globally or create a second dependency workflow.
   - Surface Python-version, platform, `libcst`, Rust-toolchain and resolution failures explicitly.
3. **Establish a green baseline.**
   - Run the smallest normal test scope covering the changed tests. For a deleted test, run the remaining relevant tests.
   - Stop if the baseline fails. Collection errors, command failures and an absence of active tests are blocking.
4. **Select the scope.**
   - Trace imports, fixtures and exercised behavior from the changed tests to production modules or functions. For deleted tests, use the pre-deletion content from version control.
   - Prefer the narrowest meaningful quoted globs, for example `<project mutmut command> run "package.module.function*"`. Pass several globs when needed.
   - If the target cannot be identified reliably, use the configured scope rather than guessing.
   - Respect `source_paths`, `only_mutate`, `do_not_mutate` and test-selection settings. If mutmut cannot infer paths and none are configured, add only minimal configuration (path options are arrays):

     ```toml
     [tool.mutmut]
     source_paths = ["src/"]
     pytest_add_cli_args_test_selection = ["tests/"]
     ```

5. **Run and collect non-interactive evidence.**

   ```text
   <project mutmut command> run [quoted mutant globs]
   <project mutmut command> results
   ```

   - Use `mutmut show <mutant-name>` for every survivor, suspicious or timed-out mutant you report.
   - Never use the interactive `mutmut browse` in automated or headless runs.
   - Reuse the incremental cache; do not delete mutation state to force a fresh-looking run.
   - Report an interrupted or externally time-limited run as incomplete. mutmut can resume it.
6. **Leave source safe.**
   - Run `mutmut apply` only on explicit request, with the source under version control and unrelated changes preserved.
   - Never leave an applied mutant in production code.

## Outcomes

See [outcomes](outcomes.md) and the [campaign lessons](lessons.md) for code shapes that create equivalent survivors. With mutmut:

- **Killed:** a test detected the mutation.
- **Survived:** an advisory test-quality finding, not a test failure.
- **Suspicious and timeout:** investigate; never count them as killed.
- **No tests**, stats-collection failures, invalid configuration or execution errors block a successful result.
- **Do not invent a score.** If you calculate one, state the exact denominator and use only verified terminal statuses.

## Report

- **Baseline:** exact test command and result.
- **Mutation command:** exact `mutmut run` command and selected scope.
- **Counts:** killed, survived, suspicious, timed out and skipped, as available.
- **Survivors:** mutant names and the behavioral change from `mutmut show`, prioritized by relevance to the changed tests.
- **Action:** focused assertions to add, equivalent mutants to document, or confirmation that no action is needed.

Do not claim a pass when the run was incomplete, mutmut failed, no active tests were associated or the results were not inspected.
