# pyRevit extension: BIMEra Demo

A pyRevit extension with three tools from Session 5, written with AI using the [`pyrevit-tools-revit`](../../skills/pyrevit-tools-revit/) skill. It adds a **BIMEra Demo** tab to the Revit ribbon.

| Panel | Button | What it does | Changes the model? |
|---|---|---|---|
| Standards | **Sheet Standardiser** | Renames sheet numbers and names to the standard in `sheet_rules.json` (default: `A-101 Ground Floor Plan`, `A-102 First Floor Plan`, …, `Roof Plan`). Preview first. | Yes, one Ctrl+Z undoes it |
| Coordination | **Duct Openings** | Cuts an opening (duct size + 50 mm each side) wherever a duct passes through a wall, using its own `BIMEra_Wall_Opening.rfa` family. A second run adds no duplicates. | Yes, one Ctrl+Z undoes it |
| QA | **Model QA** | A dashboard window: rooms not placed / not enclosed / unnamed, views not on sheets, warnings, in-place families, imported CAD. Filter, click to zoom, export CSV. | No (reads only) |

Shift+click Sheet Standardiser or Duct Openings to open its settings file.

## Revit version

Written for **Revit 2027** with **pyRevit 7**.

## Install (shared-folder way)

1. Install [pyRevit 7](https://github.com/pyrevitlabs/pyRevit).
2. Copy the folder [`BIMEra Demo.extension`](BIMEra%20Demo.extension/) into a folder of your choice, for example `D:\pyRevit-Extensions\`.
3. In a command prompt: `pyrevit extensions paths add "D:\pyRevit-Extensions"`
4. In Revit: pyRevit tab › **Reload**. The **BIMEra Demo** tab appears.

The extension's own [README](BIMEra%20Demo.extension/README.md) also shows the Git way (`pyrevit extend`) and how to update.

## Learn from it

- Each button's `script.py` holds only the dialogs; the logic is in `lib/bimera_demo/` (no user interface), which keeps it easy to check.
- Settings live in JSON files next to the scripts, not in the code.
- Every change runs in one transaction named after the tool, so it is one Undo step.

**Run new tools on a copy of your model first.** These are teaching examples, not certified production tools.
