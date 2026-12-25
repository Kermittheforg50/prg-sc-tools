# SC Refinery Timer

A little panel at the top of your screen that counts down your Star Citizen refinery jobs.
At the refinery terminal you press **Ctrl+Shift+R**. It reads the time and the station name off the
screen, and the panel shows something like `MIC-L1 · 19h 11m left`. When a job is done, the line turns
green (`MIC-L1 · ready`) and Windows plays a chime.

The panel never takes your mouse or your keyboard, so you never have to alt-tab. It only *looks* at the
screen when you press a hotkey. It never presses keys, never moves the mouse, and never touches the game files.

**Status:** written and tested on Linux (the reading/timer logic, script syntax, C# check). It has
**not been run on Windows yet**, so the first time might need a small fix. See "If something goes wrong".

---

## What you need (one time)

1. Windows 10 or 11. Nothing to install: it uses the PowerShell that comes with Windows.
2. **Star Citizen in Borderless Windowed mode** (Settings > Graphics > Window Mode > Borderless). That's the same as the mining overlay.
3. Windows' text reader (OCR) for English. It's almost always already there. To check:
   Settings > Time & language > Language & region > English > Language options > **Optical character recognition** should say installed.
4. Optional: the OpenDyslexic font (opendyslexic.org). The panel uses it if it's installed, otherwise Verdana.

## Install

1. Unzip `sc-refinery-timer.zip` anywhere, for example next to the mining overlay folder.
2. That's it. Do the same on each PC. Every PC keeps its own job list (`refinery-jobs.json` in this folder).

## Start it

Double-click **`start-timer.bat`**. A black window opens and lists your hotkeys. Leave that window open
(you can minimize it). Closing it stops the timer. Your jobs are saved, so nothing is lost.

You can start it before or after the game. It runs fine alongside the mining overlay: the mining panel
is top-right and this one is top-center.

Want to see what the panel looks like first? Double-click **`demo-panel.bat`**. It shows fake jobs for 15 seconds.

## The hotkeys

| Keys | What it does |
|---|---|
| **Ctrl+Shift+R** | **Save a job.** Press it at the refinery terminal while the time is on screen. That's the setup screen after you pick your materials (PROCESSING TIME) or the running job (TIME REMAINING). |
| **Ctrl+Shift+C** | **Clear finished jobs at this station.** Press it at the terminal when you pick up. Only *finished* jobs at the station you're at get cleared. Jobs still processing stay. |
| **Ctrl+Shift+X** | **Clear finished jobs at every station.** Jobs still processing stay. |
| **Ctrl+Shift+U** | **Undo.** Puts back whatever the last clear or remove took away. |
| **Ctrl+Shift+E** | **Job list.** Opens a window with every job, where you can remove one or fix a station name or time. |

Nothing ever clears itself. A finished job stays green until you clear it.

**Important: press Ctrl+Shift+R right after you submit.** The countdown starts from the moment you
press the hotkey. If the screen sat there for 5 minutes first, the timer will be 5 minutes late.

Pressing it on the setup screen *and* again on the running screen is fine. If it's the same station and
nearly the same finish time (within 2 minutes), it updates the same job instead of making a second one.

**Heads-up:** the hotkeys only work while Star Citizen (or the timer's black window) is the active
window. In your browser or anywhere else, Ctrl+Shift+R and the rest do their normal thing and the timer
ignores them. If one of these clashes with a game keybind, change it (see "Change the hotkeys").

## When it can't read the screen (the backups)

- **Saving:** if Ctrl+Shift+R can't find the time, a small window opens instead. Type the hours and minutes
  and click **Add job**. If it could read the station, it's already filled in. When that window closes, the game gets focus back.
- **Clearing:** if Ctrl+Shift+C can't read the station name, it **won't guess**. A window opens with only
  your finished jobs, grouped by station. Click **Clear finished here** next to the station you're at.
- If it reads the time but not the station, it saves the job as `UNKNOWN STATION`. Fix the name in the job list (Ctrl+Shift+E).

## The job list (Ctrl+Shift+E)

- **Remove** deletes a job, finished or not (for example one you cancelled, or one it read wrong).
- Type over a **station name** to fix it.
- Change the **h / m boxes** to set how much time is left from now.
- Click **Save and close** to keep your changes, or **Cancel** to throw them away.
- **Undo last clear** and **Clear ALL finished** are there too.

This window takes your mouse while it's open, because you have to click in it. Close it and you're back in the game.

## The panel

- It shows up to 4 jobs, soonest first. If you have more, it adds a line like `+2 more`, and the rest are in the job list.
- It hides itself when you have no jobs.
- For a few seconds after each hotkey, a small yellow line at the bottom says what happened, like `saved MIC-L1 (19h 12m)` or `cleared 2 at MIC-L1`.
- The times use your PC's clock, saved in universal time. They stay right after a restart, a game crash, or a daylight-saving change.

### Move the panel

Open **`config.json`** with Notepad and change:

- `"anchor"`: which spot it sticks to: `top-left`, `top-center`, `top-right`, `bottom-left`, `bottom-center`, `bottom-right`, or `center`.
- `"offsetX"` / `"offsetY"`: how many pixels to push it away from that spot. For example `"offsetY": 80` moves it 80 pixels down from the top.
- `"monitor"`: `"game"` puts it on whichever monitor Star Citizen is on. That's the default and the right setting for two monitors.
- `"opacity"`: how see-through the panel is, from `0.1` (barely there) to `1.0` (solid).
- `"showWhen"`: `"always"` shows the panel whenever you have jobs. `"soon"` keeps it hidden until a job is
  within `"soonMinutes"` of finishing (or finished). After a hotkey it still pops up for a few seconds so you
  can see it worked. Ctrl+Shift+E always shows every job.
- `"fontSize"` and the colors are there too.

Save the file, close the timer window, and start it again.

### Change the sound

In `config.json`, `"sound"`:

- `""` (empty) = the normal Windows notification chime.
- A full path to any **.wav** file. In this file every backslash has to be typed twice, for example `"C:\\Users\\YourName\\Music\\ready.wav"`.
- Or just the file name, if you copy the .wav into this folder, for example `"ready.wav"`.
- `"none"` = no sound.

It has to be a **.wav** file (not .mp3). The sound plays once per finished job.

### Change the hotkeys

In `config.json`, under `"hotkeys"`, change any of them, for example `"capture": "Ctrl+Alt+R"`.
You can use Ctrl, Shift, Alt, and Win, plus a letter, a number, F1 to F24, or Num0 to Num9. Restart the timer after.

## If something goes wrong

The black window explains everything that happens, in plain words. Yellow means a warning, red means an error.

- **It always opens the manual box, or reads the wrong time:** drag one of your refinery screenshots onto
  **`test-screenshot.bat`**. It shows everything the reader saw and what it picked. Send that text (or a
  photo of it) to whoever is helping you tune it. Setting `"saveDebugImages": true` in config.json also saves
  what it saw in a `debug` folder every time you press a hotkey.
- **"Star Citizen window not found":** the game isn't running, or it isn't called `StarCitizen`. Ctrl+Shift+R then opens the manual box so you can still add a job.
- **The panel doesn't show over the game:** the game must be in Borderless Windowed, not Fullscreen.
- **"Windows OCR has no language":** install the English OCR (see "What you need"). Manual entry still works without it.
- **A hotkey does nothing:** check the black window. "Hotkey ignored" means Star Citizen wasn't the active window; click into the game and try again.

## Files

- `start-timer.bat`: start the timer (double-click this).
- `demo-panel.bat`: preview the panel with fake jobs.
- `test-screenshot.bat`: drag a screenshot onto it to see what the reader finds.
- `config.json`: your settings.
- `refinery-jobs.json`: your saved jobs (created automatically).
- `sc-refinery-timer.ps1`, `timer-logic.ps1`, `ScRefineryNative.cs`: the program itself.
- `tests\`: checks that run on any computer (`pwsh -File tests/test-logic.ps1`).

## Used inside SC Tools (v1.1)

Defaults ship as `config.default.json` (do not edit it; updates replace it). Run on its own, the tool reads `config.json` in this folder if you made one, merged over the defaults, so only the keys you change need to be in it. SC Tools starts it with `-DataDir <SC Tools>\my-settings`, and then your settings are `refinery-timer.config.json` and your jobs `refinery-jobs.json` in that folder. `-ConfigPath` still picks a settings file directly.
