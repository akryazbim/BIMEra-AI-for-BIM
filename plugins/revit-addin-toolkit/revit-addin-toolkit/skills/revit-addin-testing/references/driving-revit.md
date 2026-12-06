# Driving Revit in the test-and-fix loop

Three ways to drive Revit. Use what is available, and say in the report which one did each step.

| Job | Revit MCP | UI Automation (`scripts/revit-ui.ps1`) | Computer use |
|---|---|---|---|
| Start Revit | ✅ `start_revit` (new instance, choose the year) | – | ❌ don't use "open application" for Revit: it can start a **second** Revit |
| See a dialog during start-up | ✅ status `waiting_for_dialog` names it | ✅ `-Action dialog` lists title, text, buttons | ✅ screenshot |
| Answer the unsigned add-in prompt | ❌ (it tells you to ask the user) | ✅ `-Action dialog -Title "Unsigned" -Answer "Always Load"` | ✅ click |
| Open the model copy | ✅ `open_revit_model` (same-year file) | – | possible (File › Open), slow |
| Expected results, model unchanged | ✅ read-only query | – | – |
| Press the add-in's ribbon button | ❌ usually not (see below) | ✅ `-Action ribbon` | ✅ click the tab, then the button |
| Read the window: numbers, rows, messages | – | ✅ `-Action read` / `grid` (exact text) | ✅ screenshot (what it **looks** like) |
| Press buttons, type in boxes, pick in drop-downs, select a list row | – | ✅ `-Action click` / `set` / `choose` / `select` | ✅ click / type |
| Double-click a row, keyboard keys (Esc) | – | ❌ | ✅ |
| Windows' Save/Open file dialog | – | ❌ not reliable | ✅ type the full path, check it, Save |
| Layout, colours, text cut off, fits the screen | – | ❌ | ✅ only a picture shows this |
| Close the window / Revit | ❌ (closing is refused) | ✅ `-Action closewindow` / `closerevit` | ✅ |

## Revit MCP

MCPs differ: list the tools you actually have before planning. Typical calls (names from the BIMEra Revit MCP; pyRevit's MCP has `run_query` for read-only Python instead):

- `list_revit_instances` first; `start_revit {newInstance: true, version: 2027}`; then `get_revit_status {instanceId}` until `ready`. `waiting_for_dialog` + `dialogs: ["Security - Unsigned Add-In"]` means Revit is waiting for an answer.
- `open_revit_model {instanceId, path}`: only for a file already saved in this Revit year. Opening an older file makes Revit upgrade it, which can trigger prompts or crash some MCPs: ask the user to open or upgrade older files by hand.
- Expected results: `send_code_to_revit {mode: "query", expectedDocumentPath, code}`. Query mode undoes any change and fails if the code changed the model, so it is safe. Example for a QA tool:

```csharp
var onSheet = new HashSet<ElementId>(new FilteredElementCollector(document).OfClass(typeof(Viewport)).Cast<Viewport>().Select(v => v.ViewId));
var notOnSheets = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>()
  .Where(v => !v.IsTemplate && v.CanBePrinted && !(v is ViewSheet) && !onSheet.Contains(v.Id)).Select(v => v.Name).ToList();
return "IsModified=" + document.IsModified + " | warnings=" + document.GetWarnings().Count + " | views not on sheets=" + notOnSheets.Count + ": " + string.Join("; ", notOnSheets);
```

  Write the expected-results query **independently** of the add-in's code (don't copy its logic), or it will repeat the add-in's bugs.
- Running code needs the MCP's AI access set to allow code (BIMEra: "Edit + code"). If it's set lower, ask the user.
- **Pressing the add-in's button through the MCP:** the BIMEra MCP's `post_revit_command` accepts only Revit's built-in commands, and its code runner refuses posting commands. Use UI Automation or computer use for the button.

## UI Automation: `scripts/revit-ui.ps1`

Run with Windows PowerShell (`powershell -ExecutionPolicy Bypass -File <skill folder>\scripts\revit-ui.ps1 -Action ...`). Add `-RevitPid <id>` when more than one Revit is running.

