# Local Memory MCP

This plugin configures Copilot to launch the `memory.exe` MCP server over stdio and includes the `memory-mcp` skill for safe retrieval and maintenance of durable context. Install the server separately and make `memory.exe` available on `PATH` before using the plugin.

The server executable and its SQLite data are not included. The existing MCP configuration points to a machine-specific executable path, so this plugin uses the executable name rather than copying that path or any local data.
