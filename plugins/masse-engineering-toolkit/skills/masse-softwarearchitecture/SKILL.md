---
name: masse-softwarearchitecture
description: Design and review software boundaries, domain models, dependency direction, compatibility, and consistency trade-offs; select technologies when a framework choice is genuinely open.
---

# Software Architecture

Use this skill when a change requires decisions about responsibilities across components, domain contracts, dependencies, compatibility, or operational consistency. Routine syntax, test authoring, and endpoint implementation belong to the focused skills below.

## Workflow

1. Establish the behavior, domain vocabulary, invariants, authoritative data, and failure consequences. Read repository instructions, accepted decisions, existing boundaries, and affected consumers.
2. Identify the smallest cohesive owner for each responsibility. Compare a direct implementation with alternatives against concrete requirements, not hypothetical extensibility.
3. Trace contract changes, dependency direction, concurrency, retries, cancellation, and partial failures. Make deployment ordering and recovery expectations explicit where relevant.
4. Implement only the agreed scope. Preserve legacy parity, intentional duplication, representations, and public contracts unless a change is authorized.
5. Use [Software Testing](../masse-softwaretesting/SKILL.md) to verify the affected invariants and boundaries. Report trade-offs, assumptions, remaining risks, and unverified integration behavior.

## Focused guidance

Read only the guidance needed for the task:

| Need | Owner |
| --- | --- |
| Choose a framework/library where the choice is open | [Technology selection guide](TECHNOLOGYGUIDE.md); adoption evidence is not needed for ordinary implementation |
| C# conventions, control flow, callbacks, task consumption, async forwarding and token mechanics | [C# Style](../masse-csharpstyle/SKILL.md) and its conditional references |
| Shared test design, TDD, AAA, and interaction verification | [Software Testing](../masse-softwaretesting/SKILL.md); framework skills own APIs and execution |
| ASP.NET Core endpoints, response metadata, validation and HTTP resilience | [.NET API](../masse-dotnetapi/SKILL.md) |
| Behavior-preserving simplification and dead-code removal | [Code Simplifier](../masse-codesimplifier/SKILL.md) |
| EF Core models, contexts and migrations | [Entity Framework](../masse-entityframework/SKILL.md) |
| .NET Azure clients and workload identity | [Azure SDK](../masse-azuresdk/SKILL.md) |
| React/Vite implementation or browser/API journeys | [React/Vite](../masse-reactvite/SKILL.md) or [Playwright](../masse-playwright/SKILL.md) |

Use the consuming repository's UI stack; do not infer Avalonia, WinUI, React, or any other default from an installed skill. Background workflows need no UI layer. Selection guidance does not authorize dependency installation, migrations, or unrelated cleanup.

## Responsibilities and dependencies

For lasting decisions, first locate the consuming repository's documented architecture-decision format and accepted records. Respect that owner rather than creating a parallel format; ask the user before choosing storage or recording a new decision.

- Apply SOLID proportionately: keep one cohesive responsibility, extend through useful composition, honor substitutable contracts, expose narrow consumer-focused interfaces, and depend on stable abstractions at boundaries.
- Prefer composition for shared behavior/state. Reserve inheritance for a genuine substitutable "is-a" relationship or framework requirement; do not make unrelated DTOs/services inherit technical state merely to share it.
- Introduce interfaces for actual consumer, substitution, or external-boundary testability needs, not every class. A single implementation or lack of mocks does not by itself make an abstraction unnecessary.
- Choose the narrowest C# accessibility that fits real consumers: keep members private where possible, implementation types internal when they have no cross-assembly consumer, and expose public types where another assembly or a framework contract requires them. Do not make every implementation public for dependency injection or tests; register internal implementations behind suitable contracts, and test through supported behavior where practical.
- Distinguish C# assembly visibility from supported product APIs and from HTTP, serialization, persistence, and other external contracts. A public declaration is accessible to other assemblies, but its compatibility promise depends on the product's documented API policy. Before narrowing an existing public type or member, check known consumers and framework use, including reflection, DI, proxy generation, serializers/source generation, and inheritance; local reference searches cannot rule out external consumers. Treat a change that breaks external source or binary consumers as a compatibility change requiring authorization and the applicable versioning or migration plan.
- When visibility is intentional, preserve it with focused contract tests: verify supported public entry points remain available and implementation-only types do not become public accidentally. Use friend-assembly access only when a specific test genuinely needs internal access; it does not replace testing the public behavior.
- Keep orchestration a clear sequence of domain operations. Use small, clearly named, reusable helpers where they separate cohesive technical work; do not hide domain rules, side effects, or failure handling behind generic wrappers or chains of trivial methods.
- Enforce business-critical rules in application/domain components, independent of HTTP/UI entry points. Adapters bind, authorize, delegate, and map transport results; they do not own calculations, lifecycle rules, or transactions.
- Keep commands and queries distinct: queries retrieve/calculate without hidden writes; commands explicitly mutate and return only needed results. This does not require separate handlers or layers for a simple operation.

## Proportionality and foreseeable change

- Follow YAGNI: choose the simplest design meeting current requirements. Avoid speculative frameworks, extension points, configuration, indirection, and premature performance work.
- Localize evidence-backed future changes behind cohesive existing boundaries. Prefer explicit contracts, meaningful names, and tests over a generic plugin system.
- Preserve ownership, deployment ordering, and backward compatibility when shared contracts or persistence evolve. Distinguish safe extensions from breaking changes.
- Extract genuinely complex mixed responsibilities, not every small expression. Do not consolidate intentional duplication or introduce abstraction merely to reduce line count.

