---
name: dotnet-design-guidelines
description: Design and review public .NET library APIs using seven parallel Framework Design Guidelines specialists. Use for C# or other .NET SDK and NuGet API proposals, compatibility reviews, pull request or branch reviews of a .NET library (including large diffs), naming, class versus struct choices, overloads, extension points, exception contracts, collections, and resource ownership.
---

# .NET library API design

Start with a caller's example. Identify the target framework, intended consumers, and whether the API has shipped. Inspect public and protected members and contracts exposed through interfaces. Skip private style changes unless they affect observable behavior.

## Reviewing a diff in a large repository

For a proposal or a small before/after you can read in full, skip this section. For a pull request, branch or working-tree review, scope it with the script instead of reading changed files by eye: a diff hides public behavior that changed through a helper, and too large a brief makes reviewers skim.

It needs git and the .NET 10+ SDK; the first run restores Roslyn from NuGet, and the reviewed repository is never built. Prepare a brief containing scope, target frameworks, caller examples and constraints in a separate file. Run from this skill's `scripts` directory so the repository's SDK and MSBuild settings do not apply:

```bash
dotnet run api_review.cs -- discover --repo <repo> --base <target-branch> --brief <absolute-brief-path> --path <library-source-dir>
```

Each call creates its own `.api-review/<timestamp>-<base>-<random>/` folder in the repository and prints its path as `out=`; this is `{run}` below. Discovery copies the brief and checklists into the run and creates `assignments.json` and `result-template.json`. It records digests for these inputs, the manifest and the API index, and fingerprints tracked and non-ignored untracked files across the working tree, including dependencies outside the selected scope. Merge and checkpoint reject input or working-tree drift; start a fresh run if it changes. These local integrity checks detect accidental changes, not malicious tampering by someone who can modify the seal.

`--path` is repeatable; use it to leave out tests and samples. Add `--head <ref>` to review a commit instead of the working tree, and `--define` for preprocessor symbols. A commit head is pinned to its resolved commit ID; evidence for it must come from that commit, not whatever happens to be checked out.

`manifest.json` is the same immutable assignment for all seven specialists. Its sorted `files` list includes every changed file in scope (including deleted files) and unchanged files containing affected public symbols. Its `symbols` list supplies change details (`added`, `removed`, `signature`, `body` or `helper`, the last with a call chain in `via`). `api-index.txt` supplies sibling API signatures for cross-file checks. The manifest defines review scope, not seven disjoint allocations.

All reviewers examine the full file list, including `unmappedFiles` and `otherChangedFiles`: an absent symbol match is not proof that no public API is affected. Discovery parses source without the project's packages, so reflection, dependency injection and calls through external types can be missed. Generated C# and other .NET languages remain in the file list even when the symbol extractor does not handle them; inspect them rather than treating an empty symbol list as clean.

If the script cannot run, say why and mark a large review incomplete rather than sampling files.

### Seven persistent reviewers, internal batches

Use the seven entries in `assignments.json` to launch exactly the seven specialists in the parallel review protocol below, regardless of file count. Give each the run's common brief, manifest and result template and only its assigned copied checklist. Use resumable reviewer sessions when the host offers them; a one-shot task cannot accept follow-up work. Batching happens inside each specialist's context, not by launching more agents. Never multiply the seven reviewers by the number of files or batches.

Each specialist chooses manageable sequential batches, keeping overloads, partial types and related contracts together when possible. Different roles can choose different batch boundaries. Read source and diff on demand instead of loading the whole repository. For a very large file, review it in ranges but record the file as covered only after all relevant ranges are examined. Follow dependencies outside the list as evidence; do not silently expand or shrink the shared assignment.

Give each reviewer its assignment, the complete result JSON shape from `{run}/result-template.json`, the absolute path to this skill's `scripts` directory and this assignment:

> You are the persistent leaf reviewer for {role}. Read the copied brief, your checklist and the shared manifest. Review every listed file and affected symbol for your focus in sequential batches you choose internally. Do not invoke the parent skill, delegate, build, run tests or edit source. Use `git diff {base} -- <paths>` for working-tree evidence; if the manifest has a commit `head`, compare `{base}` with that commit and read head evidence with `git show {head}:<path>`. Read deleted files from `{base}`. Search `api-index.txt` for related contracts.
>
> After each completed batch, write the complete cumulative JSON to your role-specific candidate file inside `{run}`, then from the scripts directory run `dotnet run api_review.cs -- checkpoint --run {run} --role {role} --input {candidate}`. Keep earlier batches unchanged, except removing open questions you actually resolved; the checkpoint command archives the submitted bytes, validates them, and atomically replaces your role result. Use `status: "in-progress"` until all assigned files and symbols are reviewed. If validation fails, correct your candidate and resubmit; do not directly edit the result or receipt.
>
> Use arrays and exact manifest IDs in `batches[].files` and `batches[].reviewed`; do not use prose summaries or shorthand symbol names. Add an ID only after examining its contract. Every batch needs `files`, `reviewed` and `findings` arrays, even when empty.
>
> Finish with `findings`, `none`, `not-applicable` (with reason), or `blocked` (with missing evidence). Not-applicable still requires coverage of the full assignment; it is not permission to skip files. If context runs short, use the saved batches to resume in this same reviewer; never spawn a reviewer per batch. If you cannot finish, mark blocked. Reply with only your role, status and result path.

Each role result uses this shape (the role IDs are `naming`, `types`, `members`, `extensibility`, `exceptions`, `usage`, `patterns`):

