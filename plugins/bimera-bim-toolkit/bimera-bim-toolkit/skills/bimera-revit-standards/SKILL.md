---
name: bimera-revit-standards
description: Use when checking or converting a Revit model to BIMEra standards (level, floor plan, sheet, wall type, door type, view template and filter naming), through the Revit MCP tools. Produces a dry-run report first, applies approved changes in one undoable transaction, then verifies. Renames in place only; never changes geometry, elevations or the types assigned to elements. Ships reusable scripts in scripts/.
version: 1.1
---

# BIMEra Revit Standards (v1.1)

Rules derived from the BIMEra reference models `BIMEra_Standard_Office_A.rvt` and
`BIMEra_Standard_Office_B.rvt` (course models, not shipped here; they agree on every rule), corrected and approved by the BIM manager.
To use it for your own office, change the rules below and the matching defaults in `scripts/standards.cs`.

## Hard limits (always)

- Rename existing elements **in place**. Never swap the type on an element, never change geometry.
- Never change level elevations. Elevations are project-specific and not part of the standard.
- Never purge or delete anything: unused types, other view templates and other filters stay.
- Never invent a new naming pattern. If something has no example in the standard, build its name from
  the existing pattern and list it under **For review**.
- Never save the model unless the user explicitly asks.

## Rules

| Area | Rule | Examples (reference models) |
|---|---|---|
| Level name | `L{NN} - {Storey word}`. Levels are ordered by elevation; ground = the level at elevation 0 = `00`, each level above +1. The storey word comes from that index (0 `Ground`, 1 `First`, 2 `Second`, 3 `Third`, ...), **not** from the existing name (`Level 1` -> `L01 - First`). Roof level = the top level whose name contains `Roof` -> `LRF - Roof` (exception). Separator is space-hyphen-space. | `L00 - Ground`, `L01 - First`, `LRF - Roof` |
| Level elevation | Not standardised. Read only, never change. | (0 / 3600 / 7200 in the reference models, project-specific) |
| Floor plan name | `{Level code} - FP - 1-{scale}`. Level code = part of the level name before ` - ` (`L00`, `LRF`). Scale written `1-100`, not `1:100`; it is the scale of `BMR_Plan_1-100`, i.e. the scale after the template is applied. | `L00 - FP - 1-100`, `LRF - FP - 1-100` |
| Floor plan template | Every floor plan (non-template `ViewType.FloorPlan`) uses view template `BMR_Plan_1-100`. Plan scale is therefore 1:100 and the name ends `1-100`. | all 3 plans in both models |
| Sheet number | `A-{101 + storey index}`: L00 -> `A-101`, L01 -> `A-102`, ...; the roof sheet takes the next number after the top storey. (v1.0 wrote `A-1{NN}`, which reads as `A-100` for L00; the examples were always right.) | `A-101`, `A-102`, `A-103` |
| Sheet name | `{Storey word} Floor Plan` (same storey word as the level). Roof sheet = `Roof Plan` (exception). | `Ground Floor Plan`, `First Floor Plan`, `Roof Plan` |
| Sheet content | One floor plan per sheet; the sheet number matches its plan's level. | `A-101` holds `L00 - FP - 1-100` |
| Wall type name | `BMR_WL_{EXT/INT}_{thickness}_{Material}`. EXT/INT from the type's Function (Exterior / Interior). Thickness = actual type width in whole mm. Material = a material word found in the existing type name (whole word, case-insensitive, from: Brick, Block, Concrete, Stone, Timber, Steel, Glass, Plaster, Gypsum, Stud), otherwise EXT -> `Brick`, INT -> `Block`. Applies to basic wall types used by at least one wall. | `BMR_WL_EXT_230_Brick` (230 mm), `BMR_WL_INT_115_Block` (115 mm), `BMR_WL_INT_150_Block` (150 mm) |
| Door type name | `BMR_DR_{SGL/DBL}_{W}x{H}`, W and H = actual type Width and Height in whole mm. Applies to door types used by at least one door. Keep the existing family. SGL/DBL: see **Double door** exception. | `BMR_DR_SGL_900x2100` (900 x 2100), `BMR_DR_DBL_1800x2100` (1800 x 2100) |
| View template | `BMR_{View kind}_1-{scale}`. Required template: `BMR_Plan_1-100`, Floor Plan, scale 1:100, containing exactly the two filters below. | `BMR_Plan_1-100` |
| Filter name | `BMR_{Category}-{Qualifier}` | `BMR_Walls-External`, `BMR_Walls-Internal` |
| Filter rule | Category Walls only; one rule: Type Name (`BuiltInParameter.SYMBOL_NAME_PARAM`) **contains** `_EXT_` (External) / `_INT_` (Internal). Filters depend on the wall type naming, so every renamed wall type falls under exactly one filter. | as left (checked in both models) |
| Filter graphics | In `BMR_Plan_1-100`: filter visible; override **cut foreground pattern = `<Solid fill>`** and **cut foreground colour**: External = RGB(28,98,194) (blue); Internal = RGB(160,160,160) (grey). No line colour, surface pattern, halftone or transparency overrides. | as left (checked in both models) |
| `BMR_` prefix | Used on types, view templates and filters. Not used on levels, views or sheets. | — |

