---
name: masse-csharpstyle
description: Apply and review Masse C# conventions, control flow, and async implementation mechanics; recommend the bundled EditorConfig template while preserving behavior and repository exceptions.
---

# C# Style

Use this skill when writing, modifying, or reviewing C# code in Masse repositories, including DTOs and service interfaces, or adopting the shared EditorConfig template.

## Goal

Apply consistent, readable C# conventions without changing observable behavior or duplicating architectural guidance.

## Source of truth and scope

- Read [the C# styleguide](STYLEGUIDE.md) before applying the conventions. It owns the concrete C# rules and examples; keep this workflow and its README as pointers rather than copies.
- Read the consuming repository's instructions, formatter/analyzer configuration, and applicable decisions first. Respect explicit repository exceptions; report unresolved conflicts rather than silently changing configuration.
- Apply conventions to new code and code within the agreed change. Do not reformat an entire file, module, or repository merely because it contains other styles.
- Keep shared rules such as string interpolation, MIME constants, and `TimeProvider` with the Masse engineering instructions rather than duplicating them here.
- For async C# work, read the relevant sections of [ASYNCGUIDE.md](ASYNCGUIDE.md): scheduling/task consumption, forwarding/await boundaries, and naming/token propagation. Do not load it for synchronous formatting work.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) for responsibility boundaries, domain models, C# assembly-visibility and public-surface decisions, dependency design, and cancellation/commit trade-offs across components.
- Use [Code Simplifier](../masse-codesimplifier/SKILL.md) for behavior-preserving refactoring and [Entity Framework](../masse-entityframework/SKILL.md) for model and migration changes. Style does not authorize either kind of change outside the agreed scope.

## Workflow

1. Identify the C# files and contracts in scope, applicable repository exceptions, and existing formatting tools. Check whether the repository already has equivalent EditorConfig settings; when useful, recommend the bundled template using the adoption process below.
2. Read the guide and inspect nearby code and consumers before changing a declaration or expression.
3. Apply the smallest coherent style change. Use existing formatter/analyzer support where it can express the rule; review remaining conventions manually rather than adding tooling without a requirement.
4. Preserve evaluation order, short-circuiting, nullability, exception types and timing, cancellation, disposal, and side-effect ordering. Changing a class to a record, a positional record to properties, or an `out` contract to a tuple is not formatting-only.
5. Check references and compatibility before changing signatures, equality, constructors, deconstruction, or serialization/persistence representations. Keep existing contracts unless their change is explicitly in scope.
6. Review the diff for unrelated edits. Run the existing focused formatter/analyzer, build, and tests relevant to C# changes; follow the consuming repository's checks. Documentation-only guide changes need customization checks, not unrelated application builds.

## Repository EditorConfig resource

- [assets/.editorconfig](assets/.editorconfig) is the reusable repository template. It contains portable C# formatting, Roslyn style/naming preferences, and MSTest assertion analyzer preferences.
- Recommend adoption when a repository lacks equivalent settings, but do not make installation a prerequisite for ordinary C# work. Changing repository configuration must be within the user's agreed scope; a recommendation alone does not authorize installation.
- When adoption is requested, inspect the target repository's instructions, existing and inherited `.editorconfig` files, nested overrides, and other formatter settings. The template uses `root = true`, which stops inheritance from parent directories; preserve intentional inherited behavior rather than removing it silently.
- If there is no repository `.editorconfig`, copy the template to the repository root after resolving any conflicts. If one exists, compare and merge the relevant settings, retaining deliberate repository exceptions and unrelated file sections. Do not overwrite the whole file or use a symlink to a user-profile copy.
- Keep the adopted file under the repository's normal version control. Shared-skill updates only update the bundled template; compare later revisions before changing a repository's copy.
- Distinguish distribution from activation: the Masse plugin ships this resource inside the skill folder, not into consuming repositories or the Copilot profile root. A user-profile `.editorconfig` is not a universally discovered configuration.
- The template expresses only part of the guide; manually review semantic conventions and layout rules not enforced by the repository's formatter, including expression-body line breaks and parameter/argument wrapping. Adoption does not itself configure new build or CI enforcement or authorize unrelated source formatting.

## Required checks

- The changed code follows the guide or has an explicit, justified repository exception.
- New and changed source files have been checked against the guide's [file-length recommendation](STYLEGUIDE.md#source-file-length); exceptions and any needed scoped split are reported.
- Comments and XML documentation explain the real contract or non-obvious reason and match the implementation.
- No style rewrite hides failures, discards cancellation, changes a public contract, or edits generated code.
- Nullable-flow attributes match guarantees enforced by the implementation; affected call sites compile without null-forgiving operators or warning suppression. Follow the [null-handling guidance](STYLEGUIDE.md#null-handling-branching-and-guards) for compile-time and runtime checks.
- Validation gaps and tooling limitations are reported without claiming automatic enforcement.

## Do not

- Turn readability preferences into repository-wide mechanical rewrites.
- Introduce abstraction, broad exception handling, or API changes solely to satisfy a style preference.
- Add a generic predicate/action wrapper for ordinary conditional assignments merely to remove `if` statements.
- Treat record conversion, argument guards, or async-body rewrites as behavior-free without checking their semantics.
- Claim the Masse plugin installs repository configuration or enables IDE/build enforcement; it only distributes this skill and its resources.
