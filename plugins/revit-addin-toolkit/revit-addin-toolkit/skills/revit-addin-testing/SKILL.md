---
name: revit-addin-testing
description: Use when testing a Revit C# add-in or reporting what was tested, for example "test it", "does it work?", "is it ready to share?", "write a test report", "how do I check this myself?", or after building or changing an add-in. Gives layered testing (build per Revit year, logic tests outside Revit, read-only model checks through an MCP, the user's in-Revit smoke test), the honest limits of AI testing, a test-report template and how to read one.
---

# Testing Revit add-ins, honestly (BIMEra)

Written by BIMEra for Session 6. Version 1.0, 21 Nov 2026.

## The one rule

**An AI's test is not a user's click.** Building the DLL proves the code compiles; it doesn't prove the button appears, the window opens or the numbers are right. Never write "works", "tested" or "ready" without saying **which layer** was tested, **on which Revit year**, and **what wasn't**.

## The layers (do them in this order; say which ones you did)

| # | Layer | Who / how | Proves | Doesn't prove |
|---|---|---|---|---|
| 1 | **Build** each target year: `dotnet build ... -c Release -p:RevitVersion=<year>` | Claude | The code compiles against that year's API | That it loads or runs |
| 2 | **Logic tests outside Revit**: the plain C# parts (rows, filters, search, CSV, rule checks) in `tests\` | Claude: `dotnet run --project tests\<Name>.Tests` | Those parts give the right answers on sample data | Anything that touches the Revit API |
| 3 | **Read the model through an MCP** (read-only): count what the add-in should find, e.g. with pyRevit's `run_query` or the BIMEra MCP's read tools | Claude, if an MCP is connected and the user agrees | The expected numbers for this model ("there should be 3 room problems") | That the add-in finds them |
| 4 | **Load + click in Revit**: deploy, start Revit, the user follows the smoke-test checklist | The **user** (or Claude with computer use, only if the user allows it) | It loads, the button works, the numbers match layer 3 | Other Revit years, other models |
| 5 | **Install test** (for an MSI): install, load, uninstall, check it's gone | The user | The installer works on this PC | Other PCs, SmartScreen behaviour on a download |

Layer 4 is required before anyone shares the add-in. Claude can't click inside Revit unless the user grants computer use; even then, say "clicked by Claude with computer use", not "user-tested".

## Logic tests without packages

Keep the logic that doesn't need Revit in `Core\Model\` and test it from a tiny console project that **links** those files (no test framework to install):

```xml
<!-- tests\BIMEra.MyTool.Tests\BIMEra.MyTool.Tests.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="..\..\src\BIMEra.MyTool\Core\Model\*.cs" Link="Linked\%(Filename)%(Extension)" />
  </ItemGroup>
</Project>
```

`Program.cs` runs each test, prints `PASS`/`FAIL` with a plain sentence ("Search 'archive' finds room 107"), and returns exit code 1 if any fail. Use `net10.0` (or `net8.0`) whichever SDK the PC has; the linked files must not use any Revit type.

## Smoke-test checklist (layer 4) — give this to the user, filled in for their add-in

```
Before: Revit closed. Deployed with scripts\deploy.ps1 (or installed the MSI). A COPY of a test model.
[ ] 1. Start Revit <year>. If asked "Unsigned add-in", choose Always Load.
[ ] 2. The tab "<tab>" is there with the button "<button>".
[ ] 3. Open the test model copy. Click the button.
[ ] 4. It shows <what it should show>. Numbers: <expected from layer 3>.
[ ] 5. Try each action: <list: filter, search, double-click, export...>.
[ ] 6. The model is unchanged: no "*" (modified) in the title / Undo list is empty (for a read-only tool).
[ ] 7. Close the window and Revit without saving.
Write down anything different, with a screenshot.
```

## Test report

Write `docs\TEST-REPORT.md` from `references/test-report-template.md` after every testing round. Keep old rounds (newest first). When the user asks "what does this report mean?", explain it with `references/reading-a-test-report.md`.

## Honesty checklist before you say anything is done

- Did it **build** for every year you claim? List the years.
- Were the logic tests run? How many passed?
- Did anyone **click** it in Revit? Who (user / Claude with computer use)? Which Revit year and build (e.g. 2027.3)?
- Which features were not exercised (e.g. "Export CSV not clicked")?
- On which model? (A planted test model finds planted problems; a real project may have cases you haven't seen.)
- Anything that failed and was fixed: say so, with the fix.
