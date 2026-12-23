---
name: vitest-browser-testing
description: Write and troubleshoot Vitest Browser Mode component tests with real browsers, including Playwright providers, rendered geometry, keyboard focus, browser-only failures, mock leakage, cold collection and missing browser coverage. Distinguish component tests from standalone Playwright end-to-end flows.
---

# Browser component contracts

1. Inspect Vitest projects, include/exclude patterns, setup files, browser provider, browser binaries and coverage plugin compatibility. Use the local package manager and existing scripts. Ensure each intended case belongs to the right project. Use jsdom for ordinary DOM logic, a real browser for layout and native interactions, and end-to-end tests for deployed navigation or infrastructure.
2. Load the shipped stylesheet, fonts and providers. Fix viewport and relevant user settings. Use roles and accessible names, then native pointer/keyboard interactions. Wait for observable readiness, font loading and finite transitions rather than arbitrary sleeps. For React, use the project's act-aware browser helpers and keep diagnostics visible.
3. Assert what a user can observe. For a popover, open from the keyboard, check the focused element and containment within the viewport using actual bounding rectangles, dismiss with Escape and verify focus returns. Check relevant narrow and wide layouts. Do not stub geometry, inspect class strings or assume that visibility implies keyboard access.
4. Unmount and restore storage, theme, locale, timers and mocks between cases. Test isolation with alternate file order if failures depend on neighbors. Keep helpers out of the runtime inventory.
5. For discovery, coverage or mutation work follow [inventory checks](references/inventory.md). Report browser/version, viewport, interactions, observed behavior, commands, collected versus executed scope and outstanding gaps.
