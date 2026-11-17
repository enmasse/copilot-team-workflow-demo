---
name: masse-pester
description: Write, debug, and run Pester tests for PowerShell scripts and modules with correct discovery/run lifecycle, scoped mocks, isolated files and state, and reliable failure propagation.
---

# Pester

Use this skill when writing, changing, troubleshooting, or executing PowerShell tests with Pester, including installer, module, and pipeline-tooling checks.

## Ownership and scope

- Read repository instructions and existing tests first. Preserve the required PowerShell/Pester versions, test organization, module-loading conventions, and CI output contracts.
- Use [PowerShell Scripting](../masse-powershellscripting/SKILL.md) for safe commands, shell compatibility, native exit codes, and failure handling.
- Use [Software Testing](../masse-softwaretesting/SKILL.md) for TDD, [AAA](../masse-softwaretesting/SKILL.md#arrange-act-assert), and [interaction verification](../masse-softwaretesting/SKILL.md#mocks-and-interaction-verification). Pester owns the framework-specific mechanics, not another copy of those principles.
- Use [Masse .NET Testing](../masse-dotnettesting/SKILL.md) for C#/.NET suites. Pester does not replace MSTest/xUnit, and an available skill does not authorize migrating an existing test framework.

## Inspect the actual runner and side effects

1. Read `#Requires`, module manifests, loaded/available Pester versions, test files, runner configuration, and CI scripts. A minimum module version is not an exact pin.
2. Check PowerShell edition/version, operating system, module/class initialization, external executables, aliases, and working-directory assumptions.
3. Trace discovery, setup, invocation, cleanup, report paths, and publication. Tests can execute production code or call Azure/Git/network commands before any assertion runs.
4. Confirm isolation and authorization before executing. A test invocation or `-WhatIf` is not proof that setup/imports/child processes cannot mutate real systems.

Repositories commonly declare PowerShell 7.4 and Pester 5.6 minimums in their tests; check the repository's own minimums. The lifecycle and syntax notes below use Pester 5 as the baseline, not a requirement to upgrade every consuming repository. Consult matching documentation for other major versions.

## Discovery, execution, and module loading

- Keep execution setup and operations in `BeforeAll`, `BeforeEach`, `It`, `AfterEach`, or `AfterAll`. Do not run installers, cloud calls, or the operation under test directly in `Describe`/`Context` or at file top level.
- Generate `-ForEach`/`-TestCases` data during discovery, using `BeforeDiscovery` where appropriate. Data created in `BeforeAll` is too late for discovery; pass each row explicitly rather than relying on a loop variable's later value.
- Keep required type definitions and deterministic case generation distinct from execution setup. Preserve a legitimate discovery-time class definition when typed test data requires it; do not move it mechanically and break discovery.
- Import the owning module manifest when it supplies required types or initialization. Do not bypass `.psd1` loading by importing only `.psm1`, or dot-source an operational script with unwanted entry-point side effects merely to expose functions.
- Prefer testing exported behavior. Use `Mock -ModuleName` for commands called inside a script module, with matching module scope for verification. Restrict `InModuleScope` to a justified private boundary inside the test rather than wrapping discovery in it.
- When functions move from dot-sourced scripts into a module, test functions that replace them in the test's script scope no longer intercept calls made inside the module, so the real command runs. Use `Mock -ModuleName`, or replace the private function inside the module's scope, and remove the imported module during cleanup.
- PowerShell classes and assemblies may persist across imports. Use a fresh process for relevant reload-sensitive checks instead of assuming `Remove-Module` or `-Force` clears every type.

## Mocks and assertions

- Mock the external command boundary needed by the scenario, not the function whose behavior is being verified. Use meaningful parameter filters and assert required calls/counts with the installed version's verification API.
- For Pester 5, use `Should -Invoke` with the appropriate `-ModuleName`, `-ParameterFilter`, `-Scope`, `-Times`, and `-Exactly` when exact count is required. A filtered mock alone does not establish that the call occurred or that other arguments were never used.
- For dangerous external commands, provide a rejecting unfiltered mock as well as approved scenario-specific filtered mocks. In Pester 5 an unmatched filtered mock can fall through to the real command; do not assume Moq-style strict behavior or another Pester major version's semantics.
- Verify the actual command-resolution and process boundary. A mock in the current PowerShell session does not automatically intercept a child process, direct .NET call, module-qualified alternate command, or every executable alias.
- Assert relevant output types, values, file contents, and state changes rather than merely that a command completed or a path exists. For copied artifacts, compare intended content as well as presence.
- Distinguish terminating errors, nonterminating error records, warnings, and native nonzero exit codes. A PowerShell mock that throws is not a faithful simulation of every native failure; keep native exit handling with the owning command/helper and test the actual failure contract.
- Preserve success-stream contracts; do not let setup/debug output contaminate returned values. Use suitable case-sensitive or literal assertions when the contract requires exact casing/text rather than relying on default comparison behavior.

## Isolated files, configuration, and cleanup

- Use `$TestDrive` for test-owned file trees and pass its filesystem path to .NET/native code rather than a PowerShell-only `TestDrive:` path.
- Redirect configurable installer/configuration targets into the temporary tree. Never validate an installer by writing to the real user profile, Copilot home, repository checkout, registry, or machine-wide configuration.
- Use fresh per-case files/state or explicitly reset them. TestDrive cleanup is not a transaction that rolls back modifications to items created in a parent setup.
- Restore changed environment variables, locations, preferences, aliases, and module/global state through the existing cleanup hooks, including failure paths. Prefer avoiding global changes and use a separate process when that is the reliable isolation boundary.
- Delete only owned temporary resources and stop only processes created by the test using their known IDs. Do not broaden cleanup to shared directories, processes, cloud resources, or test data.
- Keep live integration checks separate and explicit. A mock-based deployment/CLI test does not establish permissions or the outcome of an actual deployment.

## Running and reporting

1. Select the smallest relevant test file/path or supported filter and inspect setup/import/report side effects first. Do not run all repository tests merely to validate one documentation change.
2. Use the repository's runner configuration and the installed Pester syntax. Do not install/upgrade Pester or change system execution policy solely to match a current-docs example.
3. Preserve CI failure propagation through its supported configuration or an explicit result check. A successful `Invoke-Pester` command or `$LASTEXITCODE` alone is not proof that PowerShell tests passed.
4. Confirm intended tests executed and inspect passed/failed/skipped counts. Discovery-only, zero selected cases, all-skipped runs, and stale reports are not validation.
5. Diagnose discovery/container/setup failures separately from failed assertions. Do not suppress errors, weaken assertions, or mark a failing case skipped to produce a green run.
6. Publish result/coverage files only through the approved workflow; review their target and sensitive content. State actual scope, skipped/blocked checks, and process/platform limitations without claiming live-system coverage.

For example, from the repository root with its compatible Pester version:

```powershell
$result = Invoke-Pester -Path '.\tests' -PassThru; if ($result.Result -ne 'Passed' -or $result.PassedCount -eq 0) { throw 'Expected Pester tests did not pass.' }
```

This checks the repository's tests in an isolated test target; it does not install anything into a live profile.

## References

- [Pester 5 discovery and run](https://pester.dev/docs/v5/usage/discovery-and-run)
- [Pester 5 mocking](https://pester.dev/docs/v5/usage/mocking)
- [Pester 5 module tests](https://pester.dev/docs/v5/usage/modules)
- [Pester 5 TestDrive](https://pester.dev/docs/v5/usage/testdrive)
- [Pester 5 configuration](https://pester.dev/docs/v5/usage/configuration)

Versioned references describe the baseline, not permission to mix major-version APIs or bypass repository requirements.
