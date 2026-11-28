# Revit 2023-2027: what differs for Dynamo Python

Checked 21 Nov 2026 against Autodesk and Dynamo release notes, the Dynamo Primer's host map and the Revit API documentation.

## Per Revit year

| | 2023 | 2024 | 2025 | 2026 | 2027 |
|---|---|---|---|---|---|
| .NET | Framework 4.8 | Framework 4.8 | .NET 8; 2025.5: .NET 10 | .NET 8; 2026.5: .NET 10 | .NET 10 |
| Dynamo for Revit | 2.13.1 (2023.0), 2.16.x (2023.1) | 2.17 - 2.19.3 | 3.0.3 - 3.3.2 (3.3.0 on 2025.4) | 3.4.1 - 3.7.0 | 4.0.2 - 4.2.2 (4.2.1 on 2027.3) |
| Python node engine | CPython3 (default) | CPython3 (default) | CPython3 (default) | CPython3 (default) | **PythonNet3** (default, only one) |
| Python version | 3.8 (Dynamo 2.13), 3.9.12 (2.16) | 3.9.12 | 3.9.12 | 3.9 | 3.11.0 |
| IronPython2 | package only (since Dynamo 2.13) | same | same | same | package only, no longer maintained |
| Element id number | `.IntegerValue` only | `.Value` (64-bit) + old `.IntegerValue` | `.Value` + `.IntegerValue` | `.Value` only | `.Value` only |
| Build an id | `ElementId(int)` | `ElementId(Int64)` or `ElementId(int)` | both | `ElementId(Int64)` only | `ElementId(Int64)` only |
| Parameter group | `GroupTypeId` (and old `BuiltInParameterGroup`) | same | `GroupTypeId` only | same | same |
| Text filter rule | 2 and 3 arguments | 2 and 3 arguments | 2 and 3 arguments | 2 arguments only | 2 arguments only |
| pandas / numpy / openpyxl | see Dynamo docs | see Dynamo docs | bundled | see Dynamo docs | bundled |

The compatibility helpers in `boilerplate.md` (`id_num`, `make_id`) pick the right call for each year: on 2023 they use `IntegerValue` / `ElementId(int)`, following the 2023 API.

## The two engines (both are Python 3 + Python.NET)

| | CPython3 (Revit 2023-2026) | PythonNet3 (Revit 2027) |
|---|---|---|
| Python.NET | 2.5 | 3 |
| .NET enums | plain numbers (`str()` gives `'0'`) | enum objects (`str()` gives `'Basic'`) |
| `out` parameters | need a placeholder argument (`TryParse("1", None)`) | placeholder works too; also works without it |
| Subclassing .NET / implementing interfaces | unreliable | supported |
| `clr.ImportExtensions(Revit.GeometryConversion / Revit.Elements)` | works | works |
| `UnwrapElement`, `IN`, `OUT` | same | same |

Write for both: see `patterns.md` ".NET details". Dynamo 4 (Revit 2027) converts CPython3 nodes to PythonNet3 when an old graph is opened and keeps a backup of the file. A graph saved in Dynamo 4 may not open in Dynamo 2.x/3.x: share the Python code (text), not only the .dyn, across years.

## Only in some years (ask the user's year before using)

- Anything that needs `.Value` or `ElementId(Int64)` directly: 2024+ (use the helpers instead).
- `CreateEqualsRule(..., caseSensitive)` and other 3-argument text rules: up to 2025 only (use the 2-argument version everywhere).
- `BuiltInParameterGroup`, `Definition.ParameterGroup`: up to 2024 only (use `GroupTypeId`).
- Dynamo nodes and packages change per Dynamo version: if a node name isn't in the user's library, ask their year. Packages (Spring Nodes, archi-lab, Rhythm ...) have one build per Dynamo/Revit year.
- The PythonNet3 engine: built in only from Revit 2027 (Dynamo 4). Dynamo 3.3-3.6 (Revit 2025-2026) can install it as a package from the Package Manager; stay with the default CPython3 there (scripts written to these rules run on both).
- Removed by 2027 (2026 or 2027): `Curve.Intersect(curve)` with an `IntersectionResultArray` out argument (use `Intersect(curve, CurveIntersectResultOption)`), `Floor.SlabShapeEditor`, the `OMNICLASS_*` / `UNIFORMAT_*` built-in parameters. From 2024, `FamilyInstance.Room` / `.Space` return `None` instead of raising an error: always check for `None`.
- APIs added in a recent Revit year: check the Revit API docs (revitapidocs.com lets you pick the year) before using a member in a script meant for older years.

## Old code you will meet (forum posts, old graphs)

| Old (fails) | Use instead | Works on |
|---|---|---|
| `print "x"`, `except Exception, e`, `unicode(x)` (IronPython 2) | `print("x")`, `except Exception as e`, `str(x)` | all |
| `sys.path.append(r'C:\Program Files (x86)\IronPython 2.7\Lib')` | delete it | all |
| `element.Id.IntegerValue` | `id_num(element.Id)` | all |
| `ElementId(123)` | `make_id(123)` | all |
| `definition.ParameterGroup`, `BuiltInParameterGroup.PG_DATA` | `definition.GetGroupTypeId()`, `GroupTypeId.Data` | all |
| `DisplayUnitType.DUT_MILLIMETERS`, `UnitUtils.Convert(..., DisplayUnitType...)` | `UnitTypeId.Millimeters`, `UnitUtils.ConvertFromInternalUnits(v, UnitTypeId.Millimeters)` | all |
| `ParameterType.Length`, `UnitType.UT_Length` | `SpecTypeId.Length` | all |
| `CreateEqualsRule(pid, "x", True)` | `CreateEqualsRule(pid, "x")` | all |
| `ElementId.TryParse("123")` (works only on PythonNet3) | `ok, eid = ElementId.TryParse("123", None)` | all |
