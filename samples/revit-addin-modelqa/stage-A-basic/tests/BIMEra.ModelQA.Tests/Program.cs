using System;
using System.Collections.Generic;
using System.Linq;
using BIMEra.ModelQA.Core.Model;

// Each test prints PASS/FAIL with a plain sentence. Exit code 1 if any test fails.
// Sample data shaped like a small demo model (rooms, views, warnings, CAD imports).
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
        // ---------- Rooms ----------
        var rooms = new List<RoomInfo>
        {
            new RoomInfo { Id = 356283, Number = "101", Name = "Open Office", IsPlaced = true, Area = 1773.7 },
            new RoomInfo { Id = 356294, Number = "204", Name = "", IsPlaced = true, Area = 117.0 },
            new RoomInfo { Id = 356295, Number = "107", Name = "Archive", IsPlaced = false, Area = 0 },
            new RoomInfo { Id = 356296, Number = "108", Name = "Terrace", IsPlaced = true, Area = 0 },
            new RoomInfo { Id = 1, Number = "999", Name = null, IsPlaced = false, Area = 0 },
        };
        var r = QaRules.CheckRooms(rooms);
        Check("Rooms: 4 of 5 sample rooms have a problem (101 is fine)", r.ProblemCount == 4, "got " + r.ProblemCount);
        Check("Rooms: 107 Archive is reported as not placed", r.Rows.Any(x => x.Contains("107") && x.Contains("not placed")));
        Check("Rooms: 108 Terrace (placed, area 0) is reported as not enclosed", r.Rows.Any(x => x.Contains("108") && x.Contains("not enclosed")));
        Check("Rooms: 204 with an empty name is reported as no name", r.Rows.Any(x => x.Contains("204") && x.Contains("no name")));
        Check("Rooms: an unplaced room is not also called 'not enclosed'", !r.Rows.Any(x => x.Contains("107") && x.Contains("not enclosed")));
        Check("Rooms: a room with two problems lists both on one line", r.Rows.Any(x => x.Contains("999") && x.Contains("not placed") && x.Contains("no name")));
        Check("Rooms: 101 Open Office is not listed", !r.Rows.Any(x => x.Contains("101")));
        Check("Rooms: a name of only spaces counts as no name",
            QaRules.CheckRooms(new[] { new RoomInfo { Number = "1", Name = "   ", IsPlaced = true, Area = 10 } }).ProblemCount == 1);

        // ---------- Views ----------
        var views = new List<ViewInfo>
        {
            new ViewInfo { Id = 230, Name = "Project View", ViewType = "ProjectBrowser" },
            new ViewInfo { Id = 312, Name = "Ground Floor Plan", ViewType = "FloorPlan", IsOnSheet = true },
            new ViewInfo { Id = 8157, Name = "North", ViewType = "Elevation" },
            new ViewInfo { Id = 8176, Name = "East", ViewType = "Elevation" },
            new ViewInfo { Id = 8237, Name = "West", ViewType = "Elevation" },
            new ViewInfo { Id = 98984, Name = "South", ViewType = "Elevation" },
            new ViewInfo { Id = 69851, Name = "System Browser", ViewType = "SystemBrowser" },
            new ViewInfo { Id = 356232, Name = "GROUND FLOOR", ViewType = "DrawingSheet" },
            new ViewInfo { Id = 356253, Name = "<Revision Schedule>", ViewType = "Schedule" },
            new ViewInfo { Id = 356333, Name = "3D - Duct Clashes", ViewType = "ThreeD" },
            new ViewInfo { Id = 5, Name = "Plan template", ViewType = "FloorPlan", IsTemplate = true },
        };
        var v = QaRules.CheckViewsNotOnSheets(views);
        Check("Views: 5 views not on sheets (4 elevations + 1 3D view)", v.ProblemCount == 5, "got " + v.ProblemCount);
        Check("Views: sheets, schedules and browsers are not reported",
            !v.Rows.Any(x => x.Contains("GROUND FLOOR") || x.Contains("Revision") || x.Contains("Browser") || x.Contains("Project View")));
        Check("Views: view templates are not reported", !v.Rows.Any(x => x.Contains("template")));
        Check("Views: a plan on a sheet is not reported", !v.Rows.Any(x => x.Contains("Ground Floor Plan")));

        // ---------- Warnings ----------
        const string flow = ": It is not possible to calculate the flow since the flow direction mismatch. Please check flow direction on all equipment in this system.";
        var warnings = new List<WarningInfo>();
        for (int i = 1; i <= 5; i++) warnings.Add(new WarningInfo { TypeKey = "d876a12e", Text = "Mechanical Supply Air " + i + flow });
        warnings.Add(new WarningInfo { TypeKey = "ce3275c6", Text = "Room is not in a properly enclosed region" });
        warnings.Add(new WarningInfo { TypeKey = "988a6cb2", Text = "Highlighted walls overlap. One of them may be ignored when Revit finds room boundaries. Use Cut Geometry to embed one wall within the other." });
        var w = QaRules.CheckWarnings(warnings);
        Check("Warnings: 7 warnings counted", w.ProblemCount == 7, "got " + w.ProblemCount);
        Check("Warnings: grouped into 3 types", w.Rows.Count == 3, "got " + w.Rows.Count);
        Check("Warnings: the biggest group (5 x flow mismatch) is listed first", w.Rows[0].StartsWith("5 x") && w.Rows[0].Contains("flow direction mismatch"), w.Rows[0]);
        Check("Warnings: the group label drops the system name ('Mechanical Supply Air 1')", !w.Rows[0].Contains("Mechanical Supply Air"), w.Rows[0]);
        Check("Warnings: no warnings gives an empty section", QaRules.CheckWarnings(new WarningInfo[0]).ProblemCount == 0);
        Check("Warnings: texts with nothing in common fall back to the first text",
            QaRules.GroupLabel(new[] { "Alpha problem", "Beta issue" }) == "Alpha problem");

        // ---------- Imported CAD ----------
        var cad = new List<CadInfo>
        {
            new CadInfo { Id = 356351, Name = "KRC_site", IsLinked = false },
            new CadInfo { Id = 2, Name = "Linked survey.dwg", IsLinked = true },
        };
        var c = QaRules.CheckImportedCad(cad);
        Check("CAD: the imported KRC_site is reported", c.ProblemCount == 1 && c.Rows[0].Contains("KRC_site"));
        Check("CAD: a linked CAD file is not reported", !c.Rows.Any(x => x.Contains("Linked survey")));

        // ---------- One check failing doesn't stop the others ----------
        var sections = new List<QaSection>
        {
            QaRules.RunSafely("Rooms", () => QaRules.CheckRooms(rooms)),
            QaRules.RunSafely("Views not on any sheet", () => { throw new InvalidOperationException("simulated failure"); }),
            QaRules.RunSafely("Imported CAD (not linked)", () => QaRules.CheckImportedCad(cad)),
        };
        Check("Safety: a check that crashes becomes a 'check failed' section", sections[1].Failed && sections[1].Error == "simulated failure");
        Check("Safety: the checks after the crashed one still ran", !sections[2].Failed && sections[2].ProblemCount == 1);
        Check("Safety: the summary says one check could not run", QaRules.Summary(sections).Contains("1 check could not run"), QaRules.Summary(sections));
        string text = QaRules.FormatReport("S6_run1", sections);
        Check("Message: shows CHECK FAILED with the reason", text.Contains("CHECK FAILED") && text.Contains("simulated failure"));

        // ---------- Message text ----------
        var all = new List<QaSection> { r, v, w, c };
        Check("Message: total for the demo-like data is 4 + 5 + 7 + 1 = 17", QaRules.TotalProblems(all) == 17, "got " + QaRules.TotalProblems(all));
        Check("Message: an empty model says 'No problems found'", QaRules.Summary(new List<QaSection> { new QaSection { Title = "Rooms" } }) == "No problems found");
        var many = new QaSection { Title = "Views not on any sheet" };
        for (int i = 0; i < 40; i++) { many.Rows.Add("View " + i); many.ProblemCount++; }
        string longText = QaRules.FormatReport("Big", new List<QaSection> { many });
        Check("Message: a long list is cut to 15 lines with '... and 25 more'", longText.Contains("... and 25 more") && !longText.Contains("View 15"));

        Console.WriteLine();
        Console.WriteLine("Sample message text:\n" + QaRules.FormatReport("S6_run1", all));
        Console.WriteLine();
        Console.WriteLine(string.Format("{0} passed, {1} failed", _pass, _fail));
        return _fail == 0 ? 0 : 1;
    }
}
