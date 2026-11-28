# DY-05 · Renumber doors by room

**Type:** WRITES (with a preview switch)  ·  **Route:** Python (no node gives a door's To/From Room, and numbering in order needs logic)
**Model:** any project with doors and rooms. Always work on a **copy** of your model.

## The request
> Renumber all doors by the room they open into, like 101-1, 101-2.

## Why Python here
No node gives a door's To Room, and the numbering needs ordering plus a preview.

## Files
- `05-renumber-doors-by-room.dyn`
- `renumber_doors.py`

## How to run it
1. Open a **copy** of your model, then open `05-renumber-doors-by-room.dyn`.
2. **Apply** = False, Run: read the PREVIEW (old > new Mark per door; doors without a room are listed and left alone).
3. **Apply** = True, Run. One Ctrl+Z undoes it.

An exterior door counts for the room it opens into (its To Room).

**Wiring:** `Apply` (Boolean) > IN[0]; `Separator` (String, default `-`) > IN[1]; OUT > Watch.