**Observed in both reference models, not yet an approved rule** (report in verify, don't enforce, ask the BIM
manager): `BMR_Plan_1-100` has Detail level `Coarse` and controls all template parameters (none left uncontrolled).

### Reference sizes and storey words

Only these appear in the reference models. Anything else is built from the pattern and is `For review`
unless the user approved new values in advance:
- wall sizes: EXT 230; INT 115, 150
- door sizes: SGL 900x2100; DBL 1800x2100
- storey words: Ground, First (plus the roof)

## Scripts (reuse them; don't write new code)

All scripts are C# bodies for `send_code_to_revit` (the tool provides `document` and `parameters`; Revit 2024+ API,
`ElementId.Value`). Pass the file content verbatim as `code`, always with `transactionMode: "none"` (the apply step
opens its own transaction; an auto-transaction would nest and fail) and `expectedDocumentPath` = the model path.
The scripts act on the **active** document; check with `get_revit_status` that the model to fix is active.

| Script | Purpose | Parameters |
|---|---|---|
| `scripts/inventory.cs` | Step 1 inventory, read-only, one call. Pipe-delimited sections `LEVEL`, `SHEET`, `PLAN`, `WALLTYPE`, `DOORTYPE`, `FILTER`, `TEMPLATE`, `TFILTER`, `INFO`. | none |
| `scripts/standards.cs` | Steps 2-4: builds every row of the dry-run table from the rules, applies, and verifies. Output: `ROW|Area|Id|Current|Proposed|Rule|Status`, `SUMMARY|Area|ok/total`, `COVERAGE`, `FINGERPRINT`, `TPLINFO`, `MODIFIED`, and in apply mode `APPLIED` or `ERROR`. | `key=value` strings, see below |
| `scripts/reference_extract.cs` | Read-only check of the `BMR_` filters, template and plans in the open reference models (use when a rule is unclear). | `titlePrefix=` (default `BIMEra_Standard`), `bmrPrefix=` (default `BMR`) |

`standards.cs` parameters (defaults = the rules above, so normally only the first four are passed):
- `mode=dryrun` (default, no changes) or `mode=apply`;
- `approveNewSizes=true` / `approveNewStoreys=true`: the user approved sizes / storey words outside the reference lists, so those rows become `Rename` (the Rule column says `(new size, approved)`);
- `solidFill=true` (default) / `false`;
- `txName=Apply BIMEra Standards v1.1` (Undo label);
- rule values, only if the rules change: `template`, `scale`, `extFilter`, `intFilter`, `extToken`, `intToken`, `extColor`, `intColor`, `refWallSizes`, `refDoorSizes`, `refStoreys`, `storeyWords`, `materials`, `extMaterial`, `intMaterial`, `roofCode`, `roofWord`, `roofSheetName`, `sheetSuffix`, `sheetPrefix`, `sheetStart`, `tmpPrefix`.

If you change a rule in this file, change the matching default in `standards.cs` too (or pass it as a parameter).

## Procedure

Use only the agreed Revit instance. Pass the model path as `expectedDocumentPath` on every call that accepts it.
Read with collectors in one code call per step, never element by element. If a Revit request times out, stop and report.

### 1. Inventory (read-only)

Run `scripts/inventory.cs`. It returns levels (name, elevation), floor plans (name, level, scale, template, sheets),
sheets (number, name, placed views), used wall types (name, kind, Function, width, count), used door types
(family, type, W x H, count), all filters (categories, rule) and all view templates with their filter overrides,
plus the solid fill pattern.

### 2. Dry-run report (no changes)

Run `scripts/standards.cs` with `mode=dryrun` (plus any approvals the user already gave). Show the `ROW` lines as one table:

`Area | Element (Id) | Current | Proposed | Rule | Status`

Status is one of:
- `OK`: already compliant.
- `Rename`: rename in place.
- `Create`: create the template or filter.
- `Apply template`: the plan doesn't use `BMR_Plan_1-100` yet.
- `For review`: built from the pattern but there's no example in the standard, or not safe to do automatically.

The script marks these `For review` (and never applies them):
- a size or storey word not in the reference lists (e.g. `BMR_WL_INT_100_Block`, `BMR_DR_SGL_1000x2100`, `L02 - Second`), unless approved by parameter;
- two items that would get the same name (e.g. two used 115 mm INT types). Do not merge them, and do not add suffixes without approval;
- a proposed name already held by an element that keeps its name (e.g. an **unused** type already called `BMR_WL_INT_115_Block`). Unused content stays out of scope, but it can block a rename;
- wall types whose Function is not Exterior/Interior, and curtain/stacked walls. There's no pattern for them, so leave them as they are;
- a door where SGL/DBL is unclear, or a level that can't be mapped to a storey word or the roof (below ground, no level at 0, roof-named level that isn't the top);
- an existing `BMR_Plan_1-100` or `BMR_` filter whose settings differ from the rules. Report the difference; don't overwrite it. Plans then aren't given the template either;
- floor plans without a sheet, or sheets with no or several floor plans. Report them; don't create or delete sheets;
- two floor plans on the same level, which would get the same name.

