---
name: dotnet-design-guidelines
description: Design and review public .NET library APIs using the Framework Design Guidelines. Use for C# or other .NET SDK and NuGet API proposals, compatibility reviews, naming, class versus struct choices, overloads, extension points, exception contracts, collections, and resource ownership.
---

# .NET library API design

Start with a caller's example. Identify the target framework, intended consumers, and whether the API has shipped. Inspect public and protected members and contracts exposed through interfaces. Skip private style changes unless they affect observable behavior.

Read only the checklists relevant to the requested change:

- [Naming](references/naming.md): identifiers, casing, and discoverability.
- [Types](references/types.md): identity, copying, abstractions, and enums.
- [Members](references/members.md): construction, overload resolution, properties, and events.
- [Extensibility](references/extensibility.md): subclassing and customization contracts.
- [Exceptions](references/exceptions.md): validation, failure modes, and recovery.
- [Usage](references/usage.md): collections, equality, serialization, and ownership.
- [Common patterns](references/patterns.md): disposal and dependency properties.

These are original review aids, not rules enforced by the compiler. The [Microsoft Learn overview](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/) notes that some guidance predates modern .NET. Resolve conflicts against the project's supported frameworks and current platform documentation.

## Workflow

1. Build a caller model from a representative call, including named arguments, omitted defaults, `null`, `default`, and each supported language/runtime target.
2. Classify the API and its change. A design starts at no shipped surface; a review distinguishes source, binary, and behavior compatibility.
3. Select only the relevant checklists. Do not apply a recommendation as an unconditional rule when a platform or project constraint requires a tradeoff.
4. For a proposal, write the smallest public surface that expresses the operation. Separate units and mutually ambiguous overloads instead of overloading based only on units or booleans.
5. Trace contracts across boundaries: validation, exceptions, cancellation, resource ownership, mutation, equality, serialization, and overload resolution.
6. Before implementation, state the smallest representative callers and tests needed to prove the contract. After implementation, compile every supported target and run API compatibility checks for shipped APIs.

For retry and repeated-operation APIs, require the caller to make non-idempotent operations safe to repeat or explicitly accept duplicate side effects. Define ownership for intermediate values or resources, especially when a later attempt succeeds or exhausts; do not let the library silently dispose caller-owned values.

## Compatibility review

For an existing public API, evaluate it as three independent concerns:

- **Source:** Named arguments, overload resolution, implicit conversions, `default`, and recompilation can change which symbol or constructor a call selects.
- **Binary:** Adding members is often separate from changing or removing existing signatures. Preserve the exact public signature of shipped members and verify with a downstream assembly built against the old package.
- **Behavior:** A call can remain source- and binary-compatible yet change units, defaults, exception conditions, mutation, disposal, or result semantics.

Prefer a named factory or a differently named operation when two overloads would accept similar literals or `default`, when unit names differ, or when named-call compatibility is uncertain. Retain shipped signatures and delegate all new entry points to one validated implementation.

For a **design**, show the proposed signature and a realistic call, then explain the main tradeoff. For a **review**, prioritize concrete caller impact over stylistic preferences. Name the affected symbol, show the problem and smallest fix, and link the relevant article. Avoid reporting hypothetical defects as observed behavior.

For shipped APIs, distinguish source, binary, and behavior changes. For example, renaming `timeout` to `timeoutSeconds` can break `Connect(timeout: 5)` even if compiled clients still work. Prefer a compatible migration over an unannounced breaking edit. When implementing, exercise representative callers and run the project's relevant tests or API compatibility checks.
