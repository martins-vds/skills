---
description: "Preserve C# contracts, asynchronous behavior and resource ownership."
applyTo: "**/*.cs"
---

# C# and .NET

- Check the owning project, target frameworks, language version, nullable settings and analyzers. Use features supported by every affected target; do not change the SDK or language version merely to simplify an edit.
- Express absence and invalid input explicitly. Use nullable annotations and guards rather than suppressing warnings. Avoid exposing mutable internal collections through public APIs.
- Keep I/O asynchronous through the call chain. Pass cancellation to operations owned by the caller; cancelling one waiter should not inadvertently cancel work shared with others. Avoid blocking on tasks.
- Make ownership explicit. Dispose owned resources with `using` or `await using`; do not dispose dependencies owned by the container. Keep scoped dependencies out of singleton state.
- When using EF Core, keep filters and projections in the database, use no-tracking reads when appropriate and avoid overlapping operations on a single context. Verify relational constraints with the relevant database engine.
- Preserve public exception, serialization and compatibility contracts. Document non-obvious requirements and test observable behavior through supported entry points.

Optional skills: `dotnet-design-guidelines` for public APIs, `dotnet-test-runner` for runner selection, `dotnet-coyote` for task interleavings and `crap-analysis` for change-risk gates.
