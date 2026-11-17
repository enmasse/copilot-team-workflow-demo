# Masse .NET Testing Skill

Masse entry point for writing, debugging, and running .NET unit and integration tests while preserving the repository's framework, fixtures, runner, mocking, and licensing choices.

Reuses upstream `dotnet/skills` for runner/platform and MSTest mechanics rather than maintaining a competing command or API catalog. Shared test-level, TDD, AAA, and interaction-verification rules remain with [Software Testing](../masse-softwaretesting/SKILL.md); Moq-specific setup and verification stay here.

See [SKILL.md](SKILL.md) for stack inspection, isolation, version-compatible assertions, execution checks, and links to the existing framework owners.

Distributed through the shared Masse plugin. External Microsoft skills and application/test packages are not installed; no framework migration or shared-environment execution is authorized by installation.
