# Masse GitHub Issue Implementation

Use this skill to implement a GitHub Issue end-to-end in a Masse repository.

It helps you:
- read the issue, acceptance criteria or repro steps, comments, labels, and related work before coding
- propose and, only after approval, create independently useful follow-up issues
- create or reuse a branch named `feature/<issue>-<description>` or `bugfix/<issue>-<description>`
- use the GitHub issue number as every applicable Conventional Commit scope and pull-request title
- open a draft pull request linked with `Refs #<issue>` by default
- add issue comments or change issue state and metadata only as explicitly authorized

Start it by asking Copilot to implement a GitHub Issue. It uses the host's GitHub tools or authenticated `gh` CLI and does not authorize commits, pushes, pull requests, or issue changes by itself. See [SKILL.md](SKILL.md) for the full workflow.
