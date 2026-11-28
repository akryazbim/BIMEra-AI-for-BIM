using System.Collections.Generic;

// Plain data, no Revit API: the facts read from the model, and the results of the checks.
// Kept separate so the rules can be tested without Revit.
namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>One room as read from the model.</summary>
    public class RoomInfo
    {
        public long Id;
        public string Number;
        public string Name;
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
    }

    /// <summary>One CAD import or link as read from the model.</summary>
    public class CadInfo
    {
        public long Id;
        public string Name;
        public bool IsLinked;
    }

    /// <summary>The result of one check: a title, the problem lines, or the reason the check failed.</summary>
    public class QaSection
    {
        public string Title;
        public List<string> Rows = new List<string>();
        /// <summary>How many problems this check found (for warnings: the number of warnings, not of groups).</summary>
        public int ProblemCount;
        /// <summary>Not empty if the check itself failed; the other checks still ran.</summary>
        public string Error;

        public bool Failed { get { return !string.IsNullOrEmpty(Error); } }
    }
}
