---
name: masse-blazor
description: Implement, review, and debug Blazor Web Apps across supported render modes, including component lifecycle, prerendering, state, JavaScript interop, authorization, accessibility, and repository-compatible tests.
---

# Blazor Web Apps

Use this skill for Blazor component and application mechanics. Preserve the consuming application's .NET version, hosting configuration, render modes, component library, and established contracts; this skill does not authorize an upgrade or migration.

## Ownership and preparation

- Inspect the solution, SDK selection, target frameworks, relevant project references, startup/DI configuration, routes, render-mode assignments, components, and representative tests. Consult documentation for the application's actual ASP.NET Core version, not an assumed latest version.
- Trace where the component renders and runs: static server rendering, Interactive Server, Interactive WebAssembly, or Interactive Auto, when supported and configured. Identify the boundary between server and client, cascading parameters, serialization, dependencies, and consumers before changing a component.
- Follow [C# Style](../masse-csharpstyle/SKILL.md), [Software Architecture](../masse-softwarearchitecture/SKILL.md), [Software Testing](../masse-softwaretesting/SKILL.md), and [.NET Testing](../masse-dotnettesting/SKILL.md) for their respective concerns. Use [.NET API](../masse-dotnetapi/SKILL.md) for HTTP endpoint work and [WebGL](../masse-webgl/SKILL.md) for rendering mechanics.
- Reuse existing test and component libraries. Do not add a package, change the render mode, or disable prerendering solely to make an example work.

## Render modes, lifecycle, and state

- Account for static SSR and prerendering separately from an interactive component instance. Components can execute initialization more than once across those phases; make reads and state transfer appropriate for the app and do not duplicate non-idempotent writes.
- Browser DOM access and JavaScript interop require an interactive renderer and an appropriate post-render lifecycle. Handle initial render, subsequent renders, disconnects, and disposal; do not invoke browser-only APIs during server prerendering.
- Respect render-mode boundaries and supported parameter serialization. Ensure services used during prerendering and client execution are available on the appropriate side, without exposing server-only dependencies or secrets.
- Keep state with its existing owner. Account for navigation, component identity, circuit lifetime and reconnect behavior, or a fresh client instance as applicable. Avoid assuming server circuit-scoped state is shared with WebAssembly or survives reconnection.
- Cancel or detach component-owned work, event subscriptions, and callbacks when the component is disposed. Marshal external notifications to the renderer as required; do not hide failures or retain disposed components.

## Interaction, data, and security

- Reuse the repository's routing, forms, validation, localization, and UI conventions. Preserve keyboard access, semantic controls, labels, focus, loading/error states, and existing automation targets. Use the [UI locator guidance](../masse-playwright/SKILL.md#ui-testability-and-change-verification) with available local checks.
- Manage JavaScript modules, object references, and event listeners according to their ownership and dispose them safely. Handle expected circuit disconnection where applicable without swallowing unrelated failures. Coordinate canvas ownership and context cleanup with the renderer.
- Client-side authorization is presentation, not enforcement. Enforce access and domain rules at the server boundary, prevent sensitive data from entering client bundles or serialized state, and preserve the existing authentication flow.
- Preserve error contracts and existing UI behavior. When an API returns ProblemDetails and local guidance calls for displaying it, use actionable `detail` through the established error UI rather than raw serialized JSON.

## Verification

1. Add focused component or service tests with the existing framework for changed states, validation, events, and failures. Reuse repository fixtures rather than assuming a particular Blazor test package.
2. Exercise the relevant prerender and interactive boundaries, including appropriate service availability and interop cleanup. Distinguish component-level tests from real browser, circuit, authentication, and deployed-server coverage.
3. Run the affected tests and repository build/checks. For changed UI, check affected locators, keyboard behavior and render modes with available authorized browser tooling; report unverified runtime environments.

## References

- [Blazor render modes](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/render-modes)
- [Blazor JavaScript interoperability](https://learn.microsoft.com/en-us/aspnet/core/blazor/javascript-interoperability/)
- [Blazor component disposal](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/component-disposal)

Select the documentation version matching the application's target framework.
