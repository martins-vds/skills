# [Common design patterns](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/common-design-patterns)

## [Dispose pattern](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/dispose-pattern)

- Trace ownership from creation to cleanup. A wrapper accepting a stream should specify whether disposing the wrapper also closes the stream. Exercise both paths if it offers `leaveOpen`.
- For a sealed owner of managed disposables, implement `IDisposable` and release owned objects once. Test repeated disposal and cleanup after failed initialization.
- For an extensible owner, coordinate cleanup through `Dispose(bool)` and chain to the base implementation. Prefer `SafeHandle` for native handles over adding a finalizer for managed fields.
- If cleanup requires awaiting I/O, check target support for `IAsyncDisposable` and demonstrate `await using`.

## [Dependency properties](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/dependency-properties)

- For WPF, identify the need for binding, styling, or animation before choosing a dependency property over a CLR property.
- Match the registration name, owner, and value type to the CLR wrapper and expose the `NameProperty` identifier for a property named `Name`.
- Test both wrapper assignment and `SetValue`. Put essential change handling in property-system callbacks because some writes bypass the wrapper. Check that mutable defaults are not shared across controls.
