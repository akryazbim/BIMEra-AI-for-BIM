using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Visual;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Events;

namespace BIMEra.MaskModel
{
    /// <summary>
    /// Makes a detached copy of a model in which the chosen data is replaced by codes ("Room 012"). It works on
    /// a temporary copy of the saved file, so the real model is never changed. Element ids stay the same.
    /// </summary>
    internal sealed class ModelMasker
    {
        private readonly MaskOptions _o;
        private readonly MaskNames _names;
        private readonly Action<string> _progress;
        private Document _doc;
        private List<Regex> _words;
        private readonly HashSet<string> _keptNames = new HashSet<string>(); // type and family names left as they are

        public readonly SortedDictionary<string, int> Counts = new SortedDictionary<string, int>();
        public readonly List<string> Notes = new List<string>();
        /// <summary>Places where a masked value could still be read.</summary>
        public readonly List<string> Leftovers = new List<string>();

        public ModelMasker(MaskOptions options, MaskNames names, Action<string> progress) { _o = options; _names = names; _progress = progress; }

        private static readonly Regex Email = new Regex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}");
        private static readonly Regex Link = new Regex(@"\b(?:https?://|www\.)[^\s""'<>]+", RegexOptions.IgnoreCase);
        private static readonly Regex ByField = new Regex(@"\bby$", RegexOptions.IgnoreCase);

        // ---------- the whole job ----------

        public void Run(UIApplication app, string source, string target)
        {
            // A new, neutral name: the copy's file name can stay readable inside the model.
            string folder = Path.Combine(Path.GetTempPath(), "BIMEraMask-" + Guid.NewGuid().ToString("N")), temp = Path.Combine(folder, "Masked model.rvt");
            Directory.CreateDirectory(folder);
            EventHandler<DialogBoxShowingEventArgs> dialogs = (s, e) =>
            {
                if (e.DialogId == "TaskDialog_Unresolved_References") e.OverrideResult(1002); // ignore and continue
            };
            app.DialogBoxShowing += dialogs;
            try
            {
                Step("Copying the saved model…");
                using (var from = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var to = File.Create(temp)) from.CopyTo(to);

                Step("Opening the copy…");
                bool workshared = BasicFileInfo.Extract(temp).IsWorkshared;
                var open = new OpenOptions();
                if (workshared)
                {
                    open.DetachFromCentralOption = DetachFromCentralOption.DetachAndPreserveWorksets;
                    open.SetOpenWorksetsConfiguration(new WorksetConfiguration(WorksetConfigurationOption.OpenAllWorksets));
                }
                _doc = app.Application.OpenDocumentFile(ModelPathUtils.ConvertUserVisiblePathToModelPath(temp), open);
                MaskAll();
                Check();

                Step("Saving the masked copy…");
                var save = new SaveAsOptions { OverwriteExistingFile = true, Compact = true, MaximumBackups = 1 };
                if (_doc.IsWorkshared) save.SetWorksharingOptions(new WorksharingSaveAsOptions { SaveAsCentral = true });
                if (!_names.Copies.Any(c => MaskNames.Same(c, target))) _names.Copies.Add(target);
                _names.Save(); // before the copy exists: a masked copy without its list would be useless
                _doc.SaveAs(target, save);
            }
            finally
            {
                try { if (_doc != null && _doc.IsValidObject) _doc.Close(false); } catch { }
                app.DialogBoxShowing -= dialogs;
                try { Directory.Delete(folder, true); } catch { }
            }
        }

        /// <summary>
        /// The element's parameters. Revit itself crashes (it reads freed memory) on those of some internal records,
        /// such as "Copy/Monitor Options" next to a linked model, so records without a class and category are left alone.
        /// </summary>
        internal static IEnumerable<Parameter> Fields(Element el) =>
            el.GetType() == typeof(Element) && el.Category == null ? Enumerable.Empty<Parameter>() : el.Parameters.Cast<Parameter>();

        private void Step(string text) => _progress(text);
        private void Count(string what, int n = 1) { if (n <= 0) return; Counts.TryGetValue(what, out int c); Counts[what] = c + n; }

        private sealed class Edit
        {
            public Element Element; public Definition Parameter; public string Kind; public string What; public Action Do;
        }

