---
name: masse-playwright
description: Implement and debug Playwright Test browser journeys and API workflows with resilient locators, isolated fixtures/data, safe authentication, observable assertions, and repository-compatible CI diagnostics.
---

# Playwright Test

Use this skill to implement, review, run, and troubleshoot browser and API workflow tests using the repository's installed `@playwright/test`.

## Ownership and scope

- Read repository instructions, accepted decisions, existing tests, and environment guidance first. Preserve the repository's language, fixtures, page objects, configuration, tags, and reporting conventions.
- Use [Software Testing](../masse-softwaretesting/SKILL.md) for test-level choices, risk-based coverage, and shared [Arrange-Act-Assert guidance](../masse-softwaretesting/SKILL.md#arrange-act-assert). A cohesive browser journey can contain several necessary steps without becoming several unrelated scenarios.
- Use [React/Vite](../masse-reactvite/SKILL.md) for application implementation and Vitest/component tests. A mocked workflow does not establish real browser-to-backend integration; Playwright is not a replacement for focused lower-level tests.
- Use the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md) when choosing an automation framework. This skill does not authorize replacing an existing framework or test suite.

## Inspect before running tests

1. Find the actual package root, installed Playwright version, lockfile, Node requirements, and existing scripts. Use repository-local tooling; do not invoke a command that silently downloads a different runner.
2. Read Playwright configuration, test matching, configured projects, dependencies, global setup/teardown, fixtures, authentication setup, and representative tests. API tests may use their own project and filename pattern rather than the browser suite's defaults.
3. Check base URLs, required environment-variable names, account roles, test-data ownership, and CI/reporters. Setup, teardown, tests, and reporters can mutate shared systems or publish results even during a locally selected run.
4. Confirm the target and side effects are authorized. Do not guess missing URLs/credentials, fall back to production, reset shared data, or bypass authentication/MFA. Ask when the intended environment or destructive cleanup scope is unknown.
5. Identify which behavior is real and which boundaries are mocked. Preserve that distinction in the test and its reported coverage.

## Locators and observable assertions

- Prefer role/name, labels, and other user-visible contracts. Use the repository's stable test IDs for targets without a suitable semantic locator; avoid generated CSS classes, long XPath/CSS chains, and DOM-position selectors.
- Scope ambiguous locators to the relevant region, dialog, or row. Do not add `.first()` or `.nth()` simply to hide a strict-locator failure.
- Use Playwright's actionability checks and awaited web-first assertions such as `toBeVisible`, `toHaveText`, or `toHaveURL`. A one-time `isVisible()` value is not a retrying assertion.
- Wait for the actual operation outcome: visible state, a matching response, a URL, a download, or a popup. Do not use fixed sleeps, blanket `networkidle`, `force: true`, or longer timeouts to hide missing readiness.
- For an event that can occur during an action, start its wait before the action and then await the retained promise. Match the relevant request, method, or target rather than accepting an unrelated response.
- Assert meaningful success and failure behavior, not only that clicks completed or a response arrived. Verify relevant status codes, response contracts, permission boundaries, and resulting state.

## UI testability and change verification

- For web UI changes, inspect affected new and existing controls, their consuming tests/page objects, and repository-local UI/testing skills. Preserve established locator contracts; coordinate intentional changes with their consumers rather than silently breaking automation.
- Prefer semantic role/name or label contracts. Where those cannot reliably identify a target, use the repository's configured test-ID attribute (commonly `data-testid`). Keep test IDs stable across rerenders and independent of generated classes, random values, or list positions. React `key` is not a DOM locator.
- HTML `id` values, when used, must be unique within the document. CSS classes are reusable styling hooks, not unique automation identifiers. Do not require an ID, unique class, or test ID on every DOM element when an adequate semantic locator already exists.
- Require each single-target locator to resolve to exactly one intended element within its meaningful scope. Repeated rows/cards may share a test ID when scoped by stable row identity; exercise multiple instances together rather than hiding ambiguity with positional selectors.
- Add or update focused component/browser checks for the affected contracts. In Playwright, use an awaited `expect(locator).toHaveCount(1)` and the relevant visibility/interaction assertion in the intended UI state. Exercise conditional controls, repeated instances, and post-rerender states where relevant; a count alone does not prove the correct target or behavior.
- Run existing repository testability/accessibility checks and affected journeys. Check duplicate HTML IDs and missing required automation hooks with existing tooling where available; do not infer missing hooks merely from absent IDs/classes. Static checks do not prove runtime locator uniqueness.
- Surface missing or ambiguous targets as explicit review findings or test failures, identifying the page/component, affected locator, and expected scope. Preserve nonzero test/CI failure propagation and the repository's reporting mechanism so configured PR checks can flag regressions. If enforcement is absent, report that gap; adding a linter, DOM audit, CI gate, or notification integration requires a scoped change in the consuming repository.

## Fixtures, isolation, and test data

- Reuse existing typed fixture and page-object patterns. Keep page objects focused on cohesive page interactions, with business scenarios and their expected outcomes visible in tests.
- Prefer test-scoped fixtures for mutable state and own browser contexts. Worker-scoped expensive setup is appropriate only when its shared resources are safe for every test using it.
- Make tests independent of execution order, previous tests, and stale local state. Browser-context isolation does not isolate backend records or a shared account.
- Create or reserve data with explicit ownership and identifiers safe across workers, shards, retries, and simultaneous CI runs. Do not make every worker mutate the same order, user settings, or fixed-name resource.
- Clean up only data owned by the test through fixture teardown or the established cleanup mechanism, including failure paths. Surface cleanup failures without replacing the original test failure or hiding a failed operation as a skipped test.
- Use API setup where appropriate to arrange owned data efficiently; exercise the UI action when that interaction is the behavior under test.
- Preserve documented domain/legacy parity and representation-sensitive values. Do not change expected values, snapshots, or business assertions merely to accommodate a failing implementation.

