---
name: masse-softwaretesting
description: Design and review automated tests across languages using risk-based coverage, test-driven development, Arrange-Act-Assert, and meaningful interaction verification.
---

# Software Testing

Use this skill when choosing test boundaries, writing or reviewing test scenarios, or assessing coverage. It owns shared test design, not framework APIs, runners, or environment setup.

## Scope and related guidance

- Read repository instructions, domain contracts, and representative tests first. Preserve established frameworks, fixtures, licensing constraints, and intentional legacy expectations.
- Use [Software Architecture](../masse-softwarearchitecture/SKILL.md) when responsibility boundaries or domain contracts need design work, not for routine test syntax.
- Use [masse-dotnettesting](../masse-dotnettesting/SKILL.md), [masse-pester](../masse-pester/SKILL.md), [masse-reactvite](../masse-reactvite/SKILL.md), or [masse-playwright](../masse-playwright/SKILL.md) for framework-specific authoring, isolation, and execution.
- Follow the shared instructions for clocks, logging dependencies, and test namespaces. Test-design guidance does not authorize framework migrations or live/shared-environment operations.

## Test boundaries and coverage

- Test public behavior rather than private implementation details. Use focused unit tests for business rules, integration tests for persistence/transport/DI boundaries, and end-to-end tests for actual journeys.
- Derive cases from preconditions, observable postconditions, domain invariants, and meaningful failure consequences. An unsuccessful business outcome need not be an exception.
- Cover the primary success path, relevant edge cases, invalid inputs, and external-boundary failures. Add a regression test for each bug fixed when practical.
- For a changed shared contract, inventory affected consumers and lifecycle states, then map relevant success/rejection/failure cases to checks at their real boundaries. Include read, calculation, and export paths when they can encounter the same failure; passing write-path tests alone do not cover them. Keep the matrix proportionate to the affected behavior, not every possible combination.
- Verify business-critical checks directly through application/domain entry points, not only controllers. Test value-object invariants at their construction/update/materialization boundary; let downstream tests focus on operation-specific rules.
- Preserve literal expected wire, storage, and log representations when compatibility matters. Do not compute expected values using the same production transformation under test.
- When a shared default or fallback changes, use focused parameterized cases for affected initialization, blank-input normalization, and output paths. Assert literal domain expectations, including intentionally different representations; comparing consumers only with the same shared constant can let an incorrect value pass everywhere.
- Cover concurrent updates, duplicate allocation, retries, partial failures, units/precision, and cancellation when they affect the contract. Verify token forwarding, already-canceled and in-flight cancellation, and absence of unintended later side effects or misleading diagnostics.
- Coordinate concurrency and cancellation with controllable tasks or explicit synchronization, not sleeps or timing guesses. Check cleanup and result application when work completes after cancellation.
- Do not inflate coverage with trivial getters, incidental implementation traces, or unreachable paths. Update consumers and tests together when an authorized shared-contract change occurs.
- Do not infer adequate coverage from line percentages alone; check the required behaviors, invariants, and meaningful failure paths explicitly.

## Test-driven development

- Prefer practical red-green-refactor for new behavior and bug fixes. Add characterization tests before refactoring uncovered legacy behavior.
- **Red:** Run a focused test and confirm it fails for the intended missing behavior or reproduced bug, not broken setup.
- **Green:** Implement the smallest correct change while preserving domain invariants.
- **Refactor:** Improve structure with the focused test and relevant existing tests green.
- Keep this proportionate: documentation-only changes do not need artificial application tests.

## Arrange-Act-Assert

- Keep one clear AAA flow and one cohesive scenario per test. Arrange meaningful inputs, expected values, dependencies, and state; Act on the behavior under test; Assert observable results and contract-relevant side effects.
- Keep setup distinct from execution, use descriptive names, and avoid helpers that hide the scenario. Multiple related assertions are appropriate; AAA does not mean one assertion per test.
- Split repeated independent AAA blocks into separate tests or parameterized cases. A workflow or concurrency scenario may require several coordinated operations and intermediate checks; preserve their necessary ordering.
- Exception-assertion helpers can combine Act and Assert. Execute the operation only once and await asynchronous assertions.
- Separate logical phases with whitespace. Use comments where useful or required by repository conventions, not mechanically.
- For phase comments: omit labels for assertion-only tests; use `Arrange` and `Act & Assert` when preparation precedes an assertion that executes the operation; keep `Act` and `Assert` separate when execution precedes verification. Physical line count does not determine phases. See [the minimal-test examples](AAA.md) when choosing labels.

## Mocks and interaction verification

- Use strict interaction mocks where the existing framework supports them. Match scenario-significant arguments rather than broad matchers that hide mistakes; do not assume all frameworks have a strict mode.
- Strictness rejects unmatched calls but does not prove a configured call occurred. Explicitly verify required interactions, meaningful arguments, and counts; verify order only when the contract requires it.
- If the framework lacks strict mode, use its supported verification facilities without claiming equivalent immediate rejection or introducing a wrapper or replacement framework.
- Verify behavior, not the complete internal call trace. Use broad "verify all" or "no other calls" assertions only when every setup or the absence of other calls is part of the scenario's contract.
- Prefer a simple stub, fake, or deterministic real collaborator when only data/state matters. Do not mock every dependency or make production dependencies optional for tests.
- Keep framework-specific setup and verification syntax with the owning implementation skill.

## Workflow and handoff

1. Identify the behavior, owning boundary, domain risks, and existing execution/isolation constraints.
2. Select focused success, boundary, and failure cases; write them with the existing fixtures and shared rules above.
3. Use the relevant framework skill to execute the smallest covering scope and confirm the intended cases actually ran.
4. Report actual coverage, skipped/blocked checks, and live/provider limitations. Zero selected tests, an all-skipped run, or a mocked boundary is not proof of end-to-end correctness.
