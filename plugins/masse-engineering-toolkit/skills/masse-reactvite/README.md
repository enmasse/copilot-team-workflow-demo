# React and Vite Skill

Implementation and review guidance for React applications built with Vite, including components, hooks, state/effects, routing, authenticated API access, accessible interaction, and Vitest/component tests.

Applies the [technology guide's TypeScript recommendation](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md#problem-oriented-starting-points) to all frontend application code, including frontend tests, while respecting explicit repository exceptions and requiring an agreed scope for JavaScript migration. Preserves repository-specific UI, forms, state-management, identity, and build choices. Complements local UI/design skills rather than replacing them; shared architecture and test-structure rules remain with their existing owner.

Identifies the package manager from manifest/CI metadata and lockfile names rather than reading whole lockfiles. Uses targeted installed-package queries for version checks, distinguishing installed versions from locked ones without installing dependencies solely for discovery.

Preserves existing error handling, UI-text conventions, and locale-aware formatting, including browser-locale number formatting where used, independently of whether UI text is translated. ProblemDetails display guidance applies only when the API returns that format and repository-local guidance calls for it; it does not require adding a parser or translation layer.

For changed UI, preserves automation contracts using the [UI testability guidance](../masse-playwright/SKILL.md#ui-testability-and-change-verification) for locator design and available repository-local checks for verification. This does not require Playwright installation or access to a tester-owned E2E repository. External E2E coverage is reported for the owning team's follow-up, not assumed executable from the application repository. Repository-local guidance owns test-ID naming and enforcement; shared classes are not a testability defect.

See [SKILL.md](SKILL.md) for the workflow, version/configuration checks, cancellation and stale-response handling, public client-environment safeguards, and verification limits. Use [Playwright](../masse-playwright/SKILL.md) only for explicitly assigned browser/API test work with an available, authorized suite, and the [technology guide](../masse-softwarearchitecture/TECHNOLOGYGUIDE.md) for framework selection.

Distributed through the shared Masse plugin; installing the skill does not install application packages or migrate existing applications.