## Authentication and sensitive artifacts

- Reuse established setup projects and their dependencies, role-specific fixtures, and credential providers. Preserve authorization coverage; do not give every test an administrator account to avoid setup failures.
- Treat storage-state files, cookies, tokens, traces, screenshots, downloads, logs, and reports as potentially sensitive. Keep secrets and authenticated state out of version control and use the repository's approved storage/retention/access controls.
- Reuse authenticated state only when accounts and server-side behavior are safe to share. Use separate accounts or owned data for concurrent mutations; do not confuse fresh browser contexts with independent server state.
- Do not log authorization headers or credentials. Inspect existing reporters before execution; attaching traces or request diagnostics to Azure DevOps or another system is a real publication step.
- Do not bypass identity-provider controls or exercise uncontrolled third-party systems as part of normal application tests. Preserve dedicated authorized authentication coverage, and use approved stubs at unrelated third-party boundaries when appropriate.

## API workflows

- Use the repository's API request fixtures, configured base URL, headers, and auth setup. Distinguish isolated `APIRequestContext` instances from `page.request`/`context.request`, which share the browser context's cookie storage.
- Dispose request contexts created by the test or fixture; let Playwright manage the lifecycle of its built-in fixtures. Do not dispose a shared context while another test still uses it.
- Check the expected status and relevant headers/content type before parsing the body. Preserve ProblemDetails, no-content, file, and download contracts instead of assuming every response is JSON.
- Verify response shape and meaningful domain values, and the persisted effect when the scenario requires it. Include relevant invalid-input, unauthenticated/forbidden, conflict, and not-found cases without combining unrelated scenarios.
- Do not blanket-retry writes. A timeout or client failure is not proof that the server did not commit; follow the API's actual idempotency and recovery semantics.
- Keep preconditions and postconditions explicit. Poll only an eventually consistent state/read that is safe to repeat, using a supported bounded assertion; do not repeat a mutation inside a polling assertion.

## Browser network boundaries

- Register route mocks before navigation or the triggering action. Scope them to the intended endpoint, method, and scenario; avoid catch-all success responses that conceal broken requests.
- Use deterministic fixtures at intentionally mocked boundaries, including required error responses. Do not mock away the integration or authorization that the test claims to verify.
- Preserve download/popup/dialog handling and await their relevant events. Inspect generated files only when authorized and relevant to the test; use deterministic content checks for document contracts.
- Check keyboard interaction, focus, labels, and relevant viewport behavior for changed journeys. Visual screenshots or locator success alone do not prove accessibility.

## CI, diagnosis, and validation

- Select existing projects, tags, and matching spec files; preserve setup dependencies. A test-discovery listing is not an executed test, and a passing run that selected no intended tests is not validation.
- Use supported package scripts or installed local binaries for one-shot runs. Install/restore dependencies or browser binaries only when actually required, preserving the lockfile, installed Playwright/browser compatibility, and the execution host's supported setup.
- Reproduce with the smallest relevant test/project first. Inspect the first failure, trace, console/network evidence, and owned test data before broadening execution or changing retries, workers, or timeouts.
- Use configured trace/report collection with appropriate access controls. Diagnose a flaky retry as a signal, not proof the first failure is irrelevant; preserve CI failure propagation.
- Fix isolation before enabling more parallel workers or sharding. Serial execution may be required by an explicit shared-resource constraint, not as a silent workaround for order-dependent tests.
- Stabilize browser, OS, fonts, viewport, time, and data when relevant to visual or document comparisons. Review baseline changes rather than automatically accepting new snapshots.
- Never leave `.only`, unreviewed skips, weakened assertions, or ignored failures in the committed suite. Do not publish external test results or artifacts outside the authorized workflow.

## Recommended workflow

1. Identify the user/API contract, scenario, environment, and side effects; inspect the relevant configuration and owners.
2. Add or adjust the smallest focused test using existing fixtures and isolated data.
3. Exercise the real boundary being tested and await observable outcomes using the locator/API guidance above.
4. Run the intended test and required setup/project, inspect failures, and confirm the scenario actually executed. Broaden to related workflows when the change warrants it.
5. Verify affected [UI locator contracts](#ui-testability-and-change-verification), cleanup, account/data isolation, and any CI configuration affected by the change.
6. Report executed tests versus listing, skipped/blocked checks, mocked boundaries, and environment limitations. Do not claim production, full-suite, cross-browser, or real-auth coverage from a narrower run.

## References

- [Playwright best practices](https://playwright.dev/docs/best-practices)
- [Locators and assertions](https://playwright.dev/docs/locators)
- [Fixtures](https://playwright.dev/docs/test-fixtures)
- [Authentication](https://playwright.dev/docs/auth)
- [API testing](https://playwright.dev/docs/api-testing)
- [Trace Viewer](https://playwright.dev/docs/trace-viewer)

Use APIs and configuration supported by the installed version. Upstream examples do not override the repository's projects, environment permissions, or reporting policy.
