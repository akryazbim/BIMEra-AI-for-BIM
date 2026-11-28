// BIMEra Revit Standards - step 1 inventory (read-only).
// Run with send_code_to_revit, transactionMode "none". No parameters.
// Returns pipe-delimited sections: LEVEL, PLAN, SHEET, WALLTYPE, DOORTYPE, TEMPLATE, TFILTER, FILTER, INFO.
// Generic: no element ids or names from any particular model.
var sb = new System.Text.StringBuilder();
Func<double, long> mm = v => (long)Math.Round(UnitUtils.ConvertFromInternalUnits(v, UnitTypeId.Millimeters));
Func<ElementId, string> nm = id => { if (id == null || id == ElementId.InvalidElementId) return ""; var e = document.GetElement(id); return e == null ? "" : e.Name; };
Func<Color, string> col = c => (c == null || !c.IsValid) ? "-" : (c.Red + "," + c.Green + "," + c.Blue);

// Levels
foreach (var l in new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().OrderBy(x => x.Elevation))
    sb.AppendLine("LEVEL|" + l.Id.Value + "|" + l.Name + "|" + mm(l.Elevation));

// Sheet placement map
var viewSheets = new Dictionary<long, List<string>>();
var sheets = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsTemplate).OrderBy(s => s.SheetNumber).ToList();
foreach (var s in sheets)
{
    var placed = new List<string>();
    foreach (var vid in s.GetAllPlacedViews())
    {
        var v = document.GetElement(vid) as View;
        if (v == null) continue;
        placed.Add(v.Id.Value + ":" + v.ViewType + ":" + v.Name);
        if (!viewSheets.ContainsKey(v.Id.Value)) viewSheets[v.Id.Value] = new List<string>();
        viewSheets[v.Id.Value].Add(s.SheetNumber);
    }
    sb.AppendLine("SHEET|" + s.Id.Value + "|" + s.SheetNumber + "|" + s.Name + "|" + string.Join(";", placed));
}

// Floor plans (non-template)
foreach (var v in new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>()
    .Where(v => !v.IsTemplate && v.ViewType == ViewType.FloorPlan).OrderBy(v => v.GenLevel == null ? 0 : v.GenLevel.Elevation))
{
    var lv = v.GenLevel;
    sb.AppendLine("PLAN|" + v.Id.Value + "|" + v.Name + "|" + (lv == null ? "" : lv.Id.Value + ":" + lv.Name) + "|" + v.Scale + "|" + nm(v.ViewTemplateId)
        + "|" + (viewSheets.ContainsKey(v.Id.Value) ? string.Join(";", viewSheets[v.Id.Value]) : ""));
}

// Wall types used by walls
var walls = new FilteredElementCollector(document).OfClass(typeof(Wall)).WhereElementIsNotElementType().Cast<Wall>().ToList();
foreach (var g in walls.GroupBy(w => w.GetTypeId().Value).OrderBy(g => g.Key))
{
    var wt = document.GetElement(new ElementId(g.Key)) as WallType;
    var fp = wt.get_Parameter(BuiltInParameter.FUNCTION_PARAM);
    string func = fp == null ? "" : ((WallFunction)fp.AsInteger()).ToString();
    sb.AppendLine("WALLTYPE|" + g.Key + "|" + wt.Name + "|" + wt.Kind + "|" + func + "|" + mm(wt.Width) + "|" + g.Count());
}

// Door types used by doors
var doors = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Doors).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().ToList();
foreach (var g in doors.GroupBy(d => d.GetTypeId().Value).OrderBy(g => g.Key))
{
    var fs = document.GetElement(new ElementId(g.Key)) as FamilySymbol;
    Func<BuiltInParameter, BuiltInParameter, long> dim = (a, b) => {
        var p = fs.get_Parameter(a); if (p == null || !p.HasValue) p = fs.get_Parameter(b);
        if (p == null || !p.HasValue) { var i = g.First().get_Parameter(a); if (i != null && i.HasValue) return mm(i.AsDouble()); return -1; }
        return mm(p.AsDouble()); };
    sb.AppendLine("DOORTYPE|" + g.Key + "|" + fs.FamilyName + "|" + fs.Name + "|" + dim(BuiltInParameter.DOOR_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM)
        + "|" + dim(BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.FAMILY_HEIGHT_PARAM) + "|" + g.Count());
}

// Filter rule describer
Func<ElementFilter, string> desc = null;
desc = f => {
    if (f == null) return "";
    var lf = f as LogicalAndFilter; if (lf != null) return "AND(" + string.Join(",", lf.GetFilters().Select(x => desc(x))) + ")";
    var lo = f as LogicalOrFilter; if (lo != null) return "OR(" + string.Join(",", lo.GetFilters().Select(x => desc(x))) + ")";
    var ep = f as ElementParameterFilter;
    if (ep != null) return string.Join("&", ep.GetRules().Select(r => {
        var inv = r as FilterInverseRule; string pre = ""; if (inv != null) { pre = "NOT "; r = inv.GetInnerRule(); }
        var pid = r.GetRuleParameter(); string pn = pid.Value < 0 ? ((BuiltInParameter)pid.Value).ToString() : nm(pid);
        var sr = r as FilterStringRule;
        if (sr != null) return pre + pn + " " + sr.GetEvaluator().GetType().Name.Replace("FilterString", "") + " '" + sr.RuleString + "'";
        return pre + pn + " " + r.GetType().Name; }));
    return f.GetType().Name;
};

// Filters
var filters = new FilteredElementCollector(document).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>().OrderBy(f => f.Name).ToList();
foreach (var f in filters)
    sb.AppendLine("FILTER|" + f.Id.Value + "|" + f.Name + "|" + string.Join(";", f.GetCategories().Select(c => { var cat = Category.GetCategory(document, c); return cat == null ? c.Value.ToString() : cat.Name; }))
        + "|" + desc(f.GetElementFilter()));

// View templates and their filters
foreach (var t in new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => v.IsTemplate).OrderBy(v => v.Name))
{
    sb.AppendLine("TEMPLATE|" + t.Id.Value + "|" + t.Name + "|" + t.ViewType + "|" + t.Scale);
    foreach (var fid in t.GetFilters())
    {
        var o = t.GetFilterOverrides(fid);
        sb.AppendLine("TFILTER|" + t.Id.Value + "|" + nm(fid) + "|vis=" + t.GetFilterVisibility(fid)
            + "|cutFgPat=" + nm(o.CutForegroundPatternId) + "|cutFgCol=" + col(o.CutForegroundPatternColor)
            + "|cutLineCol=" + col(o.CutLineColor) + "|projLineCol=" + col(o.ProjectionLineColor)
            + "|surfFgPat=" + nm(o.SurfaceForegroundPatternId) + "|surfFgCol=" + col(o.SurfaceForegroundPatternColor)
            + "|halftone=" + o.Halftone + "|transp=" + o.Transparency);
    }
}

// Info: solid fill pattern, counts
var solid = new FilteredElementCollector(document).OfClass(typeof(FillPatternElement)).Cast<FillPatternElement>()
    .FirstOrDefault(p => p.GetFillPattern().IsSolidFill && p.GetFillPattern().Target == FillPatternTarget.Drafting);
sb.AppendLine("INFO|solidFill=" + (solid == null ? "" : solid.Id.Value + ":" + solid.Name) + "|walls=" + walls.Count + "|doors=" + doors.Count + "|sheets=" + sheets.Count);
return sb.ToString();
