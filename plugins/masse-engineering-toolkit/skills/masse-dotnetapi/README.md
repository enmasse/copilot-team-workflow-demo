# .NET API

Masse entry point for ASP.NET Core endpoint implementation and review, with thin domain-grouped controllers/minimal APIs and explicit HTTP/OpenAPI contracts. Shared failure mappings are traced across affected read and write endpoints, with pipeline verification owned by the .NET testing skill.

[SKILL.md](SKILL.md) reuses upstream .NET framework guidance. Read [DOTNETAPIGUIDE.md](DOTNETAPIGUIDE.md) only for FluentValidation or outgoing HTTP resilience work; it preserves safe retries, cancellation, dependency lifetimes, and existing contracts without requiring a package bundle.

Architecture decisions, shared test design, and .NET test execution remain with their respective skills. The Masse plugin distributes this skill and its guide, not external skills or application dependencies.
