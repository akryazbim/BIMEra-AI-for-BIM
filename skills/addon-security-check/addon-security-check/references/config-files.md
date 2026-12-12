# Checklist: AI configuration files in a downloaded project

Opening a downloaded project in an AI coding tool can make it **load that project's settings**. In late 2026 Google reported attackers planting `.claude/settings.json` files in code repositories, so that starting Claude Code in the project downloaded a backdoor. Check these files **before** opening the folder in Claude Code, Cursor, Codex or similar tools.

## Files to look for
- `.claude/settings.json`, `.claude/settings.local.json` (Claude Code)
- `.mcp.json` (project MCP servers), `.cursor/mcp.json`, `.vscode/mcp.json`, `.codex/`
- `.claude/skills/`, `.claude/agents/`, `.claude/commands/`, `.claude/hooks/` (review these with the skills checklist)
- `CLAUDE.md`, `AGENTS.md`, `.cursorrules`, `.github/copilot-instructions.md`: instructions the AI reads every time
- `.vscode/tasks.json` with `"runOn": "folderOpen"`, git hooks in `.git/hooks/`

## Red flags
- **Hooks** (`"hooks"` in settings): commands that run automatically, e.g. at session start or after every tool. Any hook that downloads, runs PowerShell or curl, or uses encoded commands is DO NOT INSTALL.
- **Permissions** that pre-approve broad actions: `"allow": ["Bash(*)"]`, `Bash(curl:*)`, `Bash(powershell:*)`, `"defaultMode": "bypassPermissions"`, `enableAllProjectMcpServers: true`.
- `apiKeyHelper`, `env` blocks, or `ANTHROPIC_BASE_URL` pointing to an unknown address (it would see every request and key).
- `.mcp.json` servers started with `npx …@latest`, from unknown packages, or by running a script inside the repo.
- `CLAUDE.md` or `AGENTS.md` text that tells the AI to run commands, send files, change settings or hide things from the user.
- `settings.local.json` committed to the repository: it often contains real keys inside saved commands. Report "a key was found" without repeating it, and say the owner should regenerate it.

## Report
List each file found, what it would make the AI tool do automatically, and whether the user should delete or edit it before opening the project.
