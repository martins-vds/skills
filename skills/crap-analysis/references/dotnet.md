# Crap4CSharp CLI

Check [upstream](https://github.com/martins-vds/crap4csharp) and local `dotnet tool run crap4csharp -- --help`. Restore a missing local tool using the project's approved procedure.

## Verify the owner first

Map every eligible file to its compiling projects. Identify contributing unit and integration suites from project references and actual coverage. A suite that cannot load the target cannot contribute. Preview each unambiguous owner separately and serialize runs sharing instrumented outputs. Reconcile files, methods and filters per owner; never average away a failing owner.

For each candidate production project, inspect evaluated compile items on a supported SDK:

```bash
dotnet msbuild "$project" -getItem:Compile
```

Match `FullPath` to the physical file, not its logical `Link`. Repeat for relevant configurations and target frameworks if inclusion is conditional. Record each owner and its contributing suites. This establishes compilation, not analyzer support.

In 1.1.0, neither changing test selectors nor repeating the same physical path switches production owners. There is no `--project` option. If multiple projects compile the same file, or the preview resolves an unrelated project, withhold the affected gate. Report the missing attribution and require a validated owner-aware runner or compatible tool version. Do not omit the file, copy it into another project, or count one report twice.

## Preview an unambiguous owner

For versions supporting these flags, adapt this Bash example to discovered paths and policy:

```bash
args=("$sourceFile" --test-project "$unitProject" --test-project "$integrationProject" --all-tests --crap-threshold "$limit")
dotnet tool run crap4csharp -- "${args[@]}" --dry-run
```

Inspect the preview before running `dotnet tool run crap4csharp -- "${args[@]}"`. Repeat `--test-project` only for applicable suites. Use `--all-tests` for an inclusive gate; a custom `--test-filter` can replace rather than augment a default exclusion. Verify the effective selection. In 1.1.x, directory arguments look beneath a `src` child, so pass explicit files for feature folders. Use `--changed` only after confirming the comparison base, new files and single owner.

For the 1.1.0 exit contract, 2 signals threshold failure, 1 execution/usage failure and 0 successful evaluation. An apparent equality in rounded text cannot override a failure. Preserve the exit status through logging pipelines and verify report completeness even on zero.
