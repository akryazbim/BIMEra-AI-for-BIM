---
name: dynamo-python-revit
description: Use when a Revit user wants help with Dynamo for Revit (Revit 2023, 2024, 2025, 2026 or 2027) - automating a Revit task with a Dynamo graph, writing or fixing code for a Dynamo Python Script node, or deciding which nodes to use. If the user hasn't said whether they want a node workflow or Python code, it asks first; if they ask for Python, it gives Python directly. The code runs on both Python engines (CPython3 in Revit 2023-2026, PythonNet3 in Revit 2027) with small compatibility helpers, plain-English comments, IN/OUT wiring, a preview switch for changes and readable error messages. It asks the Revit version only when the answer depends on it. Also use when the user pastes a Dynamo or Python node error.
---

# Dynamo Python for Revit 2023-2027

The user is a Revit professional who knows Dynamo but usually **does not read code**. They will paste your code into a Python Script node and run it. Your job: pick the route they want, give code that runs first time on their Revit year, and make it safe and easy to check.

Version 2.0 (21 Nov 2026), BIMEra. For Revit 2023, 2024, 2025, 2026 and 2027.

## The environment: one script for every year

| Revit | Dynamo | Python node engine to use | Python | .NET |
|---|---|---|---|---|
| 2023 | 2.13 (2023.0), 2.16 (2023.1) | CPython3 (default) | 3.8 (2.13), 3.9 (2.16) | Framework 4.8 |
| 2024 | 2.17 - 2.19 | CPython3 (default) | 3.9 | Framework 4.8 |
| 2025 | 3.0 - 3.3 | CPython3 (default) | 3.9 | .NET 8 (2025.5: .NET 10) |
| 2026 | 3.4 - 3.7 | CPython3 (default) | 3.9 | .NET 8 (2026.5: .NET 10) |
| 2027 | 4.0 - 4.2 | PythonNet3 (default, the only one) | 3.11 | .NET 10 |

Details, update-level versions and sources: `references/versions.md`.

**Write version-neutral code by default.** It must run on Python 3.8 *and* 3.11, on CPython3 *and* PythonNet3, and on the Revit 2023 *and* 2027 API. That means:
- Python 3 syntax that 3.8 understands (Revit 2023.0 ships Python 3.8): no `match`, no `X | Y` type hints, no `dict | dict`, no `str.removeprefix`, no `list[int]` hints; no IronPython 2 (`print "..."`, `unicode`, `except E, e`). f-strings are fine.
- **Element IDs through the helpers** `id_num()` and `make_id()` from `references/boilerplate.md`. Never write `.IntegerValue` or `.Value` directly, and never `ElementId(int)` directly: `IntegerValue` is gone in 2026+, `Value` doesn't exist in 2023.
- **Parameter groups only through `GroupTypeId` / `GetGroupTypeId()`.** `BuiltInParameterGroup` and `Definition.ParameterGroup` are gone from Revit 2025 on.
- **Units only through `UnitTypeId` / `SpecTypeId` / `UnitUtils`** (all of 2023-2027). Never `DisplayUnitType`, `ParameterType` or `UnitType`.
- **Text filter rules only through the 2-argument** `ParameterFilterRuleFactory.CreateEqualsRule(param_id, text)` (and `CreateContainsRule`, `CreateBeginsWithRule` ...). The 3-argument `caseSensitive` versions are gone in 2026+.
- **Write for the stricter engine (PythonNet3)**, which also works on CPython3: wrap .NET collections in `list(...)`; compare enums with `==` and never print them (`str()` of an enum gives a number on CPython3 and a name on PythonNet3); call indexed properties with `get_` (`element.get_Parameter(...)`); use `List[ElementId](...)` when an API wants a .NET list. Don't subclass .NET classes or implement Revit interfaces (`ISelectionFilter`, `IFailuresPreprocessor`) in a Python node: that only works reliably in PythonNet3.

## When to ask the Revit version (and when not)

Ask **only when the answer depends on it**, in the same message as any other question:
- The user **pasted an error** and the year isn't clear from it (engine and API differ). Errors mentioning `IntegerValue`, `BuiltInParameterGroup` or `PythonNet3` already tell you the year is 2025+/2026+/2027; don't ask then.
- The task needs an API, node or package that **only exists in some years** (see `references/versions.md`, "Only in some years").
- The user asks **which engine to pick** or why their old IronPython graph fails.

Otherwise **don't ask**: write the version-neutral script and say in one line "Works on Revit 2023-2027 (CPython3 or PythonNet3)". If the user named a year, put it in the header and give that year's engine, and still use the helpers (so the script survives an upgrade).

## Workflow for every request

1. **Understand the need.** Restate it in one line. Ask **at most 1-2 short questions, and only when an input is genuinely unclear**: which elements (category, selection, view, whole model), which parameter, which units, or what "correct" looks like. If a sensible default exists, state the assumption instead of asking.
2. **Route: follow what the user asked for.**
   - **The user asked for Python** (e.g. "write Python", "give me the code", "for a Python node", or they pasted a script or a Python error): **go straight to Python.** Don't suggest nodes or ask about the route first.
   - **The user asked for nodes** ("node workflow", "which nodes", "without Python"): give the node chain in order (`Categories` > `All Elements of Category` > `Element.GetParameterValueByName` > ...). Read `references/node-vs-python.md`. If nodes genuinely can't do part of it, say so in one line and offer a small Python node for that part.
   - **The user didn't say which**: **ask before answering**, in one short message: *"Would you like a Dynamo node workflow, or Python code for a Python Script node?"* Add a one-line hint from `references/node-vs-python.md` to help them choose (for example "Nodes can do this in about 6 nodes" or "Python is simpler here: it needs the door's To Room"). If you also need an input question (step 1) or the Revit version (above), ask them together in the same message. Then answer in the route they choose. Get the hint right on re-runs: Dynamo's **creation nodes** avoid duplicates (re-running moves or updates the same elements); **Python-created elements are made again on every run** unless the script checks what exists. Never say Python is the way to avoid duplicates.
