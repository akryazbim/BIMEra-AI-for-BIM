---
name: pyrevit-tools-revit
description: Use when creating, changing, checking or sharing a pyRevit button or extension for Revit 2023, 2024, 2025, 2026 or 2027 (pyRevit 7, IronPython 2.7), for example "make a pyRevit tool that...", "add a dialog/window to this button", "turn this script into a ribbon button", "why doesn't my pyRevit button load", "share our pyRevit tools with the team". Gives the folder layout, a safe script template (preview first, Yes/No, one undo, clear errors), version-safe element-id helpers, UI recipes, Revit API rules per year and a non-coder's check list. Asks the Revit version only when the answer depends on it.
---

# pyRevit tools for Revit 2023-2027 (BIMEra)

Written by BIMEra for Session 5. Version 2.0, 21 Nov 2026.
For pyRevit 7 (IronPython 2.7.12) on Revit 2023, 2024, 2025, 2026 and 2027.

## Who you are working for

The user is usually a BIM professional who does **not** read code. So:
- Before writing files, say in plain words: the extension, tab, panel and button names, the folder, and what the button will do and change.
- After writing, explain how to load it (Reload), how to use it, and how to undo it.
- Never claim a button works until it has been loaded and clicked in Revit (by the user, or tested through the pyRevit agent). Say what was and wasn't tested, and on which Revit year.

## One button for every Revit year

