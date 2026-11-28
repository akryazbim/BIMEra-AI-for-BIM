# revit-addin-toolkit (plugin 1.1.0)

A Claude Code plugin for building **Revit add-ins in C#** when you don't program. Claude does the coding; these skills make it work safely and explain everything in plain words: what each file is for, what the add-in changes in a model, how to undo it, and what it can't do. Made for Session 6.

## Skills

| Skill | Use it for |
|---|---|
| `revit-addin-dev` | Project layout, the `.addin` manifest, ribbon buttons, transactions, error handling, Revit 2023–2027 (.NET Framework 4.8 / .NET 8 / .NET 10), deploying for testing, security rules, and the honest note on decompiling. Templates that build for every year. |
| `revit-addin-ui` | Modern WPF windows: layout, a light drafting-sheet theme, MVVM-lite, modal vs modeless (ExternalEvent), and a template for describing a window in plain words. |
| `revit-addin-testing` | Layered testing (build, logic tests, read-only model checks through an MCP, your own click test), a test-report template and how to read one. |
| `revit-addin-packaging` | A per-user MSI with WiX (no admin rights needed): version, upgrade in place, uninstall; code signing explained. |

`CLAUDE-template.md` is the project memory file: copy it into a new add-in project as `CLAUDE.md`, and Claude fills it in and keeps it up to date, so a project can run over several days.

## Revit versions

The templates target Revit **2023, 2024, 2025, 2026 and 2027** (one DLL per year). The skills always make the AI tell you which years were built, loaded and clicked.

## What you need

- Windows and **Claude Code**
- The **.NET SDK 8** (and **.NET SDK 10** for Revit 2027)
- Internet for the first build (NuGet packages: Nice3point.Revit.Api, WiX)
- Revit itself only to load and click the add-in

## Install

- **Per project (as in the course):** copy the four folders from [`revit-addin-toolkit/skills/`](revit-addin-toolkit/skills/) into `<your project>\.claude\skills\`, and `CLAUDE-template.md` to `<your project>\CLAUDE.md`.
- **As a plugin for one session:** `claude --plugin-dir "<path>\revit-addin-toolkit"` (the inner folder). The zip [`revit-addin-toolkit.zip`](revit-addin-toolkit.zip) holds the same folder.

## First prompts to try

In an empty folder, open Claude Code and say:

> I want a Revit 2027 add-in called Model QA: a ribbon button that lists rooms that are not placed or not enclosed, views not on any sheet, and the model's warnings. Read-only. Fill in CLAUDE.md first, then build it and tell me how to load it.

Then: "Give it a modern window with count cards, a search box and Export CSV", and later "Package it as an MSI for my user only." The [Model QA sample](../../samples/revit-addin-modelqa/) shows what such a project looks like.

## Honest limits

- An AI's test is not your click: always run the smoke-test checklist yourself, on a copy of a model.
- A compiled add-in can be decompiled (ILSpy, dnSpy). An add-in gives you **control, not secrecy**: don't put secrets in it.
- A badly written add-in can crash Revit; that's why the templates catch errors at every entry point.
