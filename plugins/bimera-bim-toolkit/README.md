# bimera-bim-toolkit (plugin 1.1.0)

The Session 3 example of a plugin: skills + an agent in one install, working through your Revit MCP connection.

| Part | What it does |
|---|---|
| Skill `bimera-revit-standards` (v1.1) | Checks or converts a Revit model to the BIMEra naming standard (levels, floor plans, sheets, wall and door type names, the `BMR_Plan_1-100` template and its colour filters). Dry run first, then one undoable step, then verify. Details: [skill README](../../skills/bimera-revit-standards/). |
| Skill `skyline-file-naming` | Checks project file names against a naming convention, with a checker script. Details: [skill README](../../skills/skyline-file-naming/). |
| Agent `standards-checker` | An **independent, read-only checker** (runs on a small, fast model) that audits a model against the standard after a conversion. "The checker is never the author." |

## What you need

- A **Revit MCP already connected to your AI app under the name `revit`** (for example the BIMEra Revit MCP from Session 4, which registers itself as `revit`), with a `send_code_to_revit` tool and AI access set to **Edit + code**. The plugin doesn't start an MCP server itself.
- Revit **2027** (the scripts use the Revit 2024+ API).
- Claude Code or the Claude desktop app.

## Install

- **Claude Code, for one session:** `claude --plugin-dir "<path>\bimera-bim-toolkit"` (the inner folder).
- **Claude desktop app:** upload [`bimera-bim-toolkit.zip`](bimera-bim-toolkit.zip) under **Plugins**.

## First prompts to try

On a **copy** of a model open in Revit:

> Bring this model to BIMEra standards. Dry run first.

After you've applied the changes:

> Use the standards-checker agent to audit this model and give me its table.

## Safety

Work on copies of models. The skill never saves unless asked, renames in place, and never changes geometry. The checker's "read only" comes from its instructions, not from tool permissions (the MCP's code tool can also write), so review its findings like a junior colleague's check.
