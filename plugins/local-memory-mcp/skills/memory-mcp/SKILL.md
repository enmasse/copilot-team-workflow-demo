---
name: memory-mcp
description: Use the local memory MCP to retrieve relevant context and proactively save durable, non-sensitive information useful to future sessions.
---

# Local Memory MCP

Use this guidance when working with the locally configured `memory` MCP server.

1. Confirm the MCP server is available and inspect the host-provided tool descriptions before calling it. This skill does not define tool names or schemas.
2. For recall, query only for context relevant to the current task. Distinguish retrieved records from assumptions, and do not expose unrelated stored information.
3. You may proactively add a memory without asking when it is accurate, non-sensitive, likely to help in future sessions, and not merely temporary task state. Prefer durable preferences, decisions, and recurring project context; save the minimum useful wording.
4. Ask before adding when the scope or sensitivity is unclear, or when the information conflicts with existing memories. Change or delete existing memories only when the user explicitly asks.
5. Confirm each write succeeded before treating the information as saved. Do not interrupt the current task to request approval for a qualifying memory; briefly mention a material proactive save when relevant.
6. If the server or a needed capability is unavailable, report that limitation. Do not launch the server or bypass it by reading, exporting, or copying its SQLite database.

Never store credentials, tokens, private URLs, or sensitive personal data. Do not persist temporary task details as durable memory.
