---
name: masse-azureresourcenaming
description: Propose and validate Azure resource and resource group names using the Masse naming convention (prefix, workload, CAF type, environment, optional region or instance).
---

# Azure Resource Naming

Use this skill when proposing, reviewing, or documenting names for Azure resources or resource groups.

## Goal

Produce names that identify company, workload, resource type, environment, and optional region or instance, while staying within Azure uniqueness and length rules.

## When to use this skill

Use it when you need to:
- name a new Azure resource or resource group
- check whether a proposed name follows the company convention
- choose a CAF resource-type abbreviation
- adjust a name for globally unique types or character limits

## Provisioning scope

Identify the target subscription before proposing a name. If the team provisions resources from shared infrastructure templates, inspect the templates and their inputs and use the generated name rather than inventing a separate name or provisioning resources manually. The convention below supports reviewing the generated name; it does not replace the template's naming logic. If the template and convention appear inconsistent, report the discrepancy instead of overriding the template. Use [Masse Bicep](../masse-bicep/SKILL.md) when authoring templates.

## Required checks

1. Use lowercase only.
2. Concatenate these segments in order:

   | Segment | Min | Max | Required | Description |
   | --- | --- | --- | --- | --- |
   | Prefix | 2 | 2 | Yes | Company name. Always `mx`. |
   | Resource name | 2 | 24 | Yes | Descriptive workload or purpose name. |
   | Resource type | 2 | 8 | Yes | CAF abbreviation. Resource groups use `rg`. |
   | Environment | 3 | 7 | Yes | One of: `prod`, `preprod`, `test`, `dev`, `uat`, `nonprod`. |
   | Optional | 3 | 4 | No | Region code (for example `neu`, `weu`) or instance number (for example `001`). |

3. Default hyphenated pattern:

   ```text
   mx-<resource>-<type>-<env>[-<optional>]
   ```

4. Take the resource-type abbreviation from [Azure CAF resource abbreviations](https://docs.microsoft.com/en-us/azure/cloud-adoption-framework/ready/azure-best-practices/resource-abbreviations). Do not invent abbreviations when CAF defines one.
5. Names must be unique in the resource type's Azure scope. Storage accounts and SQL servers are globally unique because they have public endpoints.
6. Honor Azure per-type length, character, and reserved-name rules. Many resource names are immutable; verify the target type's rename support and migration impact rather than assuming a safe rename is available.
7. Distinguish convention compliance from availability. A proposed name is not verified available unless the resource provider's name-availability check confirms it; listing existing resources is not proof of Azure-wide availability.

## Recommended process

1. Identify the Azure resource type and look up its CAF abbreviation.
2. Choose a short descriptive resource/workload name (2-24 characters, lowercase).
3. Choose the environment token from the allowed list.
4. Add an optional region or instance segment only when needed to disambiguate.
5. Assemble `mx-<resource>-<type>-<env>[-<optional>]`.
6. If the resource type forbids hyphens or is tightly length-limited (especially storage accounts), drop hyphens and concatenate:

   ```text
   mx<resource><type><env>[<optional>]
   ```

7. Validate uniqueness, max length, allowed characters, and that the name does not start or end with a hyphen.
8. If the assembled name exceeds the type's limit, shorten the workload segment within its allowed bounds. Do not silently abbreviate the environment or CAF type; explain any constraint that cannot be satisfied.
9. Prefer recommending a new compliant name over stretching an invalid one. This workflow proposes or validates names; it does not authorize creating, deleting, or recreating resources.

## Common abbreviations

Use CAF when in doubt. Frequent values:

| Resource | Abbreviation |
| --- | --- |
| Resource group | `rg` |
| Azure SQL Database server | `sql` |
| Azure SQL Database | `sqldb` |
| Storage account | `st` |
| Virtual network | `vnet` |
| Subnet | `snet` |
| Network security group | `nsg` |
| Key vault | `kv` |
| App Service | `app` |
| App Service plan | `asp` |
| Virtual machine | `vm` |
| Azure Container Apps | `ca` |
| Azure Container Registry | `acr` |
| Log Analytics workspace | `log` |
| Application Insights | `appi` |

## Region codes

Use 3-4 character codes in the optional segment when a region is needed:

| Region | Code |
| --- | --- |
| North Europe | `neu` |
| West Europe | `weu` |

## Type-specific constraints

- **Resource groups:** same pattern, type `rg`. Example: `mx-analytics-rg-prod`.
- **Most resources:** hyphens allowed. Example: `mx-backend-snet-dev`.
- **Globally unique names:** storage accounts and SQL servers must be unique across Azure, not just inside the resource group.
- **Storage accounts:** 3-24 characters, lowercase letters and numbers only, no hyphens. Example: `mxwebfilesstprod`.
- **SQL servers:** globally unique; lowercase letters, numbers, and hyphens; 1-63 characters; cannot start or end with a hyphen. Prefer `mx-orders-sql-dev-neu` over dropping hyphens unless uniqueness or length forces it.

## Naming examples

- `mx-analytics-rg-prod` — resource group for analytics in production
- `mx-analytics-sql-prod` — SQL server for analytics in production
- `mx-backend-snet-dev` — backend subnet in development
- `mxwebfilesstprod` — storage account for web files in production (hyphens removed, `prod` retained)
- `mx-orders-sql-dev-neu` — Orders SQL server in development, North Europe
- `mx-orders-rg-dev-neu` — Orders resource group in development, North Europe

## What to produce

When asked for a name, return:
- the recommended name
- the segment breakdown (prefix, resource, type, environment, optional)
- the CAF type used
- any uniqueness, hyphen, or length adjustments applied
- whether availability was verified or remains unverified

## Do not

- Use mixed case, underscores, or spaces
- Invent a resource-type abbreviation when CAF already defines one
- Put `server` or the full Azure type name into the resource segment when the type abbreviation already covers it
- Assume a name can be renamed later
- Copy another resource group's name onto a globally unique type without checking Azure-wide uniqueness
- Exceed the resource type's character limit (storage accounts: 24)
