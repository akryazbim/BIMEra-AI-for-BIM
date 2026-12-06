---
name: aps-dev
description: Use when building anything with Autodesk Platform Services (APS, formerly Forge) or Forma/ACC cloud data, for example "upload my Revit model to the cloud", "show my model in a web viewer", "get an APS token", "list my Forma/ACC projects", "translate an RVT", "read element properties from the cloud", "connect my Revit add-in to APS", or when an APS call returns 401/403/404/409/429. Secure by default for people who don't program: where secrets live, which app type and token to use, least-privilege scopes, OSS buckets, Model Derivative, the Viewer, Forma data, error codes and free-tier costs, all explained in plain English.
---

# Autodesk Platform Services (APS), secure by default (BIMEra)

Written by BIMEra for Session 7. Version 1.0, 4 Dec 2026. Facts checked on Autodesk's pages on 4 Dec 2026 (see `references/sources.md`). APS changes often: when a detail matters, check the current docs (see "Reading current docs" below).

## Who you are working for

The user is usually a BIM professional who has **never programmed** and won't read the code. So:

1. **Before writing files**, say in plain words: what will run where (Revit add-in, a small local helper, a web page), which **APS app type** and **token type** you'll use and why, which **scopes**, which APIs cost money (Model Derivative jobs), and where the **secret** will live.
2. **After writing**, give a table: each file, what it's for, in one plain sentence. Explain any term once ("a token is a short-lived visitor pass").
3. Always say: what it **uploads** and where, how long Autodesk **keeps** it, what it **costs** (or "free"), what it **can't** do, and how to **start and stop** it.
4. Never claim it works until a real call returned a real answer. Say exactly what was tested (token? upload? translation? viewer?) and what wasn't.

## Security rules (always; refuse and explain if a request breaks one)

