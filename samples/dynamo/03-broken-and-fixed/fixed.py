# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | read-only (changes nothing)
# What it does: lists every wall with its element ID and wall type name.
# Fixed version of broken_from_forum.py.
#   The fix: ElementId.IntegerValue no longer exists in Revit 2026 and later.
#            Element IDs are now 64-bit numbers: use ElementId.Value instead.
# Inputs:  none
# Output:  OUT = list of [element ID, wall type name]

import clr
clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import FilteredElementCollector, Wall

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager

doc = DocumentManager.Instance.CurrentDBDocument

walls = FilteredElementCollector(doc).OfClass(Wall).WhereElementIsNotElementType()

OUT = [[w.Id.Value, w.Name] for w in walls]   # .Value replaces .IntegerValue
