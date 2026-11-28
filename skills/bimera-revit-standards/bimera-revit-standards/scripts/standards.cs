// BIMEra Revit Standards - dry run / apply / verify (one script).
// Run with send_code_to_revit, transactionMode "none" (the script opens its own single transaction).
// parameters: "key=value" strings. Defaults below are the SKILL.md v1.1 rules; override any key per run.
//   mode=dryrun            report only, no changes (default). Re-run after apply = verify.
//   mode=apply             apply every Rename / Create / Apply template row in ONE transaction (txName), else roll back.
//   approveNewSizes=true   wall/door sizes not in refWallSizes/refDoorSizes become Rename instead of For review.
//   approveNewStoreys=true storey words not in refStoreys become Rename instead of For review.
//   solidFill=true         (default, as in both reference models) cut foreground pattern of the filter overrides = the model's solid fill.
//                          solidFill=false sets the colour only and checks no pattern.
// Output lines: MODE, ROW|Area|Id|Current|Proposed|Rule|Status, SUMMARY|Area|ok/total, COVERAGE, FINGERPRINT, APPLIED / ERROR.
// Generic: no element ids or names of a particular model. Never deletes, never changes geometry, elevations or type assignments.

var P = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
    {"mode","dryrun"}, {"txName","Apply BIMEra Standards v1.1"},
    {"template","BMR_Plan_1-100"}, {"scale","100"},
    {"extFilter","BMR_Walls-External"}, {"intFilter","BMR_Walls-Internal"},
    {"extToken","_EXT_"}, {"intToken","_INT_"},
    {"extColor","28,98,194"}, {"intColor","160,160,160"},
    {"solidFill","true"}, {"approveNewSizes","false"}, {"approveNewStoreys","false"},
    {"refWallSizes","EXT_230,INT_115,INT_150"}, {"refDoorSizes","SGL_900x2100,DBL_1800x2100"},
    {"refStoreys","Ground,First"},
    {"storeyWords","Ground,First,Second,Third,Fourth,Fifth,Sixth,Seventh,Eighth,Ninth,Tenth"},
    {"materials","Brick,Block,Concrete,Stone,Timber,Steel,Glass,Plaster,Gypsum,Stud"},
    {"extMaterial","Brick"}, {"intMaterial","Block"},
    {"roofCode","LRF"}, {"roofWord","Roof"}, {"roofSheetName","Roof Plan"}, {"sheetSuffix"," Floor Plan"},
    {"sheetPrefix","A-"}, {"sheetStart","101"}, {"tmpPrefix","BMRTMP-"}
};
if (parameters != null) foreach (var o in parameters) { if (o == null) continue; var s = o.ToString(); int k = s.IndexOf('='); if (k > 0) P[s.Substring(0, k).Trim()] = s.Substring(k + 1).Trim(); }
Func<string, bool> B = k => { var v = P[k].ToLowerInvariant(); return v == "true" || v == "1" || v == "yes"; };
Func<string, List<string>> L = k => P[k].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).ToList();
Func<string, Color> C = k => { var a = L(k).Select(int.Parse).ToArray(); return new Color((byte)a[0], (byte)a[1], (byte)a[2]); };
Func<double, long> mm = v => (long)Math.Round(UnitUtils.ConvertFromInternalUnits(v, UnitTypeId.Millimeters));
Func<string, string, bool> has = (s, w) => s != null && System.Text.RegularExpressions.Regex.IsMatch(s,
    "(?<![A-Za-z])" + System.Text.RegularExpressions.Regex.Escape(w) + "(?![A-Za-z])", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
Func<Color, string> cs = c => (c == null || !c.IsValid) ? "none" : (c.Red + "," + c.Green + "," + c.Blue);
bool apply = P["mode"].Equals("apply", StringComparison.OrdinalIgnoreCase);
int scale = int.Parse(P["scale"]);
string tplName = P["template"];
string RV = "For review";

var rows = new List<string[]>();             // Area, Id, Current, Proposed, Rule, Status
var renames = new List<object[]>();          // Element, newValue, group(1 wall,2 door,3 level,4 plan,5 sheetNo,6 sheetName), rowIndex
Func<string, string, string, string, string, string, int> row = (a, id, cur, pro, rule, st) => { rows.Add(new[] { a, id, cur, pro, rule, st }); return rows.Count - 1; };
Action<Element, string, int, int> ren = (e, v, g, ri) => renames.Add(new object[] { e, v, g, ri });

// ---------- filters ----------
var allFilters = new FilteredElementCollector(document).OfClass(typeof(ParameterFilterElement)).Cast<ParameterFilterElement>().ToList();
var fdefs = new List<string[]> { new[] { "ext", P["extFilter"], P["extToken"], "extColor" }, new[] { "int", P["intFilter"], P["intToken"], "intColor" } };
var filtersToCreate = new List<string[]>();
var filterIds = new Dictionary<string, ElementId>();
bool filtersUsable = true;
foreach (var fd in fdefs)
{
    var f = allFilters.FirstOrDefault(x => x.Name == fd[1]);
    string want = "Walls; Type Name contains '" + fd[2] + "'";
    if (f == null) { row("Filter", "-", "(missing)", fd[1] + ": " + want, "BMR_{Category}-{Qualifier}; rule", "Create"); filtersToCreate.Add(fd); continue; }
    filterIds[fd[0]] = f.Id;
    var cats = f.GetCategories();
    bool catOk = cats.Count == 1 && cats.First().Value == (long)BuiltInCategory.OST_Walls;
    var ef = f.GetElementFilter();
    var la = ef as LogicalAndFilter;
    if (la != null && la.GetFilters().Count == 1) ef = la.GetFilters()[0];
    var ep = ef as ElementParameterFilter;
    bool ruleOk = false; string ruleTxt = ef == null ? "no rule" : ef.GetType().Name;
    if (ep != null && ep.GetRules().Count == 1)
    {
        var sr = ep.GetRules()[0] as FilterStringRule;
        if (sr != null)
        {
            long pid = sr.GetRuleParameter().Value;
            ruleTxt = ((BuiltInParameter)pid) + " " + sr.GetEvaluator().GetType().Name + " '" + sr.RuleString + "'";
            ruleOk = (pid == (long)BuiltInParameter.SYMBOL_NAME_PARAM || pid == (long)BuiltInParameter.ALL_MODEL_TYPE_NAME)
                     && sr.GetEvaluator() is FilterStringContains && sr.RuleString == fd[2];
        }
    }
    bool ok = catOk && ruleOk;
    if (!ok) filtersUsable = false;
    row("Filter", f.Id.Value.ToString(), fd[1] + ": " + (catOk ? "Walls" : "other categories") + "; " + ruleTxt, fd[1] + ": " + want,
        "Filter rule" + (ok ? "" : " - differs, not overwritten"), ok ? "OK" : RV);
}

// ---------- view template ----------
var tpl = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => v.IsTemplate && v.Name == tplName);
bool createTpl = false, tplUsable = true;
if (tpl == null)
{
    createTpl = filtersUsable; tplUsable = filtersUsable;
    row("View template", "-", "(missing)", tplName + ": Floor Plan 1:" + scale + " + " + P["extFilter"] + ", " + P["intFilter"], "BMR_{View kind}_1-{scale}",
        filtersUsable ? "Create" : RV);
    foreach (var fd in fdefs)
        row("Filter graphics", "-", "(missing)", fd[1] + " visible, cut fg colour " + P[fd[3]] + (B("solidFill") ? ", solid fill" : ", pattern not set"),
            "Filter graphics" + (B("solidFill") ? " (solid fill approved)" : " - solid fill not approved"), filtersUsable ? "Create" : RV);
}
else
{
    var d = new List<string>();
    if (tpl.ViewType != ViewType.FloorPlan) d.Add("view type " + tpl.ViewType);
    if (tpl.Scale != scale) d.Add("scale 1:" + tpl.Scale);
    row("View template", tpl.Id.Value.ToString(), tplName + " " + tpl.ViewType + " 1:" + tpl.Scale, tplName + ": Floor Plan 1:" + scale,
        "BMR_{View kind}_1-{scale}" + (d.Count > 0 ? " - differs: " + string.Join(", ", d) : ""), d.Count == 0 ? "OK" : RV);
    if (d.Count > 0) tplUsable = false;
    foreach (var fd in fdefs)
    {
        var gd = new List<string>(); string cur = "(not in template)";
        ElementId fid = filterIds.ContainsKey(fd[0]) ? filterIds[fd[0]] : null;
        if (fid == null || !tpl.GetFilters().Contains(fid)) gd.Add("filter not in template");
        else
        {
            var o = tpl.GetFilterOverrides(fid);
            var pat = document.GetElement(o.CutForegroundPatternId) as FillPatternElement;
            cur = "vis=" + tpl.GetFilterVisibility(fid) + ", cut fg " + cs(o.CutForegroundPatternColor) + ", pattern " + (pat == null ? "none" : pat.Name);
            if (!tpl.GetFilterVisibility(fid)) gd.Add("hidden");
            if (cs(o.CutForegroundPatternColor) != P[fd[3]].Replace(" ", "")) gd.Add("colour");
            if (B("solidFill") && (pat == null || !pat.GetFillPattern().IsSolidFill)) gd.Add("not solid fill");
            if (o.CutLineColor.IsValid || o.ProjectionLineColor.IsValid || o.Halftone || o.Transparency != 0) gd.Add("extra overrides");
        }
        if (gd.Count > 0) tplUsable = false;
        row("Filter graphics", tpl.Id.Value.ToString(), fd[1] + ": " + cur, fd[1] + " visible, cut fg colour " + P[fd[3]],
            "Filter graphics" + (gd.Count > 0 ? " - differs: " + string.Join(", ", gd) : ""), gd.Count == 0 ? "OK" : RV);
    }
}

