---
name: masse-conventionalcommits
description: Write and review git commit messages that follow Conventional Commits 1.0.0 and the Masse commit validation rules, including type choice, GitHub issue scope, breaking changes, and semantic version impact.
---

# Conventional Commits

Use this skill when writing, reviewing, or fixing git commit messages, squash or merge commit messages, or pull request titles that become commit messages in Masse repositories.

## Goal

Produce commit messages that follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/), pass Masse commit validation, and give the correct semantic version bump.

## When to use this skill

- Writing a commit message for staged changes.
- Reviewing or rewording existing commit messages before a pull request.
- Choosing between types, such as `fix` versus `refactor`, or deciding whether a change is breaking.
- Explaining why a commit message failed the `commit-msg` hook or pipeline validation.

Only create commits when the user explicitly asks for one.

## Message format

```text
<type>[(<scope>)][!]: <description>

[optional body]

[optional footer(s)]
```

- Header: type, optional scope in parentheses, optional `!`, a colon and a space, then the description.
- Body: starts after one blank line; free-form paragraphs explaining what and why.
- Footers: start after one blank line; `Token: value` or `Token #value`, using `-` instead of spaces in tokens, for example `Reviewed-by: Name` or `Co-authored-by: Name <email>`. `BREAKING CHANGE` is the only token that may contain a space.

## Masse rules

Masse validation is stricter than the specification. It is enforced by the team's commit-msg hook and pipeline validation. Repository instructions may add rules but cannot loosen pipeline validation.

### Allowed types

| Type | Use for | Version bump |
| --- | --- | --- |
| `feat` | New user-facing feature or capability | Minor |
| `fix` | Bug fix for users | Patch |
| `refactor` | Production code change that neither fixes a bug nor adds a feature, including performance work | Patch |
| `style` | Formatting or whitespace only; no behavior change | Patch |
| `docs` | Documentation only | Patch |
| `chore` | Dependency updates, tooling, and maintenance with no production behavior change | Patch |
| `ci` | Pipelines, CI/CD, and DevOps scripts | None |
| `test` | Adding or changing tests only | None |

Any breaking change (`!`) is a major bump, whatever the type.

Do not use other common types, such as `build`, `perf`, or `revert`; Masse validation rejects them. Use `chore` for build changes, `refactor` for performance changes, and `fix` or the original type for reverts.

### Scope

- Use the GitHub issue number as the scope, for example `feat(123): add shared Copilot material`.
- Find the number from the branch name (for example `feature/123-...`), the user, or the linked GitHub Issue. Ask the user if no issue number is known; omit the scope only when the change genuinely has no issue.
- Do not use a component name as scope unless the repository's own instructions say otherwise.

### Description

- Start with a lowercase letter and use the imperative present tense: `add`, `fix`, `remove`, not `Added` or `Fixes`.
- Describe the change, not the activity: `allow leading whitespace in commit messages`, not `update script`.
- Do not end with a period. Keep the header short, ideally 72 characters or fewer.

### Breaking changes

- Mark a breaking change with `!` before the colon, for example `feat(123456)!: remove v1 order endpoint`.
- Masse version calculation only detects `!`. A `BREAKING CHANGE:` footer alone does not trigger a major bump, so always use `!`; add a `BREAKING CHANGE:` footer as well when consumers need migration details.
- A change is breaking when existing consumers must change, such as removed or renamed public APIs, changed contracts or response shapes, removed configuration, or incompatible schema changes.

## Recommended process

1. Inspect the change with `git --no-pager diff --staged` (or the relevant diff) and read repository instructions for overrides.
2. Choose the type from the primary intent. If the change mixes unrelated intents, suggest splitting it into separate commits.
3. Determine the GitHub issue-number scope.
4. Decide whether the change is breaking.
5. Write the header, then add a body only when the why is not obvious from the header.
6. Add required footers, such as a `Co-authored-by` trailer.
7. Validate the header against the rules above before committing.

## Examples

```text
feat(289204): remove mapping of notes to D365 order data
fix(614303): allow leading whitespace for commit messages
ci(731678): avoid building the same projects multiple times
chore(604330): update C# dependencies
docs: add information about integration testing
refactor(447056): cache supplier lookups to reduce response time
```

Breaking change with body and footer:

```text
feat(123456)!: remove v1 order endpoint

Clients must call /api/v2/orders instead.

BREAKING CHANGE: GET /api/v1/orders has been removed.
```

Invalid headers and corrections:

| Invalid | Problem | Valid |
| --- | --- | --- |
| `Added new endpoint` | No type | `feat(123456): add order export endpoint` |
| `feat(123456) add endpoint` | Missing colon | `feat(123456): add order export endpoint` |
| `perf(123456): faster lookup` | Type not allowed in Masse | `refactor(123456): speed up supplier lookup` |
| `fix(123456): Fixed crash.` | Past tense, capitalized, period | `fix(123456): prevent crash on empty order` |
| `feat(123456): remove v1 API` with only a `BREAKING CHANGE` footer | `!` missing | `feat(123456)!: remove v1 API` |

## Do not

- Commit, amend, or rewrite history unless the user explicitly asks.
- Use types outside the allowed list.
- Combine unrelated changes under one type.
- Use `fix` for changes that do not fix user-facing behavior, or `chore` to hide production behavior changes.
- Rely on a `BREAKING CHANGE` footer without `!`.
