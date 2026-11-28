// BIMEra Revit Standards - read the BMR_ filters, templates and floor plans of the open reference models (read-only).
// Use only to re-check or re-derive a rule (e.g. filter rule parameter, fill pattern, template detail level).
// Run with send_code_to_revit, transactionMode "none". Works from any active model: it reads document.Application.Documents.
// parameters: "titlePrefix=<start of the reference model titles>" (default BIMEra_Standard), "bmrPrefix=BMR" (default).
var P = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { { "titlePrefix", "BIMEra_Standard" }, { "bmrPrefix", "BMR" } };
if (parameters != null) foreach (var o in parameters) { if (o == null) continue; var s = o.ToString(); int k = s.IndexOf('='); if (k > 0) P[s.Substring(0, k).Trim()] = s.Substring(k + 1).Trim(); }
Func<Color, string> cs = c => (c == null || !c.IsValid) ? "none" : (c.Red + "," + c.Green + "," + c.Blue);
var sb = new System.Text.StringBuilder();
foreach (Document d in document.Application.Documents)
{
    if (!d.Title.StartsWith(P["titlePrefix"], StringComparison.OrdinalIgnoreCase)) continue;
    sb.AppendLine("DOC|" + d.Title);
    foreach (var f in new FilteredElementCollector(d).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>())
    {
        var ef = f.GetElementFilter(); var la = ef as LogicalAndFilter;
        var list = la != null ? la.GetFilters().ToList() : new List<ElementFilter> { ef };
        var parts = new List<string>();
        foreach (var x in list)
        {
            var e = x as ElementParameterFilter;
            if (e == null) { parts.Add(x == null ? "none" : x.GetType().Name); continue; }
            foreach (var r in e.GetRules()) { var sr = r as FilterStringRule; parts.Add((BuiltInParameter)r.GetRuleParameter().Value + " " + (sr != null ? sr.GetEvaluator().GetType().Name + " '" + sr.RuleString + "'" : r.GetType().Name)); }
        }
        sb.AppendLine("FILTER|" + f.Name + "|" + string.Join(";", f.GetCategories().Select(c => { var cat = Category.GetCategory(d, c); return cat == null ? c.Value.ToString() : cat.Name; })) + "|" + string.Join(" & ", parts));
    }
    foreach (var t in new FilteredElementCollector(d).OfClass(typeof(View)).Cast<View>().Where(v => v.IsTemplate && v.Name.StartsWith(P["bmrPrefix"])))
    {
        sb.AppendLine("TEMPLATE|" + t.Name + "|" + t.ViewType + "|scale=" + t.Scale + "|detail=" + t.DetailLevel + "|nonControlled=" + t.GetNonControlledTemplateParameterIds().Count);
        foreach (var fid in t.GetFilters())
        {
            var o = t.GetFilterOverrides(fid); var pat = d.GetElement(o.CutForegroundPatternId);
            sb.AppendLine("TFILTER|" + d.GetElement(fid).Name + "|vis=" + t.GetFilterVisibility(fid) + "|cutFgPat=" + (pat == null ? "none" : pat.Name) + "|cutFgCol=" + cs(o.CutForegroundPatternColor)
                + "|cutLine=" + cs(o.CutLineColor) + "|projLine=" + cs(o.ProjectionLineColor) + "|surfFgPat=" + (d.GetElement(o.SurfaceForegroundPatternId) == null ? "none" : "set") + "|halftone=" + o.Halftone + "|transp=" + o.Transparency);
        }
    }
    foreach (var v in new FilteredElementCollector(d).OfClass(typeof(ViewPlan)).Cast<ViewPlan>().Where(v => !v.IsTemplate && v.ViewType == ViewType.FloorPlan))
        sb.AppendLine("PLAN|" + v.Name + "|template=" + (d.GetElement(v.ViewTemplateId) == null ? "" : d.GetElement(v.ViewTemplateId).Name));
}
return sb.Length == 0 ? "no open document whose title starts with " + P["titlePrefix"] : sb.ToString();
