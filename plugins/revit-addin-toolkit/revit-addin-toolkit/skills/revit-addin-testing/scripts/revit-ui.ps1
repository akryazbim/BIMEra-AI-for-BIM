# revit-ui.ps1: drive Revit's windows with Windows UI Automation (built into Windows, nothing to install).
# Part of the revit-addin-testing skill (BIMEra). Run it with Windows PowerShell:
#   powershell -ExecutionPolicy Bypass -File revit-ui.ps1 -Action <action> [options]
#
# Actions
#   windows                       list running Revit processes and their windows (dialogs included)
#   tree     -Window <title>      print the controls inside a window (-Depth, default 8)
#   read     -Window <title>      print every text, box and button in a window (evidence for the report)
#   grid     -Window <title> -Id <DataGrid AutomationId>   print the rows of a list
#   select   -Window <title> -Text <text in the row> [-Id <DataGrid id>]   select the first list row that contains the text
#   click    -Window <title> (-Id <AutomationId> | -Name <text>)
#   covered  -Window <title> (-Id | -Name)                  before a mouse click: is another window on top of that control?
#   set      -Window <title> (-Id | -Name) -Text <text>     type into a text box
#   choose   -Window <title> (-Id | -Name) -Text <item>     pick an item in a drop-down (ComboBox)
#   ribbon   -Tab <tab> -Panel <panel> -Button <button internal name>   open the tab and press the add-in's button
#   dialog   [-Title <title>]     show open Revit dialogs: title, text, buttons
#   dialog   -Title <title> -Answer <button text>          press a button in that dialog (only when the user agreed)
#   front    [-Window <title>]    bring Revit, or the add-in's window, to the front and make it active (before computer use)
#   move     -Window <title> -X <px> -Y <px>                move the add-in's window (e.g. out from under another app)
#   closewindow -Window <title>   close an add-in's window
#   closerevit                    close Revit (only a Revit you started). Never answers "save?" itself.
#
# Common options: -RevitPid <id> when more than one Revit is running. -Window matches part of the title.
# It never saves, deletes or force-closes anything.
param(
  [Parameter(Mandatory = $true)]
  [ValidateSet('windows', 'tree', 'read', 'grid', 'select', 'click', 'covered', 'set', 'choose', 'ribbon', 'dialog', 'front', 'move', 'closewindow', 'closerevit')]
  [string]$Action,
  [int]$RevitPid = 0,
  [string]$Window = '',
  [string]$Id = '',
  [string]$Name = '',
  [string]$Text = '',
  [string]$Tab = '',
  [string]$Panel = '',
  [string]$Button = '',
  [string]$Title = '',
  [string]$Answer = '',
  [int]$Depth = 8,
  [int]$X = 0,
  [int]$Y = 0,
  [int]$TimeoutSec = 20
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type @"
using System; using System.Text; using System.Runtime.InteropServices; using System.Collections.Generic;
public static class RevitUiWin32 {
  public delegate bool EnumProc(IntPtr h, IntPtr l);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
  [DllImport("user32.dll")] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  public static List<IntPtr> Windows(uint pid) {
    var r = new List<IntPtr>();
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid && IsWindowVisible(h)) r.Add(h); return true; }, IntPtr.Zero);
    return r;
  }
  public static string Title(IntPtr h) { var s = new StringBuilder(512); GetWindowText(h, s, 512); return s.ToString(); }
  public static string Class(IntPtr h) { var s = new StringBuilder(256); GetClassName(h, s, 256); return s.ToString(); }
}
"@

$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$TrueCond = [System.Windows.Automation.Condition]::TrueCondition
function Cond($prop, $value) { New-Object System.Windows.Automation.PropertyCondition($prop, $value) }
function Short([string]$s) { if ($null -eq $s) { return '' }; ($s -replace "`r?`n", ' / ').Trim() }
function Kind($el) { $el.Current.ControlType.ProgrammaticName -replace 'ControlType\.', '' }

