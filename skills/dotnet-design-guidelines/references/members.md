# [Member design guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/member)

- [Constructors](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/constructor): Require enough information to produce a usable instance. Prefer a named factory when two creation paths would have identical signatures.
- [Overloads](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/member-overloading): Try existing calls with `null`, `default`, omitted arguments, and named arguments. A new overload can make an old call ambiguous or change its target.
- [Parameters](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/parameter-design): Keep shared arguments in the same order. Replace opaque calls like `Save(true, false)` with distinct operations or meaningful options.
- [Properties](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/property) and [fields](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/field): Expose state through properties rather than mutable fields. Make expensive work explicit with a method such as `LoadOrdersAsync()`.
- [Events](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/event): Specify when notifications fire, what state handlers can observe, and how to unsubscribe.
- [Extension methods](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/extension-methods): Test resolution with common imports. Avoid adding narrowly useful operations to very broad receivers.
- [Operators](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/operator-overloads): Check that the operation has a familiar meaning and provide a named alternative for callers without operator support.
