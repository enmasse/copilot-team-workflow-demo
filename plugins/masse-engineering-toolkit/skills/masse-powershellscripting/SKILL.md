---
name: masse-powershellscripting
description: Write and run safe, simple PowerShell commands for this workspace, including file checks, builds, tests, and small text transformations, and structure and document repository PowerShell scripts and modules.
---

# PowerShell Scripting

Use this skill before running PowerShell in this workspace.

Write automated tests for PowerShell scripts and modules only with [Pester](../masse-pester/SKILL.md); do not use ad hoc test scripts or another test framework. Pester owns PowerShell test discovery, fixtures, scoped mocks, and isolation. Use [Masse .NET Testing](../masse-dotnettesting/SKILL.md) for .NET runner/framework guidance. This skill retains ownership of shell and command safety.

## Goal

Produce commands that are short, deterministic, and easy to verify. Prefer the existing file-editing tools for source changes.

## When to use this skill

Use it when you need to:
- run `dotnet build` or `dotnet test`
- inspect files, processes, or command output
- make a small text replacement that the file-editing tools cannot safely express
- diagnose a failed PowerShell command
- add or change PowerShell scripts and modules that the repository keeps, such as pipeline tooling

## Command rules

1. Keep the command on one logical line. Separate statements with `;`.
2. Quote paths that contain spaces.
3. Use single-quoted literal strings unless expansion is required.
4. Avoid here-strings, nested quotes, and long replacement blocks.
5. Do not chain many replacements into one command.
6. After a script edits a file, read the changed lines and confirm the result.
7. Stop after one failed script instead of rewriting a larger script.
8. Confirm the working directory and selected shell. Use only syntax supported by that shell; for example, avoid `&&` or `||` when Windows PowerShell is selected.
9. Check `$LASTEXITCODE` immediately after each native command such as `git` or `dotnet`, before another native command overwrites it. Use `-ErrorAction Stop` for cmdlets where failure must stop the workflow; it does not replace native exit-code checks.
10. Confirm the intended target before commands that delete files, modify databases, or provision resources. Keep inspection read-only, do not emit secrets, and do not hide validation failures behind later successful commands.

## Preferred tools

- Prefer dedicated file-reading, search, build, and test tools when available; use the terminal only for operations those tools cannot perform.
- Use the file-editing tools for code changes.
- Use PowerShell for remaining command-line operations, including Git diff checks and directory inventories excluded from workspace search.
- Use a script only when the edit is mechanical and too repetitive for a normal edit.

## Safe command shapes

The .NET example assumes an SDK-style project using VSTest command syntax. Inspect the actual runner before choosing project/filter options; use the .NET testing owner for other modes.

```powershell
dotnet test tests/MyApi.Tests/MyApi.Tests.csproj --filter FullyQualifiedName~Orders --nologo; if ($LASTEXITCODE -ne 0) { throw 'Orders API tests failed.' }
Get-Content -Path 'src/MyApi/Dto/OrderDto.cs' -TotalCount 20
(Get-Content -Path 'file.cs' -Raw).Contains('OldText')
```

## Repository scripts and modules

These rules apply to PowerShell files committed to a repository, not to one-off agent commands. Follow an explicit repository convention when one exists.

- Put functions that several scripts share in a script module with a `.psd1` manifest. List the public functions explicitly in `FunctionsToExport` and keep helpers private. Do not share functions by dot-sourcing `.ps1` files, which loads every function and variable into the caller's scope.
- Keep pipeline and command-line entry points as thin scripts. Load the module relative to the script, for example `Import-Module (Join-Path $PSScriptRoot 'MyModule\MyModule.psd1') -Force`, so the entry point does not depend on the working directory or an installed module path.
- Give every entry script and exported function comment-based help with `.SYNOPSIS`, `.DESCRIPTION`, `.PARAMETER` for each parameter, and at least one `.EXAMPLE`. Describe the side effects, the environment variables and settings the script reads or writes, and how it reports failure, for example whether it throws to block a deployment. Do not put secrets or real environment names in examples.
- After moving functions into a module, update their tests to import the manifest. See [Pester](../masse-pester/SKILL.md) for module-scoped test doubles.

## Do not

- Embed a multi-line C# block inside a PowerShell here-string.
- Use a script to rewrite a mapper, DTO, or test when a normal edit can do it.
- Assume a cancelled or failed command changed nothing. Read the file before retrying.
- Hide errors with broad `try/catch` blocks or `-ErrorAction SilentlyContinue` unless the task explicitly asks for that.