// ---------- levels ----------
var levels = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().OrderBy(l => l.Elevation).ToList();
var words = L("storeyWords"); var refStoreys = L("refStoreys");
int g0 = levels.FindIndex(l => mm(l.Elevation) == 0);
if (g0 < 0) g0 = levels.FindIndex(l => has(l.Name, words[0]));
var lvCode = new Dictionary<long, string>(); var lvWord = new Dictionary<long, string>(); var lvIdx = new Dictionary<long, int>();
int maxN = -1; long roofId = -1;
for (int i = 0; i < levels.Count; i++)
{
    var l = levels[i]; string pro = "", rule = "L{NN} - {Name}", st = null;
    bool roof = has(l.Name, P["roofWord"]);
    if (roof && i == levels.Count - 1) { pro = P["roofCode"] + " - " + P["roofWord"]; rule = "Roof exception"; roofId = l.Id.Value; }
    else if (roof) { st = RV; rule += " - roof-named level is not the top level"; }
    else if (g0 < 0 || i < g0) { st = RV; rule += " - no ground level / below ground"; }
    else
    {
        int n = i - g0;
        if (n >= words.Count) { st = RV; rule += " - no storey word for storey " + n; }
        else
        {
            pro = "L" + n.ToString("00") + " - " + words[n];
            if (!refStoreys.Contains(words[n])) { if (B("approveNewStoreys")) rule += " (new storey word, approved)"; else { st = RV; rule += " - storey word not in reference models"; } }
            if (st == null) { lvIdx[l.Id.Value] = n; lvWord[l.Id.Value] = words[n]; lvCode[l.Id.Value] = "L" + n.ToString("00"); maxN = Math.Max(maxN, n); }
        }
    }
    if (roofId == l.Id.Value) { lvCode[l.Id.Value] = P["roofCode"]; }
    if (st == null) st = l.Name == pro ? "OK" : "Rename";
    int ri = row("Level name", l.Id.Value.ToString(), l.Name + " (" + mm(l.Elevation) + " mm)", pro, rule, st);
    if (st == "Rename") ren(l, pro, 3, ri);
}
if (roofId >= 0) lvIdx[roofId] = maxN + 1;

