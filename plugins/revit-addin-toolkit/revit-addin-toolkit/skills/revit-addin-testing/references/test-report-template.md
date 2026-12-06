# Test report: <add-in name> <version>

Newest round first. Keep old rounds below.

## Round <N>: <date, time>

**Revit:** <year and build, e.g. 2027.3>  **Model:** <file name> (a copy, not saved)
**Driven by:** <Revit MCP: start, open, expected results / UI Automation: ribbon button, window / Windows messages: Revit dialogs / computer use: screenshots, clicks / the user: clicks>
**Time:** <minutes for this round>

### Summary (read this first)

| Question | Answer |
|---|---|
| Does it build? | <years that built> / <years that failed> |
| Did it load in Revit? | <yes, tab and button appeared / no: why> |
| Test cases | <passed> passed, <failed> failed, <not run> not run |
| Does it change the model? | <no: IsModified stayed false / yes: one Undo step "..."> |
| Ready to share? | <no: failures below / yes for Revit <year>, after a person clicks it once> |

### Results by layer

| # | Layer | Result | Evidence |
|---|---|---|---|
| 1 | Build per year | <2027 ✅ 2025 ✅ ...> | "0 errors" |
| 2 | Logic tests outside Revit | <passed>/<total> passed | `dotnet run --project tests\...` |
| 3 | Expected results from the model (read-only) | <e.g. rooms 3, views 5, warnings 7, CAD 1> | MCP query + result |
| 4 | Load + run + click in Revit <year> | <passed>/<total> cases | table below |

### Test cases

| # | Case | Expected | Seen | ✅/❌ | How tested | Evidence |
|---|---|---|---|---|---|---|
| 1 | Tab and button appear | "<tab>" › "<button>" | | | UI Automation | button id found |
| 2 | <a count / a check> | <from layer 3> | | | UI Automation read | "<text read>" |
| 3 | <a button> | <what should happen> | | | UI Automation click | <window state after> |
| 4 | Window fits a 1366×768 screen, nothing cut off | | | | computer use | `docs\test-evidence\<file>.png` |
| 5 | Model unchanged | IsModified false | | | MCP query | result |

### Failures and proposed fixes (waiting for the user's OK)

| # | What's wrong (plain words) | Likely cause | Proposed fix (file, change) | Risk |
|---|---|---|---|---|
| | | | | |

### Problems with the test itself (not the add-in)

- <e.g. the Export test saved the file in the wrong folder because the script typed into the wrong box; file moved/deleted with the user's OK>

### Not tested in this round (and why)

- <e.g. Export CSV: it opens a save dialog; not tried>
- <e.g. Revit 2025: built only>

### Fixed since the last round

| Problem | Fix | Re-tested? |
|---|---|---|

## What you should check yourself

- <the 3-5 things only a person can judge: are the numbers right for YOUR model, does it feel right to use, does the window fit your screen...>
