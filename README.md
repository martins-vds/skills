# Agent skills

[dotnet-design-guidelines](skills/dotnet-design-guidelines/SKILL.md) helps agents design and review public .NET library APIs. It includes seven original offline checklists with links to the [Framework Design Guidelines on Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/).

## Testing and quality

| Skill | Example request |
| --- | --- |
| [behavior-focused-testing](skills/behavior-focused-testing/SKILL.md) | Would these tests catch a wrong result after a refactor? |
| [quality-run-preflight](skills/quality-run-preflight/SKILL.md) | Check whether this expensive run is ready and estimate its cost. |
| [mutation-testing](skills/mutation-testing/SKILL.md) | Investigate Stryker survivors and verify the report. |
| [dotnet-crap](skills/dotnet-crap/SKILL.md) | Measure C# change risk across multiple projects. |
| [typescript-crap](skills/typescript-crap/SKILL.md) | Diagnose missing function coverage in a TypeScript CRAP report. |
| [dotnet-coyote](skills/dotnet-coyote/SKILL.md) | Explore cancellation races and replay a failing schedule. |
| [vitest-browser-testing](skills/vitest-browser-testing/SKILL.md) | Verify real keyboard focus and audit browser test discovery. |
| [python-crap](skills/python-crap/SKILL.md) | Measure Python change risk with pytest-crap. |
| [python-mutmut](skills/python-mutmut/SKILL.md) | Evaluate Python tests with mutmut. |

Each works independently. Combine preflight with measurement and behavioral review with remediation. The consuming repository owns thresholds, budgets, tooling versions, runner paths and approved scope. A skill is guidance, not an installed CI check.

### Standalone .NET skills

[run-tests](skills/run-tests/SKILL.md) and [test-anti-patterns](skills/test-anti-patterns/SKILL.md)
preserve earlier standalone versions from [dotnet/skills](https://github.com/dotnet/skills),
with the MIT license included in each directory. Upstream [consolidated the skills](https://github.com/dotnet/skills/commit/24b8e91131ededed7b5aa23635624dd82743a4a2)
into `dotnet-test-runner` and `test-review`. Use these copies for the original invocation names.

## Development and migration

- [db-seed](skills/db-seed/SKILL.md): generate sample data for SQL Server and Oracle.
- [lessons-learned](skills/lessons-learned/SKILL.md): capture and recall project lessons.
- [self-learning](skills/self-learning/SKILL.md): research a technology and create a reusable skill.
- [migrating-blazor-to-react](skills/migrating-blazor-to-react/SKILL.md): migrate a Blazor Server UI to React and ASP.NET Core APIs.
- [migrating-java-to-django](skills/migrating-java-to-django/SKILL.md): plan and verify a Java to Django migration.

## Install

From the project where you want to use the skill:

```sh
npx skills add martins-vds/skills --skill dotnet-design-guidelines
npx skills add martins-vds/skills --skill quality-run-preflight mutation-testing
```

For an unpublished checkout, replace `martins-vds/skills` with the absolute path to the clone.

Try asking: "Review our NuGet package's public APIs before release. Which changes would break existing callers?"

## Add a skill

Create `skills/<name>/SKILL.md` with YAML frontmatter containing a matching `name` and a `description` explaining when to use it. Keep supporting files inside that directory. Run `npx skills add ./skills --list` from the repository root to check discovery.