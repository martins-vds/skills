# [Naming guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/naming-guidelines)

- [Casing](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/capitalization-conventions): Use PascalCase for public types and members and camelCase for parameters. Check for collisions in languages that ignore case.
- [Vocabulary](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/general-naming-conventions): Read the call aloud. Replace internal abbreviations with words a consumer would search for.
- [Assemblies](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-assemblies-and-dlls) and [namespaces](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-namespaces): Group related capabilities under stable product names, not team names or release numbers.
- [Types](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-classes-structs-and-interfaces): Give concrete types recognizable nouns and interfaces an `I` prefix. Compare `Invoice` with `IInvoiceStore`.
- [Members](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/names-of-type-members): Distinguish actions (`Open`) from state (`IsOpen`) and notifications (`Opened`).
- [Parameters](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/naming-parameters): Check named calls across overloads. Use the same name for the same role and make units clear.
- [Resources](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/naming-resources): Give each message a stable, descriptive key independent of its translated text.
