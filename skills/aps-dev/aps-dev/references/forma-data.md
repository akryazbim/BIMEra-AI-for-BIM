# Forma (formerly ACC) data with a 3-legged token

Autodesk Construction Cloud is now branded **Forma** (Docs › Forma Data Management). The APIs keep their old paths.

## Before any call works
1. The app is a **Traditional Web App** with the callback URL registered.
2. A **hub admin** adds the app: **Hub Admin › Custom Integrations › Add custom integration**, enter the **Client ID**, name, description; without a Secure Service Account choose "Proceed anyway"; Add. Until then the hub doesn't appear in `GET /project/v1/hubs` (or calls return 403).
3. The signed-in person must be a member of the project.

## Walk the tree (all `data:read`, 3-legged)
| Step | Call | Take from the answer |
|---|---|---|
| Hubs | `GET /project/v1/hubs` | `data[].id` (starts with `b.` for Forma/BIM 360), `attributes.name` |
| Projects | `GET /project/v1/hubs/{hubId}/projects` | `data[].id`, name |
| Top folders | `GET /project/v1/hubs/{hubId}/projects/{projectId}/topFolders` | "Project Files" folder id |
| Folder contents | `GET /data/v1/projects/{projectId}/folders/{folderId}/contents` | `type` folders/items; items with `.rvt` names |
| Versions | `GET /data/v1/projects/{projectId}/items/{itemId}/versions` | latest version's `relationships.derivatives.data.id` = **URN** |

Forma usually translates Revit files on upload, so the derivatives often already exist: reading manifest/metadata/properties are "basic interactions" (cheap), not new jobs. Don't start a translation job on a Forma file unless the manifest is missing.

## QA without Revit (from properties)
Read the 3D (master) view's properties and check them in code: rooms without a name or with zero area, doors without a Mark, duplicate Marks. **Properties carry no category**: read the object tree `GET .../metadata/{guid}` (202 = ask again); the first level under the root is the category ("Walls", "Doors"…), then family, type, element. The property list also contains those category/family/type nodes: check **leaf** elements only. Show results with the object's `externalId` so the Viewer can zoom to it (Viewer token = the person's token, or a down-scoped one).

## Trials
A **Forma Build 30-day trial** includes a sample project (as of Dec 2026 it starts as "Forma Build Essentials" with "Sample Project - Snowdon Towers", including a structural .rvt). **That trial hub has no Custom Integrations** (Hub Admin says "You don't have the required subscription"), so a custom APS app can't reach its data. Symptom: 3-legged sign-in works, but `GET /project/v1/hubs` returns 200 with 0 hubs and one `403 BIM360DM_ERROR` warning per region. Explain it as the admin gate, not a bug.

## Reading the hubs answer
`GET /project/v1/hubs` answers **200** even when it finds nothing: look at `meta.warnings`. One `403 BIM360DM_ERROR` per region = no hub has allowed this app. **401** = the token is bad or expired.
