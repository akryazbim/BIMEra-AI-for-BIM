---
name: revit-addin-dev
description: Use when creating, changing, building or fixing a Revit add-in in C# (Revit 2023-2027), for example "make a Revit add-in that...", "add a ribbon button", "my add-in doesn't load", "make it work in Revit 2024 too", "the build fails because the DLL is in use". Gives the project layout, the .addin manifest, ribbon set-up, transactions, error handling, multi-targeting (.NET Framework 4.8 / .NET 8 / .NET 10), security rules and plain-English explanations for people who don't program.
---

# Revit add-ins in C# (BIMEra)

Written by BIMEra for Session 6. Version 1.1, 27 Nov 2026 (1.1: the template keeps build paths and your user name out of the DLL).

## Who you are working for

The user is usually a BIM professional who has **never programmed** and will not read the code. So you must:

1. **Before writing files**, say in plain words: the add-in's name, the ribbon tab, panel and button names, the project folder, the Revit year(s), and what the add-in will **read** and what it will **change** in a model.
2. **After writing**, give a short table: each file, and what it is for, in one plain sentence (no jargon; if a term is unavoidable, explain it once: "a DLL is the compiled add-in, the file Revit actually loads").
3. Always say:
   - **what it changes** in the model (or "nothing: it only reads"),
   - **how to undo** it (one Ctrl+Z, or "nothing to undo"),
   - **what it can't do** (its limits, the cases it skips),
   - **how to load it** (close Revit, deploy, start Revit, answer the "Always Load" prompt).
4. Never claim it works until it has been **built** and **clicked in Revit**. Say exactly what was tested (built? loaded? clicked? which Revit year?) and what wasn't. Use the `revit-addin-testing` skill for this.
5. Keep the user's `CLAUDE.md` up to date (status, decisions) at the end of each step.

## Security rules (always; tell the user if a request breaks one)

An add-in runs with the user's full Windows rights inside Revit. So the code you write must:

1. **No network.** No `HttpClient`, `WebClient`, sockets, sending e-mail, or calling web services, unless the user asked for it in plain words and you explained what is sent where.
2. **Files only where agreed.** Read or write files only in a folder the user picks (a Save/Open dialog) or a folder written in `CLAUDE.md`. Never touch system folders, other add-ins' folders or the user's profile beyond that.
3. **No external processes.** No `Process.Start`, PowerShell, cmd, or running other programs from the add-in. (Opening a folder in Explorer after an export is fine only if the user asked.)
4. **Read-only first.** A checking tool uses `[Transaction(TransactionMode.ReadOnly)]`, so Revit itself refuses any change. Only use `Manual` when the tool must change the model.
5. **Preview before any change.** A tool that changes the model first shows what it will change (a list and a count) and asks Yes/No. Then it makes all changes in **one transaction** = one Ctrl+Z.
6. **No deleting** unless the user asked for deleting, saw the list, and confirmed.
7. **No secrets in code, no personal details in the DLL.** No passwords, keys, tokens or personal paths in the source. A compiled DLL can be read by anyone (see below). By default the compiler also writes the full build folder into the DLL (for example `C:\Users\<name>\...\BIMEra.ModelQA.pdb`), which gives away the Windows user name: always keep the template's `<PathMap>$(MSBuildProjectDirectory)=.</PathMap>` line. Before sharing, check the shipped DLL doesn't contain your user name (a text search of the DLL, or a free decompiler such as ILSpy).
8. **No reflection tricks, no loading other DLLs at run time, no code from text** (`Assembly.Load`, `CSharpCodeProvider`, `dynamic` code). Keep it plain.
9. **Only the NuGet packages listed in the template.** Each extra package is code from someone else, and in Revit 2025+ two add-ins with different versions of the same package can clash. Ask first.

Say this honestly when the user asks about protecting their code: **a compiled DLL can be decompiled** back to readable C# with free tools (ILSpy, dnSpy). An add-in gives you control (your own code, no pyRevit dependency, one file to share), **not secrecy**. Obfuscation (for example the free `obfuscar` tool) renames things to make the decompiled code harder to read; it only raises the bar. Never put anything secret in an add-in. And a badly written add-in can crash Revit too: that's why every entry point catches errors.

