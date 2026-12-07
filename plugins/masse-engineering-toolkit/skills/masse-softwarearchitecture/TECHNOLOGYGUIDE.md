# Technology selection guide

Use this guide to answer **which framework or library fits this problem?**, not to assemble a standard package bundle. It provides starting points for new choices, not migration instructions or a replacement for accepted architecture decisions.

## Selection workflow

1. Define the problem, language, host, required behavior, and operational constraints. First consider whether existing code or built-in framework functionality is sufficient.
2. Read the consuming repository's instructions, dependencies, tests, and applicable accepted decisions, including ADRs. Preserve its established stack unless a requirement and an approved scope justify changing it.
3. If there is no suitable established choice, use the relevant problem category below. Follow an explicit capability-based recommendation where one is given; otherwise choose the option that best fits the actual requirements.
4. Check current support, security advisories, licensing, target-framework compatibility, deployment platform, team ownership, and integration cost before adding a dependency. A historical version pin is not a version recommendation for a new project.
5. Explain the recommendation with its scope and meaningful exceptions. If the options are tied or not comparable, say so and evaluate the actual requirements instead of inventing a winner.
6. Record a lasting decision in the consuming repository's established architecture-decision format when appropriate. Reading this guide does not authorize creating a decision record, choosing a new storage format, replacing dependencies, upgrading pinned versions, or migrating applications.

An available implementation skill is not evidence that its framework is the default. The EF Core recommendation below is based on its capabilities, not the existence of the [Entity Framework skill](../masse-entityframework/SKILL.md), which owns implementation and migration safeguards.

## Problem-oriented starting points

These are recommendations only when the workflow above leaves the choice open.

