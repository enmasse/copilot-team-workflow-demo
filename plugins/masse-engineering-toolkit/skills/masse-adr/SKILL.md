---
name: masse-adr
description: Create, review, and apply Architecture Decision Records so design decisions are documented and existing architectural context is respected.
---

# Architecture Decision Records

Use this skill when making, reviewing, or implementing a significant architectural or design decision.

## Goal

Keep important architectural decisions explicit, discoverable, and aligned with the existing system. Read prior decisions before proposing changes, and record new decisions when they affect structure, boundaries, technology, data, deployment, or long-term maintenance.

## When to use this skill

Use it when:

- Choosing or changing an architectural pattern, boundary, dependency, or integration.
- Introducing or removing a framework, library, persistence strategy, or communication mechanism.
- Changing API, event, data, security, deployment, or ownership contracts.
- Making a decision with meaningful trade-offs or consequences beyond one local implementation.
- Reviewing code whose rationale is unclear and may be explained by an existing ADR.

Do not create an ADR for routine bug fixes, formatting, local refactors, or implementation details with no lasting architectural consequence.

## ADR location and numbering

Masse records ADRs in the Azure DevOps wiki of the project, not as files in the repository.

- The index is the wiki page `Architectural-Decision-Records`. Read it and the related ADR pages before you propose or implement a decision.
- Create each new ADR as its own wiki page and add it to the index.
- Numbering is global: take the next free `ADR-NNNN` from the index. Do not create domain-prefixed numbers for new ADRs. Historical domain-prefixed pages keep their names.
- When editing an existing wiki page, including the index, use the page's ETag/version for concurrency so that no one else's change is overwritten.
- Use an in-repository ADR folder only when the project has explicitly chosen one; then follow that folder's existing naming convention.
- Search all existing ADRs for related decisions, constraints, terminology, and superseded records.
- Treat existing ADRs as architectural context, not as an automatic veto; identify whether a new decision supersedes or amends one.

## Required ADR structure

Use a concise Markdown record containing:

- **Title:** A short decision statement.
- **Status:** Proposed, Accepted, Superseded, Deprecated, or Rejected.
- **Date:** For a new ADR, use today's actual date in `YYYY-MM-DD` format; do not infer it from neighboring ADRs. Preserve historical decision dates when updating lifecycle metadata.
- **Context:** The problem, forces, constraints, and relevant existing architecture.
- **Decision:** The chosen approach stated clearly and specifically.
- **Consequences:** Benefits, costs, risks, operational effects, and follow-up work.
- **Alternatives considered:** Important alternatives and why they were not selected.
- **Related decisions:** Links to related or superseded ADRs when applicable.

Adapt the exact headings to an existing repository template when one is already established.

## Recommended process

1. Determine whether the decision has lasting architectural significance.
2. Find and read all relevant existing ADRs before designing or implementing the change.
3. Summarize applicable constraints and identify conflicts with the proposed direction.
4. Discuss or establish the decision status before treating a proposal as accepted.
5. Create the ADR as a new wiki page with the next global `ADR-NNNN` number and add it to the index.
6. Record context, the decision, alternatives, consequences, and related decisions without hiding trade-offs.
7. If replacing an existing decision, keep the new record Proposed until approved; only then mark the old ADR Superseded and link both records.
8. Implement the approved decision while following the ADR's stated boundaries and consequences.
9. If implementation reveals a material change, revise a Proposed ADR or create a superseding ADR for an Accepted decision rather than silently diverging or rewriting history.
10. Validate the implementation with the relevant builds, tests, documentation, and architecture checks.

## Reading ADRs during implementation

Before changing architecture:

- Read the most recent relevant ADRs and any records they supersede.
- Check status; do not treat Proposed or Rejected records as current guidance.
- Extract explicit constraints, ownership boundaries, technology choices, and rejected alternatives.
- Preserve decisions that remain valid and identify the precise reason for any deviation.
- Refer to the applicable ADR in implementation notes, pull requests, or code documentation when the repository workflow supports it.

## Decision quality checks

- The problem and decision are distinct and understandable.
- The chosen approach is specific enough to guide implementation.
- Alternatives and meaningful trade-offs are documented.
- The status accurately reflects approval and lifecycle.
- Related and superseded decisions are linked.
- The record does not claim certainty where risks or open questions remain.
- The implementation does not silently contradict an accepted ADR.

## Do not

- Do not create duplicate ADRs without checking for an existing decision.
- Do not edit an accepted ADR to rewrite history; supersede it with a new ADR when the decision changes.
- Do not use an ADR as a substitute for implementation details, API documentation, or task tracking.
- Do not record a decision as accepted without the appropriate project approval or user direction.
- Do not omit rejected alternatives or consequences merely to make the decision appear obvious.
- Do not implement a significant architectural change without either an applicable ADR or an explicit decision that documenting it is unnecessary.
