using System;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace BIMEra.MyTool.Commands
{
    /// <summary>
    /// What the button does when clicked.
    /// TransactionMode.ReadOnly: Revit itself refuses any change to the model.
    /// (A tool that must change the model uses TransactionMode.Manual, previews, asks Yes/No,
    /// and makes all changes in one Transaction = one Ctrl+Z.)
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class MainCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
        {
            try
            {
                Document doc = data.Application.ActiveUIDocument?.Document;
                if (doc == null)
                {
                    TaskDialog.Show("MyTool", "Open a model first.");
                    return Result.Cancelled;
                }
                if (doc.IsFamilyDocument)
                {
                    TaskDialog.Show("MyTool", "This tool works on project models, not families.");
                    return Result.Cancelled;
                }

                // ... run the checks (each in its own try/catch) and show the results ...
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Never let an exception escape into Revit.
                TaskDialog.Show("MyTool", "Something went wrong. Nothing in the model was changed.\n\n" + ex.Message);
                return Result.Failed;
            }
        }
    }
}
