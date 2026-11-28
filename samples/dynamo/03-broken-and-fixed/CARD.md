# DY-03 · A broken forum script, and the fix

**Type:** Read-only  ·  **Route:** Python (debugging: paste the error back)
**Model:** any project with walls. Always work on a **copy** of your model.

## The request
> I found this script on a forum to list walls with their IDs. In Dynamo the Python node turns yellow. (Paste the warning and the script.)

## What a good answer looks like
One plain sentence ("Revit 2026 removed `ElementId.IntegerValue`, so in Revit 2027 you read the ID with `.Value`"), then the whole corrected script, ready to paste.

## Files
- `03a-broken.dyn`, `broken_from_forum.py`: the old script (fails on purpose)
- `03b-fixed.dyn`, `fixed.py`: the corrected script

## How to run it
1. In a copy of your model, open `03a-broken.dyn` and Run. The Python node turns yellow; hover over it to read the warning (`'ElementId' object has no attribute 'IntegerValue'`).
2. Copy the warning and the script into Claude (with the `dynamo-python-revit` skill), as in the request above.
3. Paste the returned script into the node (or open `03b-fixed.dyn`) and Run again: every wall with its ID and type.

**Wiring:** No inputs; OUT > Watch.
