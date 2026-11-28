# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | read-only (changes nothing)
# What it does: a quantity summary of walls grouped by wall type:
#               count, total length, total area and total volume.
#               Stacked walls count once (their sub-walls are skipped).
# Inputs:  IN[0] = True to include curtain walls, False to skip them
# Output:  OUT = [readable lines, table]
#          table = list of rows you can send to Data.ExportCSV or an Excel node

import clr
import traceback

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import (FilteredElementCollector, Wall, WallKind,
                               BuiltInParameter, SpecTypeId, UnitUtils, LabelUtils)

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager

doc = DocumentManager.Instance.CurrentDBDocument


def project_unit(spec):
    """The unit the project shows for a kind of value (length, area, volume)."""
    return doc.GetUnits().GetFormatOptions(spec).GetUnitTypeId()


def param_value(element, bip, unit):
    """Read a built-in number parameter and convert it from Revit's feet to project units."""
    p = element.get_Parameter(bip)
    if p is None or not p.HasValue:
        return 0.0
    return UnitUtils.ConvertFromInternalUnits(p.AsDouble(), unit)


def main():
    include_curtain = bool(IN[0]) if len(IN) > 0 and IN[0] is not None else False

    len_u, area_u, vol_u = (project_unit(SpecTypeId.Length),
                            project_unit(SpecTypeId.Area),
                            project_unit(SpecTypeId.Volume))

    totals = {}   # wall type name -> [count, length, area, volume]
    walls = FilteredElementCollector(doc).OfClass(Wall).WhereElementIsNotElementType()
    for wall in walls:
        if wall.IsStackedWallMember:
            continue      # a piece inside a stacked wall: the stacked wall itself is counted
        if wall.WallType.Kind == WallKind.Curtain and not include_curtain:
            continue
        row = totals.setdefault(wall.WallType.get_Parameter(
            BuiltInParameter.SYMBOL_NAME_PARAM).AsString(), [0, 0.0, 0.0, 0.0])
        row[0] += 1
        row[1] += param_value(wall, BuiltInParameter.CURVE_ELEM_LENGTH, len_u)
        row[2] += param_value(wall, BuiltInParameter.HOST_AREA_COMPUTED, area_u)
        row[3] += param_value(wall, BuiltInParameter.HOST_VOLUME_COMPUTED, vol_u)

    if not totals:
        return [["No walls found."], []]

    lu, au, vu = (LabelUtils.GetLabelForUnit(u) for u in (len_u, area_u, vol_u))
    header = ["Wall type", "Count", "Length ({})".format(lu),
              "Area ({})".format(au), "Volume ({})".format(vu)]
    table = [header]
    lines = []
    for name in sorted(totals):
        c, l, a, v = totals[name]
        table.append([name, c, round(l, 2), round(a, 2), round(v, 3)])
        lines.append("{} | {} walls | {:.2f} {} | {:.2f} {} | {:.3f} {}"
                     .format(name, c, l, lu, a, au, v, vu))

    count = sum(r[0] for r in totals.values())
    lines.insert(0, "{} walls in {} types".format(count, len(totals)))
    return [lines, table]


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
