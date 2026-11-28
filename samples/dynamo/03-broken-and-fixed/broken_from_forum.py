# A typical script copied from an old forum post (written for Revit 2022 and IronPython).
# Request: "List every wall with its element ID and type name."
# It fails in Revit 2027. Run it, read the error, paste the error back to the AI.
import clr
clr.AddReference('RevitAPI')
from Autodesk.Revit.DB import *
clr.AddReference('RevitServices')
from RevitServices.Persistence import DocumentManager

doc = DocumentManager.Instance.CurrentDBDocument

walls = FilteredElementCollector(doc).OfClass(Wall).ToElements()

OUT = [[w.Id.IntegerValue, w.Name] for w in walls]
