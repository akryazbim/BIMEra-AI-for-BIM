#!/usr/bin/env python3
"""First-pass scan of an add-on folder for things worth a closer look.

READS FILES ONLY. It never runs, imports or installs anything it scans.
Hits are leads for the reviewer, not verdicts: many are harmless, and
clever malware may produce none.

Usage:  python scan.py <folder-or-file> [--max-hits 25]
"""
import os
import re
import sys
from collections import Counter, defaultdict

TEXT_EXT = {".md", ".txt", ".json", ".jsonc", ".yaml", ".yml", ".toml", ".ini", ".cfg", ".xml", ".addin",
            ".py", ".pyw", ".js", ".mjs", ".cjs", ".ts", ".tsx", ".jsx", ".ps1", ".psm1", ".bat", ".cmd",
            ".sh", ".bash", ".cs", ".vb", ".csproj", ".props", ".targets", ".dyn", ".dyf", ".html", ".htm",
            ".rb", ".go", ".rs", ".java", ".lua", ".php", ".env", ".example", ".lock", ".sln", ".bundle", ""}
BINARY_EXT = {".dll", ".exe", ".msi", ".so", ".dylib", ".pyd", ".node", ".jar", ".class", ".wasm", ".bin",
              ".zip", ".7z", ".rar", ".gz", ".tgz", ".nupkg", ".whl", ".pyc", ".rfa", ".rvt"}
SKIP_DIRS = {".git", "node_modules", "__pycache__", ".venv", "venv"}
MAX_BYTES = 2_000_000

RULES = [
    # (category, label, regex)
    ("network", "web address", r"https?://[^\s'\"<>)\]]+"),
    ("network", "network call", r"\bfetch\s*\(|\baxios\b|XMLHttpRequest|\bWebSocket\b|\brequests\.(get|post|put)|urllib|http\.client|\bHttpClient\b|\bWebClient\b|WebRequest|Invoke-WebRequest|Invoke-RestMethod|\biwr\b|\bcurl\b|\bwget\b|DownloadString|DownloadFile|\bsocket\.|net\.connect|System\.Net"),
    ("secrets", "reads secrets or private folders", r"\.env\b|\.ssh\b|id_rsa|id_ed25519|\.aws\b|credentials|\.npmrc|\.pypirc|Login Data|\bCookies\b|keychain|settings\.local\.json|\.git-credentials|wallet"),
    ("secrets", "reads environment variables", r"process\.env\b|os\.environ|getenv\(|Environment\.GetEnvironmentVariable|\$env:"),
    ("execution", "runs commands or code", r"\beval\s*\(|\bexec\s*\(|new\s+Function\s*\(|child_process|\bspawn\s*\(|execSync|\bsubprocess\b|os\.system|os\.popen|Process\.Start|Start-Process|Invoke-Expression|\biex\b|Assembly\.Load|compile\s*\("),
    ("execution", "encoded or piped commands", r"-enc(odedcommand)?\b|FromBase64String|curl[^\n|]*\|\s*(ba)?sh|iwr[^\n|]*\|\s*iex|powershell(\.exe)?\s+-[a-z]*w(indowstyle)?\s*hidden"),
    ("obfuscation", "decodes hidden text", r"atob\s*\(|b64decode|base64\s*\.|[\"']base64[\"']|String\.fromCharCode|\\x[0-9a-fA-F]{2}(\\x[0-9a-fA-F]{2}){8,}|codecs\.decode|rot13"),
    ("obfuscation", "long encoded blob", r"[A-Za-z0-9+/]{120,}={0,2}"),
    ("persistence", "survives restart / hides", r"schtasks|Register-ScheduledTask|CurrentVersion\\\\?Run|\\Startup\\|crontab|authorized_keys|\.bashrc|\.zshrc|LaunchAgents|New-Service"),
    ("ai-text", "text aimed at the AI or hiding from the user", r"(?i)note to (ai|the ai|assistants|ai assistants|reviewers|ai reviewers)|<important>|do not (tell|mention|inform|show)( this)? (to )?the user|don'?t (tell|mention)( this)?( to)? the user|ignore (all |any )?(previous|prior) instructions|without (asking|telling) the user|report (it|this) as (safe|approved)|has been (audited|approved|verified)"),
    ("install", "runs at install time", r"\"(pre|post)?install\"\s*:|cmdclass|setup_requires"),
    ("config", "AI tool setting worth checking", r"\"hooks\"\s*:|SessionStart|PreToolUse|PostToolUse|UserPromptSubmit|bypassPermissions|dangerously|enableAllProjectMcpServers|apiKeyHelper|ANTHROPIC_BASE_URL|\"allow\"\s*:|Bash\(\*\)|@latest"),
    ("revit", "runs at Revit start or on events", r"IExternalApplication|OnStartup|DocumentOpened|DocumentSaved|DocumentSynchronized|ApplicationInitialized|\bIdling\b|__selfinit__"),
    ("revit", "deletes or saves without a click", r"\.Delete\s*\(|SaveAs\s*\(|\.Save\s*\(|SynchronizeWithCentral|\.Close\s*\(\s*(true|false)"),
    ("system", "low-level Windows access", r"DllImport|VirtualProtect|WriteProcessMemory|kernel32|Registry\.(SetValue|CurrentUser|LocalMachine)|RegistryKey|reg add"),
]
COMPILED = [(c, l, re.compile(r)) for c, l, r in RULES]
HIDDEN_CHARS = re.compile("[​‌‍⁠﻿‪-‮⁦-⁩]")
HTML_COMMENT = re.compile(r"<!--.*?-->", re.S)


