# Masse Memory MCP

This plugin includes the file-based C# source for the local memory MCP server and the `memory-mcp` skill. Release archives are self-contained and do not require PowerShell or a system .NET runtime. Install the archive whose runtime identifier (RID) matches the target operating system and architecture.

For source development, `server/start.ps1` launches the server with a .NET 11 SDK. It resolves `DOTNET_ROOT`, the per-user .NET directory, and `PATH`, so a per-user SDK works when a system SDK appears first on `PATH`.

## Install from a release

Download the `masse-memory-mcp-<version>-<rid>.zip` archive from the matching `masse-memory-mcp/v<version>` GitHub Release, extract it, and install the resulting plugin directory in a Copilot client that supports Agent Plugins. Do not mix binaries from another RID. The archive's `mcp.json` points to its packaged executable and stores memory under `${PLUGIN_DATA}`.

The source marketplace remains available for development. Its `mcp.json` uses the PowerShell launcher and requires .NET 11; release archives are the canonical runtime installation.

## Storage and privacy

The server stores its SQLite database and settings under the plugin runtime's data directory. The release contains the built server executable but intentionally contains no existing database, configuration, or model cache. The source contains no executable or build output. The server uses Foundry Local for embeddings; its first startup may contact the model catalog and download the configured embedding model.

Memory data is stored locally in an unencrypted SQLite database. Recalled memories become part of the client conversation and may be sent to its model provider or retained in session history. Foundry Local may send minimal process telemetry.

The source files are `server/memory.cs`, `server/MemoryStore.cs`, and `server/Embedder.cs`. The upstream source directory does not include a license file, so this plugin does not claim a license for the included source.
