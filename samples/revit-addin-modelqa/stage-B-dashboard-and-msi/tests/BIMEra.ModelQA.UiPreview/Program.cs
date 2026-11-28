using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BIMEra.ModelQA.Core.Model;
using BIMEra.ModelQA.UI;

// Usage: dotnet run --project tests\BIMEra.ModelQA.UiPreview -- <folder for pictures> <folder for the test CSV>
internal static class Program
{
    private static int _pass, _fail;

    private static void Check(string sentence, bool ok, string detail = null)
    {
        if (ok) _pass++; else _fail++;
        Console.WriteLine((ok ? "PASS  " : "FAIL  ") + sentence + (ok || detail == null ? "" : "   -> " + detail));
    }

    /// <summary>Stands in for Revit: remembers what the window asked for.</summary>
    private class FakeBackend : IQaBackend
    {
        public List<QaRow> Shown = new List<QaRow>();
        public int Refreshes;
        public QaResults Next = DemoData.Results();

        public string RequestRefresh(Action<QaResults> onDone, Action<string> onStatus)
        {
            Refreshes++;
            onDone(Next);
            return null;
        }

        public string RequestShow(QaRow row, string modelKey, Action<string> onStatus)
        {
            Shown.Add(row);
            onStatus(row.Target == RowTarget.View ? "Opened view \"" + row.ElementText + "\"." : "Selected and zoomed to " + row.ElementText + ".");
            return null;
        }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        string picDir = args.Length > 0 ? args[0] : "preview";
        string csvDir = args.Length > 1 ? args[1] : Path.GetTempPath();
        Directory.CreateDirectory(picDir);
        Directory.CreateDirectory(csvDir);

        // ---------- Window logic with a fake Revit ----------
        var fake = new FakeBackend();
        var vm = new QaViewModel(fake);
        vm.Load(DemoData.Results());

        Check("Window: 4 cards with counts 3 / 5 / 7 / 1",
            string.Join("/", vm.Cards.Select(c => c.Count)) == "3/5/7/1", string.Join("/", vm.Cards.Select(c => c.Count)));
        Check("Window: all cards are red (counts above zero)", vm.Cards.All(c => c.IsRed));
        Check("Window: the list starts with all 16 rows", vm.VisibleRows.Count == 16 && vm.ShowingText == "Showing 16 of 16", vm.ShowingText);
        Check("Window: header says 'Results from 21:20, 21 Nov 2026'", vm.CheckedText == "Results from 21:20, 21 Nov 2026", vm.CheckedText);

        var rooms = vm.Cards.First(c => c.Name == Checks.Rooms);
        vm.CardCommand.Execute(rooms);
        Check("Card click: Rooms shows only the 3 room rows", vm.VisibleRows.Count == 3 && vm.VisibleRows.All(r => r.Check == Checks.Rooms));
        Check("Card click: the drop-down follows (Rooms)", vm.SelectedCheck == Checks.Rooms);
        Check("Card click: the Rooms card is highlighted, the others not", rooms.IsActive && vm.Cards.Count(c => c.IsActive) == 1);
        vm.CardCommand.Execute(rooms);
        Check("Card click again: shows everything", vm.VisibleRows.Count == 16 && vm.SelectedCheck == RowFilter.AllChecks && !rooms.IsActive);

        vm.SelectedCheck = Checks.Views;
        Check("Drop-down: Views shows 5 and highlights the Views card",
            vm.VisibleRows.Count == 5 && vm.Cards.First(c => c.Name == Checks.Views).IsActive);
        vm.SelectedCheck = RowFilter.AllChecks;

        vm.SearchText = "north";
        Check("Search: 'north' shows 1 row (the North elevation)", vm.VisibleRows.Count == 1 && vm.VisibleRows[0].ElementText == "North");

