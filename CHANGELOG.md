# Changelog

## 3.1.2 — 5.0 Data Refresh, Faction OCR Fix, 5.0 Game.log Tracker & Mission Links (2026-12-29)

### Data (Alpha 5.0.0-LIVE.13486822)
- **Blueprints / recipes:** `recipes-snapshot.json` refreshed from the Star Citizen Wiki API to 5.0.0-LIVE.13486822: 1,627 → 1,713 recipes (86 added, including the Model-K2 rifles and battery, Stalwart, Okunis, Sabir, OptiMax, Verdict and Hellion sets). Every contract that can drop a blueprint is now listed (previously only the first 6). Metamaterial Test #188 is still missing because of how the Wiki API formats its choice group.
- **Quality / materials:** `quality-snapshot.json` refreshed to 5.0: 1,556 → 1,597 entries.
- **Wikelo:** `wikelo-snapshot.json` 69 → 74 trades and `wikelo-items.json` 101 → 103 items, both now 5.0.
- **Rep contracts:** `rep-contracts.json` rebuilt from the 5.0 Wiki API (1,270 contracts, 53 tracks, Nyx I Guild Hall boards included) and now stores each contract's blueprint pool.
- **Loadout planner:** refreshed from the 5.0 Wiki API; stock flight blades filled in on several ships and the Meteor's stock main cannons now match the API (Echion Repeater).
- **Ships, ship loadouts:** already 5.0; re-checked against the Wiki API, no content changes.
- **UEX prices:** commodity, trade and ship prices refreshed from the UEX API on 2026-12-29.
- **Not refreshed:** `loaner-matrix.json` (RSI Knowledge Base, hand-typed, still labeled 4.10.3), `hangar-comes-with.json` and `wikelo-item-sources.json` (hand-checked lists) are unchanged.
- **Auto-updater downgrade protection:** startup data checks now compare game version and manifest date before pulling any file, so older data on GitHub will never overwrite newer local 5.0 data.
- **Consistent tab reloads:** after a live data reload, all tabs (including Blueprints recipes, wishlist, pins, owned, Wikelo, Hangar fleet, Hauling, and Rep) refresh together and stay in sync.

### Faction Name OCR
- Fixed a broken tab-escape typo in the Windows PowerShell OCR script that stopped OCR from running, and added an automated PowerShell syntax + smoke test so script typos can't slip through again.
- The Delphi scanner tries 9 versions of the faction header crop (2x black-on-white, native grayscale, inverted, taller, 0.75x, 0.5x, 2x inverted, wider, and tighter) and uses the first match.
- Replaced the oversized error popup with a normal-sized Assign Faction dialog that shows a short summary line and tucks the raw OCR text and errors into a collapsible, scrollable **Details** box.
- Batch-level OCR engine or script errors now warn once per scan batch instead of repeating on every screenshot, and the full error is always written to the scan log.
- New **Save OCR debug crops** checkbox saves every crop and an `ocr-results.txt` under `logs/ocr-debug`.

### Game.log Tracker (Updated for 5.0 Logs)
- Uses `<EndMission> ... CompletionType[Complete]` as the primary completion signal, and recognizes 5.0's bare-title completion notifications when confirmed by `<EndMission>` or `<MissionEnded>` for the same mission ID.
- Normalizes logged and stored titles (strips `<EM4>` reward tags, non-breaking spaces, and extra whitespace), adds anchored placeholder matching for `[TargetName]` / `[Location]` contracts, and adds regional/rank suffix aliases for certifications.
- Remembers `Contract Shared:` titles as a fallback, stops marking a mission ID as processed after a failed match, eliminates wrong haul/distress substring matches, and reads the entire current session at startup instead of only the last 4 MiB.
- Read errors are shown instead of ignored, and the status line shows the watched `Game.log` path, last line read, and completion count.

### Missions, Blueprints & Search
- **Blueprints → Rep Missions:** clicking an amber contract under a blueprint (in both **Recipes** and **Wishlist**) opens **Rep → Missions** and selects that contract. When several factions share the same title, the contract whose blueprint pool contains that blueprint is picked first.
- **aUEC Payout column** in Rep → Missions, shown as a range (for example `45,000–52,000 aUEC`), a single value when min and max are the same, and `—` when unknown. Click the header to sort; unknown payouts stay at the bottom.
- **Mission details** now list the aUEC payout and the contract's blueprint pool (every blueprint it can drop, with the drop chance when it is below 100%).
- **Search ranking:** hyphen/space/no-separator normalization in autocomplete and fuzzy search now ranks exact token matches (like searching `k-2` for `Model-K2`) above unrelated partial matches (like `G-2` helmets).

## 3.1.1 — Mission Details Panel, Ultrawide Delphi Scanner & Multi-Track Factions (2026-12-29)

### Rep Tab Upgrades
- **Collapsible Mission Info Panel + SCMDB Link:** Clicking any row in **Rep → Missions** now opens a collapsible details panel at the bottom of the virtualized grid (keeping the fast virtualized list and sortable headers intact). View full mission details — faction, giver, mission type, board tab, ship class, aUEC pay range, legality/combat/solo badges, time limit, cooldown, location, rep rewards, unlock status, chain/cargo notes, and full mission description — plus a one-click **Open on SCMDB** button and a **Show Details / Hide Details** toggle.
- **Ultrawide (3440×1440) & Borderless Delphi Scanner:** Replaced fixed row-band tile detection with a border-component detector that automatically adapts to the ~2% vertical shift on 21:9 ultrawide displays while keeping 16:9 calibration intact (35/35 training screenshots detected across 16:9 and 3440×1440, including Vaughn). Added detection for borderless **maxed-out** tracks (e.g., Covalex Hauling), **unstarted** tracks (e.g., Headhunters), and **3-tile** layouts (e.g., Wikelo Emporium), while rejecting non-Delphi screenshots.
- **Multi-Track Factions & Sub-Header OCR:** Added separate Standing tracks for multi-track factions (**Covalex (Standing)**, **Ling Family Hauling (Standing)**, and **Eckhart Security (Standing)** — 53 tracks total across the catalog). The Delphi screenshot scanner now reads both the faction title and the track sub-header (`STANDING`, `HAULING`, `SECURITY`, `BOUNTY HUNTING`, `BARTER & TRADE`) to save each screenshot to the right track automatically.

## 3.1.0 — Rep & Contracts Tab (2026-12-28)

