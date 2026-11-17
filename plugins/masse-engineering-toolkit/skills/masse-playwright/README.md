# Playwright Test Skill

Implementation, review, and troubleshooting guidance for Playwright browser journeys and API workflows.

Covers resilient locators and awaited assertions, event timing, isolated fixtures and test data, authentication, API request contexts, deliberate network mocks, cleanup, and repository-compatible CI diagnostics. Treats shared environments, setup/teardown, reporters, and sensitive artifacts as operational boundaries rather than harmless test defaults.

Owns [UI testability checks](SKILL.md#ui-testability-and-change-verification) for stable semantic/test-ID contracts, scoped uniqueness, repeated controls, and explicit regression findings. Does not require unique CSS classes or IDs on every element, or install frontend lint/CI alerts.

See [SKILL.md](SKILL.md) for the workflow and verification limits. Shared AAA and test-level guidance remains with [Software Testing](../masse-softwaretesting/SKILL.md); application/component work belongs with [React/Vite](../masse-reactvite/SKILL.md). Framework selection belongs in the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md).

Distributed through the shared Masse plugin. Installing the skill does not install Playwright, browsers, credentials, or change CI/report publication.
