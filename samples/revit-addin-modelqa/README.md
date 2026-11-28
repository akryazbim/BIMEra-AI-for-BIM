# Revit add-in sample: Model QA (C#)

The source code of the **Model QA** add-in from Session 6, built with Claude Code and the [`revit-addin-toolkit`](../../plugins/revit-addin-toolkit/) skills. It reads the open model and lists problems; it **never changes the model**.

It checks:
- **Rooms:** not placed, not enclosed, no name
- **Views not on sheets**
- **Warnings**, grouped by kind
- **Imported CAD** (imported instead of linked)

## Two stages

| Folder | What it is |
|---|---|
| [`stage-A-basic/`](stage-A-basic/) | The basic add-in: a **BIMEra QA** ribbon tab with one button that shows the results in a message. Good for seeing the three key parts of an add-in. |
| [`stage-B-dashboard-and-msi/`](stage-B-dashboard-and-msi/) | The same checks in a **modern window** (count cards, filter, search, double-click to select and zoom, Export CSV), plus an **MSI installer project** (per-user, no admin rights). Screenshots of the window are in `docs/preview/`. |

![The Model QA window (sample data)](stage-B-dashboard-and-msi/docs/preview/1-full-1040x660.png)

## The three key parts of an add-in (find them in `src/BIMEra.ModelQA/`)

| File | Its job |
|---|---|
| `BIMEra.ModelQA.addin` | The **manifest**: tells Revit "load this DLL, start this class". Revit reads it from the Addins folder when it starts. |
| `App.cs` | The **`IExternalApplication`**: runs when Revit starts and creates the ribbon tab and button. |
| `Commands/RunModelQaCommand.cs` | The **`IExternalCommand`**: runs when you click the button. |

The checks themselves are plain C# in `Core/Model/` (no Revit API), so they can be checked by the small console projects in `tests/` without Revit.

## Build and try it

You need Windows, the **.NET SDK 10** (and SDK 8 for Revit 2025/2026), and internet for the first build (NuGet packages). Revit is only needed to run it.

In the stage folder, with **Revit closed**:

```powershell
dotnet build src\BIMEra.ModelQA\BIMEra.ModelQA.csproj -c Release -p:RevitVersion=2027
dotnet run --project tests\BIMEra.ModelQA.Tests
powershell -ExecutionPolicy Bypass -File scripts\deploy.ps1 -RevitVersion 2027
```

Start Revit 2027; if it asks about an unsigned add-in, choose **Always Load**. Open a **copy** of a model and click **BIMEra QA › Run Model QA**. To remove it: `scripts\remove.ps1 -RevitVersion 2027`.

The project builds for Revit **2023–2027** (`-p:RevitVersion=2023` … `2027`, one DLL per year). The MSI project is set up for Revit 2027; build the add-in first, then:

```powershell
dotnet build installer\BIMEra.ModelQA.Installer.wixproj -c Release
```

Easier: open the stage folder in Claude Code with the toolkit skills and ask it to build, deploy and explain each step.

## If you reuse this code for your own add-in

- Give it **new GUIDs**: the `AddInId` in the `.addin` file and the `UpgradeCode` in `installer/Package.wxs` must be unique to your add-in.
- Keep the `<PathMap>` line in the `.csproj`: it keeps your Windows user name and folder names out of the DLL.
- A compiled DLL can be decompiled; never put passwords or keys in an add-in.
