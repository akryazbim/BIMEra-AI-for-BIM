using System;
using System.Collections.Generic;
using System.Linq;
using BIMEra.ModelQA.Core.Model;

// Each test prints PASS/FAIL with a plain sentence. Exit code 1 if any test fails.
internal static class Program
{
    private static int _pass, _fail;

    private static void Check(string sentence, bool ok, string detail = null)
    {
        if (ok) _pass++; else _fail++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + sentence + (ok || detail == null ? "" : "   -> " + detail));
    }

    private static int Main()
    {
        var results = DemoData.Results();
        var rows = QaRules.AllRows(results);

        // ---------- Counts per check (what the cards show) ----------
        Check("Cards: Rooms = 3", results.Section(Checks.Rooms).Count == 3, results.Section(Checks.Rooms).Count.ToString());
        Check("Cards: Views not on sheets = 5", results.Section(Checks.Views).Count == 5);
        Check("Cards: Warnings = 7", results.Section(Checks.Warnings).Count == 7);
        Check("Cards: Imported CAD = 1 (the linked one is not counted)", results.Section(Checks.Cad).Count == 1);
        Check("Summary: '16 problems found'", QaRules.Summary(results) == "16 problems found", QaRules.Summary(results));

        // ---------- Rooms ----------
        Check("Rooms: 107 Archive is 'Room not placed' (Warning) and can't be zoomed",
            rows.Any(r => r.ElementText.StartsWith("107") && r.Problem == "Room not placed" && r.Severity == Severity.Warning && !r.CanZoom));
        Check("Rooms: 108 Terrace is 'Room not enclosed' (Error)",
            rows.Any(r => r.ElementText.StartsWith("108") && r.Problem == "Room not enclosed" && r.Severity == Severity.Error));
        Check("Rooms: 204 is 'Room has no name' and shows '(no name)'",
            rows.Any(r => r.ElementText == "204 (no name)" && r.Problem == "Room has no name"));
        var both = QaRules.CheckRooms(new[] { new RoomInfo { Id = 9, Number = "999", Name = " ", IsPlaced = false } });
        Check("Rooms: a room with two problems gives two rows", both.Count == 2);
        Check("Rooms: the details say the level", rows.First(r => r.ElementText.StartsWith("107")).Details.Contains("Ground Floor"));

        // ---------- Views ----------
        var views = rows.Where(r => r.Check == Checks.Views).ToList();
        Check("Views: rows open the view (target = View)", views.All(r => r.Target == RowTarget.View));
        Check("Views: sheets, schedules, browsers and templates are not listed",
            !views.Any(r => r.ElementText.Contains("GROUND FLOOR") || r.ElementText.Contains("Revision") || r.ElementText.Contains("Browser") || r.ElementText.Contains("template")));
        Check("Views: the 3D view says '3D view' in the details", views.Any(r => r.ElementText == "3D - Duct Clashes" && r.Details.StartsWith("3D view")));

        // ---------- Warnings ----------
        var warns = rows.Where(r => r.Check == Checks.Warnings).ToList();
        Check("Warnings: the 5 flow warnings share one Problem text without the system name",
            warns.Count(r => r.Problem.StartsWith("It is not possible to calculate the flow")) == 5);
        Check("Warnings: their details keep the full text and say '5 warnings of this type'",
            warns.Any(r => r.Details.StartsWith("Mechanical Supply Air 3") && r.Details.Contains("5 warnings of this type")));
        Check("Warnings: a warning with no element can't be selected (target = None)",
            warns.Where(r => r.Problem.StartsWith("It is not possible")).All(r => r.Target == RowTarget.None && r.ElementText == "(no element)"));
        Check("Warnings: the wall overlap selects both walls", warns.Any(r => r.ElementIds.Count == 2 && r.IdText == "1001, 1002"));
        Check("Warnings: texts with nothing in common fall back to the first text",
            QaRules.GroupLabel(new[] { "Alpha problem", "Beta issue" }) == "Alpha problem");

        // ---------- CAD ----------
        Check("CAD: KRC_site is an Error and says it is in the model (all views)",
            rows.Any(r => r.Check == Checks.Cad && r.ElementText == "KRC_site" && r.Severity == Severity.Error && r.Details.Contains("all views")));
        Check("CAD: an import in one view names that view",
            QaRules.CheckImportedCad(new[] { new CadInfo { Id = 1, Name = "x.dwg", OwnerView = "Level 1" } }).Rows[0].Details.Contains("\"Level 1\""));

        // ---------- Order: errors first ----------
        var ranks = rows.Select(r => r.SeverityRank).ToList();
        Check("Order: errors first, then warnings, then info", ranks.SequenceEqual(ranks.OrderBy(x => x)));
        Check("Order: the first two rows are the errors (Terrace not enclosed, KRC_site)",
            rows[0].Problem == "Room not enclosed" && rows[1].Check == Checks.Cad, rows[0].Problem + " / " + rows[1].Check);

        // ---------- One check failing ----------
        var failed = DemoData.ResultsWithFailedViews();
        var frows = QaRules.AllRows(failed);
        var red = frows.Where(r => r.IsCheckFailure).ToList();
        Check("Failure: one red 'Check failed' row for the views check", red.Count == 1 && red[0].Check == Checks.Views && red[0].Severity == Severity.Error);
        Check("Failure: the red row says why", red[0].Details.Contains("Simulated failure while reading views"));
        Check("Failure: the other checks still ran (rooms 3, warnings 7, CAD 1)",
            failed.Section(Checks.Rooms).Count == 3 && failed.Section(Checks.Warnings).Count == 7 && failed.Section(Checks.Cad).Count == 1);
        Check("Failure: the red row is at the top (an error)", frows[0].IsCheckFailure, frows[0].Problem);
        Check("Failure: the summary says '11 problems found (1 check could not run)'",
            QaRules.Summary(failed) == "11 problems found (1 check could not run)", QaRules.Summary(failed));

        // ---------- Search and filter ----------
        Check("Filter: 'All checks' + empty search shows all 16", rows.Count(r => RowFilter.Matches(r, RowFilter.AllChecks, "")) == 16);
        Check("Filter: picking Rooms shows 3", rows.Count(r => RowFilter.Matches(r, Checks.Rooms, null)) == 3);
        Check("Search: 'terrace' finds the room row and its warning (any column, any case)",
            rows.Count(r => RowFilter.Matches(r, RowFilter.AllChecks, "terrace")) == 2);
        Check("Search: 'elevation' finds the 4 elevations (Details column)", rows.Count(r => RowFilter.Matches(r, RowFilter.AllChecks, "elevation")) == 4);
        Check("Search: an element id '356351' finds KRC_site", rows.Count(r => RowFilter.Matches(r, RowFilter.AllChecks, "356351")) == 1);
        Check("Search + filter combine: Warnings + 'wall' shows 1", rows.Count(r => RowFilter.Matches(r, Checks.Warnings, "wall")) == 1);
        Check("Search: 'error' finds the 2 errors (Severity column)", rows.Count(r => RowFilter.Matches(r, RowFilter.AllChecks, "error")) == 2);

        // ---------- CSV ----------
        var shown = rows.Where(r => RowFilter.Matches(r, Checks.Rooms, "")).ToList();
        string csv = CsvWriter.ToCsv(shown);
        var lines = csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        Check("CSV: header + only the 3 shown rows", lines.Length == 4 && lines[0] == "Check,Severity,Problem,Element,Details,Element id", lines.Length.ToString());
        Check("CSV: details with commas are quoted",
            CsvWriter.ToCsv(new[] { new QaRow { Check = "A", Details = "x, y \"z\"" } }).Contains("\"x, y \"\"z\"\"\""));
        Check("CSV: model text starting with '=' can't run as an Excel formula",
            CsvWriter.ToCsv(new[] { new QaRow { Check = "A", ElementText = "=SUM(1)" } }).Contains(",'=SUM(1),"));
        Check("CSV: the file is UTF-8 with BOM (Excel reads accents)", CsvWriter.FileEncoding.GetPreamble().Length == 3);
        Check("CSV: suggested file name is safe", CsvWriter.SuggestedFileName("A/B:C", DemoData.At) == "ModelQA_A_B_C_20261121_2120.csv",
            CsvWriter.SuggestedFileName("A/B:C", DemoData.At));

        Console.WriteLine();
        Console.WriteLine(string.Format("{0} passed, {1} failed", _pass, _fail));
        return _fail == 0 ? 0 : 1;
    }
}