### New: Rep Tab
- **Standing (Input) — mobiGlas Delphi screenshot scanner:** Take a screenshot of each faction's mobiGlas Delphi REP page in Star Citizen, then bring it into SC Tools with **Scan Folder**, **Scan File(s)**, drag-and-drop, or **Paste (Ctrl+V)**. Windows built-in OCR reads the faction header, and calibrated mint-green detection finds the active rank tile (the tile outlined in mint green) and measures how far its progress bar is filled, so your rank and progress are recorded automatically. Manual rank dropdown + % slider and **Reset All Standing** are available too. New installs start base-zero with no saved standing.
- **Star Citizen Wiki API 5.0 catalog:** Bundled `data/rep-contracts.json` is built from the public Star Citizen Wiki API (Alpha 5.0.0-LIVE) and covers **50 factions and guilds** (including the Mercenary Guild, Interstellar Transport Guild, United Resource Workers, Academy of Science, and Imperial Sports Federation) and **1,270 contracts**, with dual-rep payouts and unlock standings. Story chains with no listed rep gain are included as +0 rep so they can be browsed and logged: Jorrit Dossier / Onyx Facility / Project Hyperion (Hockrow Agency), Gilly's Combat Gauntlet, the InterSec Vanduul chain, classic named-NPC stories (Covalex personal deliveries, Constantine Hurston, Miles Eckhart, Wallace Klim, Clovus Darneely, Ruto / Ghost Hollow, 890 Jump, Security Post Kareah, Reclaimer Breach & Steal), plus the permanent Hathor PAF / OLP contracts and Shubin QV Breaker Station Mining Rights. Temporary events, Wikelo barter trades, and racing tracks are left out.
- **Missions — virtualized, sortable browser:** A fast virtual grid lists every contract without slowing down or running out of window handles. Filter by faction/guild, board tab (Local / Regional / Global / Intra-System), ship size, unlocked status, and dual-rep, or search by title, faction, or guild. **Click any column header to sort** (Contract, Faction / Guild, Rep Gain, Unlock, Board / Type); click again to reverse, and the active column shows a ▲ / ▼ arrow. After a header sort, the list returns to the top. Hover a row to see its full contract, rep gain, unlock, and location text. Log a completion with the row's **+1 Run** button or **+1 Run (selected)**.
- **Planner:** Multi-faction unlock goal presets, starting with **Unlock MISC Pelican — Tools Stolen from Teach's** (Small-Ship Red Wind and Large-Ship Covalex routes), plus custom single-faction target rank planning from your current standing.
- **Game.log auto-tracking:** Optional **Live Game.log Tracking** reads Star Citizen's `Game.log` in read-only mode and logs contract completions automatically, matching the longest, most specific contract title.
- **Alpha 5.0.0-LIVE Data:** Bundled with the refreshed 5.0.0 ships, loadouts, and UEX prices.