// ---------- floor plans ----------
var plans = new FilteredElementCollector(document).OfClass(typeof(ViewPlan)).Cast<ViewPlan>()
    .Where(v => !v.IsTemplate && v.ViewType == ViewType.FloorPlan).OrderBy(v => v.GenLevel == null ? 0 : v.GenLevel.Elevation).ToList();
var perLevel = plans.GroupBy(p => p.GenLevel == null ? -1 : p.GenLevel.Id.Value).ToDictionary(g => g.Key, g => g.Count());
var applyPlans = new List<ViewPlan>();
foreach (var p in plans)
{
    long lid = p.GenLevel == null ? -1 : p.GenLevel.Id.Value;
    int sc = tplUsable ? scale : p.Scale;
    string pro = "", rule = "{Level code} - FP - 1-{scale}", st;
    if (!lvCode.ContainsKey(lid)) { st = RV; rule += " - level not mapped"; }
    else if (perLevel[lid] > 1) { st = RV; rule += " - several floor plans on one level"; }
    else { pro = lvCode[lid] + " - FP - 1-" + sc; st = p.Name == pro ? "OK" : "Rename"; }
    int ri = row("Floor plan name", p.Id.Value.ToString(), p.Name, pro, rule, st);
    if (st == "Rename") ren(p, pro, 4, ri);
    var curT = document.GetElement(p.ViewTemplateId);
    string curTn = curT == null ? "(none)" : curT.Name;
    string tst = curTn == tplName ? "OK" : (tplUsable ? "Apply template" : RV);
    row("Floor plan template", p.Id.Value.ToString(), curTn, tplName, "Floor plan template", tst);
    if (tst == "Apply template") applyPlans.Add(p);
}