```json
{
  "role": "naming",
  "status": "in-progress",
  "reason": "",
  "batches": [
    {
      "files": ["src/Client.cs"],
      "reviewed": ["Library.Client.Connect(int)"],
      "findings": [
        {
          "symbol": "Library.Client.Connect(int)",
          "impact": "The shipped named-argument call no longer compiles.",
          "evidence": "src/Client.cs:12",
          "evidenceRevision": "head",
          "compatibility": "source",
          "fix": "Retain the shipped parameter name.",
          "verification": "Compile client.Connect(timeout: 5).",
          "verificationStatus": "not-run",
          "guideline": "https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/naming-parameters"
        }
      ],
      "openQuestions": []
    }
  ]
}
```

Use an empty findings array for a clean batch. `evidence` is one exact repository-relative `path:line`; select `base` or `head` in `evidenceRevision`. Findings should name symbols from the manifest or API index; flag discoveries outside that index in `openQuestions` for coordinator verification. `verificationStatus` is `not-run`: the checkpoint tool cannot attest that an example was compiled or a test was executed. If a reviewer cannot call the checkpoint tool, report that role incomplete. After all seven outcomes, merge:

```bash
dotnet run api_review.cs -- merge --run {run}
```

`merged.json` includes a compact coverage summary for every role. Exit code 2 means it lists gaps: missing or unfinished roles, missing file or symbol coverage, changed inputs, invalid results or mismatched checkpoints. Exit code 0 verifies the recorded artifacts and coverage only; it does not verify how agents were launched or that they inspected the code. Ask the same role reviewer to resume from its checkpoint; do not create an agent per uncovered batch. If a failed reviewer cannot resume, report that role incomplete rather than silently increasing the seven-agent allocation.

Preserve malformed reviewer results as evidence. Never fill missing coverage from the manifest, infer that a reviewer examined symbols because their files were listed, or rewrite an invalid result into a clean one. Only the original reviewer may correct its own coverage attestations after checking the work; retain the superseded result before requesting a correction. If that reviewer cannot resume, preserve the gap and report incomplete.

The script groups only identical symbol, compatibility and impact text; `reports` preserves each original role finding and `fixes` lists alternative fixes. The coordinator still combines reworded duplicates by caller failure, settles conflicting fixes, checks the substance of evidence against source, and resolves open cross-file questions. Unresolved questions make the review incomplete. Report seven role statuses with file coverage, for example "Exceptions: 42/50 files, blocked". Coverage records attest to a reviewer's claimed work; they do not prove review quality.

## Parallel review protocol

The coordinator prepares one immutable brief: requested scope, target frameworks, caller examples, constraints, and the exact proposal or before/after API with evidence locations. For a new design, sketch a minimal candidate first so reviewers evaluate the same contract. Identify unknowns rather than guessing.

Dispatch **exactly seven distinct persistent subagents in one parallel batch**, one per row below. They are read-only with respect to source; diff reviewers may write only their role's checkpoint/result. Launch all seven before waiting for any result. Do not pre-filter apparently irrelevant areas, combine assignments, or review the checklists serially yourself. Each reviewer evaluates every item in its own checklist against the brief and, for a diff, the same complete file manifest.

| Reviewer and assigned checklist | Sole focus |
| --- | --- |
| [Naming](references/naming.md) | Vocabulary, casing, discoverability and named-argument stability. |
| [Types](references/types.md) | Identity, copying, default values, abstraction shape and enums. |
| [Members](references/members.md) | Construction, overload binding, parameters, properties, events and operators. |
| [Extensibility](references/extensibility.md) | Derived types, implementers, callbacks, override safety and customization contracts. |
| [Exceptions](references/exceptions.md) | Validation timing, exception types, cancellation, partial failure and recovery. |
| [Usage](references/usage.md) | Collections, equality, serialization, mutation and who owns returned or supplied data and resources. |
| [Common patterns](references/patterns.md) | How cleanup works, repeated disposal, async disposal and WPF dependency properties. |

Pass each worker the shared brief, its role, focus and the resolved path or contents of **only its assigned checklist**. For a diff, use the persistent-reviewer assignment above. For a proposal, use this assignment:

> You are the leaf reviewer for {role}. Read {checklist} and examine {brief} for {focus} only. Do not invoke the parent skill, delegate, edit, build or run tests. Flag cross-cutting dependencies for the coordinator. Return your role and either findings, no finding, not applicable with reason, or blocked with missing evidence. For each finding give the symbol and evidence, concrete caller impact, compatibility dimension, smallest fix, verification example and guideline link. Distinguish observed facts from risks.

Use host scheduling and permissions to enforce seven reviewers, no child delegation and role-specific writes if available. The script prepares seven assignments but does not launch agents, verify agent identities or enforce their permissions; checkpoint receipts are not authentication. Verify dispatch against host records before claiming a complete parallel review. If a host limits concurrency, keep all seven independent assignments queued and use every available slot. Report any batching. If delegation is unavailable or forbidden, disclose the limitation and mark the parallel review incomplete. Offer a clearly labeled manual alternative; never simulate subagent results or claim parallel execution from a plan.

Collect one outcome per role before finalizing. Resume failed or unfinished reviewers when possible without launching extra batch reviewers. Mark unresolved, blocked or missing reviews **incomplete**, not clean. Verify evidence, combine duplicate impacts, and resolve conflicting recommendations against shipped contracts and supported targets. State any unresolved tradeoff. Give one prioritized answer with a compact seven-role status summary, not seven transcripts. Only the coordinator may implement authorized changes or run shared verification, after synthesis.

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
