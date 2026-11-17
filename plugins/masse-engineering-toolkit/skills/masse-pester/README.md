# Pester Skill

Framework-specific guidance for writing, debugging, and executing PowerShell tests for scripts, modules, installers, and pipeline tooling.

Covers discovery versus execution, module/class loading, scoped mocks and invocation checks, Pester 5 mock fallthrough, TestDrive and process-state isolation, cleanup, and test/CI failure propagation. Requires inspection of the actual PowerShell/Pester versions rather than assuming latest-version APIs.

See [SKILL.md](SKILL.md) for the workflow and a validation example. Command safety remains with [PowerShell Scripting](../masse-powershellscripting/SKILL.md); shared AAA and interaction-verification principles remain with [Software Testing](../masse-softwaretesting/SKILL.md).

Distributed through the shared Masse plugin. Installing guidance does not install Pester, change execution policy, run tests, or authorize writes to live profiles or shared systems.
