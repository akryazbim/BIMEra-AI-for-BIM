# DY-07 · Place families at points: no Python needed

**Type:** WRITES (built-in nodes, Manual run)  ·  **Route:** Nodes only. A good AI answer says so and doesn't write Python
**Model:** any project with a loadable family type (for example a desk) and a level. Always work on a **copy** of your model.

## The request
> Place a family type at 5 points in a row, 2 m apart, on Level 1.

## The node chain
`Family Types` + `Levels` + Code Block `Point.ByCoordinates(0..#5..2000, 0, 0);` > `FamilyInstance.ByPointAndLevel`. Z = 0 already lands on the level.

## Files
- `07-place-families-no-python.dyn`

## How to run it
1. Open a **copy** of your model, then open `07-place-families-no-python.dyn`.
2. Pick the **Family type** and **Level** in the dropdowns; set **How many** and **Spacing** (in project units: mm in a metric project).
3. Run. Change Spacing and Run again: Dynamo **moves the same instances** (element binding) instead of adding new ones.

**Wiring:** `Family Types` + `Levels` dropdowns; `How many` (Integer Slider) and `Spacing` (Number) > Code Block `Point.ByCoordinates(0..#n..s, 0, 0);` > `FamilyInstance.ByPointAndLevel` > `List.Count` > Watch.
