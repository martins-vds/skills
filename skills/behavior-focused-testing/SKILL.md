---
name: behavior-focused-testing
description: Write, review or repair behavior-focused tests in any language. Use for regression tests, tautological expectations, structure-sensitive assertions, mock fidelity, flaky timing, mutation survivors and coverage gaps. Check that tests catch wrong behavior, survive valid refactors and use real boundaries unless a faithful substitute is necessary.
---

# Test a promise, not a recipe

1. Name the consumer, the promised result and a plausible incorrect behavior. Find the requirement in a public contract, example, issue or independently observed regression. If these disagree, expose the ambiguity before encoding a new rule.
2. Choose the smallest boundary where that mistake is visible. Observe returned data, rejected operations, durable state, external effects, accessible interactions or delivered artifacts. A required ordering or exact serialized shape is legitimate when consumers depend on it. A private call sequence is not.
3. Choose examples independently. For a price tier starting at ten, exercise nine and ten with hand-worked totals, not the production pricing helper or a copy of its branches. Seed a compatibility test with a previously shipped record, not today's serializer.
4. Exercise real decision logic. Prefer temporary files for identity, a disposable relational database for rollback, a real cache for invalidation and a browser for layout. Substitute only the uncontrollable boundary. Verify the double's response shape, absence vs null, errors, pagination, delayed completion, cancellation and state against a real contract as applicable.
5. Demonstrate the defect first. For a fix, run the focused test before changing production behavior. Explain the observed mismatch; import failures and broken fixtures are not behavioral failures. For existing correct code, use an isolated negative example or a known behavior-changing mutant. Do not break the working tree to manufacture red.
6. Make the smallest correction, rerun the focused test and affected neighbors, then refactor without rewriting expectations. Review whether replacing the internal algorithm with another correct implementation would invalidate any assertion.

## Three acceptance checks

Apply all three to each new or changed test. The paired examples below use abbreviated syntax; their stated contracts, not their particular values or frameworks, are the requirements.

### 1. Reject tautological tests

Ask: **Could the same defect change both the actual and expected answers?** Trace both sides, including fixture builders and imported constants. Use a worked example, an independent consumer or a previously shipped artifact. A literal copied from today's implementation is not independent either.

| Contract | Bad: the defect can agree with itself | Good: independent observation |
| --- | --- | --- |
| All units cost 125 cents below ten, 100 cents from ten onward | `assert invoice(n) == n * productionRate(n)` or duplicate its conditional | `assert invoice(9) == 1125` and `assert invoice(10) == 1000` catch a late discount. |
| Read preferences saved by v1 under `prefs.v1` | Seed and read using the same exported `STORAGE_KEY`. A rename changes both. | Seed `prefs.v1` with the shipped `{"theme":"dark"}` fixture and verify a new session opens in dark mode. |
| Export dates as ISO calendar days | Only check `decode(encode(day)) == day`. Both functions could adopt the same incompatible format. | Export 3 April 2030 and assert the delivered field equals `2030-04-03`. Separately check import of a historical row. |
| Orders above the available balance are refused | Configure `approve` to return false, then assert `!approve(order)`. | Exercise the real decision with 500 cents available and 501 requested. Verify the rejection and unchanged balance. |

A round trip can check reversibility, but cannot establish compatibility on its own. Do not generate expected snapshots from the failing output and accept them without an independent review.

### 2. Reject structure-sensitive tests

Ask: **Could a correct rewrite break the assertion?** Name a specific change that should be harmless, such as replacing a join with two queries. If the test would fail, move it to the consuming boundary. Do not inspect source text, ASTs, private fields or incidental interactions to infer runtime behavior.

| Contract | Bad: fixes one implementation in place | Good: survives a valid rewrite |
| --- | --- | --- |
| A failed transfer is atomic | `Verify(Rollback, Times.Once)` | Force failure after the debit, then read both original balances from a fresh database scope. |
| Search returns only the current account's rows | Match `WHERE account_id = ...` in generated SQL. | Seed matching rows for two accounts and assert the complete returned IDs and count for one account. |
| Escape closes a dialog and restores focus | Check `.hidden`, a component tree or a private `open` flag. | Open by keyboard in a browser, press Escape, verify dismissal and `expect(trigger).toHaveFocus()`. |
| A scoped service is shared only inside one request | Match registration descriptors or constructor call counts. | Resolve twice in one real scope and once in another; check same identity within, different across. |
| Results are newest first, ties by ascending ID | Spy on `sort()` or compare the SQL ordering clause. | Supply unsorted dates including ties; assert the exact ordered IDs returned to the client. |

Do not weaken a public contract to avoid brittleness. Exact wire names, documented order and forbidden external effects can be essential. For example, zero outbound payments after rejection is observable; the order of private validation calls is not.

### 3. Use mocks only when necessary, and make them faithful

First identify **why the real boundary cannot be used**. Prefer a real local implementation, temporary file, disposable database or controlled browser. A faster test is not useful if it replaces the behavior being verified. When isolation is necessary, substitute only the external boundary, not the decision logic. This applies to fakes, spies, stubs and fixtures as well as mocking libraries.

| Contract and constraint | Bad: invents behavior | Good: reproduce the relevant boundary |
| --- | --- | --- |
| A fetch-based client must show access denied; the remote service is unavailable | Reject the fetch promise on HTTP 403. That exercises transport failure instead. | Return a real `Response` with status 403 and the documented error body. Exercise the real client and verify denial, not an empty success. Test network rejection separately. |
| A paginated provider cannot run in CI | Return every item on the first request, or ignore the cursor. | Return page one with an opaque cursor; serve page two only for that cursor and end with the documented terminal value. Verify all records exactly once. |
| An old save may finish after a record switch; network timing cannot be controlled | Resolve every save immediately or sleep for a guessed duration. | Hold the actual response pending, wait for the request to start, switch to B, edit B, then complete A and await processing. Verify B's draft and status remain intact. |
| A paid delivery service deduplicates retries by operation ID | Return success twice or require one helper call, masking an incorrect retry key. | Model acceptance followed by a lost acknowledgement. Persist accepted IDs across attempts; retry through the real client and verify one delivered item, not one attempt. |
| The database enforces foreign keys | Have a list-backed fake throw the desired exception. | Run against a disposable instance of the relevant engine and verify an invalid child write leaves no row. A mock cannot prove enforcement. |

Check each modeled guarantee against a versioned contract, sanitized real exchange or shared contract test. Preserve relevant distinctions such as absent vs null, errors vs empty success, cancellation vs failure, and state across requests. Do not invent stricter inputs, ordering or synchronous completion. If fidelity cannot be established, state the gap and withhold the unsupported claim.

Test the substitute in both directions. It should reject a wrong request **and accept equivalent valid requests**. For example, route by the decoded cursor and check the permitted parameters, not the literal URL: `%2B` and `%2b` both encode a plus, while a raw `+` in a form query decodes to a space. Compare bytes only when the protocol requires those bytes.

## Handoff

For each failing check, explain what wrong behavior could pass or correct behavior could fail, then propose a concrete alternative. For test authoring, exercise the alternative against both a plausible fault and a behavior-preserving change when practical. Do not rewrite a correct assertion just to accommodate a refactor.

Report the **contract, wrong behavior caught, observation, boundary fidelity and red/green evidence**. In a read-only review give a concrete replacement test and label unexecuted checks. Do not endorse a test solely because it increases a metric.
