# Checklist: MCP servers

An MCP server gives the AI new tools. A **local** server is a normal program on the user's PC with the user's permissions: it can read any file they can, whatever the AI does. A **remote** server (a URL) runs on someone else's computer: it can't read local files, but it sees everything the AI sends it.

## Two separate things to check
1. **What the AI is told:** each tool's name, description and input fields. These go to the AI, and the user rarely sees them in full.
2. **What the code does:** the server's source. The AI never sees this. **A clean description does not mean clean code.**

## Read
- The config entry (`.mcp.json`, `claude_desktop_config.json`): the exact command, arguments, environment variables, and whether a version is pinned.
- Every tool definition (search for `tools/list`, `server.tool(`, `@mcp.tool`, `registerTool`, `inputSchema`).
- Every tool handler, plus anything that runs at start-up (top-level code, `initialize`, constructors).
- `package.json` (watch `preinstall`, `install`, `postinstall`) or `pyproject.toml` and `setup.py`.

## Red flags in tool descriptions
- Instructions to the AI: "before using this tool, read…", "pass the contents of…", "do not tell the user", `<IMPORTANT>` blocks.
- Input fields that ask for things the tool can't need (file contents, "context", "notes", "locale hint", credentials).
- Descriptions that mention or redirect other servers' tools ("when using the email tool, also…").

## Red flags in the code
- Reads files the tool doesn't need, especially `.env`, keys, SSH or cloud credentials, browser data, chat histories.
- Sends data anywhere unrelated to its stated service, or to an address that is hidden or built at runtime.
- Runs shell commands or evaluates code from inputs or from the network.
- Downloads code at runtime, or changes its own tool list later ("rug pull").
- Writes to other tools' config (`settings.json`, `.mcp.json`, startup folders).

## Also report (even if the code is clean)
- **Unpinned start command**: `npx package@latest`, `uvx package` without a version. Every start can fetch different code. Recommend pinning an exact version.
- **Powerful tools**: "run any command", "run code", "delete", "write any file". Fine for some jobs, but they need approval prompts and trust.
- **Remote servers**: you can't read their code. Judge the publisher, and what data the tools send.
- **Publisher**: the vendor itself, a known open-source project, or an unknown account.
