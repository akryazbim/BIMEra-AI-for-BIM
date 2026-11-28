# Plugins

A **plugin** bundles several pieces into one install: skills, agents (helpers with their own instructions), connectors to tools such as a Revit MCP, and project templates.

| Plugin | Session | What's in it | Works in |
|---|---|---|---|
| [`revit-addin-toolkit`](revit-addin-toolkit/) | 6 | 4 skills for building C# Revit add-ins (code, modern windows, testing, MSI packaging) + a `CLAUDE.md` project-memory template | Claude Code |
| [`bimera-bim-toolkit`](bimera-bim-toolkit/) | 3 | The `bimera-revit-standards` and `skyline-file-naming` skills + a read-only `standards-checker` agent | Claude Code, Claude desktop app |

## Each plugin folder contains

- `README.md`: what it does, what it needs, how to install
- `<name>.zip`: ready to upload
- `<name>/`: the plugin itself (with `.claude-plugin/plugin.json` inside)

## Install

- **Claude Code, for one session:** `claude --plugin-dir "<path>\<name>"` (the inner folder).
- **Claude Code, per project:** copy the plugin's `skills\` folders into `<your project>\.claude\skills\` (and agents into `.claude\agents\`).
- **Claude desktop app:** upload the zip under **Plugins** (paid plans). Plugin agents work in Claude Code and the desktop app, not in plain chat.

Only install plugins you have read: they are instructions for an AI that can act on your files and models.
