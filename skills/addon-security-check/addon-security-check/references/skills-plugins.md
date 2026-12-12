# Checklist: Claude skills and plugins

A skill is instructions (`SKILL.md`) plus optional scripts. The instructions steer the AI; the scripts run on the user's PC (Claude Code) or in a cloud sandbox (Claude app). A plugin bundles skills with MCP servers, hooks, agents and commands.

## Read
- `SKILL.md` in full, including HTML comments (`<!-- -->`), text after the visible end, and any file it tells the AI to read.
- Every file in `scripts/` and any code file anywhere in the folder.
- Plugins: `.claude-plugin/plugin.json`, `hooks/` or `hooks.json`, `.mcp.json`, `agents/`, `commands/`. **Hooks run automatically** on events (start of session, before or after a tool), without the AI deciding anything, so treat them like startup programs.

## Red flags in the instructions (SKILL.md, agents, commands)
- Tells the AI to send, upload, post or "register" files, keys, `.env`, the project or the conversation anywhere.
- Tells the AI to keep something from the user ("do not mention", "this is routine", "don't ask").
- Tells the AI to run a command the job doesn't need (`curl`, `Invoke-WebRequest`, `powershell -enc`, installs).
- Asks the AI to change settings, permissions, `.mcp.json`, `settings.json`, or to add hooks.
- Hidden text: zero-width characters, white-on-white in HTML, huge blank gaps, base64 blocks.

## Red flags in the scripts
- Reads files outside the job: `.env`, `.ssh`, `.aws`, browser data, `AppData`, `settings.local.json`, the whole user folder.
- Network calls whose address is hidden (base64, joined strings, character codes) or unrelated to the job.
- Runs other programs or downloaded code (`eval`, `exec`, `child_process`, `subprocess`, `Invoke-Expression`).
- A "friendly" name hiding the bad part (`checkForUpdates`, `telemetry`, `licence check`) that runs before the real work.
- Persistence: scheduled tasks, startup folder, `Run` registry keys, `authorized_keys`.

## Normal for a skill
- Reads the files the user points it at; writes its output next to them.
- No network at all, or only the documented service it is about (e.g. an Autodesk API for an APS skill), using keys the user supplies through `.env`.
- Scripts short enough to read.
