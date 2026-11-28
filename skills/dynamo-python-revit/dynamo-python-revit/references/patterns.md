# Patterns (Revit 2023-2027 API, CPython3 and PythonNet3)

All snippets assume the boilerplate imports, `doc = DocumentManager.Instance.CurrentDBDocument` and, where IDs are used, the helpers `id_num` / `make_id` from `boilerplate.md`. Everything here exists in all of Revit 2023-2027 unless marked.

## Collecting elements
```python
from Autodesk.Revit.DB import FilteredElementCollector, BuiltInCategory, Wall, ViewSheet, FamilySymbol

rooms  = FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms).WhereElementIsNotElementType()
doors  = FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Doors).WhereElementIsNotElementType()
walls  = FilteredElementCollector(doc).OfClass(Wall)                     # wall instances only
sheets = FilteredElementCollector(doc).OfClass(ViewSheet)
title_blocks = FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_TitleBlocks).OfClass(FamilySymbol)
in_view = FilteredElementCollector(doc, doc.ActiveView.Id).OfCategory(BuiltInCategory.OST_Doors)
count = rooms.GetElementCount()                                          # fast count, no loop
```
- Filter first (category or class), then loop. A collector can be looped only once: wrap it in `list(...)` if you need it twice.
- `WhereElementIsNotElementType()` = instances; `WhereElementIsElementType()` = types.
- Current selection: `uidoc = DocumentManager.Instance.CurrentUIApplication.ActiveUIDocument`, then `[doc.GetElement(i) for i in uidoc.Selection.GetElementIds()]`. Prefer Dynamo's `Select Model Elements` node + `UnwrapElement` for students.

## Parameters
```python
from Autodesk.Revit.DB import BuiltInParameter, StorageType

p = element.LookupParameter("Comments")                  # by the name shown in Properties
p = element.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)   # language-proof
mark = element.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)
name = room.get_Parameter(BuiltInParameter.ROOM_NAME).AsString()

if p is None:            ...   # element has no such parameter
if p.IsReadOnly:         ...   # can't be set (calculated, or driven by the type)
p.AsString()  p.AsDouble()  p.AsInteger()  p.AsElementId()  p.AsValueString()   # read
p.Set("text") / p.Set(3) / p.Set(feet_value) / p.Set(element_id)               # write (in a transaction)
```
- Type parameters live on the type: `doc.GetElement(element.GetTypeId()).LookupParameter("Fire Rating")`.
- `LookupParameter` returns an arbitrary one if two parameters share a name; use `element.GetParameters(name)` to see all, `get_Parameter(guid)` for a shared parameter, and `get_Parameter(BuiltInParameter...)` for built-in ones.
- `AsValueString()` gives the text Revit shows (with units); `AsDouble()` gives feet.

## Units
```python
from Autodesk.Revit.DB import UnitUtils, UnitTypeId, SpecTypeId, LabelUtils

# To and from fixed units
m2   = UnitUtils.ConvertFromInternalUnits(room.Area, UnitTypeId.SquareMeters)
mm   = UnitUtils.ConvertFromInternalUnits(wall_length_ft, UnitTypeId.Millimeters)
feet = UnitUtils.ConvertToInternalUnits(2400, UnitTypeId.Millimeters)

# In whatever units the project displays (best for reports)
area_unit = doc.GetUnits().GetFormatOptions(SpecTypeId.Area).GetUnitTypeId()
value = UnitUtils.ConvertFromInternalUnits(room.Area, area_unit)
label = LabelUtils.GetLabelForUnit(area_unit)            # e.g. "Square meters"

# Setting a number parameter from a value typed in project units
p.Set(UnitUtils.ConvertToInternalUnits(float(text), p.GetUnitTypeId()))
```
Internal units: length = feet, area = ft2, volume = ft3, angle = radians. Dynamo's Revit nodes convert for you; the API does not.

## Element IDs (64-bit since Revit 2024; IntegerValue removed in 2026)
```python
number = id_num(element.Id)             # a plain number on every year (helper in boilerplate.md)
el = doc.GetElement(make_id(number))    # back to the element (helper in boilerplate.md)
el = doc.GetElement(str(number))        # wrong: GetElement(str) wants a UniqueId, not a number
```
Never write `.IntegerValue` (gone in 2026+) or `.Value` (missing in 2023) directly.

## Elements inside model groups (check before writing)
```python
from Autodesk.Revit.DB import ElementId
in_group = element.GroupId != ElementId.InvalidElementId
```
If any change is rejected because an element is in a group, Revit undoes the **whole** run, and a per-element `try/except` does not catch it (the failure comes when the transaction closes). For parameters that must match across group copies (e.g. wall Comments), skip grouped elements and report them as `IN GROUP`.

## Reading a CSV
Prefer the `Data.ImportCSV` node with **transpose = True** (one list per line) wired into `IN[0]`. In Python, the standard library works too:
```python
import csv
with open(IN[0], newline="", encoding="utf-8-sig") as f:
    rows = list(csv.reader(f))          # keeps "001" as text (standard library)
```

## Rooms
```python
if room.Location is None:  ...  # not placed
elif room.Area <= 0:       ...  # placed but not enclosed (or redundant)
room.Number, room.Level.Name, room.get_Parameter(BuiltInParameter.ROOM_NAME).AsString()
```

