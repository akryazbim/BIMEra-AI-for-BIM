# aps-dev

A skill for building things with **Autodesk Platform Services (APS)**, Autodesk's cloud for developers (formerly Forge), and with **Forma** (formerly Autodesk Construction Cloud) data. It's written for people who don't program: the AI explains every step in plain words and keeps your keys safe by default.

## What it does

- Helps the AI **upload a Revit model** to your own APS storage, **convert it for the web** and show it in the **APS Viewer**, for example as one HTML page you can send to a client.
- Helps it **read model properties** without Revit and run simple QA checks (rooms without names, duplicate Marks, very small rooms).
- Picks the right **app type** and **pass (token)**: 2-legged when the app works on its own storage, 3-legged when a person signs in to reach their Forma projects, PKCE for desktop sign-in without a secret.
- **Security rules it always follows:** the client secret lives only in a `.env` file you type yourself (never in a chat, code, Git or a Revit add-in); `.gitignore` first; shared pages get a **view-only** pass; ask for the least access needed.
- Says **how many paid conversions** a step will use before running it (the free plan includes about 20 Revit conversions a month) and reuses finished conversions.
- Explains error codes in plain words: 401 not signed in, 403 not allowed, 404 not found, 409 already exists, 429 slow down.

You need a free APS account and app (aps.autodesk.com) with your Client ID and Client Secret. Revit isn't needed for the web viewer or the property checks.

## Install

- **Claude Code (recommended):** copy the [`aps-dev`](aps-dev/) folder into `<your project>\.claude\skills\`. Claude Code can then write and run the scripts on your PC, where your `.env` file is.
- **Claude app:** turn on code execution (Settings › Capabilities), then **Plugins › Skills › + › Upload a skill** and pick [`aps-dev.zip`](aps-dev.zip). In the app the AI can explain and write the code, but you run it on your own PC. Never paste your secret into the chat.

## Before your first prompt

1. In your project folder, create a file called `.env` (in Notepad) with two lines:
   ```
   APS_CLIENT_ID=paste-your-client-id
   APS_CLIENT_SECRET=paste-your-client-secret
   ```
2. Copy the two values from your app's page on aps.autodesk.com. Save. Don't show this file to anyone, and don't paste it into the AI.

## First prompt to try

> Upload my Revit model `MyModel.rvt` (in this folder) to my APS storage, convert it for the web, and write one `viewer.html` that I can send to a client. Use Node 22 with no packages. My keys are in `.env`: don't open it. Tell me how many conversion jobs this will use before you start.

## Good to know

- A shared viewer page carries a **view-only pass that expires after about an hour**. Run the script again for a new hour (no new conversion). For a permanent link, host a small page on a server.
- To read a company's **Forma** projects, the **hub admin** must first add your app's Client ID under **Hub Admin › Custom Integrations**. Free Forma trials don't include that page.
- APS changes often. The skill is dated December 2026; it tells the AI to check Autodesk's current documentation when a detail matters (Autodesk's free **Product Help MCP** can do that in Claude Code).
