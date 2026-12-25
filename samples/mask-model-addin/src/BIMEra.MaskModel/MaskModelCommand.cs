using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace BIMEra.MaskModel
{
    /// <summary>Ribbon button: saves a detached copy of the open model with its private data masked.</summary>
    [Transaction(TransactionMode.Manual)]
    public class MaskModelCommand : IExternalCommand
    {
        private const string Heading = "Mask Model"; // Revit puts the add-in's name in front

        private static bool IsOpenCentral(Document doc)
        {
            try { return doc.IsWorkshared && !doc.IsDetached && MaskNames.Same(doc.PathName, ModelPathUtils.ConvertModelPathToUserVisiblePath(doc.GetWorksharingCentralModelPath())); }
            catch { return false; } // no central model to compare with
        }

        /// <summary>The BIMEra Revit MCP blocks saving while an AI request runs, so the masked copy couldn't be saved then.</summary>
        private static bool AiIsWorking() => AppDomain.CurrentDomain.GetData("BIMEra.MCP.Running") is bool running && running;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            var app = commandData.Application;
            var doc = app.ActiveUIDocument?.Document;
            var refusal = doc == null || doc.IsFamilyDocument ? "Open the project you want to mask first."
                : string.IsNullOrEmpty(doc.PathName) ? "Save this model once first. The masked copy is made from the saved file."
                : doc.IsModelInCloud || !File.Exists(doc.PathName) ? "Mask Model works with models on this PC or a network folder. Save a copy of this model there, open it and try again."
                : IsOpenCentral(doc) ? "This is the central model itself, and Revit can't make a detached copy of it while it's open. Open your local copy instead and try again."
                : AiIsWorking() ? "An AI request is still running in this Revit. Try again when it has finished."
                : null;
            if (refusal != null) return Say(refusal);

            var window = new MaskModelWindow(doc.Title, doc.PathName, ParameterNames(doc), MaskOptions.Load());
            _ = new WindowInteropHelper(window) { Owner = app.MainWindowHandle };
            if (window.ShowDialog() != true) return Result.Cancelled;
            window.Options.Save();
            if (app.Application.Documents.Cast<Document>().Any(d => MaskNames.Same(d.PathName, window.Target)))
                return Say("That file is open in Revit. Close it, or choose another name.");
            if (!SavedOrAccepted(doc)) return Result.Cancelled;

            var progress = new Progress(app.MainWindowHandle);
            ModelMasker masker;
            try
            {
                masker = new ModelMasker(window.Options, MaskNames.For(doc), progress.Show);
                masker.Run(app, doc.PathName, window.Target);
            }
            catch (OperationCanceledException) { progress.Close(); return Say("Stopped. No masked copy was saved, and your model wasn't changed."); }
            catch (Exception ex) { progress.Close(); return Say("The masked copy could not be made. Your model wasn't changed.", ex.Message); }
            progress.Close();
            if (!Report(masker, window.Target)) return Result.Succeeded;
            try { app.OpenAndActivateDocument(window.Target); }
            catch (Exception ex) { return Say("The masked copy is saved, but Revit couldn't open it. Open it yourself:\n" + window.Target, ex.Message); }
            return Result.Succeeded;
        }

        private static Result Say(string text, string details = null)
        {
            new TaskDialog(Heading) { MainInstruction = text, MainContent = details ?? "" }.Show();
            return Result.Cancelled;
        }

        private static bool SavedOrAccepted(Document doc)
        {
            if (!doc.IsModified) return true;
            var d = new TaskDialog(Heading)
            {
                MainInstruction = "This model has unsaved changes.", MainContent = "The masked copy is made from the saved file.",
                CommonButtons = TaskDialogCommonButtons.Cancel, DefaultButton = TaskDialogResult.Cancel,
            };
            if (!doc.IsReadOnly) d.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Save and continue");
            d.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Use the last saved version", "The copy won't have your latest changes.");
            var answer = d.Show();
            if (answer == TaskDialogResult.CommandLink1) { doc.Save(); return true; }
            return answer == TaskDialogResult.CommandLink2;
        }

        /// <summary>True if the person wants to open the copy.</summary>
        private static bool Report(ModelMasker m, string target)
        {
            var lines = m.Counts.Select(c => $"{c.Key}: {c.Value:N0}").ToList();
            var text = string.Join("\n", lines);
            if (m.Leftovers.Count > 0)
                text += $"\n\nCheck before sharing: real values can still be read in {m.Leftovers.Count:N0} place(s), listed under details.";
            if (m.Notes.Count > 0) text += "\n\n" + string.Join("\n", m.Notes);
            text += "\n\nClose the real model before an AI works in this Revit. It can read every model that is open.";
            var d = new TaskDialog(Heading)
            {
                MainInstruction = "The masked copy is saved.", MainContent = text,
                MainIcon = m.Leftovers.Count > 0 ? TaskDialogIcon.TaskDialogIconWarning : TaskDialogIcon.TaskDialogIconInformation,
                CommonButtons = TaskDialogCommonButtons.Close, FooterText = target,
            };
            if (m.Leftovers.Count > 0) d.ExpandedContent = string.Join("\n", m.Leftovers.Take(30)) + (m.Leftovers.Count > 30 ? $"\nand {m.Leftovers.Count - 30:N0} more" : "");
            d.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Open the masked copy");
            return d.Show() == TaskDialogResult.CommandLink1;
        }

        /// <summary>Every parameter that can be filled in, from one element of each type (reading them all takes minutes).</summary>
        private static List<string> ParameterNames(Document doc)
        {
            var names = new HashSet<string>();
            var seen = new HashSet<string>();
            void Read(Element el)
            {
                foreach (var p in ModelMasker.Fields(el))
                    if (!p.IsReadOnly && (p.StorageType == StorageType.String || p.StorageType == StorageType.Double || p.StorageType == StorageType.Integer) && !string.IsNullOrWhiteSpace(p.Definition?.Name)) names.Add(p.Definition.Name);
            }
            foreach (var el in new FilteredElementCollector(doc).WhereElementIsNotElementType())
                if (el.Category != null && seen.Add(el.Category.Id + "/" + el.GetTypeId())) Read(el);
            foreach (var el in new FilteredElementCollector(doc).WhereElementIsElementType())
                if (el.Category != null && seen.Add(el.Category.Id + "/" + (el as ElementType)?.FamilyName)) Read(el);
            Read(doc.ProjectInformation);
            return names.ToList();
        }

        /// <summary>A small window with the current step; Revit itself can't redraw while it works.</summary>
        private sealed class Progress
        {
            private readonly Window _window;
            private bool _stop, _done;
            private readonly TextBlock _text = new TextBlock { FontSize = 13, Margin = new Thickness(0, 0, 0, 12), TextWrapping = TextWrapping.Wrap };
            public Progress(IntPtr owner)
            {
                var panel = new StackPanel { Margin = new Thickness(20) };
                panel.Children.Add(_text);
                panel.Children.Add(new TextBlock { Text = "This can take several minutes. Close this window to stop.", Foreground = System.Windows.Media.Brushes.DimGray, TextWrapping = TextWrapping.Wrap });
                _window = new Window { Title = Heading, Content = panel, Width = 420, SizeToContent = SizeToContent.Height, WindowStyle = WindowStyle.ToolWindow, ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, FontFamily = new System.Windows.Media.FontFamily("Segoe UI") };
                _ = new WindowInteropHelper(_window) { Owner = owner };
                _window.Closing += (s, e) => { if (_done) return; e.Cancel = true; _stop = true; _text.Text = "Stopping…"; };
            }
            /// <summary>Shows the step. Stops the job here if the person closed the window.</summary>
            public void Show(string step)
            {
                _text.Text = step;
                if (!_window.IsVisible) _window.Show();
                _window.Dispatcher.Invoke(() => { }, DispatcherPriority.Background); // draw it now
                if (_stop) throw new OperationCanceledException();
            }
            public void Close() { _done = true; _window.Close(); }
        }
    }
}