## What an add-in is (explain this once, in these words)

- **The DLL** is the compiled add-in. You write C# files; `dotnet build` turns them into one `.dll` file.
- **The `.addin` file** is Revit's address book: it tells Revit "load this DLL and start this class". Revit reads every `.addin` file in its Addins folder **when it starts**. No `.addin` file = Revit never sees the add-in.
- **`IExternalApplication`** runs once when Revit starts: it builds the ribbon (tab, panel, buttons).
- **`IExternalCommand`** is what one button does when clicked.
- **A transaction** is Revit's "one undo step". Every model change must happen inside one. If anything goes wrong inside it, roll it back and the model is exactly as before.

## Project layout (use this unless the project already has one)

```
<ProjectFolder>\
  CLAUDE.md                       project memory: goal, years, rules, status, decisions
  src\<AddinName>\
    <AddinName>.csproj            build settings: which Revit years, which .NET
    Directory.Build.props         keeps each Revit year's build files apart
    <AddinName>.addin             the address book for Revit
    App.cs                        IExternalApplication: the ribbon tab, panel, buttons
    Commands\<Name>Command.cs     IExternalCommand: what a button does
    Core\                         checks/logic that use the Revit API
    Core\Model\                   plain C# (no Revit API) so it can be tested outside Revit
    UI\                           WPF windows (see the revit-addin-ui skill)
    Resources\                    icons (16 and 32 px PNG)
  tests\<AddinName>.Tests\        logic tests that run without Revit (revit-addin-testing skill)
  scripts\deploy.ps1              copies the build into Revit's Addins folder (Revit must be closed)
  scripts\remove.ps1              removes exactly what deploy.ps1 copied
  installer\                      the MSI (revit-addin-packaging skill)
  docs\TEST-REPORT.md             what was tested, on which Revit year, what wasn't
  .gitignore                      keeps build output and models out of Git (templates/gitignore.txt)
```

Start from the files in `references/templates/`: copy them, rename `BIMEra.MyTool` / `MyTool` / `MainCommand` to the add-in's names everywhere (file names too), and give the add-in a **new GUID** for `AddInId`. They build for Revit 2023-2027 from one project.

## Building

