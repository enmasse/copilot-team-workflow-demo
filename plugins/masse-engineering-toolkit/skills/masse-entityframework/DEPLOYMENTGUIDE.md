# Backward-Compatible EF Core Deployment

Read this reference before planning, scaffolding, reviewing, applying, or deploying schema/data migrations, or changing migration execution. Query-only and schema-neutral mapping changes use the main [Entity Framework skill](SKILL.md) without this deployment procedure.

## Backward-compatible deployment workflow

- Run migrations as a separate deployment step before application deployment or slot swap, while old versions remain live. Use the repository's existing schema project and the release's migration artifact (for example an EF migrations bundle); do not migrate in API startup.
- Assess all consumers of the actual target database, including other feature branches, production/staging slots, and any independently deployed tools. Infrequent schema changes do not remove this requirement.
- Use expand-and-contract whenever a direct change would break existing reads or writes. First add compatible structures, then deploy transition code and backfill as needed. Remove old structures or tighten constraints only after every supported consumer has moved and the agreed application rollback window has closed.
- Renames, drops, type changes, new required values, changed seed meanings, views, stored SQL, defaults, and constraints all need compatibility analysis. An additive column is not automatically safe: consider old inserts and required/default semantics.
- Keep expand, transition/backfill, and contract changes in separate commits. Where stages depend on an intervening deployment, deploy and verify each stage before releasing the next; if the pipeline deploys on push, multiple commits in one push produce only one deployed end state. Do not create commits or push without user authorization.
- Test old application reads and writes against the expanded schema, and new code against the transitional schema using SQL Server and representative data. Verify data preservation, backfill reruns, locking, and constraint behavior. Explicitly report when old-version compatibility has not been tested.
- Before contract, inventory remaining consumers; the deployment of one branch is not evidence that other branches are compatible.
- Migration or verification failures must stop the deployment. If several environments share a database, migrating one of them already changes the database for the others; it is not an isolated rehearsal.
- Serialize migration execution per actual database, not per environment name. Reject histories ahead of or divergent from the release rather than automatically downgrading, skipping unknown migrations, or baselining.
- Roll back applications only to versions compatible with the current schema. Never run migration `Down` automatically on deployment failure; use an explicitly reviewed forward repair or recovery plan.

## Database lifecycle validation

- When changing database initialization or migration execution, exercise the supported lifecycle states with the deployed provider: an absent database, an existing empty database, an already-current database, and repeated execution. Include supported legacy/baseline states when applicable; do not silently adopt an unknown schema.
- Establish database existence before operations that require connecting to it, including pending-migration/history queries. Preserve the repository's provisioning boundary: if a separate process owns creation, verify that prerequisite and fail explicitly rather than adding database creation or migrations to API startup.
- Use disposable test-owned databases and representative permissions. An already-created fixture or mocked migration query cannot establish fresh-database behavior. Verify schema/history and data preservation, not only successful return; report unsupported states and checks blocked by missing provider access. This does not authorize creating, resetting, or migrating a shared database.

## Design-time configuration and artifact checks

- When changing design-time configuration, tooling inputs, or migration artifact generation, identify every affected command and caller, including CI scripts. Run the exact relevant bundle/script commands with explicit CI-like configuration and without inherited developer secrets or local settings; an application build alone does not exercise them.
- Verify expected artifacts are produced and usable by the next step. Keep offline artifact generation separate from applying migrations: demonstrate that offline commands succeed without a reachable database. If the repository's tooling requires a connection value for model construction, scope any non-secret, non-routable placeholder to that offline task only; do not introduce a runtime default or bypass required configuration generally.
- Applying migrations must still require the real explicit target and appropriate authorization. Never use a live/shared database as a fallback for an offline check, and do not treat successful artifact generation as proof that migration execution or database permissions work.

See the consuming repository's deployment documentation for pipeline variables, Azure prerequisites, and rollout details.
