# Agent skills and reusable instructions

Use [instructions](#reusable-instructions) for standing rules and skills for task-specific workflows. Install either independently.

## Install the Copilot plugin

Install **martins-skills** from the `martins-vds` marketplace to get all 12 skills in one step. This is an agent plugin, not a VSIX extension. It does not enable the [instruction templates](#reusable-instructions), add hooks or install development tools. If you only want selected skills, use [individual installation](#install-skills) instead.

Marketplace source: `https://github.com/martins-vds/skills.git`

### VS Code

1. Run **Chat: Manage Plugin Marketplaces** from the Command Palette.
2. Choose **Add Marketplace...** and paste the marketplace source above.
3. Open **Customize** from Chat, select **Browse**, search for `martins-skills` and select **Install**.

If the command is missing, check that VS Code is current and `chat.plugins.enabled` is enabled.

### GitHub Copilot app

1. Open **Customize** in the sidebar. Select the marketplace settings control next to the marketplace dropdown.
2. Add the GitHub repository `martins-vds/skills` or paste the marketplace source above.
3. In **Browse**, search for `martins-skills` and select **Install**.

In either client, check that the plugin is enabled and start a new chat. Try: "Use behavior-focused-testing to review my regression tests." Organization policies can restrict plugin installation.

### Copilot CLI

```sh
copilot plugin marketplace add martins-vds/skills
copilot plugin install martins-skills@martins-vds
copilot plugin list
```

The [plugin manifest](plugin.json) uses Agent Plugins 1.0 to discover [skills](skills/) directly. When releasing changes, bump the version in both the manifest and the [marketplace catalog](.github/plugin/marketplace.json).

[dotnet-design-guidelines](skills/dotnet-design-guidelines/SKILL.md) assigns seven parallel reviewers to naming, types, members, extensibility, exceptions, usage and common patterns. Each uses one checklist linked to the [Framework Design Guidelines on Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/). The coordinator merges findings into one report. Parallel execution requires a host that permits subagents; unavailable reviews are marked incomplete. For pull request reviews in large repositories, a bundled script (git and .NET 10+ SDK) creates one shared manifest and seven assignments in a unique run folder. Each reviewer checkpoints internal batches; the script validates records, coverage and source stability before merging. Agent scheduling and permissions depend on the host.

## Testing and quality

| Skill | Example request |
| --- | --- |
| [behavior-focused-testing](skills/behavior-focused-testing/SKILL.md) | Would these tests catch a wrong result after a refactor? |
| [quality-run-preflight](skills/quality-run-preflight/SKILL.md) | Check whether this expensive run is ready and estimate its cost. |
| [mutation-testing](skills/mutation-testing/SKILL.md) | Investigate Stryker or mutmut survivors and verify the report. |
| [crap-analysis](skills/crap-analysis/SKILL.md) | Measure change risk in C#, TypeScript or Python, or calculate CRAP from function metrics in another language. |
| [dotnet-coyote](skills/dotnet-coyote/SKILL.md) | Explore cancellation races and replay a failing schedule. |
| [vitest-browser-testing](skills/vitest-browser-testing/SKILL.md) | Verify real keyboard focus and audit browser test discovery. |

Each works independently. Replace language-specific CRAP skills with `crap-analysis` and the standalone Python mutmut alias with `mutation-testing`. Combine preflight with measurement and behavioral review with remediation. The consuming repository owns thresholds, budgets, tooling versions, runner paths and approved scope. A skill is guidance, not an installed CI check.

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
npx skills add martins-vds/skills --skill quality-run-preflight mutation-testing crap-analysis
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