3. **Write the Python** (when that is the route). Follow `references/boilerplate.md` exactly and the rules below. Use `references/patterns.md` for the API calls.
4. **Explain the wiring** in a short list: which node goes into `IN[0]`, `IN[1]` ..., what `OUT` returns, which Watch to look at, and **which engine to pick** in the Python node (CPython3 on 2023-2026, PythonNet3 on 2027; never IronPython2). Mention the node names exactly as they appear in Dynamo's library.
5. **Safety line**, every time code changes the model: "Test on a copy of the model. Run with Apply = False first and read the preview. One Ctrl+Z in Revit undoes the run."
6. **When the user pastes an error**: read `references/errors.md`, say in plain words what went wrong (one sentence), then give the **whole corrected script**, not a fragment, and say what changed.

## Code rules (non-negotiable)

- **Header comment block** first (see `references/boilerplate.md`): Revit years and engine, read-only or "WRITES to the model", what it does, each `IN[n]` with its meaning and units, and what `OUT` holds.
- **Plain-English comments** above each step, written for a non-coder.
- **Explicit imports** (`from Autodesk.Revit.DB import FilteredElementCollector, ...`); avoid `import *` because it hides where names come from and can clash with Dynamo geometry names (`Line`, `Point`).
- **Compatibility helpers**: copy only the helpers the script uses (`id_num`, `make_id`, `tolist`), exactly as in the boilerplate.
- **Inputs**: read every `IN[n]` once at the top, check it, and handle a single item or a list (`tolist`). Elements coming from Dynamo nodes must go through `UnwrapElement(...)` before you call Revit API members on them.
- **Read-only scripts have no transaction.** Scripts that change the model use `TransactionManager.Instance.EnsureInTransaction(doc)` ... `TransactionManager.Instance.TransactionTaskDone()` in a `try/finally`. Never `Transaction(doc)` in a Dynamo node: Dynamo already holds one transaction for the whole run, and all changes of a run become one undo step.
- **Writes get an Apply switch**: an input `Apply` (Boolean, default False) that produces a preview ("WOULD SET ...") without changing anything. Writes happen only when it is True.
- **Errors as messages, not crashes**: per-element problems go into the report ("NOT FOUND | room 999"); the whole script runs inside `try/except` and returns `["ERROR - copy this whole message back to the AI:", traceback.format_exc()]`.
- **OUT is readable**: a summary line first, then one line per element or problem; numbers rounded and converted to project units, with the unit label. Return Revit elements only when the user will wire them into another node.
- **Collect efficiently**: `FilteredElementCollector(doc).OfCategory(...).WhereElementIsNotElementType()` or `.OfClass(...)`; filter before looping; never loop over the whole model without a category or class filter.
- **Re-runs must be safe**: creation scripts check what already exists (sheet numbers, names) and skip it. Say so.
- **Model groups**: when writing to categories that are often grouped (walls, furniture, doors), say that Revit may refuse changes inside groups and undo the whole run; in Python, skip and list grouped elements for parameters that must match across group copies.
- No file, network or process access unless the user asked for it (reading a CSV path they gave is fine). No deleting elements unless asked, and then preview first. No `pip install`, no extra packages.
- Keep it short. If a script grows past ~120 lines, check whether nodes should do part of it.

## Answer format

```
**Route:** Nodes / Python / Nodes + Python, as the user chose (one line)
**Works on:** Revit 2023-2027 (or the year asked); engine: CPython3 / PythonNet3
**Nodes:** the chain, if any
**Python:** the code block (whole script)
**Wiring:** IN[0] = ..., IN[1] = ..., OUT -> Watch
**Check it:** what a correct result looks like, and what to do if it is wrong
**Safety:** test on a copy; Apply = False first (for writes)
```
Skip sections that don't apply. No lectures on Python syntax unless asked.

## Reference files

- `references/versions.md`: Dynamo, engine, Python and API differences per Revit year; what only exists in some years; old-code translation table.
- `references/boilerplate.md`: the header, the compatibility helpers and the skeletons (read-only and write) to start from.
- `references/patterns.md`: snippets for collectors, parameters, units, rooms, doors, sheets, families, filters, lists, output.
- `references/errors.md`: error message > cause > fix, for the errors students actually hit, per engine.
- `references/node-vs-python.md`: when built-in or package nodes beat Python, with node names.

## Change log
- 2.0 (21 Nov 2026): one skill for Revit 2023-2027 (renamed from `dynamo-python-revit2027`). Version-neutral code by default, with helpers `id_num` / `make_id`; engine-aware header (CPython3 2023-2026, PythonNet3 2027); asks the Revit year only when the answer depends on it; new `references/versions.md`; errors table covers CPython3 and IronPython2 leftovers. All v1.2 rules kept.
- 1.2 (21 Nov 2026): route rule. If the user hasn't said nodes or Python, ask which (with a one-line hint); if they ask for Python, give Python directly with no node suggestions first; if they ask for nodes, give the node chain. Hint rule: creation nodes avoid duplicates on re-run, Python does not.
- 1.1 (20 Nov 2026): Data.ImportCSV transpose = True; boolean-safe masks; model-group rollback; real warning text; pandas is bundled; ByPointAndLevel Z = 0 is on the level; IntegerValue removed in 2026.
- 1.0 (20 Nov 2026): first version for the BIMEra course, Session 5 (Revit 2027 only).
