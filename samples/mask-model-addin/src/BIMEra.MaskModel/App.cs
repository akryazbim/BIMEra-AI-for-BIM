using System;
using System.Reflection;
using System.Windows.Media.Imaging;
using Autodesk.Revit.UI;

namespace BIMEra.MaskModel
{
    /// <summary>Runs when Revit starts: adds the "BIMEra Mask" tab with one button.</summary>
    public class App : IExternalApplication
    {
        private const string Tab = "BIMEra Mask";

        public Result OnStartup(UIControlledApplication application)
        {
            application.CreateRibbonTab(Tab);
            var panel = application.CreateRibbonPanel(Tab, "Privacy");
            panel.AddItem(new PushButtonData("MaskModel", "Mask\nModel", Assembly.GetExecutingAssembly().Location, typeof(MaskModelCommand).FullName)
            {
                ToolTip = "Save a detached copy of this model with names, project information and other private data masked. This model isn't changed.",
                Image = Icon("mask-16"), LargeImage = Icon("mask-32"),
            });
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application) => Result.Succeeded;

        private static BitmapImage Icon(string name) =>
            new BitmapImage(new Uri($"/BIMEra.MaskModel;component/Resources/{name}.png", UriKind.Relative));
    }
}