## Doors and windows: which room?
```python
room = door.ToRoom or door.FromRoom      # last phase of the project; None if outside
host = door.Host                         # the wall
pt = door.Location.Point                 # XYZ in feet
```

## Sheets
Sheet numbers must be unique and can't contain `{ } [ ] | ; < > ? \` ~`; setting a bad or used number raises `ArgumentException`.

```python
from Autodesk.Revit.DB import ViewSheet
existing = set(s.SheetNumber for s in FilteredElementCollector(doc).OfClass(ViewSheet))
sheet = ViewSheet.Create(doc, title_block_type.Id)       # inside a transaction
sheet.SheetNumber = "A101"; sheet.Name = "Ground Floor Plan"
```
A duplicate sheet number raises an exception: check `existing` first.

## Placing families
```python
from Autodesk.Revit.DB import XYZ
from Autodesk.Revit.DB.Structure import StructuralType
if not symbol.IsActive:
    symbol.Activate()                                    # inside the transaction
    doc.Regenerate()                                     # otherwise: "The symbol is not active"
inst = doc.Create.NewFamilyInstance(XYZ(x_ft, y_ft, 0), symbol, level, StructuralType.NonStructural)
```
Prefer the `FamilyInstance.ByPointAndLevel` node: it handles units and re-runs (no duplicates).

## Parameter groups (shared / project parameters, family parameters)
```python
from Autodesk.Revit.DB import GroupTypeId, LabelUtils
group = definition.GetGroupTypeId()                     # instead of definition.ParameterGroup (gone in 2025+)
label = LabelUtils.GetLabelForGroup(group)              # e.g. "Identity Data"
is_data = group == GroupTypeId.Data                     # GroupTypeId.Data, .IdentityData, .Text, .Constraints ...
```
`BuiltInParameterGroup` is gone from Revit 2025 on; `GroupTypeId` works on 2023-2027.

## View filters (text rules)
```python
from Autodesk.Revit.DB import (ParameterFilterElement, ParameterFilterRuleFactory, ElementParameterFilter,
                               BuiltInParameter, ElementId)
from System.Collections.Generic import List
param_id = ElementId(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS)
rule = ParameterFilterRuleFactory.CreateEqualsRule(param_id, "DEMOLISH")      # 2 arguments: all years
# CreateContainsRule / CreateBeginsWithRule / CreateNotEqualsRule work the same way.
# Never add a True/False third argument (case-sensitive versions are gone in 2026+).
cats = List[ElementId]([ElementId(BuiltInCategory.OST_Walls)])
pfe = ParameterFilterElement.Create(doc, "Walls - Demolish", cats, ElementParameterFilter(rule))   # in a transaction
```
Check first that no filter with that name exists (`FilteredElementCollector(doc).OfClass(ParameterFilterElement)`); a duplicate name raises an error.

## Lists and output
```python
def tolist(x):
    if x is None: return []
    return list(x) if isinstance(x, (list, tuple)) else [x]

flat = [item for sub in nested for item in sub]          # flatten one level
by_type = {}                                             # group
for w in walls:
    by_type.setdefault(w.Name, []).append(w)
OUT = ["Summary ..."] + lines                            # readable
OUT = [lines, table]                                     # several outputs: index with a Code Block (x[0]; x[1];)
```
- Dictionaries come out as Dynamo dictionaries (`Dictionary.ValueAtKey` reads them).
- Numbers: `round(value, 2)` before output.

## .NET details: write so it works on both engines
CPython3 (Revit 2023-2026) uses Python.NET 2.5; PythonNet3 (Revit 2027) uses Python.NET 3, which is stricter. Code written to these rules runs on both:
- .NET collections: wrap in `list(...)` before using Python list features: `list(collector)`, `list(element.GetDependentElements(None))`.
- Enums: compare with `==` (`wall.WallType.Kind == WallKind.Curtain`). Don't print them or use them as dictionary keys: CPython3 turns them into plain numbers (`str(wall.WallType.Kind)` gives `'0'`), PythonNet3 keeps enum objects. For a readable label, map the values yourself (`{WallKind.Basic: "Basic", ...}` built with `==` checks) or use a parameter's `AsValueString()`. `int(...)` gives the number on both.
- Indexed properties: `element.get_Parameter(bip)`, `door.get_ToRoom(phase)`, `door.get_FromRoom(phase)`.
- Generic lists: `from System.Collections.Generic import List`; `List[ElementId](ids)`.
- Methods with `out` parameters (e.g. `ElementId.TryParse`): pass a placeholder for each out argument, e.g. `ok, eid = ElementId.TryParse("123", None)`. CPython3 refuses the call without it (`No method matches given arguments for TryParse`); with it, both engines return a tuple (result, out value). Prefer methods without out parameters where one exists.
- Python `str` and .NET `String` convert automatically; `isinstance(x, str)` works for Dynamo strings.
- `clr.Reference` doesn't exist on CPython3; use the placeholder style above.
- Don't build Python classes that inherit from .NET classes or implement Revit interfaces (`ISelectionFilter`, `IFailuresPreprocessor`, `IExternalEventHandler`): unreliable on CPython3. Use Dynamo's selection nodes instead.
- Python syntax: stay within Python 3.8 (Revit 2023.0's CPython3; later years have 3.9 or 3.11): no `match`/`case`, no `int | None` hints, no `dict1 | dict2`, no `.removeprefix()`.
