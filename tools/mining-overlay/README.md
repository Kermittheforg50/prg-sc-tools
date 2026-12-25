# SC Mining Overlay

Reads the **scan signature number** off your Star Citizen HUD and shows what it is
(for example `Quantainium x2` or `Iron x5`) in a small box on top of the game.
It never takes focus and never touches your mouse, so you don't have to alt-tab.

**STATUS: written and tested on Linux only (matching logic, config parsing, PowerShell syntax,
C# compile check). It has NOT been run on Windows yet.** Expect to tune the region and maybe the
OCR settings on the first run. See Troubleshooting.

## What it does and does not do

- Captures a small screen rectangle (read-only), runs Windows' built-in offline OCR on it, keeps the digits,
  and compares the number to the base signature table in `signatures.json`.
- Shows the answer in a click-through, always-on-top box. The box uses the window styles
  `WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_TOPMOST`,
  is only shown with `SW_SHOWNOACTIVATE`, only moved with `SWP_NOACTIVATE`, and ignores mouse clicks.
- **Never sends keyboard or mouse input.** No hooks, no injection, no reading game memory. It only looks at pixels.
- That is also why it can't pull the cursor out of the game: it never asks Windows to activate its own window.

## Requirements

- Windows 10 or 11 with built-in Windows PowerShell 5.1 (nothing to install).
- **Star Citizen must run in Borderless Windowed mode** (Settings > Graphics > Windowed > *Borderless*,
  or `Windowed` -> `Borderless`). In true fullscreen no overlay of any kind shows over the game, and screen capture can come back black.
- Windows OCR needs an OCR language. English (US) usually has it already. Check:
  Settings > Time & language > Language & region > English > Language options > make sure **Optical character recognition** is installed.
- Optional: install the OpenDyslexic font (opendyslexic.org). The overlay uses it if present, otherwise Verdana.

## Quick start

Open PowerShell in this folder (Shift+right-click in the folder > "Open PowerShell window here"):

1. **Setup (once, before you play).**
   ```
   powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1 -Setup
   ```
   (or double-click `setup-region.bat`).
   It counts down 10 seconds (`-Delay 20` for longer). Switch to Star Citizen, scan something so a signature
   number is on screen, and wait. It takes a screenshot, shows it full-screen, and you drag a box tightly
   around **where the number appears**. Press **Enter** to save (Esc cancels, drag again to redo).
   It then prints what OCR read from your box.
   Prefer no countdown? Take a screenshot with a number on it, save it, and run
   `-Setup -SetupImage C:\path\shot.png` (the screenshot must be your full screen size).
   The region is saved in `region.json`. You can also type it: `-Region 1700,520,260,60` (x,y,width,height).
2. **Check the overlay looks right (optional).**
   ```
   powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1 -Demo
   ```
   Shows sample readings for about 15 seconds. Type in another window while it runs: your typing should never be interrupted.
3. **Play.** Before launching the game (or any time while it runs):
   ```
   powershell -ExecutionPolicy Bypass -File .\sc-mining-overlay.ps1
   ```
   (or double-click `start-overlay.bat`). The overlay appears when a number is read, hides when it disappears,
   and the script **exits by itself when StarCitizen.exe closes**. To stop it manually, close its console window
   or press Ctrl+C there.

Handy checks any time: `-Test` (capture the saved region now and print what OCR sees; saves `debug\last-crop.png`
and `debug\last-processed.png`) and `-TestImage some.png` (OCR any image file, for example a cropped screenshot of the number).

## Reading the overlay

```
Quantainium x2          <- best match (green)
Aslarite x5             <- other possible matches (grey)
or 4 ROC gem deposits   <- matches from another category
6,340 RS                <- the number that was read
```
- `(big cluster)` = the count is higher than the biggest cluster seen in the sources. Still possible, just unusual. Typical matches are always listed first.
- `(?)` = a less certain table entry (see "Uncertain values" below).
- `Unknown signature` + the number = no base value divides it evenly with a sensible count. Either it's something not in the table, or OCR misread a digit. Check the number against the HUD.
- ROC (4,000) and hand-mining (3,000) signatures only tell you how many deposits, **not which gem**. Salvage panels are 2,000 each. Because those divide so many numbers, a number like 12,000 will list "3 ROC deposits / 4 hand deposits / 6 panels". Turn off categories you don't use in `config.json` (`enabledCategories`).

## Signature table (patch 4.10.3)

Signature = **base value x number of rocks in the cluster**. Source and notes are in `signatures.json`.
All ship-ore values below agree across at least three community sites (Jokers Gambit, StarVein, Dystopian Dynasty; SCMINER and VerseBase agree on every value I could see), all derived from the game files via the Star Citizen Wiki datamine.
Biggest cluster = the largest cluster seen in the sources (bigger counts are still matched but flagged).

| Ore (ship mining) | Base RS | Biggest cluster | | Ore | Base RS | Biggest cluster |
|---|---|---|---|---|---|---|
| Quantainium | 3,170 | 2 | | Aslarite | 3,840 | 5 |
| Stileron | 3,185 | 2 | | Titanium | 3,855 | 5 |
| Savrilium | 3,200 | 2 | | Tungsten | 3,870 | 5 |
| Ouratite | 3,370 | 3 | | Agricium | 3,885 | 5 |
| Riccite | 3,385 | 3 | | Torite | 3,900 | 5 |
| Lindinium | 3,400 | 3 | | Hephaestanite | 4,180 | 6 |
| Beryl | 3,540 | 4 | | Tin | 4,195 | 6 |
| Taranite | 3,555 | 4 | | Quartz | 4,210 | 6 |
| Borase | 3,570 | 4 | | Corundum | 4,225 | 6 (*) |
| Gold | 3,585 | 4 | | Copper | 4,240 | 6 |
| Bexalite | 3,600 | 4 (*) | | Silicon | 4,255 | 6 |
| Laranite | 3,825 | 5 | | Iron | 4,270 | 6 |
| | | | | Aluminum | 4,285 | 6 |
| | | | | Ice | 4,300 | 6 |

| Other | Base RS | Notes |
|---|---|---|
| Salvage hull panels / scrap | 2,000 each | Up to ~15 together. Plants/pods/remains also read 2,000. |
| ROC gem deposits | 4,000 each | Count only, not gem type. |
| Hand-mining (FPS) deposits | 3,000 each | Count only, not gem type. Same value as an Origin 890 Jump wreck. |
| Wrecks (single ship) | 1,700 Avenger Titan, 1,850 Ares Inferno, 2,000 Redeemer, 2,400 C2, 3,000 890 Jump | Single source, marked `(?)`. |

### Uncertain values (marked in `signatures.json`)

- (*) Bexalite biggest cluster: two sites say 4, StarVein's chart draws up to 6. Corundum: two sites say 6, StarVein says 4. Base values agree; only the "biggest cluster" flag differs. Counts above the typical max are still matched.
- Hand-mining and ROC gem lists differ between sites (Jokers/Dystopian list 4 hand gems and 3 ROC gems; VerseBase/StarVein also list Jaclium, Sadaryx, Saldynium and Carinite). All agree on 3,000 and 4,000, so this does not change matching.
- Wreck signatures come from one site only (Jokers Gambit, game files 4.10.3). Older guides (3.18/3.24 era) said asteroids read 1,700 each; I did not use asteroid-type values (C 1,700, E 1,900, M 1,850, P 1,750, Q 1,870, S 1,720 from a page last updated for 3.24) because they are stale for 4.x ship mining and would only add false matches.
- CIG changes these now and then. If a number you scan reads "Unknown", edit `signatures.json` (it's plain JSON: name, base, typicalMax) and rerun.

Sources: scminer.rocks/data/mineral-directory, starvein.app/en/signatures, jokersgambit.org/mining (+ ?tab=salvage),
dystopiandynasty.org/signatur, verse-base.com/topics/mining.html, api.star-citizen.wiki, neckarushangar.de, r/starcitizen,
and the RSI Community Hub "SC 4.7 Mineable Resource Signal spreadsheet". Retrieved 2026-12-08. Full URLs are in `signatures.json`.

## Settings (`config.json`, edit with Notepad, restart the script after)

| Setting | Meaning |
|---|---|
| `anchor`, `offsetX`, `offsetY` | Where the box sits: `top-left`, `top-center`, `top-right`, `bottom-left`, `bottom-center`, `bottom-right`, `center`, plus pixel offsets from that edge. Keep it away from the scan-number region. |
| `monitor` | Screen number (0 = primary) used for placement and setup. |
| `fontFamily`, `fontFallbacks`, `fontSize` | Font and size in pixels. Default OpenDyslexic, then Verdana, Segoe UI, Arial. |
| `textColor`, `highlightColor`, `altColor`, `unknownColor`, `backgroundColor`, `borderColor`, `opacity` | Colors as `#RRGGBB`; opacity 0 to 1. |
| `noNumberBehavior` | `hide` (default) or `dim` (stay visible at `dimOpacity`) when no number is on screen. |
| `pollMs` | How often to check (default 250 ms). The overlay only updates when the value changes. |
| `stableReads` | The same number must be read this many times in a row before it shows (default 2; stops flicker from OCR misreads). |
| `clearAfterMisses` | Polls without a number before hiding/dimming (default 6, so about 1.5 s at 250 ms). |
| `maxResultLines` | Most matches listed (default 4). |
| `enabledCategories` | Turn off `salvage`, `roc`, `fps`, or `wreck` matches you don't want. |
| `ocr.threshold` | 0 = automatic. Or 1-254 to force one (try this if OCR misses digits). |
| `ocr.brightText` | `true` if HUD digits are lighter than what's behind them (usual). |
| `ocr.scale`, `ocr.minContrast`, `ocr.minDigits/maxDigits`, `ocr.language` | Upscaling factor, "region is empty" cutoff, accepted digit counts, force an OCR language like `en-US`. |
| `exitWhenGameCloses`, `gameProcessName` | Auto-exit when the game process ends. |

## Troubleshooting

- **"running scripts is disabled"**: use the full command with `-ExecutionPolicy Bypass`, or the `.bat` files.
- **Overlay never appears**: the game must be Borderless Windowed. Run `-Demo` to prove the box shows; run `-Test` to see what OCR reads. If the region is wrong, redo `-Setup`.
- **"Windows OCR has no language available"**: add English (US) with the OCR feature (see Requirements). If you must, `ocr.language` can name another installed language.
- **OCR reads nothing or wrong digits**: run `-Test` and open `debug\last-crop.png` (what was captured) and `debug\last-processed.png` (what OCR saw: it should be clean black digits on white). Fixes, in order: redo the box tighter around only the digits; try `ocr.threshold` (e.g. 120 to 200); try `ocr.scale` 2 or 4; flip `ocr.brightText`. Turn on `saveDebugImages` to keep refreshing those files while it runs.
- **Captured image is black**: the game is in exclusive fullscreen. Switch to Borderless Windowed.
- **Wrong place on a scaled display**: the script declares itself DPI-aware so coordinates are real pixels. If it still misses, redo `-Setup` instead of typing numbers.
- **Overlay in the wrong spot or covers the number**: change `anchor`/`offsetX`/`offsetY`. The overlay is also excluded from screen capture where Windows supports it (Windows 10 2004+), so it can't confuse its own OCR.
- **Number flickers or flips between two answers**: raise `stableReads` to 3.
- The overlay is click-through, so you can't click it away. Close the console window, or let it exit when the game closes.

## Known limitations

- Untested on Windows. The most fragile part is OCR from PowerShell 5.1 (WinRT through reflection). If it won't run at all on your machine, tell me the exact error and I'll swap in a Python fallback.
- OCR can misread a digit. The two-reads rule and the "Unknown" display reduce wrong answers but cannot eliminate them. Always sanity-check unusual results.
- ROC/hand-mining numbers can't tell you which gem. Several categories share multiples (2,000 / 3,000 / 4,000).
- It reads one region only. If the HUD number moves (different ship, HUD scale, resolution, UI mode), redo `-Setup`.
- Uses the primary monitor by default; multi-monitor setups need `monitor` set.
- Star Citizen's rules and anti-cheat: this tool only captures pixels and draws its own separate window. It does not interact with the game, but use it at your own risk; I can't promise how any game's terms treat third-party overlays.

## Files

- `sc-mining-overlay.ps1` main script (setup, test, demo, run)
- `ScOverlayNative.cs` overlay window, region picker, image preprocessing (compiled on the fly by the script)
- `signature-match.ps1` OCR-text parsing and matching logic
- `signatures.json` base values, biggest clusters, confidence, sources
- `config.json` your settings; `region.json` is written by setup
- `tests/test-matching.ps1` offline tests (`pwsh -File tests/test-matching.ps1`)
- `start-overlay.bat`, `setup-region.bat` double-click launchers

## Used inside SC Tools (v1.1)

Defaults ship as `config.default.json` (do not edit it; updates replace it). Run on its own, the tool reads `config.json` in this folder if you made one, merged over the defaults, so only the keys you change need to be in it. SC Tools starts it with `-DataDir <SC Tools>\my-settings`, and then your settings are `mining-overlay.config.json` and the scan region `region.json` in that folder. `-ConfigPath` still picks a settings file directly.

## v1.3.0: fast reader, scan label and alerts

- **Reader.** `reader`: `fast` (default) uses ScDigitReader.cs, which matches the digit shapes in digit-samples.txt (ported from Smart Citizen, Apache-2.0). `classic` is the old Windows OCR reader.
- **Scan area.** `scanArea`: `auto` reads the standard area (fractions 0.38, 0.28, 0.24, 0.17 of the game's monitor; `scanFraction`), `box` uses your region.json. calibrate-reader.bat checks screenshots and can cut new glyphs (`-Cut`).
- **Unit guard.** A glyph right after the last digit on the same line (the "u" of "uSCU") means the number is a unit amount, not a rock, so it is not read. Tests: tests\test-reader.ps1.
- **Cluster sizes.** `clusterCap` per ship ore in signatures.json (our own table); counts above it show as "Unknown signature".
- **Label.** `labelStyle` (stacked or panel), `labelPosition` (readout or fixed), `labelSize`, `labelGap`, box and outline colours. `stableReads` 2 to show, `clearAfterMisses` to hide.
- **Alerts.** Tags are read from mining-tags.json in the data folder; `alerts` holds glow, flash, color, textColor, bigger, biggerScale, sound, soundFile, volume and cooldownSeconds. Both are re-read every second while the overlay runs.
- `-Demo` shows sample labels; `-TestImage <png>` reads one screenshot.
