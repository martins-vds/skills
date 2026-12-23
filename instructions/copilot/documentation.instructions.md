---
description: "Keep documentation accurate, usable and consistent with the shipped behavior."
applyTo: "**/*.md,**/*.mdx"
---

# Documentation

- Start with the reader's task. Separate steps for completing it from background explanations and exhaustive option lists.
- For procedures, state prerequisites, working directory, commands and a recognizable success condition. Put warnings before destructive steps. Provide recovery guidance when a change is difficult to undo.
- Verify examples against the current public interface. Show representative inputs, outputs and errors without copying real account information or secrets.
- Explain constraints and trade-offs that a reader cannot infer from the code. For breaking changes, identify affected users, the old and new behavior, and the migration sequence.
- Prefer a link to the authoritative rule over repeating a mutable threshold or version. Use relative links for files in the same repository and check anchors after moving headings.
- Test safe examples in a disposable environment where practical. Distinguish simulated output from observed results. Follow the repository's language, terminology and localization conventions.
