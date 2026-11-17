# Masse Work Item Implementation

Use this skill when implementing an Azure DevOps User Story, Bug, or Task in a Masse repository.

It helps you:
- read the work item, its acceptance criteria or repro steps, comments, and related items before coding
- break a User Story into child Tasks once you approve the list, and move each task to `Active` and `Closed` as its part is implemented and verified
- ask which team lane you work in and move the story or bug to that swim lane
- name branches `feature/<id>-<description>` or `bugfix/<id>-<description>`
- scope every commit and the pull request title with the work item ID
- open a draft pull request linked to the work item
- update the story or bug state and comments only as authorized, without resolving or closing it on your own

Start it by asking Copilot to implement a work item. It uses the Azure DevOps MCP server and does not authorize commits, pushes, or work item changes by itself. See [SKILL.md](SKILL.md) for the full workflow.