```powershell
# What's open?
revit-ui.ps1 -Action windows
revit-ui.ps1 -Action dialog
# Answer the unsigned prompt for THIS add-in (only with the user's OK; read the dialog's text first: it names the add-in)
revit-ui.ps1 -Action dialog -Title "Unsigned Add-In" -Answer "Always Load"
# Press the add-in's button: tab and panel names, and the button's INTERNAL name (first argument of PushButtonData in App.cs)
revit-ui.ps1 -Action ribbon -Tab "BIMEra QA" -Panel "Model QA" -Button "BIMEraRunModelQA"
# Look inside the add-in's window (title from the XAML Title=)
revit-ui.ps1 -Action tree -Window "BIMEra Model QA" -Depth 6
revit-ui.ps1 -Action read -Window "BIMEra Model QA"
revit-ui.ps1 -Action grid -Window "BIMEra Model QA" -Id "ProblemsGrid"
revit-ui.ps1 -Action set -Window "BIMEra Model QA" -Id "SearchBox" -Text "Terrace"
revit-ui.ps1 -Action choose -Window "BIMEra Model QA" -Name "Check" -Text "Warnings"
revit-ui.ps1 -Action select -Window "BIMEra Model QA" -Text "KRC_site"      # then press "Select & zoom"
revit-ui.ps1 -Action click -Window "BIMEra Model QA" -Name "Select & zoom"
revit-ui.ps1 -Action click -Window "BIMEra Model QA" -Name "Refresh"
revit-ui.ps1 -Action covered -Window "BIMEra Model QA" -Name "Close"   # before a computer-use mouse click
revit-ui.ps1 -Action move -Window "BIMEra Model QA" -X 0 -Y 40
revit-ui.ps1 -Action closewindow -Window "BIMEra Model QA"
revit-ui.ps1 -Action closerevit
```

What to know:
- **The ribbon button's id** is `CustomCtrl_%CustomCtrl_%<tab>%<panel>%<button internal name>`; the tab header's id is the tab name. Revit's **Home screen has no ribbon**: open a model first. The button's label may contain a line break; the id doesn't.
- **The add-in's window** appears inside Revit's main window in the UI Automation tree (because Revit owns it), not as a separate window. The helper looks in both places.
- **Stable names:** controls with `AutomationProperties.AutomationId` (the `revit-addin-ui` skill adds them) are found reliably. Without one, `-Name` uses the visible text; a button's name is its caption, a card's name its first text.
- **The unsigned prompt** appears when Revit meets a DLL it hasn't been told to trust, which includes a **rebuilt** DLL; the same DLL loads again without asking. So expect it after each fix, and none when nothing changed.
- **Revit's own dialogs** (TaskDialogs such as the unsigned prompt) show their buttons to UI Automation but can't be pressed through it; the helper presses them with the Windows TaskDialog message instead. Ordinary buttons are pressed with UI Automation's Invoke.
- **Ids in the examples** (`ProblemsGrid`, `SearchBox`) are what the `revit-addin-ui` skill names things. An older window may have none: use `-Action tree` and then `-Name` (a button's caption, a card's title); `-Action grid` / `select` find the first list without an id.
- **Double-click and keyboard keys** (Esc, Enter) can't be sent with UI Automation. Test the same action through its button (select the row, then "Select & zoom"), and use computer use or the user for the double-click itself.
- **Windows' Save/Open file dialog** isn't reliably fillable through UI Automation (its file-name box shows no patterns) and it opens in the last folder used. Use computer use (type the full path, check it, then Save) or leave it to the user. If a test file lands in the wrong place, say so and ask before deleting it.
- **Long lists:** a DataGrid may only expose the rows on screen. Use the count text ("Showing 12 of 12") and search/filter to reach a row.
- **What UI Automation can't judge:** whether it looks right. Use computer use for that, or ask the user for a screenshot.
- It needs an **unlocked desktop**. It never saves, deletes or force-closes.
- Some actions start Revit work asynchronously (a modeless window's Refresh, Select & zoom): wait a second, then read again.

## Computer use

- Bring the add-in's window to the front with `revit-ui.ps1 -Action front -Window "<title>"` (not by "opening" the app). Clicks are refused while the taskbar or desktop is in front.
- **Before every mouse click, check nothing covers the target:** `revit-ui.ps1 -Action covered -Window "<title>" -Name "<button>"`. The Claude desktop app keeps its own panel **on top of other windows** while it uses your computer, and the screenshots don't show it: a click under it goes into the Claude app (even into its message box), not into Revit, and the button seems "not to work". If it's covered, move the add-in's window (`-Action move -Window "<title>" -X <px> -Y <px>`), take a new screenshot and click again. Never report a button as broken after a mouse click without this check; confirm with `-Action click` (UI Automation) as well.
- Take a screenshot before every click: coordinates come from the latest screenshot. Zoom in to read small text.
- Use it for what only a picture shows: the window fits the screen, nothing is cut off, colours mean what they should (red = problem), the window stays on top of Revit, the zoom really moved the view.
- It can't act while the screen is locked, and the user's own mouse use interferes: tell the user before you start.
- Keep screenshots as evidence (save to disk) and name them in the report: `docs\test-evidence\round-2-close-button.png`.

## If nothing can press buttons in Revit

Build and deploy, then hand the user the smoke-test checklist (SKILL.md, mode 2), filled in for this round's test cases. Ask for what they saw and a screenshot of anything wrong, then continue the loop from the report step.
