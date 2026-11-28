using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMEra.ModelQA.Core;
using BIMEra.ModelQA.Core.Model;

namespace BIMEra.ModelQA.UI
{
    /// <summary>
    /// Does the window's Revit work: re-run the checks, select and zoom, open a view.
    /// Only reads the model and changes the selection or the open view; it never opens a transaction,
    /// so it cannot change the model.
    /// </summary>
    public class RevitBackend : IQaBackend, IDisposable
    {
        private readonly RevitRequestHandler _handler = new RevitRequestHandler();
        private readonly ExternalEvent _event;

        // Must be created while a Revit command is running (it is, from RunModelQaCommand).
        public RevitBackend()
        {
            _event = ExternalEvent.Create(_handler);
        }

        public void Dispose()
        {
            _event.Dispose();
        }

        public string RequestRefresh(Action<QaResults> onDone, Action<string> onStatus)
        {
            _handler.Enqueue(app =>
            {
                Document doc = ActiveDoc(app);
                if (doc == null) { onStatus("Open a project model in Revit, then press Refresh."); return; }
                onDone(ModelReader.RunAllChecks(doc));
            }, onStatus);
            return Raise();
        }

        public string RequestShow(QaRow row, string modelKey, Action<string> onStatus)
        {
            _handler.Enqueue(app =>
            {
                UIDocument uidoc = app.ActiveUIDocument;
                Document doc = ActiveDoc(app);
                if (doc == null) { onStatus("Open the model in Revit first."); return; }

                // The results belong to one model; don't select things in a different one.
                if (ModelReader.ModelKey(doc) != modelKey)
                {
                    onStatus("These results are for another model. Press Refresh to check \"" + doc.Title + "\".");
                    return;
                }

                // Only the elements that still exist.
                var ids = row.ElementIds.Select(Compat.ToId).Where(id => doc.GetElement(id) != null).ToList();
                if (ids.Count == 0)
                {
                    onStatus("This element no longer exists. Press Refresh.");
                    return;
                }

                // A view: open it.
                if (row.Target == RowTarget.View)
                {
                    var view = doc.GetElement(ids[0]) as View;
                    if (view == null || view.IsTemplate) { onStatus("This view can't be opened."); return; }
                    uidoc.RequestViewChange(view);
                    onStatus("Opened view \"" + view.Name + "\".");
                    return;
                }

                // Elements: select them, then zoom if there is something to zoom to.
                uidoc.Selection.SetElementIds(ids);
                if (!row.CanZoom)
                {
                    onStatus("Selected " + row.ElementText + ". It isn't placed in any view, so there is nothing to zoom to.");
                    return;
                }
                try
                {
                    uidoc.ShowElements(ids);
                    onStatus("Selected and zoomed to " + row.ElementText + ".");
                }
                catch (Exception ex)
                {
                    onStatus("Selected " + row.ElementText + ", but Revit couldn't zoom to it: " + ex.Message);
                }
            }, onStatus);
            return Raise();
        }

        private static Document ActiveDoc(UIApplication app)
        {
            UIDocument uidoc = app.ActiveUIDocument;
            if (uidoc == null || uidoc.Document == null || uidoc.Document.IsFamilyDocument) return null;
            return uidoc.Document;
        }

        // Ask Revit to run the queued job. Revit refuses while a command or dialog is open.
        private string Raise()
        {
            ExternalEventRequest r = _event.Raise();
            if (r == ExternalEventRequest.Accepted || r == ExternalEventRequest.Pending) return null;
            _handler.Clear();
            return "Revit is busy (a command, edit mode or dialog is open). Finish it in Revit, then try again.";
        }
    }
}