## Domain contracts and defensive design

- Use consistent domain terms across types, parameters, messages, tests, and representations. A renamed internal concept must not silently rename a public protocol field.
- Validate untrusted inputs at trust boundaries and enforce invariants at their owner through production guards or constrained types, not only controller validation or debug assertions.
- Reject invalid required data explicitly. Separate programmer errors, expected business outcomes, dependency failures, and cancellation using the established contracts. Never manufacture success through defaults, broad catches, or swallowed failures; preserve approved optional-data fallbacks.
- Keep checks proportionate to demonstrated risk; do not repeatedly validate already-constrained internal values without a separate boundary/invariant.
- Evaluate consequences, not just code shape: duplicate allocation, unsafe reuse, lost concurrent edits, invalid lifecycle transitions, missing audit evidence, and incorrect regulated exports.
- Preserve units, precision, rounding, formatted values, dates/time zones, file formats, and authoritative legacy edge cases. A cleaner generic model is not permission to change domain meaning.
- Give a shared domain default one authoritative owner when DTO initialization, blank-input normalization, and export or other fallbacks implement the same policy. Trace those consumers before centralizing or changing it. Identical literals do not prove identical semantics: preserve intentional display/wire differences and independently owned client contracts rather than coupling them merely to remove duplication.
- Validate before side effects where possible. Review transaction boundaries and partial commits; failed or canceled work is not proof a write/upload was undone. Ask when a domain rule or acceptable failure outcome is unknown.

## Typed finite vocabularies

- Prefer enums or typed closed sets for a small, stable vocabulary shared across producers and control flow. Reuse an existing type and keep implementation-only vocabularies near their owner.
- Keep open-ended external values, runtime identifiers, and free text as strings; use `nameof` only for intentionally symbol-derived names. Do not convert every string into an enum.
- Preserve API, JSON, database, file, and logging representations with explicit mapping where needed. An enum must not silently turn strings into numbers, change names/casing, or renumber persisted values.
- Use `ToString()` only when member names are intentionally stable contract values; renaming then changes the contract. Handle unknown external values deliberately instead of silently accepting undefined values or defaulting to the first member.
- Verify typed behavior and literal boundary representations so renaming a member cannot silently update expected wire values with it.

## Strongly typed primitives and value objects

- Use small domain-named value types selectively when they prevent plausible mistakes or express real invariants, especially interchangeable identifiers or units. Reuse existing types; do not wrap every scalar or introduce a generic wrapper framework.
- State construction preconditions and guaranteed invariants, enforcing them through controlled constructors/factories. Keep operation-specific preconditions and cross-object business outcomes with the operation or aggregate.
- Prefer immutable wrappers, but account for nullability, default structs, `init`/`with`, deserialization, and persistence materialization. Records provide value equality, not automatic validation; no unchecked construction path may silently invalidate a claimed guarantee.
- Avoid implicit primitive-to-wrapper conversions that defeat type distinction. Preserve meaningful precision/text and existing wire/storage/log values through explicit boundary mapping.
- Verify valid/invalid construction, update/materialization paths, and emitted representations. Required production checks must not rely solely on `Debug.Assert`.

## Immutable data and pure transformations

- Prefer immutable DTOs, records, values, and results when their semantics fit. Create updated values rather than mutating shared data; keep mutation local to workflows needing it, such as UI editing, entity tracking, and framework serialization.
- Favor pure transformations, calculations, validation, and business rules with explicit inputs/outputs. Keep I/O, persistence, messaging, logging, and time at identifiable edges.
- Preserve framework contracts and domain readability over functional purity. Do not add monadic abstractions, pipelines, excessive lambdas, or indirection where ordinary named methods are clearer.

## Cancellation and consistency

- Carry caller cancellation through application-owned async contracts to capable I/O, locks, and retry boundaries; accepting a token without forwarding it is incomplete. Keep synchronous work synchronous.
- Review ordering and ownership before overlapping work. Never concurrently use non-thread-safe resources such as one EF Core context; bound fan-out, observe every started operation, and keep it inside its owning lifetime.
- Review idempotency, ambiguous outcomes, retries, and transaction boundaries together. Cancellation or timeout does not prove a remote operation, upload, or allocation was rolled back.
- After writes, follow explicit commit/recovery semantics rather than blindly reporting cancellation and hiding a completed effect. Document deliberately uncancelable critical sections instead of silently discarding the token.
- Propagate caller cancellation as cancellation, not fabricated data or error-level logs. Preserve diagnostics for independent failures/timeouts and document framework-mandated or tokenless dependency limitations.
- Use the [C# async guide](../masse-csharpstyle/ASYNCGUIDE.md) for signatures, forwarding, task consumption, and await-lifetime mechanics; use the relevant implementation skill for other languages and frameworks.

## Change completion

- For any implementation change, check for newly obsolete callers, types/members, compatibility parameters, DI registrations, configuration, branches, and tests. Remove confirmed dead code within the agreed scope rather than retaining it for hypothetical future consumers. This also applies to feature and bug-fix work, not only dedicated simplification.
- An inconclusive reference search is not proof of disuse: account for reflection, serialization, DI, source generation, and external consumers before removing anything.
- Preserve validation timing, per-instance state ownership, resource lifetimes, and public/serialized contracts when extracting helpers or replacing inheritance with composition. Use the relevant implementation/testing skill to build and exercise the affected scope, and report checks that could not run.
