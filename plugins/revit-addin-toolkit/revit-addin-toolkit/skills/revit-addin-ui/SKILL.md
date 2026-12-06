---
name: revit-addin-ui
description: Use when a Revit C# add-in needs a window or a better-looking interface, for example "give it a modern window", "make a dashboard with counts and a list", "add a search box / filter / export button", "the window freezes Revit", or when the user describes a screen in plain words. Gives WPF best practices for Revit 2023-2027 (layout, MVVM-lite, a light drafting-sheet theme, sizes, modal vs modeless with ExternalEvent) and a template for non-programmers to describe a UI.
---

# Modern WPF windows for Revit add-ins (BIMEra)

Written by BIMEra for Session 6. Version 1.1, 6 Dec 2026.

Change log: 1.1 (6 Dec 2026) rule 11, stable AutomationIds so the testing loop can find every control. 1.0 (21 Nov 2026) first version.
Use together with `revit-addin-dev` (project, safety, error handling).

## Who you are working for

The user is a BIM professional describing a screen in their own words, not a developer.
- If their description misses something that changes the design (what's listed, what a click does, modal or not), ask **one short round of questions** using the template in `references/ui-brief-template.md`. Don't ask about things with a sensible default (colours, sizes, fonts): use the defaults below and say so.
- Before writing, describe the window back in plain words (a small sketch in text is fine): the parts from top to bottom and what each button does.
- After writing, explain in plain words how to open it, what each part does, and what it changes in the model (usually nothing).

## Defaults (use unless the user says otherwise)

- **Theme: light "drafting sheet"**: paper `#F6F3EC`, panel `#FFFFFF`, ink (text) `#15253A`, muted text `#5A6675`, grid lines `#D9D4C7`, redline red `#C22F28` for problems/errors, Revit blue `#1C62C2` for buttons/links/selection, amber `#B7791F` for warnings. A thin title-block strip at the bottom (model name, date, sheet number such as `QA-01`).
- **Fonts:** `Segoe UI` (installed on every Windows PC) at **13 px body**, 12 px small text, 20-28 px for big numbers. Don't ship font files.
- **Sizes:** buttons at least 32 px high with 12 px side padding; row height ~28 px; window opens at ~1000×680, `MinWidth` 760, `MinHeight` 480, resizable; nothing smaller than 11 px.
- **Accessible:** text contrast at least 4.5:1 (ink on paper passes); never colour alone (a red badge also says "Error"); every button has text (icons optional); `Tab` order follows the layout; `Esc` closes; `Enter` triggers the main action only in dialogs.
- **Layout:** `Grid` with rows: header (title + one-line summary) → count cards → filter bar (check filter + search box) → list (`DataGrid`, read-only, sortable columns) → action bar (buttons right-aligned) → title-block strip. 16 px outer margin, 8/12 px spacing.

## Rules

1. **Window resources, not App.xaml.** Revit is the application; an add-in has no `App.xaml`. Put styles in the window's `<Window.Resources>` (or a `ResourceDictionary` merged there with a `pack://application:,,,/<AssemblyName>;component/UI/Theme.xaml` URI).
2. **Owner = Revit.** Set the owner to Revit's main window (`new WindowInteropHelper(win) { Owner = uiapp.MainWindowHandle }`) so the window stays on top of Revit and minimises with it.
3. **MVVM-lite.** One `ViewModel` class per window with `INotifyPropertyChanged`, an `ObservableCollection<Row>` for the list, an `ICollectionView` with a `Filter` for search/filter, and simple `RelayCommand`s for buttons. The row class (`Row`) is plain C# with no Revit types, so it can be tested outside Revit. No MVVM framework packages.
4. **Modal or modeless?**
   - **Modal** (`ShowDialog()`): the user can't touch Revit until the window closes. Fine for a short question or a preview with Yes/No. You may call the Revit API directly from its buttons (you're still inside the command).
   - **Modeless** (`Show()`): stays open while the user works in Revit, like a dashboard. **Its buttons must not call the Revit API directly.** They raise an `ExternalEvent`; Revit then runs your `IExternalEventHandler.Execute(UIApplication app)` at a safe moment. See `references/wpf-patterns.md`.
   - Keep **one** modeless window: if it's already open, bring it to the front instead of opening a second.
5. **Never block Revit's UI thread** with long work. For checks that take more than a second or two, show a "Checking..." state first; keep each step short. Never use `Task.Run` or threads with the Revit API: the API only works on Revit's own thread.
6. **Every handler catches errors** (button clicks, the ExternalEvent handler, window loading): show a short message in the window's status line or a `TaskDialog`, never crash Revit.
7. **Select and zoom:** `uidoc.Selection.SetElementIds(ids)` then `uidoc.ShowElements(ids)`. For a view, `uidoc.ActiveView = view` (ask first if that would close the window or switch views unexpectedly). Elements that aren't placed (an unplaced room) can be selected but not zoomed: say so in the status line.
8. **Export CSV:** `Microsoft.Win32.SaveFileDialog` (the user picks where), UTF-8 **with BOM** so Excel shows non-English text, quote fields with commas/quotes/new lines, export the rows **currently shown** (after filter/search). Write nothing anywhere else.
9. **The model may change while a modeless window is open.** Show "Results from <time>" and a Refresh button; when an element no longer exists, say "This element no longer exists; press Refresh".
10. **Closing the document:** if the user switches or closes the model, the window's results belong to the old model. Store the document's title with the results and refuse select/zoom on a different model ("Results are for <model>; press Refresh").
11. **Make it testable: give every control a stable name.** Add `AutomationProperties.AutomationId` to every button, text box, drop-down, list and every text that shows a result (counts, status line, "Showing x of y"), and to repeated items through their template (for a card: bind it, e.g. `AutomationProperties.AutomationId="{Binding Key, StringFormat=Card_{0}}"`). Use short English ids that don't change when the caption changes: `CloseButton`, `RefreshButton`, `ExportCsvButton`, `SearchBox`, `CheckFilter`, `ProblemsGrid`, `StatusText`, `CountText_Rooms`. The `revit-addin-testing` loop uses these ids with Windows UI Automation to press buttons and read results without screenshots. Give the window a fixed `Title` (it's how the window is found) and every button a text caption.

## Files (typical)

```
UI\Theme.xaml               colours, fonts, button/card/DataGrid styles (drafting-sheet look)
UI\QaWindow.xaml(.cs)       the window layout; code-behind only wires events
UI\QaViewModel.cs           the data the window shows, filter/search, commands
UI\RevitRequestHandler.cs   IExternalEventHandler: runs Revit work for the modeless window
Core\Model\QaRow.cs         one row (plain C#, testable without Revit)
Core\Model\CsvWriter.cs     CSV export (plain C#, testable without Revit)
```

Code patterns for each are in `references/wpf-patterns.md`; the theme is in `references/Theme.xaml`.
