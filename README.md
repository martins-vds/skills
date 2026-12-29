# Agent skills and reusable instructions

Use [instructions](#reusable-instructions) for standing rules and skills for task-specific workflows. Install either independently.

[dotnet-design-guidelines](skills/dotnet-design-guidelines/SKILL.md) helps agents design and review public .NET library APIs. It includes seven original offline checklists with links to the [Framework Design Guidelines on Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/).

## Testing and quality

| Skill | Example request |
| --- | --- |
| [behavior-focused-testing](skills/behavior-focused-testing/SKILL.md) | Would these tests catch a wrong result after a refactor? |
| [quality-run-preflight](skills/quality-run-preflight/SKILL.md) | Check whether this expensive run is ready and estimate its cost. |
| [mutation-testing](skills/mutation-testing/SKILL.md) | Investigate Stryker or mutmut survivors and verify the report. |
| [dotnet-crap](skills/dotnet-crap/SKILL.md) | Measure C# change risk across multiple projects. |
| [typescript-crap](skills/typescript-crap/SKILL.md) | Diagnose missing function coverage in a TypeScript CRAP report. |
| [dotnet-coyote](skills/dotnet-coyote/SKILL.md) | Explore cancellation races and replay a failing schedule. |
| [vitest-browser-testing](skills/vitest-browser-testing/SKILL.md) | Verify real keyboard focus and audit browser test discovery. |
| [python-crap](skills/python-crap/SKILL.md) | Measure Python change risk with pytest-crap. |

Each works independently. `python-mutmut` is a deprecated alias; Python mutation testing is part of `mutation-testing`. Combine preflight with measurement and behavioral review with remediation. The consuming repository owns thresholds, budgets, tooling versions, runner paths and approved scope. A skill is guidance, not an installed CI check.

For .NET test commands and read-only test reviews, install the maintained
skills directly from [dotnet/skills](https://github.com/dotnet/skills):

```sh
npx skills add dotnet/skills --skill dotnet-test-runner test-review
```

## Development and migration

- [db-seed](skills/db-seed/SKILL.md): generate sample data for SQL Server and Oracle.
- [lessons-learned](skills/lessons-learned/SKILL.md): capture and recall project lessons.
- [self-learning](skills/self-learning/SKILL.md): research a technology and create a reusable skill.
- [migrating-blazor-to-react](skills/migrating-blazor-to-react/SKILL.md): migrate a Blazor Server UI to React and ASP.NET Core APIs.
- [migrating-java-to-django](skills/migrating-java-to-django/SKILL.md): plan and verify a Java to Django migration.

## Install skills

From the project where you want to use the skill:

```sh
npx skills add martins-vds/skills --skill dotnet-design-guidelines
npx skills add martins-vds/skills --skill quality-run-preflight mutation-testing
```

For an unpublished checkout, replace `martins-vds/skills` with the absolute path to the clone.

Try asking: "Review our NuGet package's public APIs before release. Which changes would break existing callers?"

## Reusable instructions

Start with the [portable AGENTS.md template](instructions/AGENTS.md) for agents that read repository instructions. Merge it into your project's existing guidance or copy it to the repository root. Keep project commands, versions, thresholds and exceptions in the consuming repository.

For GitHub Copilot, copy only the topics you want into `.github/instructions/`. Each file has its own `applyTo` patterns and works without the core template or any installed skills. Patterns select files, not tasks: for example, the review guidance matches all files but only asks for findings during reviews.

| Topic | Default coverage |
| --- | --- |
| [Code review](instructions/copilot/code-review.instructions.md) | All files |
| [Testing](instructions/copilot/testing.instructions.md) | Test directories and common .NET, JS/TS, Python and Java test names |
| [Documentation](instructions/copilot/documentation.instructions.md) | Markdown and MDX |
| [Security](instructions/copilot/security.instructions.md) | All files |
| [Performance](instructions/copilot/performance.instructions.md) | C#, Java, Python, JS/TS and SQL |
| [C#](instructions/copilot/csharp.instructions.md) | C# files |
| [React](instructions/copilot/react.instructions.md) | JSX and TSX |
| [Object-oriented design](instructions/copilot/oop-design-patterns.instructions.md) | C#, Java, Python and JS/TS |

### Copy selected instructions

Run this Bash example from the **receiving repository root** with a reviewed clone of `martins-vds/skills` in `../skills`. Change the source path or topic list as needed. Existing files and symlinks are skipped, not overwritten.

```bash
(
  set -eu
  source_dir=../skills/instructions
  mkdir -p .github/instructions
  copy_new() {
    if [ -e "$2" ] || [ -L "$2" ]; then
      printf 'Already exists; merge manually: %s\n' "$2"
    else
      cp "$1" "$2"
    fi
  }
  copy_new "$source_dir/AGENTS.md" AGENTS.md
  for topic in testing code-review security; do
    file="$topic.instructions.md"
    copy_new "$source_dir/copilot/$file" ".github/instructions/$file"
  done
)
```

Review overlapping rules with your existing `.github/copilot-instructions.md`, adjust patterns for your layout, and commit the selected files in your project. To update, compare the copies with a newer revision and merge deliberately. `npx skills add` installs skills, not these templates. See [GitHub's custom instruction guide](https://docs.github.com/en/copilot/customizing-copilot/adding-repository-custom-instructions-for-github-copilot) for client support.

## Add a skill

Create `skills/<name>/SKILL.md` with YAML frontmatter containing a matching `name` and a `description` explaining when to use it. Keep supporting files inside that directory. Run `npx skills add ./skills --list` from the repository root to check discovery.