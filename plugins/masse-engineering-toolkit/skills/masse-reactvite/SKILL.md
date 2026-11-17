---
name: masse-reactvite
description: Implement and review React applications built with Vite, including components, hooks, state, routing, authenticated data access, accessible interaction, and Vitest tests while preserving repository choices.
---

# React and Vite

Use this skill for implementation, debugging, and review in a React application built with Vite. It does not choose a UI framework or authorize changing the application's stack.

## Ownership and scope

- Read repository instructions and accepted decisions first. Follow the [technology guide's TypeScript recommendation](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md#problem-oriented-starting-points) for all frontend application code, including frontend tests. Respect explicit repository language exceptions; converting existing JavaScript requires an agreed migration scope. Preserve the application's component library, styling, forms, router, authentication, and state-management conventions.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) for boundary/domain decisions and [Software Testing](../masse-softwaretesting/SKILL.md) for shared [test structure](../masse-softwaretesting/SKILL.md#arrange-act-assert). Use the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md) when a framework choice is actually open.
- Use available repository-local UI, accessibility, forms, and testing guidance for its specialized rules. This skill owns React/Vite mechanics, not a replacement design system. Report missing referenced guidance rather than claiming it was loaded or inventing its requirements.
- Keep test execution within the repository's available tooling and the agreed scope. E2E suites may live in a separate repository owned by testers; do not assume access or responsibility for running them. Vitest component tests do not establish browser layout, navigation, or deployed authentication correctness.

## Inspect before changing code

1. Find the actual application/package root and read its package manifest, Node/package-manager requirements, scripts, and CI configuration. Identify the package manager from the manifest's `packageManager` field, CI commands, and lockfile presence/names; do not routinely read the full lockfile. Resolve conflicting signals before choosing commands. A repository can contain both a backend and a nested client.
2. Query only the relevant installed React, Vite, plugin, router, and Vitest versions before choosing APIs, using `npm ls <pkg> --depth=0` in npm projects or the existing package manager's equivalent. If dependencies are absent, report that installed versions cannot be verified; inspect only relevant lockfile entries when needed and distinguish locked versions from installed ones. Do not install dependencies solely to discover versions. Check the actual language and TypeScript configuration before applying the recommendation; type declaration packages alone do not make a JavaScript app a TypeScript app or authorize conversion.
3. Read the relevant Vite configs, test setup, entry point/providers, routes, feature code, API clients, and representative tests. Identify development versus production config, runtime configuration, base paths, and proxy behavior.
4. Trace the behavior and contracts being changed: state ownership, request/response mapping, permissions, side effects, loading/error states, and navigation. Reuse existing hooks, components, clients, and test render helpers.

Do not install packages or upgrade the toolchain merely to follow an upstream example. Use the repository's existing tooling; dependency additions need an actual requirement and compatibility review.

## Components and hooks

- Keep rendering pure. Do not fetch, mutate external state, start timers, or submit writes from render bodies. Keep user-triggered operations in event handlers or the repository's established command/data layer.
- Call ordinary hooks consistently at the top level, following the installed React version's rules. Do not suppress hooks lint rules to hide conditional calls or missing dependencies.
- Prefer cohesive functional components and composition for new work where consistent with the repository. Do not convert existing component patterns or split components mechanically during an unrelated fix.
- Keep state near its owner and derive values from existing props/state when possible. Avoid duplicated derived state, mirrored props, and effects used only to calculate render data.
- Use stable domain keys for dynamic lists. Preserve component identity deliberately; changing a key can reset state, focus, and unsaved form input.
- Follow repository memoization rules. Where no rule applies, justify `memo`, `useMemo`, or `useCallback` with a concrete need rather than wrapping every value and handler.

## State, effects, and asynchronous work

- Distinguish local UI state, URL state, shared client state, and cached server state. Use the existing owner for each; do not copy cached API data into another store without a demonstrated need.
- Preserve existing Redux Toolkit, manual thunk, RTK Query, context, or other data-layer patterns. Do not introduce a new store/query library, convert thunks, or change import aliases as part of ordinary feature work.
- Use effects to synchronize with external systems, not to chain ordinary state calculations or infer user actions after the fact. Include actual dependencies; restructure the ownership if dependency churn reveals a misplaced responsibility.
- Clean up subscriptions, timers, event listeners, and obsolete requests. Use `AbortSignal` or the data library's cancellation mechanism where supported; React/browser callbacks retain their framework signatures.
- Prevent an obsolete request from overwriting newer results after input, route, or account changes. Verify the data library's behavior rather than adding a second competing request-lifecycle mechanism.
- Distinguish caller-driven abort from an independent failure. Do not convert required-operation failures into empty success data, and do not claim abort undoes a completed server-side write.
- Ensure effect setup and cleanup tolerate development Strict Mode replay. Do not disable Strict Mode or hide missing cleanup behind a run-once flag to mask duplicate side effects.

## Routing, identity, and API boundaries

- Extend existing routes, providers, and authenticated clients. Preserve deep links, route parameters, search parameters, redirects, authorization gates, and back/forward behavior.
- Keep token acquisition and authentication fallback with the existing auth layer. Do not add a separate MSAL instance, token cache, refresh loop, or component-level authentication workflow.
- Treat client-side permission checks as presentation, not enforcement. The server remains responsible for authorization and business invariants.
- Check HTTP success before treating a response as domain data. Preserve status-specific behavior, existing error-response contracts (including ProblemDetails where used), cancellation, and binary/download responses; a generic JSON parser is not suitable for every endpoint.
- Apply the shared ProblemDetails instruction only when the API returns that format and repository-local guidance calls for displaying its user-facing details. In that case, display actionable `detail` through the existing error UI, not raw serialized JSON or sensitive server diagnostics. Otherwise preserve established error handling; do not introduce ProblemDetails parsing solely to satisfy this guidance.
- Preserve explicit DTO-to-UI mapping and runtime guards at untrusted boundaries. In TypeScript, narrow unknown data instead of hiding mismatches with `any`, non-null assertions, or unchecked casts.
- Treat externally supplied HTML as untrusted. Do not bypass React's escaping with `dangerouslySetInnerHTML` without an established, appropriate sanitization boundary.

## Interaction, forms, and accessibility

- Reuse the repository's design system, theme tokens, form library, and validation rules. Preserve controlled/uncontrolled input behavior, dirty values, validation timing, and submit semantics.
- Provide the loading, empty, error, success, and permission states relevant to the operation. Prevent unintended repeated submissions without hiding errors or claiming a write completed before confirmation.
- Prefer semantic controls and associated labels. Preserve keyboard operation, visible focus, meaningful accessible names, and focus restoration for dialogs or navigation; use the local UI/accessibility guidance for detailed requirements.
- Treat automation locators as UI contracts for affected new and existing controls. Preserve role/name and label contracts; where these cannot reliably identify a target, expose the repository's stable test-ID attribute through reusable components to the intended DOM element. The [UI testability guidance](../masse-playwright/SKILL.md#ui-testability-and-change-verification) provides locator-design principles, including repeated instances and rerenders; referencing it does not require installing Playwright or accessing an external E2E suite. Verify affected contracts with available repository-local checks and keep naming conventions and enforcement tooling repository-local.
- Preserve existing UI-text conventions, whether hard-coded or translated; do not introduce a translation layer solely to display API errors. Preserve existing locale-aware formatting, including browser-locale number formatting where used, independently of whether UI text is translated. Preserve domain-specific dates, units, precision, and formatted identifiers. Do not replace required data with plausible-looking defaults.

## Vite configuration and environment

- Preserve the selected config file and mode, plugins, aliases, JSX handling, CSS preprocessing, browser target, base path, proxy, and output directory. Some applications build JSX in `.js` files or use a custom development config.
- Vite client environment values are strings and are normally substituted at build time. Parse required booleans/numbers deliberately and follow the existing build-time/runtime configuration contract.
- `VITE_*` values and any environment values explicitly injected through `define` are public client-bundle data. Never put secrets there or serialize the complete process environment into browser code.
- A development proxy is not production routing. Verify API paths, SPA fallback, and asset/deep-link behavior against the actual deployment configuration when changing these surfaces.
- Do not broaden network exposure, trust certificates, or disable TLS verification merely to make development work. Preserve approved local HTTPS setup without copying development-only settings into production.
- Do not assume `vite build` performs TypeScript checking. Read the build/type-check scripts and use the repository's separate check where required.

## Vitest and component tests

- Reuse the existing test environment, setup files, globals/import style, DOM matchers, provider wrappers, fixtures, and cleanup. Do not assume React Testing Library, user-event, MSW, or a browser test environment is installed.
- Use existing React Testing Library helpers where available; otherwise follow the repository's established component-test pattern. Add dependencies only for an agreed gap, not solely to match a sample.
- Test observable behavior: rendered states, user interactions, validation, status transitions, mapped data, and error handling. Prefer accessible queries over component internals and fragile DOM structure.
- Await asynchronous interactions and assertions. Use supported `findBy`/`waitFor` or equivalent helpers for asynchronous changes; avoid arbitrary delays or triggering side effects inside retrying assertions.
- Test relevant stale-response, cancellation, duplicate-submit, authorization, and error branches at the owning boundary. Mock the external boundary needed by the test without replacing the behavior being verified.
- Keep network responses, storage, fake timers, subscriptions, and mocks isolated between tests. Restore modified globals and timers; do not silence console errors to make a test pass.
- Use a one-shot run for validation. A script containing only `vitest` starts watch mode; inspect scripts and select the supported run mode and affected tests.

## Recommended workflow and verification

1. Define the user-visible change and the owning component/data boundary; inspect the sources above.
2. Add a focused regression or behavior test where practical, following shared test guidance.
3. Implement the smallest cohesive change using existing providers, clients, state, and UI conventions.
4. Run affected tests and the repository's relevant lint/type checks. Run a production build for changes affecting build/configuration, exports, or deployment behavior.
5. For interaction or layout changes, verify the relevant keyboard, focus, responsive, and real-browser behavior only with available, authorized tooling. Check affected automation contracts with existing repository-local component/testability checks; explicitly report missing/ambiguous targets or unavailable checks. Crossing a browser or API boundary does not by itself require E2E tooling. If E2E coverage belongs to testers or a separate repository, describe the affected journeys and locator changes for their follow-up; do not clone, install, run, or modify that suite without an explicit assignment and authorized access.
6. Report what was verified and any unavailable browser, backend, identity, or environment checks. Do not present jsdom tests or a successful build as complete UI/authentication verification.

## References

- [React rules](https://react.dev/reference/rules)
- [Effects and derived state](https://react.dev/learn/you-might-not-need-an-effect)
- [Vite environment and modes](https://vite.dev/guide/env-and-mode)
- [Vitest guidance](https://vitest.dev/guide/)
- [React Testing Library](https://testing-library.com/docs/react-testing-library/intro/)

Use documentation compatible with installed versions. External references are guidance, not installed skills or authorization to change the stack.
