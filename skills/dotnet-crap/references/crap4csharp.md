# Crap4CSharp CLI

Check [upstream](https://github.com/martins-vds/crap4csharp) and local `dotnet tool run crap4csharp -- --help`. Restore a missing local tool using the project's approved procedure. For versions supporting these flags, adapt this Bash example to discovered paths and policy:

```bash
args=("$sourceFile" --test-project "$unitProject" --test-project "$integrationProject" --all-tests --crap-threshold "$limit")
dotnet tool run crap4csharp -- "${args[@]}" --dry-run
```

Inspect the preview before running `dotnet tool run crap4csharp -- "${args[@]}"`. Repeat `--test-project` only for applicable suites. Use `--all-tests` for an inclusive gate; a custom `--test-filter` can replace rather than augment a default exclusion. Verify the effective selection. In 1.1.x, directory arguments look beneath a `src` child, so pass explicit files for feature folders. Use `--changed` only after confirming the comparison base, new files and single owner.

For the 1.1.0 exit contract, 2 signals threshold failure, 1 execution/usage failure and 0 successful evaluation. An apparent equality in rounded text cannot override a failure. Preserve the exit status through logging pipelines and verify report completeness even on zero.
