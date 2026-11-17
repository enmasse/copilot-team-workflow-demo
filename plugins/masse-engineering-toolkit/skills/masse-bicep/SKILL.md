---
name: masse-bicep
description: Author, review, and validate Bicep infrastructure for Masse services using shared modules, naming helpers, RBAC definitions, Azure Verified Modules, and pipeline templates.
---

# Masse Bicep

Use this skill when creating, changing, reviewing, or validating Bicep templates, `.bicepparam` files, or infrastructure pipelines for Masse services.

## Goal

Produce Bicep that reuses the team's shared building blocks. The Bicep should be consistent across environments, lint-clean, least-privilege, free of secrets, and deployed through pipelines rather than by hand.

## When to use this skill

Use it when you need to:
- add or change Azure resources for a Masse service
- wire a service to shared resources such as App Configuration, Key Vault, Log Analytics, Application Insights, hosting plans, Service Bus, or the virtual network
- add role assignments, private endpoints, diagnostic settings, or alerts
- set up or review a service's infrastructure pipeline
- review a Bicep change for Masse conventions

## Relationship to other guidance

- [masse-azureresourcenaming](../masse-azureresourcenaming/SKILL.md) owns the naming convention. In Bicep, names come from shared naming helpers; do not assemble them by hand.
- [masse-azuresdk](../masse-azuresdk/SKILL.md) owns application code that calls Azure. This skill provisions the resources and role assignments that code depends on.
- [masse-softwarearchitecture](../masse-softwarearchitecture/SKILL.md) owns technology selection. Bicep is the default for Azure infrastructure. Do not convert existing ARM JSON templates unless a migration has been agreed.
- The shared infrastructure repository's README is the source of truth for shared resources, modules, and templates. Read the module source at the version the repository pins rather than relying on memory.

## Scope

Repository-local infrastructure guidance takes precedence over this skill. Report any conflicts instead of silently overriding them.

## Service repository layout

A service normally keeps its infrastructure in `infrastructure/`:

| File | Purpose |
| --- | --- |
| `main.bicep` | Subscription-scoped entry point (`targetScope = 'subscription'`) that creates the service resource group and resources. |
| `main.<env>.bicepparam` | One per environment (`dev`, `test`, `preprod`, `prod`). Each contains `using 'main.bicep'` and sets `environment`. |
| `azure-pipelines-infrastructure.yml` | Pipeline that calls the shared infrastructure and configuration templates. |
| `appConfiguration.json`, `appConfiguration-<env>.json` | Service App Configuration key-values, imported by the configuration template. |
| `keyVaultSecrets.json`, `keyVaultSecrets-<env>.json` | Secret names only, with `<PLACEHOLDER>` values. |

Follow the repository's existing layout when it differs.

## Required conventions

1. **Shared modules.** Import the shared infrastructure modules through a relative checkout path, and pin the checkout to a released tag in pipelines. Never copy shared modules into a service repository.
2. **Service identity.** Register a new service in the shared infrastructure repository first, through its own pull request and a released tag. Do not define a local substitute.
3. **Names.** Generate every name with the shared naming helper. If the resource type is missing from the helper, extend the shared repository rather than hard-coding a name.
4. **Tags.** Apply the shared tag helper to every resource that supports tags.
5. **Shared resources.** Reference shared resources through the shared module outputs, such as the App Configuration endpoint, Log Analytics ID, private endpoint subnet ID, and hosting plan IDs. Do not provision duplicate per-service stores, workspaces, vaults, or plans unless that has been explicitly agreed.
6. **Resources.** Prefer Azure Verified Modules (`br/public:avm/...`) pinned to an explicit version, matching the versions already used in the repository where possible. Use shared helpers for private endpoints and diagnostic settings.
7. **Identity and access.**
   - Use system-assigned managed identities and data-plane RBAC roles instead of access keys or connection strings.
   - Take principals and role definitions from the shared RBAC module.
   - Grant the narrowest role at the narrowest scope, and keep access reduced in `prod`. Add new principals or roles to the shared RBAC module rather than as local GUIDs.
8. **Networking.** Use the shared virtual network subnets and private endpoints, and keep `publicNetworkAccess` disabled where the service supports it. Changes to network security rules or address ranges belong in the shared repository.
9. **Observability.** Send diagnostic settings to the shared Log Analytics workspace and connect apps to the shared Application Insights. Add alerts with an action group where operational failure would otherwise go unnoticed.
10. **Configuration and secrets.**
    - Put application settings in App Configuration through `appConfiguration*.json` and the configuration pipeline. Do not create or change keys in the portal.
    - Key Vault entries are shared per environment, so give secret names a service-specific prefix. Secret values never go in source.
    - Never place secrets in outputs, parameter defaults, or `.bicepparam` files. Use `@secure()` for sensitive parameters.
11. **Environment differences.** Express environment differences through `environment` conditions in `main.bicep` or the per-environment parameter files. Use an identifier parameter only for dev feature environments.
12. **Linting.** Keep templates lint-clean under the repository's `bicepconfig.json`. Do not suppress a rule without a comment explaining why.

## Deployment model

- Deploy through the shared pipeline template. It lints the template and then deploys at subscription scope in `Incremental` mode to each listed environment. Feature branches typically deploy to `dev` only; `main` deploys to the higher environments.
- Incremental mode does not delete resources that are removed from a template. Treat removals, renames, and SKU or replacement-forcing changes as migrations. State the manual cleanup or recreation steps and their data impact.
- Many resource names are immutable, and changing a name helper or identifier creates new resources. Check the impact before changing naming inputs.

## Recommended process

1. Read the repository's `infrastructure/` files, pipeline, and pinned shared-module tag. Then read the shared modules used at that tag.
2. Decide which needs are covered by shared resources and which need service-owned resources. Identify any shared-repository changes needed first, such as a new service entry, resource type, principal, role, or network rule.
3. Implement the change using the conventions above, keeping edits close to the existing structure and grouping.
4. Validate locally with `az bicep build --file infrastructure/main.bicep` and `az bicep lint --file infrastructure/main.bicep`. Also build each changed `.bicepparam` file with `az bicep build-params`.
5. When authorized and logged in to the dev subscription, preview the change with `az deployment sub what-if` against `dev`. Review deletions, replacements, and role-assignment changes. Do not deploy to test, preprod, or prod from a workstation.
6. Report the resources, roles, and network changes; any shared-repository prerequisites; the validation that was run; and any migration or manual cleanup steps.

## Do not

- Hard-code resource names, tags, principal object IDs, role definition GUIDs, address ranges, or subscription IDs that the shared modules already define.
- Copy shared modules into a service repository, or reference an unpinned branch from a pipeline.
- Use access keys, SAS tokens, or connection strings where managed identity and RBAC are supported.
- Put secret values in templates, parameter files, outputs, or configuration JSON.
- Deploy, run `what-if`, log in, grant roles, or change portal configuration without explicit authorization.
- Treat a successful build or lint as proof that a deployment will succeed or that it is non-destructive.