// ---------- sheets ----------
var sheets = new FilteredElementCollector(document).OfClass(typeof(ViewSheet)).Cast<ViewSheet>().Where(s => !s.IsTemplate).OrderBy(s => s.SheetNumber).ToList();
var onSheet = new HashSet<long>();
var sheetTargets = new List<object[]>();   // sheet, number, name
foreach (var s in sheets)
{
    var fps = s.GetAllPlacedViews().Select(id => document.GetElement(id) as ViewPlan).Where(v => v != null && !v.IsTemplate && v.ViewType == ViewType.FloorPlan).ToList();
    foreach (var v in fps) onSheet.Add(v.Id.Value);
    string sid = s.Id.Value.ToString();
    if (fps.Count != 1)
    {
        row("Sheet content", sid, s.SheetNumber + " holds " + fps.Count + " floor plans", "one floor plan", "One floor plan per sheet", RV);
        row("Sheet number", sid, s.SheetNumber, "", "A-{101 + storey index} - sheet content not one plan", RV);
        row("Sheet name", sid, s.Name, "", "<Storey word> Floor Plan - sheet content not one plan", RV);
        continue;
    }
    long lid = fps[0].GenLevel == null ? -1 : fps[0].GenLevel.Id.Value;
    if (!lvCode.ContainsKey(lid) || !lvIdx.ContainsKey(lid))
    {
        row("Sheet content", sid, s.SheetNumber + " holds " + fps[0].Name, "plan on a mapped level", "Sheet content - level not mapped", RV);
        row("Sheet number", sid, s.SheetNumber, "", "level not mapped", RV);
        row("Sheet name", sid, s.Name, "", "level not mapped", RV);
        continue;
    }
    string num = P["sheetPrefix"] + (int.Parse(P["sheetStart"]) + lvIdx[lid]);
    string name = lid == roofId ? P["roofSheetName"] : lvWord[lid] + P["sheetSuffix"];
    sheetTargets.Add(new object[] { s, num, name, fps[0] });
}
var dupNums = new HashSet<string>(sheetTargets.GroupBy(t => (string)t[1]).Where(g => g.Count() > 1).Select(g => g.Key));
foreach (var t in sheetTargets)
{
    var s = (ViewSheet)t[0]; string sid = s.Id.Value.ToString(); bool dup = dupNums.Contains((string)t[1]);
    row("Sheet content", sid, s.SheetNumber + " holds " + ((View)t[3]).Name, "one floor plan, number matches level", "Sheet content" + (dup ? " - several sheets for one level" : ""), dup ? RV : "OK");
    string st = dup ? RV : (s.SheetNumber == (string)t[1] ? "OK" : "Rename");
    int ri = row("Sheet number", sid, s.SheetNumber, (string)t[1], "A-{101 + storey index}, roof last", st);
    if (st == "Rename") ren(s, (string)t[1], 5, ri);
    st = dup ? RV : (s.Name == (string)t[2] ? "OK" : "Rename");
    ri = row("Sheet name", sid, s.Name, (string)t[2], "<Storey word> Floor Plan; roof = " + P["roofSheetName"], st);
    if (st == "Rename") ren(s, (string)t[2], 6, ri);
}
foreach (var p in plans.Where(p => !onSheet.Contains(p.Id.Value)))
    row("Sheet content", p.Id.Value.ToString(), p.Name + " is on no sheet", "on one sheet", "Report only; sheets are not created", RV);

