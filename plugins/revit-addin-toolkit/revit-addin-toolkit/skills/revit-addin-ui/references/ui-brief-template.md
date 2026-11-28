# How to describe a window to AI (for people who don't program)

You don't need to know WPF. Describe the window like you'd brief a junior who will draw it for you. Copy this, fill in what you know, delete what you don't care about (the AI uses sensible defaults and tells you which).

```
WINDOW BRIEF
1. Purpose: what is this window for, in one sentence? Who uses it?
2. When it opens: from which ribbon button? Should it stay open while I work in Revit
   (a dashboard), or close when I'm done (a dialog)?
3. Top of the window: title, and any summary (counts, totals, model name, date)?
4. The list: what is one row? Which columns, in which order? Sorted by what?
5. Filters and search: filter by what (a drop-down, click a count card)? Search in which columns?
6. Actions (buttons): name each button and what happens when I click it.
   Double-click a row = ?
7. Changes to the model: does anything change the model? (If yes: preview, Yes/No, one undo.)
8. Look: colours, light or dark, logo, a title-block strip? Any size limits (small laptop screen)?
9. Errors: what should I see if something fails (one check fails, element deleted, nothing found)?
10. Export: CSV/Excel? Which rows (all, or only what's shown)?
```

## Example (door fire-rating checker)

> Purpose: a window that lists doors in fire-rated walls whose own fire rating is missing or lower than the wall's, so the fire consultant's comments can be closed quickly.
> It opens from a "Fire Doors" button and closes when I'm done (a dialog is fine).
> Top: how many doors were checked, how many are OK, how many need attention (red).
> Filters: a level drop-down and a search box (door mark, room, type).
> The list: door mark, level, wall type, wall rating, door rating, status. Problems first.
> Double-click a row: select the door in Revit and zoom to it (it's OK if the window closes).
> Buttons: Export CSV, Close. It must never change the model.
> Look: light, our office colours, readable on a projector. If a door has no host wall, list it as "No host" instead of failing.

## What the AI should do with your brief

- Ask at most one short round of questions about anything that changes the design.
- Read it back as a text sketch before building:
  ```
  ┌ Fire Doors ─ Office_A.rvt ─────────────────────────────────┐
  │ Checked 42   OK 37   Need attention 5                        │
  │ Level: [All ▾]  Search: [________]                           │
  │ Mark | Level | Wall type | Wall rating | Door rating | Status│
  │ ...                                                          │
  │                                   [Export CSV] [Close]       │
  └──────────────────────────────────────────────────────────────┘
  ```
- Say which defaults it used (fonts, sizes, colours).
