# Beautiful Bracelet Revert

[简体中文](README.zh-CN.md) | English

A standalone mod for **Slay the Spire 2** that reverts the v0.111.0 nerf to the Ancient relic **Beautiful Bracelet** (华美手镯).

| Version | Effect on pickup |
| --- | --- |
| Vanilla (v0.111.0+) | Enchants **4 random cards** in your deck with **Swift 2** |
| With this mod | **Choose 4 cards** in your deck and enchant them with **Swift 2** |

The original 4-card / Swift 2 values are read from the relic's variables, so other mods that change those numbers remain compatible. The relic description and the Ancient (Nonupeipe) event description are also restored in all **17 game languages**.

No framework dependency — only `sts2.dll`, `0Harmony.dll`, and `GodotSharp.dll` shipped with the game.

## Installation

1. Build (or download a release) to obtain these three files:
   - `BeautifulBraceletRevert.dll`
   - `BeautifulBraceletRevert.pck`
   - `BeautifulBraceletRevert.json`
2. Place them in `<Slay the Spire 2>/mods/BeautifulBraceletRevert/`.
3. Enable **Beautiful Bracelet Revert** in the in-game Mod menu and restart if prompted.

`python build.py` compiles, packs the localization PCK, and installs directly into the game's mods folder. Use `python build.py --no-install` to build only.

## Building from source

Requirements:
- **Slay the Spire 2** (verified against **v0.115.0**), with `data_sts2_windows_x86_64/sts2.dll`, `0Harmony.dll`, and `GodotSharp.dll`
- **.NET 10** runtime (`dotnet` on PATH, or `C:\Program Files\dotnet\dotnet.exe`)
- Python 3.10+

```bash
python build.py --no-install   # compile DLL + generate PCK into the project folder
python build.py                # ...and install into the game's mods folder
```

The script automatically downloads the Roslyn compiler and .NET 10 reference assemblies from NuGet into `.build_tools/` on first run (ignored by git). Override the game directory with the `STS2_GAME_DIR` environment variable if your Steam library is elsewhere:

```bash
STS2_GAME_DIR="/path/to/Slay the Spire 2" python build.py
```

For a regular Visual Studio / MSBuild build, `BeautifulBraceletRevert.csproj` is also provided; pass `-p:GameDir=<path-to-data_sts2...>` if needed.

## How it works

- **Harmony Prefix** on `MegaCrit.Sts2.Core.Models.Relics.BeautifulBracelet.AfterObtained()` replaces the vanilla `TakeRandom` logic with `CardSelectCmd.FromDeckForEnchantment`, opening the game's native enchantment selection UI (including enchantment preview and multiplayer sync).
- Each selected card is enchanted via `CardCmd.Enchant<Swift>` and plays `NCardEnchantVfx`.
- Card count and Swift amount are read from the relic's `DynamicVars` with safe fallbacks (`4` / `2`).
- **Localization**: `descriptions.json` is the single source of truth. It is embedded in the DLL and packed as `BeautifulBraceletRevert/localization/<lang>/relics.json` inside the PCK. A `LocManager.SetLanguageInternal` Postfix self-heals the strings in case the PCK is not loaded or another mod overwrites them.
- Logs are prefixed with `[BeautifulBraceletRevert]` for troubleshooting.

## Files

| File | Purpose |
| --- | --- |
| `Plugin.cs` | Mod entry point, Harmony patches, card selection & enchantment logic, localization self-heal |
| `Descriptions.cs` | Embedded localization loader with eng/zhs fallback |
| `descriptions.json` | Reverted relic & event descriptions for 17 languages |
| `BeautifulBraceletRevert.json` | Game mod manifest |
| `build.py` | Compile DLL, generate PCK, optionally install |
| `BeautifulBraceletRevert.csproj` | MSBuild project file |

## Notes

Unofficial fan mod; not affiliated with MegaCrit Games. Build against the game version you play — the harmony patch targets the vanilla `BeautifulBracelet.AfterObtained` method by name and will log an error if the game's internal API changes.
