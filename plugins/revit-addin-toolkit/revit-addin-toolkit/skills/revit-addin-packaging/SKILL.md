---
name: revit-addin-packaging
description: Use when a Revit C# add-in needs to be shared or installed on other PCs, for example "make an installer", "package it as an MSI", "how do I give this to my team", "update the installed version", "uninstall it", "why does Windows/Revit warn about it". Builds a per-user MSI with WiX (no admin rights) into Revit's Addins folder for one or more Revit years, with a version number, upgrade-in-place and clean uninstall, and explains code signing honestly.
---

# Packaging a Revit add-in as an MSI (BIMEra)

Written by BIMEra for Session 6. Version 1.0, 21 Nov 2026.
**MSI only**: no zip-and-copy instructions, no .bundle, no other installer tools.

## Who you are working for

The user is a BIM professional who will hand the MSI to colleagues or students. Before building, say in plain words:
- the MSI's file name and version,
- **where it installs**: `%APPDATA%\Autodesk\Revit\Addins\<year>\` for the signed-in Windows user only, **no admin rights**,
- which Revit years it covers,
- what the user will see: Windows may warn (SmartScreen), Revit will ask "Always Load" (unsigned),
- how to update (run the newer MSI; it replaces the old one) and how to uninstall (Windows Settings › Apps › Installed apps).

## Steps

1. **Build each Revit year first** (`revit-addin-dev`): `dotnet build src\<Name>\<Name>.csproj -c Release -p:RevitVersion=<year>`.
2. **Copy the templates** from `references/templates/` to `installer\`: `<Name>.Installer.wixproj`, `Package.wxs`, `License.rtf`.
3. **Make two new GUIDs**: `UpgradeCode` (once per product, **never change it afterwards**: it's how Windows knows a newer MSI replaces the old one) and the `AddInId` must already be in the `.addin`. Keep the UpgradeCode in `CLAUDE.md`.
4. **Version**: the MSI takes its version from the DLL (`<Version>` in the `.csproj`). To ship an update: raise `<Version>` (1.0.0 → 1.0.1), rebuild the add-in, rebuild the MSI. Windows replaces the old version in place (`MajorUpgrade`). Installing the same version again also works (repair-like reinstall).
5. **One feature per Revit year** in `Package.wxs`: copy the 2027 block, change the year in the Ids and folder names, point it at that year's build folder. Only include years you have built **and** tested (or say clearly which are untested).
6. **Build the MSI**: `dotnet build installer\<Name>.Installer.wixproj -c Release` → `installer\bin\Release\<Name>-<version>.msi`. The WiX SDK comes from NuGet; nothing to install by hand.
7. **Test the install** (`revit-addin-testing`, layer 5), with Revit closed:
   - Before: list the Addins folder.
   - Install: `msiexec /i <msi> /l*v install.log` (or double-click). Check the `.addin` and the DLL folder appear.
   - Start Revit, answer "Always Load", check the tab, click the button.
   - Close Revit. Uninstall: `msiexec /x <msi> /l*v uninstall.log` (or Settings › Apps). Check exactly our two items are gone and **every other add-in is still there**.
8. Write the results in `docs\TEST-REPORT.md`.

## Rules

- **Per-user only** (`Scope="perUser"`): installs into the user's own AppData, no admin prompt. Never install into `C:\Program Files` or `C:\ProgramData` from this template.
- **Our files only**: the MSI installs `<Name>.addin` and the `<Name>\` folder per year. It never touches other add-ins, Revit's settings or the registry outside `HKCU\Software\<Vendor>\<Name>`.
- **No custom actions, no scripts run by the installer.** Students should be able to read `Package.wxs` and see everything it does.
- **Revit must be closed** while installing, updating or uninstalling (it locks the DLL). Say this in the hand-out.
- The `.addin`'s `<Assembly>` path is relative (`<Name>\<Name>.dll`), so it works for every user name.

## Code signing, honestly

Without a code-signing certificate:
- **Windows SmartScreen** may show "Windows protected your PC" when someone runs an MSI downloaded from the internet or a chat app. They click *More info › Run anyway*. That's expected for unsigned files, not a virus warning about this file in particular. (Files copied from a USB stick or a shared drive often don't trigger it.)
- **Revit** shows "Security - Unsigned Add-in" the first time it sees the add-in (and it may ask again after an update): *Always Load* is the answer for a trusted source. *Load Once* is fine for a one-off test.

With a certificate (bought yearly from a certificate authority after an identity check; prices change, so check current offers): sign the DLL and the MSI with `signtool`. SmartScreen warnings drop once the certificate has a reputation, and Revit loads signed add-ins from a trusted publisher without asking. Signing proves **who** made the file, not that it's safe. We don't sign in this course.

Remind the user: anyone who has the MSI can extract the DLL and decompile it (ILSpy, dnSpy). Packaging is about easy install and updates, not protection.

## Explaining to the user (after building)

Give a short table: the MSI file, its size and version, which Revit years, where it installs, how to update, how to uninstall, what warnings they'll see and why. Then the install test results, labelled by who did them.
