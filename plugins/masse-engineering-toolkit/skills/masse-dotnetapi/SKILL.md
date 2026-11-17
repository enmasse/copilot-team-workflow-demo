---
name: masse-dotnetapi
description: Implement and review ASP.NET Core HTTP APIs with thin domain-grouped endpoints, explicit response contracts, validation, and outgoing HTTP resilience while preserving repository conventions.
---

# .NET API

Use this skill for ASP.NET Core HTTP endpoint implementation, API contract review, FluentValidation integration, and outgoing `HttpClient` resilience. It is not a general architecture or package-selection skill.

## Scope and reuse

- Read repository instructions, accepted decisions, existing routes, registrations, callers, and tests first. Preserve controller/minimal-API conventions and published contracts.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) when domain ownership, application boundaries, or consistency trade-offs need design work; [C# Style](../masse-csharpstyle/SKILL.md) for language conventions and async mechanics.
- Use [Software Testing](../masse-softwaretesting/SKILL.md) for test design and [masse-dotnettesting](../masse-dotnettesting/SKILL.md) for framework-compatible API tests.
- For a genuinely open dependency choice, consult the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md). Do not load its adoption inventory for an ordinary endpoint change or install a default package bundle.
- Use upstream [dotnet-webapi](https://github.com/dotnet/skills/tree/main/plugins/dotnet-aspnetcore/skills/dotnet-webapi) for detailed framework mechanics when available, or read it as a reference. Consult [dotnet/skills](https://github.com/dotnet/skills) for other .NET workflows. External defaults do not override Masse/repository contracts, authorize migrations, or imply these skills are installed.
- If upstream guidance is unavailable, use existing repository patterns and framework documentation and report the gap. The Masse plugin does not install external skills.

## Domain-grouped, thin endpoints

- Organize controllers by domain, not per endpoint, operation, or file type. Prefer extending the existing domain controller.
- Keep controllers focused on HTTP binding, transport validation, endpoint authorization, delegation, and response mapping. Business-critical rules, calculations, invariants, lifecycle decisions, and transactions belong in application/domain components.
- Critical rules must remain enforced when services are called outside HTTP. Controller validation or a private controller helper is not a substitute for domain enforcement.
- Make controllers smaller by removing misplaced responsibilities, not distributing business logic over more controllers. Account for combined controller/action restrictions when applying endpoint-specific authorization.
- Move repeated HTTP translation, such as known-exception-to-ProblemDetails mapping or conditional-request (`If-Match`/`If-None-Match`/ETag) handling, out of per-action `try`/`catch` blocks into small API-layer helpers or an exception filter. Apply a filter only to the actions whose exceptions it maps; a controller-wide or global filter can silently change the status of other endpoints that throw the same exception types.
- Preserve routes, response bodies/statuses, authorization, cancellation, and OpenAPI metadata when consolidating controllers. Do not deprecate an unchanged public contract merely because its implementing controller changes.
- Keep established minimal APIs rather than introducing controllers solely for documentation.

## Explicit HTTP contracts

- Recommend camelCase for multiword literal route segments and route parameters in new endpoints, for example `api/orders/{orderNumber}/lineItems`, consistent with camelCase JSON properties. Follow an explicit repository route convention where one exists. Renaming a published route is a breaking contract change: coordinate it with clients, contract tests, and OpenAPI consumers rather than renaming opportunistically.
- Use concrete response DTOs and `ActionResult<T>` or `Task<ActionResult<T>>` where appropriate. Add `ProducesResponseType` for relevant success/error responses not inferred, matching runtime status codes and bodies, including ProblemDetails.
- For minimal APIs, use typed results and equivalent endpoint metadata. Check file responses, media types, error responses, and no-content results as well as ordinary JSON.
- Use the framework MIME constants required by the shared instructions, rather than duplicating MIME literals.
- Verify generated OpenAPI against runtime behavior. Scalar supplies an interactive UI, not OpenAPI generation; preserve version-compatible existing integration unless migration is in scope.
- Preserve validation/error mappings and actionable ProblemDetails without exposing credentials or sensitive diagnostics.
- When changing a shared domain failure or its HTTP mapping, trace all affected endpoints, including reads, calculations, and exports rather than only mutations. Check each relevant status, content type, error code/field details, and response metadata while preserving intentional differences; do not broaden filter scope blindly. Use the [.NET testing pipeline checks](../masse-dotnettesting/SKILL.md#authoring-within-the-existing-suite) to verify registration and transport behavior rather than relying solely on direct action or manually invoked filter tests.

## Focused integrations

Read only the relevant section of the bundled [API integration guide](DOTNETAPIGUIDE.md) when changing:

- [FluentValidation](DOTNETAPIGUIDE.md#fluentvalidation): rule invocation, dependency lifetimes, async validation, and boundary tests.
- [Outgoing HTTP resilience](DOTNETAPIGUIDE.md#outgoing-http-resilience): handler composition, safe retries/hedging, deadlines, cancellation, and transport tests.

Neither integration is required for every API. Use [masse-azuresdk](../masse-azuresdk/SKILL.md) for Azure clients and their existing retry policies instead of blindly adding another HTTP pipeline.

## Workflow

1. Establish the affected endpoint/operation, current contract, domain owner, and compatibility requirements.
2. Trace binding, authorization, validation, application work, downstream I/O, cancellation, and response mapping.
3. Make the smallest scoped change, keeping domain enforcement outside transport and preserving failure semantics.
4. Exercise relevant endpoint contracts, application/domain rejection paths, DI composition, and downstream failures with the existing suite. Report unverified live-service behavior separately.
