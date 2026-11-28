# DY-01 · Rooms outside an area range

**Type:** Read-only  ·  **Route:** Python (nodes could do the filter; Python adds "not placed / not enclosed", levels and units in one readable list)
**Model:** any metric project with rooms. Always work on a **copy** of your model.

## The request
> Show me all rooms smaller than 10 m2 or bigger than 40 m2, with their level and number.

## Why Python here
A node chain would count unplaced or unenclosed rooms (area 0) as "too small", and it needs extra nodes for units and the level. One Python node handles all of that and converts the area to the project's units.

## Files
- `01-rooms-area-range.dyn`
- `rooms_area_range.py`

## How to run it
1. Open a **copy** of your model. Manage > Dynamo (or Dynamo Player).
2. Open `01-rooms-area-range.dyn`.
3. Set **Minimum area** and **Maximum area** (in the project's area units, m² in a metric project).
4. Press **Run**. Read the Watch **Rooms outside the range**: summary first, then one line per room (TOO SMALL, TOO LARGE, NOT PLACED, NOT ENCLOSED).

**Wiring:** `Minimum area` (Number) > IN[0]; `Maximum area` (Number) > IN[1]; OUT > Watch.
