# Copilot Customization Format Guide

Read the section matching the customization being authored or reviewed. The owning [skill](SKILL.md) defines scope, overlap investigation, permissions, publication, and validation; this reference supplies format-specific checks.

## Skills

1. Follow the Masse convention: use a lowercase folder name made only of letters. Shared Masse skills add the `masse-` prefix (for example `masse-csharpstyle`) so plugin-owned skills never collide with personal or repository skills; local and personal skills do not use the prefix. This is a skill-specific local convention, not a naming requirement for other formats or every skill ecosystem.
2. Make the YAML `name` field match the folder name exactly and provide a focused `description` with clear activation criteria.
3. Keep the skill focused on one task or domain; define its workflow, limitations, and relationships to other guidance.
4. Add a short companion `README.md` explaining the purpose and linking to `SKILL.md`. Shared Masse skills require this file; for local or personal skills, omit it only when the user explicitly requests one file and the owning repository or host permits that structure.

## Custom agents

- Validate the host-supported frontmatter, including name, description, and any tool or handoff configuration.
- State the role, allowed actions, non-goals, expected output, approval boundaries, and handoff behavior. Check that the selected tools support the intended workflow without granting unnecessary capabilities.
- Verify referenced agents, skills, and tools exist for the target host. Do not apply skill folder naming or companion-file rules to agent files.

## Instructions

- Shared Masse instructions are plugin rules: `.mdc` files with `description` and `alwaysApply: true` front matter (or `globs` for file-pattern rules). Copilot CLI ignores rule files without front matter. Validate matching patterns and discovery paths where applicable.
- Keep always-applicable rules concise and actionable. Keep repository/domain rules local and link to their owners instead of copying shared material.
- Check interaction with other active instructions; do not rely on an invented precedence rule to resolve contradictions.

## Prompts

- Ship shared Masse prompts as plugin slash commands in `com.github.copilot/commands/masse-<name>.md`. VS Code and Copilot CLI both load them, and the file name minus `.md` becomes the command (for example `/masse-new-adr`), so the prefix keeps shared commands apart from personal and repository prompts. Do not use the `.prompt.md` suffix there; it would become part of the command name.
- Give every command a `description` and, when it takes input, an `argument-hint`. Host-specific variables such as VS Code's `${input:...}` are not portable; describe the input the command expects in the body instead.
- Validate referenced agent or skill names.
- State the requested outcome, required inputs, and approval boundaries. Reference existing workflows instead of embedding a second version.
- Check example invocations and unresolved placeholders. Do not describe a prompt as automatically active guidance.

## MCP configuration examples

- Validate the configuration against the target client's supported schema, transport, endpoint or command, and tool-selection syntax. Do not assume one client's configuration can be copied unchanged to another.
- Keep credentials, tokens, and user-specific paths out of shared examples. Use documented placeholders or supported secret references without emitting existing secret values.
- Prefer the narrowest capabilities needed and review any startup command or external endpoint. Authoring an example does not authorize installing or executing a server, authenticating, or changing a live user configuration.
- Explain the merge/consumption step. Preserve unrelated servers and settings; do not replace a user's whole configuration to add one entry.

## Skill structure and template

Put shared Masse skills in the shared plugin repository under `skills/masse-<foldername>`, repository-specific skills under that repository's `.github/skills/<foldername>`, and personal skills under `<copilot home>/skills/<foldername>`. Each skill folder contains the following files; the README exception in [Skills](#skills) applies only to local or personal skills:
- `SKILL.md` with YAML frontmatter and the full skill guidance
- `README.md` with a short summary and a pointer to `SKILL.md`

The following template is for skills only; use the target host's format for agents, instructions, prompts, and MCP configuration.

```markdown
---
name: yourskillname
description: Short description of the skill's purpose.
---

# Your Skill Name

Use this skill when ...

## Goal

...

## When to use this skill

...

## Required checks

...

## Recommended process

...

## Do not

...
```
