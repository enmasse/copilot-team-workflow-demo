# Masse C# styleguide

These conventions apply to new C# code and code within an agreed change. Explicit repository instructions, accepted decisions, and supported framework contracts remain authoritative. Resolve conflicts with existing formatter/analyzer settings instead of silently overriding them or reformatting unrelated code.

This guide owns concrete C# conventions and control flow; [ASYNCGUIDE.md](ASYNCGUIDE.md) owns async implementation mechanics. [Software Architecture](../masse-softwarearchitecture/SKILL.md) owns domain models, dependency boundaries, and consistency trade-offs. Shared Masse engineering instructions continue to own cross-cutting rules such as interpolation, MIME constants, and deterministic clocks.

## Source file length

- Recommend a maximum of 500 physical lines per hand-written C# source file, including comments and blank lines, to keep diffs reviewable.
- Split growing files along cohesive responsibilities or separate types. Preserve behavior and contracts; do not introduce arbitrary partial classes, trivial abstractions, compressed formatting, or remove useful documentation merely to meet the limit.
- Check new and changed files against this recommendation. If an existing file exceeds it, report the exception and propose a scoped split rather than starting an unrelated refactoring. Do not edit generated or externally maintained files to satisfy the recommendation.

The 500-line maximum is a Masse reviewability recommendation, not a documented Azure DevOps truncation threshold or a guarantee of an untruncated diff. Azure DevOps also has [size-based diff limits](https://learn.microsoft.com/en-us/azure/devops/repos/git/review-pull-requests?view=azure-devops#review-changes). Check file length during review; the EditorConfig template does not enforce it.

## Expression-bodied methods

- Prefer expression bodies for methods that only return a single clear expression, including direct task forwarding where the [await-boundary rules](ASYNCGUIDE.md#async-forwarding-and-await-boundaries) permit it.
- Put `=>` at the end of the method header and start the expression on the next indented line, even for a short one-liner. Apply the same layout to expression-bodied local functions.
- Keep block bodies for multiple statements, resource scopes, completion work, or logic that would become a dense expression. Do not apply method layout rules mechanically to lambdas or property accessors.

```csharp
private static string Normalize(string value) =>
    value.Trim();

private Task SaveAsync(
    Entry entry,
    string userId,
    bool refresh,
    CancellationToken cancellationToken) =>
    repository.SaveAsync(
        entry,
        userId,
        refresh,
        cancellationToken);
```

Changing between `async`/`await` and direct task forwarding is a separate semantic decision; preserve exception timing and resource lifetimes.

## Parameters and arguments

- With more than three parameters, put each parameter on its own line, starting after the opening parenthesis. Count optional parameters and `CancellationToken` too.
- With more than three call arguments, put each argument on its own line in the same layout. Keep interface declarations and implementations consistent.
- Three or fewer may remain on one line when readable; wrap long or complex expressions according to the repository's formatter settings.
- Use a descriptive local variable instead of embedding a complex expression in an already long argument list.
- When adjacent primitives are easy to confuse, consider named arguments at call sites. Use existing meaningful types where appropriate; do not introduce wrappers or reshape an API solely to reduce the argument count.

```csharp
await storage.UploadAsync(
    folder: targetFolder,
    fileName: fileName,
    content: content,
    cancellationToken: cancellationToken);
```

## Records and data carriers

- Prefer records for value-oriented, immutable data carriers when their equality and update semantics fit the contract. Do not convert every DTO or EF entity to a record.
- A small positional record may have up to three members. For more than three, use a record body with explicitly declared properties rather than a long positional declaration.
- Prefer `init` for immutable properties and `required` when callers must supply them. Preserve intentional optional fields and defaults; do not make an existing field required merely for consistency.

```csharp
public sealed record ExportSummary(string FileName, long Length);

public sealed record ReportOptions
{
    public required string Title { get; init; }
    public bool IncludeHeader { get; init; }
    public bool IncludeFooter { get; init; }
    public required int PageSize { get; init; }
}
```

Changing a class or positional record can affect equality, constructors, deconstruction, source compatibility, and serialization. Check consumers and boundary representations before making such a change; this is not whitespace cleanup.

## Multiple return values

- Prefer named tuples over `out` parameters for application-owned methods returning a small group of related results.
- Keep established framework `Try...` patterns and required external signatures. Use a meaningful result type when a tuple would obscure domain meaning or carry too many values.
- Do not rewrite an existing public signature without an agreed compatibility change.

```csharp
private static (int Page, int PageSize) GetDefaults() =>
    (Page: 1, PageSize: 50);
```

## Null handling, branching, and guards

- Strongly discourage the null-forgiving operator (`!`) in production code (`src`). Prefer correct nullable contracts, explicit guards, or suitable nullable flow-analysis attributes. A narrow exception is acceptable only when non-nullness is established but the compiler cannot prove it; make that invariant and the reason for suppression explicit. `!` does not validate a value at runtime and must not hide a possible null.
- In unit tests, `!` is acceptable when it does not obscure the behavior being tested or suppress a nullability problem relevant to the assertion.
- Preserve established non-null guarantees through local declarations, tuple elements, collections, and projections. Before adding `!` or a flow-analysis attribute, trace the value's source contract and check whether an intermediate type unnecessarily widened it to nullable; correct that declaration rather than compensating downstream. Keep genuinely optional values nullable. Review new suppressions explicitly: a warning-as-error build cannot detect a nullable warning silenced by `!`.
- Before suppressing a nullable warning at a helper's call site, check whether its signature accurately expresses its null-state contract. Use `System.Diagnostics.CodeAnalysis` attributes when the implementation guarantees the relationship: `[return: NotNullIfNotNull(nameof(input))]` for a result guaranteed non-null when that input is non-null, `[NotNullWhen(true)]` for a nullable argument guaranteed non-null on a true return, or `[MemberNotNull]` for members a method always initializes before returning normally. Do not promise guarantees the implementation does not enforce; annotations inform compiler analysis and do not replace runtime validation.
- Verify nullable-flow contracts with a representative compiler-checked call site (for example assigning a helper result from non-null input to a non-nullable variable) and the existing warning-as-error build. Also test relevant null, empty and non-null runtime cases. Do not add `!`, casts or warning suppression merely to make that check pass.
- Use `??` for a null-only fallback instead of a null-only switch or ternary. Preserve lazy evaluation; `??` must not become an eager helper call.
- Use a ternary for a simple two-value choice. Prefer pattern matching or a switch expression for clearer multi-case selection; avoid nested ternaries and combinations that need mental unpacking.
- Use a guard clause for a simple precondition or no-op when it keeps the happy path clear. Do not force a guard into a switch or force business alternatives into unrelated early returns.
- Use suitable framework argument guards, such as `ArgumentNullException.ThrowIfNull` and `ArgumentOutOfRangeException.ThrowIfNegativeOrZero`, when they match the intended precondition and are available in the target framework.
- Preserve the established exception type, parameter name, diagnostic contract, and validation timing when replacing manual guards. Retain explicit checks when the framework guard would change required behavior.
- Keep ordinary conditional assignments as explicit `if` statements unless a real reusable operation improves readability. A generic predicate/action wrapper is not inherently clearer.

This helper preserves null but guarantees a non-null result for non-null input.
The return annotation lets callers use that guarantee without `!`:

```csharp
using System.Diagnostics.CodeAnalysis;

public static class TextExtensions
{
    [return: NotNullIfNotNull(nameof(input))]
    public static string? EscapeNewlines(this string? input) =>
        input?.Replace("\r", "\\r").Replace("\n", "\\n");
}
```

In a caller or focused test, nullable analysis checks the assignment:

```csharp
string escaped = "first\nsecond".EscapeNewlines();
```

## Exception mapping

- Keep boundary mappings for known failures together and use pattern matching when it makes the alternatives clearer.
- Do not adopt `catch (Exception)` as a blanket style rule. A consolidated catch must preserve existing mapped outcomes, let unexpected failures propagate with their original stack, and propagate caller cancellation as cancellation.
- If an unmapped exception must escape a catch, use `throw;` rather than `throw exception;`. Do not force a switch expression when a switch statement or typed catches preserve the behavior more clearly.
- Do not turn unexpected failures into default results, apparent success, or unrelated validation errors.

## .NET project warnings

- Treat warnings as errors in .NET projects by setting `TreatWarningsAsErrors` to `true`.
- The only intentional exceptions are NuGet audit warnings `NU1901`, `NU1902`, `NU1903`, and `NU1904`, configured through `WarningsNotAsErrors`. Keep this list explicit; do not suppress other warnings or use blanket warning suppression.

```xml
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<WarningsNotAsErrors>NU1901;NU1902;NU1903;NU1904</WarningsNotAsErrors>
```

## Control flow and method bodies

- Make mutually exclusive outcomes explicit with `if`/`else if`/`else` or a pattern-matching `switch`. Prefer switch expressions for value selection and switch statements for branches with multiple statements or side effects; use ordinary `if`/`else` when clearer.
- Keep short guards for invalid input, missing data, and completed no-ops when they clarify preconditions. Preserve the existing failure contract; never manufacture success or silently discard required work.
- A single return is useful when natural, not a goal. Do not introduce nesting or mutable results solely to consolidate returns. Alternative branches may return separately while preserving cleanup, exceptions, and side-effect ordering.
- Extract cohesive, clearly named functions when nesting, large branches, or mixed responsibilities make a method difficult to understand. Preserve resource ownership and avoid fragmentation into trivial helpers.
- Preserve validation timing, lazy evaluation, cancellation, and legacy behavior. Do not mechanically rewrite unrelated code.

## Optional callbacks and no-op defaults

- If an explicitly optional callback intentionally means "do nothing" when absent, consider normalizing it once to a simple noncapturing no-op delegate when this removes repeated guards. Keep `callback?.Invoke(value)` when simpler; do not add a wrapper or framework.
- Preserve lazy argument evaluation: `callback?.Invoke(CreatePayload())` skips payload creation when absent, but calling a no-op with that argument still evaluates it. Keep the guard/null-conditional path when work, side effects, or exception timing would change.
- Preserve invocation count, ordering, lifetime, exceptions, and cancellation. Await async callbacks and use a completed awaitable only for an intentionally absent callback.
- Do not make required callbacks/dependencies optional, remove boundary checks, or discard business operations/audit evidence. Verify absent and supplied behavior, including argument evaluation; this is a readability choice, not a measured performance improvement.

## XML documentation and comments

- Add XML documentation to application-owned public interfaces and their methods, and to public types whose purpose or behavior is not self-evident.
- Describe the contract: purpose, meaningful inputs and results, mutation or enrichment semantics, and important failure or cancellation behavior. Use parameter, return, and exception tags where they add useful information rather than repeating names.
- Explain intentional limitations, such as a tokenless external dependency or a framework-mandated signature. A comment must not excuse discarding an available cancellation token.
- Use implementation comments for the non-obvious reason behind a rule, ordering dependency, legacy constraint, security boundary, or default. Do not narrate straightforward statements.
- Simplify code that can be made clear through naming or structure instead of covering avoidable complexity with comments. Preserve necessary domain explanations even after simplification.

## Applying and checking the guide

Use the [C# Style workflow](SKILL.md) to scope changes, resolve repository exceptions, and select focused checks. The optional [repository EditorConfig template](assets/.editorconfig) provides a machine-readable starting point; follow the workflow's adoption process rather than overwriting repository configuration. Follow existing formatters and analyzers where they can express these conventions; manually review rules they do not enforce. This guide and the Masse plugin do not themselves configure formatting enforcement.