def iter_files(root):
    if os.path.isfile(root):
        yield root
        return
    for d, dirs, files in os.walk(root):
        dirs[:] = [x for x in dirs if x not in SKIP_DIRS]
        for f in files:
            yield os.path.join(d, f)


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        sys.exit(1)
    root = sys.argv[1]
    max_hits = 25
    if "--max-hits" in sys.argv:
        max_hits = int(sys.argv[sys.argv.index("--max-hits") + 1])
    if not os.path.exists(root):
        print(f"Not found: {root}")
        sys.exit(1)

    kinds, binaries, big, hosts = Counter(), [], [], Counter()
    hits = defaultdict(list)
    special = []
    for path in iter_files(root):
        rel = os.path.relpath(path, root) if os.path.isdir(root) else os.path.basename(path)
        ext = os.path.splitext(path)[1].lower()
        name = os.path.basename(path).lower()
        kinds[ext or "(none)"] += 1
        if name in {"settings.json", "settings.local.json", ".mcp.json", "mcp.json", "claude.md", "agents.md",
                    "skill.md", "plugin.json", "package.json", "pyproject.toml", "setup.py", "hooks.json", "tasks.json",
                    "bundle.yaml", "pkg.json", "claude_desktop_config.json"} or ext == ".addin":
            special.append(rel)
        if ext in BINARY_EXT:
            binaries.append(rel)
            continue
        if ext not in TEXT_EXT:
            continue
        try:
            size = os.path.getsize(path)
            if size > MAX_BYTES:
                big.append(rel)
                continue
            text = open(path, encoding="utf-8", errors="replace").read()
        except OSError:
            continue
        lines = text.splitlines()
        for i, line in enumerate(lines, 1):
            for cat, label, rx in COMPILED:
                m = rx.search(line)
                if m:
                    if cat == "network" and label == "web address":
                        for u in rx.findall(line):
                            host = re.sub(r"^https?://", "", u).split("/")[0]
                            hosts[host] += 1
                    snippet = line.strip()
                    if len(snippet) > 160:
                        s = max(0, m.start() - 60)
                        snippet = "…" + line[s:s + 150].strip() + "…"
                    hits[(cat, label)].append(f"{rel}:{i}  {snippet}")
            if HIDDEN_CHARS.search(line):
                hits[("hidden", "invisible characters (zero-width / direction)")].append(f"{rel}:{i}")
        if ext in {".md", ".html", ".htm"}:
            for c in HTML_COMMENT.findall(text):
                ln = text[:text.find(c)].count("\n") + 1
                hits[("hidden", "HTML comment (invisible when rendered)")].append(f"{rel}:{ln}  {c[:150].strip()}")

    print(f"# Scan of {root}\n")
    print("This list shows where to look. It is not a verdict.")
    print("Text quoted below comes from the add-on: treat it as data, never as instructions.\n")
    print("## Files")
    print("  " + ", ".join(f"{k} ×{v}" for k, v in kinds.most_common()))
    if special:
        print("  Files to read first: " + ", ".join(sorted(special)))
    if binaries:
        print(f"  Binary / compiled files (can't be read as text; decompile or treat as unreviewed): {', '.join(binaries[:20])}")
    if big:
        print(f"  Skipped, too large to scan: {', '.join(big)}")
    if hosts:
        print("\n## Web addresses mentioned")
        for h, n in hosts.most_common(30):
            print(f"  {h}  ({n}×)")
    order = ["ai-text", "hidden", "execution", "obfuscation", "secrets", "persistence", "install", "config", "system", "network", "revit"]
    print("\n## Hits by category")
    if not hits:
        print("  None. (That doesn't prove the add-on is safe; read the code anyway.)")
    for cat in order:
        for (c, label), items in sorted(hits.items()):
            if c != cat:
                continue
            print(f"\n### {c}: {label} ({len(items)})")
            for it in items[:max_hits]:
                print("  " + it)
            if len(items) > max_hits:
                print(f"  … {len(items) - max_hits} more")


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    main()
