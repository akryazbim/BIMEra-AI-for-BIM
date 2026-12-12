# Checklist: Revit add-ins, pyRevit extensions, Dynamo

All three run **inside Revit with the user's full permissions**: they can change or delete anything in the open model, read and write files, and reach the internet.

## Revit add-ins (C#)
- **`.addin` manifest:** which DLL it loads, and whether it's an `Application` (runs at every Revit start) or a `Command` (runs only when clicked). Startup code deserves the closest look.
- **Source available (`.cs`):** read `OnStartup`, event handlers (`DocumentOpened`, `DocumentSaved`, `Idling`, `ApplicationInitialized`) and every command's `Execute`.
- **Only a DLL:** you can't read it directly. In Claude Code, if `ilspycmd` is installed, decompile it to C# into a separate output folder and review that (decompiling reads the DLL; it does not run it). Otherwise give **HIGH RISK, code not reviewed**, and say why.
- Red flags:
  - network calls (`HttpClient`, `WebClient`, `WebRequest`, sockets), especially in startup or document events
  - sending model paths, file names, user names or model content anywhere
  - `Assembly.Load(byte[])` or downloading DLLs
  - `Process.Start`
  - `DllImport` of `kernel32` (`VirtualProtect`, `WriteProcessMemory`)
  - registry writes
  - deleting files outside its own folder
  - silent mass `Document.Delete`
  - closing or saving models without asking
- Normal: commands that change the model inside a named transaction the user can Undo; a licence or update check to the vendor's own documented address, **if the README says so**.

## pyRevit extensions
- Folder layout: `*.extension/*.tab/*.panel/*.pushbutton/script.py` (also `.pulldown`, `.stack`, `.smartbutton`), plus `lib/` and `hooks/`.
- **`hooks/` scripts run automatically** on Revit events (start-up, doc opened or saved, command run). Check them first.
- `.smartbutton` scripts run code at start-up (`__selfinit__`).
- Red flags in Python:
  - `urllib`, `requests`, `http.client`, `System.Net` calls
  - `subprocess` and `os.system`
  - `exec`, `eval`, `compile`, `base64`
  - reading user folders
  - writing outside the extension's folder
  - code that runs on import rather than on click

## Dynamo
- `.dyn` files are JSON. Python Script and Code Block nodes hold code as text, so search inside for `import`, `urllib`, `System.Net`, `subprocess`, `exec`.
- Packages (`pkg.json`, `bin/*.dll`, `extra/`): DLLs need decompiling, as for add-ins. Note any node that downloads, uploads or runs processes.

## Report
Say plainly whether it **can change the model** (and whether that's one Undo step), whether it **runs without being clicked** (startup code, hooks, events), and whether it **talks to the internet**.
