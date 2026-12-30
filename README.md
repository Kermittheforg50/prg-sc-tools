# SC Tools (v3.1.2)

A standalone, local-first Windows desktop companion app (`SC-Tools.exe`) for **Star Citizen**—built as a perk for members of **Promethean Recovery Group (`PROMERG`)** and free for personal Star Citizen play.

**[Download Latest Release (`SC-Tools-v3.1.2.zip`)](https://github.com/Kermittheforg50/prg-sc-tools/releases/latest)**

---

## Quick Start

1. Download **`SC-Tools-v3.1.2.zip`** from the [Latest Release](https://github.com/Kermittheforg50/prg-sc-tools/releases/latest).
2. Extract the entire zip into a folder of your choice (keep `SC-Tools.exe`, `data/`, `fonts/`, and `tools/` together in the same folder).
3. Double-click **`SC-Tools.exe`**.
   - **Windows SmartScreen notice:** Because SC Tools is an unsigned community desktop app, Windows may show *"Windows protected your PC"*. Click **More info** → **Run anyway**.
   - **Your personal data:** All settings, Hangar imports, hauling loads, presets, pinned blueprints, and Rep tab standings are stored locally in **`my-settings/`** next to `SC-Tools.exe`.
   - **Upgrading from an earlier version (v1.x / v2.x):** Copy your existing `my-settings/` folder into your new `SC-Tools` folder before launching.

---

## Automatic Updates (New in 3.0)

SC Tools 3.0 checks this repository automatically on startup (and on demand in **Settings**):

- **App Updates:** Checks [GitHub Releases](https://github.com/Kermittheforg50/prg-sc-tools/releases/latest). When a new version is available, SC Tools notifies you, downloads and installs the update, and restarts automatically—**preserving your `my-settings/` folder**.
- **Data Updates:** Checks `data/data-manifest.json` on `main` using SHA-256 verification and pulls updated UEX and Star Citizen Wiki JSON data automatically without touching `SC-Tools.exe` or `my-settings/`.

---

## What's Inside

- **Tools Tab:** Mining Overlay, Refinery Timer, Anti-AFK helper, Live Telemetry Bar (SC 5.0), Star Citizen game watcher, auto-start options, and settings backup.
- **Live Telemetry Bar (SC 5.0):** Connects to Star Citizen 5.0's built-in local telemetry service (`127.0.0.1:2942`) with center-screen **NO AIR** / **HELMET OFF** alerts and an offline **Demo Mode**.
- **Blueprints & Wikelo Tab:** Wishlist, Crafting Recipes (with custom recipe editor), Wikelo trades with **reverse ingredient search** (find every contract that uses a given item), Pinned items, and Owned blueprints (via read-only `Game.log` scanning).
- **Hangar Tab:** Owned ships (HangarXPLOR / FleetYards JSON import, loaner matrix, stock loadouts) and **Where to Buy** (filtered to in-game buyable and rentable ships, sorted alphabetically as `Model (Make)`).
- **Hauling Manager & Suggest a Haul:** Track cargo loads with UEX sell-price estimates and plan multi-leg UEX trade routes, including an **Auto-load stations only** filter.
- **Ship Loadout Planner & Top Overlay Strip:** Erkul-style power-pip simulation with per-system ON/OFF toggles (powering systems down to 0 pips when needed), estimated cooling, life support, per-material crafting quality, MOLE mining heads + modules, and saved presets.
- **Rep Tab (New in 3.1):** Track Star Citizen faction and guild reputation across three sub-tabs — **Standing (Input)** (16:9 and 21:9 ultrawide mobiGlas Delphi screenshot scanner with maxed/unstarted/3-tile detection and multi-track sub-header OCR, manual rank + % entry, optional `Game.log` auto-tracking), **Missions** (virtualized, sortable contract browser with collapsible full-details panel and **Open on SCMDB** links), and **Planner** (multi-faction unlock goals such as the MISC Pelican preset, plus custom single-faction rank targets).
- **Side Drawer:** Focus-free overlay drawer over Star Citizen (Borderless Windowed) for Pinned, Wishlist, Wikelo, Refinery, Minerals, and Hauling.
- **Accessibility & Display:** Independent **App UI Scale** and **Live Telemetry Bar Scale** controls for standard and ultrawide/high-DPI displays, optional **Profanity Filter** (ON by default), and bundled dyslexic-friendly fonts (`OpenDyslexic`, `Atkinson Hyperlegible`, `Lexend`).

---

## Connecting Star Citizen 5.0 Live Telemetry

1. In Star Citizen 5.0, open **Options → Comms, FOIP, VR & Head Tracking**.
2. Set **Game Telemetry** to **Yes** and click **Game Telemetry Passphrase** to copy it.
   - Optional `user.cfg` equivalent:
     ```ini
     server.game.telemetry.enabled = 1
     server.game.telemetry.passphrase = YourPassphraseHere
     ```
3. In SC Tools, open **Tools → Live Telemetry Bar (SC 5.0) → Settings…**, paste your passphrase (keep Host `127.0.0.1` and Port `2942` unless you changed it), click **Save**, then click **Turn On**.
4. Toggle visibility anytime with **Ctrl+Shift+T** (customizable under **Settings → Hotkeys & Sounds**).

---

## Rep Tab: Tracking Faction & Guild Reputation (New in 3.1)

The **Rep** tab keeps track of your Star Citizen reputation with factions and guilds, shows which contracts unlock at each standing, and plans the runs needed to reach a goal. A fresh install starts **base-zero** (no saved standing) until you scan, enter, or log something.

### 1. Capture your mobiGlas Delphi REP screenshots in Star Citizen

1. In Star Citizen, open your **mobiGlas** and go to the **Delphi** app, then open the **REP** page.
2. Select a faction or guild so its reputation ladder is shown, with your current rank tile outlined in **mint green**.
3. Take a screenshot (for example with **PrintScreen**). Star Citizen saves screenshots as `.jpg` files in your `StarCitizen\LIVE\ScreenShots` folder.
4. Repeat for each faction or guild you want to track — one faction per screenshot.

Tips for clean scans:
- Keep the full Delphi REP ladder visible, including the faction name at the top.
- Use a normal 16:9, 16:10, or ultrawide resolution; the scanner scales to the centered 16:9 mobiGlas view.
- Avoid cropping, resizing, or adding overlays to the screenshot.

### 2. Scan the screenshots on the Standing (Input) sub-tab

1. Open **Rep → Standing (Input)** in SC Tools.
2. Bring your screenshots in with any of these:
   - **Scan Folder** — pick the folder that holds your screenshots (for example `StarCitizen\LIVE\ScreenShots`) to scan every `.jpg` / `.png` inside it.
   - **Scan File(s)** — pick one or more screenshot files.
   - **Drag-and-drop** — drag screenshot files onto the SC Tools window.
   - **Paste (Ctrl+V)** — copy a screenshot to the clipboard, then press **Ctrl+V** or click **Paste (Ctrl+V)**.
3. Check the **Scan & Activity Log**. Each successful scan lists the faction, detected rank, progress %, and estimated rep. If the faction name could not be read, SC Tools asks you to pick the faction for that screenshot.
4. To correct anything by hand, select the faction, choose its rank from the dropdown, set the **%** slider, and click **Save Standing**. **Reset All Standing** clears everything back to base-zero.

Your standings are saved locally in `my-settings/`, so they survive restarts and updates.

### How the mint-green active tile detection works

- On the Delphi REP page, the rank tile you are currently working through is drawn with a **mint-green outline**, and the tiles for ranks you already completed glow mint green.
- The scanner looks for that mint-green color in each tile position of the ladder grid and picks the tile whose border has the most mint-green edges. That tile is your **current rank**.
- It then measures how far the mint-green **progress bar** inside that tile is filled to estimate your progress (%) toward the next rank, and converts rank + % into estimated reputation using that faction's Alpha 5.0 rank thresholds.
- Windows built-in OCR reads the faction name from the top of the Delphi page so the result is assigned to the right faction or guild.

### Missions browser

- **Rep → Missions** lists the bundled contract catalog (`data/rep-contracts.json`, built from the Star Citizen Wiki API for Alpha 5.0.0-LIVE), including factions, guilds, dual-rep payouts, unlock standings, and story chains shown as +0 rep.
- Filter by faction/guild, board tab (Local / Regional / Global / Intra-System), ship size, unlocked only, or dual-rep only, and search by contract title, faction, or guild.
- **Click a column header to sort** by Contract, Faction / Guild, Rep Gain, Unlock, or Board / Type. Click the same header again to reverse the order; the active column shows a **▲** (ascending) or **▼** (descending) arrow. Rep Gain starts with the highest total rep first, and Unlock starts with the lowest requirement first.
- Hover over a row to see its full contract name, faction, rep gain, unlock requirement, and location.
- Click **+1 Run** on a row (or select a row and click **+1 Run (selected)**) to add that contract's reputation to your standing.

### Rep Planner

- **Rep → Planner** works out which contracts to run, and how many times, to reach a goal from your current standing.
- Choose a goal preset such as **Unlock MISC Pelican (Tools Stolen from Teach's)**, including its Small-Ship Red Wind and Large-Ship Covalex routes, or pick any faction and a target rank for a custom plan.

### Game.log auto-tracking

- Tick **Live Game.log Tracking** on the Standing (Input) sub-tab to have SC Tools watch Star Citizen's `Game.log` (read-only) while you play.
- When a contract completion is written to the log, SC Tools matches it to the catalog by the longest, most specific contract title and adds that contract's reputation automatically.
- If `Game.log` is not found, set your Star Citizen game folder under **Settings**.

---

## Privacy & Game-Safety Notice

- **Local-First & Zero Tracking:** SC Tools has no accounts, no login, no analytics, and no telemetry collection. Your hangar, settings, and logs never leave your PC.
- **Network Activity:** The only outbound network requests SC Tools makes are read-only checks to this GitHub repository for app releases and data updates.
- **Read-Only Game Interaction:** SC Tools does **not** inject into Star Citizen, modify game memory, alter game files, or intercept game network traffic. Live Telemetry connects only to Star Citizen's official local telemetry port (`127.0.0.1`), blueprint scanning reads `Game.log` in read-only mode, and the Mining Overlay reads on-screen display pixels.
- **Optional Helpers:** Optional quality-of-life tools (such as the Anti-AFK helper) are disabled by default and are used strictly at your own discretion in accordance with Cloud Imperium Games' Terms of Service.

---

## Data Sources & Third-Party Credits

- **Star Citizen Wiki API** ([api.star-citizen.wiki](https://api.star-citizen.wiki)) — Ship data, stock loadouts, recipes, Wikelo trades, crafting quality curves, and the Rep tab faction, guild, and contract catalog.
- **UEX** ([uexcorp.space](https://uexcorp.space)) — Commodity prices, trade routes, and in-game ship purchase/rental prices.
- **HangarXPLOR & FleetYards** — JSON import format compatibility only (no code from either project is used).
- **Fonts** — `OpenDyslexic`, `Atkinson Hyperlegible`, and `Lexend`, bundled privately in `fonts/` under the **SIL Open Font License 1.1**.

Full third-party license texts are included in `THIRD-PARTY-NOTICES.txt` inside the release package.

---

## Promethean Recovery Group (`PROMERG`)

*"Second life for the left behind."*

- **Website:** [promerg.kermittheforg50.workers.dev](https://promerg.kermittheforg50.workers.dev)
- **RSI Organization:** [robertsspaceindustries.com/en/orgs/PROMERG](https://robertsspaceindustries.com/en/orgs/PROMERG)
- **Discord:** [discord.gg/24zxySZqZr](https://discord.gg/24zxySZqZr)

---

## Legal Disclaimers & Terms of Use

- **Unofficial Fan Project:** This is an unofficial Star Citizen fan project and is **not affiliated with or endorsed by Cloud Imperium or Roberts Space Industries**. Star Citizen®, Roberts Space Industries®, and Cloud Imperium® are registered trademarks of Cloud Imperium Rights LLC. All game content, names, and materials are copyright of their respective owners.
- **No Warranty / Limitation of Liability:** This software and its bundled data are provided **"AS IS"**, without warranty of any kind, express or implied, including but not limited to warranties of merchantability, fitness for a particular purpose, accuracy, or non-infringement. In-game prices, locations, ship stats, and availability change frequently between Star Citizen patches and are provided on a best-effort basis. You use this software entirely at your own risk. In no event shall the author or Promethean Recovery Group be liable for any direct, indirect, incidental, special, or consequential damages, data loss, account actions, or in-game losses arising out of the use or inability to use this software.
- **Copyright & Usage:** Copyright © 2026 Promethean Recovery Group. All rights reserved. SC Tools is free to download and use for personal, non-commercial Star Citizen gameplay. Unauthorized redistribution, resale, or rebranding of the compiled application or Promethean Recovery Group assets without permission is prohibited.