1. **The client secret never goes into a chat, a code file, git, a screenshot or a Revit add-in.** It lives only in a `.env` file **the user types themselves** (Notepad), next to the code that needs it. You write `.env.example` with placeholders and tell the user to copy it to `.env` and fill it in. Never ask the user to paste the secret to you. Never print it, log it or send it to a browser.
2. **A Revit add-in (DLL) never holds a secret.** DLLs can be decompiled with free tools (ILSpy). A desktop app must either use **PKCE** (sign-in, no secret) or talk to a **small helper/server** that holds the secret.
3. **`.gitignore` first.** Before any other file, create `.gitignore` with `.env`, `.env.*`, `!.env.example`, `node_modules/`, `bin/`, `obj/`, token caches. Check with `git status` (if it's a repo) that `.env` isn't listed.
4. **If a secret was shown** (on screen, in a recording, pasted in a chat, committed to git): tell the user to **Regenerate** it in the app settings at aps.autodesk.com and update `.env`. Deleting the message or commit is not enough.
5. **Least privilege.** Ask only for the scopes each token needs (table below). The token sent to a browser for the Viewer gets **`viewables:read` only**.
6. **Local helpers listen on `127.0.0.1` only**, accept only the requests they need (a custom header for the add-in, a fixed upload folder), and never answer CORS requests from other sites.
7. **Network from an add-in only to the user's own local helper** (and opening the result page in the browser), and only because the user asked for cloud features. Say so in plain words.
8. **Uploads leave the PC.** Before uploading a model, say that a copy goes to Autodesk's cloud (region US by default), in a bucket only this app can read, and for how long (`transient` 24 h, `temporary` 30 days, `persistent` until deleted). Client models may be covered by contracts: the user decides.
9. **No third-party npm/NuGet packages** unless the user agrees: Node 22 has `fetch` built in, .NET has `HttpClient`. Fewer packages = less supply-chain risk.

## Which app and which token (decide this first)

| Situation | App type to create | Token |
|---|---|---|
| Our own storage + translate + view (no user sign-in) | **Traditional Web App** or **Server-to-Server** | **2-legged** (client credentials): the app acts as itself |
| Read a person's Forma/ACC files | **Traditional Web App** (with callback URL) | **3-legged** (the person signs in) |
| Desktop/mobile/single-page app, sign-in only, no secret possible | **Desktop, Mobile, Single-Page App** | **3-legged with PKCE** |

Two facts that decide most designs (Autodesk docs, Dec 2026):
- The **PKCE app type can't use Premium APIs** (Model Derivative, Automation, Reality Capture). If the app needs translation or properties, use a confidential app and keep the secret on a helper/server.
- **OSS bucket creation and signed uploads are app-only (2-legged).** A 3-legged token can't create your bucket.

Details, flows and the scope table: `references/auth-and-scopes.md`.

## The usual building blocks

- **OSS** (storage): bucket names are **global across every APS customer**, lower case (`a-z 0-9 _ - .`), 3–128 chars. Use `<clientid-lowercase>-<purpose>`. 409 = name taken. Upload via **signed S3 upload**: GET links › PUT parts (≥ 5 MB except the last) › POST complete.
- **Model Derivative**: URN = objectId in **URL-safe Base64 without `=`**. POST job (`svf2`, views `2d`+`3d`; for RVT add `advanced.generateMasterViews: true` to get rooms) › poll **manifest** until `status: success` › **metadata** (view GUIDs) › **properties** (202 = still preparing, ask again). **Each job is metered.** Never re-translate in a loop; reuse a URN that already succeeded.
- **Viewer** (v7, loaded only from Autodesk's address, pin the version): `env: 'AutodeskProduction2'`, `api: 'streamingV2'` for SVF2; token from your helper with `viewables:read`. Map Revit **UniqueId = viewer `externalId`** with `model.getExternalIdMappingAsync()` (the callback form is deprecated), then `isolate`, `fitToView`, `select`.
- **Forma (ACC) data**: hubs › projects › top folders › folder contents › item versions; the version's `relationships.derivatives.data.id` is the URN. The hub admin must add the app's Client ID under **Hub Admin › Custom Integrations** first, or the hub won't appear.

Code patterns and gotchas: `references/oss-md-viewer.md`, `references/forma-data.md`.

## Errors in plain words (say these, not just the code)

| Code | Plain words | Usual fix |
|---|---|---|
| 401 | Not signed in: token missing, wrong or expired | Check `.env` keys; get a new token (they last ~1 hour) |
| 403 | Signed in but not allowed | Missing scope; API not ticked for the app; Forma admin hasn't added the app; PKCE app calling Model Derivative |
| 404 | Not found (or this app can't see it) | Wrong bucket/URN/id; wrong region; file deleted (bucket retention) |
| 409 | Already exists | Bucket name taken: pick another (global names) |
| 429 | Too many requests | Wait and retry with a growing pause; don't loop |
| 202 | Still working (not an error) | Ask again in a few seconds |

## Costs (free tier, checked 4 Dec 2026)

Since Dec 2025 apps live in an **APS developer hub** (Free or Paid). Free tier, per month: **Model Derivative 20 complex jobs + 60 simple jobs + 300,000 basic calls**; Automation 300 processing minutes per product. Data Management, Webhooks, Viewer and the Forma APIs listed on Autodesk's rate sheet are not metered. Past a free cap, that API **stops until next month** unless the hub moves to a paid tier (Pay as You Go or Flex tokens). The Free tier asks for a payment method to verify identity. Always tell the user how many jobs a script will use. Details: `references/costs.md`.

## Reading current docs

Autodesk's **Product Help MCP** (free, no sign-in) searches Autodesk help and, when asked with `sources: aps_api_documentation`, the APS API reference (English only; reference pages, not tutorials). It only reads docs: it never calls APS or sees project data. Add it to Claude Code once:

```
claude mcp add --transport http autodesk-product-help https://developer.api.autodesk.com/knowledge/public/v1/mcp
```

If it's connected, check endpoint details with it before writing a call you're unsure of. If not, say which facts come from this skill (dated 4 Dec 2026).

## Before you say "done"

- `.env` exists but is **not** in git, and no file you wrote contains the secret (search for the first characters the user would recognise: ask them to check, don't read the secret yourself).
- A real token came back; a real call to each API worked; the user saw the page.
- Tell the user how many Model Derivative jobs you used.

## Change log

- 1.0 (Dec 2026): first version, from Session 7 of *AI for BIM Professionals*.
