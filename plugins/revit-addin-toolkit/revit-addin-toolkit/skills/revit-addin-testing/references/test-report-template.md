# Test report: <add-in name> <version>

**Date:** <date>  **Tested by:** <Claude (build + logic) / user name (clicks) / Claude with computer use (clicks)>
**Model used:** <file name, and "a copy"> — what's in it that the add-in should find: <planted cases>

## Summary (read this first)

| Question | Answer |
|---|---|
| Does it build? | <years that built> / <years that failed> |
| Did it load in Revit? | <yes on 2027.3 / not tried on 2023-2026> |
| Did someone click it? | <who, which Revit year> |
| Does it change the model? | <no, read-only — checked how> |
| Ready to share? | <yes for Revit 2027 / not until X is tested> |

## Results by layer

| # | Layer | Result | Evidence |
|---|---|---|---|
| 1 | Build per year | 2023 ✅ 2024 ✅ 2025 ✅ 2026 ✅ 2027 ✅ | build log lines / "0 errors" |
| 2 | Logic tests outside Revit | <passed>/<total> passed | `dotnet run --project tests\...` output |
| 3 | Expected numbers from the model (MCP, read-only) | rooms 3, views 5, warnings 7, CAD 1 | query + result |
| 4 | Load + click in Revit <year> | <pass/fail per step> | screenshots |
| 5 | Install / uninstall (MSI) | <pass/fail> | Addins folder before/after |

## Click test (layer 4), step by step

| Step | Expected | Seen | ✅/❌ | Screenshot |
|---|---|---|---|---|
| Tab and button appear | "BIMEra QA" › "Run Model QA" | | | |
| ... | | | | |

## Not tested (and why)

- <e.g. Revit 2023-2026: built only, not loaded — no Revit 2023/2024/2026 on this PC>
- <e.g. Export CSV with non-English names>
- <e.g. a workshared (central) model>

## Problems found and fixed

| Problem | Fix | Re-tested? |
|---|---|---|

## What you should check yourself

- <the 3-5 things only a person can judge: are the numbers right for YOUR model, does the window fit your screen, ...>
