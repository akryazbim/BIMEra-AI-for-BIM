# -*- coding: utf-8 -*-
"""<One sentence: what the button does and to what.>
Preview first, then one undoable step. Settings: settings.json (Shift+click to edit)."""
# ---------------------------------------------------------------------------
# BIMEra pyRevit button template (Revit 2023-2027, pyRevit 7, IronPython 2.7).
# Copy into <Button>.pushbutton\script.py and replace the parts marked <...>.
# Rules this template follows:
#   - IronPython 2.7 (pyRevit's default on every Revit year): no f-strings,
#     use "{}".format(); keep the source ASCII.
#   - Element ids through pyRevit's version-aware helpers (64-bit on 2024+,
#     32-bit on 2023): never .IntegerValue / .Value / ElementId(n) directly.
#   - Read first, show a preview, ask, then change in ONE transaction (one Ctrl+Z).
#   - Any error: roll back everything and tell the user in plain words.
#   - Safe to run twice: rows that are already done are reported as OK.
# ---------------------------------------------------------------------------
import io
import json
import os

from Autodesk.Revit import DB
from pyrevit import forms, revit, script
from pyrevit.compat import get_elementid_value_func, get_elementid_from_value_func

doc = revit.doc
output = script.get_output()
output.set_title("<Tool name>")
TOOL = "<Tool name>"


id_value = get_elementid_value_func()        # id_value(el.Id) -> number, on every Revit year
element_id = get_elementid_from_value_func()  # element_id(number) -> DB.ElementId, on every Revit year


# 1. Settings file next to this script (rules the user can change without code).
settings_file = os.path.join(os.path.dirname(__file__), "settings.json")
try:
    with io.open(settings_file, encoding="utf-8") as f:
        settings = json.load(f)
except Exception as err:
    forms.alert("Can't read the settings file:\n{}\n\n{}".format(settings_file, err), exitscript=True)


# 2. Read the model and decide what to do. NO changes here.
def plan(doc, settings):
    """Return one row per element: what it is now, what it should be, and a status."""
    rows = []
    for el in DB.FilteredElementCollector(doc).OfClass(DB.ViewSheet):   # <what to look at>
        current = el.Name
        wanted = current                                                 # <apply the rule>
        rows.append({"id": id_value(el.Id), "current": current, "wanted": wanted,
                     "status": "OK" if wanted == current else "Change", "note": ""})
    return rows


rows = plan(doc, settings)
todo = [r for r in rows if r["status"] == "Change"]

# 3. Preview in the output window. linkify = click to select/zoom in Revit.
output.print_md("## {}: preview".format(TOOL))
output.print_table([[output.linkify(element_id(r["id"]), str(r["id"])), r["current"], r["wanted"],
                     r["status"], r["note"]] for r in rows],
                   columns=["Element", "Now", "Will be", "Status", "Note"])
output.print_md("**{}** to change, **{}** already OK.".format(len(todo), len(rows) - len(todo)))

if not todo:
    forms.alert("Nothing to change: everything already follows the rule.", title=TOOL)
    script.exit()

# 4. Ask before changing anything.
if not forms.alert("Change {} element(s) as listed in the output window?\n\n"
                   "It is one step: Ctrl+Z undoes all of it.".format(len(todo)),
                   title=TOOL, yes=True, no=True):
    script.exit()


# 5. Apply in ONE transaction. Check the commit really happened.
def apply(doc, todo):
    tx = DB.Transaction(doc, "BIMEra: {}".format(TOOL))   # this is the name in Revit's Undo list
    tx.Start()
    try:
        for r in todo:
            el = doc.GetElement(element_id(r["id"]))
            el.Name = r["wanted"]                           # <the change>
        if tx.Commit() != DB.TransactionStatus.Committed:
            raise Exception("Revit did not commit the change.")
    except Exception:
        if tx.HasStarted() and not tx.HasEnded():
            tx.RollBack()
        raise
    return len(todo)


try:
    count = apply(doc, todo)
except Exception as err:
    forms.alert("Nothing was changed. Revit reported:\n\n{}".format(err), title=TOOL)
    script.exit()

output.print_md("### Done: changed {} element(s). Undo with Ctrl+Z (one step).".format(count))
