# Boilerplate for a Dynamo Python node (Revit 2023-2027, CPython3 or PythonNet3)

Start every script from one of these two skeletons. Keep the header block; fill in the lines marked `...`. Copy only the helpers the script uses.

## The header (engine-aware)

Version-neutral (the default, when the user hasn't named a year or the code doesn't depend on it):
```python
# Revit 2023-2027 | Python node engine: CPython3 (Revit 2023-2026) or PythonNet3 (Revit 2027) | read-only
```
When the user named a year, say that year and its engine, e.g.
```python
# Revit 2025 (Dynamo 3.x) | Python node engine: CPython3 | WRITES to the model when Apply = True
# Revit 2027 (Dynamo 4.x) | Python node engine: PythonNet3 | read-only
```
The engine is chosen in the Python Script node itself (the drop-down at the bottom of the editor window, or right-click the node > Engine). New nodes get the right default; graphs made in older Dynamo versions may still say IronPython2 (switch them to CPython3/PythonNet3 and fix the code; see `errors.md`). Dynamo 4 (Revit 2027) switches old CPython3 nodes to PythonNet3 by itself and keeps a backup of the file.

## The compatibility helpers (copy the ones you need, unchanged)

```python
from System import Int64
from Autodesk.Revit.DB import ElementId


def id_num(element_id):
    """An element ID as a plain number, on every Revit year.
    Revit 2024+ has .Value (64-bit); 2023 only has .IntegerValue (gone in 2026+)."""
    try:
        return element_id.Value
    except AttributeError:
        return element_id.IntegerValue


def make_id(number):
    """An ElementId from a number, on every Revit year.
    Revit 2024+ builds 64-bit ids; Revit 2023 only has the 32-bit constructor."""
    try:
        return ElementId(Int64(int(number)))
    except Exception:
        return ElementId(int(number))


def tolist(x):
    """Dynamo sends one item or a list; always work with a list."""
    if x is None:
        return []
    return list(x) if isinstance(x, (list, tuple)) else [x]
```
Parameter groups need no helper: use `GroupTypeId.Data`, `GroupTypeId.IdentityData`, `GroupTypeId.Text` ... and `definition.GetGroupTypeId()` (all of 2023-2027). Text filter rules: always the 2-argument `ParameterFilterRuleFactory.CreateEqualsRule(param_id, text)`.

## A. Read-only (reports, checks, quantities)

```python
# Revit 2023-2027 | Python node engine: CPython3 (Revit 2023-2026) or PythonNet3 (Revit 2027) | read-only
# What it does: ...
# Inputs:  IN[0] = ... (units: ...)
#          IN[1] = ...
# Output:  OUT = readable lines, summary first

import clr
import traceback

# Revit API: import only the classes you use
clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import FilteredElementCollector, BuiltInCategory  # , ...

# Dynamo's link to the open Revit model
clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager

doc = DocumentManager.Instance.CurrentDBDocument

# (helpers from above that this script uses: id_num, make_id, tolist)


def main():
    # 1. Read and check the inputs
    ...
    # 2. Collect the elements
    ...
    # 3. Build readable output
    lines = []
    ...
    return ["Summary: ..."] + lines


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
```

## B. Changes the model (with a preview switch)

```python
# Revit 2023-2027 | Python node engine: CPython3 (Revit 2023-2026) or PythonNet3 (Revit 2027) | WRITES to the model when Apply = True
# What it does: ...
# Inputs:  IN[0] = ...
#          IN[1] = Apply: False = preview only (nothing changes), True = make the changes
# Output:  OUT = report: summary first, then one line per change or problem

import clr
import traceback

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import FilteredElementCollector, BuiltInCategory  # , ...

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager
from RevitServices.Transactions import TransactionManager

doc = DocumentManager.Instance.CurrentDBDocument

# (helpers from above that this script uses)


def main():
    apply_changes = bool(IN[1]) if len(IN) > 1 else False

    # 1. Work out the plan first (nothing changes yet)
    plan = []          # e.g. (element, old value, new value)
    ...

    report = []
    # 2. Change the model only when Apply is True
    if apply_changes and plan:
        TransactionManager.Instance.EnsureInTransaction(doc)
        try:
            for element, old, new in plan:
                try:
                    ...                                   # the actual change
                    report.append("SET | ...")
                except Exception as e:                    # one bad element doesn't stop the rest
                    report.append("FAILED | ...: {}".format(e))
        finally:
            TransactionManager.Instance.TransactionTaskDone()
    else:
        for element, old, new in plan:
            report.append("WOULD SET | ...")

    mode = "APPLIED" if apply_changes else "PREVIEW (set Apply to True to write)"
    return ["{}: {} changes".format(mode, len(plan))] + report


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
```

## Extras, only when needed

```python
# Elements coming from Dynamo nodes (Select Model Element, All Elements of Category ...)
elements = [UnwrapElement(e) for e in tolist(IN[0])]   # UnwrapElement is built in; no import

# Dynamo geometry <-> Revit geometry (points, lines)
clr.AddReference("RevitNodes")
import Revit
clr.ImportExtensions(Revit.GeometryConversion)          # adds .ToXyz(), .ToPoint(), .ToRevitType()
xyz = IN[0].ToXyz()                                     # Dynamo Point -> Revit XYZ (handles units)

# Return Revit elements to Dynamo so other nodes can use them
clr.ImportExtensions(Revit.Elements)                    # adds .ToDSType()
OUT = [e.ToDSType(True) for e in revit_elements]        # True = existing element, Dynamo won't delete it

# .NET lists for API calls that want ICollection<ElementId>
from System.Collections.Generic import List
from Autodesk.Revit.DB import ElementId
ids = List[ElementId]([e.Id for e in elements])
```

Notes
- `UnwrapElement` and `IN` are provided by Dynamo (only inside a Dynamo for Revit Python node); don't import them.
- Raw Revit elements put in `OUT` are wrapped for Dynamo automatically (as existing, Revit-owned elements).
- Elements created in Python are **not** tracked by Dynamo's element binding: every re-run creates them again. Make creation scripts skip what already exists.
- `sys.path` is reset before each node runs; a `sys.path.append(...)` only lasts for that node.
- `OUT` must be set at the end. Python lists, numbers, strings and dictionaries all come out as Dynamo data.
- Don't keep old IronPython header lines (`sys.path.append(r'C:\Program Files (x86)\IronPython 2.7\Lib')`, `from System import *`). They do nothing on CPython3/PythonNet3, and `import *` lines hide clashes. Some PCs have a custom Python template that still adds them to every new node: delete them.
