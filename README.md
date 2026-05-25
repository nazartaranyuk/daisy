# Daisy — DayZ Custom Launcher

A fast, clean alternative launcher for **DayZ** on Windows. Browse servers, stage your
mods, and jump straight into a game — without the official launcher — while keeping
**BattlEye** working correctly.

![Daisy — Servers screen](docs/screenshot-servers.png)

---

## Why Daisy?

The official DayZ launcher is slow to open and clunky for jumping between modded servers.
Daisy gives you a snappy, modern launcher that:

- Connects you directly to a server with the exact mods it needs.
- Launches the game **through BattlEye the correct way**, so you don't get kicked with
  *"Game restart required (BattlEye)"*.
- Remembers your last server for one‑click reconnects.

> **Unofficial project.** Not affiliated with or endorsed by Bohemia Interactive, DayZ,
> Steam/Valve, BattlEye, or the DZSA Launcher.

---

## Features

- **Quick launch** — start DayZ with your selected mods and connect to a server in one
  click, skipping the official launcher UI (`-nolauncher`).
- **Reliable BattlEye** — the game is started via `DayZ_BE.exe` (the BattlEye launcher),
  exactly like the official launcher does, so anti‑cheat initialises properly.
- **Server browser** — a large, searchable public server list powered by the
  [DZSA Launcher](https://dayzsalauncher.com/) API, with an automatic fallback to the
  Steam master server when DZSA is unavailable.
- **Filters & search** — quick filters (1PP / 3PP / PvP / PvE, show/hide empty) and free
  text search by name, IP, map or version.
- **Favourites** — star servers you like; they're saved between sessions.
- **Mod staging** — pick which installed Steam Workshop mods to load; your selection is
  remembered for the next launch.
- **One‑click reconnect** — the Play screen surfaces your last‑played server.
- **Repair BattlEye** — verifies game files via Steam and reinstalls the BattlEye service
  if you ever get kicked.
- **Auto‑detect** — finds your DayZ and Steam install paths automatically.
- **Clean dark UI** — a custom frosted‑glass theme with an amber accent.

---

## Requirements

- **Windows 10** (build 19041 / version 2004 or newer) or **Windows 11**, 64‑bit.
- **DayZ** installed through **Steam**.
- **Steam** installed (it should be running, or Daisy will start it for you).
- For the published build, the following free Microsoft runtimes:
  - [.NET 8 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/8.0)
  - [Windows App SDK 1.8 Runtime (x64)](https://learn.microsoft.com/windows/apps/windows-app-sdk/downloads)

---

## Installation

### Option A — Download a release

1. Go to the **[Releases](../../releases)** page and download the latest build.
2. Unzip it anywhere (for example `C:\Games\Daisy`).
3. Make sure the two runtimes listed under **Requirements** are installed.
4. Run **`Daisy.exe`**.

### Option B — Build from source

You'll need the **.NET 8 SDK** with the Windows workload. From the repository root:

```powershell
# Run it directly
dotnet run --project Daisy.csproj

# …or produce a portable build in .\publish-latest
dotnet publish Daisy.csproj -c Release -r win-x64 --self-contained false -o publish-latest
```

Then launch `Daisy.exe` from the output folder.

---

## First‑time setup

1. Open the **Settings** tab.
2. Click **Detect** to auto‑fill your DayZ folder and Steam path. If detection misses,
   set them manually:
   - **Game folder** — e.g. `…\steamapps\common\DayZ`
   - **Steam** — e.g. `C:\Program Files (x86)\Steam\steam.exe`
3. Enter your in‑game **nickname**.
4. Leave **Use BattlEye** enabled (required for almost all public servers).
5. Optionally add **extra launch parameters** (e.g. `-nosplash -skipIntro`).

Click **Save** and you're ready to play.

---

## Using the launcher

### Play
Your home screen. If you've connected to a server before, it shows up here with a
**Play** button to reconnect instantly. You can also **Launch on main menu** (start the
game with your mods but no server) or jump to the server browser.

### Servers
Browse thousands of public servers.
- Use the **Quick filters** and the **search** box to narrow the list.
- Click the **star** to favourite a server.
- Click a server to launch and connect (you'll be prompted for a password if it's
  protected).
- **Refresh Index** re‑downloads the latest server list.

### Mods
![Daisy — Mods screen](docs/screenshot-mods.png)

Stage the exact mod loadout for your next launch. Daisy discovers mods from your
Steam Workshop content and the game's `!Workshop` folder.
- Toggle individual mods, or use **Select All** / **Clear**.
- **Refresh** rescans for newly installed mods.
- Your selection is saved and reapplied automatically.

### Settings
Manage your nickname, paths, extra parameters, and launch options. From here you can also
**Repair BattlEye**, open the official launcher, open the Steam Workshop, or open your
game folder.

---

## Troubleshooting

### Kicked with *"Game requires restart / Game restart required (BattlEye)"*
This means BattlEye didn't initialise correctly. Daisy already launches through
`DayZ_BE.exe` to avoid this, but if it still happens the BattlEye **service** on your PC
is likely out of date or blocked:

1. In Settings, click **Repair BattlEye** (verifies files and reinstalls the BE service).
2. Add your DayZ folder — especially the `BattlEye` subfolder — to your **antivirus /
   Windows Defender exclusions** (Defender often blocks the BE service update).
3. Verify the game files in Steam, then launch once and let BattlEye finish updating.
4. If it persists, restart your PC and run the game once.

### "Set a valid DayZ folder" / game won't start
Open **Settings → Detect**, or point the **Game folder** at the directory that contains
`DayZ_x64.exe`.

### The game can't find Steam
Steam must be running. Daisy will try to start it for you, but on a cold start it can take
a few seconds — if the first launch fails, simply try again with Steam already open.

### A server rejects your mods
Make sure the mods staged on the **Mods** tab match what the server requires, then
reconnect.

---

## Where your data is stored

Daisy keeps everything under:

```
%LocalAppData%\Daisy\
├── settings.json        # nickname, paths, ports, extra args, selected mods, favourites
└── servers-cache.json   # the last downloaded server list
```

To reset the launcher to defaults, close it and delete that folder.

---

## Privacy

Daisy has no telemetry or accounts. It only talks to the network to:

- fetch the public server list from the DZSA Launcher API, and
- query the Steam master server / individual servers for live details (as a fallback).

Your settings never leave your machine.

---

## Credits

- Server data: [DZSA Launcher](https://dayzsalauncher.com/) API and the Steam master
  server.
- Fonts: **Roboto Condensed** and **Bitcount Single** (Google Fonts, SIL Open Font
  License).
- Built with **WinUI 3** and the **Windows App SDK**.

---

## License

No license has been chosen yet. Until a `LICENSE` file is added, all rights are reserved
by the author. If you intend to use, modify, or redistribute Daisy, please open an issue
to ask.
