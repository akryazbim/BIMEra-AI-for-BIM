# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | WRITES to the model when Apply = True
# What it does: fills room parameters from a CSV table, matching rows by room Number.
#   CSV layout (first row = headers):
#       Number, Comments, Occupancy
#       101,    Checked,  Office
#   Column 1 is the room Number. Every other header is a parameter name to fill.
# Inputs:  IN[0] = the CSV rows (connect Data.ImportCSV -> this node)
#          IN[1] = Apply: False = preview only (nothing changes), True = write the values
# Output:  OUT = readable report, one line per change, problem or skipped row

import clr
import traceback

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import (FilteredElementCollector, BuiltInCategory,
                               StorageType, UnitUtils)

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager
from RevitServices.Transactions import TransactionManager

doc = DocumentManager.Instance.CurrentDBDocument


def clean(value):
    """CSV cells arrive as text or numbers; make them tidy text."""
    if value is None:
        return ""
    if isinstance(value, float) and value.is_integer():
        value = int(value)        # 101.0 -> "101"
    return str(value).strip()


def set_value(param, text):
    """Write text into a parameter, respecting its type. Returns None or a problem."""
    st = param.StorageType
    if st == StorageType.String:
        param.Set(text)
    elif st == StorageType.Integer:
        param.Set(int(float(text)))
    elif st == StorageType.Double:
        # The CSV is in project units (e.g. mm or m2); Revit stores feet internally
        param.Set(UnitUtils.ConvertToInternalUnits(float(text), param.GetUnitTypeId()))
    else:
        return "type '{}' can't be set from text".format(st)
    return None


def main():
    rows = IN[0]
    apply_changes = bool(IN[1]) if len(IN) > 1 else False
    if not rows or len(rows) < 2:
        return ["The CSV needs a header row and at least one data row."]

    headers = [clean(h) for h in rows[0]]
    param_names = headers[1:]

    # Find every room by its Number
    rooms = {}
    for room in (FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Rooms)
                 .WhereElementIsNotElementType()):
        rooms.setdefault(room.Number, []).append(room)

    report = []
    changed = problems = 0
    if apply_changes:
        TransactionManager.Instance.EnsureInTransaction(doc)
    try:
        for row in rows[1:]:
            cells = [clean(c) for c in row]
            if not any(cells):
                continue                              # blank line in the CSV
            number = cells[0]
            matches = rooms.get(number, [])
            if not matches:
                report.append("NOT FOUND | room {}".format(number))
                problems += 1
                continue
            if len(matches) > 1:
                report.append("CHECK     | {} rooms share number {}; all updated"
                              .format(len(matches), number))
            for room in matches:
                for name, text in zip(param_names, cells[1:]):
                    param = room.LookupParameter(name)
                    if param is None:
                        report.append("NO PARAM  | room {}: no parameter '{}'".format(number, name))
                        problems += 1
                        continue
                    if param.IsReadOnly:
                        report.append("READ-ONLY | room {}: '{}'".format(number, name))
                        problems += 1
                        continue
                    old = param.AsValueString() or param.AsString() or ""
                    if old == text:
                        continue                      # already right: leave it alone
                    try:
                        issue = set_value(param, text) if apply_changes else None
                    except Exception as e:
                        issue = str(e)
                    if issue:
                        report.append("FAILED    | room {} '{}': {}".format(number, name, issue))
                        problems += 1
                    else:
                        verb = "SET" if apply_changes else "WOULD SET"
                        report.append("{:<9} | room {} '{}': '{}' -> '{}'"
                                      .format(verb, number, name, old, text))
                        changed += 1
    finally:
        if apply_changes:
            TransactionManager.Instance.TransactionTaskDone()

    mode = "APPLIED" if apply_changes else "PREVIEW (set Apply to True to write)"
    report.insert(0, "{}: {} values to change, {} problems".format(mode, changed, problems))
    return report


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
