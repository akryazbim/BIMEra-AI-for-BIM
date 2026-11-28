# pyrevit-tools-revit (v2.0)

Build, fix and share **pyRevit buttons** (your own tab on the Revit ribbon) with AI, without reading code.

## What it does

- Agrees the names first (extension, tab, panel, button) and says in plain words what the button will change.
- Writes buttons that follow one safe pattern: **preview → Yes/No → change everything in one undo step → clear message**. Running a button twice doesn't duplicate anything.
- Keeps settings in a small JSON file next to the script (Shift+click opens it), so you can change rules without touching code.
- UI recipes: alerts, pick-from-list, progress bars, tables with click-to-zoom, a full WPF window, CSV export.
- Explains how to share tools with a team: a shared folder, or Git with `pyrevit extend`.
- Includes a check list for non-coders before running an AI-written tool on a real model (`references/check-before-you-run.md`).

## Revit versions

Revit **2023, 2024, 2025, 2026 and 2027** with **pyRevit 7** (IronPython 2.7 engine, the same script on every year).

Revit 2023/2024 users: pyRevit 7's output window can crash Revit when Dynamo or another WebView2 pane is open (pyRevit known issue #3806). Close Dynamo before clicking pyRevit buttons on those years.

## Install

- **Claude Code (recommended, it writes the files for you):** copy the [`pyrevit-tools-revit`](pyrevit-tools-revit/) folder into `.claude\skills\` (in your project, or in `%USERPROFILE%\.claude\skills\` for all projects).
- **Claude app:** turn on code execution (Settings › Capabilities), then **Plugins › Skills › + › Upload a skill** and pick [`pyrevit-tools-revit.zip`](pyrevit-tools-revit.zip). You'll copy the files it gives you into your extension folder yourself.

You also need [pyRevit 7](https://github.com/pyrevitlabs/pyRevit) installed.

## First prompt to try

> Make a pyRevit button in a new extension "My Tools" (tab "My Tools", panel "QA") that lists all views not placed on any sheet, in a table where I can click a row to open the view. It must not change the model.

After it's written: pyRevit tab › **Reload**, then click your new button.

## What's inside

| File | What it holds |
|---|---|
| `SKILL.md` | The rules the AI follows |
| `references/extension-layout.md` | Folder layout, `bundle.yaml`, icons |
| `references/script-template.py` | The safe button template |
| `references/ui-recipes.md` | Dialogs, tables, WPF window, CSV, logging |
| `references/versions.md` | What differs per Revit year |
| `references/revit-notes.md` | Revit API gotchas |
| `references/check-before-you-run.md` | Your check list before running a tool on a real model |
| `references/sharing.md` | Sharing with a team |

See the [pyRevit extension sample](../../samples/pyrevit-extension/) for three finished tools.

pyRevit's own skills are GPL-licensed; this skill only refers to them and contains none of their text.
