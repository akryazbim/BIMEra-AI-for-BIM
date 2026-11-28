using System;
using System.Collections.Generic;
using System.Linq;

namespace BIMEra.ModelQA.Core.Model
{
    /// <summary>
    /// The QA rules, in plain C# (no Revit API), so they can be tested outside Revit.
    /// Each check takes facts read from the model and returns one row per problem.
    /// </summary>
    public static class QaRules
    {
        // Views of these types are normally placed on sheets. Others (sheets, schedules,
        // project/system browser, internal views) are not checked.
        private static readonly Dictionary<string, string> SheetableViewTypes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "FloorPlan", "Floor plan" }, { "CeilingPlan", "Ceiling plan" }, { "EngineeringPlan", "Structural plan" },
            { "AreaPlan", "Area plan" }, { "Elevation", "Elevation" }, { "Section", "Section" }, { "Detail", "Detail view" },
            { "ThreeD", "3D view" }, { "DraftingView", "Drafting view" }, { "Legend", "Legend" },
            { "Rendering", "Rendering" }, { "Walkthrough", "Walkthrough" }
        };

        // ---------- Run everything ----------
        /// <summary>
        /// Runs all four checks. Each reader and check runs on its own: if one fails,
        /// its section says why and the others still run.
        /// </summary>
        public static QaResults RunAll(string modelName, string modelKey, DateTime at,
            Func<List<RoomInfo>> readRooms, Func<List<ViewInfo>> readViews,
            Func<List<WarningInfo>> readWarnings, Func<List<CadInfo>> readCad)
        {
            return new QaResults
            {
                ModelName = modelName,
                ModelKey = modelKey,
                CheckedAt = at,
                Sections = new List<QaSection>
                {
                    RunSafely(Checks.Rooms, () => CheckRooms(readRooms())),
                    RunSafely(Checks.Views, () => CheckViewsNotOnSheets(readViews())),
                    RunSafely(Checks.Warnings, () => CheckWarnings(readWarnings())),
                    RunSafely(Checks.Cad, () => CheckImportedCad(readCad()))
                }
            };
        }

        /// <summary>Runs one check; if it throws, returns a "check failed" section instead.</summary>
        public static QaSection RunSafely(string check, Func<QaSection> run)
        {
            try
            {
                var s = run();
                if (s == null) return new QaSection { Check = check, Error = "the check returned nothing" };
                return s;
            }
            catch (Exception ex)
            {
                return new QaSection { Check = check, Error = ex.Message };
            }
        }

        // ---------- Rooms: not placed, not enclosed, no name (one row per problem) ----------
        public static QaSection CheckRooms(IEnumerable<RoomInfo> rooms)
        {
            var s = new QaSection { Check = Checks.Rooms };
            foreach (var r in rooms)
            {
                string element = (Blank(r.Number) + " " + (string.IsNullOrWhiteSpace(r.Name) ? "(no name)" : r.Name)).Trim();
                string level = string.IsNullOrWhiteSpace(r.Level) ? "" : " Level: " + r.Level + ".";
                var ids = new List<long> { r.Id };

                if (!r.IsPlaced)
                    s.Rows.Add(new QaRow
                    {
                        Check = Checks.Rooms, Severity = Severity.Warning, Problem = "Room not placed",
                        ElementText = element, ElementIds = ids, Target = RowTarget.Elements, CanZoom = false,
                        Details = "The room exists (it shows in schedules) but is not placed in any plan. Place it or delete it." + level
                    });
                else if (r.Area <= 1e-6)
                    s.Rows.Add(new QaRow
                    {
                        Check = Checks.Rooms, Severity = Severity.Error, Problem = "Room not enclosed",
                        ElementText = element, ElementIds = ids, Target = RowTarget.Elements,
                        Details = "Placed, but it has no area: its boundary is open, or another room is in the same space (redundant)." + level
                    });

                if (string.IsNullOrWhiteSpace(r.Name))
                    s.Rows.Add(new QaRow
                    {
                        Check = Checks.Rooms, Severity = Severity.Warning, Problem = "Room has no name",
                        ElementText = element, ElementIds = ids, Target = RowTarget.Elements, CanZoom = r.IsPlaced,
                        Details = "The room's Name is empty." + level
                    });
            }
            return s;
        }

        // ---------- Views not on any sheet ----------
        public static bool ShouldBeOnSheet(ViewInfo v)
        {
            return !v.IsTemplate && v.ViewType != null && SheetableViewTypes.ContainsKey(v.ViewType);
        }

        public static string ViewTypeLabel(string viewType)
        {
            string label;
            return viewType != null && SheetableViewTypes.TryGetValue(viewType, out label) ? label : (viewType ?? "View");
        }

        public static QaSection CheckViewsNotOnSheets(IEnumerable<ViewInfo> views)
        {
            var s = new QaSection { Check = Checks.Views };
            foreach (var v in views.Where(x => ShouldBeOnSheet(x) && !x.IsOnSheet))
            {
                s.Rows.Add(new QaRow
                {
                    Check = Checks.Views, Severity = Severity.Info, Problem = "View not on any sheet",
                    ElementText = Blank(v.Name), ElementIds = new List<long> { v.Id }, Target = RowTarget.View,
                    Details = ViewTypeLabel(v.ViewType) + ", not placed on any sheet. Place it, or delete it if it isn't needed."
                });
            }
            return s;
        }

        // ---------- Revit warnings (one row per warning; the Problem is the warning type) ----------
        public static QaSection CheckWarnings(IEnumerable<WarningInfo> warnings)
        {
            var s = new QaSection { Check = Checks.Warnings };
            var groups = warnings.GroupBy(w => string.IsNullOrEmpty(w.TypeKey) ? "text:" + (w.Text ?? "") : w.TypeKey);
            foreach (var g in groups)
            {
                var list = g.ToList();
                string label = GroupLabel(list.Select(w => w.Text));
                string ofType = list.Count == 1 ? "" : string.Format(" ({0} warnings of this type.)", list.Count);
                foreach (var w in list)
                {
                    bool hasElements = w.ElementIds != null && w.ElementIds.Count > 0;
                    s.Rows.Add(new QaRow
                    {
                        Check = Checks.Warnings, Severity = Severity.Warning, Problem = label,
                        ElementText = hasElements ? Blank(w.ElementText) : "(no element)",
                        ElementIds = hasElements ? new List<long>(w.ElementIds) : new List<long>(),
                        Target = hasElements ? RowTarget.Elements : RowTarget.None,
                        Details = (w.Text ?? "").Trim() + ofType
                    });
                }
            }
            return s;
        }

        /// <summary>
        /// A readable name for a group of warnings of the same kind. Revit often puts a name in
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
            suffix = suffix.TrimStart(' ', ':', '-', ',', '.', ';');
            if (suffix.Length >= 20) return suffix;
            return list[0]; // nothing useful in common: show the first one as an example
        }

        // ---------- Imported (not linked) CAD ----------
        public static QaSection CheckImportedCad(IEnumerable<CadInfo> cad)
        {
            var s = new QaSection { Check = Checks.Cad };
            foreach (var c in cad.Where(x => !x.IsLinked))
            {
                string where = string.IsNullOrWhiteSpace(c.OwnerView)
                    ? "Imported into the model (shows in all views)."
                    : "Imported into the view \"" + c.OwnerView + "\".";
                s.Rows.Add(new QaRow
                {
                    Check = Checks.Cad, Severity = Severity.Error, Problem = "CAD imported, not linked",
                    ElementText = Blank(c.Name), ElementIds = new List<long> { c.Id }, Target = RowTarget.Elements,
                    Details = where + " Link the CAD file instead, so it can be updated and removed cleanly."
                });
            }
            return s;
        }

        // ---------- The list ----------
        /// <summary>
        /// Every row to show: the problems plus one red row per failed check.
        /// Errors first (failed checks at the very top), then warnings, then info; within that by check, problem and element.
        /// </summary>
        public static List<QaRow> AllRows(QaResults results)
        {
            var rows = new List<QaRow>();
            foreach (var s in results.Sections)
            {
                if (s.Failed)
                    rows.Add(new QaRow
                    {
                        Check = s.Check, Severity = Severity.Error, Problem = "Check failed",
                        ElementText = "", Target = RowTarget.None, CanZoom = false, IsCheckFailure = true,
                        Details = s.Error + " (This check could not run; the other checks still ran.)"
                    });
                else
                    rows.AddRange(s.Rows);
            }
            return rows
                .OrderBy(r => r.SeverityRank)
                .ThenBy(r => r.IsCheckFailure ? 0 : 1)   // a check that couldn't run goes to the very top
                .ThenBy(r => Checks.Order(r.Check))
                .ThenBy(r => r.Problem ?? "", StringComparer.OrdinalIgnoreCase)
                .ThenBy(r => r.ElementText ?? "", StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static int TotalProblems(QaResults results)
        {
            return results.Sections.Where(s => !s.Failed).Sum(s => s.Count);
        }

        public static string Summary(QaResults results)
        {
            int total = TotalProblems(results);
            int failed = results.Sections.Count(s => s.Failed);
            string text = total == 0 ? "No problems found" : total + (total == 1 ? " problem found" : " problems found");
            if (failed > 0) text += string.Format(" ({0} check{1} could not run)", failed, failed == 1 ? "" : "s");
            return text;
        }

        private static string Blank(string s)
        {
            return string.IsNullOrWhiteSpace(s) ? "(blank)" : s;
        }
    }
}
