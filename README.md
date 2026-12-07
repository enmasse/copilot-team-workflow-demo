# Copilot Team Workflow Demo

A synthetic example for a talk about turning an individual Copilot workflow into something a team can review, reuse, and maintain.

## What's here

- `plugins/sample-service-toolkit/` — a small Agent Plugins 1.0 plugin with one skill and one Copilot-specific agent.
- `plugins/masse-memory-mcp/` — an Agent Plugins 1.0 plugin with the file-based memory MCP source and a skill for retrieval, user-consented memory writes, and session handoffs. Source development requires the .NET 11 SDK; release packages are self-contained. SQLite data and build output are not included.
- `plugins/masse-engineering-toolkit/` — a fuller team toolkit: 21 `masse-*` skills (architecture, C# and .NET, Blazor, WebGL, falling-block games, Azure SDK and Bicep, testing, conventional commits, GitHub Issues, and skill authoring) plus the `masse-review-comments` GitHub pull-request agent, the `masse-presentation` iterative HTML presentation agent, and an always-on `masse.mdc` rules file.
- `.github/plugin/marketplace.json` — a marketplace catalog for local demo use.
- `sample-project/` — an intentionally small Node.js service to use as the agent's task context.
- `presentation/index.html` — a self-contained, keyboard-navigable HTML slide deck.

Everything in the sample plugin and project is invented for demonstration.

## Try the plugin locally

Register the marketplace from GitHub so fresh sessions resolve the same source:

```sh
copilot plugin marketplace add enmasse/copilot-team-workflow-demo
copilot plugin marketplace browse team-practice-demo
```

For development, install a plugin directly from the repository root:

```sh
copilot plugin install ./plugins/sample-service-toolkit
```

Or install marketplace entries from the repository marketplace:

```sh
copilot plugin install sample-service-toolkit@team-practice-demo
copilot plugin install masse-engineering-toolkit@team-practice-demo
copilot plugin install masse-memory-mcp@team-practice-demo
```

`masse-engineering-toolkit` has version-only releases under `masse-engineering-toolkit/v<version>`. It remains source-distributed because it contains no MCP binary. `masse-memory-mcp` also has a source entry for development, but its `masse-memory-mcp/v<version>` releases publish RID-specific, self-contained archives and checksums as the canonical runtime installation.

For the demo task, ask the `sample-service-helper` agent to add a `GET /health` endpoint to `sample-project`, returning a small JSON health response. Review the change and run the existing tests with:

```sh
cd sample-project
node --test
```

## Sharing and repository access

This repository is private under a personal GitHub account. The direct local-checkout flow above is intended for the owner's development. GitHub's marketplace guidance says private marketplaces should be hosted in an organization and that users need repository read access. Before sharing this plugin as a private marketplace with a team, move the marketplace to an appropriate organization-owned repository and verify each member's access.

Copilot plugin support and installation details vary by surface. See the [Copilot CLI plugin guide](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/plugins-finding-installing) and [marketplace sharing guide](https://docs.github.com/en/copilot/how-tos/copilot-on-github/customize-copilot/create-and-share-plugin-marketplaces).

## Presentation

Open `presentation/index.html` in the embedded HTML viewer or a browser. Use the arrow keys, Page Up/Page Down, Home/End, or the on-screen controls to navigate. Each slide can be reopened with its `#slide-N` URL fragment; use the browser's print command for one slide per page.
