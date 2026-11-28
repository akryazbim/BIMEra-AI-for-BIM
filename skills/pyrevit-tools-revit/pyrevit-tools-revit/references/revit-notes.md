# Revit API notes and gotchas

Gathered while building the BIMEra Demo tools with pyRevit 7 (IronPython 2.7.12); the family, transaction and IronPython notes apply to every year. Per-year differences: `versions.md`.

## API basics
- Element ids: use `pyrevit.compat.get_elementid_value_func()` / `get_elementid_from_value_func()` (they pick `.Value` + `Int64` on 2024+, `.IntegerValue` + `int` on 2023). `IntegerValue` and `ElementId(Int32)` are gone in 2026+; `.Value` is missing in 2023.
- Parameter groups: `DB.GroupTypeId.*` (`BuiltInParameterGroup` is gone from 2025). Spec types: `DB.SpecTypeId.Length` etc.
- Units: the API works in **feet**. 1 mm = 1/304.8 ft. Convert at the edges, keep mm in settings files.
- Runtime: Revit 2023-2024 run on .NET Framework 4.8, 2025-2026 on .NET 8, 2027 on .NET 10. pyRevit picks the matching build; the same IronPython script runs on all of them.

## Names
- Sheet numbers refuse `{ } [ ] | ; < > ? `` ` `` ~` (Revit 2027 message: "sheetNumber cannot include prohibited characters"). Temporary names in two-pass renames: `TMP-<id>`.

## Transactions
- One `DB.Transaction` per click, named for the Undo list (`"BIMEra: Duct openings"`).
- `tx.Commit()` returns a status: check it is `TransactionStatus.Committed`. Revit can roll back on commit (failure dialog) without raising.
- pyRevit's `with revit.Transaction(...)` rolls back and only *logs* a failed commit; the script then reports success. Avoid it when the user needs to know.
- Load families inside the same transaction (`doc.LoadFamily(path, ref)`): one Ctrl+Z then removes the instances **and** the family.

## IronPython quirks
- Overloads with `out` parameters: IronPython may pick the wrong overload. `doc.LoadFamily(path)` returns only a bool. Use:
  ```python
  import clr
  ref = clr.Reference[DB.Family]()
  ok = doc.LoadFamily(path, ref); family = ref.Value
  ```
- `io.open(..., encoding="utf-8-sig")` writes a BOM on every write. Write `u"﻿"` once instead.
- Keep source files ASCII; use `u"Ø"` escapes for symbols.

## Families and openings
- A family can be built by script from a template (`app.NewFamilyDocument(rft)`), but saving it needs a normal button run: the pyRevit agent blocks every save.
- In `Metric Generic Model wall based.rft`, "Center (Left/Right)" sits at X = 125 mm. Draw geometry relative to that plane.
- Void extrusion faces can report inward normals: choose faces by position.
- Drive a void with reference planes + `NewAlignment` (locks faces to planes) + labelled dimensions (`dim.FamilyLabel = param`). Centre it with two dimensions labelled `Half Width = Width / 2`.
- **A void in a wall-based family made by the API does not cut the wall on its own.** Set the family parameter `FAMILY_ALLOW_CUT_WITH_VOIDS = 1` in the family, and after placing each instance call `InstanceVoidCutUtils.AddInstanceVoidCut(doc, wall, instance)`.
- Place a wall-hosted instance with `doc.Create.NewFamilyInstance(point, symbol, wall, level, StructuralType.NonStructural)`, then set `INSTANCE_ELEVATION_PARAM` explicitly (height above the level).

## Ducts and walls (simple clash test)
- Duct size: `RBS_CURVE_WIDTH_PARAM` / `RBS_CURVE_HEIGHT_PARAM`; round ducts `RBS_CURVE_DIAMETER_PARAM`.
- Simple clash: where the duct centreline crosses the wall's centre plane, between the wall ends, and between the wall's bounding-box bottom and top. Don't test against the wall solid: an existing opening removes the solid and the clash "disappears", which hides duplicates.
- Duplicates: tag each new opening (Comments = "BIMEra opening for duct <id>") and also check for an opening at the same place on the same wall.

## pyRevit agent (MCP) when testing
- `run_query` and `run_modify(dry_run=True)` roll back; good for testing logic in `lib\` (`workspace = <extension>\lib`).
- Results must be ASCII-safe: a `Ø` in `result` breaks the agent's reply.
- The agent can't save or close documents, and a modal dialog left open in Revit makes every request fail after 30 s (`revit_busy`).
- The agent skill says: don't click buttons for the user with a script. Ask the user to click.
