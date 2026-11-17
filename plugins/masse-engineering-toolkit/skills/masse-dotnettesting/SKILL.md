---
name: masse-dotnettesting
description: Write, debug, and run Masse .NET tests with the existing framework, runner, fixtures, and licensing constraints, reusing upstream .NET skills for platform-specific mechanics.
---

# Masse .NET Testing

Use this skill when adding, changing, troubleshooting, or executing .NET unit and integration tests. It is the Masse entry point, not another implementation of every test framework.

## Ownership and reuse

- Read repository instructions and accepted decisions first. Preserve existing MSTest, xUnit, NUnit, mocking, assertion, fixture, and test-host choices.
- Use [Software Testing](../masse-softwaretesting/SKILL.md) for test-level choices, TDD, [AAA](../masse-softwaretesting/SKILL.md#arrange-act-assert), and [interaction verification](../masse-softwaretesting/SKILL.md#mocks-and-interaction-verification). Keep those shared rules there.
- Apply the shared instructions for namespaces, clocks, and logger dependencies, and [C# Style](../masse-csharpstyle/SKILL.md) for C# conventions.
- Use [Entity Framework](../masse-entityframework/SKILL.md) for database-provider fidelity and migrations; [Azure SDK](../masse-azuresdk/SKILL.md) for SDK test seams; [Playwright](../masse-playwright/SKILL.md) for browser/API journeys; and [Pester](../masse-pester/SKILL.md) for PowerShell tests.
- Use [.NET API](../masse-dotnetapi/SKILL.md) and its optional [integration guide](../masse-dotnetapi/DOTNETAPIGUIDE.md) for focused validator and HTTP-resilience checks rather than duplicating those integration rules here.
- Framework selection belongs in the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md), not in an implementation example. The MSTest/Moq starting points do not authorize converting an xUnit/NSubstitute repository or replacing a legacy test stack.

Use the following upstream skills when available, or read their linked guidance as a reference. The Masse plugin does not install them; do not claim an unavailable skill was invoked.

| Need | Existing owner |
| --- | --- |
| Run tests, select compatible commands/filters, collect runner diagnostics | [run-tests](https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills/run-tests) |
| Identify platform/framework or resolve conflicting runner settings | [platform-detection](https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills/platform-detection) |
| Correct MSTest assertions, data cases, lifecycle, and analyzer issues | [writing-mstest-tests](https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills/writing-mstest-tests) |

Preserve repository conventions and Masse's shared rules when applying upstream examples. Do not copy their default package versions, test names, fixture layout, or migration suggestions into an existing suite without a relevant requirement. If upstream guidance is inaccessible, use installed-framework documentation and representative repository tests, and report the gap.

## Inspect the actual test stack

1. Locate the relevant production/test projects, solution, `global.json`, imported build/package settings, runsettings, scripts, and CI commands. Include `packages.config` for classic projects.
2. Resolve effective framework, adapter/runner, assertion, mocking, and helper versions. SDK selection, test framework, executed platform, and `dotnet test` command mode are different facts; a package name alone may not identify the runner.
3. Read representative fixtures, global usings, builders, test-host overrides, initialization/cleanup, categories, and parallelization rules. Reuse shared Masse/repository test helpers where suitable.
4. Identify external dependencies and execution side effects, including test-host startup, hosted services, database setup, credentials, generated files, and report publication. A test named "unit" is not necessarily isolated.

Do not install or upgrade packages merely to use an assertion or command from current documentation. Preserve explicit licensing bounds, including approved FluentAssertions versions; historical adoption is not license approval.

## Authoring within the existing suite

- Put the regression or new behavior at its owning boundary, using the existing fixture and naming conventions. Prefer a small explicit case over a new test harness.
- Match assertion APIs to installed versions and verify expected/actual order, exact versus derived exception semantics, collection ordering, and contract-sensitive values. Do not derive expected wire values using the same production transformation being tested.
- With MSTest versions that provide them, follow the analyzer guidance to use `Assert` instead of `StringAssert` ([MSTEST0046](https://learn.microsoft.com/dotnet/core/testing/mstest-analyzers/mstest0046)) and `CollectionAssert` ([MSTEST0068](https://learn.microsoft.com/dotnet/core/testing/mstest-analyzers/mstest0068)) in new and changed tests, for example `Assert.AreSequenceEqual` and `Assert.Contains`. Check the reversed argument order of `Assert.Contains(item, collection)` and use `SequenceOrder.InAnyOrder` for equivalence. Do not mass-convert unrelated existing tests without an agreed scope.
- Use the framework's existing parameterized-test facility for independent inputs; ensure each case is discoverable and its failure identifies the input. Avoid nondeterministic case generation or shared mutable case objects.
- Await asynchronous tests and exception assertions. Do not use `async void`, blocking waits, or an unawaited assertion. Respect framework test/hook signatures and version-specific cancellation support rather than adding unsupported parameters.
- Use test-owned cancellation sources and controllable tasks where needed to exercise cancellation/completion ordering. Follow Software Testing for the behavior to verify; do not rely on sleeps or a test timeout to establish propagation.
- Keep mutable fixtures, environment variables, static state, files, ports, and test data isolated. Dispose test-owned resources through supported lifecycle hooks, including failure paths; do not disable parallelism suite-wide merely to hide interference.
- Calling a controller action directly bypasses routing, model binding, filters, and middleware. When behavior depends on that pipeline, such as an exception filter, cover the wiring with at least one in-process HTTP test, and confirm the test fails when the filter or registration is removed.
- Use the existing HTTP/test-host and persistence seams. Confirm test configuration before starting a host or database, and keep real-provider tests separate from mocked orchestration checks. Do not provision resources, migrate a shared database, or call production as an ordinary test fallback.
- Preserve intentional legacy/domain expectations. A failing assertion is not authorization to weaken the contract, accept a new snapshot, or make a required production dependency optional.

## Interaction mocks

- Apply the shared [interaction-verification rules](../masse-softwaretesting/SKILL.md#mocks-and-interaction-verification) with the repository's existing framework.
- In Moq, use `new Mock<IDependency>(MockBehavior.Strict)` or the existing strict `MockRepository` pattern; see [Moq's behavior options](https://github.com/devlooped/moq/wiki/Quickstart#customizing-mock-behavior). Strictness does not prove a setup was called: verify required arguments/counts explicitly, for example `Verify(..., Times.Once())`.
- Use `VerifyAll()` or `VerifyNoOtherCalls()` only when every setup or the absence of other calls is contractual, not for incidental logging/internal rearrangements. Do not assume NSubstitute or another framework has Moq's strict-mode semantics or switch frameworks to obtain them.

## Execution and handoff

1. Select the smallest affected test scope with the repository-compatible runner and filters. Reuse upstream runner guidance instead of maintaining another command/flag matrix here.
2. Build as required by that runner; do not add `--no-build` against stale outputs or perform a redundant separate build by default. Dependency restoration follows the repository workflow and actual missing prerequisites.
3. Confirm that the intended cases actually executed. Discovery/listing, zero selected tests, an all-skipped run, or a stale result file is not a passing regression check.
4. Distinguish restore/build, discovery, test, and infrastructure failures. Preserve the runner's failure propagation and inspect actionable diagnostics before broadening execution or changing retries.
5. Report the actual executed scope and relevant skipped/blocked integration, provider, or environment checks. A mocked service test does not establish deployed identity, SQL translation, or end-to-end correctness.

## References

- [Microsoft .NET testing skills](https://github.com/dotnet/skills/tree/main/plugins/dotnet-test/skills)
- [.NET unit-testing guidance](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)

External references supply framework mechanics, not permission to migrate frameworks, change licensing constraints, run shared-environment tests, or install external skills.
