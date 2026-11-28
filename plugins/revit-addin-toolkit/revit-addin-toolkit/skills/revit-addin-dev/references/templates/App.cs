using System;
using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace BIMEra.MyTool
{
    /// <summary>
    /// Runs once when Revit starts: builds the ribbon tab, panel and button.
    /// It changes nothing in any model.
    /// </summary>
    public class App : IExternalApplication
    {
        public const string TabName = "BIMEra Tools";

        public Result OnStartup(UIControlledApplication app)
        {
            try
            {
                // The tab may already exist if another add-in made it.
                try { app.CreateRibbonTab(TabName); } catch (Autodesk.Revit.Exceptions.ArgumentException) { }
                RibbonPanel panel = app.CreateRibbonPanel(TabName, "MyTool");

                string dll = Assembly.GetExecutingAssembly().Location;
                var button = new PushButtonData("BIMEraMyToolMain", "My\nTool", dll, typeof(Commands.MainCommand).FullName)
                {
                    ToolTip = "What the tool does, in one sentence. Say if it changes the model.",
                    LargeImage = Icon("tool-32.png"),
                    Image = Icon("tool-16.png")
                };
                panel.AddItem(button);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                // Never let an error escape into Revit at start-up.
                TaskDialog.Show("BIMEra MyTool", "The BIMEra Tools tab could not be created.\n\n" + ex.Message);
                return Result.Failed;
            }
        }

        public Result OnShutdown(UIControlledApplication app)
        {
            return Result.Succeeded;
        }

        // Icons are PNG files in Resources\ built into the DLL (<Resource Include="Resources\*.png" />).
        private static BitmapImage Icon(string file)
        {
            try
            {
                var uri = new Uri("pack://application:,,,/BIMEra.MyTool;component/Resources/" + file, UriKind.Absolute);
                return new BitmapImage(uri);
            }
            catch
            {
                return null; // a missing icon must not stop the add-in
            }
        }
    }
}
