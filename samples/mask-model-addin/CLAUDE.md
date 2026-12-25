# Mask Model: how to work in this project

A Revit add-in (C#, WPF) with one button. It saves a detached copy of the open model with private names replaced by codes. The person you help may never have programmed: explain in plain words, and say what you will change before you change it.

## Rules

- **Never weaken the masking silently.** If a change could leave a real name readable, say so.
- **Never open, print or commit** the files in `%LOCALAPPDATA%\BIMEra\RevitMCP\masks`. They hold real names. Never commit `.rvt` files.
- **The real model must not change.** `ModelMasker` works on a temporary copy of the saved file; keep it that way.
- Keep codes in the form `words number` with three digits or more ("Room 004"). Tools that turn codes back depend on it.
- Keep the format and folder of the list in `MaskNames.cs`. Older masked copies depend on it.
- Make the smallest change that does the job. One idea per commit.
- Test on a **copy** of a model.

## Build and install

Ask for the Revit year if you don't know it (2023–2027). Revit must be closed for the second command.

```powershell
dotnet build src\BIMEra.MaskModel\BIMEra.MaskModel.csproj -c Release -p:RevitVersion=2027
powershell -ExecutionPolicy Bypass -File scripts\deploy.ps1 -RevitVersion 2027
```

The person starts Revit, answers its question about the unsigned add-in, and clicks **BIMEra Mask › Mask Model**.

## Where things are (`src/BIMEra.MaskModel/`)

- `ModelMasker.cs`: `MaskAll` lists the steps in order. `CollectParameters` picks parameter values, `CollectNames` picks names (levels, rooms, sheets, revisions…), `CollectTexts` picks text on drawings, `CollectFilters` keeps schedules and view filters working, `Check` looks for real values that are left.
- `MaskNames.cs`: `Code(kind, real)` gives a real value its code and remembers it. The same value always gets the same code.
- `MaskModelWindow.xaml(.cs)`: the tick boxes. `MaskOptions` in `MaskNames.cs` remembers them.
- `FieldNames.cs`: Revit's field names that hold private data.

## Revit rules worth knowing

- An issued revision is locked: change it inside `Unissued(...)`.
- Some values can't be changed (read-only parameters, elements in groups). `Apply` skips those and reports them; don't hide that report.
- The code must build for .NET Framework 4.8 (Revit 2023–2024), .NET 8 (2025–2026) and .NET 10 (2027).
