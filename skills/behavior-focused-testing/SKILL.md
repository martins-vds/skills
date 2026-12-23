---
name: behavior-focused-testing
description: Write or review behavior-focused tests in any language. Use when adding regression tests, reviewing mocks, fixing brittle assertions, responding to survivors or deciding whether coverage actually protects a contract. Distinguish required effects from implementation details even when a suite is green.
---

# Test a promise, not a recipe

1. Name the consumer, the promised result and a plausible incorrect behavior. Find the requirement in a public contract, example, issue or independently observed regression. If these disagree, expose the ambiguity before encoding a new rule.
2. Choose the smallest boundary where that mistake is visible. Observe returned data, rejected operations, durable state, external effects, accessible interactions or delivered artifacts. A required ordering or exact serialized shape is legitimate when consumers depend on it. A private call sequence is not.
3. Choose examples independently. For a price tier starting at ten, exercise nine and ten with hand-worked totals, not the production pricing helper or a copy of its branches. Seed a compatibility test with a previously shipped record, not today's serializer.
4. Exercise real decision logic. Prefer temporary files for identity, a disposable relational database for rollback, a real cache for invalidation and a browser for layout. Substitute only the uncontrollable boundary. Verify the double's response shape, absence vs null, errors, pagination, delayed completion, cancellation and state against a real contract as applicable.
5. Demonstrate the defect first. For a fix, run the focused test before changing production behavior. Explain the observed mismatch; import failures and broken fixtures are not behavioral failures. For existing correct code, use an isolated negative example or a known behavior-changing mutant. Do not break the working tree to manufacture red.
6. Make the smallest correction, rerun the focused test and affected neighbors, then refactor without rewriting expectations. Review whether replacing the internal algorithm with another correct implementation would invalidate any assertion.

## Examples

- C#: after a rejected transfer, read both balances in a fresh scope. Verifying a rollback method was invoked cannot detect a committed debit.
- TypeScript: defer a save, switch records, complete the old request and inspect the new draft. An immediately resolved mock cannot exercise that overlap.
- Python: retry a delivery with a stable operation ID and inspect the receiver's persisted deliveries. Counting helper calls would reject legitimate retries; counting actual deliveries detects duplicates.

Report the **contract, wrong behavior caught, observation, boundary fidelity and red/green evidence**. In a read-only review give a concrete replacement test and label unexecuted checks. Do not endorse a test solely because it increases a metric.