// ---------- wall types (used) ----------
var walls = new FilteredElementCollector(document).OfClass(typeof(Wall)).WhereElementIsNotElementType().Cast<Wall>().ToList();
var refWall = L("refWallSizes"); var mats = L("materials");
var wallProps = new List<object[]>();   // type, proposed, rule, status
foreach (var g in walls.GroupBy(w => w.GetTypeId().Value).OrderBy(g => g.Key))
{
    var wt = document.GetElement(new ElementId(g.Key)) as WallType;
    string rule = "BMR_WL_{EXT/INT}_{thickness}_{Material}", st = null, pro = "";
    var fp = wt.get_Parameter(BuiltInParameter.FUNCTION_PARAM);
    var func = fp == null ? (WallFunction)(-1) : (WallFunction)fp.AsInteger();
    string ei = func == WallFunction.Exterior ? "EXT" : (func == WallFunction.Interior ? "INT" : null);
    if (wt.Kind != WallKind.Basic) { st = RV; rule += " - " + wt.Kind + " wall: no pattern"; }
    else if (ei == null) { st = RV; rule += " - Function " + func + ": no pattern"; }
    else
    {
        long t = mm(wt.Width);
        string mat = mats.FirstOrDefault(m => has(wt.Name, m)) ?? (ei == "EXT" ? P["extMaterial"] : P["intMaterial"]);
        pro = "BMR_WL_" + ei + "_" + t + "_" + mat;
        if (!refWall.Contains(ei + "_" + t)) { if (B("approveNewSizes")) rule += " (new size, approved)"; else { st = RV; rule += " - size not in reference models"; } }
    }
    wallProps.Add(new object[] { wt, pro, rule + " [" + g.Count() + " walls, " + (ei ?? func.ToString()) + ", " + mm(wt.Width) + " mm]", st });
}
var dupW = new HashSet<string>(wallProps.Where(x => (string)x[1] != "").GroupBy(x => (string)x[1]).Where(g => g.Count() > 1).Select(g => g.Key));
foreach (var x in wallProps)
{
    var wt = (WallType)x[0]; string pro = (string)x[1], rule = (string)x[2], st = (string)x[3];
    if (dupW.Contains(pro)) { st = RV; rule += " - same name as another used type; not merged"; }
    if (st == null) st = wt.Name == pro ? "OK" : "Rename";
    int ri = row("Wall type name", wt.Id.Value.ToString(), wt.Name, pro, rule, st);
    if (st == "Rename") ren(wt, pro, 1, ri);
}

