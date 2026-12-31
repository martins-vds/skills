---
name: dotnet-design-guidelines
description: Design and review public .NET library APIs using seven parallel Framework Design Guidelines specialists. Use for C# or other .NET SDK and NuGet API proposals, compatibility reviews, naming, class versus struct choices, overloads, extension points, exception contracts, collections, and resource ownership.
---

# .NET library API design

Start with a caller's example. Identify the target framework, intended consumers, and whether the API has shipped. Inspect public and protected members and contracts exposed through interfaces. Skip private style changes unless they affect observable behavior.

## Parallel review protocol

The coordinator prepares one immutable brief: requested scope, target frameworks, caller examples, constraints, and the exact proposal or before/after API with evidence locations. For a new design, sketch a minimal candidate first so reviewers evaluate the same contract. Identify unknowns rather than guessing.

Dispatch **seven distinct read-only subagents in one parallel batch**, one per row below. Launch all seven before waiting for any result. Do not pre-filter apparently irrelevant areas, combine assignments, or review the checklists serially yourself. Each reviewer evaluates every item in its own checklist against the brief; a narrow change may need only a short not-applicable response.

| Reviewer and assigned checklist | Sole focus |
| --- | --- |
| [Naming](references/naming.md) | Vocabulary, casing, discoverability and named-argument stability. |
| [Types](references/types.md) | Identity, copying, default values, abstraction shape and enums. |
| [Members](references/members.md) | Construction, overload binding, parameters, properties, events and operators. |
| [Extensibility](references/extensibility.md) | Derived types, implementers, callbacks, override safety and customization contracts. |
| [Exceptions](references/exceptions.md) | Validation timing, exception types, cancellation, partial failure and recovery. |
| [Usage](references/usage.md) | Collections, equality, serialization, mutation and who owns returned or supplied data and resources. |
| [Common patterns](references/patterns.md) | How cleanup works, repeated disposal, async disposal and WPF dependency properties. |

Pass each worker the shared brief, its role, focus and the resolved path or contents of **only its assigned checklist**. Use this assignment:

> You are the leaf reviewer for {role}. Read {checklist} and examine {brief} for {focus} only. Do not invoke the parent skill, delegate, edit, build or run tests. Flag cross-cutting dependencies for the coordinator. Return your role and either findings, no finding, not applicable with reason, or blocked with missing evidence. For each finding give the symbol and evidence, concrete caller impact, compatibility dimension, smallest fix, verification example and guideline link. Distinguish observed facts from risks.

If a host limits concurrency, keep all seven independent assignments queued and use every available slot. Report any batching. If delegation is unavailable or forbidden, disclose the limitation and mark the parallel review incomplete. Offer a clearly labeled manual alternative; never simulate subagent results or claim parallel execution from a plan.

Collect one outcome per role before finalizing. Retry only failed or missing roles when possible. Mark unresolved, blocked or missing reviews **incomplete**, not clean. Verify evidence, combine duplicate impacts, and resolve conflicting recommendations against shipped contracts and supported targets. State any unresolved tradeoff. Give one prioritized answer with a compact seven-role status summary, not seven transcripts. Only the coordinator may implement authorized changes or run shared verification, after synthesis.

Deduplicate by caller failure, not symbol: a parameter rename reported twice is one finding, but an ambiguous overload on the same method is another. Check that examples are valid in the target language before quoting them. Label uncompiled examples and do not promote an assumed default value or recovery policy to a requirement.

These are original review aids, not rules enforced by the compiler. The [Microsoft Learn overview](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/) notes that some guidance predates modern .NET. Resolve conflicts against the project's supported frameworks and current platform documentation.

## Workflow

1. Build a caller model from a representative call, including named arguments, omitted defaults, `null`, `default`, and each supported language/runtime target.
2. Classify the API and its change. A design starts at no shipped surface; a review distinguishes source, binary, and behavior compatibility.
3. For a proposal, write the smallest public surface that expresses the operation. Separate units and mutually ambiguous overloads instead of overloading based only on units or booleans.
4. Run the parallel review protocol above once for this surface. Apply project and platform constraints when interpreting recommendations.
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
