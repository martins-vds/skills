# Agent skills

[dotnet-design-guidelines](skills/dotnet-design-guidelines/SKILL.md) helps agents design and review public .NET library APIs. It includes seven original offline checklists with links to the [Framework Design Guidelines on Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/).

## Install

From the project where you want to use the skill:

```sh
npx skills add martins-vds/skills --skill dotnet-design-guidelines
```

For an unpublished checkout, replace `martins-vds/skills` with the absolute path to the clone.

Try asking: "Review our NuGet package's public APIs before release. Which changes would break existing callers?"

## Add a skill

Create `skills/<name>/SKILL.md` with YAML frontmatter containing a matching `name` and a `description` explaining when to use it. Keep supporting files inside that directory. Run `npx skills add ./skills --list` from the repository root to check discovery.