// ---------- door types (used) ----------
var doors = new FilteredElementCollector(document).OfCategory(BuiltInCategory.OST_Doors).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>().ToList();
var refDoor = L("refDoorSizes");
var doorProps = new List<object[]>();
foreach (var g in doors.GroupBy(d => d.GetTypeId().Value).OrderBy(g => g.Key))
{
    var fs = document.GetElement(new ElementId(g.Key)) as FamilySymbol;
    Func<BuiltInParameter, BuiltInParameter, long> dim = (a, b) => {
        var p = fs.get_Parameter(a); if (p == null || !p.HasValue) p = fs.get_Parameter(b);
        if (p == null || !p.HasValue) { var ip = g.First().get_Parameter(a); return (ip != null && ip.HasValue) ? mm(ip.AsDouble()) : -1; }
        return mm(p.AsDouble()); };
    long W = dim(BuiltInParameter.DOOR_WIDTH, BuiltInParameter.FAMILY_WIDTH_PARAM), H = dim(BuiltInParameter.DOOR_HEIGHT, BuiltInParameter.FAMILY_HEIGHT_PARAM);
    string size = W + "x" + H, fam = fs.FamilyName, rule = "BMR_DR_{SGL/DBL}_{W}x{H}", st = null, k = null;
    bool tD = has(fs.Name, "Double") || has(fs.Name, "DBL"), tS = has(fs.Name, "Single") || has(fs.Name, "SGL");
    bool fD = has(fam, "Double") || has(fam, "DBL"), fS = has(fam, "Single") || has(fam, "SGL");
    if (W <= 0 || H <= 0) { st = RV; rule += " - width/height not found"; }
    else if (fD && !tS) k = "DBL";
    else if (tD && !tS) { k = "DBL"; if (fS && !refDoor.Contains("DBL_" + size)) { st = RV; rule += " - double type in a single family, not the reference double type"; } else if (fS) rule += " (double-door exception)"; }
    else if (tS && !tD) k = "SGL";
    else if (fS && !tD && !refDoor.Contains("DBL_" + size)) k = "SGL";
    else { st = RV; rule += " - SGL/DBL unclear"; }
    string pro = k == null ? "" : "BMR_DR_" + k + "_" + size;
    if (k != null && st == null && !refDoor.Contains(k + "_" + size)) { if (B("approveNewSizes")) rule += " (new size, approved)"; else { st = RV; rule += " - size not in reference models"; } }
    doorProps.Add(new object[] { fs, pro, rule + " [" + g.Count() + " doors, family " + fam + "]", st });
}
var dupD = new HashSet<string>(doorProps.Where(x => (string)x[1] != "").GroupBy(x => ((FamilySymbol)x[0]).FamilyName + "|" + (string)x[1]).Where(g => g.Count() > 1).Select(g => g.Key));
foreach (var x in doorProps)
{
    var fs = (FamilySymbol)x[0]; string pro = (string)x[1], rule = (string)x[2], st = (string)x[3];
    if (dupD.Contains(fs.FamilyName + "|" + pro)) { st = RV; rule += " - same name as another used type; not merged"; }
    if (st == null) st = fs.Name == pro ? "OK" : "Rename";
    int ri = row("Door type name", fs.Id.Value.ToString(), fs.FamilyName + ": " + fs.Name, pro, rule, st);
    if (st == "Rename") ren(fs, pro, 2, ri);
}

// ---------- name clashes with elements that keep their name ----------
Func<int, Element, string> key = (grp, e) => (grp == 2 ? ((FamilySymbol)e).FamilyName + "|" : "") + (grp == 5 ? ((ViewSheet)e).SheetNumber : e.Name);
Func<int, IEnumerable<Element>> pool = grp =>
    grp == 1 ? new FilteredElementCollector(document).OfClass(typeof(WallType)).ToElements() :
    grp == 2 ? new FilteredElementCollector(document).OfClass(typeof(FamilySymbol)).OfCategory(BuiltInCategory.OST_Doors).ToElements() :
    grp == 3 ? levels.Cast<Element>() :
    grp == 4 ? new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().Where(v => v.ViewType == ViewType.FloorPlan).Cast<Element>() :
    grp == 5 ? sheets.Cast<Element>() : new List<Element>();
