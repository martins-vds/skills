# [Design guidelines for exceptions](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/exceptions)

- [Throwing](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/exception-throwing): Identify what the operation promises. Validate inputs before observable changes, and document any partial results if a later step fails.
- [Standard types](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/using-standard-exception-types): Distinguish invalid input (`ArgumentOutOfRangeException` with `nameof(count)`) from invalid receiver state (`InvalidOperationException`). Use `ObjectDisposedException` for operations requiring an already released resource.
- [Performance](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/exceptions-and-performance): If misses are routine, consider `TryGetValue` or `TryParse`. Specify exactly which outcome returns `false`; do not hide unrelated failures.
- Test the caller's recovery path using exception types and parameter names rather than localized message text. Preserve the original stack with `throw;` when rethrowing from a catch block.
