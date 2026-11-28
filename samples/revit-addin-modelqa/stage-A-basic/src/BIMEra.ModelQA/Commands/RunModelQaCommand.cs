using System;
using System.Collections.Generic;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using BIMEra.ModelQA.Core;
using BIMEra.ModelQA.Core.Model;

namespace BIMEra.ModelQA.Commands
{
    /// <summary>
    /// What "Run Model QA" does when clicked: runs the checks and shows the results.
    /// TransactionMode.ReadOnly: Revit itself refuses any change to the model.
    /// </summary>
    [Transaction(TransactionMode.ReadOnly)]
    public class RunModelQaCommand : IExternalCommand
    {
        private const string DialogTitle = "BIMEra Model QA";

        public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
        {
            try
            {
                // Need an open project model (not a family).
                Document doc = data.Application.ActiveUIDocument != null ? data.Application.ActiveUIDocument.Document : null;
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

                // Run every check (each on its own: one failing doesn't stop the others).
                List<QaSection> sections = ModelReader.RunAllChecks(doc);

                // Show the results in a simple Revit message.
                var dialog = new TaskDialog(DialogTitle)
                {
                    MainInstruction = "Model QA: " + QaRules.Summary(sections),
                    MainContent = QaRules.FormatReport(doc.Title, sections),
                    FooterText = "Read-only: nothing in the model was changed. Tip: Manage > Select by ID finds an [id].",
                    CommonButtons = TaskDialogCommonButtons.Close
                };
                dialog.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Never let an exception escape into Revit.
                TaskDialog.Show(DialogTitle, "Something went wrong. Nothing in the model was changed.\n\n" + ex.Message);
                return Result.Failed;
            }
        }
    }
}
