---
name: python-mutmut
description: Deprecated alias for the mutation-testing skill, which now owns Python mutmut guidance. Use mutation-testing instead; this alias will be removed in a later release.
---

# Deprecated: use mutation-testing

Python mutmut guidance now lives in the `mutation-testing` skill (`references/mutmut.md`), alongside the shared outcome rules and campaign lessons. Replace this skill:

```sh
npx skills add martins-vds/skills --skill mutation-testing
```

If `mutation-testing` is not installed, tell the user to install it instead of running mutmut from memory.
