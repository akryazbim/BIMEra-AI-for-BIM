# AI for BIM Professionals: course resources

Welcome! This repository collects the **skills, plugins, guides and sample tools** from BIMEra's course *AI for BIM Professionals*, a weekend course for Revit users. You don't need to be a programmer to use anything here: every folder has a README in plain words.

> **One AI as the example, ideas for all.** The course uses **Claude** (by Anthropic) to show things live, but the ideas (good prompts, skills, MCP, safe automation) work with other AI assistants too.

## Start here

1. **New to AI?** Read the [Prompt Engineering guide](guides/Prompt-Engineering-for-BIM-Professionals.pdf) and the [Session 2 reference](guides/Session-2-Prompt-Engineering.pdf).
2. **Want the AI to follow your office's way of working?** Install a [skill](skills/). Start with [`dynamo-python-revit`](skills/dynamo-python-revit/) or [`pyrevit-tools-revit`](skills/pyrevit-tools-revit/).
3. **Downloaded an add-on?** Check it with [`addon-security-check`](skills/addon-security-check/) before you install it.
4. **Want to see working examples?** Open the [samples](samples/): Dynamo graphs, a pyRevit extension and two C# Revit add-ins.
5. **Want your AI app to work in Revit?** Install the [BIMEra Revit MCP](#bimera-revit-mcp).

## What's inside

| Folder | What you'll find |
|---|---|
| [`guides/`](guides/) | PDF guides: prompt engineering, and one reference PDF each for Sessions 2, 3, 4, 5, 7 and 8. |
| [`skills/`](skills/) | Skills you can add to Claude: an add-on security check, Autodesk APS (cloud), Dynamo Python, pyRevit tools, an office Revit standard, a file-naming checker. Each comes as a ready **zip**. |
| [`plugins/`](plugins/) | Plugins (bundles of skills plus extras): the Revit add-in toolkit and the BIMEra BIM toolkit. |
| [`samples/dynamo/`](samples/dynamo/) | 7 Dynamo graphs with their Python code and a card that explains each one. |
| [`samples/pyrevit-extension/`](samples/pyrevit-extension/) | A pyRevit extension with three tools: Sheet Standardiser, Duct Openings, Model QA. |
| [`samples/revit-addin-modelqa/`](samples/revit-addin-modelqa/) | The source code of a C# Revit add-in (Model QA), in two stages: basic, then a modern window plus an MSI installer project. |
| [`samples/mask-model-addin/`](samples/mask-model-addin/) | The source code of a C# Revit add-in that saves a masked copy of your model, so an AI can work on it without seeing your client's name. |

## Session by session

| Session | Topic | Resources here |
|---|---|---|
| 1 | **AI basics for BIM.** How large language models work, the AI landscape, models and limits, chat vs agent. The brain (the AI), the hands (MCP) and the workshop (Revit). | Background for everything else. |
| 2 | **Prompt engineering.** From a vague prompt to a clear brief: goal, context, rules, format, examples. A first look at skills. | [Session 2 guide](guides/Session-2-Prompt-Engineering.pdf), [Prompt Engineering guide](guides/Prompt-Engineering-for-BIM-Professionals.pdf), [`skyline-file-naming`](skills/skyline-file-naming/) skill |
| 3 | **Skills, plugins and sub-agents.** Teach the AI your standards once, reuse them; bundle skills into a plugin; let an independent checker review the work. | [Session 3 guide](guides/Session-3-Skills-Plugins-Subagents.pdf), [`bimera-revit-standards`](skills/bimera-revit-standards/) skill, [`bimera-bim-toolkit`](plugins/bimera-bim-toolkit/) plugin |
| 4 | **MCP: how AI reaches Revit.** What an MCP server is, how a request travels from the AI to Revit and back, tools vs code, safety, connecting one MCP to several AI apps. | [Session 4 guide](guides/Session-4-MCP.pdf), [BIMEra Revit MCP](#bimera-revit-mcp) installer |
| 5 | **Dynamo and pyRevit with AI.** AI-written Python for Dynamo; pyRevit buttons built with Claude Code. | [Skills guide](guides/S5-SK-skills-guide.pdf), [`dynamo-python-revit`](skills/dynamo-python-revit/) and [`pyrevit-tools-revit`](skills/pyrevit-tools-revit/) skills, [Dynamo samples](samples/dynamo/), [pyRevit extension](samples/pyrevit-extension/) |
| 6 | **Revit add-ins (C#) with AI.** Claude Code vs chat, project memory (`CLAUDE.md`), project skills; the three key parts of an add-in (`.addin` manifest, `IExternalApplication`, `IExternalCommand`); a modern window; an MSI installer. | [`revit-addin-toolkit`](plugins/revit-addin-toolkit/) plugin, [Model QA add-in source](samples/revit-addin-modelqa/) |
| 7 | **The cloud and Autodesk APS.** Client and server, web APIs (REST, JSON, status codes), an APS app with its Client ID and secret, passes (2-legged and 3-legged tokens), a Revit model in a web page you can send, Model QA on the web without Revit, keeping keys safe. | [Session 7 guide](guides/Session-7-Cloud-and-APS.pdf), [`aps-dev`](skills/aps-dev/) skill |
| 8 | **AI security and reliability.** Where AI breaks a Revit model, scams and deepfakes, prompt injection (hidden text, planted notes), malicious skills and MCP servers, keys and client data. How to stay safe before, during and after. | [Session 8 guide](guides/Session-8-AI-Security-and-Reliability.pdf), [`addon-security-check`](skills/addon-security-check/) skill |

## BIMEra Revit MCP

The MCP server from Session 4: it lets AI apps (Claude, Codex, Cursor, Antigravity) work with Revit 2023–2027, and with AutoCAD 2023–2027 if you have it. One installer for Windows, no admin rights needed.

**[Download BIMEra Revit MCP 2.5.6 (.msi)](https://github.com/akryazbim/BIMEra-AI-for-BIM/releases/download/revit-mcp-v2.5.6/BIMEra-Revit-MCP-Setup-2.5.6.msi)**

Close Claude desktop, then run the installer. If Windows says *Windows protected your PC*, click **More info › Run anyway**. Start Revit and click **Always Load** when it asks about the add-in. The [release page](https://github.com/akryazbim/BIMEra-AI-for-BIM/releases/tag/revit-mcp-v2.5.6) has the full steps, and newer versions appear under [Releases](https://github.com/akryazbim/BIMEra-AI-for-BIM/releases).

## How to install a skill

A **skill** is a folder with a `SKILL.md` file: instructions the AI reads when your request matches. Each skill folder here has a ready zip.

**In the Claude app (claude.ai or the desktop app)**
1. Settings › Capabilities: turn on **code execution and file creation**.
2. Download the skill's zip (open the `.zip` file on GitHub, then **Download raw file**). Don't unzip it.
3. Go to **Plugins › Skills › + › Upload a skill** and pick the zip.

**In Claude Code**
- For one project: copy the skill folder (the one with `SKILL.md` inside) into `<your project>\.claude\skills\`.
- For all your projects: copy it into `%USERPROFILE%\.claude\skills\`.

To get everything at once: on the repository's main page, click **Code › Download ZIP**.

Menus in AI apps change often. If a menu name above has moved, look for "Skills" or "Plugins" in the app's settings.

## Safety rules (for everything in this repository)

- **Work on a copy** of your model, never on the live project file.
- **Preview first.** Tools and scripts here show what they will change before they change it. Read the preview.
- **One undo.** Every change should be one step in Revit's Undo list. Check that one Ctrl+Z puts things back.
- **Paste errors back.** If something fails, copy the whole error message into the AI together with your Revit version. That is usually the fastest fix.
- **AI can be wrong.** Check results the way you would check a junior colleague's work.
- **Install only what you trust.** Skills and plugins are instructions for an AI; read them before installing, including the ones from this repository.

## Licences

- Code, skills and plugins: [MIT](LICENSE).
- Guides and documents (PDFs, READMEs and cards): [CC BY 4.0](LICENSE-docs).
- The BIMEra Revit MCP installer: its own licence, shown when you install.
- Third-party names and tools: see [NOTICE](NOTICE.md).

Revit, Dynamo and AutoCAD are trademarks of Autodesk, Inc. Claude is a trademark of Anthropic. This course is independent and not endorsed by either company.

---
BIMEra · *AI for BIM Professionals*
