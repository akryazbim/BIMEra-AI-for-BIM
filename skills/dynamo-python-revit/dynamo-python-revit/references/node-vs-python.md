# Nodes or Python? (Dynamo for Revit 2023-2027)

**The user chooses the route** (see SKILL.md, step 2): if they asked for Python, give Python; if they asked for nodes, give nodes; if they didn't say, ask. Use this page for the **one-line hint** you add when asking, and for the node chain when they choose nodes.

Background for the hint: students know nodes, nodes are visible, they handle units, and Revit-creating nodes have *element binding*: re-running the graph updates the elements it made last time instead of making duplicates. Python is better when the logic, not the data flow, is the hard part.

## Choose nodes when
- It is a straight chain: get elements > read or set a parameter > filter or sort > write or export.
- You are creating elements from a list and want re-runs to update, not duplicate (sheets, family instances, walls).
- You read or write files Dynamo already supports (CSV, Excel).
- The user will run it from Dynamo Player and change inputs often.

## Choose Python when
- You need API data nodes don't expose: a door's To/From Room, phases, warnings, worksets, view templates, room boundary status, element ID numbers.
- The logic has decisions per element (if / else, lookups, matching two lists by a key, de-duplicating, numbering in order).
- A node version would need more than ~10-15 nodes or several List.Map / lacing tricks.
- You want a **preview mode** (Apply = False) and a readable report of what would change.
- You need "skip what already exists" behaviour when re-running.
- Speed on big models: one filtered collector beats `All Elements of Category` + many parameter nodes.

## Mix (common and good)
Nodes for input and output (pick a file, `Data.ImportCSV`, `Select Model Elements`, `Family Types`, `Levels`, Watch, `Data.ExportCSV`); Python in the middle for the logic.

## Built-in nodes worth naming (exact library names)
| Job | Nodes |
|---|---|
| Get elements | `Categories` > `All Elements of Category`; `All Elements of Class`; `All Elements of Family Type`; `All Elements at Level`; `All Elements In Active View`; `Select Model Element` / `Select Model Elements`; `Element By Id` |
| Read a parameter | `Element.GetParameterValueByName` (instance; for type parameters use `Element.ElementType` first). Numbers come out in **project display units** (Python's `AsDouble()` gives feet). |
| Write a parameter | `Element.SetParameterByName` (works on lists; runs in one transaction) |
| Names and ids | `Element.Name`, `Element.Id`, `Element.UniqueId`, `Element.ElementType` |
| Rooms | `Rooms By Status` (Placed / Unplaced / NotEnclosed / Redundant outputs), `Room.Name`, `Room.Number`, `Room.Area`, `Room.Volume`, `Room.Height`, `Room.FinishBoundary`, `Room.IsInsideRoom`; `FamilyInstance.Room` (room an instance sits in). No node for a room's Level or a door's To/From Room. |
| Sheets | `Sheet.ByNameNumberTitleBlock`, `Sheet.ByNameNumberTitleBlockAndView(s)`, `Sheet.SheetNumber`, `Sheet.SheetName`, `Sheet.Views` |
| Families | `Family Types` (dropdown), `FamilyType.ByName`, `FamilyInstance.ByPoint`, `FamilyInstance.ByPointAndLevel` (point Z = 0 places it **on** the level),  `FamilyInstance.ByHostAndPoint`, `FamilyInstance.ByCoordinates` |
| Levels and walls | `Levels` (dropdown), `Level.Elevation`, `Wall.ByCurveAndHeight`, `Wall.ByCurveAndLevels` |
| Lists | `List.FilterByBoolMask`, `List.GroupByKey`, `List.SortByKey`, `List.UniqueItems`, `List.Flatten`, `List.Count`, `List.Transpose`, `Math.Sum` |
| Strings | `String.Contains`, `String.Replace`, `String.Split`, `String.Concat`, `String.Join`, `String.PadLeft`, `String from Object` |
| Warnings | `All Warnings of Type` |
| Files | `File Path` > `Data.ImportCSV` (**set `transpose` = True** to get one list per CSV line; False gives columns), `Data.ExportCSV`; Excel: `Data.OpenXMLImportExcel`, `Data.OpenXMLExportExcel` (no Excel install needed; present in Dynamo 3.3 and 4.2). `Data.ImportExcel` / `Data.ExportExcel` need Excel installed and are obsolete in newer Dynamo. If a node name isn't found in the user's Dynamo, ask their Revit year (see `versions.md`). |
| Show / check | `Watch`, `Element.OverrideColorInView`, `Select In Revit` (Spring Nodes) |

## Packages (only if the user has them; say which package)
- **Spring Nodes** (Dimitar Venkov; install the version made for your Dynamo: e.g. 400.1.x for Dynamo 4 / Revit 2027, older builds for Dynamo 2.x/3.x): `Collect.AllElementsOf`, `Collect.Sheets`, `Collect.Views`, `Collect.ElementsInView`, `Collect.CurrentSelection`, `Element.SetParameterToNone`, `Document.DeleteElements`, `Element.GetParameterUnitValue`, `SelectInRevit`, `ViewSet.ByViewsName`.
- **archi-lab.net** (Konrad Sobon; one build per Revit year): sheets, views, rooms, parameters and Excel helpers.
- Packages are made per Dynamo/Revit year: the Package Manager shows which Dynamo version each package version needs. Ask the user's year before naming a package version.
- Never require a package without saying so; offer the built-in route as well.

## List traps to avoid in node answers
- Masks must be pure True/False. Elements without the parameter return text from `Element.GetParameterValueByName`, and `x < 1000` on text gives null, which makes `List.FilterByBoolMask` fail (e.g. in-place or face-based "walls"). Use `(x < 1000) == true;` in the Code Block.
- Writes to elements inside **model groups** can make Revit undo the whole run ("Changes to groups are allowed only in group edit mode"). Warn the user when the category is often grouped (walls, furniture), or route to Python that skips grouped elements.
- Keep lists aligned: a mask for `List.FilterByBoolMask` must have one item per element. Never `List.Clean` (drop nulls from) a list that has to line up with another; replace the nulls instead (e.g. a Code Block `x == null ? 0 : x;`), or filter both lists with the same mask.
- Watch the lacing when one value (a parameter name, a text) feeds a list of elements: default (Auto) is fine; Longest/Cross product changes the result.

## Say it like this
- "Nodes are enough: `Categories` (Doors) > `All Elements of Category` > `Element.GetParameterValueByName` ("Mark") > `Watch`. No Python needed."
- "Python is better here: Dynamo has no node for a door's To Room, and you want a preview before renumbering."
