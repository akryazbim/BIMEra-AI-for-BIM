using System;
using System.Windows;
using System.Windows.Interop;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMEra.ModelQA.Core;
using BIMEra.ModelQA.UI;

namespace BIMEra.ModelQA.Commands
{
    /// <summary>
    /// What "Run Model QA" does when clicked: checks the open model and opens the Model QA window
    /// (or, if it is already open, checks again and brings it to the front).
    /// TransactionMode.ReadOnly: Revit itself refuses any change to the model.
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class RunModelQaCommand : IExternalCommand
    {
        private const string DialogTitle = "BIMEra Model QA";

        // Only one Model QA window at a time.
        private static QaWindow _window;
        private static QaViewModel _vm;
        private static RevitBackend _backend;

        public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
        {
            try
            {
                // Need an open project model (not a family).
                UIDocument uidoc = data.Application.ActiveUIDocument;
                Document doc = uidoc != null ? uidoc.Document : null;
                if (doc == null)
                {
                    TaskDialog.Show(DialogTitle, "Open a model first.");
                    return Result.Cancelled;
                }
                if (doc.IsFamilyDocument)
                {
                    TaskDialog.Show(DialogTitle, "This tool works on project models, not families.");
                    return Result.Cancelled;
                }

                // Run the checks now (we are inside a Revit command, so this is safe).
                var results = ModelReader.RunAllChecks(doc);

                // Already open: show the new results and bring it to the front.
                if (_window != null)
                {
                    _vm.Load(results);
                    _vm.Status = "Checked again from the ribbon button.";
                    if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
                    _window.Activate();
                    return Result.Succeeded;
                }

                // First time: create the bridge to Revit, the window, and show it without blocking Revit.
                _backend = new RevitBackend();
                _vm = new QaViewModel(_backend);
                _vm.Load(results);
                _vm.Status = "Double-click a row (or select it and press Select & zoom) to find it in Revit.";
                _window = new QaWindow(_vm);
                new WindowInteropHelper(_window) { Owner = data.Application.MainWindowHandle };
                _window.Closed += (s, e) =>
                {
                    try { if (_backend != null) _backend.Dispose(); } catch { }
                    _backend = null;
                    _vm = null;
                    _window = null;
                };
                _window.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Never let an exception escape into Revit.
                TaskDialog.Show(DialogTitle, "The Model QA window could not open. Nothing in the model was changed.\n\n" + ex.Message);
                return Result.Failed;
            }
        }
    }
}
