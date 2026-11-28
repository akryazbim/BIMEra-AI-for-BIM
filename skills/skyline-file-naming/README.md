# skyline-file-naming

A **small first skill** to learn from: it checks file names for a fictional project, Skyline Tower (`SKT`), against an ISO 19650-style naming convention, for example:

`SKT-BMR-T1-01-DR-A-0001.pdf`

## What it does

- Splits each name into 7 fields (project, originator, volume, level, type, role, number) and checks each one.
- Applies the project rules ISO 19650 leaves open: uppercase, hyphens only, each originator only uses its own roles, the extension must match the type.
- Answers one line per file: `VALID`, or `INVALID` with every reason.
- Includes `scripts/check_names.py`, a checker that always gives the same answer (useful when the list is long).

No Revit needed.

## Install

- **Claude app:** turn on code execution (Settings › Capabilities), then **Plugins › Skills › + › Upload a skill** and pick [`skyline-file-naming.zip`](skyline-file-naming.zip).
- **Claude Code:** copy the [`skyline-file-naming`](skyline-file-naming/) folder into `.claude\skills\`.

## First prompt to try

> Check these Skyline Tower file names:
> SKT-BMR-T1-01-DR-A-0001.pdf
> skt-bmr-t1-01-dr-a-0002.pdf
> SKT-SPC-PD-GF-M3-A-0003.rvt
> SKT-HVC-ZZ-RF-SH-M-12.xlsx

## Make your own

Copy the folder, rename it (the folder name and the `name:` line in `SKILL.md`), and replace the tables with your project's codes. A clear name and a description that says *when* to use the skill help the AI pick it.
