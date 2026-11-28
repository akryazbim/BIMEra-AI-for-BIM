# bimera-revit-standards (v1.1)

An example of an **office standard as a skill**: the AI checks a Revit model against the standard, shows a dry-run table, applies the approved changes in **one undo step**, then verifies. Made in Session 3 from two reference models of a fictional office standard ("BIMEra standard").

## What it checks

| Area | Example of the rule |
|---|---|
| Level names | `L00 - Ground`, `L01 - First`, `LRF - Roof` |
| Floor plan names | `L00 - FP - 1-100` |
| Sheet numbers and names | `A-101 Ground Floor Plan`, `Roof Plan` |
| Wall type names | `BMR_WL_EXT_230_Brick` |
| Door type names | `BMR_DR_SGL_900x2100` |
| View template and filters | `BMR_Plan_1-100` with `BMR_Walls-External` / `BMR_Walls-Internal` colour filters |

Hard limits: it renames **in place** only, never changes geometry, level elevations or the types assigned to elements, never deletes or purges, never saves unless you ask. Anything it can't do safely goes to a **For review** list.

## What you need

- **A Revit MCP connected to your AI app** with a `send_code_to_revit` tool (for example the BIMEra Revit MCP from Session 4, with AI access set to **Edit + code**). The skill's scripts in `scripts/` are C# that the MCP runs inside Revit.
- Revit **2027** (the scripts use the Revit 2024+ API).
- Claude Code or the Claude desktop app (local MCP servers don't work in the browser).

## Install

- **Claude Code:** copy the [`bimera-revit-standards`](bimera-revit-standards/) folder into `.claude\skills\`.
- **Claude desktop app:** turn on code execution (Settings › Capabilities), then **Plugins › Skills › + › Upload a skill** and pick [`bimera-revit-standards.zip`](bimera-revit-standards.zip).

Also packaged with an independent checker agent in the [`bimera-bim-toolkit`](../../plugins/bimera-bim-toolkit/) plugin.

## First prompt to try

Open a **copy** of a model in Revit, then:

> Check this model against the BIMEra standards. Dry run only: show me the table, change nothing.

When you're happy with the table: "Apply the Rename and Create rows, then verify."

## Make it your office's standard

The rules live in the table in `SKILL.md`, and the same values are the defaults in `scripts/standards.cs`. Change both together (or ask Claude Code to do it), and bump the version number and change log at the bottom of `SKILL.md`.
