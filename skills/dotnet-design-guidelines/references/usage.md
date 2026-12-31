# [Usage guidelines](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/usage-guidelines)

- [Arrays](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/arrays): Mutate a returned element in a caller example. If that corrupts the owner, expose a snapshot or a suitable read-only view.
- [Collections](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/guidelines-for-collections): Accept `IEnumerable<T>` for a single pass. Ask for indexing only if required. Document whether results are live, deferred, or snapshots; return an empty collection for no matches.
- [Equality](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/equality-operators): Compare two independently constructed equal values. Check `Equals`, `==` and `!=` where defined, and verify equal values share a hash code.
- [Attributes](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/attributes): Specify valid targets, inheritance, and repeatability. Separate required constructor arguments from optional named settings.
- [Serialization](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/serialization): Round-trip representative payloads with the supported serializer. Check older data after renames; do not introduce obsolete binary formatters.
- [XML](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/system-xml-usage): Decide whether callers need streaming or a document tree. Specify who closes a supplied reader or writer.
- [Disposal](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/dispose-pattern): Identify owned and borrowed resources. Report ownership assumptions to the coordinator; the common patterns reviewer covers cleanup mechanics independently.
