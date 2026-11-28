# DY-04 · Room parameters from a CSV

**Type:** WRITES (with a preview switch)  ·  **Route:** Nodes + Python (nodes read the file; Python matches rows to rooms and reports problems)
**Model:** any project with numbered rooms. Always work on a **copy** of your model.

## The request
> I have a CSV with room numbers and comments. Can Dynamo fill in the Comments of each room from it?

## How it works
Nodes read the CSV; Python matches each row to a room by its number, shows a preview first, and only writes when you switch **Apply** on.

## Files
- `04-parameters-from-csv.dyn`
- `rooms.csv` (a tiny example: room 101, and room 999, which usually doesn't exist, to show NOT FOUND)
- `rooms_from_csv.py`

## How to run it
1. Open a **copy** of your model. Edit `rooms.csv` to fit it: first column `Number`, then one column per parameter (header = parameter name, e.g. `Comments`).
2. Open `04-parameters-from-csv.dyn`; in **CSV file** click **Browse** and pick your CSV.
3. Keep **Apply** = False and Run: read the PREVIEW (WOULD SET / NOT FOUND / NO PARAM lines). Nothing changes yet.
4. Set **Apply** = True and Run again. One Ctrl+Z in Revit undoes it.

Notes:
- Keep **Transpose = True** (False gives columns, and nothing matches).
- `Data.ImportCSV` turns numbers into numbers, so a room number `001` arrives as `1`. Keep such numbers as text (e.g. `R001`) or tell the AI.

**Wiring:** `CSV file` (File Path) > `Data.ImportCSV`.filePath; **`transpose` = True** (one list per CSV line); ImportCSV > IN[0]; `Apply` (Boolean) > IN[1]; OUT > Watch.
