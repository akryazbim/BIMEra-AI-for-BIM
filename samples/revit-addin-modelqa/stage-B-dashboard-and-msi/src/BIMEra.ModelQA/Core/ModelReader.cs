using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using BIMEra.ModelQA.Core.Model;

namespace BIMEra.ModelQA.Core
{
    /// <summary>
    /// Reads facts from the model through the Revit API and turns them into plain data
    /// for QaRules. Only reads: nothing here changes the model.
    /// </summary>
    public static class ModelReader
    {
        /// <summary>Identifies a model: its file path, or its title if it was never saved.</summary>
        public static string ModelKey(Document doc)
        {
            return string.IsNullOrEmpty(doc.PathName) ? doc.Title : doc.PathName;
        }

        // Runs every check, each one on its own, so one failure doesn't stop the others.
        public static QaResults RunAllChecks(Document doc)
        {
            return QaRules.RunAll(doc.Title, ModelKey(doc), DateTime.Now,
                () => ReadRooms(doc), () => ReadViews(doc), () => ReadWarnings(doc), () => ReadCad(doc));
        }

        // Every room in the model: placed or not, its area, number, name and level.
        public static List<RoomInfo> ReadRooms(Document doc)
        {
            var list = new List<RoomInfo>();
            var rooms = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_Rooms)
                .WhereElementIsNotElementType();
            foreach (Element e in rooms)
            {
                var room = e as SpatialElement;
                if (room == null) continue;
                // ROOM_NAME is just the name; room.Name would add the number to it.
                Parameter nameParam = room.get_Parameter(BuiltInParameter.ROOM_NAME);
                Level level = doc.GetElement(room.LevelId) as Level;
                list.Add(new RoomInfo
                {
                    Id = Compat.IdValue(room.Id),
                    Number = room.Number,
                    Name = nameParam != null ? nameParam.AsString() : null,
                    Level = level != null ? level.Name : null,
                    IsPlaced = room.Location != null,
                    Area = room.Area
                });
            }
            return list;
        }

        // Every view, and whether it is placed on a sheet (it has a viewport on some sheet).
        public static List<ViewInfo> ReadViews(Document doc)
        {
            var onSheet = new HashSet<long>(
                new FilteredElementCollector(doc).OfClass(typeof(Viewport))
                    .Cast<Viewport>()
                    .Select(vp => Compat.IdValue(vp.ViewId)));

            var list = new List<ViewInfo>();
            foreach (View v in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>())
            {
                long id = Compat.IdValue(v.Id);
                list.Add(new ViewInfo
                {
                    Id = id,
                    Name = v.Name,
                    ViewType = v.ViewType.ToString(),
                    IsTemplate = v.IsTemplate,
                    IsOnSheet = onSheet.Contains(id)
                });
            }
            return list;
        }

        // Every warning in the model, with Revit's id for its kind and the elements it is about.
        public static List<WarningInfo> ReadWarnings(Document doc)
        {
            var list = new List<WarningInfo>();
            foreach (FailureMessage w in doc.GetWarnings())
            {
                FailureDefinitionId def = w.GetFailureDefinitionId();
                var ids = new List<ElementId>(w.GetFailingElements());
                ids.AddRange(w.GetAdditionalElements().Where(a => !ids.Contains(a)));
                list.Add(new WarningInfo
                {
                    TypeKey = def != null ? def.Guid.ToString() : null,
                    Text = w.GetDescriptionText(),
                    ElementIds = ids.Select(Compat.IdValue).ToList(),
                    ElementText = Describe(doc, ids)
                });
            }
            return list;
        }

        // Every CAD file brought in with Import or Link CAD. The category name is the file name.
        public static List<CadInfo> ReadCad(Document doc)
        {
            var list = new List<CadInfo>();
            foreach (ImportInstance i in new FilteredElementCollector(doc).OfClass(typeof(ImportInstance)).Cast<ImportInstance>())
            {
                View owner = i.OwnerViewId != ElementId.InvalidElementId ? doc.GetElement(i.OwnerViewId) as View : null;
                list.Add(new CadInfo
                {
                    Id = Compat.IdValue(i.Id),
                    Name = i.Category != null ? i.Category.Name : null,
                    IsLinked = i.IsLinked,
                    OwnerView = owner != null ? owner.Name : null
                });
            }
            return list;
        }

        // Short text for a few elements: "Walls: Generic - 200mm (+1 more)".
        private static string Describe(Document doc, List<ElementId> ids)
        {
            if (ids.Count == 0) return null;
            var names = new List<string>();
            foreach (var id in ids.Take(2))
            {
                Element e = doc.GetElement(id);
                if (e == null) { names.Add("id " + Compat.IdValue(id)); continue; }
                string cat = e.Category != null ? e.Category.Name : "Element";
                names.Add(string.IsNullOrWhiteSpace(e.Name) ? cat : cat + ": " + e.Name);
            }
            string text = string.Join("; ", names);
            if (ids.Count > 2) text += string.Format(" (+{0} more)", ids.Count - 2);
            return text;
        }
    }
}
