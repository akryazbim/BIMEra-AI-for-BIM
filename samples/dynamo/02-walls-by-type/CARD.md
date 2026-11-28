# DY-02 · Walls by type: quantity summary

**Type:** Read-only  ·  **Route:** Python (grouping + sums + unit conversion in one node; the node route needs GroupByKey and several Math.Sum chains)
**Model:** any project with walls. Always work on a **copy** of your model.

## The request
> I need a quick table of walls per wall type: how many, total length, area and volume.

## Why Python here
The node route needs about a dozen nodes with tricky lacing, and stacked walls are easily counted twice. One Python node groups, sums and converts to the project's units.

## Files
- `02-walls-by-type.dyn`
- `walls_by_type.py`

## How to run it
1. Open a copy of your model, then `02-walls-by-type.dyn`.
2. **Include curtain walls**: False (default) or True.
3. Run. The Watch shows `[readable lines, table]`, one line per wall type (count, length, area, volume, in the project's units). To save a file, connect a Code Block `x[1];` to `Data.ExportCSV`.

**Wiring:** `Include curtain walls` (Boolean) > IN[0]; OUT > Watch.
