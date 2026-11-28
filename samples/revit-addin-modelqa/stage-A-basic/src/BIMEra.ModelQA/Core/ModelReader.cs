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
        // Runs every check, each one on its own, so one failure doesn't stop the others.
        public static List<QaSection> RunAllChecks(Document doc)
        {
            return new List<QaSection>
            {
                QaRules.RunSafely("Rooms", () => QaRules.CheckRooms(ReadRooms(doc))),
                QaRules.RunSafely("Views not on any sheet", () => QaRules.CheckViewsNotOnSheets(ReadViews(doc))),
                QaRules.RunSafely("Warnings (grouped by type)", () => QaRules.CheckWarnings(ReadWarnings(doc))),
                QaRules.RunSafely("Imported CAD (not linked)", () => QaRules.CheckImportedCad(ReadCad(doc)))
            };
        }

        // Every room in the model: placed or not, its area, number and name.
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
                list.Add(new RoomInfo
                {
                    Id = Compat.IdValue(room.Id),
                    Number = room.Number,
                    Name = nameParam != null ? nameParam.AsString() : null,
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

        // Every warning in the model, with Revit's id for its kind.
        public static List<WarningInfo> ReadWarnings(Document doc)
        {
            var list = new List<WarningInfo>();
            foreach (FailureMessage w in doc.GetWarnings())
            {
                FailureDefinitionId def = w.GetFailureDefinitionId();
                list.Add(new WarningInfo
                {
                    TypeKey = def != null ? def.Guid.ToString() : null,
                    Text = w.GetDescriptionText()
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
                list.Add(new CadInfo
                {
                    Id = Compat.IdValue(i.Id),
                    Name = i.Category != null ? i.Category.Name : null,
                    IsLinked = i.IsLinked
                });
            }
            return list;
        }
    }
}
