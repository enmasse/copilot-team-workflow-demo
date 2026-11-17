# Azure SDK and Identity for .NET Skill

Implementation and testing guidance for modern .NET Azure SDK integrations, especially workload credentials, Blob Storage, and Table Storage.

Covers deterministic deployed identity, reuse of approved Masse configuration/credential wrappers, client and stream lifetimes, pagination, conditional writes, retries, explicit failures, safe diagnostics, and offline test seams. Does not replace infrastructure, naming, end-user authentication, or Foundry workflows.

See [SKILL.md](SKILL.md) for the workflow and official references. Shared architecture and cancellation rules stay with [Software Architecture](../masse-softwarearchitecture/SKILL.md); test-suite integration belongs with [Masse .NET Testing](../masse-dotnettesting/SKILL.md).

Distributed through the shared Masse plugin. Installing guidance does not install SDKs, acquire credentials, grant roles, deploy resources, or authorize live-service tests.
