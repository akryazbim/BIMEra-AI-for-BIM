# Revit add-in: Mask Model (C#)

A small add-in with one button. It saves a **detached copy** of your model in which private names are replaced by codes. You let the AI work on the copy, so it never sees your client.

| In your model | In the masked copy |
|---|---|
| Riverside Trust Board Room | Room 004 |
| Ground Floor | Level 001 |
| Checked by A. Mehta | Person 003 |

Your own model isn't changed. The copy keeps the same walls, doors, rooms and element IDs, so the AI can still do useful work on it.

## The idea in five steps

1. **Mask** the real model. Read the report, especially "real values can still be read in … places".
2. **Close the real model.** An AI connected to Revit can read every model that is open.
3. **Let the AI work on the copy.** Describe rules ("name each sheet after its level"), not real names.
4. **Ask for a script** that finds things by level, room or name, never by element ID.
5. **Check the script, then run it yourself** on a copy of the real model.

**About codes in the script.** This add-in only masks. If the AI's script contains a code in quotes, such as `"Room 004"`, that name doesn't exist in your real model. Either write the real name there yourself before you run the script, or use a tool that swaps the codes back. The add-in keeps the list of codes, encrypted, where a coming version of the [BIMEra Revit MCP](../../README.md#bimera-revit-mcp) can read it for its Run Script button.

## Build and install it

You need Windows, Revit, [Git](https://git-scm.com/downloads) and the [.NET SDK](https://dotnet.microsoft.com/download): **SDK 10 or newer for Revit 2027, SDK 8 or newer for Revit 2023–2026.** The first build needs internet.

With **Revit closed**, in this folder (change `2027` to your Revit year, twice):

```powershell
dotnet build src\BIMEra.MaskModel\BIMEra.MaskModel.csproj -c Release -p:RevitVersion=2027
powershell -ExecutionPolicy Bypass -File scripts\deploy.ps1 -RevitVersion 2027
```

Start Revit. When it asks about an unsigned add-in, choose **Always Load**. You get a tab called **BIMEra Mask**. To remove it: `scripts\remove.ps1 -RevitVersion 2027`.

Easier: open this folder in Claude Code and say *"Build this for my Revit version, install it, and explain each step."* It reads [`CLAUDE.md`](CLAUDE.md) first.

## What it doesn't hide

A masked model gives away **less**. It isn't anonymous, and your contract or NDA still applies.

- **Families, types and materials** are left readable at first, because the AI writes better scripts that way. A wall type such as "Riverside Acoustic Wall" gives the client away. Tick the box, or add the word.
- **Short forms.** The report looks for the client's full name. Add initials and nicknames under **Words to mask everywhere**.
- **Revision dates** stay readable.
- **The building itself:** its shape, size and survey coordinates.
- **Some view filters** can stop matching in the copy, because the text they look for has been masked.
- **What you type in the chat**, and file and folder names.

## Make it your own

The repository is yours to change. Three places to start:

| You want to… | Look in |
|---|---|
| Add your office's own fields that hold private data | `FieldNames.cs` |
| Change what gets a code, or the code's name | `ModelMasker.cs`, `CollectNames` |
| Change the window | `MaskModelWindow.xaml` |

**A good first exercise: hide the revision dates too.** Open this folder in Claude Code and paste:

```text
Revision dates can still be read in the masked copy. Mask them too, with codes like "Date 001",
when "Rooms, views, sheets, levels" is ticked. Tell me your plan in plain words first.
Then make the smallest change that does it, build it for my Revit version, and tell me how to check it.
```

Mask a model again and look at the revisions in the title block. Then save your change with Git:

```powershell
git switch -c mask-revision-dates
git add -A
git commit -m "Mask revision dates"
```

## How the code is laid out (`src/BIMEra.MaskModel/`)

| File | Its job |
|---|---|
| `BIMEra.MaskModel.addin` | The **manifest**: tells Revit which DLL to load. |
| `App.cs` | Runs when Revit starts and adds the button. |
| `MaskModelCommand.cs` | Runs when you click: asks, masks, reports. |
| `MaskModelWindow.xaml` | The window with the tick boxes. |
| `ModelMasker.cs` | The masking itself, on a temporary copy of the saved file. |
| `MaskNames.cs` | The private list of real names and codes, encrypted for your Windows user. |

If you share your own version, give it a new `AddInId` in the `.addin` file and your own name.

**Never share or commit** a real model, a masked model of a real project, or anything from `%LOCALAPPDATA%\BIMEra\RevitMCP\masks`: that folder holds the list of real names.
