# WPF patterns for Revit add-ins (copy and adapt)

All patterns compile for `net48`, `net8.0-windows` and `net10.0-windows` (C# 7.3-safe).

## 1. A modeless window that asks Revit to do things (ExternalEvent)

A modeless window lives outside Revit's "API moment". Its buttons put a job in a queue and raise an `ExternalEvent`; Revit calls `Execute` when it's safe.

```csharp
using System;
using System.Collections.Generic;
using Autodesk.Revit.UI;

namespace BIMEra.MyTool.UI
{
    /// Runs jobs for the modeless window inside Revit's API context. One instance per window.
    public class RevitRequestHandler : IExternalEventHandler
    {
        private readonly Queue<Action<UIApplication>> _jobs = new Queue<Action<UIApplication>>();
        private readonly object _lock = new object();
        public Action<string> OnError;   // the window shows the message in its status line

        public void Enqueue(Action<UIApplication> job) { lock (_lock) _jobs.Enqueue(job); }

        public void Execute(UIApplication app)
        {
            while (true)
            {
                Action<UIApplication> job;
                lock (_lock) { if (_jobs.Count == 0) return; job = _jobs.Dequeue(); }
                try { job(app); }
                catch (Exception ex) { OnError?.Invoke(ex.Message); }   // never let it escape into Revit
            }
        }

        public string GetName() { return "BIMEra MyTool window request"; }
    }
}
```

In the command (inside `Execute`, which is in API context), create the handler, the event and the window **once**:

```csharp
private static MyWindow _window;   // keep one window

public Result Execute(ExternalCommandData data, ref string message, ElementSet elements)
{
    try
    {
        if (_window != null && _window.IsLoaded) { _window.Activate(); return Result.Succeeded; }
        var handler = new RevitRequestHandler();
        var ev = ExternalEvent.Create(handler);            // must be created in API context
        var vm = new MyViewModel(handler, ev);
        vm.LoadResults(data.Application);                  // first check runs now, in API context
        _window = new MyWindow(vm);
        new System.Windows.Interop.WindowInteropHelper(_window) { Owner = data.Application.MainWindowHandle };
        _window.Closed += (s, e) => { ev.Dispose(); _window = null; };
        _window.Show();                                    // modeless
        return Result.Succeeded;
    }
    catch (Exception ex)
    {
        TaskDialog.Show("My Tool", "The window could not open. Nothing was changed.\n\n" + ex.Message);
        return Result.Failed;
    }
}
```

From a button in the window (view model):

```csharp
_handler.Enqueue(app =>
{
    var uidoc = app.ActiveUIDocument;
    var ids = new List<ElementId> { Compat.ToId(row.ElementId) };
    uidoc.Selection.SetElementIds(ids);
    uidoc.ShowElements(ids);
    Status = "Selected " + row.Name;          // update the window (we're on Revit's UI thread, same as WPF)
});
_event.Raise();
```

`ExternalEvent.Raise()` returns `Accepted`, `Pending` (already raised, fine) or `Denied`/`TimedOut` (Revit busy, e.g. a dialog or edit mode open: tell the user to finish what they're doing in Revit and try again).

## 2. MVVM-lite pieces (no packages)

```csharp
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    protected void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
    {
        if (Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
    protected void Raise(string name) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
}

public class RelayCommand : ICommand
{
    private readonly Action<object> _run; private readonly Func<object, bool> _can;
    public RelayCommand(Action<object> run, Func<object, bool> can = null) { _run = run; _can = can; }
    public bool CanExecute(object p) { return _can == null || _can(p); }
    public void Execute(object p) { _run(p); }
    public event EventHandler CanExecuteChanged
    {
        add { CommandManager.RequerySuggested += value; }
        remove { CommandManager.RequerySuggested -= value; }
    }
}
```

Filter + search on the list:

```csharp
public ObservableCollection<QaRow> Rows { get; } = new ObservableCollection<QaRow>();
public ICollectionView View { get; }

// constructor
View = CollectionViewSource.GetDefaultView(Rows);
View.Filter = o => RowFilter.Matches((QaRow)o, SelectedCheck, SearchText);   // RowFilter is plain C#, unit-tested

private string _search = "";
public string SearchText { get { return _search; } set { Set(ref _search, value); View.Refresh(); } }
```

Bind the search box with `UpdateSourceTrigger=PropertyChanged` so the list filters as you type.

## 3. Window XAML skeleton (drafting-sheet look)

```xml
<Window x:Class="BIMEra.MyTool.UI.MyWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="My Tool" Width="1000" Height="680" MinWidth="760" MinHeight="480"
        WindowStartupLocation="CenterOwner"
        FontFamily="Segoe UI" FontSize="13" ShowInTaskbar="False">
  <Window.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="pack://application:,,,/BIMEra.MyTool;component/UI/Theme.xaml"/>
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Window.Resources>
  <Grid Background="{StaticResource Paper}">
    <Grid.RowDefinitions>
      <RowDefinition Height="Auto"/>  <!-- header -->
      <RowDefinition Height="Auto"/>  <!-- count cards -->
      <RowDefinition Height="Auto"/>  <!-- filter bar -->
      <RowDefinition Height="*"/>     <!-- list -->
      <RowDefinition Height="Auto"/>  <!-- action bar + status -->
      <RowDefinition Height="Auto"/>  <!-- title-block strip -->
    </Grid.RowDefinitions>
    ...
  </Grid>
</Window>
```

Stable ids for testing (rule 11), for example in the action bar, the filter bar and a card template:

```xml
<TextBox x:Name="SearchBox" AutomationProperties.AutomationId="SearchBox" AutomationProperties.Name="Search" .../>
<ComboBox AutomationProperties.AutomationId="CheckFilter" AutomationProperties.Name="Check" .../>
<TextBlock AutomationProperties.AutomationId="ShowingText" Text="{Binding ShowingText}"/>
<TextBlock AutomationProperties.AutomationId="StatusText" Text="{Binding Status}"/>
<Button Content="Refresh" AutomationProperties.AutomationId="RefreshButton" Command="{Binding RefreshCommand}"/>
<Button Content="Close" AutomationProperties.AutomationId="CloseButton" Command="{Binding CloseCommand}"/>
<!-- inside the card DataTemplate: one id per card, from the data -->
<Button AutomationProperties.AutomationId="{Binding Key, StringFormat=Card_{0}}" ...>
  <TextBlock AutomationProperties.AutomationId="{Binding Key, StringFormat=CardCount_{0}}" Text="{Binding Count}"/>
</Button>
```

`Background="{StaticResource Paper}"` on the `Window` element itself can fail because the window's own resources load after its attributes. Set the background on the root `Grid` instead, or use `DynamicResource`.

## 4. Title-block strip

A `Border` in the last row: `BorderThickness="0,1,0,0"`, ink-coloured top line, three or four cells separated by thin vertical rules: `BIMEra` | model name | date | sheet `QA-01`. Small caps-like text (12 px, letter spacing via `Typography.Capitals="AllSmallCaps"` is fine).

## 5. CSV export (plain C#, testable)

```csharp
public static string ToCsv(IEnumerable<QaRow> rows)
{
    var sb = new StringBuilder();
    sb.Append("Check,Severity,Problem,Element,Details,Element id\r\n");
    foreach (var r in rows)
        sb.Append(string.Join(",", new[] { Q(r.Check), Q(r.Severity), Q(r.Problem), Q(r.Name), Q(r.Detail), Q(r.IdText) })).Append("\r\n");
    return sb.ToString();
}
static string Q(string s)
{
    s = s ?? "";
    return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
}
// write: File.WriteAllText(path, csv, new UTF8Encoding(true));   // BOM so Excel reads it right
```

## 6. Things that go wrong in Revit specifically

| Symptom | Cause | Fix |
|---|---|---|
| `XamlParseException ... Cannot locate resource 'ui/theme.xaml'` | Wrong pack URI or Theme.xaml not built as `Page` | URI must include the AssemblyName; SDK projects build `.xaml` as `Page` automatically when `UseWPF` is true |
| Window opens behind Revit | No owner | `WindowInteropHelper.Owner = uiapp.MainWindowHandle` |
| "Starting a transaction ... outside of API context" / nothing happens on click | Revit API called from a modeless window | ExternalEvent (pattern 1) |
| Two windows open | Button clicked twice | Keep a static reference, `Activate()` the existing one |
| Revit freezes while the window loads | Long work in the constructor | Show the window, then load results via the ExternalEvent with a "Checking..." status |
| Text tiny on a 4K screen / huge on a laptop | Fixed pixel fonts with `SizeToContent` | Use the default sizes above and a resizable window; WPF scales with Windows display scaling |