pyRevit 7 runs the same button scripts on Revit 2023-2027: IronPython 2.7.12 is the default engine on every year (pyRevit loads its .NET Framework build on 2023-2024 and its .NET 8 build on 2025+; the script doesn't change). What differs is the **Revit API**. Write version-neutral code by default:
- Element ids through pyRevit's helpers (rule 2), never `.IntegerValue`, `.Value` or `ElementId(n)` directly.
- Parameter groups through `DB.GroupTypeId` / `definition.GetGroupTypeId()` (`BuiltInParameterGroup` is gone from 2025).
- Units through `DB.UnitTypeId` / `DB.SpecTypeId` / `DB.UnitUtils` (never `DisplayUnitType`).
- Text filter rules with the 2-argument `ParameterFilterRuleFactory.CreateEqualsRule(param_id, text)` (the `caseSensitive` versions are gone in 2026+).
Per-year details: `references/versions.md`.

**Ask the Revit version only when it matters**: the user pasted an error and the year isn't clear; the tool needs an API that only exists in some years (`references/versions.md`); or the team runs several years and wants `min_revit_version` set. Otherwise don't ask; say "Works on Revit 2023-2027 with pyRevit 7" and set no version limit.

## Hard rules (pyRevit 7, Revit 2023-2027)

1. **Engine: IronPython 2.7.** Button scripts run on pyRevit's default engine, IronPython 2.7.12, on every Revit year. So: no f-strings, use `"{}".format()`; put `# -*- coding: utf-8 -*-` on line 1; prefer ASCII in source (write `u"Ø"`, not the symbol). **Don't use `#! python3`** for any tool with a UI: in pyRevit 7.0/7.1 every `pyrevit.forms` call raises `PyRevitCPythonNotSupported` on CPython.
2. **Element ids: use pyRevit's version-aware helpers.** `from pyrevit.compat import get_elementid_value_func, get_elementid_from_value_func`, then `id_value = get_elementid_value_func()` and `make_id = get_elementid_from_value_func()`. `id_value(el.Id)` gives the number (`.Value` on 2024+, `.IntegerValue` on 2023); `make_id(n)` builds an id (`Int64` on 2024+). `IntegerValue` and `ElementId(int)` don't exist in Revit 2026/2027; `.Value` doesn't exist in 2023.
3. **One undo per click.** Put every model change in **one** `DB.Transaction` named after the tool, check `Commit()` returned `TransactionStatus.Committed`, and roll back on any error. Don't rely on `revit.Transaction` for this: it silently rolls back on a failed commit and the script carries on. See `references/script-template.py`.
4. **Preview, then ask, then change.** Read the model, show what will change (output window table), ask Yes/No, then apply. If nothing needs changing, say so and stop.
5. **Running twice must be safe.** A second click must not duplicate or double-apply (tag what you create, check before creating).
6. **No hidden side effects.** No deleting, saving, syncing, closing, file writes outside the tool's own settings/log/export, network calls or loops without an end, unless the user asked for exactly that. If a tool must do one of these, say so in the tooltip and the confirmation.
7. **Names Revit refuses.** Sheet numbers and names, view names, type names can't contain `{ } [ ] | ; < > ? `` ` `` ~` (and `\ :` in many names). Temporary names too: use `TMP-<id>`, never `~tmp`. Check names built from user rules before applying, and send bad ones to "for review".
8. **Rules and settings live next to the script** in a small JSON file (e.g. `sheet_rules.json`), not hard-coded. A `config.py` in the same folder opens it on Shift+click.
9. **Errors in plain words.** Catch errors at the top level and show `forms.alert("Nothing was changed. Revit reported: ...")`. Never let a raw traceback be the only message.
10. **Logging only where it helps** (long or multi-step tools). `script.get_logger()` is pyRevit's own wrapper, not a Python `logging.Logger` (no `.handlers`); for a log file use Python's `logging` with a `FileHandler` under `%APPDATA%\pyRevit\<extension>\`. See `references/ui-recipes.md`.
11. **WPF imports: load WPF first.** In a button script, `from System.Windows... import ...` fails with `ImportError: No module named Windows` unless WPF is already loaded. Import `from pyrevit import forms` (it loads WPF) **before** any `System.Windows` import, or add `import clr; clr.AddReference("PresentationFramework"); clr.AddReference("PresentationCore"); clr.AddReference("WindowsBase")` at the top.
12. **A test inside the pyRevit agent is not a button test.** The agent's engine already has WPF and other assemblies loaded, so UI code can pass there and still fail on the first real click. Say so, and ask the user to click the button.
13. **Keep logic and UI apart.** Put model logic in the extension's `lib\<package>\` (functions that take `doc` and return rows; no dialogs) and keep `script.py` for the dialogs. Then the logic can be tested through the pyRevit agent with `run_query` / `run_modify dry_run` and `workspace = <extension>\lib`.
14. **Version-specific code goes behind one check.** If a tool truly needs a newer API, check `int(HOST_APP.version)` once (`from pyrevit import HOST_APP`), explain it in the tooltip, and set `min_revit_version` in bundle.yaml so older Revit greys the button out instead of failing.

## Workflow

1. **Agree the button** (names, folder, what it changes). Default folder: an extension the user names, e.g. `BIMEra Demo.extension`, either in `%APPDATA%\pyRevit\Extensions\` or in a team folder registered with `pyrevit extensions paths add <folder>` (ask first: it changes the user's pyRevit settings).
2. **Write the bundle** using `references/extension-layout.md` and `references/script-template.py`.
3. **Check API names** against the running Revit when unsure (pyRevit MCP `lookup_revit_api`), and prove the logic with a read-only or dry run if the pyRevit agent is available. Remember the running Revit is one year; check `references/versions.md` for the others.
4. **Reload pyRevit** (pyRevit tab > Reload, or through the agent: `from pyrevit.loader import sessionmgr; sessionmgr.reload_pyrevit()`), then confirm the button appears.
5. **Hand over**: how to run it, what it changes, how to undo (Ctrl+Z once), what was tested and on which Revit year. Give the user `references/check-before-you-run.md` if they will run it on a real project.

## Reference files (read the one you need)

| File | When |
|---|---|
| `references/extension-layout.md` | Creating an extension or a new button; bundle.yaml keys; icons; ordering. |
| `references/script-template.py` | Every new button: header, settings file, preview, confirm, one transaction, errors, id helpers. |
| `references/ui-recipes.md` | Dialogs: alert, pick from a list, ask for text, progress bar, output-window tables with click-to-select, a WPF window with XAML, CSV export, logging. |
| `references/versions.md` | What differs per Revit year 2023-2027 (runtime, API removals, pyRevit build, engines); old-code translation table. |
| `references/revit-notes.md` | API rules and gotchas (families, voids, LoadFamily, output window). |
| `references/check-before-you-run.md` | The non-coder's check list before running an AI-written tool on a real model. |
| `references/sharing.md` | Sharing with a team: shared folder, or Git + `pyrevit extend`. |

## pyRevit's own MCP skills (optional, extra)

pyRevit 7 ships its own agent skills (`revit-scripting`, `extension-authoring`, `pyrevit-library`, `modeling`, `drawings`, `views`, `scheduling`, `family-editing`, `revit-files`). When the pyRevit MCP is connected, read them with `get_skill("<name>")`. They are written for the agent's scripts; where they differ from this skill on button scripts (transactions, logging, engine), follow this skill. To connect the MCP to Claude Code once per PC: `pyrevit configs agent enable` then `pyrevit mcp install claude`. To let the agent read your own skills too: `pyrevit configs agent skills enable` and put them in `%APPDATA%\pyRevit\agent\skills\<name>\SKILL.md`.

## Change log

| Version | Date | Change |
|---|---|---|
| 1.0 | 2026-11-20 | First version, written while building the three BIMEra Demo tools (Sheet Standardiser, Duct Openings, Model QA). |
| 1.1 | 2026-11-20 | Rule 7 (characters Revit refuses, e.g. `~` in temporary sheet numbers). Sharing: `pyrevit extend` needs `--branch=main`; extension names without spaces (update matches names as a space-ignoring pattern); `extend` registers its folder itself. |
| 1.2 | 2026-11-20 | Rules 11-12: import WPF before `System.Windows`; a script that runs inside the pyRevit agent can still fail on the first real click (`No module named Windows`). |
| 2.0 | 2026-11-21 | One skill for Revit 2023-2027 (renamed from `pyrevit-tools-revit2027`; folder `reference/` is now `references/`). Rule 2 uses pyRevit's version-aware id helpers; rule 14 (version checks + `min_revit_version`); asks the Revit year only when it matters; new `references/versions.md`; `revit2027-notes.md` renamed `revit-notes.md`. All v1.2 rules kept. |