        private void MaskAll()
        {
            BuildWords();
            if (_o.RemoveLinks) RemoveLinks();
            if (_o.Images) RemoveImages();
            if (_o.Names) { RemoveAnalysis(); Count("Print sets removed", Delete(Ids(typeof(ViewSheetSet)).ToList())); } // print sets can't be renamed
            _groups = new FilteredElementCollector(_doc).OfClass(typeof(Autodesk.Revit.DB.Group)).GetElementCount();
            AnnotationFamilies();

            Step("Reading the model…");
            var elements = new FilteredElementCollector(_doc).WhereElementIsNotElementType().ToElements()
                .Concat(new FilteredElementCollector(_doc).WhereElementIsElementType().ToElements()).ToList();
            var parameters = CollectParameters(elements);
            var named = CollectNames(elements);

            Step($"Masking {named.Count:N0} names…");
            Apply(named);
            Step($"Masking {parameters.Count:N0} values…");
            Apply(parameters);
            Step("Masking text on drawings…");
            Apply(CollectTexts(elements));
            Step("Masking schedules and filters…");
            Apply(CollectFilters(elements));
            if (_doc.IsWorkshared) Worksets();
            if (_o.Location) Location();
            if (_o.Images) TexturePaths(elements);
            Notice(elements);
        }

        // ---------- values ----------

        /// <summary>Listed words, plus the project's own name, client and address wherever they are repeated.</summary>
        private void BuildWords()
        {
            var words = _o.Words.Select(w => w.Trim()).Where(w => w.Length > 0).ToList();
            var typed = new HashSet<string>(words, StringComparer.OrdinalIgnoreCase);
            if (_o.ProjectInfo)
                foreach (Parameter p in _doc.ProjectInformation.Parameters)
                    if (p.StorageType == StorageType.String && FieldNames.ProjectInfoFields.Contains(p.Definition.Name))
                    {
                        var v = p.AsString()?.Trim();
                        if (v != null && v.Length >= 4 && v.Length <= 80 && Regex.IsMatch(v, @"\p{L}{2}|\d{4}") && !v.Contains("\n") && !IsPlaceholder(v)) words.Add(v);
                    }
            _words = words.Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(w => w.Length)
                .Select(w => WordPattern(w, typed.Contains(w))).ToList();
        }

