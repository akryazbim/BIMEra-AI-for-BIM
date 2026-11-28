# Dynamo samples

Seven small Dynamo graphs from Session 5. Each folder has the `.dyn` graph, the Python code as a separate `.py` file (easy to read and to paste into a Python Script node), and a **CARD.md** that explains the request, why it uses nodes or Python, how to run it and how the inputs are wired.

| # | Sample | Changes the model? | Route |
|---|---|---|---|
| [01](01-rooms-area-range/) | Rooms outside an area range | No (read-only) | Python |
| [02](02-walls-by-type/) | Walls by type: quantity summary | No (read-only) | Python |
| [03](03-broken-and-fixed/) | A broken forum script, and the fix | No (read-only) | Python (debugging) |
| [04](04-parameters-from-csv/) | Room parameters from a CSV | Yes, with a preview switch | Nodes + Python |
| [05](05-renumber-doors-by-room/) | Renumber doors by room | Yes, with a preview switch | Python |
| [06](06-sheets-from-list/) | Sheets from a list | Yes, with a preview switch | Nodes + Python |
| [07](07-place-families-no-python/) | Place families at points | Yes | Nodes only (no Python needed) |

## Revit version

Written for **Revit 2027 (Dynamo 4, PythonNet3 engine)**. On Revit 2023–2026, set the Python node's engine to **CPython3**; if a script complains, paste the error and the script into Claude with the [`dynamo-python-revit`](../../skills/dynamo-python-revit/) skill and say your Revit year.

## How to use

1. Open a **copy** of your model in Revit, then Manage › Dynamo.
2. Open the `.dyn` file and read its CARD.md.
3. For samples that change the model: run with **Apply = False** first and read the preview, then Apply = True. One Ctrl+Z in Revit undoes the run.
4. Sample 04: click **Browse** on the CSV file input and pick `rooms.csv` (or your own CSV).

Every script ends with a readable error message you can paste back to the AI.
