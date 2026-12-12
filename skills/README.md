# Skills

A **skill** is a small folder of instructions (a `SKILL.md` file, sometimes with reference notes and scripts) that the AI reads when your request matches it. Claude only sees each skill's name and one-line description until it needs the rest, so installed skills cost almost nothing until they're used.

| Skill | Session | What it does | Revit |
|---|---|---|---|
| [`addon-security-check`](addon-security-check/) | 8 | Checks a downloaded skill, plugin, MCP server, Revit add-in, pyRevit extension, Dynamo package or project folder **before you install or open it**. Reads the code without running it and gives a plain-English verdict: LOW RISK, CAUTION, HIGH RISK or DO NOT INSTALL. | Not needed |
| [`aps-dev`](aps-dev/) | 7 | Builds Autodesk Platform Services (APS) tools safely: uploads a Revit model, converts it, shows it in a web viewer you can send, reads properties for QA without Revit. Keeps your secret in `.env`, says what each step costs. | Not needed for the web parts |
| [`dynamo-python-revit`](dynamo-python-revit/) | 5 | Helps with Dynamo: asks "nodes or Python?", writes Python Script node code with a preview switch, fixes pasted errors. | 2023–2027 |
| [`pyrevit-tools-revit`](pyrevit-tools-revit/) | 5 | Builds pyRevit buttons and extensions: preview first, Yes/No, one undo, clear errors, sharing with a team. | 2023–2027 (pyRevit 7) |
| [`bimera-revit-standards`](bimera-revit-standards/) | 3 | Checks or converts a model to an office naming standard (levels, plans, sheets, wall and door types, view template, filters) through a Revit MCP. Dry run, apply, verify. | 2027 (scripts use the 2024+ API) |
| [`skyline-file-naming`](skyline-file-naming/) | 2 | Checks project file names against an ISO 19650-style naming convention, with a small checker script. A simple first skill to learn from. | Not needed |

## Each skill folder contains

- `README.md`: what it does, how to install it, a first prompt to try
- `<name>.zip`: ready to upload to the Claude app
- `<name>/`: the skill itself (copy this folder for Claude Code)

## Install

**Claude app:** Settings › Capabilities › turn on code execution and file creation. Then **Plugins › Skills › + › Upload a skill** and pick the zip (don't unzip it).

**Claude Code:** copy the inner `<name>` folder (the one with `SKILL.md`) into `<your project>\.claude\skills\` (one project) or `%USERPROFILE%\.claude\skills\` (all projects).

## Make it yours

Skills are plain text. Open `SKILL.md`, change the rules to match your office, and keep a version number and a short change log at the bottom so you know which copy is current. In Claude Code you can simply ask: "Update the skill so that …". In the Claude app, upload the new zip to replace the old one.
