# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | read-only (changes nothing)
# What it does: lists rooms whose area is below a minimum or above a maximum,
#               plus rooms that are not placed or not enclosed (area 0).
# Inputs:  IN[0] = minimum area, IN[1] = maximum area
#          (both in the project's area units, for example m2)
# Output:  OUT = readable lines, one per room, with the summary first

import clr
import traceback

# Revit API: the classes we use
clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import (FilteredElementCollector, BuiltInCategory,
                               BuiltInParameter, SpecTypeId, UnitUtils, LabelUtils)

# Dynamo's link to the open Revit model
clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager

doc = DocumentManager.Instance.CurrentDBDocument


def main():
    # 1. Read and check the inputs
    try:
        min_area = float(IN[0])
        max_area = float(IN[1])
    except (TypeError, ValueError):
        return ["Please connect two numbers: IN[0] = minimum area, IN[1] = maximum area."]
    if min_area > max_area:
        min_area, max_area = max_area, min_area   # swapped by mistake: fix quietly

    # 2. Revit stores area in square feet. Find the project's display unit (m2, ft2 ...)
    area_unit = doc.GetUnits().GetFormatOptions(SpecTypeId.Area).GetUnitTypeId()
    unit = LabelUtils.GetLabelForUnit(area_unit)

    # 3. Collect every room in the model
    rooms = (FilteredElementCollector(doc)
             .OfCategory(BuiltInCategory.OST_Rooms)
             .WhereElementIsNotElementType())

    small, large, problems = [], [], []
    ok_count = 0
    for room in rooms:
        name = room.get_Parameter(BuiltInParameter.ROOM_NAME).AsString() or "(no name)"
        level = room.Level.Name if room.Level else "(no level)"
        label = "{} | {} {}".format(level, room.Number, name)

        if room.Location is None:            # in the schedule but never placed
            problems.append("NOT PLACED   | " + label)
            continue
        if room.Area <= 0:                    # placed, but walls don't close it
            problems.append("NOT ENCLOSED | " + label)
            continue

        area = UnitUtils.ConvertFromInternalUnits(room.Area, area_unit)
        text = "{} | {:.2f} {}".format(label, area, unit)
        if area < min_area:
            small.append("TOO SMALL    | " + text)
        elif area > max_area:
            large.append("TOO LARGE    | " + text)
        else:
            ok_count += 1

    summary = ("Range {:g}-{:g} {}: {} too small, {} too large, {} not placed/enclosed, {} OK"
               .format(min_area, max_area, unit, len(small), len(large), len(problems), ok_count))
    return [summary] + sorted(small) + sorted(large) + sorted(problems)


# Run, and turn any unexpected error into a message you can paste back to the AI
try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