function Get-RevitProcess {
  $all = @(Get-Process -Name Revit -ErrorAction SilentlyContinue)
  if ($RevitPid) { $p = $all | Where-Object Id -eq $RevitPid; if (-not $p) { throw "No Revit with process id $RevitPid." }; return $p }
  if ($all.Count -eq 0) { throw 'Revit is not running.' }
  if ($all.Count -gt 1) { throw ("More than one Revit is running (process ids: " + (($all | ForEach-Object Id) -join ', ') + "). Pass -RevitPid.") }
  return $all[0]
}
function Get-MainWindow($proc) {
  foreach ($h in [RevitUiWin32]::Windows([uint32]$proc.Id)) {
    if ([RevitUiWin32]::Title($h) -like 'Autodesk Revit*') { return $AE::FromHandle($h) }
  }
  throw "Revit (process $($proc.Id)) has no main window yet: it may still be starting, or a dialog is open (try -Action dialog)."
}
# A window by part of its title: Revit's own top-level windows first, then windows owned by Revit (add-in windows appear inside the main window).
function Find-Window($proc, [string]$part) {
  $deadline = (Get-Date).AddSeconds($TimeoutSec)
  do {
    foreach ($h in [RevitUiWin32]::Windows([uint32]$proc.Id)) {
      if ([RevitUiWin32]::Title($h) -like "*$part*") { return $AE::FromHandle($h) }
    }
    try {
      $main = Get-MainWindow $proc
      foreach ($w in $main.FindAll($TS::Children, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::Window)))) {
        if ($w.Current.Name -like "*$part*") { return $w }
      }
    } catch { }
    Start-Sleep -Milliseconds 500
  } while ((Get-Date) -lt $deadline)
  throw "No window with '$part' in its title (waited $TimeoutSec s). Use -Action windows to list them."
}
function Find-Control($win) {
  if ($Id) { $c = $win.FindFirst($TS::Descendants, (Cond $AE::AutomationIdProperty $Id)) }
  elseif ($Name) {
    $c = $win.FindFirst($TS::Descendants, (Cond $AE::NameProperty $Name))
    if (-not $c) { $c = $win.FindAll($TS::Descendants, $TrueCond) | Where-Object { (Short $_.Current.Name) -eq (Short $Name) } | Select-Object -First 1 }
  }
  else { throw 'Give -Id (AutomationId, preferred) or -Name (the visible text).' }
  if (-not $c) { throw "Control not found (Id='$Id' Name='$Name'). Use -Action tree to see the names." }
  return $c
}
function Press($el) {
  $pats = $el.GetSupportedPatterns()
  if ($pats -contains [System.Windows.Automation.InvokePattern]::Pattern) { $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); return 'invoked' }
  if ($pats -contains [System.Windows.Automation.TogglePattern]::Pattern) { $el.GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle(); return 'toggled' }
  if ($pats -contains [System.Windows.Automation.SelectionItemPattern]::Pattern) { $el.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); return 'selected' }
  if ($pats -contains [System.Windows.Automation.ExpandCollapsePattern]::Pattern) { $el.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand(); return 'expanded' }
  throw "'$(Short $el.Current.Name)' can't be pressed with UI Automation (no Invoke/Toggle/Select pattern). Use computer use, or ask the user to click it."
}
function Show($el, $lvl) {
  if ($lvl -gt $Depth) { return }
  $c = $el.Current
  $line = ('  ' * $lvl) + "[$(Kind $el)] '$(Short $c.Name)'"
  if ($c.AutomationId) { $line += " id='$($c.AutomationId)'" }
  if (-not $c.IsEnabled) { $line += ' (disabled)' }
  try { $v = $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value; if ($v -and $v -ne $c.Name) { $line += " value='$(Short $v)'" } } catch { }
  $line
  foreach ($k in $el.FindAll($TS::Children, $TrueCond)) { Show $k ($lvl + 1) }
}
function Dialogs($proc) {
  foreach ($h in [RevitUiWin32]::Windows([uint32]$proc.Id)) {
    if ([RevitUiWin32]::Class($h) -eq '#32770') { [pscustomobject]@{ Handle = $h; Title = [RevitUiWin32]::Title($h) } }
  }
}

