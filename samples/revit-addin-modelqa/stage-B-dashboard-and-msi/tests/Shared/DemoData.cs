using System;
using System.Collections.Generic;
using BIMEra.ModelQA.Core.Model;

// Sample data shaped like a small demo model (S6_run1.rvt is just a made-up file name here).
// Used by the logic tests and the window preview, so neither needs Revit.
internal static class DemoData
{
    public static readonly DateTime At = new DateTime(2026, 11, 21, 21, 20, 0);
    const string Flow = ": It is not possible to calculate the flow since the flow direction mismatch. Please check flow direction on all equipment in this system.";

    public static List<RoomInfo> Rooms()
    {
        return new List<RoomInfo>
        {
            new RoomInfo { Id = 356283, Number = "101", Name = "Open Office", Level = "Ground Floor", IsPlaced = true, Area = 1773.7 },
            new RoomInfo { Id = 356285, Number = "102", Name = "Manager", Level = "Ground Floor", IsPlaced = true, Area = 146.5 },
            new RoomInfo { Id = 356294, Number = "204", Name = "", Level = "Level 1", IsPlaced = true, Area = 117.0 },
            new RoomInfo { Id = 356295, Number = "107", Name = "Archive", Level = "Ground Floor", IsPlaced = false, Area = 0 },
            new RoomInfo { Id = 356296, Number = "108", Name = "Terrace", Level = "Ground Floor", IsPlaced = true, Area = 0 },
        };
    }

    public static List<ViewInfo> Views()
    {
        return new List<ViewInfo>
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
    }

    public static List<WarningInfo> Warnings()
    {
        var list = new List<WarningInfo>();
        for (int i = 1; i <= 5; i++)
            list.Add(new WarningInfo { TypeKey = "d876a12e", Text = "Mechanical Supply Air " + i + Flow });
        list.Add(new WarningInfo { TypeKey = "ce3275c6", Text = "Room is not in a properly enclosed region",
            ElementIds = new List<long> { 356296 }, ElementText = "Rooms: Terrace 108" });
        list.Add(new WarningInfo { TypeKey = "988a6cb2",
            Text = "Highlighted walls overlap. One of them may be ignored when Revit finds room boundaries. Use Cut Geometry to embed one wall within the other.",
            ElementIds = new List<long> { 1001, 1002 }, ElementText = "Walls: Generic - 200mm; Walls: Generic - 200mm" });
        return list;
    }

    public static List<CadInfo> Cad()
    {
        return new List<CadInfo>
        {
            new CadInfo { Id = 356351, Name = "KRC_site", IsLinked = false, OwnerView = null },
            new CadInfo { Id = 2, Name = "Linked survey.dwg", IsLinked = true },
        };
    }

    public static QaResults Results()
    {
        return QaRules.RunAll("S6_run1", @"C:\models\S6_run1.rvt", At, Rooms, Views, Warnings, Cad);
    }

    /// <summary>The same, but the views check crashes (to test the red "check failed" row).</summary>
    public static QaResults ResultsWithFailedViews()
    {
        return QaRules.RunAll("S6_run1", @"C:\models\S6_run1.rvt", At, Rooms,
            () => { throw new InvalidOperationException("Simulated failure while reading views."); }, Warnings, Cad);
    }
}
