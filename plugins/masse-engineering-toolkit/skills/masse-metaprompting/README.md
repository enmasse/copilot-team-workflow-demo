# Meta-prompting Skill

Develops a reusable prompt through an adaptive interview: one focused question at a time, a concise requirements summary, and refinement until the user explicitly approves the brief.

The final prompt uses **RICCE: Role, Instructions, Context, Constraints, Examples**. It is returned as one copyable Markdown block; missing examples are handled explicitly rather than invented.

Example request: "Use masse-metaprompting to help me create a prompt for reviewing a technical proposal. Ask questions until I am satisfied, then generate the RICCE prompt."

See [SKILL.md](SKILL.md) for the interview, approval gate, output structure, and boundaries. This skill does not execute the resulting prompt or replace [Copilot Customization Creator](../masse-skillcreator/SKILL.md).

Distributed through the shared Masse plugin. Installing the skill is separate from authoring it and does not authorize running or publishing generated prompts.