        string csvPath = Path.Combine(csvDir, "export-test.csv");
        vm.AskSavePath = suggested => csvPath;
        vm.ExportCommand.Execute(null);
        string csv = File.Exists(csvPath) ? File.ReadAllText(csvPath) : "";
        byte[] bytes = File.Exists(csvPath) ? File.ReadAllBytes(csvPath) : new byte[0];
        Check("Export: only the visible row is written (header + North)",
            csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries).Length == 2 && csv.Contains("North"), csv);
        Check("Export: file starts with the UTF-8 BOM", bytes.Length > 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        Check("Export: status says 'Exported 1 row to ...'", vm.Status.StartsWith("Exported 1 row to"), vm.Status);
        vm.AskSavePath = suggested => null;
        vm.ExportCommand.Execute(null);
        Check("Export: cancelling the Save dialog writes nothing and says so", vm.Status == "Export cancelled.", vm.Status);

        vm.SelectedRow = vm.VisibleRows[0];
        vm.SelectZoomCommand.Execute(null);
        Check("Select & zoom on a view row asks Revit to open that view",
            fake.Shown.Count == 1 && fake.Shown[0].Target == RowTarget.View && vm.Status == "Opened view \"North\".", vm.Status);
        vm.SearchText = "";

        vm.SelectedRow = vm.Rows.First(r => r.Target == RowTarget.None);
        vm.SelectZoomCommand.Execute(null);
        Check("Select & zoom on a warning with no element doesn't ask Revit, and explains why",
            fake.Shown.Count == 1 && vm.Status.Contains("isn't attached to an element"), vm.Status);

        vm.SelectedCheck = Checks.Rooms;
        vm.SearchText = "archive";
        fake.Next = DemoData.ResultsWithFailedViews();
        vm.RefreshCommand.Execute(null);
        Check("Refresh: runs the checks again and keeps the filter and search",
            fake.Refreshes == 1 && vm.SelectedCheck == Checks.Rooms && vm.SearchText == "archive" && vm.VisibleRows.Count == 1);
        var viewsCard = vm.Cards.First(c => c.Name == Checks.Views);
        Check("Refresh with a failed check: its card shows '!' and 'Check failed' in red",
            viewsCard.Failed && viewsCard.CountText == "!" && viewsCard.Subtitle == "Check failed" && viewsCard.IsRed);
        Check("Refresh with a failed check: the red row is first in the list", vm.Rows[0].IsCheckFailure);

        // ---------- Pictures of the real window ----------
        Render(Fresh(DemoData.Results(), v => v.SelectedRow = v.Rows[0]), Path.Combine(picDir, "1-full-1040x660.png"), 1040, 660);
        Render(Fresh(DemoData.Results(), v => { v.CardCommand.Execute(v.Cards[0]); }), Path.Combine(picDir, "2-rooms-card-clicked.png"), 1040, 660);
        Render(Fresh(DemoData.ResultsWithFailedViews(), null), Path.Combine(picDir, "3-check-failed.png"), 1040, 660);
        // A 1366x768 laptop at 125% Windows scaling gives about 1093x582 usable (after the taskbar).
        Render(Fresh(DemoData.Results(), null), Path.Combine(picDir, "4-laptop-125pct-1093x582.png"), 1093, 582);
        Render(Fresh(DemoData.Results(), v => v.SearchText = "wall"), Path.Combine(picDir, "5-smallest-760x480-search.png"), 760, 480);
        Render(Fresh(QaRules.RunAll("Clean model", "k", DemoData.At,
                () => new List<RoomInfo>(), () => new List<ViewInfo>(), () => new List<WarningInfo>(), () => new List<CadInfo>()), null),
            Path.Combine(picDir, "6-no-problems.png"), 1040, 660);

        Console.WriteLine();
        Console.WriteLine(string.Format("{0} passed, {1} failed. Pictures in {2}", _pass, _fail, Path.GetFullPath(picDir)));
        return _fail == 0 ? 0 : 1;
    }

    private static QaViewModel Fresh(QaResults results, Action<QaViewModel> setup)
    {
        var vm = new QaViewModel(new FakeBackend());
        vm.Load(results);
        vm.Status = "Double-click a row (or select it and press Select & zoom) to find it in Revit.";
        if (setup != null) setup(vm);
        return vm;
    }

    // Opens the window off-screen, waits for it to draw, saves the inside of the window as a PNG.
    private static void Render(QaViewModel vm, string file, double w, double h)
    {
        var win = new QaWindow(vm)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -30000, Top = -30000, Width = w, Height = h,
            ShowActivated = false
        };
        win.Show();
        Pump();
        var root = (FrameworkElement)win.Content;
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        rtb.Render(root);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using (var fs = File.Create(file)) enc.Save(fs);
        Console.WriteLine(string.Format("Saved {0} (inside of window {1:0}x{2:0})", Path.GetFileName(file), root.ActualWidth, root.ActualHeight));
        win.Close();
    }

    private static void Pump()
    {
        for (int i = 0; i < 3; i++)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
        }
    }
}
