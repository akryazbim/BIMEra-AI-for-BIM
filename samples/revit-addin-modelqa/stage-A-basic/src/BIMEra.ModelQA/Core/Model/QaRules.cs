using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>
    /// The QA rules, in plain C# (no Revit API), so they can be tested outside Revit.
    /// Each method takes facts read from the model and returns a QaSection.
    /// </summary>
    public static class QaRules
    {
        /// <summary>How many lines each section shows in the message before "... and N more".</summary>
        public const int MaxRowsPerSection = 15;

        // Views of these types are normally placed on sheets. Others (sheets, schedules,
        // project/system browser, internal views) are not checked.
        private static readonly HashSet<string> SheetableViewTypes = new HashSet<string>(StringComparer.Ordinal)
        {
            "FloorPlan", "CeilingPlan", "EngineeringPlan", "AreaPlan",
            "Elevation", "Section", "Detail", "ThreeD", "DraftingView", "Legend", "Rendering", "Walkthrough"
        };

        // ---------- Rooms: not placed, not enclosed, no name ----------
        public static QaSection CheckRooms(IEnumerable<RoomInfo> rooms)
        {
            var s = new QaSection { Title = "Rooms" };
            foreach (var r in rooms.OrderBy(x => x.Number ?? "", StringComparer.OrdinalIgnoreCase))
            {
                var problems = new List<string>();
                if (!r.IsPlaced) problems.Add("not placed");
                else if (r.Area <= 1e-6) problems.Add("not enclosed (or redundant)");
                if (string.IsNullOrWhiteSpace(r.Name)) problems.Add("no name");
                if (problems.Count == 0) continue;

                s.ProblemCount++;
                s.Rows.Add(string.Format("Room {0} \"{1}\": {2}  [id {3}]",
                    Blank(r.Number), Blank(r.Name), string.Join(", ", problems), r.Id));
            }
            return s;
        }

        // ---------- Views not on any sheet ----------
        public static bool ShouldBeOnSheet(ViewInfo v)
        {
            return !v.IsTemplate && v.ViewType != null && SheetableViewTypes.Contains(v.ViewType);
        }

        public static QaSection CheckViewsNotOnSheets(IEnumerable<ViewInfo> views)
        {
            var s = new QaSection { Title = "Views not on any sheet" };
            foreach (var v in views.Where(x => ShouldBeOnSheet(x) && !x.IsOnSheet)
                                   .OrderBy(x => x.ViewType, StringComparer.Ordinal)
                                   .ThenBy(x => x.Name ?? "", StringComparer.OrdinalIgnoreCase))
            {
                s.ProblemCount++;
                s.Rows.Add(string.Format("{0} ({1})  [id {2}]", Blank(v.Name), v.ViewType, v.Id));
            }
            return s;
        }

        // ---------- Warnings, grouped by kind, with a count ----------
        public static QaSection CheckWarnings(IEnumerable<WarningInfo> warnings)
        {
            var s = new QaSection { Title = "Warnings (grouped by type)" };
            var groups = warnings
                .GroupBy(w => string.IsNullOrEmpty(w.TypeKey) ? "text:" + (w.Text ?? "") : w.TypeKey)
                .Select(g => new { Label = GroupLabel(g.Select(w => w.Text)), Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .ThenBy(g => g.Label, StringComparer.OrdinalIgnoreCase);
            foreach (var g in groups)
            {
                s.ProblemCount += g.Count;
                s.Rows.Add(string.Format("{0} x  {1}", g.Count, Shorten(g.Label, 160)));
            }
            return s;
        }

        /// <summary>
        /// A readable label for a group of warnings of the same kind. Revit often puts a name in
        /// front ("Mechanical Supply Air 2: It is not possible..."), so we keep the shared ending.
        /// </summary>
        public static string GroupLabel(IEnumerable<string> texts)
        {
            var list = texts.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct().ToList();
            if (list.Count == 0) return "(warning with no description)";
            if (list.Count == 1) return list[0];

            // Longest ending that all the texts share.
            string suffix = list[0];
            foreach (var t in list.Skip(1))
            {
                int n = 0;
                while (n < suffix.Length && n < t.Length && suffix[suffix.Length - 1 - n] == t[t.Length - 1 - n]) n++;
                suffix = suffix.Substring(suffix.Length - n);
            }
            // Start it at a clean word boundary and drop leading punctuation such as ": ".
            suffix = suffix.TrimStart(' ', ':', '-', ',', '.', ';');
            if (suffix.Length >= 20) return suffix;
            return list[0]; // nothing useful in common: show the first one as an example
        }

        // ---------- Imported (not linked) CAD ----------
        public static QaSection CheckImportedCad(IEnumerable<CadInfo> cad)
        {
            var s = new QaSection { Title = "Imported CAD (not linked)" };
            foreach (var c in cad.Where(x => !x.IsLinked).OrderBy(x => x.Name ?? "", StringComparer.OrdinalIgnoreCase))
            {
                s.ProblemCount++;
                s.Rows.Add(string.Format("{0}  [id {1}]", Blank(c.Name), c.Id));
            }
            return s;
        }

        // ---------- Running checks safely ----------
        /// <summary>
        /// Runs one check. If it throws, returns a "check failed" section instead,
        /// so the other checks still run.
        /// </summary>
        public static QaSection RunSafely(string title, Func<QaSection> check)
        {
            try
            {
                var s = check();
                if (s == null) return new QaSection { Title = title, Error = "the check returned nothing" };
                return s;
            }
            catch (Exception ex)
            {
                return new QaSection { Title = title, Error = ex.Message };
            }
        }

        // ---------- The message text ----------
        public static int TotalProblems(IEnumerable<QaSection> sections)
        {
            return sections.Where(s => !s.Failed).Sum(s => s.ProblemCount);
        }

        public static string Summary(IList<QaSection> sections)
        {
            int total = TotalProblems(sections);
            int failed = sections.Count(s => s.Failed);
            string text = total == 0 ? "No problems found" : total + (total == 1 ? " problem found" : " problems found");
            if (failed > 0) text += string.Format(" ({0} check{1} could not run)", failed, failed == 1 ? "" : "s");
            return text;
        }

        public static string FormatReport(string modelName, IList<QaSection> sections)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Model: " + Blank(modelName));
            foreach (var s in sections)
            {
                sb.AppendLine();
                if (s.Failed)
                {
                    sb.AppendLine(s.Title.ToUpperInvariant() + ": CHECK FAILED");
                    sb.AppendLine("  " + s.Error);
                    continue;
                }
                sb.AppendLine(string.Format("{0} ({1})", s.Title.ToUpperInvariant(), s.ProblemCount));
                if (s.Rows.Count == 0) { sb.AppendLine("  OK, nothing found."); continue; }
                foreach (var row in s.Rows.Take(MaxRowsPerSection)) sb.AppendLine("  - " + row);
                if (s.Rows.Count > MaxRowsPerSection)
                    sb.AppendLine(string.Format("  ... and {0} more", s.Rows.Count - MaxRowsPerSection));
            }
            return sb.ToString().TrimEnd();
        }

        private static string Blank(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "(blank)" : s;
        }

        private static string Shorten(string s, int max)
        {
            if (s == null || s.Length <= max) return s;
            return s.Substring(0, max - 3) + "...";
        }
    }
}
