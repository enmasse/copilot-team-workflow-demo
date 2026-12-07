---
name: masse-skillcreator
description: Create and refine Copilot customizations (skills, agents, instructions, prompts, and MCP configuration), check ownership and overlap, and prepare shared Masse changes for review.
---

# Copilot Customization Creator

Use this skill when the user wants to create, edit, validate, or reorganize GitHub Copilot skills, custom agents, instructions, prompts, or MCP configuration examples. The plugin invocation name is `masse-skillcreator`; the former `skillcreator` name was renamed to use the shared Masse namespace.

## Goal

Produce focused, nonredundant customizations that are internally consistent, compatible with related guidance, and maintained at the correct repository-local, personal, or shared Masse scope.

## When to use this skill

Use it when you need to:
- choose the right customization format for a recurring need
- create or improve a skill, agent, instruction file, prompt, or MCP configuration example
- review overlap, contradictions, ownership, or distribution of existing customizations
- prepare shared Masse customization changes for review

This skill covers customization authoring and maintenance, not general developer-tool implementation, MCP server implementation, or installing external integrations. Use relevant specialized guidance for those tasks.

## Choose the right format

| Need | Format | Shared Masse source |
| --- | --- | --- |
| Task-specific knowledge and a reusable workflow | Skill | `skills/masse-<foldername>/SKILL.md` and `README.md` |
| A distinct role with tool restrictions, boundaries, or handoff behavior | Custom agent | `com.github.copilot/agents/masse-*.agent.md` |
| Rules that apply whenever matching work is performed | Instructions (plugin rules) | `com.github.copilot/rules/*.mdc` |
| An explicitly invoked task with user-supplied inputs | Prompt (plugin slash command) | `com.github.copilot/commands/masse-<name>.md` |
| Connection settings for an existing external tool provider | MCP configuration example | `mcp/` |

- Reuse or extend an existing owner before adding another file or format. A prompt can invoke a skill, and an agent can use it without copying its workflow.
- Do not put an always-applicable rule only in an optionally activated skill. Keep concise rules in instructions and link to detailed guidance where appropriate.
- Establish the target host before choosing metadata, tool names, and installation paths. Copilot CLI, the GitHub Copilot app, and VS Code do not necessarily load the same formats or locations. Verify current host documentation and repository examples; do not invent schema fields or promise unsupported discovery.

## Investigate before creating or changing a customization

- Read applicable repository instructions and approved decisions. Inventory relevant customizations in the consuming repository, shared material in the shared plugin repository, and the session's available user-level or plugin customizations. Inspect names and descriptions first, then read the full guidance of relevant candidates; matching names alone do not establish overlap.
- Compare activation, responsibilities, workflows, constraints, tool permissions, and examples across formats. Prefer reusing or extending an existing customization when it already owns the requested behavior. Create a separate one only when it has a distinct responsibility or scope, and explain that distinction.
- Check for contradictions within the proposed customization and between it, its companion documentation, related customizations, shared instructions, and applicable repository rules. Check whether apparently conflicting rules apply in different contexts before treating them as contradictions.
- Keep each shared rule with its owner and reference it instead of copying it. Make scope and exceptions explicit; customizations must not silently override repository instructions or approved decisions.
- Resolve contradictions introduced by the change before handoff. If existing requirements conflict and the intended behavior is unclear, ask the user rather than choosing a rule arbitrarily or changing unrelated skills.
- Report which relevant sources were checked and any unavailable material. Do not claim the redundancy or consistency review is complete when a required source could not be inspected.

## Choose repository-local, personal, or shared global scope

- **Local:** Repository-specific customizations belong in the consuming repository's supported locations, such as `.github/skills/<foldername>` for skills. Verify the target host's paths for other formats and follow the repository's contribution process.
- **Personal:** User-specific workflows and preferences may be authored in the target host's supported user-level locations without becoming shared Masse policy or a shared plugin repository PR. For CLI skills, this is `<copilot home>/skills/<foldername>`, where Copilot home is `$env:COPILOT_HOME` when set, otherwise `~/.copilot`. Inspect existing targets first; do not overwrite an installed shared or plugin-owned customization with a personal variant of the same name.
- **Global (shared Masse):** Customizations intended for team-wide reuse across Masse repositories belong in the appropriate plugin folder and must be submitted through a pull request to the shared plugin repository. Do not create shared source only in a user profile or duplicate it across consuming repositories.
- Establish the intended scope before writing files. If it is unclear whether the behavior is repository-specific, personal, or shared, ask the user. Keep repository and domain assumptions local rather than generalizing them into global requirements.
- For a shared customization, inspect the shared plugin repository and its contribution instructions, make the change in an authorized checkout of the shared plugin repository, and open a PR or update the existing PR carrying that work when authorized. If working in another repository, do not place shared source files there as a substitute.
- The PR description must explain the customization's purpose and shared scope, the reuse/overlap investigation, how contradictions were resolved, and validation performed. Use the repository's GitHub pull-request workflow and required checks.
- Respect explicit permissions for commits, pushes, and branch changes. An authoring request does not itself authorize publication. If access, tooling, or permission prevents the PR, report the blocker and distinguish a local draft from shared delivery. Shared delivery is not complete until the PR exists.
- User-level installation is a separate consumption step, not the source of truth or a substitute for review. After merge, follow the consumption guidance when installation is requested. The Masse plugin distributes skills, agents, rules, and slash commands; templates and MCP examples require the documented separate steps. Neither workflow authorizes overwriting unrelated or externally owned customizations.

