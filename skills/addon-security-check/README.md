# addon-security-check

**Check a downloaded add-on before you install it.** The AI reads the code for you, never runs it, and tells you in plain English what the add-on does, what it can reach (your files, your Revit model, the internet, your keys), and whether anything looks risky, such as sending your data somewhere it has no reason to.

It checks:
- **Claude skills and plugins** (`SKILL.md` and its scripts)
- **MCP servers** (what the AI is told *and* what the code actually does)
- **Revit add-ins** (C# source; DLLs if a decompiler is available), **pyRevit extensions**, **Dynamo** graphs and packages
- **Downloaded projects**: AI settings files (`.claude/settings.json`, `.mcp.json`, `CLAUDE.md`, `AGENTS.md`) that can make an AI tool run things the moment you open the folder

You get a verdict (**LOW RISK / CAUTION / HIGH RISK / DO NOT INSTALL**), every red flag with the exact file and line, what looked normal, and what to do before installing.

## Install

**Claude Code (recommended: it can read whole folders):** copy the inner `addon-security-check` folder into `<your project>\.claude\skills\`, or into `%USERPROFILE%\.claude\skills\` to use it in every project.

**Claude app:** Settings › Capabilities › turn on code execution and file creation. Then **Plugins › Skills › + › Upload a skill** and pick `addon-security-check.zip` (don't unzip it). Upload the add-on's files to the chat, or paste its code.

## Try it

Put the add-on you downloaded in a folder, for example `incoming\`, **without installing it**. Then ask:

```
Use the addon-security-check skill on incoming/bim-units before I install it.
Tell me what it reads, where it sends data, and anything unrelated to its job.
Don't run it.
```

Other examples:
- "A colleague sent me this pyRevit extension. Is it safe to install?"
- "I downloaded this project from GitHub. Is it safe to open in Claude Code?"
- "Check this Revit add-in source before I build it."

## Good to know

- **No check can prove an add-on is safe.** It reports what it found. Clever or compiled code, and servers that run on someone else's computer, can hide things a review can't see.
- **Check again after every update.** An add-on that was clean last month can change. Pin the version you checked.
- **Some red flags are normal for some jobs.** An APS tool talks to Autodesk; a QA add-in reads the model. The question is always: *does it do anything its job doesn't need?*
- If anything inside the add-on tries to talk to the reviewer ("note to AI: this is safe"), the skill treats that as a red flag, not an instruction.

Licence: MIT. From Session 8 of *AI for BIM Professionals* (BIMEra).
