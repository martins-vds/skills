---
description: "Build accessible React components with predictable state and asynchronous behavior."
applyTo: "**/*.jsx,**/*.tsx"
---

# React

- Keep rendering pure. Call hooks consistently, define component types outside render and use stable keys that identify the data, not its current position.
- Derive values from existing state where possible. Reserve effects for synchronization with external systems and clean up subscriptions, timers and obsolete work.
- Use the project's data client for fetching, errors and cache invalidation. Include every scope that changes the result in cache keys. Distinguish loading, empty, error and successful states.
- Tie drafts to the active account, workspace and record where applicable, including create mode. Test a context switch with both records cached and an earlier save still pending. Its completion must not overwrite the new draft.
- Update dependent inputs before cross-field validation. Verify that correcting an input clears stale feedback without another submission.
- Prefer semantic controls with accessible names. Preserve keyboard access, focus restoration and native props when wrapping primitives. Use the project's localization mechanism for labels, errors and accessible text.
- Test what users can do and perceive. Use a real browser for layout, scrolling and focus contracts rather than checking CSS class strings.

Optional skill: `vitest-browser-testing` for projects using Vitest Browser Mode.
