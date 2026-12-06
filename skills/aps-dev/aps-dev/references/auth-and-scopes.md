# Authentication, app types and scopes

## The three app types (aps.autodesk.com › My applications › Create application)

| Type | Secret? | Grants | Use it for |
|---|---|---|---|
| **Traditional Web App** | Yes | 3-legged code; 2-legged client credentials | A server or local helper that keeps the secret. Covers both "our own bucket" and "a person's Forma files". |
| **Server-to-Server** | Yes | 2-legged only | Background jobs with no user at all. |
| **Desktop, Mobile, Single-Page App** | **No** | 3-legged with **PKCE** | Apps on users' PCs or in the browser. **Can't call Premium APIs (Model Derivative, Automation, Reality Capture).** |

Callback URL (3-legged only): registered on the app; must match the `redirect_uri` you send exactly. For a local helper: `http://localhost:<port>/api/auth/callback`.

## Token flows in plain words

- **2-legged** ("the app itself"): POST `/authentication/v2/token` with `Authorization: Basic base64(clientId:clientSecret)`, body `grant_type=client_credentials&scope=...`. Server-side only.
- **3-legged** ("a person signs in"): send the browser to `/authentication/v2/authorize?response_type=code&client_id=...&redirect_uri=...&scope=...&state=<random>`; Autodesk returns `?code=...&state=...` to your callback; your server swaps the code for tokens (POST `/authentication/v2/token`, `grant_type=authorization_code`, Basic auth). Check `state` matches.
- **PKCE** (3-legged, no secret): make a random `code_verifier`, send `code_challenge = base64url(SHA256(verifier))` with `code_challenge_method=S256` on authorize; send `code_verifier` (and `client_id`, no secret) on the token swap. For a desktop app, listen on a `http://localhost:<port>/` callback or use a custom URL scheme.

## Caching and refresh

- Access tokens last about **1 hour** (`expires_in`). Cache them **in memory** with the expiry time; renew ~5 minutes early. Don't write tokens to disk unless the user asks; if you must, put the file in `.gitignore`.
- 3-legged responses include a **refresh token**: swap it (`grant_type=refresh_token`) for a new access token without signing in again. You may ask for fewer scopes on refresh (down-scoping).
- One cached token per scope set (a server token and a viewer token are different tokens).

## Scopes (least privilege)

| Job | Scopes |
|---|---|
| Create our bucket | `bucket:create` (+ `bucket:read` to check it exists) |
| Upload to our bucket | `data:write data:create` |
| Start a translation | `data:read data:write` |
| Read manifest / metadata / properties | `data:read` (manifest also accepts `viewables:read`) |
| Token given to a browser for the Viewer | **`viewables:read` only** |
| List Forma/ACC hubs, projects, folders, versions | `data:read` |
| Search | `data:search` |
| Design Automation | `code:all` (powerful: avoid unless needed) |

Never ask for `data:write` on a token that a browser can see.