## 3.0.3 — Body Temp HUD, Loadout Planner Upgrade, Persistent Logs, Safer Updates (2026-12-24)
- **NO AIR subtitle fixed:** The center-screen **NO AIR** alert now always says **CHECK YOUR HELMET**. The spicy **DUMBASS** line stays only on **HELMET OFF** when oxygen is dropping and the profanity filter is off.
- **Body Temp pill + alerts:** On-foot HUD shows **ATMO** and **BODY** temperature pills. Center-screen **HYPERTHERMIA IMMINENT / GO FIND A POOL** and **HYPOTHERMIA IMMINENT / GO FIND A FIREPLACE** fire in danger territory, with no spicy insults. Demo Mode walks through both.
- **Lower annunciator row:** Ship Mode, Door Alarm, and Shield face pills moved down with the existing fault row.
- **Alert preview buttons:** Settings can preview NO AIR, HELMET OFF, Hyperthermia, and Hypothermia on screen.
- **Loadout Planner:** Clickable pip bars, per-cooler and per-power-plant toggles, multi-plant pip math (`sum(Round(Pips_i/n)) + (n-1)*sum(Size_i)`), Cooling % bar, SCM/NAV mode, Auto-allocate, and **Reset to Stock**.
- **Log tab:** Optional Death Log from `<Actor Death>` in Game.log, session logs saved under `my-settings/session-logs/` with 30-day prune, and a date filter next to the tool filter.
- **Auto-start / auto-close:** Companion tools no longer start just because SC Tools opened. They follow the Star Citizen watcher, and process names with `.exe` now match.
- **What's New tab:** First launch after a version change opens on the What's New tab.
- **Antivirus-friendly updates:** Update zip unpacks into `SC-Tools\_update\` instead of `%TEMP%`.

## 3.0.2 — Telemetry Bar Annunciator Row, Hauling Save/Import, Searchable Dropdowns, UEX Data Refresh (2026-12-22)
- **Quantum arrival "min jump (s)" setting restored:** The minimum jump length (default 30 s) was saved and used by the arrival alert, but Telemetry Settings never showed a control for it. It is back next to **lead time (s)** and saves normally (0 = any jump).
- **Radar Altitude & Vertical Speed fixed:** Both were decoded correctly, but they were drawn last on the single-row bar, and anything that did not fit was silently dropped. The Boost readout, fault pill, and armistice pill added in 3.0.1 pushed them off. They now draw right after speed/QT ETA. While in atmosphere, a 0 value that telemetry leaves out (for example landed on a pad) shows as 0 instead of hiding the readout. They stay hidden in open space.
- **QT ETA replaces speed in quantum travel:** During quantum travel the speed readout becomes **QT ETA**. The separate ETA metric at the end of the bar is gone.
- **Boost pill removed** from the bar, along with its "Show Boost" setting.
- **Lower annunciator row:** A second row under the main bar shows PWR, WPN, THR, SHLD, COOL, QDRV, RADR, PROX, HIT, MISL and ARMISTICE. Each pill stays dark until it lights up (amber for minor, red for major, green for armistice). Both rows follow Live Telemetry Bar Scale.
- **Fuel is lowest priority:** H2 and QT fuel are drawn last on the main row, so they are the first to drop when space is tight.
- **Refinery Timer station auto-fill:** The existing Station box fills in from live telemetry when you are at a known refinery station. No new bar pill. The Station box is now a searchable dropdown.
- **Hauling manager:**
  - New optional **Starting point** (origin / pickup), shown as "Orison -> Port Tressler".
  - New optional **Auto-load cost at pickup** and **Auto-unload cost at dropoff**. Both are deducted from net profit. No estimated fees are calculated.
- **Suggest a haul:**
  - Pick a suggested trip from a list.
  - **Save / pause trip** stores it in my-settings/suggest-haul-runs.json, which survives restarts and updates.
  - Tick legs as you finish them, then **Resume saved run** later.
  - You can record auto-load / auto-unload paid per leg.
  - **Import legs to Hauling manager** brings in the selected trip. **Import remaining legs** brings in the unfinished legs of a saved run.
- **Searchable suggestion dropdowns across the app:** Blueprint Wishlist, Recipes search, Wikelo search (including ingredients), Hangar Where to Buy search, Refinery station, and the Loadout Planner ship and part dropdowns now suggest matches as you type. Hauling and Suggest a haul already had them.
- **Data refresh (2026-12-22):** UEX commodity, trade, and ship prices updated. Star Citizen Wiki ship, loadout, and stock-loadout data had no content changes.

## 3.0.1 — Anti-Boarding & Cockpit Telemetry Upgrades, Loadout Live Sync, Custom Alert Sounds, Drawer Position Controls (2026-12-21)
- **Side Drawer Position Settings Restored & Expanded:**
  - Restored **Anchor side** (`Left` / `Right`) and **Vertical offset (px from top)** inside the main **Settings** tab (takes effect immediately on Save).
  - Added live **Vertical offset** (`-50 / -10 / +10 / +50 px`) controls inside the **Side Drawer's own Settings page**, synced with the same `drawer.config.json` setting.
- **Loadout Planner + Live Telemetry Sync:**
  - Auto-sync is now enabled by default when opening the Loadout Planner and automatically switches to your active ship from SC 5.0 Live Telemetry.
  - Decodes all 9 `VehiclePowerState` booleans and mirrors live in-game system power ON/OFF toggles (`Engines`, `Weapons`, `Coolers`, `Life support`, `Radar`, `Shields`) directly into the Loadout Planner's per-system power toggles.
- **Restored Air Alerts Layout (Big Title + Subtitle):**
  - Restored the classic big title (`HELMET OFF — CHECK O2 (xx%)` / `NO AIR`) with the subtitle underneath (`CHECK YOUR HELMET OR GET TO BREATHABLE AIR`, or the spicy `, DUMBASS` variant when Profanity Filter is OFF).
- **Low Hunger & Low Hydration Audio + Visual Alerts:**
  - Bundled distinct **Liquid Glug** (`glug.wav`) for Low Hydration and **Stomach Grumble** (`stomach-grumble.wav`) for Low Hunger, with cooldown protection and compact `LOW FOOD xx%` / `LOW WATER xx%` pills right in the Live Telemetry Bar (both On-Foot and Cockpit).
- **Customizable Alert Sounds:**
  - **Quantum Arrival**, **Low Hydration**, **Low Hunger**, and **Door Breach** alert sounds are all individually customizable in **Live Telemetry Bar Settings** (built-in sounds, Mute, Windows beep, or any custom `.wav` file, each with a **Browse .wav** and **Test** button).
- **Live Telemetry Bar Cockpit Upgrades (Contextual & Toggleable):**
  - **Combined Master Mode + Sub-Mode pill:** `SCM·GUN`, `SCM·MIN`, `SCM·SAL`, `SCM·MSL`, `SCM·SCN`, `SCM·TUR`, `NAV·QT`, `SCM·RFL`.
  - **Boost indicator:** Compact `BST xx%` (highlights cyan when engaged, red when critical/low).
  - **Contextual Radar Altitude + Vertical Speed:** Automatically hidden in open space and shown only in atmosphere or near a moon/planet surface (`RALT`, `VS`).
  - **Cruise (`CRU`) & Lights (`LGT`) pills:** Shown only when active.
  - **Anti-Boarding `DOORS OPEN` Alert:** Shows a calm amber `DOORS OPEN` pill while landed, and fires a noticeable flashing `EXTERIOR DOOR OPENED!` callout + customizable klaxon alarm the instant a closed exterior door pops open (with an optional setting to also alert with sound/flash while landed). Works in pilot and turret seats whenever SC 5.0 streams ship telemetry.
  - **Major Ship Faults pill:** Surfaces major cockpit annunciator faults (`PWR`, `WPN`, `THR`, `SHLD`, `COOL`, `QDRV`, `RADR`, `PROX`, `HIT`, `MISL`) as a high-visibility `FAULT:` pill.
  - **Non-blinding Per-Face Shield Alert:** Compact callout (`FRONT/REAR/LEFT/RIGHT SHD DOWN` or `%`) when a specific shield face drops low/down on 2-face or 4-face ships.
  - Individual checkboxes in **Live Telemetry Bar Settings** to toggle any of the new cockpit indicators and alerts.

## 3.0.0 — Auto-Updates, Scaling & Layout Fixes, Loadout Power Toggling, Wikelo Ingredient Search (2026-12-21)
- **GitHub Auto-Updates (App + UEX/Wiki Data):** Checks `Kermittheforg50/prg-sc-tools` automatically on startup (toggleable in Settings, on by default) plus a manual **Check for updates now** button. When a newer release is available, an **Update available** dialog lets you download, install, and restart in one click without ever touching `my-settings/`. Fresh UEX & Star Citizen Wiki `data/*.json` files also auto-pull via `data-manifest.json` with SHA-256 verification and JSON validation. Completely silent when offline or before a release is published.
- **App UI Scale + Telemetry Bar Scale + Clipping Fixes:**
  - New **App UI scale** setting (`85%`–`150%`) in Settings and a dedicated **Bar scale (%)** setting (`80%`–`200%`) in Live Telemetry Bar Settings so the HUD bar is crisp and easy to read on ultrawides.
  - Auto-measured buttons and reflowed layouts fix every clipped/overlapping spot on both 1080p and ultrawide monitors: the **What's New** tab button, Tools tab cards & footer buttons, Hauling **Here → Destination / Here → Start** & **Commodity / SCU** row, Loadout Planner's overlay strip checkbox vs Monitor dropdown, and a wider scrollable **Live Telemetry Bar Settings** dialog.
- **Profanity Filter (ON by default in Settings):** Clean HUD alert text by default; uncheck **Profanity filter** in Settings to unlock spicy alerts including `CHECK YOUR HELMET OR GET TO BREATHABLE AIR, DUMBASS` (works in Demo Mode too).
- **Loadout Planner Rework (Erkul-style Power Toggling):** Every system column (Engines, Shields, Quantum, Coolers, Life support, Radar, Weapons, Mining) now has an **ON / OFF** toggle button. Powering a system **OFF** drops its draw to **0 pips** (bypassing locked minimums) and frees power for other systems; toggling it back **ON** restores its pips. Powered-off states save with loadout presets. Still powered strictly by UEX & Star Citizen Wiki API data.
- **Wikelo Reverse Ingredient Search:** Search the Wikelo tab by contract, reward, **or required ingredient** (e.g., `pristine gold ingot`) to see every trade that uses an item, with matched ingredients shown right in the list.
- **Where to Buy Display (`Model (Make)`):** Keeps alphabetical sorting by ship model and displays ships as `Model (Make)` (e.g., `890 Jump (Origin) - Buy at 1`), while still searching both model and manufacturer.
- **Fresh Dec 21, 2026 UEX & Star Citizen Wiki Data:** Bundled the latest prices, trade terminals, ship prices (including the new Origin M60), and ship data.

## 2.1.1 — Smarter Live Telemetry (SC 5.0)
- **Auto Here / Nearby (Hauling):** Reads your live `location.hierarchy` and matches it to UEX trade terminals and destinations. Use **Here → Destination** (Hauling manager) and **Here → Start** (Suggest a haul), or turn on **Auto-sync location** to follow you as you move.
- **Auto-detect Current Ship:** Matches the live `vehicle.name` / `class_name` to the ship catalog. **Auto ship** (on by default, can be turned off) fills the Suggest a haul ship and its cargo SCU when you board a ship, and respects a manual change until you switch ships. The Loadout Planner gets a **Current Ship** button and an **Auto-sync** option.
- **Quantum Arrival Ding:** Plays the bundled quantum-ready sound once per jump when quantum travel is active and the ETA drops to 15 s or less (lead time and on/off in Telemetry Settings). The bar shows an **ARRIVING** countdown. Sounds follow your Refinery ready sound choice ("No sound" stays silent).
- **Shield & Airlock Alerts:** **SHIELDS HIT** flash + ping when shields suddenly drop 5% or more in the cockpit (ignores shield power-off and master-mode switches, with a cooldown). **EXTREME COLD / EXTREME HEAT** with °C readout when the outside temperature passes -60 °C or 100 °C, plus **ARMISTICE** / **LEFT ARMISTICE** cues. All configurable.
- **Smarter Anti-AFK:** While live telemetry is connected, Anti-AFK pauses nudges while you're in a menu, the front end, or loading, shows "Paused (in menu / loading)", and resumes when you're back in game. With telemetry offline, Anti-AFK behaves exactly as before.
- **Center-screen O2 / Helmet alerts:** A clean, click-through, never-focus-stealing overlay in the center of the selected monitor. **NO AIR** shows for 5 seconds when you step into unbreathable air, then hides (the small NO AIR pill stays on the Telemetry Bar) and re-arms once you're back in breathable air. **HELMET OFF — CHECK O2 (xx%)** shows in red and stays until blood oxygen is back at or above the safe threshold (Low Oxygen warn %). HELMET OFF takes priority when both apply. On by default; toggle in Telemetry Settings. Demo Mode shows both.
- **Quantum arrival ding minimum jump:** New **min jump (s)** setting (default 30, 0–300) next to the quantum arrival ding in Telemetry Settings. The ding and the ARRIVING countdown only happen on jumps whose ETA reached at least that long (or the lead time, if longer), so short planet / OM hops stay silent. Set it to 0 to ding on every jump.
- **Demo Mode** now runs a 40-second loop that also shows the quantum countdown, a shield hit, the menu pause, locations, the ship, extreme cold, and armistice changes.

## 2.1.0 — Star Citizen 5.0 Live Telemetry Bar & High-DPI Laptop Fix
- **Slim Live Telemetry Bar (SC 5.0):** Always-on-top, borderless HUD bar dockable to the Top or Bottom edge of any monitor with configurable opacity, click-through mode, and global show/hide hotkey (`Ctrl+Shift+T`, integrated with Settings hotkey clash detection). Connects directly to Star Citizen 5.0's official local gRPC telemetry service (`127.0.0.1:2942`, passphrase from SC Options > Comms, FOIP, VR & Head Tracking).
- **Auto Cockpit / On-Foot Flip & Survival Alerts:** Automatically switches between **Cockpit** layout (ship name, SCM/NAV/STL master mode, speed, shields, hull, H2/QT fuel, gear/VTOL, QT ETA) and **On-Foot / EVA** layout (health, blood oxygen, food, hydration, atmosphere, location) with prominent **NO AIR**, **HELMET OFF**, **LOW FOOD**, and **LOW H2O** alert pills. (Note: SC 5.0 exposes `breathable_atmosphere` directly for NO AIR; HELMET OFF is inferred when air is unbreathable and blood oxygen drops.)
- **Auto Session Profit Tracker:** Tracks live aUEC balance deltas (`+aUEC` / `-aUEC`), session elapsed time, and `aUEC/hr` automatically from SC 5.0 telemetry, with one-click **Reset Session** in the Tools tab.
- **Built-in Demo Mode:** Preview Cockpit, On-Foot, survival alert pills, and live profit ticks on your desktop without Star Citizen running.
- **High-DPI Laptop Scaling Fix:** Switched to `HighDpiMode.DpiUnawareGdiScaled` (removing raw `SetProcessDPIAware`) so Windows 10/11 laptops running at 125%/150%/200% Display Scaling render the entire UI cleanly without clipped headers or overlapping text.

## 2.0.0 (2026-12-18)

- **Startup crash fix:** Fixed SC Tools 2.0.0 not launching. The Blueprints and Hangar split panes set 180px minimum sizes while the pane was still at its default 150px width, which threw an error before the window opened. Split-pane minimums are now applied only after the pane is sized, and splitter setup never posts work before the window handle exists. Added a crash reporter: any startup or runtime error is written to `my-settings\crash.log` and shown in a dialog instead of the app closing silently. Also hardened background UI updates, autocomplete popups, Loadout Planner splitter and pip drawing on narrow windows, saved-setting combo indexes, and the startup Wishlist auto-clear save against read-only folders.
- **Native Windows desktop `.exe` (`SC-Tools.exe`):** Ported SC Tools from PowerShell to a self-contained C# / .NET 8 WinForms `.exe` (no .NET runtime install required, no `.bat` launchers). Existing `my-settings/` and `data/*.json` files carry over untouched.
- **Navigation & What's New:** Top tab bar is now `Tools | Blueprints | Hangar | Hauling | Log | Settings | What's New | Credits`. **Hauling** is promoted to its own top-level tab (with **Hauling manager** and **Suggest a haul** sub-tabs), and **What's New** reads `CHANGELOG.md` directly. Fixed WinForms `&` mnemonic underlining globally across every label, checkbox, and button.
- **Loadout Planner (weapons + 1.3.2-style pip bars):** Pulled 170 ship weapons and 1,584 weapon hardpoints across 280 ships from the Star Citizen Wiki API into `data/loadout-planner.json`. Rebuilt the Loadout Planner into a resizable 1160×740 window with live gun swaps, 1.3.2-style segmented pip bars with locked minimums, non-overlapping right-hand panels, cooling/life-support simulation, per-material crafting quality, and MOLE heads & modules.
- **Tools Tab & Side Drawer:**
  - Removed the legacy `Set scan region` button from Mining Overlay (auto-detect handles it) and added **Alert settings** right under Start/Stop to configure mineral tags & alerts before launching Star Citizen.
  - Added **Manage jobs** right under Refinery Timer's Start/Stop (and on the Side Drawer's Refinery page) so refinery timers can be viewed, added, edited, and cleared anytime without Star Citizen running.
  - Added a dedicated **Side Drawer** status card on the Tools tab with a green active indicator dot and On/Off toggle synced to `drawer.config.json`.
  - Wired Side Drawer's Minerals **Test** buttons to display a live styled sample alert banner and play the actual configured alert sound.
  - Fixed **Preview layout** to use the real app/tool font, render the Mining Overlay sample without clipping, and detect Side Drawer edge-tab overlaps.
- **Hauling Tab:** Added forgiving live autocomplete for commodities, locations/terminals (e.g. `lorville` or `loreville` matches Lorville terminals), and ships across both **Hauling manager** and **Suggest a haul**, keeping the **Auto-load stations only** filter toggle.
- **Blueprints Tab:**
  - Recipes now display `[Owned]` and highlight owned rows in green (with an owned banner in the detail pane).
  - Wishlist ↔ Owned auto-clear automatically removes owned blueprints from your Wishlist on load, after log scans, and when marking owned (logging what was cleared).
  - Ingredients and contracts on Recipes & Wikelo are clickable to highlight details, "where to find it" sources, and contract blueprint drops. Cleaned up Wikelo item source formatting (no blank `Mission reward: ; ;` lines).
  - Default ~55/45 split-pane balance persisted in `my-settings` across restarts.
- **Hangar Tab:**
  - Owned list now uses colored section headers and divider lines for each group (`Flight ready`, `Concept`, `Loaners & included craft`, `Bought in game`, `Wikelo`, `Exec`) instead of repeated `[...]` prefixes, with safe header selection.
  - **Add a ship** now features live forgiving autocomplete from the ship database (typing `M2` suggests `M2 Hercules Starlifter`).
  - Default ~55/45 split-pane balance persisted in `my-settings` across restarts, while keeping Where to Buy filtered to buyable & rentable ships only (182 ships).
- **Settings Tab:**
  - Unified **every hotkey in the app** in **Hotkeys & Sounds** (Side Drawer toggle, next page, click-through; Hauling Manager; all 5 Refinery hotkeys) with live **clash detection**.
  - Restored **Anti-AFK wiggle interval** setting wired to `my-settings/anti-afk.config.json`.
- **Tool Launch Fix:** Launcher passes only declared script parameters (`-DataDir`, overlay font settings, `-IntervalSeconds` for Anti-AFK) with no stray flags.
- *(Star Citizen local gRPC telemetry bar is held for 2.1 so 2.0.0 `.exe` stability is verified first.)*

---

## v1.3.2

- **Hangar tab has three sub-tabs.** **Owned** is the Hangar you know (import, add, wipe, details). **Where to Buy** and **Loadout** are new (see the Loadout planner below).
- **Full stock loadouts.** A ship's details on the Owned tab now list every part it ships with, not just the guns: power plants, coolers, shield generators, quantum drive, life support, flight controller, radar, turrets, missile racks, countermeasures, tool arms and armour, with size and grade. The data comes from the game files via the Star Citizen Wiki API (taken 2026-12-15, game 4.10.3). The weapons inside turrets and the mining or salvage head on a tool arm are not in that data, so they are not shown.
- **Where to Buy.** Search any ship and see where it can be bought or rented in game, with the shop, the place, the price in aUEC (cheapest first) and the day UEX last saw the price. A ship with no in-game price (pledge-only ships) says so. On the Owned tab, **Where to buy** opens it for the ship you picked. Prices are from UEX (uexcorp.space), crowdsourced by players, and are as of the date shown on the page and on the Credits tab.
- **Suggest a haul.** In the hauling manager, press **Suggest a haul...**, type your starting money, pick a ship (the ones in your Hangar come first, or type the SCU yourself), choose how many legs (1 to 5) and, if you like, where to start. SC Tools lists the best five plans: what to buy where, where to sell it, how many SCU, what it costs, what you get, the profit and the profit per SCU. It never buys more than your money, your cargo space or the terminal's stock allows. With more than one leg the profit is reinvested and the next leg buys where the last one sold. Prices are a UEX snapshot with its date shown in the window; they may have changed in game. Travel time is not counted, and illegal goods and trips between star systems are left out.
- **Loadout planner.** On the Hangar tab's **Loadout** sub-tab, pick a ship (your Hangar ships first) and press **Open Loadout**. It opens in its own resizable window (the main window stays the same size). Every part slot is listed with what is fitted; swap any part for another of the same type and size. A **power pip panel** shows one column per category (engines, shields, quantum, coolers, life support, radar, mining): grey pips are each part's minimum and are locked, **-** stops at the minimum and **+** at the maximum or when the power plants have no free pips. Readouts show power used of available, cooling (an estimate) and life support, in green, amber or red. **Reset to stock**, and **Save / Load / Delete presets** (kept in my-settings, never in the zip). Planner only, it never changes your game.
- **Material quality in the Loadout.** Pick a part and the Quality panel lists the materials of its blueprint, each with a quality from 1 to 1000 (500 by default). Each material's curve from the blueprint data changes its stat (coolant rating, shield strength, quantum speed and fuel burn, laser power, integrity), and cooling, the part details and presets follow. Curves that are still a 1-to-1 placeholder in the game data (like "Power Pips") say "effect unknown (no data yet)" and change nothing. Parts that cannot be crafted say "not craftable".
- **Mining in the Loadout.** Mining ships list one mining head per mining turret (the MOLE has three size 2 heads, the Prospector one size 1). Swap a head for any head of that size, or take it out ("none - choose a head"); its power minimum and maximum go straight into the pip panel. Each head gets as many module lists as it has module slots; module modifiers, uses and duration come from the Wiki API, with the passive total of head and passive modules added up.
- **Overlay strip.** Tick **Show overlay strip** in the Loadout window to put a small strip at the top middle of the screen: a cooling bar and a life support bar for your planned loadout, the ship name and a PLANNED tag. It stays on top, lets clicks through and never takes the focus. It follows the Loadout window while it is open, and after that shows the last loadout you planned. Pick the game monitor or a monitor number next to the tick box; opacity and hiding from screenshots follow the drawer settings. The setting is remembered in my-settings. It only shows over the game in Borderless Windowed, and it shows planned values, not live game data.
- **Credits** lists the four new data files with their dates.

## v1.3.1

- **Drawer hotkeys work in game.** Ctrl+Shift+D, Ctrl+Shift+N and Ctrl+Shift+H now work while Star Citizen has the focus (before, the game swallowed them). Your hotkey settings stay as they are.
- **The drawer stays out of your way while you fly.** It is click-through while Star Citizen is in front and its cursor is hidden, so turning your ship no longer puts the Windows cursor over the drawer or closes it. Hold your **interaction key** (F by default) to click it. It is also clickable whenever the Windows cursor shows (menus, mobiGlas) or another window is in front, and **Ctrl+Shift+I** keeps it clickable until you press it again. Pick the key on the Settings tab (Drawer > Hotkeys).
- **Pins live in the drawer.** Pinned recipes, your wishlist, Wikelo trades and hauling loads now show only in the drawer; the separate panels over the game are gone. Their options (hide finished ingredients, wishlist missions and notes) are on the drawer's Settings page. The Refinery Timer keeps its own corner panel.
- **Hauling profit.** Type what you paid for a load and SC Tools estimates what it sells for at the destination from UEX prices, with the profit per load and for all your loads, in the hauling manager and on the drawer's Hauling page. Every UEX commodity and terminal is suggested as you type. You can type your own sell price per SCU. The prices are a snapshot ("Prices from UEX, 2026-12-15"); when UEX has no price for that commodity at that terminal, it says so.
- **Hangar tab.** Import your hangar from HangarXPLOR (FleetYards best effort) and see every ship with its status (flight ready or concept), your names for them, LTI, cargo, size, speeds, crew and base loadout. Loaners and craft that come with your ships are listed once each with where they come from. Add ships you got in game (bought with aUEC, from Wikelo or the Exec Hangar), each group with its own wipe button. Pledge cost stays hidden unless you turn it on. Anything SC Tools does not know says **Unknown**.
- **Credits tab.** Next to What's new: every data source SC Tools uses, with its date.

## v1.3.0

- **The drawer is here for everyone.** A slim tab on the edge of your screen opens a drawer over the game with your pinned recipes, wishlist, Wikelo trades, refinery jobs, Minerals and Hauling. **Ctrl+Shift+D** opens or closes it, **Ctrl+Shift+N** goes to the next page. Pick its edge, monitor, size, font and hotkeys on the Settings tab (Drawer). Your settings from 1.2.7 and from the drawer preview build carry over.
- **New Mining Overlay reader.** The scan number is now read by SC Tools' own fast reader (no Windows OCR needed for mining). It finds the number by itself on the monitor the game is on (**Auto**), so most people never need the scan-region setup again. **My box** and the calibrate tool are still there if Auto misses on your screen.
- **No more false rocks from cargo.** A number followed by a unit, like "12,000 uSCU" on a cargo screen, is no longer read as a rock signature.
- **New scan label.** Matches show in small dark boxes with a gold edge, one per match ("3 x Torite"), right under the scan number. They snap in after two steady reads and go away about 1.5 seconds after the number is gone. Pick the style, font (Match app), size and gap on the Settings tab (Mining Overlay > Scan label). The old single panel is still there as **Panel**.
- **Rock counts that make sense.** Each ore now has its own biggest-cluster size, taken from SC Tools' own signature table, so odd counts are shown as an unknown signature instead of a wrong ore.
- **Tag the minerals you want (drawer, Minerals page).** Tick Iron, Quantainium or any other scannable. When a tagged one shows up in a scan, its box can glow, flash, change text colour, get bigger text, or play a sound. Every alert is your choice and they work together. Pick the colour, size, sound (5 built in, or put your own .wav files in my-settings\my-sounds) and volume, and test each one with its own button. You get one alert per new find, not a nonstop alarm.
- **Hauling route tracker.** Add your loads (what, how many SCU, where to) in the hauling manager. **Ctrl+Shift+H** opens it from anywhere, also in game. The drawer's Hauling page lists them by destination: tick a load when it is delivered, then **Clear delivered** or **Clear all**. An optional click-through **Hauling panel** shows them over the game; move it, pick its monitor and font, and preview it on the Settings tab (Hauling overlay). You type the commodity and destination yourself; SC Tools suggests names it already knows and places you used before.

## v1.2.7

- **Owned blueprints leave your wishlist.** When a log scan finds a blueprint, or you press **Mark as owned**, it now comes off your wishlist by itself, and the pinned wishlist panel updates right away. Entries that were already owned are cleaned up the first time you open 1.2.7 (a copy of your old file is kept in my-settings). If you add something you already own, it stays until you remove it.
- **Wikelo tab.** Wikelo trades moved from the Recipes tab to their own **Wikelo** tab, so the Recipes tab is crafting only now (All, Owned, Not owned). Pick a trade to see what Wikelo asks for and how many. Click an item to see where to find it: shops (with prices), missions that give it, where the ore or raw material is found, a short note from the starcitizen.tools wiki, or the recipe to craft it and which contract gives that blueprint. When none of that is known it says **Unknown**. Nothing is guessed.
- **Pin up to 5 recipes.** The pinned recipe panel now holds 5 recipes instead of 3. If it would be taller than your screen, it is drawn a bit smaller so it fits (and if it still does not fit, the last lines are left off with "+N more lines"). The preview on the Settings tab does the same.
- **Wikelo trades get their own panel.** Pin up to 3 Wikelo trades from the Wikelo tab. They show on their own click-through panel over the game with what you still need to hand in, separate from the pinned recipes. Move it, pick its font and monitor, and preview it on the Settings tab (**Pinned Wikelo overlay**). Untick **Show pinned trades on screen** to hide it without unpinning. Trades you pinned in 1.2.6 move over by themselves, counts and all.
- **Quality effects.** Under each pinned recipe on the Pinned tab, press **Quality effects** to see how the quality of each material changes the item's stats (for example "Damage Mitigation: 0.9 at quality 0 to 1.1 at quality 1000"). The recipe details on the Recipes tab show it too. The numbers come straight from the Star Citizen Wiki API; SC Tools does not work anything out itself. Recipes without that data say **No quality data**.
- **Credits.** The new THIRD-PARTY-NOTICES.txt lists where the data comes from and the licences (Star Citizen Wiki API, UEX shop prices via the wiki API, starcitizen.tools text under CC BY-SA 4.0, and the fonts).

## v1.2.6

- **Preview for the pinned wishlist.** The Settings tab now has a **Preview layout** button for the Pinned wishlist overlay too, so you can see where it sits next to the other overlays.
- **Previews use the real font.** Every overlay preview now draws in that overlay's own font and size ("Match app" or the font you picked for it), not always OpenDyslexic, so you can judge spacing and position properly.
- **Simpler Owned tab.** The "Tick what you own" list (with Only ticked, Select all visible and Clear) is gone, since it repeated the list above it. The owned list now shows everything you own, including the ones you marked yourself ("marked by you"), and the blueprint details below it get the extra room. **Restore backup** moved up next to Scan game logs. Your owned list is kept as it was.
- **Mark as owned from the Recipes tab.** Pick a recipe and press **Mark as owned** (it reads **Unmark owned** when you already have it). The Owned tab and your wishlist update right away. The Edit and New buttons are gone. **Delete mine** only shows up if you still have recipes of your own from an older version.
- **Same-name blueprints are told apart.** Two different blueprints called "Antium Core Jet" now show as **Antium Core Jet (Torso)** and **Antium Core Jet (Helmet)** instead of a long code. Wishlist entries, pins and owned blueprints saved under the old names move over by themselves. When a name in your game log fits more than one recipe, the Owned tab now says which ones.
- **No more cut-off buttons.** The window opens wider, and button rows wrap onto a second line when the window is narrow, so the last button (like Unpin list on the Wishlist tab) is never cut off.
- **The pinned wishlist updates live.** Adding, removing, marking found or editing a note now shows on the pinned wishlist panel right away, with no unpin and repin needed.

## v1.2.5

- **More of your Smart Citizen names match.** Language packs like Smart Citizen, StarStrings, ScCompLangPack and SC LangPatch add class, size and grade tags to ship parts, so the game log says things like "Sth/2/B Bolt", "MIL1C Bracer" or "XL-1 Military A". SC Tools now sees past those tags (and past words in a different order), so those blueprints show as owned. Names that still match nothing are listed in my-settings\owned-unmatched.txt, so you can send that file to us.
- **The Owned tab is quick.** Your owned blueprints are now saved, already matched, in my-settings\owned.json, and the Owned tab shows only what you own. The full recipe list is only built if you untick "Only ticked". Your old owned list moves over by itself the first time you start 1.2.5.
- **Pin your wishlist.** On the Wishlist tab, press **Pin list** to put your wishlist over the game, click-through like the pinned recipes. Under each blueprint it shows your note and one or two missions that can give it (plus "+N more"). Don't need the missions because Smart Citizen shows them? Turn off **Show missions** on the Settings tab (Pinned wishlist overlay). You can move it and pick its monitor there too.
- **No more squished lists.** List rows now get their height from the font you picked, so the tops of letters are no longer cut off, with every font and text size.
- **Junk entries are gone.** Placeholder entries like "<= PLACEHOLDER =>" are no longer shown in the recipe list.
- **Quality per part.** On the Pinned tab, each part of a pinned recipe has its own **Q** button. Want Q900 on some power plant parts and Q750 on others? Set them one by one. Parts you don't change use the pin's overall target (a * marks the ones you changed). The pinned panel shows each part's own target.
- **Overlays use your font.** The pinned recipes, the pinned wishlist, the mining readout and the refinery panel now use the SC Tools font and text size by default ("Match app"). Each one has its own **Font** setting on the Settings tab if you want something different there.
- **Refinery job manager can do more.** Open it with the job manager hotkey (Ctrl+Shift+E by default). You can now **add a job by hand**, give a job a **name**, change its **station**, and change the **time left** (the end time is shown next to it). Named jobs show their name on the panel.
- **Refinery job history.** Every refinery job is now kept in my-settings\refinery-history.json: name, station, start time, how long it was set for, when it finished, and when you collected or removed it. Press **Job history** on the Refinery Timer card to see the list and the average time per station (and per material when it is known). Jobs you already had keep running and join the history.

## v1.2.4

- **The Owned tab opens right away.** Switching to the Owned tab used to take about 10 seconds with a big owned list, because both lists were rebuilt and every name was matched again each time. Now the matching runs in fast compiled code, the lists are kept and only rebuilt when something changed, and ticking a box only updates that one row.
- **Pick your font and text size.** On the Settings tab (SC Tools section), choose **Standard** (Segoe UI, the new default for new installs), **OpenDyslexic**, **Atkinson Hyperlegible** or **Lexend**, and a text size from 90 to 130 %. The fonts come with SC Tools (free fonts under the SIL Open Font License, see the fonts folder), so nothing has to be installed. If you were already using SC Tools with OpenDyslexic, you keep it. Close and reopen SC Tools to see the change.
- **No more cut-off text.** The tabs, buttons, header and footer now size themselves to the font, so "Blueprints", "Settings", the SC Tools title and the "Star Citizen: not running" line show in full.
- **More blueprint names from the log match.** When a name still does not match a recipe, SC Tools now also tries it without bracketed bits at the start or end, like "<Medium>", "{EN}", "[EN-S2]" or "(S2)". Real parts of names such as "(Modified)" or "(15 cap)" are kept, and there is no guessing: the rest of the name has to match exactly.
- **Quality target on pinned recipes.** On the Pinned tab, press **Quality** next to a pin and type the lowest quality you want for its ingredients (0 to 1000). Each ingredient then shows "aim Q700+" on the Pinned tab and on the pinned panel. When the recipe itself needs a higher minimum quality, that minimum is shown instead.
- **Removed "Scan the game logs when SC Tools opens".** It could crash SC Tools while it was starting. If you had it on, it is simply ignored now. Use **Scan game logs** on the Owned tab, or keep "Scan the game logs when Star Citizen closes" on (it now waits a few seconds after the tools stop).
- **Monitors by name.** The Monitor boxes on the Settings tab now list your screens by name, for example "1: DELL P2419H (1920x1080, primary)". If the monitor you picked is not connected any more, the overlay goes on your main monitor.
- **New refinery timer sounds.** Five short sci-fi sounds made for SC Tools: Chime, Comm beep, Klaxon, Reactor alarm and Quantum ready. Pick one under Refinery Timer, Ready sound, and press **Preview**. **Use my own .wav...** copies your file into `my-settings\my-sounds`, so it keeps working after updates.

## v1.2.3

- **Fixed the PRG icon not showing on the window, taskbar, and desktop shortcut.** The icon file is now `sc-tools-prg.ico`, and its small sizes are stored the classic Windows way, so Windows cannot keep showing the old orange SC. Restarting Windows also clears that saved picture. After updating, delete the old desktop shortcut and run **Create Desktop Shortcut** again.
- **Fixed owned blueprints from the log that did not match the recipe list.** The game sometimes writes extra bits around the name, for example "[EN-S2] Lightstrike II Cannon." or "Testudo Helmet Combustion {Medium}". SC Tools now ignores a leading [tag], a trailing {size}, and trailing periods or colons when it matches, and saves the recipe's own name (the text from the log is kept too, for checking). Names that are not in the recipe list are still kept as owned.
- **Old entries are cleaned up by themselves.** When SC Tools opens, owned blueprints saved by v1.2.2 with those extra bits are renamed to the recipe name. A copy of the old blueprints.json is kept in `my-settings` first.
- **Tick what you own yourself.** Under the scan list on the Owned tab there is a checklist of every crafting blueprint (built-in and yours). Search it, tick a blueprint and it is saved right away as owned. **Select all visible** ticks everything the search shows, and **Clear** unticks it (it asks first). A scan only adds to the owned list; it never unticks what you ticked.
- **Backups before a scan.** Before a scan changes the owned list, SC Tools copies blueprints.json to `my-settings\blueprints.before-scan-<date-time>.json` and keeps the newest 5. **Restore backup** puts one back (the current file is backed up first, so you can undo).
- **Owned recipes stand out.** In the recipe list, owned recipes are green with a green tint and an **OWNED** tag at the right.

## v1.2.2

- **SC Tools can find the blueprints you already own.** Star Citizen writes a line like "Received Blueprint: Coda Pistol" in its game log each time you get a blueprint. The new **Owned** tab on the Blueprints tab has a **Scan game logs** button that reads those lines from `Game.log` and the older logs in `logbackups`, and lists every blueprint it finds with the date you got it.
- **Everything else updates by itself.** Owned blueprints say "(owned)" in the recipe list and "You own this blueprint (found in your game log, received ...)" under the recipe. The Recipes filter has new **Owned** and **Not owned** choices. Wishlist entries you own are marked "Owned (log)" with the date. If you set one back to "Not found yet", scans leave it alone.
- **Scan when you want, or automatically.** On the Settings tab (SC Tools section) you can turn on a scan when SC Tools opens and a scan about 15 seconds after Star Citizen closes, so the session you just played gets picked up. SC Tools finds the game folder by itself (from the running game or the usual install places). If yours is somewhere else, pick the LIVE folder under "Star Citizen game folder".
- **Safe and private.** The logs are only read, never changed, and it works while the game is running. Nothing is sent anywhere. Logs that were already read are skipped next time, and the reading happens in the background so the window does not freeze. **Re-read all logs** starts over, and **Forget selected** takes a wrong one off the list.
- **Limits.** Only blueprints that are in a log file still on your PC can be found. The game keeps a limited number of old logs, so blueprints from long ago may be missing; mark those on your wishlist yourself. If several people play on one PC, put your RSI handle in "Only count logs from this account". With a language pack installed, SC Tools also reads the notification in that language.
- Blueprints from the log that are not in the recipe list are still kept as owned, and they show in grey on the Owned tab.
- The app and desktop shortcut now use the PRG logo. Re-run Create Desktop Shortcut to update an existing shortcut.

## v1.2.1

- **Wikelo trades are built in.** The Recipes tab now also lists the 69 trades Wikelo offers in game version 4.10.3 (ships, armor, weapons and Wikelo Favors). Each one shows what you hand in with the amounts, what you get, how much reputation it gives, and the standing you need first when there is one (only the Idris and the Most Special Wolf have that). It also says when a trade can only be done once or when it teaches a crafting blueprint too. They come from the Star Citizen Wiki, saved December 8, 2026, so check with Wikelo in game if a number looks off.
- **Find them your way.** A new box next to the search switches between All, Crafting and Wikelo. Search by the item you want ("meteor", "killshot"), by the ship, or by the contract name you see in the mobiGlas ("Zeus Special"). Trade names end in "(Wikelo)" so they never get mixed up with the crafting recipe for the same item.
- **Works like recipes.** Add a trade to your wishlist, pin it, and count what you have: the pinned panel shows what is still missing and says "ready to trade" when you have it all.
- **Fix a number yourself.** Edit makes your own copy of a trade (for example after a patch). What you get stays the same, and Delete mine brings the built-in one back.
- Left out on purpose: the very first Wikelo contract and the food errand (their rewards are random), and contracts that are in the game files but not live yet. Every trade needs the first contract done once.
- The line at the bottom of the Blueprints tab now names the source and game version for both the recipes and the trades.

## v1.2.0


- **New Blueprints tab with a wishlist.** Type the blueprints you are hunting for and they stay on your list, even after closing SC Tools or updating. Names are suggested as you type (from the recipe list), or type anything you like. Add an optional note, mark one as found when you get it (it moves to the bottom and shows the date), or remove it. Found ones are kept so you can see your progress. There is no automatic checking: you mark them yourself.
- **Recipes for 1,628 blueprints are built in.** Pick a blueprint to see what it needs: each material with its amount (SCU for ores and resources, a count for gems and items), the minimum quality when a part needs one, the craft time, and which contracts can give you the blueprint when that is known. They come from the Star Citizen Wiki for game version 4.10.3 (saved December 8, 2026). The game changes recipes between patches, so check in game if something looks off.
- **Add or fix recipes yourself.** On the Recipes tab, New adds your own recipe and Edit makes your own copy of a built-in one (for example after a patch). Your version replaces the built-in one with the same name; Delete mine brings the built-in one back.
- **Pin a recipe, like in survival games.** Press Pin (on the wishlist or the recipe list) and a small panel over the game lists what you still need. On the Pinned tab, count what you have with the arrows or the All button: finished ingredients get a tick and turn grey (or disappear, if you turn on "Hide finished ingredients"), and the panel says "ready to craft" when you have everything. You can pin up to 3 recipes at once.
- The pinned panel works like the other overlays: click-through, it never takes the focus from the game, and it is kept out of screen captures, so the Mining Overlay and Refinery Timer never read it. Move it, change its size, opacity and monitor on the Settings tab ("Pinned recipe overlay"). It shows up in **Preview layout** and in the overlap warnings too.
- It hides when Star Citizen closes (if "Stop my tools when Star Citizen closes" is on) and comes back when the game starts again.
- Your wishlist, pins and your own recipes are saved in `my-settings` (`blueprints.json` and `custom-recipes.json`), so updates never touch them. Back up settings includes them.

## v1.1.3

- **New "Preview layout" button on the Settings tab.** Press it and SC Tools draws a see-through preview over your screen (the monitor Star Citizen is on, or your main monitor if the game is not running). It shows a labeled sample box for the Mining Overlay and for the Refinery Timer, each in its own colour, at the exact place and size your current settings give them. You do not need to start the tools.
- **See problems before you play.** If two overlays would sit on top of each other, both boxes turn red and a warning says so, for example "Mining Overlay and Refinery Timer overlap". It also warns if a box would stick out past the edge of the screen. Your Mining Overlay scan region is shown as a dashed box so you can see where it is.
- **It updates as you change things.** Change a position, offset, monitor, text size or number of lines on the Settings tab and the preview moves right away, before you press Save.
- **Easy to close.** Press Esc, or press the same button again (it says "Close preview"). The preview never blocks your mouse, so you can keep clicking in SC Tools while it is open.
- The button is at the top of the Settings tab and also inside the Mining Overlay and Refinery Timer sections.

## v1.1.2

- **Branding is fixed to Promethean Recovery Group.** The name under the SC Tools title can no longer be changed from the app, so SC Tools always shows it is a Promethean Recovery Group tool. If an older settings file still has a subtitle in it, it is ignored.
- **New "What's new" tab.** See what each version changed for you, newest first.
- After an update, SC Tools opens the What's new tab once and shows "Updated to v1.1.2". On a first install you see the welcome card instead, as before.

## v1.1.1

- **Tools can close together with Star Citizen.** When the game closes, SC Tools waits about 15 seconds and then stops the Refinery Timer, Anti-AFK and the Mining Overlay, so nothing keeps running after you quit the game. This is on by default. It only happens if the game was running while SC Tools was open, so you can still open the timer to check your jobs with the game closed.
- **Optionally start your tools when the game starts.** Turn on "Start my auto-start tools when Star Citizen launches" and SC Tools starts your Auto-start tools about 20 seconds after the game opens. It never starts a tool twice.
- The bottom of the window now shows whether Star Citizen is running.
- Both options are on the Settings tab under "SC Tools (this window)".

## v1.1.0

- **Settings tab.** Change your settings in the app instead of editing files: where the panels sit, opacity, text size, the ready sound, the refinery hotkeys (click the box and press the keys), how long the mining readout stays, the Anti-AFK interval, and more.
- **Updates no longer touch your settings.** All your personal settings now live in the `my-settings` folder, which is never included in a new download. To update, unzip the new version over your SC Tools folder.
- **Coming from v1.0:** SC Tools copies your old settings, scan region and refinery jobs into `my-settings` by itself the first time it opens, and never deletes the old files.
- **Back up settings** button: makes a dated backup of your settings in `my-settings-backups`.

## v1.0.0

- First release: one window ("SC Tools") to start, stop and watch the Mining Overlay, Refinery Timer and Anti-AFK.
- Tools run hidden; what they say shows on the Log tab.
- A desktop shortcut with icon, and an optional minimize to tray.
