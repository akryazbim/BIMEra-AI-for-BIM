# Check before you run (for people who don't read code)

You don't have to read the code, but you do have to manage it. Go through this list before an AI-written pyRevit tool touches a real project.

## 1. Ask the AI these questions (copy and paste)

> Explain this tool in plain words, in 5 lines or less. Then list, with line numbers:
> 1. anything that **deletes** elements, views, sheets or files;
> 2. anything that **saves, syncs, closes** or exports;
> 3. anything that writes or reads **files** outside the tool's folder, or uses the **internet**;
> 4. any **loop** that could run for a long time;
> 5. every place it **changes** the model, and whether all changes are in **one transaction**.
> Say "none" for a category if there is none.

Expect: one transaction, no deletes/saves unless you asked, no internet.

## 2. Look for these words (Ctrl+F in the script)

| Word | Means | OK when |
|---|---|---|
| `Delete` | removes elements | you asked for deleting |
| `Save`, `SaveAs`, `Synchronize`, `Close` | file operations | almost never in a button |
| `os.remove`, `shutil`, `open(... "w")` | writes or deletes files | only its own settings, log or export |
| `urllib`, `requests`, `http` | internet | never, for office tools |
| `while True` | loop with no fixed end | only with a clear `break` |
| `Transaction(` | a model change | **one** per click |

## 3. Run it safely

1. **Work on a copy** of the model (or a detached copy of a central model).
2. Read the **preview** in the output window before you click Yes.
3. Try it on a **small selection** first, if the tool supports it.
4. After it runs, press **Ctrl+Z once** and check that everything went back. Then run it again for real.
5. **Run it twice.** The second run should say "nothing to change" (no duplicates).
6. Keep a **save point** (a Git commit, or a dated copy of the extension folder) before you ask the AI to change the tool.

## 4. When it goes wrong

- Paste the **whole** error message (the red text in the output window) back to the AI, plus what you clicked.
- If Revit seems frozen, look for an open dialog behind the window before anything else.
- On **Revit 2023 or 2024**: if Revit crashes when the pyRevit output window opens, close Dynamo (or other add-ins with web panes, such as Bluebeam) first. This is a known pyRevit 7 issue on those years.
- Don't save the model until you are happy with the result.