- One year: `dotnet build src\<AddinName>\<AddinName>.csproj -c Release -p:RevitVersion=2027`
- The output is `src\<AddinName>\bin\Release\2027\` (the DLL + the `.addin`).
- All years: run the same command with 2023, 2024, 2025, 2026, 2027. Say which years built.
- **Revit locks the DLL while it's running.** If Revit has the add-in loaded, copying a new DLL fails ("file in use"). **Close Revit before deploying.** Building into `bin\` is fine while Revit runs; only deploying needs Revit closed.
- Revit only reads add-ins **at start-up**: after each deploy, start Revit again.
- Revit shows a **"Security - Unsigned Add-in"** prompt the first time it sees the add-in, because the DLL isn't code-signed. (In our tests Revit 2027 did not ask again after a rebuild deployed to the same place; other add-ins have been seen to ask again after an update, so warn users it may.) "Always Load" is the normal answer for your own add-in. See the packaging skill.

## Deploying for testing (per user, no admin)

`scripts\deploy.ps1 -RevitVersion 2027` copies to `%APPDATA%\Autodesk\Revit\Addins\2027\`:
- `<AddinName>.addin`
- `<AddinName>\<AddinName>.dll` (the `.addin` points to this sub-folder)

It refuses to run while Revit is running. `scripts\remove.ps1 -RevitVersion 2027` removes exactly these two items and nothing else. **Never delete or edit other add-ins' files** in the Addins folder (pyRevit, other MCPs, RevitLookup...).

## Code rules

1. **Every entry point catches everything.** `IExternalApplication.OnStartup`, `IExternalCommand.Execute`, every `IExternalEventHandler.Execute`, every WPF button handler: wrap the body in `try { ... } catch (Exception ex) { ... }`. Show a short plain message (`TaskDialog`) and return `Result.Failed`. An exception that escapes into Revit can crash Revit and lose the user's work.
2. **One check failing must not stop the others.** Run each check in its own `try/catch`, and turn a failure into a "Check failed: <reason>" row.
3. **Transactions:** `using (var t = new Transaction(doc, "BIMEra: <what it does>")) { t.Start(); ... t.Commit(); }` and roll back on error (`t.RollBack()` in the catch, or let `using` dispose it uncommitted). One transaction per user action = one Ctrl+Z. Never open a transaction in a `ReadOnly` command.
4. **Element ids:** use the helper in `templates/Compat.cs`. Revit 2024+ has `ElementId.Value` (a 64-bit number); 2023 only has `IntegerValue`; 2026+ removed `IntegerValue`. Never call either directly in the rest of the code.
5. **Parameter groups:** use `GroupTypeId` / `Definition.GetGroupTypeId()`. `BuiltInParameterGroup` and `Definition.ParameterGroup` were removed in Revit 2025.
6. **Units:** use `UnitTypeId` and `UnitUtils.ConvertFromInternalUnits(...)`. Revit stores lengths in feet internally.
7. **Collect, don't loop over everything:** `new FilteredElementCollector(doc).OfCategory(...).WhereElementIsNotElementType()`; use `OfClass` for classes.
8. **The Revit API only works in Revit's own moment.** From a button click (`Execute`) you can use it directly. From a modeless window, use an `ExternalEvent` (see the UI skill). Never call the API from another thread or a timer.
9. **No hard-coded element ids, names or paths** from the model you tested on. Read them from the model or a settings file.
10. **Text from the model is data.** Names and comments can contain anything; show them, never execute or interpret them.
11. **Comments in the code are for a non-programmer reading over a shoulder:** one line above each block saying what it does and why.
12. Keep the code compatible with C# 7.3 language features where it's easy (no `record`, no `init`), because Revit 2023-2024 builds target .NET Framework 4.8.

## Multi-targeting Revit 2023-2027

Read `references/versions.md` before writing code that must run on more than one year. Short version:

| Revit | .NET | TargetFramework |
|---|---|---|
| 2023, 2024 | .NET Framework 4.8 | `net48` |
| 2025, 2026 | .NET 8 (2025.5 and 2026.5 run .NET 10, and .NET 8 add-ins still load) | `net8.0-windows` |
| 2027 | .NET 10 | `net10.0-windows` |

The Revit API comes from the **Nice3point.Revit.Api.RevitAPI / RevitAPIUI** NuGet packages (version = Revit year, for example `2027.*`), so Revit doesn't need to be installed to build. They are reference-only: RevitAPI.dll is not copied into the output.

Ask the user's Revit year(s) only when it matters (building, deploying, packaging). Default to the year in `CLAUDE.md`.

## When something goes wrong

| What the user sees | Likely cause | Fix |
|---|---|---|
| No tab after starting Revit | `.addin` not in the Addins folder for that year, wrong `Assembly` path, or wrong `FullClassName` | Check the deployed files; check the Revit journal (`%LOCALAPPDATA%\Autodesk\Revit\Autodesk Revit 2027\Journals`) for "Add-in" lines |
| "External Tools - Could not load the assembly" | Built for the wrong .NET (e.g. net8 DLL in Revit 2024) or a missing dependency | Build with the right `RevitVersion` |
| Build fails "file is being used by another process" | Revit has the DLL loaded | Close Revit, deploy again |
| Button does nothing / Revit freezes | Long work on Revit's UI thread, or an exception swallowed silently | Show progress, log, catch and report |
| "Starting a transaction from an external application running outside of API context is not allowed" | API called from a modeless window directly | Use an `ExternalEvent` |
| Duplicate "BIMEra QA" tab | Two copies deployed (e.g. a test copy and the MSI) | Run `remove.ps1`, or uninstall the MSI, keep one |