for (int grp = 1; grp <= 5; grp++)
{
    var rs = renames.Where(r => (int)r[2] == grp).ToList();
    var ids = new HashSet<long>(rs.Select(r => ((Element)r[0]).Id.Value));
    var staying = new HashSet<string>(pool(grp).Where(e => !ids.Contains(e.Id.Value)).Select(e => key(grp, e)));
    var targets = rs.Select(r => (grp == 2 ? ((FamilySymbol)r[0]).FamilyName + "|" : "") + (string)r[1]).ToList();
    for (int i = 0; i < rs.Count; i++)
        if (staying.Contains(targets[i]) || targets.Count(t => t == targets[i]) > 1)
        {
            var rw = rows[(int)rs[i][3]]; rw[5] = RV; rw[4] += " - name clash with an existing element";
            renames.Remove(rs[i]);
        }
}

// ---------- fingerprint (elevations, type assignments, locations) ----------
var fpList = new List<string>();
foreach (var l in levels) fpList.Add("L" + l.Id.Value + ":" + Math.Round(l.Elevation, 6));
foreach (var w in walls) { var lc = w.Location as LocationCurve; fpList.Add("W" + w.Id.Value + ":" + w.GetTypeId().Value + ":" + (lc == null ? "" : lc.Curve.GetEndPoint(0) + "" + lc.Curve.GetEndPoint(1))); }
foreach (var d in doors) { var lp = d.Location as LocationPoint; fpList.Add("D" + d.Id.Value + ":" + d.GetTypeId().Value + ":" + (lp == null ? "" : lp.Point.ToString()) + ":" + (d.Host == null ? "" : d.Host.Id.Value.ToString())); }
fpList.Sort(StringComparer.Ordinal);
string fpHash;
using (var sha = System.Security.Cryptography.SHA256.Create())
    fpHash = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(string.Join("\n", fpList)))).Replace("-", "").Substring(0, 16);

// ---------- apply (one transaction) ----------
var outp = new System.Text.StringBuilder();
outp.AppendLine("MODE|" + (apply ? "apply" : "dryrun"));
if (apply)
{
    int n = rows.Count(r => r[5] == "Rename" || r[5] == "Create" || r[5] == "Apply template");
    if (n == 0) outp.AppendLine("APPLIED|0|nothing to apply");
    else
    {
        ElementId solidId = ElementId.InvalidElementId;
        if (B("solidFill"))
        {
            var solid = new FilteredElementCollector(document).OfClass(typeof(FillPatternElement)).Cast<FillPatternElement>()
                .FirstOrDefault(p => p.GetFillPattern().IsSolidFill && p.GetFillPattern().Target == FillPatternTarget.Drafting);
            if (solid == null) return "ERROR|no solid fill pattern in the model; nothing changed";
            solidId = solid.Id;
        }
        using (var t = new Transaction(document, P["txName"]))
        {
            t.Start();
            try
            {
                // 1. filters
                foreach (var fd in filtersToCreate)
                {
                    var rule = ParameterFilterRuleFactory.CreateContainsRule(new ElementId(BuiltInParameter.SYMBOL_NAME_PARAM), fd[2]);
                    var pfe = ParameterFilterElement.Create(document, fd[1], new List<ElementId> { new ElementId(BuiltInCategory.OST_Walls) }, new ElementParameterFilter(rule));
                    filterIds[fd[0]] = pfe.Id;
                }
                // 2. template, then apply to plans
                ElementId tplId = tpl == null ? ElementId.InvalidElementId : tpl.Id;
                if (createTpl)
                {
                    if (plans.Count == 0) throw new Exception("no floor plan to build the template from");
                    var nt = plans[0].CreateViewTemplate();
                    nt.Name = tplName;
                    nt.Scale = scale;
                    foreach (var fid in nt.GetFilters().ToList()) nt.RemoveFilter(fid);
                    foreach (var fd in fdefs)
                    {
                        var fid = filterIds[fd[0]];
                        nt.AddFilter(fid);
                        nt.SetFilterVisibility(fid, true);
                        var o = new OverrideGraphicSettings();
                        o.SetCutForegroundPatternColor(C(fd[3]));
                        if (solidId != ElementId.InvalidElementId) { o.SetCutForegroundPatternId(solidId); o.SetCutForegroundPatternVisible(true); }
                        nt.SetFilterOverrides(fid, o);
                    }
                    nt.SetNonControlledTemplateParameterIds(new List<ElementId>());
                    tplId = nt.Id;
                }
                foreach (var p in applyPlans) p.ViewTemplateId = tplId;
                // 3-4. renames in skill order, two passes per group (temporary unique value first)
                foreach (int grp in new[] { 1, 2, 3, 4, 5, 6 })
                {
                    var rs = renames.Where(r => (int)r[2] == grp).ToList();
                    if (grp == 6) { foreach (var r in rs) ((ViewSheet)r[0]).Name = (string)r[1]; continue; }
                    foreach (var r in rs) { var e = (Element)r[0]; string tmp = P["tmpPrefix"] + e.Id.Value; if (grp == 5) ((ViewSheet)e).SheetNumber = tmp; else e.Name = tmp; }
                    foreach (var r in rs) { var e = (Element)r[0]; if (grp == 5) ((ViewSheet)e).SheetNumber = (string)r[1]; else e.Name = (string)r[1]; }
                }
                var ts = t.Commit();
                if (ts != TransactionStatus.Committed) return "ERROR|transaction " + ts + "; nothing changed";
                outp.AppendLine("APPLIED|" + n + "|transaction '" + P["txName"] + "' committed (one Undo reverts it); model not saved");
            }
            catch (Exception ex)
            {
                if (t.GetStatus() == TransactionStatus.Started) t.RollBack();
                return "ERROR|" + ex.GetType().Name + ": " + ex.Message + "|rolled back, nothing changed";
            }
        }
    }
}