## Onboarding and consumption documentation

- When a customization change affects installation, updates, configuration, or discovery, check that the relevant onboarding and consumption information is still accurate. For shared Masse material, check the consumption guidance and Masse onboarding. Verify links, supported hosts, source locations, and installation/update steps against the owning documentation and plugin packaging.
- Update affected information when necessary and authorized, preserving unrelated content. Keep onboarding concise and link to the owning consumption guide rather than duplicating commands or rules. Do not expand this check into an unrelated onboarding or developer-tool audit.
- Link onboarding to stable, merged documentation, normally `main`, rather than a feature branch. Do not describe proposed PR changes as already available; identify documentation updates that must wait for merge.
- A source-authoring request does not automatically authorize live wiki edits. When authorized, read the current page, preserve concurrent changes using its ETag, and read back the result. If documentation is inaccessible or an update requires permission, report the gap and required action instead of claiming the information is current.

## Load the relevant format guidance

Before authoring or reviewing a customization, read the matching section of [FORMATGUIDE.md](FORMATGUIDE.md). For mixed-format work, read each applicable section; unrelated formats need not be loaded.

| Format | Required reference |
| --- | --- |
| Skills | [Skill checks](FORMATGUIDE.md#skills), plus the [template](FORMATGUIDE.md#skill-structure-and-template) when creating one |
| Custom agents | [Agent checks](FORMATGUIDE.md#custom-agents) |
| Instructions | [Instruction checks](FORMATGUIDE.md#instructions) |
| Prompts | [Prompt checks](FORMATGUIDE.md#prompts) |
| MCP configuration examples | [MCP checks](FORMATGUIDE.md#mcp-configuration-examples) |

Format guidance does not authorize installation, live configuration changes, credential use, or execution. Keep secrets out of shared material and preserve unrelated user configuration.

## Reviewing and validating changes

- Inventory repository-owned customizations and read applicable repository instructions before editing. Do not modify externally installed customizations as part of a repository review.
- Preserve user-authored requirements and established conventions; identify concrete contradictions, unsafe advice, or missing safeguards rather than rewriting for style alone.
- Keep companion documentation aligned with changes in scope or workflow. Verify local links, examples, references, metadata, and the final diff using the checks for each format.
- Trace references before renaming or moving a customization, including prompts, agents, rules, plugin and marketplace manifests, tests, and consumption documentation. Plugin updates replace plugin-owned files and remove deleted ones, but renames change the names users invoke. Document renames and removals in the consumption guidance and bump the plugin version: major when a skill, slash command, rule, or agent is removed or renamed, at least minor when one is added.
- Run the repository's customization checks; the shared plugin repository may require its own validation tests. If plugin packaging changes, install the plugin from a local path into an isolated temporary `COPILOT_HOME`, not the live user profile.
- Where supported and authorized, verify discovery or activation in the intended host and that the customization invokes the expected workflow. Static metadata checks alone do not prove runtime loading; report any verification gaps. Do not execute live MCP operations merely to validate an example.
- For documentation-only changes, do not run unrelated application builds or tests.

## Recommended process

1. Identify the need, target host, customization format, and repository-local, personal, or shared scope.
2. Investigate related customizations across formats; choose reuse, extension, or a distinct new owner based on the findings.
3. Resolve scope conflicts and contradictory requirements, asking the user when necessary. Confirm authorization for any publication or installation separately.
4. Author the smallest coherent change with the format-specific metadata, workflow or rules, limitations, and references. Update companion documentation.
5. Validate format, links, examples, consistency, and relevant discovery or activation behavior. Check [affected onboarding and consumption information](#onboarding-and-consumption-documentation). Review the final diff and run required repository checks.
6. Follow the repository's contribution process or personal-authoring workflow. For shared Masse changes, submit through a shared plugin repository PR when authorized; otherwise hand off the local draft with the publication blocker.
7. Report the source changes, reuse/overlap findings, contradictions resolved, checks performed, and any remaining delivery or consumption steps. Do not equate edited source with installed behavior.

## Output style

- Be practical and direct.
- Favor reusable templates over one-off prose.
- Mention validation rules when they matter.
- Keep customizations easy for another agent to apply without extra context.

## Do not

- Apply skill-specific naming or structure requirements to other customization formats.
- Create a customization that tries to cover unrelated tasks or use this workflow for general developer-tool implementation.
- Create redundant guidance without investigating reuse or extension across formats.
- Introduce conflicting guidance or leave a known contradiction unexplained.
- Treat personal guidance as shared Masse policy, or a user-profile installation as shared delivery instead of a shared plugin repository PR.
- Publish, install, authenticate, execute server commands, or overwrite live configuration without the required authorization.
- Claim a customization is available in a host merely because its source file exists.
