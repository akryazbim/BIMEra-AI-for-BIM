# OSS, Model Derivative and the Viewer: patterns and gotchas

Base address: `https://developer.api.autodesk.com`

## OSS (our storage)
- Create: `POST /oss/v2/buckets` `{ "bucketKey": "...", "policyKey": "temporary" }`. App-only token (`bucket:create`). 409 = taken (maybe by another customer: names are global). Optional header `x-ads-region` (US default, EMEA, AUS, CAN, DEU, IND, JPN, GBR).
- Check: `GET /oss/v2/buckets/{bucketKey}/details` (404 = doesn't exist yet).
- Retention: `transient` 24 h, `temporary` 30 days, `persistent` until deleted. Say which one you chose and why.
- Upload (signed S3, 3 moves):
  1. `GET /oss/v2/buckets/{b}/objects/{key}/signeds3upload?parts=N&minutesExpiration=30` › `uploadKey`, `urls[]`.
  2. `PUT` each part's bytes to `urls[i]` (no auth header: the link is the permission). Parts ≥ 5 MB except the last.
  3. `POST /oss/v2/buckets/{b}/objects/{key}/signeds3upload` `{ "uploadKey": "..." }` (always, even for one part) › `objectId`.
- Give each upload a new object key (name + timestamp) unless you mean to replace a file.

## Model Derivative (metered)
- URN: `base64(objectId)` with `+`→`-`, `/`→`_`, no `=`.
- Translate: `POST /modelderivative/v2/designdata/job`
  ```json
  { "input": { "urn": "<urn>" },
    "output": { "formats": [ { "type": "svf2", "views": ["2d", "3d"], "advanced": { "generateMasterViews": true } } ] } }
  ```
  200 = started, 201 = already translated (no new job). Header `x-ads-force: true` re-translates (costs a job). Region: `region` header.
- Status: `GET /modelderivative/v2/designdata/{urn}/manifest` › `status` pending/inprogress/success/failed/timeout, `progress` like "45% complete". Poll every 5–10 s, give up after ~20 min.
- Views: `GET .../{urn}/metadata` › `data.metadata[]` with `guid`, `role` (2d/3d), `isMasterView`.
- Properties: `GET .../{urn}/metadata/{guid}/properties` › `data.collection[]` with `objectid` (viewer dbId), `externalId` (Revit **UniqueId**), `name`, `properties` grouped (`Identity Data`, `Dimensions`, ...). **202 = still preparing**: wait and ask again. 413 = over 20 MB (use `forceget=true` or the query endpoint).
- `objectid`/dbId can change after a re-translation; store `externalId` (UniqueId) instead.
- Linked Revit models: zip host + links and translate as a composite.

## Viewer v7
```html
<link rel="stylesheet" href="https://developer.api.autodesk.com/modelderivative/v2/viewers/7.133.1/style.min.css">
<script src="https://developer.api.autodesk.com/modelderivative/v2/viewers/7.133.1/viewer3D.min.js"></script>
```
- The script must load from Autodesk's address. Pin a version for demos (`7.*` = latest, which can change overnight). 7.133.1 was the latest on 4 Dec 2026.
- Init once: `Autodesk.Viewing.Initializer({ env: 'AutodeskProduction2', api: 'streamingV2', getAccessToken: cb => fetch('/api/token/viewer').then(r => r.json()).then(t => cb(t.access_token, t.expires_in)) })`. (For old SVF: `AutodeskProduction` + `derivativeV2`.)
- Which 3D view: for Revit, load the phase's **master view** (it has rooms). The metadata API flags it `isMasterView: true`, but in the viewer's document the flag is missing: pick the 3D node whose name equals one of its `phaseNames` (e.g. "New Construction").
- Views, unplaced rooms and type/family nodes also have ids in the externalId map but **no geometry**: count fragments (`instanceTree.enumNodeFragments(id, cb, true)`) before isolating, else the screen goes empty.
- `new Autodesk.Viewing.GuiViewer3D(div)`, `viewer.start()`, `Autodesk.Viewing.Document.load('urn:' + urn, ok, fail)`, `viewer.loadDocumentNode(doc, viewNode)`.
- Revit element › viewer: after `OBJECT_TREE_CREATED_EVENT`, `const map = await model.getExternalIdMappingAsync()` (UniqueId › dbId). Then `viewer.isolate(ids)`, `viewer.fitToView(ids)`, `viewer.select(ids)`. Reset: `viewer.isolate([])`, `viewer.fitToView()`.
- Things that are not 3D elements (views, unplaced rooms, warnings without elements) have no dbId: say so on the page instead of failing silently.
- The Viewer loads derivatives from `api.aps.autodesk.com` too (company firewalls).

## Architecture for a Revit add-in (no secret in the DLL)
```
Revit add-in --(file path + issues, 127.0.0.1 only)--> local helper (reads .env) --(secret)--> APS
browser page <--(viewer token: viewables:read)-- local helper
```
The add-in copies the saved .rvt (open with `FileShare.ReadWrite`, Revit holds the file) into one fixed folder; the helper accepts files only from that folder, answers at once and uploads/translates in the background; the page polls the job and loads the viewer when ready.
