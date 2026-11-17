# Entity Framework Core Skill

Guidance for changing EF Core entities and `DbContext` mappings, creating and reviewing migrations, troubleshooting design-time tooling, and validating schema changes.

Includes context concurrency, cancellation, and provider-aware testing safeguards; query-only changes do not require migrations.

For schema/data migrations or changes to migration execution, read [DEPLOYMENTGUIDE.md](DEPLOYMENTGUIDE.md). It preserves the separate expand, transition/backfill, and contract stages, old-version compatibility testing, and controlled migration deployment procedure without loading those details for query-only work. It also covers absent/existing database lifecycle checks and exact offline artifact-command validation when initialization or design-time tooling changes.

See [SKILL.md](SKILL.md) for the complete workflow. Pipeline topology and environment-specific deployment rules belong in the consuming repository's documentation.
