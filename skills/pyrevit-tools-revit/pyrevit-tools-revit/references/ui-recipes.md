# UI recipes (pyRevit 7 forms, IronPython 2.7, Revit 2023-2027)

All of these need IronPython (pyRevit's default). They raise `PyRevitCPythonNotSupported` under `#! python3`.

## Messages and questions

```python
from pyrevit import forms
forms.alert("Done: renamed 3 sheets.", title="Sheet Standardiser")
if not forms.alert("Rename 3 sheets?", title="Sheet Standardiser", yes=True, no=True):
    script.exit()
forms.alert("No sheets in this model.", exitscript=True)          # show and stop
```

## Pick from a list

```python
picked = forms.SelectFromList.show(["Walls", "Doors", "Rooms"], title="Pick categories",
                                   multiselect=True, button_name="Use these")
if not picked:
    script.exit()
views = forms.select_views(title="Pick views")          # ready-made pickers: select_sheets, select_levels
```
There is no `forms.select_from_list` function; it's the `SelectFromList.show` class method.

## Ask for text or a number

```python
prefix = forms.ask_for_string(default="A-", prompt="Prefix for view names:", title="Prefix")
if prefix is None:            # user pressed Cancel
    script.exit()
```

## Progress bar (long loops)

```python
with forms.ProgressBar(title="Checking {value} of {max_value}", cancellable=True) as pb:
    for i, el in enumerate(elements):
        if pb.cancelled:
            break
        pb.update_progress(i + 1, len(elements))
```

## Output window: tables with click-to-select

```python
output = script.get_output()
output.set_title("Duct Openings")
output.print_md("## Preview")
output.print_table([[output.linkify(wall.Id, "W-01"), "400x300", "New"]],
                   columns=["Wall", "Duct size", "Status"])
output.print_md("Select all: " + output.linkify([e.Id for e in created], "5 new openings"))
```
`linkify` takes one ElementId or a list, plus an optional label. Clicking selects and zooms in Revit.
Watch out: the output window can open **behind** a maximised Revit window when an alert follows it.

## A WPF window (XAML) for a real dashboard

**Import order matters:** `from pyrevit import forms` first (it loads the WPF assemblies), then any `from System.Windows... import ...`. The other way round fails on a real click with `ImportError: No module named Windows`, even if it worked when tested through the pyRevit agent.

`ui.xaml` next to `script.py` (name elements with `x:Name`, wire events to method names):
```xml
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Model QA" Width="900" Height="600" Background="#F6F3EC" Foreground="#15253A">
  <DockPanel Margin="12">
    <TextBox x:Name="search_box" DockPanel.Dock="Top" TextChanged="filter_changed"/>
    <Button Content="Close" DockPanel.Dock="Bottom" Click="close_clicked"/>
    <ListView x:Name="issues" MouseDoubleClick="zoom_clicked">
      <ListView.View><GridView>
        <GridViewColumn Header="Problem" DisplayMemberBinding="{Binding Problem}"/>
        <GridViewColumn Header="Element" DisplayMemberBinding="{Binding Name}"/>
      </GridView></ListView.View>
    </ListView>
  </DockPanel>
</Window>
```
```python
import os
from pyrevit import forms, revit
from pyrevit.framework import List
from Autodesk.Revit import DB

class Row(object):                       # plain attributes: WPF binds to them
    def __init__(self, problem, name, ids):
        self.Problem, self.Name, self.Ids = problem, name, ids

class QAWindow(forms.WPFWindow):
    def __init__(self, rows):
        forms.WPFWindow.__init__(self, os.path.join(os.path.dirname(__file__), "ui.xaml"))
        self.rows = rows
        self.issues.ItemsSource = rows
    def filter_changed(self, sender, args):
        if getattr(self, "rows", None) is None:      # events can fire while the XAML loads
            return
        t = self.search_box.Text.lower()
        self.issues.ItemsSource = [r for r in self.rows if t in r.Problem.lower()]
    def zoom_clicked(self, sender, args):
        ids = [i for r in self.issues.SelectedItems for i in r.Ids]
        try:
            revit.uidoc.Selection.SetElementIds(List[DB.ElementId](ids))
            revit.uidoc.ShowElements(List[DB.ElementId](ids))
        except Exception as err:
            forms.alert("Revit could not show it: {}".format(err))
    def close_clicked(self, sender, args):
        self.Close()

QAWindow(rows).show_dialog()             # modal: Revit API calls from buttons are allowed
```
Notes: with a **sheet** active, `ShowElements` makes Revit ask to search closed views (OK works). A view can be opened with `uidoc.RequestViewChange(view)`; it happens after the modal window closes. Fonts that aren't installed fall back silently, so list a fallback (`"IBM Plex Sans, Segoe UI"`).

## Save a CSV (Excel-friendly)

```python
path = forms.save_file(file_ext="csv", default_name="model_QA.csv")
if path:
    with io.open(path, "w", encoding="utf-8", newline="") as f:
        f.write(u"﻿Check,Element\r\n")          # BOM once, so Excel reads UTF-8
        for r in rows:
            f.write(u'"{}","{}"\r\n'.format(r.Problem.replace('"', '""'), r.Name.replace('"', '""')))
```
Don't use `encoding="utf-8-sig"` in IronPython: it writes the BOM on every `write()` call.

## Logging (only for multi-step tools)

```python
import logging, os
from pyrevit import script
LOG = os.path.join(os.environ["APPDATA"], "pyRevit", "BIMEra Demo", "model_qa.log")
log = logging.getLogger("BIMEra.ModelQA")      # Python logger for the file
if not log.handlers:                            # the engine can be reused between clicks
    if not os.path.isdir(os.path.dirname(LOG)):
        os.makedirs(os.path.dirname(LOG))
    h = logging.FileHandler(LOG)
    h.setFormatter(logging.Formatter("%(asctime)s %(levelname)s %(message)s"))
    log.addHandler(h)
    log.setLevel(logging.INFO)
script.get_logger().warning("shown in pyRevit's output")   # pyRevit's wrapper: no .handlers
```
