# Masse Bicep

Use this skill when authoring, reviewing, or validating Bicep infrastructure for Masse services.

It helps you:
- import the shared infrastructure modules from a pinned checkout
- generate names, tags, and role assignments with the shared `resource` and `rbac` helpers
- reference shared resources such as App Configuration, Key Vault, Log Analytics, hosting plans, and the virtual network
- use Azure Verified Modules with managed identity, private endpoints, and diagnostic settings
- validate with `az bicep build` and `lint`, preview with `what-if`, and deploy through the shared pipeline templates

The skill does not authorize deployments, logins, role grants, or portal changes. See [SKILL.md](SKILL.md) for the full workflow and conventions.
