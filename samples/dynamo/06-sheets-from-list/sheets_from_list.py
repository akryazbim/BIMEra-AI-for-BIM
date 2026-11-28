# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | WRITES to the model when Apply = True
# What it does: creates sheets from a list of "number, name" lines.
#               Sheets whose number already exists are skipped (safe to run twice).
# Inputs:  IN[0] = the list, e.g. ["A101, Ground Floor Plan", "A102, First Floor Plan"]
#                  (a list from a Code Block, or one text with a line per sheet)
#          IN[1] = title block to use: family name, type name or "Family : Type".
#                  Leave empty to use the first title block in the model.
#          IN[2] = Apply: False = preview only, True = create the sheets
# Output:  OUT = readable report

import clr
import traceback

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import (FilteredElementCollector, BuiltInCategory,
                               ViewSheet, FamilySymbol)

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager
from RevitServices.Transactions import TransactionManager

doc = DocumentManager.Instance.CurrentDBDocument


def read_lines(data):
    """Accept a list of strings or one string with a line per sheet."""
    if data is None:
        return []
    if isinstance(data, str):
        data = data.replace(";", "\n").splitlines()
    return [str(x).strip() for x in data if str(x).strip()]


def find_title_block(wanted):
    blocks = list(FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_TitleBlocks)
                  .OfClass(FamilySymbol))
    if not blocks:
        return None, "The model has no title block types. Load one first."
    if not wanted:
        return blocks[0], None
    wanted = wanted.strip().lower()
    for tb in blocks:
        names = {tb.FamilyName.lower(), tb.Name.lower(),
                 "{} : {}".format(tb.FamilyName, tb.Name).lower(),
                 "{}:{}".format(tb.FamilyName, tb.Name).lower()}
        if wanted in names:
            return tb, None
    options = ", ".join("{} : {}".format(t.FamilyName, t.Name) for t in blocks)
    return None, "No title block called '{}'. Available: {}".format(wanted, options)


def main():
    lines = read_lines(IN[0])
    tb_name = str(IN[1]) if len(IN) > 1 and IN[1] else ""
    apply_changes = bool(IN[2]) if len(IN) > 2 else False

    if not lines:
        return ["Connect a list of 'number, name' lines to IN[0]."]

    title_block, problem = find_title_block(tb_name)
    if problem:
        return [problem]

    existing = set(s.SheetNumber for s in
                   FilteredElementCollector(doc).OfClass(ViewSheet))

    todo, report = [], []
    for line in lines:
        if "," not in line:
            report.append("SKIPPED  | '{}' (expected 'number, name')".format(line))
            continue
        number, name = [part.strip() for part in line.split(",", 1)]
        if number in existing:
            report.append("EXISTS   | {} already in the model, skipped".format(number))
            continue
        existing.add(number)      # also catches the same number twice in the list
        todo.append((number, name))

    created = 0
    if apply_changes and todo:
        TransactionManager.Instance.EnsureInTransaction(doc)
        try:
            for number, name in todo:
                try:
                    sheet = ViewSheet.Create(doc, title_block.Id)
                    sheet.SheetNumber = number
                    sheet.Name = name
                    report.append("CREATED  | {} - {}".format(number, name))
                    created += 1
                except Exception as e:
                    report.append("FAILED   | {} - {}: {}".format(number, name, e))
        finally:
            TransactionManager.Instance.TransactionTaskDone()
    else:
        for number, name in todo:
            report.append("WOULD ADD | {} - {}".format(number, name))

    mode = "APPLIED" if apply_changes else "PREVIEW (set Apply to True to create)"
    report.insert(0, "{}: {} new sheets, title block '{} : {}'".format(
        mode, created if apply_changes else len(todo),
        title_block.FamilyName, title_block.Name))
    return report


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