        /// <summary>
        /// A word the person typed is found anywhere, also in "Cover_Acme" and "AcmeTower2" (digits after it go along, so the
        /// code stays readable for Run Script). Short words, and values from the project information, only stand on their own.
        /// </summary>
        internal static Regex WordPattern(string word, bool typed) => new Regex(
            typed && word.Length >= 4 ? Regex.Escape(word) + @"\d*" : @"(?<![\p{L}\d])" + Regex.Escape(word) + @"(?![\p{L}\d])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Revit's own template texts say nothing about the project, and masking them as words would hit ordinary text.</summary>
        private static bool IsPlaceholder(string v) =>
            v.StartsWith("Enter ", StringComparison.OrdinalIgnoreCase) || new[] { "Project Name", "Project Number", "Project Status", "Owner", "Author", "Issue Date" }.Contains(v, StringComparer.OrdinalIgnoreCase);

        /// <summary>Text that isn't masked as a whole: only listed words, e-mails and links in it.</summary>
        private string Partly(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            foreach (var w in _words) text = w.Replace(text, m => _names.Code("Word", m.Value));
            if (_o.Emails) text = Email.Replace(text, m => _names.Code("Email", m.Value));
            if (_o.Images) text = Link.Replace(text, m => _names.Code("Link", m.Value));
            return text;
        }

        private string Mask(string kind, string text) => kind == null ? Partly(text) : _names.Code(kind, text);

        // Codes from public standards: useful to the AI and not about the project. By name, because Revit 2026 renamed some.
        private static bool IsStandard(BuiltInParameter bip) => Regex.IsMatch(bip.ToString(), "UNIFORMAT|OMNICLASS|CLASSIFICATION|^KEYNOTE_PARAM$|^IFC_");

        private List<Edit> CollectParameters(List<Element> elements)
        {
            var picked = new HashSet<string>(_o.Parameters);
            var list = new List<Edit>();
            foreach (var el in elements)
            {
                if (el is RevitLinkType || el is RevitLinkInstance) continue;
                bool info = el is ProjectInfo;
                foreach (var p in Fields(el))
                {
                    try
                    {
                        var name = p.Definition?.Name;
                        if (name == null) continue;
                        bool isPicked = picked.Contains(name);
                        if (p.StorageType != StorageType.String)
                        {
                            if (!isPicked || !p.HasValue) continue;
                            if (p.IsReadOnly) { _calculated++; continue; }
                            var def = p.Definition;
                            if (p.StorageType == StorageType.Double) list.Add(new Edit { Element = el, What = "Chosen parameters", Do = () => el.get_Parameter(def).Set(0.0) });
                            else if (p.StorageType == StorageType.Integer) list.Add(new Edit { Element = el, What = "Chosen parameters", Do = () => el.get_Parameter(def).Set(0) });
                            continue;
                        }
                        var value = p.AsString();
                        if (string.IsNullOrWhiteSpace(value)) continue;
                        _names.InUse.Add(value);
                        if (p.IsReadOnly) { if (isPicked) _calculated++; continue; }
                        var bip = (p.Definition as InternalDefinition)?.BuiltInParameter ?? BuiltInParameter.INVALID;
                        if (IsName(el, bip)) continue; // handled with the names
                        string kind = null, what = "Listed words";
                        if (isPicked) { kind = "Value"; what = "Chosen parameters"; }
                        else if (_o.People && (FieldNames.UserFields.Contains(name, StringComparer.OrdinalIgnoreCase) || name == "Author" || ByField.IsMatch(name))) { kind = "Person"; what = "People"; }
                        else if (info) { if (_o.ProjectInfo) { kind = "Info"; what = "Project information"; } }
                        else if (el is View && bip == BuiltInParameter.VIEW_DESCRIPTION) { if (_o.Names) { kind = "View"; what = "Rooms, views, sheets, levels"; } }
                        else if (_o.Text && !IsStandard(bip) && !name.StartsWith("Ifc", StringComparison.OrdinalIgnoreCase))
                        {
                            kind = bip == BuiltInParameter.ALL_MODEL_MARK || bip == BuiltInParameter.ALL_MODEL_TYPE_MARK ? "Mark" : bip == BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS || bip == BuiltInParameter.ALL_MODEL_TYPE_COMMENTS ? "Comment" : "Text";
                            what = "Comments, marks, text";
                        }
                        if (kind == null && Partly(value) == value) continue;
                        list.Add(new Edit { Element = el, Parameter = p.Definition, Kind = kind, What = what });
                    }
                    catch { }
                }
            }
            return list;
        }

        private static bool IsName(Element el, BuiltInParameter bip)
        {
            switch (bip)
            {
                case BuiltInParameter.ROOM_NAME: case BuiltInParameter.ROOM_NUMBER:
                case BuiltInParameter.SHEET_NAME: case BuiltInParameter.SHEET_NUMBER:
                case BuiltInParameter.VIEW_NAME: case BuiltInParameter.DATUM_TEXT:
                case BuiltInParameter.ALL_MODEL_TYPE_NAME: case BuiltInParameter.SYMBOL_FAMILY_NAME_PARAM:
                case BuiltInParameter.MATERIAL_NAME: case BuiltInParameter.PHASE_NAME: case BuiltInParameter.VOLUME_OF_INTEREST_NAME:
                case BuiltInParameter.PROJECT_REVISION_REVISION_DESCRIPTION: case BuiltInParameter.PROJECT_REVISION_REVISION_ISSUED_BY: case BuiltInParameter.PROJECT_REVISION_REVISION_ISSUED_TO:
                    return true;
                default: return false;
            }
        }

        // ---------- names ----------

        private List<Edit> CollectNames(List<Element> elements)
        {
            const string places = "Rooms, views, sheets, levels", types = "Families, types, materials";
            var list = new List<Edit>();
            void Add(Element el, string what, bool on, string kind, Func<string> get, Action<string> set)
            {
                string value;
                try { value = get(); } catch { return; }
                if (string.IsNullOrWhiteSpace(value) || value.StartsWith("<") || value == "{3D}") return;
                _names.InUse.Add(value);
                if (!on && what == types) _keptNames.Add(value);
                if (!on && Partly(value) == value) return;
                list.Add(new Edit { Element = el, What = on ? what : "Listed words", Do = () => { var now = Mask(on ? kind : null, get()); if (now != get()) set(now); } });
            }
            void Name(Element el, string kind) => Add(el, places, _o.Names, kind, () => el.Name, v => el.Name = v);
            void Param(Element el, BuiltInParameter bip, string kind, bool on) =>
                Add(el, places, on, kind, () => el.get_Parameter(bip)?.AsString(), v => { if (!el.get_Parameter(bip).Set(v)) throw new InvalidOperationException(); });

            // Levels first, so that plans named after them get the level's code.
            foreach (var el in elements.OrderBy(e => e is Level ? 0 : e is Grid ? 1 : e is SpatialElement ? 2 : 3))
            {
                switch (el)
                {
                    case Level _: Name(el, "Level"); break;
                    case Grid _: Name(el, "Grid"); break;
                    case SpatialElement _:
                        var kind = el is Area ? "Area" : el is Space ? "Space" : "Room";
                        Param(el, BuiltInParameter.ROOM_NAME, kind, _o.Names); Param(el, BuiltInParameter.ROOM_NUMBER, kind + " No", _o.Names); break;
                    case ViewSheet _: Param(el, BuiltInParameter.SHEET_NAME, "Sheet", _o.Names); Param(el, BuiltInParameter.SHEET_NUMBER, "Sheet No", _o.Names); break;
                    case View v:
                        if (v.ViewType != ViewType.ProjectBrowser && v.ViewType != ViewType.SystemBrowser && v.ViewType != ViewType.Internal && v.ViewType != ViewType.Undefined)
                            Name(el, v is ViewSchedule ? "Schedule" : "View");
                        break;
                    case Phase _: Param(el, BuiltInParameter.PHASE_NAME, "Phase", _o.Names); break;
                    case Revision r:
                        Add(el, places, _o.Names, "Revision", () => r.Description, x => Unissued(r, () => r.Description = x));
                        Add(el, "People", _o.People, "Person", () => r.IssuedBy, x => Unissued(r, () => r.IssuedBy = x));
                        Add(el, "People", _o.People, "Person", () => r.IssuedTo, x => Unissued(r, () => r.IssuedTo = x));
                        break;
                    case ParameterFilterElement _: case SelectionFilterElement _: Name(el, "Filter"); break;
                    case AreaScheme _: Name(el, "Area plan"); break;
                    case ReferencePlane _: Param(el, BuiltInParameter.DATUM_TEXT, "Plane", _o.Names); break; // most have no name
                    case GroupType _: Name(el, "Group"); break;
                    case AssemblyType _: Name(el, "Assembly"); break;
                    case DesignOption _: // Revit adds "  <primary>" to the name of the main option
                        Add(el, places, _o.Names, "Option", () => Regex.Replace(el.Name, @"\s*<[^<>]*>$", ""), x => el.Name = x); break;
                    case ProjectLocation _: Add(el, "Location", _o.Location, "Location", () => el.Name, x => el.Name = x); break;
                    case Material _: Add(el, types, _o.Types, "Material", () => el.Name, x => el.Name = x); break;
                    case Family f: if (!f.IsInPlace || _o.Types) Add(el, types, _o.Types, "Family", () => el.Name, x => el.Name = x); break;
                    case ElementType t:
                        // Only types a person made or loaded; Revit's internal types can't be renamed.
                        if (t.Category != null || !string.IsNullOrEmpty(t.FamilyName)) Add(el, types, _o.Types, "Type", () => el.Name, x => el.Name = x);
                        break;
                    default:
                        var category = el.Category?.BuiltInCategory();
                        if (category == BuiltInCategory.OST_VolumeOfInterest) Name(el, "Scope box");
                        else if (category == BuiltInCategory.OST_DesignOptionSets) Name(el, "Option set");
                        else if (!(el is FamilyInstance) && !(el is HostObject)) Add(el, places, false, null, () => el.Name, x => Rename(el, x)); // only listed words
                        break;
                }
            }
            return list;
        }

        /// <summary>An issued revision is locked, so it is opened for a moment.</summary>
        private static void Unissued(Revision r, Action change)
        {
            bool issued = r.Issued;
            if (issued) r.Issued = false;
            change();
            if (issued) r.Issued = true;
        }

        /// <summary>Some hidden records repeat the project's name but can't be renamed. They go, if nothing depends on them.</summary>
        private void Rename(Element el, string name)
        {
            try { el.Name = name; return; } catch when (el.GetType() == typeof(Element) && el.Category == null) { }
            using (var step = new SubTransaction(_doc))
            {
                step.Start();
                if (_doc.Delete(el.Id).Count == 1) { step.Commit(); return; }
                step.RollBack();
            }
            throw new InvalidOperationException();
        }

        // ---------- text ----------

        private List<Edit> CollectTexts(List<Element> elements)
        {
            const string what = "Comments, marks, text";
            string kind = _o.Text ? "Text" : null;
            var list = new List<Edit>();
            void Add(Element el, Func<string> get, Action<string> set)
            {
                try
                {
                    var value = get();
                    if (string.IsNullOrWhiteSpace(value)) return;
                    var clean = value.TrimEnd('\r', '\n');
                    if (kind == null && Partly(clean) == clean) return;
                    list.Add(new Edit { Element = el, What = kind == null ? "Listed words" : what, Do = () => set(Mask(kind, clean)) });
                }
                catch { }
            }
            foreach (var el in elements)
            {
                if (el is TextNote note) Add(el, () => note.Text, v => note.Text = v);
                else if (el is Dimension d)
                {
                    if (d.NumberOfSegments == 0)
                    {
                        Add(el, () => d.ValueOverride, v => d.ValueOverride = v); Add(el, () => d.Above, v => d.Above = v); Add(el, () => d.Below, v => d.Below = v);
                        Add(el, () => d.Prefix, v => d.Prefix = v); Add(el, () => d.Suffix, v => d.Suffix = v);
                    }
                    else foreach (DimensionSegment s in d.Segments)
                    {
                        Add(el, () => s.ValueOverride, v => s.ValueOverride = v); Add(el, () => s.Above, v => s.Above = v); Add(el, () => s.Below, v => s.Below = v);
                        Add(el, () => s.Prefix, v => s.Prefix = v); Add(el, () => s.Suffix, v => s.Suffix = v);
                    }
                }
                else if (el is ViewSchedule schedule && !schedule.IsTitleblockRevisionSchedule)
                {
                    TableSectionData head;
                    try { head = schedule.GetTableData().GetSectionData(SectionType.Header); } catch { continue; }
                    if (head == null) continue;
                    var headings = new HashSet<string>(Enumerable.Range(0, schedule.Definition.GetFieldCount()).Select(i => schedule.Definition.GetField(i).ColumnHeading));
                    for (int r = head.FirstRowNumber; r <= head.LastRowNumber; r++)
                        for (int c = head.FirstColumnNumber; c <= head.LastColumnNumber; c++)
                        {
                            int row = r, column = c;
                            if (headings.Contains(head.GetCellText(row, column))) continue; // like the parameter names, these explain the model
                            Add(el, () => head.GetCellType(row, column) == CellType.Text || head.GetCellType(row, column).ToString() == "CustomField" ? head.GetCellText(row, column) : null, v =>
                            {
                                var now = schedule.GetTableData().GetSectionData(SectionType.Header);
                                if (now.GetCellText(row, column) != schedule.Name) now.SetCellText(row, column, v);
                            });
                        }
                }
            }
            return list;
        }

        // ---------- schedules and view filters: they hold values to compare with ----------

        private string FilterValue(string value) => string.IsNullOrEmpty(value) || _keptNames.Contains(value) ? Partly(value) : _names.Known(value) ?? (_o.Text ? _names.Code("Text", value) : Partly(value));

        private List<Edit> CollectFilters(List<Element> elements)
        {
            var list = new List<Edit>();
            foreach (var el in elements)
            {
                if (el is ViewSchedule s)
                    list.Add(new Edit
                    {
                        Element = el, Do = () =>
                        {
                            var def = s.Definition;
                            for (int i = 0; i < def.GetFilterCount(); i++)
                            {
                                var f = def.GetFilter(i);
                                if (!f.IsStringValue) continue;
                                var old = f.GetStringValue(); var now = FilterValue(old);
                                if (now != old) { f.SetValue(now); def.SetFilter(i, f); }
                            }
                            for (int i = 0; i < def.GetFieldCount(); i++)
                            {
                                var field = def.GetField(i); var now = Partly(field.ColumnHeading);
                                if (now != field.ColumnHeading) field.ColumnHeading = now;
                            }
                        }
                    });
                else if (el is ParameterFilterElement p)
                    list.Add(new Edit { Element = el, Do = () => { bool changed = false; var f = Rebuild(p.GetElementFilter(), ref changed); if (changed) p.SetElementFilter(f); } });
            }
            return list;
        }

        private ElementFilter Rebuild(ElementFilter filter, ref bool changed)
        {
            if (filter is ElementLogicalFilter logical)
            {
                var parts = new List<ElementFilter>();
                foreach (var f in logical.GetFilters()) parts.Add(Rebuild(f, ref changed));
                return logical is LogicalAndFilter ? new LogicalAndFilter(parts) : (ElementFilter)new LogicalOrFilter(parts);
            }
            if (!(filter is ElementParameterFilter ep)) return filter;
            var rules = ep.GetRules();
            foreach (var rule in rules)
            {
                var inner = rule is FilterInverseRule inverse ? inverse.GetInnerRule() : rule;
                if (!(inner is FilterStringRule text)) continue;
                var now = FilterValue(text.RuleString);
                if (now == text.RuleString) continue;
                text.RuleString = now; changed = true;
                if (rule is FilterInverseRule outer) outer.SetInnerRule(text);
            }
            return new ElementParameterFilter(rules, ep.Inverted);
        }

        // ---------- things that are taken out ----------

        private void RemoveLinks()
        {
            Step("Removing links…");
            var ids = Ids(typeof(RevitLinkType)).Concat(Ids(typeof(CADLinkType)).Where(id => IsExternal(id))).Concat(Ids(typeof(PointCloudType))).ToList();
            int n = Delete(ids);
            Count("Links removed", n);
        }

        /// <summary>Energy analysis results repeat the room names and can't be edited; Revit makes them again when needed.</summary>
        private void RemoveAnalysis() => Count("Energy analysis results removed", Delete(Ids(typeof(Autodesk.Revit.DB.Analysis.EnergyAnalysisDetailModel)).ToList()));

        private bool IsExternal(ElementId id) { try { return _doc.GetElement(id).IsExternalFileReference(); } catch { return true; } }
        private IEnumerable<ElementId> Ids(Type type) => new FilteredElementCollector(_doc).OfClass(type).ToElementIds();

        private void RemoveImages()
        {
            Step("Removing images…");
            Count("Images and CAD imports removed", RemoveImages(_doc, a => Delete(a)));
        }

        private static int RemoveImages(Document doc, Func<List<ElementId>, int> delete)
        {
            var ids = new FilteredElementCollector(doc).OfClass(typeof(ImageType)).ToElementIds()
                .Concat(new FilteredElementCollector(doc).OfClass(typeof(ImportInstance)).Cast<ImportInstance>().Where(i => !i.IsLinked).Select(i => i.GetTypeId()).Distinct()).ToList();
            return ids.Count == 0 ? 0 : delete(ids);
        }

        private int Delete(List<ElementId> ids)
        {
            int before = ids.Count;
            Apply(ids.Select(id => _doc.GetElement(id)).Where(e => e != null).Select(e => new Edit { Element = e, Do = () => { if (_doc.GetElement(e.Id) != null) _doc.Delete(e.Id); } }).ToList());
            return before - ids.Count(id => _doc.GetElement(id) != null);
        }

        /// <summary>Company text and logos sit inside the title block and annotation families, not in the model.</summary>
        private void AnnotationFamilies()
        {
            if (!_o.Images && !_o.Text && _words.Count == 0 && !_o.Emails) return;
            var families = new FilteredElementCollector(_doc).OfClass(typeof(Family)).Cast<Family>().Where(IsAnnotation).ToList();
            int i = 0;
            foreach (var f in families)
            {
                Step($"Checking title blocks and symbols ({++i} of {families.Count})…");
                var name = f.Name;
                try { EditFamily(_doc, f, 0); } catch (Exception ex) { Notes.Add($"The family \"{Mask(_o.Types ? "Family" : null, name)}\" couldn't be checked for logos and text: {ex.Message}"); }
            }
        }

        private static bool IsAnnotation(Family f)
        {
            var c = f.FamilyCategory?.BuiltInCategory();
            return f.IsEditable && (c == BuiltInCategory.OST_TitleBlocks || c == BuiltInCategory.OST_GenericAnnotation);
        }

        private bool EditFamily(Document host, Family family, int depth)
        {
            var doc = host.EditFamily(family);
            try
            {
                bool changed = false;
                if (depth < 3)
                    foreach (var nested in new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().Where(IsAnnotation).ToList())
                        changed |= EditFamily(doc, nested, depth + 1);
                using (var t = new Transaction(doc, "Mask"))
                {
                    t.Start(); Quiet(t);
                    if (_o.Images)
                    {
                        int n = RemoveImages(doc, ids => { int k = 0; foreach (var id in ids) try { doc.Delete(id); k++; } catch { } return k; });
                        Count("Images and CAD imports removed", n); changed |= n > 0;
                    }
                    foreach (var note in new FilteredElementCollector(doc).OfClass(typeof(TextNote)).Cast<TextNote>().ToList())
                    {
                        var old = note.Text.TrimEnd('\r', '\n'); var now = Mask(_o.Text ? "Text" : null, old);
                        if (now == old) continue;
                        try { note.Text = now; changed = true; Count("Comments, marks, text"); } catch { }
                    }
                    if (t.Commit() != TransactionStatus.Committed) return false;
                }
                if (changed) doc.LoadFamily(host, new Reload());
                return changed;
            }
            finally { doc.Close(false); }
        }

        private sealed class Reload : IFamilyLoadOptions
        {
            public bool OnFamilyFound(bool inUse, out bool overwrite) { overwrite = false; return true; }
            public bool OnSharedFamilyFound(Family shared, bool inUse, out FamilySource source, out bool overwrite) { source = FamilySource.Family; overwrite = false; return true; }
        }

        // ---------- worksets, site, textures ----------

        private void Worksets()
        {
            if (!_o.Names && _words.Count == 0) return;
            using (var t = new Transaction(_doc, "Mask"))
            {
                t.Start(); Quiet(t);
                foreach (var w in new FilteredWorksetCollector(_doc).OfKind(WorksetKind.UserWorkset))
                {
                    var now = Mask(_o.Names ? "Workset" : null, w.Name);
                    if (now != w.Name) { WorksetTable.RenameWorkset(_doc, w.Id, now); Count("Worksets"); }
                }
                t.Commit();
            }
        }

        private void Location()
        {
            Step("Clearing the location…");
            using (var t = new Transaction(_doc, "Mask"))
            {
                t.Start(); Quiet(t);
                var site = _doc.SiteLocation;
                site.Latitude = 0; site.Longitude = 0;
                try { site.TimeZone = 0; } catch { }
                try { site.PlaceName = ""; } catch { }
                if (t.Commit() == TransactionStatus.Committed) Count("Location");
            }
            NeutralMapSystem();
            var address = _doc.ProjectInformation.get_Parameter(BuiltInParameter.PROJECT_ADDRESS);
            if (!_o.ProjectInfo && !string.IsNullOrWhiteSpace(address?.AsString()))
                Apply(new List<Edit> { new Edit { Element = _doc.ProjectInformation, What = "Location", Do = () => _doc.ProjectInformation.Address = _names.Code("Info", address.AsString()) } });
        }

        /// <summary>The map system's name can give away the region ("PA83-SF" is Pennsylvania). Survey coordinates must not move.</summary>
        private void NeutralMapSystem()
        {
            const string world = "LL84"; // plain latitude and longitude
            try
            {
                if (string.IsNullOrEmpty(_doc.SiteLocation.GeoCoordinateSystemId) || _doc.SiteLocation.GeoCoordinateSystemId == world) return;
                string Position() { var p = _doc.ActiveProjectLocation.GetProjectPosition(XYZ.Zero); return $"{p.EastWest:F4} {p.NorthSouth:F4} {p.Elevation:F4} {p.Angle:F6}"; }
                var before = Position();
                using (var t = new Transaction(_doc, "Mask"))
                {
                    t.Start(); Quiet(t);
                    _doc.SiteLocation.SetGeoCoordinateSystem(world);
                    _doc.SiteLocation.Latitude = 0; _doc.SiteLocation.Longitude = 0;
                    _doc.Regenerate();
                    if (Position() == before) { t.Commit(); return; }
                    t.RollBack();
                }
            }
            catch { }
            Notes.Add("The model still names the map coordinate system it uses, which can show its region.");
        }

        /// <summary>Materials remember where their pictures came from, often a user's or company folder.</summary>
        private void TexturePaths(List<Element> elements)
        {
            Step("Clearing picture paths in materials…");
            int n = 0;
            using (var t = new Transaction(_doc, "Mask"))
            {
                t.Start(); Quiet(t);
                foreach (var a in elements.OfType<AppearanceAssetElement>().Where(e => e.IsValidObject))
                    try
                    {
                        if (!Rooted(a.GetRenderingAsset(), false)) continue;
                        using (var scope = new AppearanceAssetEditScope(_doc)) { Rooted(scope.Start(a.Id), true); scope.Commit(true); n++; }
                    }
                    catch { }
                t.Commit();
            }
            Count("Material picture paths", n);
        }

        private static bool Rooted(AssetProperty property, bool clear)
        {
            bool found = false;
            if (property is AssetPropertyString s && s.Value != null)
                foreach (var part in s.Value.Split('|'))
                    if (Regex.IsMatch(part, @"^([A-Za-z]:|\\\\)"))
                    {
                        found = true;
                        if (clear) s.Value = string.Join("|", s.Value.Split('|').Select(x => Path.GetFileName(x)).Distinct());
                        break;
                    }
            if (property is Asset asset) for (int i = 0; i < asset.Size; i++) found |= Rooted(asset[i], clear);
            for (int i = 0; i < property.NumberOfConnectedProperties; i++) found |= Rooted(property.GetConnectedProperty(i), clear);
            return found;
        }

        // ---------- applying ----------

        private void Apply(List<Edit> edits)
        {
            // A failure undoes its whole step, so halve the step until only the element that can't be changed is left out.
            for (int i = 0; i < edits.Count; i += 2000) Apply(edits, i, Math.Min(2000, edits.Count - i));
        }

        private int _refused, _calculated, _groups;
        private readonly SortedDictionary<string, int> _refusedKinds = new SortedDictionary<string, int>();
        private void Refuse(Edit e)
        {
            _refused++;
            var kind = e.Element.IsValidObject ? e.Element.Category?.Name ?? e.Element.GetType().Name : "Other";
            _refusedKinds.TryGetValue(kind, out int n); _refusedKinds[kind] = n + 1;
        }
        private void Apply(List<Edit> edits, int start, int count)
        {
            var done = new List<string>();
            using (var t = new Transaction(_doc, "Mask"))
            {
                t.Start(); Quiet(t);
                for (int i = start; i < start + count; i++)
                {
                    var e = edits[i];
                    if (!e.Element.IsValidObject) continue;
                    try
                    {
                        if (e.Do != null) e.Do();
                        else
                        {
                            var p = e.Element.get_Parameter(e.Parameter);
                            if (p == null || p.IsReadOnly) continue;
                            var old = p.AsString(); var now = Mask(e.Kind, old);
                            if (now == old || !p.Set(now)) continue;
                        }
                        if (e.What != null) done.Add(e.What);
                    }
                    catch { if (e.What != null) Refuse(e); }
                }
                if (t.Commit() == TransactionStatus.Committed) { foreach (var g in done.GroupBy(x => x)) Count(g.Key, g.Count()); return; }
            }
            if (count == 1) { Refuse(edits[start]); return; }
            Apply(edits, start, count / 2);
            Apply(edits, start + count / 2, count - count / 2);
        }

        private static void Quiet(Transaction t)
        {
            var o = t.GetFailureHandlingOptions();
            o.SetFailuresPreprocessor(new Preprocessor()).SetClearAfterRollback(true).SetForcedModalHandling(false);
            t.SetFailureHandlingOptions(o);
        }

        private sealed class Preprocessor : IFailuresPreprocessor
        {
            public FailureProcessingResult PreprocessFailures(FailuresAccessor a)
            {
                bool resolved = false;
                foreach (var f in a.GetFailureMessages())
                {
                    if (f.GetSeverity() == FailureSeverity.Warning) { a.DeleteWarning(f); continue; }
                    // Groups: Revit offers to ungroup. Never accept a fix that deletes something.
                    if (!f.HasResolutions() || f.GetCurrentResolutionType() == FailureResolutionType.DeleteElements || a.GetAttemptedResolutionTypes(f).Count > 0) return FailureProcessingResult.ProceedWithRollBack;
                    a.ResolveFailure(f); resolved = true;
                }
                return resolved ? FailureProcessingResult.ProceedWithCommit : FailureProcessingResult.Continue;
            }
        }

        // ---------- checking the result ----------

        private void Notice(List<Element> elements)
        {
            if (_refused > 0) Notes.Add($"{_refused:N0} value(s) are locked by Revit and could not be replaced: {string.Join(", ", _refusedKinds.Select(k => k.Key + " " + k.Value.ToString("N0")))}.");
            if (_calculated > 0) Notes.Add($"{_calculated:N0} value(s) of the parameters you picked are read-only in Revit and were kept.");
            int ungrouped = _groups - new FilteredElementCollector(_doc).OfClass(typeof(Autodesk.Revit.DB.Group)).GetElementCount();
            if (ungrouped > 0) Notes.Add($"{ungrouped:N0} group(s) were ungrouped, because Revit doesn't allow text inside them to be changed otherwise.");
            int stored = Schema.ListSchemas().Count(s => { try { return new FilteredElementCollector(_doc).WherePasses(new ExtensibleStorageFilter(s.GUID)).FirstElementId() != ElementId.InvalidElementId; } catch { return false; } });
            if (stored > 0) Notes.Add($"Other add-ins stored {stored} kind(s) of hidden data in this model. That data isn't masked.");
            if (!_o.RemoveLinks && new FilteredElementCollector(_doc).OfClass(typeof(RevitLinkType)).Any()) Notes.Add("Linked models were kept. Their contents and file names aren't masked.");
        }

        /// <summary>Reads the finished copy like an AI would, and looks for the real values.</summary>
        private void Check()
        {
            Step("Checking the result…");
            var people = new HashSet<string>(_names.Entries.Where(e => (e.Code.StartsWith("Person ") || e.Code.StartsWith("Info ")) && e.Real.Length >= 4 && Regex.IsMatch(e.Real, @"\p{L}{3}") && !IsPlaceholder(e.Real)).Select(e => e.Real), StringComparer.OrdinalIgnoreCase);
            foreach (var el in new FilteredElementCollector(_doc).WhereElementIsNotElementType().ToElements().Concat(new FilteredElementCollector(_doc).WhereElementIsElementType().ToElements()))
            {
                Look(el, "name", el.Name, people);
                foreach (var p in Fields(el))
                    if (p.StorageType == StorageType.String) try { Look(el, p.Definition.Name, p.AsString(), people); } catch { }
            }
            foreach (var d in new FilteredElementCollector(_doc).OfClass(typeof(ParameterElement))) Look(d, "parameter name", d.Name, people);
        }

        private void Look(Element el, string where, string value, HashSet<string> people)
        {
            if (string.IsNullOrEmpty(value) || !(people.Contains(value) || _words.Any(w => w.IsMatch(value)) || (_o.Emails && Email.IsMatch(value)))) return;
            Leftovers.Add($"{el.Category?.Name ?? el.GetType().Name} {el.Id}, {where}");
        }
    }

    internal static class CategoryExtensions
    {
        /// <summary>The built-in category in every Revit version.</summary>
        public static BuiltInCategory BuiltInCategory(this Category c) => (BuiltInCategory)int.Parse(c.Id.ToString());
    }
}
