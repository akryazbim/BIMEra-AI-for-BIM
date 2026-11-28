using System;
using System.Reflection;
using Autodesk.Revit.UI;

namespace BIMEra.ModelQA
{
    /// <summary>
    /// Runs once when Revit starts: builds the "BIMEra QA" tab, the "Model QA" panel
    /// and the "Run Model QA" button. It changes nothing in any model.
    /// </summary>
    public class App : IExternalApplication
    {
        public const string TabName = "BIMEra QA";
        public const string PanelName = "Model QA";

        public Result OnStartup(UIControlledApplication app)
        {
            try
            {
                // The tab may already exist if another BIMEra add-in made it.
                try { app.CreateRibbonTab(TabName); } catch (Autodesk.Revit.Exceptions.ArgumentException) { }
                RibbonPanel panel = app.CreateRibbonPanel(TabName, PanelName);

                // The button: its label, and which command class runs when it is clicked.
                string dll = Assembly.GetExecutingAssembly().Location;
                var button = new PushButtonData("BIMEraRunModelQA", "Run\nModel QA", dll, typeof(Commands.RunModelQaCommand).FullName)
                {
                    ToolTip = "Checks the open model and opens the Model QA window: rooms, views not on sheets, warnings, imported CAD. Read-only: it never changes the model."
                };
                panel.AddItem(button);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Never let an error escape into Revit at start-up.
                TaskDialog.Show("BIMEra Model QA", "The BIMEra QA tab could not be created.\n\n" + ex.Message);
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication app)
        {
            return Result.Succeeded;
        }
    }
}