| Problem | Starting point | Rationale and boundaries |
| --- | --- | --- |
| Select a .NET version for a new project | Latest generally available .NET Long Term Support (LTS) release with its latest servicing patch | Verify the current LTS release against the [official .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet) when creating the project, and select a compatible supported SDK for local development and CI. A Standard Term Support (STS) release or preview is not a substitute. Surface host, dependency, or solution compatibility constraints for an explicit decision. This does not authorize upgrading existing projects. |
| Build an HTTP service in .NET | ASP.NET Core | Preserve existing controller/minimal-API conventions. Do not select a serverless host solely because it also exposes HTTP. |
| Choose relational data access for a new modern .NET service | EF Core rather than Dapper | Capability-based recommendation: integrated schema migrations plus LINQ and direct SQL support cover common use cases otherwise handled with Dapper. See the rationale below. |
| Implement a .NET workload that needs Azure Functions triggers and hosting | Azure Functions isolated worker | Preserve existing hosts; do not rewrite them to match this recommendation. |
| Choose a runner for new .NET automated tests | [MSTest](../masse-dotnettesting/SKILL.md) | Keep the runner already established in the repository. Do not mix runners or convert existing tests to satisfy this recommendation. |
| Test PowerShell scripts and modules | [Pester](../masse-pester/SKILL.md) | Inspect PowerShell/Pester requirements, discovery/run behavior, and isolated targets before execution. |
| Mock .NET dependency interactions where a fake or direct test is insufficient | Moq, unless the repository already uses another library such as NSubstitute | Follow the shared [interaction-verification guidance](../masse-softwaretesting/SKILL.md#mocks-and-interaction-verification) and [.NET framework mechanics](../masse-dotnettesting/SKILL.md#interaction-mocks); a mock is not required for every dependency. |
| Choose a language for frontend application code | TypeScript | Capability-based recommendation for all frontend application code, including UI components, hooks, state/data access, and frontend tests. Static checking makes contracts explicit but does not replace runtime validation at untrusted boundaries. Respect explicit repository exceptions and agree a migration scope before converting existing JavaScript. |
| Build a browser application whose requirements justify a SPA | [React with Vite](../masse-reactvite/SKILL.md) | Desktop, server-rendered, and dashboard workloads require their own fit assessment. |
| Choose a component library for a new React SPA | MUI | Preserve an existing library in existing applications; still check accessibility, design requirements, and compatibility for the new app. |
| Add routing or shared client state to a React SPA | React Router; Redux Toolkit when shared-state complexity warrants it | Do not add a router or global store for local state or workflows that do not need one. Preserve the repository's existing state and data-fetching patterns. |
| Test a React SPA | Vitest | Reuse existing component-testing helpers rather than installing a new test stack automatically. |
| Automate browser journeys or API workflows end to end | [Playwright Test](../masse-playwright/SKILL.md) | A starting point for workflow automation, not a replacement for focused unit or integration tests. |
| Provision Azure infrastructure | Bicep with shared modules and pipeline templates | See the [Bicep skill](../masse-bicep/SKILL.md). Do not convert existing ARM templates automatically. |
| Authenticate .NET code to Azure services | [Azure.Identity with the service's Azure SDK](../masse-azuresdk/SKILL.md) | Choose credential flow, permissions, and service SDK for the actual host and resource. Do not introduce stored secrets merely to match an example. |
| Integrate Microsoft identity in an ASP.NET Core app or React SPA | Microsoft.Identity.Web for ASP.NET Core; MSAL for the SPA | These solve different roles. Preserve established authentication and authorization contracts. |
| Add required resilience to outgoing .NET HTTP calls | [Microsoft.Extensions.Http.Resilience](../masse-dotnetapi/DOTNETAPIGUIDE.md#outgoing-http-resilience) | Reuse existing handlers; choose retries, timeouts, and circuit breaking for the operation's failure semantics. Do not stack duplicate policies or retry non-idempotent writes blindly. |
| Add resilience outside the outgoing `HttpClient` integration | Polly when a concrete requirement warrants it | Use Polly directly for non-HTTP operations or requirements not adequately served by the HTTP integration. Avoid duplicating SDK or framework retries. |
| Add telemetry to a new ASP.NET Core service | OpenTelemetry with a compatible exporter | Preserve existing Application Insights integration, especially in Functions hosts; do not install both pipelines or migrate merely to follow the recommendation. |
| Generate and display OpenAPI for a compatible modern ASP.NET Core API | Built-in ASP.NET OpenAPI generation; Scalar when an interactive UI is needed | Generation and presentation are separate responsibilities: Scalar is not a generator. Preserve compatible existing setups unless migration is in scope. |
| Choose JSON serialization for new .NET code | System.Text.Json | Built into modern .NET. Preserve existing Newtonsoft.Json integrations, converters, and wire contracts until migration is explicitly in scope; verify compatibility rather than treating serializers as interchangeable. |

For implementation after a library has been selected, use [.NET API](../masse-dotnetapi/SKILL.md) and its optional [integration guide](../masse-dotnetapi/DOTNETAPIGUIDE.md) for FluentValidation and HTTP resilience. These notes do not require those libraries in every API.

## Relational data access: prefer EF Core over Dapper

Prefer **EF Core**, not legacy EF 6, for new relational data-access choices in modern .NET services:

- Built-in [migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/) keep model changes and versioned schema evolution together. Dapper itself does not provide equivalent model-based migration tooling.
- EF Core supports LINQ and [parameterized SQL queries](https://learn.microsoft.com/en-us/ef/core/querying/sql-queries), including stored-procedure calls. EF Core 8 and later can materialize SQL results into unmapped CLR types without adding them to the entity model. These capabilities cover common SQL-first query and mapping needs for which Dapper would otherwise be considered; needing handwritten SQL alone is not a reason to add Dapper.
- Evaluate EF Core's existing query, projection, and tracking options before adding a second data-access library. Do not claim identical performance, provider support, or complete feature parity with Dapper. Choose Dapper only for an established repository convention or a concrete requirement or measured performance need that EF Core does not adequately meet; document the reason.
- Preserve existing Dapper implementations unless a migration is explicitly in scope. Follow the [Entity Framework skill](../masse-entityframework/SKILL.md) for provider compatibility, migration review, and backward-compatible deployment; this recommendation does not authorize applying migrations or changing database ownership.

This is a design recommendation based on capabilities, not a popularity claim.

## Choices without an unconditional winner

| Problem | Guidance |
| --- | --- |
| Rich .NET assertion syntax | Check the licensing terms of the assertion library version in use. Continue approved existing usage; built-in assertions may be sufficient for a new project. Do not recommend an unrestricted installation or upgrade based on prevalence. |
| Document generation or spreadsheet processing | Libraries cover different formats and operations. Choose by required format and fidelity, reuse shared services where suitable, and check licenses. A version pin in one project is not permission to reuse it in another. |
| Messaging transport | Delivery semantics, ordering, retention, retries, and consumers decide the transport, not familiarity. |
| Desktop UI or dashboards | SPA guidance does not select a desktop UI framework. The TypeScript recommendation above is for frontend application code, not a requirement to rewrite non-JavaScript UI stacks or backend workloads. An installed UI-framework skill is not an architectural decision. |

## Maintaining this guide

1. Revisit the recommendations when supported framework versions, licensing terms, or team practice change.
2. Keep capability-based recommendations distinct from observed usage, and date any evidence added later.
3. Do not turn a recommendation into a migration plan without an agreed scope.
