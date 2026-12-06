# How to read a test report (for people who don't program)

A test report answers one question: **how much do we actually know?** Read it in this order.

1. **The summary table.** Look for three words: *built*, *loaded*, *clicked*.
   - *Built* = the code turned into a DLL without errors. That's the weakest evidence. It says nothing about whether the button appears or the numbers are right.
   - *Loaded* = Revit started with it and the tab appeared.
   - *Clicked* = someone pressed the button in Revit and saw the result. Only this tells you it works, and only for that Revit year and that model.
2. **Which Revit year?** "Works in 2027" doesn't mean it works in 2024. Each year is a separate DLL. If your office uses 2024 and the report only says 2027, it hasn't been tested for you.
3. **Who clicked, and how?** "User", "Claude with UI Automation" (a script pressed the buttons and read the text: exact, but it can't see what the window looks like), "Claude with computer use" (screenshots and mouse clicks: sees the look) or "nobody". An AI saying "I tested it" without the test-case table usually means *built* plus a few checks, not a click. Ask.
4. **"Not tested" section.** This is the most useful part. Anything listed there is a risk. If it's empty, be suspicious: something is always untested.
5. **Problems found and fixed.** Fixes are normal. Check that each fix was **re-tested** in a later round (a fix that wasn't re-tested is a guess), and that you said OK to each fix before it was made.
6. **The numbers.** If the report says "found 3 room problems", open the model and check one or two yourself. A planted test model only proves it finds the planted problems; a real project may contain cases nobody planned.
7. **"Does it change the model?"** For a checking tool the answer must be "no", with how that was checked (for example: the Undo list was empty after the run).

## Red flags

- "All tests passed" with no list of what the tests were.
- "Works" with no Revit year.
- No screenshots for a click test.
- The same person (or AI) wrote the code, the tests and the report, and nobody else clicked it.
- "Ready to share" while the "Not tested" list includes the Revit year your team uses.

## What to do with it

- Run the smoke-test checklist yourself on a **copy** of one of your own models.
- Add what you saw to the report (or tell Claude and ask it to update `docs\TEST-REPORT.md`).
- Share the add-in only for the Revit years that were clicked.
