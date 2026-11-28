# Sharing pyRevit tools with a team (pyRevit 7)

Two ways. Both need pyRevit installed on every PC. Neither needs Git installed on the users' PCs (pyRevit has its own Git library).

## A. Shared folder (simplest)

1. Put the extension on a shared drive, e.g. `\\server\BIM\pyRevit\BIMEra Demo.extension` (or a OneDrive/SharePoint-synced folder). The folder you register is the one that **contains** the `.extension` folder.
2. On each PC, once, in a terminal:
   ```
   pyrevit extensions paths add "\\server\BIM\pyRevit"
   ```
   Or in Revit: pyRevit tab › Settings › **Custom Extension Directories** › add the folder › Save Settings and Reload.
3. Reload pyRevit (or restart Revit). The tab appears.
4. Updating: replace files in the shared folder; users click **Reload**.
5. Removing: `pyrevit extensions paths forget "\\server\BIM\pyRevit"` then Reload (files stay on the drive).

Good: no accounts, instant. Watch out: everyone runs whatever is in the folder right now, there's no history, and a half-copied update can break everyone's button. Keep a dated backup before each change, or use Git (B).

## B. Git repository (history, versions, updates)

The repository's root must be the **inside** of the extension folder (the `.tab` folder at the top level).

Maintainer (once):
```
cd "BIMEra Demo.extension"
git init
git add .
git commit -m "BIMEra Demo tools v1.0"
git branch -M main
git remote add origin https://github.com/<account>/<repo>.git
git push -u origin main
```

Each user (once):
```
pyrevit extend ui BIMEraDemo https://github.com/<account>/<repo>.git --branch=main
```
(`ui` = a ribbon extension. **`--branch=main` is required** for GitHub's default branch: without it pyRevit 7.0.1 looks for `master` and fails with "reference 'refs/remotes/origin/master' not found". `--dest=<folder>` chooses where it goes; pyRevit registers that folder as an extension path by itself. Private repo: `--token=<token>` and optionally `--persist-credentials`, stored encrypted for that Windows user.)
Or in Revit: pyRevit tab › Extensions › **Add Custom Extension** › paste the Git URL.

Updating: the maintainer commits and pushes; users run
```
pyrevit extensions update BIMEraDemo
```
and Reload. pyRevit finds the extension by the `name` in its `extension.json`, read as a pattern that **ignores spaces**: "BIMEra Demo" is never found, so give the extension a name without spaces (the tab name can still have one). **An update throws away local edits in the installed folder**, so users must not edit the installed copy.

Good: every change has a save point; you can go back; users update when they choose. Watch out: needs a GitHub/GitLab account for the maintainer; a public repo is visible to everyone.

## What to share, what not

- Share: the `.extension` folder (scripts, bundle.yaml, icons, settings JSON, families the tools load).
- Don't share: logs, CSV exports, test models, passwords or tokens. Add a `.gitignore` with `*.log`, `*.csv`, `*.pyc`, `__pycache__/`.