Also mention (no row): other templates and filters that are kept, e.g. the contractor's own plan template and filters.

Show the report and **wait for the user's go-ahead** before step 3. Decisions the user gave in advance in the same
request (go-ahead, new sizes accepted, solid fill) count as that go-ahead: pass them as parameters, show the table, and continue.

### 3. Apply (one undoable step)

Run `scripts/standards.cs` with `mode=apply` and the **same** parameters as the dry run. It recomputes the rows,
then in one transaction `txName` (one Undo reverts everything) applies only `Rename` / `Create` / `Apply template` rows, in this order:
1. Create missing `BMR_Walls-External` / `BMR_Walls-Internal` (`ParameterFilterElement.Create`, Walls, `ParameterFilterRuleFactory.CreateContainsRule(SYMBOL_NAME_PARAM, token)`).
2. Create `BMR_Plan_1-100` if missing: `CreateViewTemplate()` from an existing floor plan, rename, scale 100, remove every copied filter, add both filters (visible, solid fill + colour), make all template parameters controlled. Then set `ViewTemplateId` on every floor plan.
3. Rename the used wall types and door types.
4. Rename levels, then floor plans, then sheets (number and name).

Renames run in two passes to avoid duplicate-name errors: first a temporary unique value `BMRTMP-<Id>`, then the final value.
(Don't use `~` in temporary names: it is one of the characters Revit doesn't allow in names.)
On any exception the transaction is rolled back and the script returns `ERROR|...|rolled back, nothing changed`.
It changes only `Name` / `SheetNumber` / `ViewTemplateId` and template/filter settings, and never saves.

### 4. Verify

Run `scripts/standards.cs` with `mode=dryrun` and the same parameters again. Report the `SUMMARY` lines as the matches
per Area (e.g. `Level name 3/3`), plus `COVERAGE` (every used wall type under exactly one `BMR_` filter) and `TPLINFO`.
Then list:
- any remaining `For review` rows;
- unchanged elevations, wall/door counts and type assignments: the `FINGERPRINT` hash (level elevations, every wall's and
  door's type id, wall location lines, door points and hosts) must equal the one from step 2;
- that the model is modified but not saved (`MODIFIED|True`), and that other templates/filters are still there.

## Exceptions

- **Roof:** the level is `LRF - Roof` (not `L{NN}`) and its sheet is `Roof Plan` (not "Roof Floor Plan"). This is intentional.
- **Double door:** `BMR_DR_DBL_1800x2100` uses the `M_Single-Flush` family. This is BIMEra's current double-door family, so keep it and name it by the pattern. Decide SGL/DBL in this order: family name contains Double/DBL -> DBL; type name contains Double/DBL -> DBL (in a single family only for a reference DBL size, else `For review`); type name contains Single/SGL -> SGL; single family with a neutral type name -> SGL, unless its size is a reference DBL size (then `For review`); anything else `For review`.
- **`Interior` filter:** ignore it. Don't rename, use or delete it.
- **Unused content:** out of scope. Unused types, templates and filters aren't renamed, reported as errors or purged (but see name clashes above).
- **Other templates and filters:** keep them. Only add or fix the `BMR_` ones. Plans move to `BMR_Plan_1-100`, so the old template may end up unused; leave it.

## Version

1.1

## Change log

| Version | Date | Change |
|---|---|---|
| 1.0 | 2026-11-10 | First version. Rules taken from BIMEra_Standard_Office_A/B (no disagreements between them), plus the BIM manager's corrections: roof exception confirmed; double door kept in the single-flush family; no purging; elevations not standardised; material defaults (EXT Brick, INT Block); new sizes built from the pattern and listed for review; rename in place only; `Interior` filter ignored; create/apply `BMR_Plan_1-100` and the `BMR_` filters if missing; sheet name `<Level name> Floor Plan`. |
| 1.1 | 2026-11-10 | Added reusable scripts `scripts/inventory.cs`, `scripts/standards.cs` (dry run / apply in one transaction / verify, rules as parameters) and `scripts/reference_extract.cs`, and pointed the procedure at them. Fixed: sheet number formula (`A-{101 + storey index}`, v1.0 `A-1{NN}` contradicted its examples); sheet name wording (`{Storey word} Floor Plan`); fill pattern (both reference models use `<Solid fill>` as cut foreground pattern, so it is now part of the rule instead of a review item); temporary rename prefix (`BMRTMP-<Id>`, not `~tmp_`). Clarified: storey word from elevation index, ground = level at 0; filter rule parameter `SYMBOL_NAME_PARAM`; material word list; SGL/DBL decision order; how to build the template; approvals given in advance; name clashes with unused elements; fingerprint check for unchanged elevations/assignments; `transactionMode: "none"`. Noted (not enforced): template Detail level Coarse and all parameters controlled in both references. |
