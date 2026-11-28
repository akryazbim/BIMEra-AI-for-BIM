# Errors: what they mean and how to fix them (Revit 2023-2027, CPython3 and PythonNet3)

How to read a Python node error: the node turns yellow (warning). Hover over it, or open the bubble. Dynamo 4.2 (Revit 2027) shows the message **without the error type**, then the line, e.g.:
```
'ElementId' object has no attribute 'IntegerValue'
  File "<string>", line 14, in <module>
```
Dynamo 3.3 (Revit 2025, CPython3) shows the same kind of bubble (see the rows marked 2025 below).

Ask the user to paste the whole bubble text and the script. If the Revit year matters for the fix and isn't clear, ask for it in the same message (see SKILL.md).

When you answer: one sentence in plain words, then the whole corrected script, then what changed.

| Error message (last line) | Plain-words cause | Fix |
|---|---|---|
| `'ElementId' object has no attribute 'IntegerValue'` | Old code (written for Revit 2025 or earlier) on Revit 2026/2027. IDs became 64-bit in 2024; `IntegerValue` was removed in 2026. | Use the `id_num()` helper (works on every year). Build IDs with `make_id(number)`. |
| `'ElementId' object has no attribute 'Value'` | Code written for 2024+ running on **Revit 2023** (no `.Value` there). | Use the `id_num()` and `make_id()` helpers. |
| `AttributeError: type object 'BuiltInParameterGroup' ...` / `'Definition' object has no attribute 'ParameterGroup'` / `DisplayUnitType` | API removed (`DisplayUnitType` in 2022, `BuiltInParameterGroup` in 2025). | `GetGroupTypeId()` and `GroupTypeId.*`; `UnitTypeId` / `SpecTypeId`. |
| `No method matches given arguments for CreateEqualsRule` (3 arguments) | The case-sensitive overload was removed in Revit 2026. | Drop the `True/False` argument (the 2-argument version works on every year). |
| `The symbol is not active` | A family type is placed before it is activated. | `symbol.Activate()` then `doc.Regenerate()` inside the transaction. |
| `NameError: name 'UnwrapElement' is not defined` (or `IN`) | The code is running outside a Dynamo Python node, or was pasted into the wrong place. | Paste it into a Python Script node. Don't import these names. |
| `'Wall' object has no attribute 'WallType'` (any Revit property missing on a Dynamo element) | The element came from a Dynamo node and is still wrapped. | `element = UnwrapElement(IN[0])` (works on a list too). |
| `Attempt to modify the model outside of transaction.` | The script changes the model without a transaction. | Wrap the changes in `TransactionManager.Instance.EnsureInTransaction(doc)` ... `TransactionTaskDone()`. |
| `TypeError: No method matches given arguments for Set: (<class 'float'>)` (or similar) | The value has the wrong type for the parameter (text into a number, a number into an ElementId ...). | Check `param.StorageType`; convert (`str()`, `int()`, `float()` + `UnitUtils.ConvertToInternalUnits`). |
| `AttributeError: 'NoneType' object has no attribute ...` | Something wasn't found: a parameter name that doesn't exist, a room that isn't placed, `door.ToRoom` outside any room, an element on another level. | Check for `None` before using it, and report "not found" instead. |
| `TypeError: 'X' object is not iterable` / `object of type 'X' has no len()` | One element came in where the code expected a list. | Use `tolist(IN[0])` from the boilerplate. |
| `IndexError: list index out of range` (on `IN[1]`) | The node has fewer inputs than the code reads. | Add input ports with **+** on the Python node, or read optional inputs with `if len(IN) > 1`. |
| `ArgumentException: The name "..." is already in use` / sheet number duplicate | You are creating something whose name or number already exists (often on a second run). | Check existing names first and skip them. |
| Numbers 3.28x or 10.76x too big or small | Units: Revit gives feet / ft2; the user thinks in m or m2. | Convert with `UnitUtils.ConvertFromInternalUnits(value, UnitTypeId.Meters)` or project units. |
| `ModuleNotFoundError: No module named '...'` | A package that isn't bundled. (pandas, numpy and openpyxl are bundled with recent Dynamo versions, e.g. Dynamo 3.3 and 4.2.) | Prefer plain Python and Dynamo's file nodes; don't ask students to pip-install. |
| `SyntaxError` on `print "..."`, `except Exception, e`, `unicode(...)` | IronPython 2.7 code; CPython3 and PythonNet3 run Python 3. | `print("...")`, `except Exception as e`, `str(...)`. |
| The node's engine says **IronPython2**, or `IronPython2 engine is not installed` / the graph asks to install a package | An old graph made for IronPython. Revit 2023+ doesn't include IronPython (only as an unsupported package). | Switch the node's engine to CPython3 (2023-2026) or PythonNet3 (2027) and fix the Python 2 code (rows above). Don't install the IronPython package. |
| `No method matches given arguments for TryParse: (<class 'str'>)` (CPython3) or a similar call with fewer arguments than the API lists | The method has an `out` parameter; CPython3 needs a placeholder for it. | Pass `None` for each out argument and unpack the tuple: `ok, eid = ElementId.TryParse(text, None)`. Works on both engines. |
| Numbers like `0` or `1` where you expected a name (wall kind, storage type ...) | CPython3 turns .NET enums into numbers. | Compare with `==` and write your own label, or use `AsValueString()`. |
| `No constructor matches given arguments` / `No method matches given arguments` on a Python class that inherits a Revit interface (`ISelectionFilter` ...) | Subclassing .NET types is unreliable on CPython3. | Use Dynamo's selection nodes and filter in Python instead. |
| `SyntaxError` on `match`, or on `int \| None`; `TypeError: unsupported operand type(s) for \|: 'dict' and 'dict'`; `'str' object has no attribute 'removeprefix'` | Newer Python syntax; CPython3 is Python 3.9 (3.8 on Revit 2023.0). | Use `if/elif`, drop the type hints, `{**a, **b}`, slicing. |
| The node runs but nothing changes in Revit | Graph is on Manual and wasn't run, the Apply input is False, or a re-run with unchanged inputs was skipped. | Press Run; set Apply to True; change an input or close and reopen the graph to force a re-run. |
| `Changes to groups are allowed only in group edit mode` (Revit error) and **nothing changed** | Some elements are inside model groups. Revit rejects the change and **undoes the whole run** (all elements, not just the grouped ones). Seen when setting wall Comments; renumbering door Marks in groups worked. | Skip grouped elements (`element.GroupId != ElementId.InvalidElementId`) and list them, or ask the user to ungroup/edit the group. |
| `List.FilterByBoolMask operation failed. Object reference not set to an instance of an object.` | The mask contains something that isn't True/False (null), usually from comparing a missing parameter (it comes back as text) with a number. | Make the test always boolean: Code Block `(x < 1000) == true;`. Don't use `List.Clean` on the mask; it misaligns it with the element list. |
| CSV rows come out as columns (Python sees the header column as data; every row "NOT FOUND") | `Data.ImportCSV` with `transpose = False` returns one list per **column**. | Set `transpose` to **True** to get one list per CSV line. |
| Each run adds more elements | Python-created elements are not tracked by Dynamo's element binding. | Make the script skip what exists, or use the creation nodes instead. |
