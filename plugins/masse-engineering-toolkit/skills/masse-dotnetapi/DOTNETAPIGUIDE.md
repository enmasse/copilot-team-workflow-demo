# .NET API integration guidance

Use these focused notes when implementing or reviewing **FluentValidation** or **Microsoft.Extensions.Http.Resilience** in a .NET service. They are optional implementation depth owned by [.NET API](SKILL.md), not separate per-library skills or a default dependency bundle.

Read repository instructions, accepted decisions, installed versions, and the actual registrations/callers first. Both libraries may already be used in an existing codebase, but that is not permission to copy its wrappers, profiles, or package versions into another repository. Preserve established behavior and report capability gaps rather than treating existing code as a universally safe template.

Use upstream [dotnet-webapi](https://github.com/dotnet/skills/tree/main/plugins/dotnet-aspnetcore/skills/dotnet-webapi) for general API mechanics when available, or read it as a reference. It is not installed by the Masse plugin. Preserve Masse's domain ownership, proportional abstractions, and existing wire representations instead of applying upstream defaults mechanically.

## FluentValidation

- Use the existing validators, registration, and invocation boundary. Keep transport-shape checks near the API and business-critical invariants with their owning application/domain components, including calls made without HTTP. A successful controller validation does not establish domain enforcement or authorization.
- Check the model, rule sets, child/collection validation, conditions, cascade behavior, and null/optional semantics before extending rules. Preserve property paths, error codes, messages/localization, and status mappings that clients depend on.
- Reuse `IValidator<T>` registration and compatible dependency lifetimes where established. A singleton validator must not capture request-scoped state. Assembly scanning requires the installed DI extension and correct assembly; do not assume the core package registers every validator automatically.
- Inspect wrappers that construct validators with `new()` or expose only synchronous calls. They may not support injected dependencies, async rules, or caller cancellation. Use a compatible existing path, or report the gap and make a scoped change when authorized; do not claim those capabilities merely because FluentValidation supports them.
- If rules or conditions are asynchronous, await `ValidateAsync` or the supported async throwing API and pass the caller's token through rules and downstream I/O. `ValidateAsync` also executes synchronous rules; do not block on it or call synchronous `Validate` for an async validator.
- Do not add async rules to the synchronous MVC auto-validation pipeline. For new async integration, prefer explicit awaited invocation or the repository's existing supported async filter/behavior. Do not introduce the unsupported legacy `FluentValidation.AspNetCore` package as a new default or rewrite working integration outside scope.
- Keep validation free of state-changing side effects. An availability/uniqueness check can race; enforce the actual invariant with the owning write/concurrency mechanism rather than treating a validator query as a reservation.
- Distinguish invalid user data from dependency failures and caller cancellation. Preserve established validation-result/exception mapping and actionable validation ProblemDetails without converting all exceptions to HTTP 400 or exposing sensitive diagnostics.

### Validation checks

- Exercise real validators as black boxes using the installed `TestValidate`/`TestValidateAsync` helpers where available, or ordinary validation results. Mock the external dependency needed by a rule, not FluentValidation's rule internals.
- Cover relevant valid/invalid values, null/empty/optional cases, nested paths, selected rule sets, cross-field conditions, and contract-significant errors.
- Verify async invocation, cancellation forwarding, DI resolution/lifetime, and that rejected input prevents the relevant side effect. Separately test critical invariants at their application/domain entry point and the API's error mapping.

## Outgoing HTTP resilience

- Inspect the named/typed `HttpClient`, factory/global defaults, custom profiles, delegating handlers, SDK policies, and callers before adding a pipeline. Reuse an appropriate existing registration rather than stacking a standard handler on a custom retry profile.
- Use `Microsoft.Extensions.Http.Resilience` for compatible outgoing `HttpClient` integrations when resilience is required. Choose standard versus custom strategies from the actual operation and installed version, not a universal profile or a fixed timeout copied from another workload.
- This package integrates Polly with `HttpClient`; it does not replace every Polly use. Use Polly directly when resilience is required for non-HTTP operations or a concrete requirement is not adequately served by this integration. Preserve suitable existing policies, use the installed version's APIs, and do not layer duplicate pipelines.
- A standard handler retries all HTTP methods by default. Deliberately disable retries for operations not proven safe to repeat; version-supported `DisableForUnsafeHttpMethods` or method-specific configuration can provide a conservative baseline. An HTTP method alone does not establish the application's idempotency contract.
- Before enabling retries or hedging, establish duplicate-write protection, replayability of request bodies/streams, and recovery after an ambiguous response. Hedging can send concurrent requests; do not enable it for unsafe operations merely to reduce latency.
- Consider request/response disposal and content replay across attempts. A successful response header is not completion of later body/stream consumption, and a handler's policy does not automatically retry or bound that later work.
- Define caller deadline, overall execution budget, per-attempt timeout, retry delays, and `HttpClient.Timeout` together. Account for strategy order and distinguish an attempt timeout from a total budget that includes retries; a timeout value's name is not proof of its scope.
- Forward the caller's cancellation token into send/read work. Do not retry caller cancellation, hide it as empty success, or assume timeout/cancellation rolled back an already accepted remote operation.
- Limit transient handling to the intended exceptions/status codes. Respect supported `Retry-After`, bounded backoff/jitter, and the operation budget; do not blanket-retry validation/authentication failures, conflicts, or domain-specific permanent failures.
- Scope circuit breakers, concurrency limits, and other shared strategy state to the actual dependency as configured. Do not create a new pipeline per request or share one failure state across unrelated services without a deliberate reason.
- Preserve explicit failure propagation and useful structured telemetry without logging credentials, sensitive bodies, or signed URLs. A circuit-open, exhausted-retry, or timeout outcome must not become fabricated domain data.
- For Azure service SDK clients, follow [masse-azuresdk](../masse-azuresdk/SKILL.md) and inspect their built-in retry policy first; an additional generic HTTP policy can multiply attempts and change failure semantics.

### Resilience checks

- Use an existing controlled `HttpMessageHandler`/transport seam to exercise the configured pipeline, rather than mocking the application method that owns it or calling a public service.
- Check transient failure followed by success, exhausted attempts, permanent failures without retry, unsafe writes without replay, caller cancellation, timeout scope, and relevant request-body/stream behavior.
- Verify meaningful attempt counts and side effects under the selected options. Use supported clock/time abstractions or an explicitly configured fast test pipeline where appropriate, not long sleeps or production retry delays. A reduced-delay test does not prove a production timing threshold.
- Test DI/handler composition as well as policy logic so duplicate retries or the wrong named-client profile are not hidden by a fake. Use [masse-dotnettesting](../masse-dotnettesting/SKILL.md) for framework-compatible execution and report unverified live-service behavior.

## References

- [FluentValidation ASP.NET integration](https://docs.fluentvalidation.net/en/latest/aspnet.html)
- [Asynchronous validation](https://docs.fluentvalidation.net/en/latest/async.html)
- [Validator dependency injection](https://docs.fluentvalidation.net/en/latest/di.html)
- [Validator testing](https://docs.fluentvalidation.net/en/latest/testing.html)
- [.NET HTTP resilience](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience)

Check documentation against installed versions. These notes do not authorize new dependencies, a validation-framework migration, changing retry/deadline contracts, or live-system test execution.
