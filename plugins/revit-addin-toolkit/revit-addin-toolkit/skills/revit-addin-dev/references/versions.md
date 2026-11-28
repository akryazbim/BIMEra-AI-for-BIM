# Revit 2023-2027: what differs for a C# add-in

Sources: Autodesk's "What's New" API pages and developer blog (as of Nov 2026) and the Nice3point.Revit.Api packages. Your own test report says which years your add-in was actually loaded and clicked in.

## Per Revit year

| | 2023 | 2024 | 2025 | 2026 | 2027 |
|---|---|---|---|---|---|
| Revit runs on | .NET Framework 4.8 | .NET Framework 4.8 | .NET 8 (2025.5: .NET 10) | .NET 8 (2026.5: .NET 10) | .NET 10 |
| `TargetFramework` | `net48` | `net48` | `net8.0-windows` | `net8.0-windows` | `net10.0-windows` |
| API package version | `2023.*` | `2024.*` | `2025.*` | `2026.*` | `2027.*` |
| Element id number | `IntegerValue` only | `Value` (+ old `IntegerValue`) | `Value` (+ old `IntegerValue`) | `Value` only | `Value` only |
| New id from a number | `new ElementId(int)` | `new ElementId(long)` | `new ElementId(long)` | `new ElementId(long)` | `new ElementId(long)` |
| Parameter group | `GroupTypeId` (old `BuiltInParameterGroup` still there) | same | `GroupTypeId` only | same | same |
| Text filter rule `caseSensitive` argument | yes | yes | yes | removed | removed |
| Per-user Addins folder | `%APPDATA%\Autodesk\Revit\Addins\2023` | `...\2024` | `...\2025` | `...\2026` | `...\2027` |
| All-users Addins folder (needs admin) | `C:\ProgramData\Autodesk\Revit\Addins\2023` | `...ProgramData...\2024` | `...ProgramData...\2025` | `...ProgramData...\2026` | `C:\Program Files\Autodesk\Revit\Addins\2027` |

Autodesk: Revit 2025.5 and 2026.5 moved to the .NET 10 runtime with "no API changes"; an add-in built for .NET 8 keeps loading there, so keep `net8.0-windows` for 2025-2026.

## Rules that follow

- **One DLL per Revit year.** A `net48` DLL won't load in 2025+, and a `net10.0` DLL won't load in 2023-2026. Build each year with `-p:RevitVersion=<year>` and deploy it to that year's folder.
- **Element ids:** always go through `Compat.IdValue(id)` / `Compat.ToId(number)` (templates/Compat.cs).
- **Parameter groups:** `definition.GetGroupTypeId()` and `GroupTypeId.Data`, never `ParameterGroup` / `BuiltInParameterGroup`.
- **Units:** `UnitTypeId.Millimeters` and `SpecTypeId.Length`; `DisplayUnitType` and `ParameterType` are gone.
- **Filter rules:** `ParameterFilterRuleFactory.CreateEqualsRule(paramId, "text")` (2 arguments) works on every year.
- **WPF:** works on all years; `UseWPF` + `ImportWindowsDesktopTargets` in the project file covers `net48` too.
- **Language:** C# 7.3 features are safe for `net48`. Avoid `record`, `init` and default interface methods.
- **Files:** a family (.rfa) or model saved in a newer Revit can't be opened in an older one. If the add-in loads a family, ship it saved in the oldest Revit year you support.

## Old code you will meet on the internet

| Old (fails on newer Revit) | Use instead |
|---|---|
| `el.Id.IntegerValue` | `Compat.IdValue(el.Id)` |
| `new ElementId(123)` | `Compat.ToId(123)` |
| `BuiltInParameterGroup.PG_DATA` | `GroupTypeId.Data` |
| `definition.ParameterGroup` | `definition.GetGroupTypeId()` |
| `DisplayUnitType.DUT_MILLIMETERS` | `UnitTypeId.Millimeters` |
| `ParameterType.Length` | `SpecTypeId.Length` |
| `CreateEqualsRule(id, "x", true)` | `CreateEqualsRule(id, "x")` |
| `<TargetFramework>net48</TargetFramework>` for Revit 2025+ | `net8.0-windows` (2025-26), `net10.0-windows` (2027) |
| A `.addin` copied to `C:\ProgramData\...\2027` | per user: `%APPDATA%\Autodesk\Revit\Addins\2027` |
