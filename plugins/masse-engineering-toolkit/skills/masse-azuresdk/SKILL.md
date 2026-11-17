---
name: masse-azuresdk
description: Implement and test modern .NET Azure SDK integrations, including credential selection, client lifetime, Blob and Table semantics, cancellation, retries, diagnostics, and isolated tests.
---

# Azure SDK and Identity for .NET

Use this skill for application code that calls Azure services through modern .NET SDK clients, especially Azure Identity, Blob Storage, and Table Storage. It does not own infrastructure deployment, resource naming, or end-user sign-in.

## Ownership and scope

- Read repository instructions and accepted decisions first. Reuse established SDK registrations, configuration wrappers, endpoints, credential providers, and service adapters.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) for boundaries, cancellation, domain consistency, and failure semantics; [Masse .NET Testing](../masse-dotnettesting/SKILL.md) for test integration; and [C# Style](../masse-csharpstyle/SKILL.md) for language conventions.
- Use the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md) for dependency selection and compatible the shared configuration extensions reuse. Do not replace an approved wrapper or authentication flow merely to match an SDK example.
- Resource naming/provisioning constraints remain with [Azure Resource Naming](../masse-azureresourcenaming/SKILL.md) and the owning infrastructure workflow, such as [Masse Bicep](../masse-bicep/SKILL.md). This skill does not authorize creating resources, granting roles, logging in, rotating keys, or changing network policy.
- Browser MSAL and ASP.NET Core user authentication remain with the application's identity layer. A workload's access token is not an end-user authorization decision; Foundry agent authoring/deployment is a separate workflow.

## Inspect before changing the integration

1. Read the actual service SDK/Azure.Identity versions, target framework, DI setup, configuration sources, client options, consuming code, and representative tests.
2. Identify the operation, resource endpoint, Azure cloud, tenant, intended principal, environment, and required data-plane permissions. Distinguish service clients from management-plane clients and legacy SDK families.
3. Trace current authentication, retries/timeouts, pagination, stream ownership, concurrency conditions, and error mapping. Identify the contract for create, overwrite, merge, delete, partial success, and recovery.
4. Establish which tests are isolated and which require an emulator or live service. Do not probe a live endpoint or acquire credentials merely to inspect the code.

## Credentials and authorization

- Prefer token-based workload authentication for new compatible integrations. Select a deterministic deployed identity, normally the approved managed/workload identity; use developer credentials only through the established local workflow.
- Do not add an unrestricted `DefaultAzureCredential` chain to deployed code. Reuse an existing wrapper when it deliberately constrains the chain to the intended identity; review the actual options and environment rules instead of banning the type or silently replacing working authentication.
- Resolve tenant and user-assigned identity selection using the installed SDK and deployment contract. Do not guess client IDs, copy a developer's identity into deployed configuration, or fall back from a failed workload identity to an interactive/CLI account.
- Reuse credential instances and the SDK's supported token cache/refresh behavior. Do not add a competing refresh loop, log tokens, or place credentials in source, test fixtures, client bundles, or ordinary configuration files.
- Authentication success does not establish authorization. Check the specific data-plane role and scope, network access, and intended operation; do not "fix" a 401/403 by granting broad management roles or enabling public/shared-key access.
- Preserve approved shared-key/SAS contracts unless migration is in scope. For new SAS use, evaluate supported delegation options and the actual consumer requirements; restrict resource, permissions, protocol, and lifetime. Treat the signed URL itself as a secret.

## Clients, async operations, and resource ownership

- Reuse thread-safe service clients for the same endpoint, credential, and options through the existing DI/factory pattern. Avoid constructing a client and credential per operation or resolving scoped dependencies from a singleton.
- Do not assume mutable request/response models are thread-safe because the client is. Configure options before use and avoid sharing mutable operation state across concurrent calls.
- Follow service-specific disposal contracts. Many HTTP-based SDK clients are not disposable; other clients implement `IAsyncDisposable`. Dispose test/application-owned streams, responses where required, and custom transports at their actual owning lifetime, not while an operation is still consuming them.
- Propagate cancellation through supported calls, lazy async enumeration, paging, polling, and stream operations. Preserve framework signatures and the architecture skill's commit/recovery rules; cancellation after a remote write is not rollback.
- Account for lazy execution: obtaining an `AsyncPageable<T>` is not completion of the query. Test enumeration, additional pages, cancellation, and failures during enumeration, not only creation of the enumerable.
- Bound buffering and concurrent requests for the expected data size. Preserve content type, content disposition, metadata, stream position, and ownership when changing upload/download code; do not load large files into memory merely to simplify an adapter.

## Storage semantics and resilience

- Preserve blob/container names and Table partition/row keys as contracts, including escaping, casing, and formatted identifiers. Validate untrusted boundary input without silently renaming stored resources.
- Make create versus overwrite and merge versus replace/upsert semantics explicit. Use the existing ETag/conditional-request contract for concurrency; do not replace a conditional write with unconditional upsert to hide a conflict.
- Respect service transaction/batch limits and partition constraints. A batch or multi-service workflow is not automatically atomic; preserve partial-failure and recovery behavior.
- Inspect the SDK's existing retry policy and any outer resilience layer before adding another. Bound retries/timeouts to the operation budget, honor service throttling, and distinguish transient failures from invalid input, authorization failures, conflicts, and approved not-found outcomes.
- Do not blanket-retry non-idempotent operations or assume a timeout means a write did not happen. Follow the owning operation's idempotency, conditional-write, and reconciliation contract.
- Handle `RequestFailedException` status/error codes specifically where the application owns a mapping. Do not turn every storage failure into "not found", an empty collection, or successful upload, or log caller cancellation as an independent failure.
- Preserve structured diagnostics and useful correlation information without recording credentials, SAS query strings, document contents, or unnecessary personal data. Enabling SDK HTTP-body logging is not a harmless default.

## Tests and verification

- Use the installed SDK's supported virtual client methods, test constructors, model factories, `Response.FromValue`, and pageable factories where suitable. Reuse an existing application adapter rather than adding a wrapper for every client solely for mocking.
- Keep unit tests offline: replacing a service client must not leave real credential acquisition or a real secondary client in the path. Exercise meaningful arguments, conditional options, token forwarding, mapping, and success/failure outcomes using shared test guidance.
- Include relevant multi-page enumeration, stream lifetime, duplicate/conflict, cancellation, and partial-write cases. A single completed task or one-page fake does not establish these behaviors.
- Use an existing supported emulator or an explicitly approved isolated service for service-contract tests, with owned data and failure-path cleanup. Emulators do not prove Entra/RBAC, networking, every API feature, or deployed-service behavior.
- Verify DI/configuration changes with the affected host/tests and use the smallest authorized integration check. Report inaccessible credentials, emulator limits, and unverified live behavior rather than running against production or claiming full integration from mocks.

## References

- [Azure Identity authentication best practices](https://learn.microsoft.com/en-us/dotnet/azure/sdk/authentication/best-practices)
- [Client thread safety and lifetime](https://learn.microsoft.com/en-us/dotnet/azure/sdk/thread-safety)
- [SDK unit testing and mocking](https://learn.microsoft.com/en-us/dotnet/azure/sdk/unit-testing-mocking)

Use documentation for the installed service SDK/version. New dependencies, identity migrations, provisioning, role assignments, and live verification require their own agreed scope and authorization.
