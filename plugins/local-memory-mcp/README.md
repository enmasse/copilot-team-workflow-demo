# Local Memory MCP

This plugin includes the file-based C# source for the local memory MCP server and the `memory-mcp` skill. It runs the source with the .NET 11 SDK; the SDK must be installed and `dotnet` available on `PATH`.

The server stores its SQLite database and settings under the plugin runtime's data directory. No existing database, configuration, executable, or build output is included. The source uses Foundry Local for embeddings; its first startup may contact the model catalog and download the configured embedding model.

Memory data is stored locally in an unencrypted SQLite database. Recalled memories become part of the client conversation and may be sent to its model provider or retained in session history. Foundry Local may send minimal process telemetry.

The source files are `server/memory.cs`, `server/MemoryStore.cs`, and `server/Embedder.cs`. The upstream source directory does not include a license file, so this plugin does not claim a license for the included source.
