# Discord Quest Completer

Auto-completes Discord Quests ("Play a Game" Orbs) by spoofing game executables.  
Clones its own executable into a mirrored `fake_games\` directory structure and launches it as a "ghost" window titled with the game name so Discord's passive process-detection scanner registers playtime.

## Features

- **23 real Discord Quest games** embedded (no external files needed)
- **Add custom games** with custom executable names — persisted across restarts
- **Search/filter** game list in real time
- **Delete games** from your custom list
- **Light/Dark theme** with persisted preference
- **Single .exe** — all resources embedded (icon, default game list)
- **Auto-cleanup** — entire `fake_games` folder removed on stop/exit
- **No .NET SDK required** — builds with built-in `csc.exe` (.NET Framework 4.0)

## How It Works (Kayze "Clean Launch" Method)

1. You select a game from the list
2. The app copies **itself** to `%AppData%\DiscordQuestCompleter\fake_games\<GameName>\<RealExeName>.exe`
3. Launches the copy with `--ghost "<GameName>"`
4. The copy re-enters `Main()`, detects `--ghost`, and opens a black 800×600 window titled exactly `<GameName>`
5. Discord's passive scanner sees the process name + window title match → quest progress advances
4. On Stop or Exit: the entire `fake_games` tree is deleted

## Screenshots

| Light Mode | Dark Mode |
|------------|-----------|
| ![Light](docs/light.png) | ![Dark](docs/dark.png) |

## Quick Start (Download)

Download the latest `DiscordQuestCompleter.exe` from [Releases](https://github.com/dicyp-eng/Discord-Quest-Completer/releases).

No installation — just run the `.exe`.

## Building from Source

### Prerequisites

- Windows 10/11 with .NET Framework 4.x (pre-installed)
- **No .NET SDK, no Visual Studio, no rc.exe/resgen.exe needed**

### Build

```powershell
cd DiscordQuestCompleter
# Place your icone.webp (1024x1024) in the project root
.\build.ps1
# Output: out\DiscordQuestCompleter.exe
```

The build script:
1. Compiles `makeico.cs` (WebP → ICO converter using WPF/WIC)
2. Converts `icone.webp` → `out\app.ico` (16, 32, 48, 256 px, PNG-compressed)
3. Compiles `PersistentLauncher.cs` into a single `.exe` with `/win32icon:out\app.ico`

### Build Output

```
out/
├── makeico.exe       # WebP→ICO converter (intermediate)
├── app.ico           # Generated icon (16/32/48/256)
└── DiscordQuestCompleter.exe   # Final product (~310 KB)
```

## Usage

1. Run `DiscordQuestCompleter.exe`
2. Search or browse the game list
3. See the **executable name used by the emulator** displayed below the list
4. Click **Play** (▶) to start emulation
5. Click **Stop** (■) to stop and auto-clean `fake_games`
6. Click **+** to add a custom game (name + executable, e.g. `MyGame.exe`)
7. Click **🗑** to delete a custom game
8. Click **🌙/☀** to toggle dark/light theme

## Data Location

All persistent data lives in `%AppData%\DiscordQuestCompleter\`:

```
DiscordQuestCompleter/
├── games.json     # Your custom game list (merged with 23 defaults)
├── theme.txt      # "dark" or "light"
└── fake_games/    # Created at runtime, deleted on stop/exit
    └── <GameName>/
        └── <RealExeName>.exe   # Cloned copy of this .exe
```

## Embedded Default Games (23)

| Game | Executable |
|------|------------|
| Among Us | Among Us.exe |
| Apex Legends | r5apex.exe |
| Baldur's Gate 3 | bg3.exe |
| Dead by Daylight | DeadByDaylight.exe |
| Destiny 2 | destiny2.exe |
| Dota 2 | dota2.exe |
| Elden Ring | eldenring.exe |
| Fall Guys | FallGuys_client.exe |
| Fortnite | FortniteClient-Win64-Shipping.exe |
| Genshin Impact | GenshinImpact.exe |
| Hades | Hades.exe |
| League of Legends | League of Legends.exe |
| Minecraft | Minecraft.Windows.exe |
| Phasmophobia | Phasmophobia.exe |
| Rocket League | RocketLeague.exe |
| Stardew Valley | Stardew Valley.exe |
| Terraria | Terraria.exe |
| The Finals | TheFinals.exe |
| Valheim | valheim.exe |
| Valorant | VALORANT-Win64-Shipping.exe |
| Vampire Survivors | VampireSurvivors.exe |
| Warframe | Warframe.x64.exe |
| Wizard of Legend | WizardOfLegend.exe |

*Based on the Kayze repo game list.*

## Technical Details

- **Language**: C# 5 (compatible with `csc.exe` .NET Framework 4.0)
- **UI**: WinForms (System.Windows.Forms)
- **Icon**: Embedded via `/win32icon` (classic csc supports `.ico` directly)
- **WebP Decoding**: WPF/WIC (`PresentationCore`, `WindowsBase`, `System.Xaml` from GAC)
- **JSON**: `System.Web.Script.Serialization.JavaScriptSerializer`
- **No external dependencies** — everything in the single `.exe`

## License

MIT — do whatever you want.

## Credits

Inspired by [kayzedevx0/Discord-Quest-Completer](https://github.com/kayzedevx0/Discord-Quest-Completer).