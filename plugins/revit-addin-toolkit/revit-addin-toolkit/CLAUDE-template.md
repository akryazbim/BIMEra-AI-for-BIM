# <Add-in name>: project memory for Claude

<!-- TEMPLATE from the BIMEra revit-addin-toolkit. Claude fills in the <...> parts on day 1
     and keeps "Current status" and "Decisions" up to date at the end of every working session.
     Claude reads this file automatically every time you open this folder in Claude Code. -->

## Goal
<One or two sentences in plain words: what the add-in does and who uses it.>

## About me (the user)
- I'm a BIM professional, **not a programmer**. I don't read C#.
- Explain everything in plain words. No jargon without a one-line explanation.

## Target Revit years
- Main year (build, load and click-test here): **Revit <2027>**
- Also build for: <2023 / 2024 / 2025 / 2026, or "none yet">
- Revit years installed on this PC: <...>

## Rules (always)
1. Use the project skills in `.claude/skills/`: `revit-addin-dev` (code, safety, versions), `revit-addin-ui` (windows), `revit-addin-testing` (tests and the test report), `revit-addin-packaging` (MSI).
2. **Read-only unless I ask for changes.** If a tool changes the model: preview the list, ask me Yes/No, make all changes in one undo step.
3. No network, no external programs, no files outside the folder I pick or `<agreed folder>`, no deleting without a preview and my OK, no secrets in code.
4. Never touch other add-ins in Revit's Addins folder. Only deploy/remove our own files.
5. Work on **copies** of models. Never save my real models.
6. Revit must be closed before deploying or installing. Tell me when to close and restart it.
7. Never say "it works" unless it was clicked in Revit. Say what was built, what was tested, by whom, on which Revit year, and what wasn't.

## What Claude must explain to me (every time)
- Before building: the plan in plain words (tab / panel / button names, what it reads, what it changes).
- After building: each new or changed file and what it's for (one sentence each).
- What the add-in **changes in a model** (or "nothing"), **how to undo** it, and **what it can't do**.
- Exactly how to load it and what I should click to check it.

## How to build and test
- Build (one year): `dotnet build src\<Name>\<Name>.csproj -c Release -p:RevitVersion=<year>`
- Logic tests (no Revit): `dotnet run --project tests\<Name>.Tests`
- Deploy for testing (Revit closed): `powershell -ExecutionPolicy Bypass -File scripts\deploy.ps1 -RevitVersion <year>`
- Remove the test copy: `powershell -ExecutionPolicy Bypass -File scripts\remove.ps1 -RevitVersion <year>`
- MSI: `dotnet build installer\<Name>.Installer.wixproj -c Release`
- Test model (a copy): `<path>`
- Test report: `docs\TEST-REPORT.md`

## Current status
<!-- Claude updates this at the end of each session: what works, what's next, what's broken. -->
- <date>: <...>

## Decisions log
<!-- One line per decision: date, decision, why. Claude adds to it; I can correct it. -->
| Date | Decision | Why |
|---|---|---|
| <date> | <e.g. Read-only tool; no model changes> | <...> |

## Fixed facts (don't change without asking me)
- Add-in name / tab / panel / button: <...>
- AddInId (in the .addin file): <GUID>
- MSI UpgradeCode: <GUID, never change it>
- Version: <1.0.0>
