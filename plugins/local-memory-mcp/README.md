# Local Memory MCP

This plugin includes the file-based C# source for the local memory MCP server and the `memory-mcp` skill. `server/start.ps1` launches it with a .NET 11 SDK, which it looks for in `DOTNET_ROOT`, `~/.dotnet`, and `PATH` (so a per-user install works even when a system SDK is first on `PATH`). The server fails with a clear message if none is found.

The server stores its SQLite database and settings under the plugin runtime's data directory. No existing database, configuration, executable, or build output is included. The source uses Foundry Local for embeddings; its first startup may contact the model catalog and download the configured embedding model.

Memory data is stored locally in an unencrypted SQLite database. Recalled memories become part of the client conversation and may be sent to its model provider or retained in session history. Foundry Local may send minimal process telemetry.

The source files are `server/memory.cs`, `server/MemoryStore.cs`, and `server/Embedder.cs`. The upstream source directory does not include a license file, so this plugin does not claim a license for the included source.
