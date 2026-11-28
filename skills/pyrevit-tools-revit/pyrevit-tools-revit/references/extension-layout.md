# Extension layout (pyRevit 7, Revit 2023-2027)

A button is a folder. Folder names (with their suffix) become the ribbon.

```text
<team folder or %APPDATA%\pyRevit\Extensions>\
  BIMEra Demo.extension\              one extension = one ribbon tab (or several)
    extension.json                    optional; needed only for pyRevit's public catalog
    lib\                              shared Python code; on sys.path for every button
      bimera_demo\
        __init__.py
        sheets.py                     logic only: takes doc, returns rows; no dialogs
    BIMEra Demo.tab\                  the ribbon tab
      bundle.yaml                     optional: layout (panel order)
      Standards.panel\                a panel on that tab
        Sheet Standardiser.pushbutton\
          script.py                   runs on click
          config.py                   optional: runs on Shift+click (e.g. open the settings)
          bundle.yaml                 title, tooltip, author, context
          sheet_rules.json            the tool's settings, editable by the user
          icon.png                    96 x 96 px, transparent, for the light theme
          icon.dark.png               same, for Revit's dark theme
```

Rules:
- The suffixes are required: `.extension`, `.tab`, `.panel`, `.pushbutton`. Group buttons with `.pulldown` or `.stack` (put `.pushbutton` folders inside).
- The **search path** is the folder that *contains* `*.extension` folders. `%APPDATA%\pyRevit\Extensions` is always searched; add others with `pyrevit extensions paths add "<folder>"`.
- Shared code goes in `lib\`. Give the package a unique name (`bimera_demo`), so it can't clash with another extension's modules. pyRevit can reuse a button's engine between clicks: don't read `revit.doc` at module import time, read it inside functions.
- After any change to files: **Reload** (pyRevit tab › Reload). Changes to `lib\` modules may need a reload too, because imported modules are cached.

## bundle.yaml (button)

```yaml
title: Sheet Standardiser
tooltip: >-
  Renames every sheet's number and name to the project standard.
  Shows a preview first; one Ctrl+Z undoes it. Shift+click opens the rules file.
author: BIMEra
context: doc-project
```

- `context` greys the button out when it can't work: `doc-project` (a project is open), `doc-family`, `selection`, `zero-doc` (only when no model is open), `active-3d-view`, or a category such as `OST_Rooms`. Without `context`, a button is disabled when no model is open.
- Other keys: `highlight: new`, `min_revit_version` / `max_revit_version` (e.g. `min_revit_version: 2024` greys the button out on 2023; use only when the tool needs a newer API), `help_url`, and an `engine:` block of true/false flags (`clean`, `full_frame`, `persistent`). Choosing CPython is not a bundle.yaml key in 7.0.1; it's the first line `#! python3` (and then pyRevit's forms don't work).
- Put metadata in bundle.yaml, not in `__title__` / `__doc__` variables (inline metadata is deprecated since pyRevit 6.5).

## bundle.yaml (tab or panel ordering)

```yaml
layout:
  - Standards
  - Coordination
  - QA
```
Names without the suffix. **Since pyRevit 6.4 a child not listed is hidden**, so list every panel/button. A reload may not reorder panels that are already on the ribbon (check after restarting Revit).

## Icons

- PNG, square, **96 x 96 px**, transparent background (pyRevit warns above 96 px; its own icons are 96 x 96).
- `icon.dark.png` is used when Revit runs the dark theme (Revit 2024+). Without it, `icon.png` is used in both themes, so a dark-ink icon can vanish on the dark ribbon.
