using System;
using System.Collections.Generic;
using System.Linq;

// Plain data, no Revit API: the facts read from the model, and the results of the checks.
// Kept separate so the rules can be tested without Revit.
namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>The names of the four checks (also used on the cards and in the drop-down).</summary>
    public static class Checks
    {
        public const string Rooms = "Rooms";
        public const string Views = "Views not on sheets";
        public const string Warnings = "Warnings";
        public const string Cad = "Imported CAD";
        public static readonly string[] All = { Rooms, Views, Warnings, Cad };

        public static int Order(string check)
        {
            int i = Array.IndexOf(All, check);
            return i < 0 ? 99 : i;
        }
    }

    /// <summary>Severity words, and their order in the list (errors first).</summary>
    public static class Severity
    {
        public const string Error = "Error";
        public const string Warning = "Warning";
        public const string Info = "Info";

        public static int Rank(string severity)
        {
            if (severity == Error) return 0;
            if (severity == Warning) return 1;
            if (severity == Info) return 2;
            return 3;
        }
    }

    /// <summary>What "Select &amp; zoom" does for a row.</summary>
    public enum RowTarget
    {
        /// <summary>Nothing to select (e.g. a warning with no element, or a failed check).</summary>
        None,
        /// <summary>Select the element(s) and zoom to them.</summary>
        Elements,
        /// <summary>Open the view.</summary>
        View
    }

    /// <summary>One room as read from the model.</summary>
    public class RoomInfo
    {
        public long Id;
        public string Number;
        public string Name;
        public string Level;
        /// <summary>True if the room has a location (it was placed in a plan).</summary>
        public bool IsPlaced;
        /// <summary>Area in Revit's internal units (square feet). 0 means no enclosed area.</summary>
        public double Area;
    }

    /// <summary>One view as read from the model.</summary>
    public class ViewInfo
    {
        public long Id;
        public string Name;
        /// <summary>Revit's view type as text, e.g. "FloorPlan", "Elevation", "Schedule".</summary>
        public string ViewType;
        public bool IsTemplate;
        public bool IsOnSheet;
    }

    /// <summary>One warning as read from the model.</summary>
    public class WarningInfo
    {
        /// <summary>Revit's id for the kind of warning (the same for all warnings of one kind).</summary>
        public string TypeKey;
        public string Text;
        /// <summary>The elements the warning is about (may be empty).</summary>
        public List<long> ElementIds = new List<long>();
        /// <summary>Short names of those elements, e.g. "Walls: Generic - 200mm (+1 more)".</summary>
        public string ElementText;
    }

    /// <summary>One CAD import or link as read from the model.</summary>
    public class CadInfo
    {
        public long Id;
        public string Name;
        public bool IsLinked;
        /// <summary>The view it was imported into, or null if it is in the model (all views).</summary>
        public string OwnerView;
    }

    /// <summary>One line in the list: one problem.</summary>
    public class QaRow
    {
        public string Check { get; set; }
        public string Severity { get; set; }
        public string Problem { get; set; }
        public string ElementText { get; set; }
        public string Details { get; set; }
        public List<long> ElementIds { get; set; } = new List<long>();
        public RowTarget Target { get; set; }
        /// <summary>False when the element can be selected but there is nothing to zoom to (an unplaced room).</summary>
        public bool CanZoom { get; set; } = true;
        /// <summary>True for the red "this check could not run" row.</summary>
        public bool IsCheckFailure { get; set; }

        public int SeverityRank { get { return Model.Severity.Rank(Severity); } }
        public string IdText { get { return string.Join(", ", ElementIds); } }
    }

    /// <summary>The result of one check: its rows, or the reason the check failed.</summary>
    public class QaSection
    {
        public string Check;
        public List<QaRow> Rows = new List<QaRow>();
        /// <summary>Not empty if the check itself failed; the other checks still ran.</summary>
        public string Error;

        public bool Failed { get { return !string.IsNullOrEmpty(Error); } }
        public int Count { get { return Rows.Count; } }
    }

    /// <summary>All the results of one QA run on one model.</summary>
    public class QaResults
    {
        public string ModelName;
        /// <summary>Identifies the model (its file path, or its title if never saved).</summary>
        public string ModelKey;
        public DateTime CheckedAt;
        public List<QaSection> Sections = new List<QaSection>();

        public QaSection Section(string check)
        {
            return Sections.FirstOrDefault(s => s.Check == check);
        }
    }
}
