# APS costs (checked 4 Dec 2026 on Autodesk's rate sheet)

Source: https://www.autodesk.com/products/autodesk-platform-services/product-details and the pricing section of https://www.autodesk.com/products/autodesk-platform-services/overview

- Since **8 Dec 2025** apps must live in an **APS developer hub** (manage.autodesk.com › Hubs › Create hub › APS developer hub). Tiers: **Free**, **Prepay (Flex tokens)**, **Pay as You Go**.
- Free tier needs a payment method to verify identity; no charge unless you choose a paid tier.
- Free allowance **per month**:

| API | Free | Paid (Pay as You Go) |
|---|---|---|
| Model Derivative, complex jobs | 20 | 3 tokens ($9) per 2 jobs |
| Model Derivative, simple jobs | 60 | 1 token ($3) per 3 jobs |
| Model Derivative, basic interactions (manifest, metadata, properties...) | 300,000 calls | 1 token per 300,000 |
| Automation (Revit) | 300 processing minutes | 1 token per 12 minutes |
| Data Management, Webhooks, Forma APIs, Data Exchange | no limit | no extra cost |
| AEC Data Model, data out | 5 MB | 1 token per 5 MB |

- Which file types count as "complex" is not listed on the rate sheet: **assume a Revit translation is a complex job** (20 per month free).
- Past a free cap: that API is suspended **until next month**, unless you move to a paid tier.
- If a team has both Free and paid access to an API, the free quota doesn't apply.

Tell the user, before running anything: "this uses N Model Derivative jobs out of 20 free this month".