// ---------- report ----------
var order = new List<string> { "Level name", "Floor plan name", "Floor plan template", "Sheet number", "Sheet name", "Sheet content", "Wall type name", "Door type name", "View template", "Filter", "Filter graphics" };
foreach (var r in rows.OrderBy(r => order.IndexOf(r[0]))) outp.AppendLine("ROW|" + string.Join("|", r));
foreach (var a in order)
{
    var ar = rows.Where(r => r[0] == a).ToList();
    if (ar.Count > 0) outp.AppendLine("SUMMARY|" + a + "|" + ar.Count(r => r[5] == "OK") + "/" + ar.Count);
}
var usedWt = walls.Select(w => document.GetElement(w.GetTypeId()) as WallType).Where(w => w != null && w.Kind == WallKind.Basic).GroupBy(w => w.Id.Value).Select(g => g.First()).ToList();
outp.AppendLine("COVERAGE|used basic wall types under exactly one BMR filter (current names)|" + usedWt.Count(w => (w.Name.Contains(P["extToken"]) ? 1 : 0) + (w.Name.Contains(P["intToken"]) ? 1 : 0) == 1) + "/" + usedWt.Count);
outp.AppendLine("FINGERPRINT|" + fpHash + "|levels=" + levels.Count + " walls=" + walls.Count + " doors=" + doors.Count + " (" + (apply ? "taken before apply" : "current") + ")");
var tpNow = new FilteredElementCollector(document).OfClass(typeof(View)).Cast<View>().FirstOrDefault(v => v.IsTemplate && v.Name == tplName);
if (tpNow != null) outp.AppendLine("TPLINFO|" + tplName + "|detail=" + tpNow.DetailLevel + "|nonControlled=" + tpNow.GetNonControlledTemplateParameterIds().Count + "|filters=" + string.Join("+", tpNow.GetFilters().Select(id => document.GetElement(id).Name)));
outp.AppendLine("MODIFIED|" + document.IsModified + " (model is never saved by this script)");
return outp.ToString();