switch ($Action) {
  'windows' {
    $all = @(Get-Process -Name Revit -ErrorAction SilentlyContinue)
    if ($all.Count -eq 0) { 'No Revit is running.'; break }
    foreach ($p in $all) {
      "Revit process $($p.Id), started $($p.StartTime.ToString('HH:mm:ss')), $($p.Path)"
      foreach ($h in [RevitUiWin32]::Windows([uint32]$p.Id)) {
        $t = [RevitUiWin32]::Title($h); $cls = [RevitUiWin32]::Class($h)
        if (-not $t) { continue }
        $kind = if ($cls -eq '#32770') { 'DIALOG' } elseif ($t -like 'Autodesk Revit*') { 'main' } else { 'window' }
        "  [$kind] $t"
      }
      try { $main = Get-MainWindow $p; foreach ($w in $main.FindAll($TS::Children, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::Window)))) { if ($w.Current.Name) { "  [add-in window] $($w.Current.Name)" } } } catch { }
    }
  }
  'tree' { $p = Get-RevitProcess; $w = if ($Window) { Find-Window $p $Window } else { Get-MainWindow $p }; Show $w 0 }
  'read' {
    $p = Get-RevitProcess; $w = Find-Window $p $Window
    "Window: $($w.Current.Name)"
    foreach ($el in $w.FindAll($TS::Descendants, $TrueCond)) {
      $k = Kind $el
      if ($k -notin 'Text', 'Edit', 'Button', 'ComboBox', 'CheckBox', 'RadioButton') { continue }
      $line = "[$k] '$(Short $el.Current.Name)'"
      if ($el.Current.AutomationId) { $line += " id='$($el.Current.AutomationId)'" }
      if (-not $el.Current.IsEnabled) { $line += ' (disabled)' }
      try { $v = $el.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value; if ($v -ne $null -and $v -ne $el.Current.Name) { $line += " value='$(Short $v)'" } } catch { }
      try { $s = $el.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern).Current.GetSelection(); if ($s.Count) { $line += " selected='$(Short $s[0].Current.Name)'" } } catch { }
      $line
    }
  }
  'grid' {
    $p = Get-RevitProcess; $w = Find-Window $p $Window
    $g = if ($Id) { $w.FindFirst($TS::Descendants, (Cond $AE::AutomationIdProperty $Id)) } else { $w.FindFirst($TS::Descendants, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::DataGrid))) }
    if (-not $g) { throw 'No list (DataGrid) found. Give -Id, or use -Action tree.' }
    $rows = $g.FindAll($TS::Children, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::DataItem)))
    "Rows visible to UI Automation: $($rows.Count) (a long list may only expose the rows on screen)"
    $i = 0
    foreach ($r in $rows) { $i++; $cells = $r.FindAll($TS::Children, $TrueCond) | ForEach-Object { Short $_.Current.Name }; "$i. " + ($cells -join ' | ') }
  }
  'select' {
    if (-not $Text) { throw 'Give -Text: some text that appears in the row (e.g. an element name).' }
    $p = Get-RevitProcess; $w = Find-Window $p $Window
    $g = if ($Id) { $w.FindFirst($TS::Descendants, (Cond $AE::AutomationIdProperty $Id)) } else { $w.FindFirst($TS::Descendants, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::DataGrid))) }
    if (-not $g) { throw 'No list (DataGrid) found. Give -Id, or use -Action tree.' }
    $row = $null
    foreach ($r in $g.FindAll($TS::Children, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::DataItem)))) {
      $cells = ($r.FindAll($TS::Children, $TrueCond) | ForEach-Object { Short $_.Current.Name }) -join ' | '
      if ($cells -like "*$Text*") { $row = $r; break }
    }
    if (-not $row) { throw "No visible row contains '$Text'. Search or filter the list first (long lists only expose the rows on screen)." }
    try { $row.GetCurrentPattern([System.Windows.Automation.ScrollItemPattern]::Pattern).ScrollIntoView() } catch { }
    $row.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    "Selected the row: $cells"
  }
  'choose' {
    if (-not $Text) { throw 'Give -Text: the item to pick.' }
    $p = Get-RevitProcess; $w = Find-Window $p $Window; $c = Find-Control $w
    $ec = $c.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern); $ec.Expand(); Start-Sleep -Milliseconds 400
    $item = $c.FindAll($TS::Descendants, (Cond $AE::ControlTypeProperty ([System.Windows.Automation.ControlType]::ListItem))) | Where-Object { (Short $_.Current.Name) -eq $Text -or ($_.FindFirst($TS::Descendants, (Cond $AE::NameProperty $Text))) } | Select-Object -First 1
    if (-not $item) { try { $ec.Collapse() } catch { }; throw "No item '$Text' in the drop-down. Use -Action tree to see the items." }
    $item.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
    try { $ec.Collapse() } catch { }
    "Picked '$Text' in '$(Short $c.Current.Name)'."
  }
  'click' { $p = Get-RevitProcess; $w = Find-Window $p $Window; $c = Find-Control $w; $r = Press $c; "'$(Short $c.Current.Name)' $r." }
  'covered' {
    # Before a computer-use mouse click: is anything (another app, a pop-up) on top of this control?
    $p = Get-RevitProcess; $w = Find-Window $p $Window; $c = Find-Control $w
    $r = $c.Current.BoundingRectangle
    if ($r.IsEmpty) { "'$(Short $c.Current.Name)' is not on screen (hidden or scrolled away)."; break }
    $pt = New-Object System.Windows.Point(($r.X + $r.Width / 2), ($r.Y + $r.Height / 2))
    $top = $AE::FromPoint($pt)
    $owner = (Get-Process -Id $top.Current.ProcessId -ErrorAction SilentlyContinue).ProcessName
    $walker = [System.Windows.Automation.TreeWalker]::RawViewWalker; $e = $top; $inside = $false
    while ($e) { if ([System.Windows.Automation.Automation]::Compare($e, $c)) { $inside = $true; break }; $e = $walker.GetParent($e) }
    if ($inside) { "'$(Short $c.Current.Name)' is visible and on top: a mouse click at its centre reaches it." }
    else { "'$(Short $c.Current.Name)' is COVERED by the program '$owner'. A mouse click there would go to $owner, not to the add-in. Run -Action front -Window '$Window', move the add-in window (-Action move), or press the button with -Action click." }
  }
  'set' {
    $p = Get-RevitProcess; $w = Find-Window $p $Window; $c = Find-Control $w
    $c.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Text); "Typed '$Text' into '$(Short $c.Current.Name)'."
  }
  'ribbon' {
    if (-not ($Tab -and $Panel -and $Button)) { throw 'Give -Tab, -Panel and -Button (the button''s internal name from PushButtonData, not its label).' }
    $p = Get-RevitProcess; $main = Get-MainWindow $p
    $t = $main.FindFirst($TS::Descendants, (Cond $AE::AutomationIdProperty $Tab))
    if (-not $t) { throw "Ribbon tab '$Tab' not found: the add-in didn't load, or a model isn't open yet (Revit's Home screen has no ribbon)." }
    Press $t | Out-Null; Start-Sleep -Milliseconds 800
    $bid = "CustomCtrl_%CustomCtrl_%$Tab%$Panel%$Button"
    $b = $main.FindFirst($TS::Descendants, (Cond $AE::AutomationIdProperty $bid))
    if (-not $b) { throw "Button '$bid' not found on tab '$Tab'. Check the panel and button names in App.cs, or use -Action tree." }
    if (-not $b.Current.IsEnabled) { throw "Button '$Button' is greyed out (for example: no model open, or the command isn't available in this view)." }
    Press $b | Out-Null; "Pressed '$(Short $b.Current.Name)' on tab '$Tab'."
  }
  'dialog' {
    $procs = if ($RevitPid) { @(Get-RevitProcess) } else { @(Get-Process -Name Revit -ErrorAction SilentlyContinue) }
    $found = @(foreach ($p in $procs) { Dialogs $p | Where-Object { -not $Title -or $_.Title -like "*$Title*" } | ForEach-Object { $_ | Add-Member Pid $p.Id -PassThru } })
    if ($found.Count -eq 0) { 'No Revit dialog is open' + $(if ($Title) { " with '$Title' in its title" } else { '' }) + '.'; break }
    if (-not $Answer) {
      foreach ($d in $found) {
        "DIALOG (Revit $($d.Pid)): $($d.Title)"
        $el = $AE::FromHandle($d.Handle)
        foreach ($c in $el.FindAll($TS::Descendants, $TrueCond)) {
          $k = Kind $c; $n = Short $c.Current.Name; if (-not $n) { continue }
          if ($c.Current.AutomationId -match '^CommandButton_\d+$' -or $k -eq 'Button') { "  button: '$n'" } elseif ($k -eq 'Text') { "  text: $n" }
        }
      }
      break
    }
    if (-not $Title) { throw 'To answer a dialog, give its -Title too, so the wrong dialog is never answered.' }
    if ($found.Count -gt 1) { throw 'More than one matching dialog is open. Pass -RevitPid and a longer -Title.' }
    $d = $found[0]; $el = $AE::FromHandle($d.Handle)
    $target = $el.FindAll($TS::Descendants, $TrueCond) | Where-Object { (Short $_.Current.Name) -eq $Answer } | Select-Object -First 1
    if (-not $target) { throw "No button '$Answer' in '$($d.Title)'." }
    if ($target.Current.AutomationId -match '^CommandButton_(\d+)$') {
      # Revit's TaskDialog command buttons don't support UI Automation clicks; TDM_CLICK_BUTTON presses them the way Windows does.
      [void][RevitUiWin32]::SendMessage($d.Handle, 0x0466, [IntPtr][int]$Matches[1], [IntPtr]::Zero)
    } else { Press $target | Out-Null }
    Start-Sleep -Milliseconds 800
    "Answered '$($d.Title)' with '$Answer'."
  }
  'front' {
    $p = Get-RevitProcess
    $h = if ($Window) { [IntPtr](Find-Window $p $Window).Current.NativeWindowHandle } else { [IntPtr]$p.MainWindowHandle }
    if ($h -eq [IntPtr]::Zero) { throw 'That window has no handle yet (Revit still starting?).' }
    if ([RevitUiWin32]::IsIconic($h)) { [void][RevitUiWin32]::ShowWindow($h, 9) }
    # Windows only lets the active program change the foreground window; a harmless Alt key press allows it.
    [RevitUiWin32]::keybd_event(0x12, 0, 0, [UIntPtr]::Zero); [RevitUiWin32]::keybd_event(0x12, 0, 2, [UIntPtr]::Zero)
    [void][RevitUiWin32]::SetForegroundWindow($h); Start-Sleep -Milliseconds 500
    if ([RevitUiWin32]::GetForegroundWindow() -eq $h) { 'In front and active.' } else { 'Windows did not bring it to the front; ask the user to click Revit in the taskbar.' }
  }
  'move' {
    # Move the add-in's window (top-left corner to -X, -Y in screen pixels), e.g. away from another program's window.
    $p = Get-RevitProcess; $w = Find-Window $p $Window
    $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Move($X, $Y); "Moved '$($w.Current.Name)' to $X, $Y."
  }
  'closewindow' {
    $p = Get-RevitProcess; $w = Find-Window $p $Window
    $wn = $w.Current.Name
    $w.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close(); "Closed '$wn'."
  }
  'closerevit' {
    $p = Get-RevitProcess; $main = Get-MainWindow $p
    $main.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
    $deadline = (Get-Date).AddSeconds([Math]::Max($TimeoutSec, 90))
    while ((Get-Date) -lt $deadline) {
      Start-Sleep 2
      if (-not (Get-Process -Id $p.Id -ErrorAction SilentlyContinue)) { "Revit $($p.Id) has closed."; return }
      $d = @(Dialogs $p)
      if ($d.Count) { "Revit is asking: '$($d[0].Title)'. Nothing was answered. Run -Action dialog to read it; answer 'No'/'Don't save' only for a model COPY, or ask the user."; return }
    }
    "Revit $($p.Id) is still running after the wait. Ask the user to look at it; don't force-close it."
  }
}
