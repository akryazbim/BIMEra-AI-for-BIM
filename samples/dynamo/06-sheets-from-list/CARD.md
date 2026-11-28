# DY-06 · Sheets from a list

**Type:** WRITES (with a preview switch)  ·  **Route:** Either. `Sheet.ByNameNumberTitleBlock` works for a clean list; Python adds "skip numbers that already exist" and a preview
**Model:** any project with at least one title block loaded. Always work on a **copy** of your model.

## The request
> Create sheets from a list of numbers and names. Some of the sheets may already exist.

## Why nodes + Python here
`Sheet.ByNameNumberTitleBlock` stops on a number that already exists, so Python checks first and skips those. The title block is picked by name (or the first one in the model).

## Files
- `06-sheets-from-list.dyn`
- `sheets_from_list.py`

## How to run it
1. Open a **copy** of your model, then open `06-sheets-from-list.dyn`.
2. **Sheets**: `A901, Name; A902, Name` (separate sheets with `;`). **Title block**: leave empty for the first one in the model, or type its name.
3. **Apply** = False, Run: read the PREVIEW (WOULD ADD / EXISTS).
4. **Apply** = True, Run. Running again is safe: existing numbers are skipped.

**Wiring:** `Sheets` (String) > IN[0]; `Title block` (String) > IN[1]; `Apply` (Boolean) > IN[2]; OUT > Watch.
