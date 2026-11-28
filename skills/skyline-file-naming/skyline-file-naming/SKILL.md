---
name: skyline-file-naming
description: Checks Skyline Tower (SKT) project file names against the BIMEra ISO 19650 naming convention. Use when someone asks to check, validate, fix or explain file names, drawing numbers or model names on the Skyline Tower project.
---

# Skyline Tower file naming check

## The convention
A file name has exactly 7 fields joined by hyphens, then the file extension:

`PROJECT-ORIGINATOR-VOLUME-LEVEL-TYPE-ROLE-NUMBER.ext`

| Field | Allowed values |
|---|---|
| PROJECT | `SKT` only |
| ORIGINATOR | `BMR` (BIMEra, architect), `SPC` (SPC Consultants, structure), `HVC` (HVC Engineers, MEP) |
| VOLUME | `ZZ` (all), `T1`, `T2` (towers), `PD` (podium) |
| LEVEL | `B2`, `B1`, `GF`, `01` to `30` (two digits), `RF`, `ZZ` |
| TYPE | `M3` model, `DR` drawing, `SH` schedule, `RP` report, `SP` specification |
| ROLE | `A` architect, `S` structure, `M` mechanical, `E` electrical, `P` plumbing, `Z` general |
| NUMBER | exactly 4 digits, `0001` to `9999` |

## Project rules that ISO 19650 does not cover
1. Everything is UPPERCASE. Hyphens only: no underscores, spaces or dots inside the name.
2. Revision and status are NOT part of the file name (they live in metadata).
3. Each originator may only use its own roles: `BMR` → `A` or `Z`; `SPC` → `S`; `HVC` → `M`, `E` or `P`.
4. Extension must match the type: `M3` → `.rvt` or `.ifc`; `DR` → `.pdf`; `SH` → `.xlsx`; `RP` and `SP` → `.docx` or `.pdf`.

## How to check
1. Split each name into the name and the extension.
2. Check the field count first. If it is not 7, report that and stop for that name.
3. Check every field against the table, then rules 1–4.
4. Report every problem you find for that name, not just the first one.

## Output
One line per file: `<n> | VALID` or `<n> | INVALID | <reason>`.
Do not suggest a corrected name unless asked.
