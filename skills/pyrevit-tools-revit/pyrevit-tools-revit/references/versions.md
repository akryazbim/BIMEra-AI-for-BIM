# Revit 2023-2027: what differs for pyRevit buttons

Checked 21 Nov 2026 against Autodesk and pyRevit documentation.

## Per Revit year

| | 2023 | 2024 | 2025 | 2026 | 2027 |
|---|---|---|---|---|---|
| Revit runs on | .NET Framework 4.8 | .NET Framework 4.8 | .NET 8; 2025.5: .NET 10 | .NET 8; 2026.5: .NET 10 | .NET 10 |
| pyRevit 7 build loaded | `bin\netfx` | `bin\netfx` | `bin\netcore` | `bin\netcore` | `bin\netcore` |
| Default engine for buttons | IronPython 2.7.12 | IronPython 2.7.12 | IronPython 2.7.12 | IronPython 2.7.12 | IronPython 2.7.12 |
| Element id number | `.IntegerValue` only | `.Value` + old `.IntegerValue` | `.Value` + `.IntegerValue` | `.Value` only | `.Value` only |
| Build an id | `ElementId(int)` | `ElementId(Int64)` or `ElementId(int)` | both | `ElementId(Int64)` only | `ElementId(Int64)` only |
| Parameter group | `GroupTypeId` (and old `BuiltInParameterGroup`) | same | `GroupTypeId` only | same | same |
| Text filter rule | 2 and 3 arguments | 2 and 3 arguments | 2 and 3 arguments | 2 arguments only | 2 arguments only |
| Output window | WebView2: see the crash warning below | same | WebView2 | WebView2 | WebView2 |

pyRevit's helpers `pyrevit.compat.get_elementid_value_func()` and `get_elementid_from_value_func()` choose `.Value`/`Int64` on 2024+ and `.IntegerValue`/`int` on 2023 (see pyRevit 7's `compat.py`).

## pyRevit 7.0 vs 7.1 (both support Revit 2021-2027)

- pyRevit 7.0.1 and 7.1.0 (15 Nov 2026) both support Revit 2021-2027.
- 7.1.0 removed `SelectFromList.check_selected` / `uncheck_selected` and `events.REGISTERED_HANDLERS`; don't use them.
- **Revit 2023-2024 warning (pyRevit known issue #3806, since 7.0.0):** pyRevit's output window uses WebView2, and on Revit 2021-2024 it can crash Revit when another add-in that also uses WebView2 is open (Dynamo, Bluebeam). If Revit crashes when a button's output window opens, close Dynamo (and similar panes) before running pyRevit buttons. 7.1.0 fixes this on Revit 2025+ only.

## Engines in pyRevit 7

- **IronPython 2.7.12**: the default on every year; all of `pyrevit.forms`, the output window and WPF windows work. Use it.
- **IronPython 3.4** ships with pyRevit 7 (`bin\...\engines\IPY342`) but is not the default; don't switch buttons to it.
- **CPython 3.12** (`#! python3` as the first line): the Revit API works, but `pyrevit.forms` raises `PyRevitCPythonNotSupported` in pyRevit 7.0/7.1, so no dialogs. Only for scripts without UI.
- The same script file is written to run on .NET Framework (2023-2024) and .NET 8/10 (2025-2027): `forms.alert` (Yes/No), output-window tables with `linkify` click-to-select, one transaction + Ctrl+Z, and `forms.WPFWindow` + XAML. The WPF import-order rule (SKILL.md rule 11) applies on every year.

## Only in some years (ask the user's year before using)

- Anything that needs `.Value` / `ElementId(Int64)` directly: 2024+ (use pyRevit's helpers instead).
- 3-argument (`caseSensitive`) text filter rules: up to 2025 only. `BuiltInParameterGroup`: up to 2024 only.
- APIs added in a recent Revit year: check revitapidocs.com for the oldest year the team uses; guard with `int(HOST_APP.version)` and set `min_revit_version` in bundle.yaml.
- Files: a family or model saved in a newer Revit can't be opened in an older one. A tool that loads an .rfa must ship the family saved in the **oldest** Revit year the team uses.

## Old code you will meet

| Old (fails somewhere) | Use instead |
|---|---|
| `el.Id.IntegerValue` | `get_elementid_value_func()(el.Id)` |
| `DB.ElementId(123)` / `DB.ElementId(System.Int64(123))` | `get_elementid_from_value_func()(123)` |
| `definition.ParameterGroup`, `DB.BuiltInParameterGroup.PG_DATA` | `definition.GetGroupTypeId()`, `DB.GroupTypeId.Data` |
| `DB.DisplayUnitType.DUT_MILLIMETERS` | `DB.UnitTypeId.Millimeters` |
| `CreateEqualsRule(pid, "x", True)` | `CreateEqualsRule(pid, "x")` |
| `__title__`, `__doc__` metadata in script.py | `bundle.yaml` (`title`, `tooltip`) |
