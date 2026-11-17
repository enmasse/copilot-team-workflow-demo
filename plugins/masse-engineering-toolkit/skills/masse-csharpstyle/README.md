# C# Style

Use `masse-csharpstyle` when writing or reviewing C# in Masse repositories.

[STYLEGUIDE.md](STYLEGUIDE.md) owns the conventions and examples for expression-body layout, multiline parameters and arguments, record declarations, tuples, guards, and contract documentation. It also recommends [at most 500 physical lines per hand-written C# source file](STYLEGUIDE.md#source-file-length) for reviewable diffs, without claiming this is an Azure DevOps truncation threshold.

For .NET projects, it recommends treating warnings as errors, with only the explicit NuGet audit warning exceptions `NU1901;NU1902;NU1903;NU1904` configured through `WarningsNotAsErrors`.

Strongly discourages null-forgiving `!` in production code, allowing only explained, established non-null invariants the compiler cannot prove. The [null-handling guidance](STYLEGUIDE.md#null-handling-branching-and-guards) covers preserving source guarantees through intermediate types and nullable-flow attributes such as `NotNullIfNotNull`, with compiler-checked call sites and runtime coverage. Annotations do not replace validation, and a green warning-as-error build does not justify a suppression. Unit-test use must not obscure the behavior under test.

[SKILL.md](SKILL.md) explains scoped application and repository exceptions. The styleguide also owns control-flow and optional-callback conventions; read [ASYNCGUIDE.md](ASYNCGUIDE.md) only for scheduling/task consumption, forwarding/await boundaries, and async names/token propagation. Architectural decisions, including C# assembly visibility and public-surface compatibility, remain with [Software Architecture](../masse-softwarearchitecture/SKILL.md); behavior-preserving refactoring uses [Code Simplifier](../masse-codesimplifier/SKILL.md).

[assets/.editorconfig](assets/.editorconfig) is a reusable repository template for portable C# formatting, Roslyn style/naming preferences, and MSTest assertion analyzer preferences. The skill recommends adoption where useful and describes how to copy or merge it without overwriting repository exceptions or silently changing inherited settings.

The Masse plugin distributes this skill, guide, and template. Installing the template in a consuming repository is a separate, explicitly scoped change; skill updates do not overwrite adopted copies. The template is not universally activated from the user profile, and distribution does not enable new build or CI enforcement. Manually review guide conventions not enforced by the repository's formatter.
