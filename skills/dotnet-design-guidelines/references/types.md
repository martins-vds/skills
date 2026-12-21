# [Type design guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/type)

- [Class or struct](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/choosing-between-class-and-struct): Trace an assignment. If both variables should observe the same updates, choose a class. Consider a small immutable struct for independent values.
- [Structs](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/struct): Test `default(T)` and zero-initialized array elements. A constructor cannot protect every instance from the zero state.
- [Interfaces](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/interface) and [abstract classes](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/abstract-class): Try two implementations. Use an interface for a shared capability; justify a base class with shared behavior or invariants.
- [Static classes](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/static-class): Keep related stateless operations together. Check whether hidden mutable state would prevent independent callers from using different settings.
- [Enums](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/enum): Separate exclusive choices from combinable flags. Give independent flags distinct bits and define what zero means.
- [Nested types](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/nested-types): If callers routinely name the type without using its container, consider making it top-level.
