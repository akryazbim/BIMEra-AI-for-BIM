# Dynamo 4.2 (Revit 2027) | Python engine: PythonNet3 | WRITES to the model when Apply = True
# What it does: gives every door a Mark based on the room it opens into:
#               room 101 with three doors -> 101-1, 101-2, 101-3
#               (doors in a room are numbered left to right, then bottom to top)
# Rules:   the door's "To Room" is used; if it has none, its "From Room".
#          Doors with no room at all are listed and left unchanged.
# Inputs:  IN[0] = Apply: False = preview only, True = write the new Marks
#          IN[1] = separator between room number and door count (default "-")
# Output:  OUT = readable report

import clr
import traceback

clr.AddReference("RevitAPI")
from Autodesk.Revit.DB import FilteredElementCollector, BuiltInCategory, BuiltInParameter

clr.AddReference("RevitServices")
from RevitServices.Persistence import DocumentManager
from RevitServices.Transactions import TransactionManager

doc = DocumentManager.Instance.CurrentDBDocument


def room_of(door):
    """The room a door opens into (To Room), else the room it opens from."""
    return door.ToRoom or door.FromRoom


def position(door):
    """Where the door is, for sorting. Some doors (e.g. in curtain walls) have no
    location point, so use the middle of their bounding box instead."""
    loc = door.Location
    if loc is not None and hasattr(loc, "Point"):
        return loc.Point
    box = door.get_BoundingBox(None)
    if box is None:
        return None
    return (box.Min + box.Max) / 2.0


def main():
    apply_changes = bool(IN[0]) if len(IN) > 0 else False
    sep = str(IN[1]) if len(IN) > 1 and IN[1] is not None else "-"

    doors = (FilteredElementCollector(doc).OfCategory(BuiltInCategory.OST_Doors)
             .WhereElementIsNotElementType().ToElements())

    by_room, no_room = {}, []
    for door in doors:
        room = room_of(door)
        if room is None:
            no_room.append(door)
        else:
            by_room.setdefault(room.Number, []).append(door)

    # Work out the new Marks first (nothing changes yet)
    plan = []    # (door, old mark, new mark, room number)
    for number in sorted(by_room):
        group = by_room[number]
        def sort_key(d):
            p = position(d)
            return (0, 0) if p is None else (round(p.X, 2), round(p.Y, 2))
        group.sort(key=sort_key)
        for i, door in enumerate(group, 1):
            mark = door.get_Parameter(BuiltInParameter.ALL_MODEL_MARK)
            plan.append((door, mark.AsString() or "", "{}{}{}".format(number, sep, i), number))

    to_change = [p for p in plan if p[1] != p[2]]
    report = []

    if apply_changes and to_change:
        TransactionManager.Instance.EnsureInTransaction(doc)
        try:
            # Pass 1: temporary marks, so two doors never share a Mark half-way through
            for door, old, new, num in to_change:
                door.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set("tmp-{}".format(door.Id.Value))
            # Pass 2: the real marks
            for door, old, new, num in to_change:
                door.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).Set(new)
        finally:
            TransactionManager.Instance.TransactionTaskDone()

    verb = "SET" if apply_changes else "WOULD SET"
    for door, old, new, num in to_change:
        report.append("{} | door {} ({}): '{}' -> '{}'".format(
            verb, door.Id.Value, door.Name, old, new))
    for door in no_room:
        report.append("NO ROOM | door {} ({}) mark '{}' left unchanged".format(
            door.Id.Value, door.Name,
            door.get_Parameter(BuiltInParameter.ALL_MODEL_MARK).AsString() or ""))

    mode = "APPLIED" if apply_changes else "PREVIEW (set Apply to True to write)"
    report.insert(0, "{}: {} doors, {} to renumber, {} already right, {} without a room".format(
        mode, len(doors), len(to_change), len(plan) - len(to_change), len(no_room)))
    return report


try:
    OUT = main()
except Exception:
    OUT = ["ERROR - copy this whole message back to the AI:", traceback.format_exc()]
