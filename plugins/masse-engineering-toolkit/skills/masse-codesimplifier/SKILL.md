---
name: masse-codesimplifier
description: Simplify existing code without changing its behavior by removing dead code, flattening control flow, collapsing needless abstractions, and consolidating duplication, verified by builds and tests.
---

# Code Simplifier

Use this skill when the user asks to simplify, clean up, reduce complexity, shorten, or make code easier to read, and the observable behavior must stay the same.

## Goal

Make code smaller and easier to understand while preserving behavior exactly. Every simplification must be justified by a concrete readability or maintenance gain and verified by a build and the relevant tests.

## When to use this skill

Use it when you need to:
- remove dead, unreachable, or unused code
- flatten deeply nested conditionals or loops
- replace hand-written logic with existing framework or library features
- collapse abstractions that add indirection without value
- consolidate duplicated logic inside one project

Do not use it for feature work, bug fixes, performance tuning, or migrations. If a simplification would change behavior, stop and report it instead.

## Required checks

1. Define the scope first: specific files, a class, or a feature. Do not simplify the whole repository at once.
2. Confirm tests cover the code before changing it. If coverage is missing, add characterization tests that pin current behavior first.
3. Check every symbol you remove or rename with find-references, including reflection, serialization, XAML bindings, EF mappings, and DI registrations.
4. Build and run the affected test projects after each group of changes.
5. Preserve public contracts (API DTOs, endpoints, database schema, file formats) unless the user explicitly agrees to change them.
6. Preserve exception behavior, cancellation, side-effect ordering, deferred enumeration, and resource disposal, not only returned values. Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) for domain-boundary decisions and the [C# async guide](../masse-csharpstyle/ASYNCGUIDE.md) for implementation mechanics without broadening the simplification scope.
7. When replacing repeated strings with typed closed sets, follow [typed finite vocabularies](../masse-softwarearchitecture/SKILL.md#typed-finite-vocabularies). Preserve boundary representations and do not broaden the agreed refactor to unrelated strings.
8. For pure async forwarding methods, follow [async forwarding and await boundaries](../masse-csharpstyle/ASYNCGUIDE.md#async-forwarding-and-await-boundaries). Return compatible tasks directly only when validation timing, exception/cancellation behavior, completion work, and resource lifetimes remain correct.
9. For C# changes, use [C# Style](../masse-csharpstyle/SKILL.md) and its [styleguide](../masse-csharpstyle/STYLEGUIDE.md) for concrete language and layout conventions rather than duplicating them here.

## Recommended process

1. Read the target code and its tests. List candidate simplifications with a one-line reason each.
2. Rank candidates by value vs. risk. Start with safe, mechanical changes.
3. Apply one category of change at a time:
   - Dead code: unused members, parameters, usings, commented-out code, unreachable branches.
	 - Control flow and method bodies: follow [the C# conventions](../masse-csharpstyle/STYLEGUIDE.md#control-flow-and-method-bodies) for branching and [expression-bodied methods](../masse-csharpstyle/STYLEGUIDE.md#expression-bodied-methods); use `switch` expressions or pattern matching for type or value dispatch where clearer.
	  - Expressions: remove provably redundant casts, guards, and boolean comparisons to `true`/`false`. Nullable annotations do not enforce runtime non-null values; retain boundary validation unless a real invariant makes it redundant.
   - Built-ins: prefer LINQ, `string.Join`, `TryParse`, `Math`, collection expressions, and target-typed `new` where the codebase already uses them.
	  - Abstractions: remove helpers or wrappers only when they add no cohesive responsibility or meaningful boundary. A single implementation or lack of mocks alone does not justify removing an interface used for ownership, substitution, or dependency direction.
   - Duplication: consolidate repeated logic only when its intent, ownership, and expected changes align and a helper reduces complexity; copy count alone is not sufficient. Preserve intentional cross-project duplication.
4. Build and test after each category. Establish whether a failure is pre-existing; undo only the current simplification edits if their cause is not understood, preserving unrelated user work.
5. Summarize what changed, what was intentionally left alone, and why.

## Rules that override simplification

- Read the consuming repository's instructions and domain documentation first. Documented parity, ownership, or intentional-duplication rules beat elegance.
- Legacy parity beats elegance: logic ported from a legacy source of truth must keep its literal semantics when the repository requires parity, even when it looks redundant or odd. Do not "clean up" parity-driven branches, no-op else paths, or unconditional state changes.
- Do not merge duplication that the repository documents as intentional, for example between a service and a transitional client; keep parity tests instead.
- Do not move business logic into projects documented as schema- or contract-only.
- Never edit generated files: EF migration `*.Designer.cs` files and model snapshots.
- Keep required constructor dependencies (for example loggers) required; tests should inject `NullLogger` unless they verify log output, in which case use a capturing or mock logger.
- Follow the existing style in each file; do not reformat unrelated code.

## Do not

- Change behavior, public contracts, or error messages that callers or tests may depend on.
- Introduce new libraries or abstractions in the name of simplicity.
- Mix simplification with feature changes or bug fixes in the same change set; report bugs you find instead.
- Trade clarity for brevity (dense one-liners, clever LINQ chains, nested ternaries).
- Remove code that looks unused without checking references, reflection, bindings, and configuration.
- Rewrite large files wholesale; prefer small, reviewable edits.

## Output style

- Lead with a short list of the simplifications applied, grouped by category.
- Call out anything deliberately left unchanged (parity, public contract, missing tests).
- Report build and test results.
