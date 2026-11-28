# dynamo-python-revit (v2.0)

Help with **Dynamo for Revit**: which nodes to use, or Python code for a Python Script node, written for people who don't read code.

## What it does

- If you don't say whether you want **nodes or Python**, it asks first (with a one-line hint). Ask for Python and you get Python directly.
- Code comes with plain-English comments, the **IN/OUT wiring**, which **Python engine** to pick in the node, and a **preview switch** (Apply = False shows what would change; Apply = True changes it in one undo step).
- Paste a **yellow-node error** and it explains the cause in one sentence and gives the whole fixed script.
- One script works across Revit years thanks to small compatibility helpers; it asks your Revit year only when the answer depends on it.

## Revit versions

Revit **2023, 2024, 2025, 2026 and 2027**:
- 2023–2026: Dynamo 2.13–3.x, **CPython3** engine
- 2027: Dynamo 4.x, **PythonNet3** engine

## Install

- **Claude app:** turn on code execution (Settings › Capabilities), then **Plugins › Skills › + › Upload a skill** and pick [`dynamo-python-revit.zip`](dynamo-python-revit.zip).
- **Claude Code:** copy the [`dynamo-python-revit`](dynamo-python-revit/) folder into `.claude\skills\` (in your project, or in `%USERPROFILE%\.claude\skills\` for all projects).

## First prompt to try

> I'm on Revit 2025. Write Python for a Dynamo Python Script node that lists all rooms smaller than 10 m² or bigger than 40 m², with their level and number.

Then try pasting an error from a node that turned yellow, with your Revit year.

## What's inside

| File | What it holds |
|---|---|
| `SKILL.md` | The rules the AI follows |
| `references/versions.md` | What differs per Revit year (Dynamo, engine, API) |
| `references/boilerplate.md` | The script header, compatibility helpers and starting templates |
| `references/patterns.md` | Snippets: collectors, parameters, units, rooms, doors, sheets, filters |
| `references/errors.md` | Common error messages, their cause and the fix |
| `references/node-vs-python.md` | When built-in nodes beat Python |

See the [Dynamo samples](../../samples/dynamo/) for seven finished graphs.

**Safety:** test on a copy of the model, run with Apply = False first, and check that one Ctrl+Z undoes the run.
