# UEBS2 Army Cap

Raise the army cap in **Ultimate Epic Battle Simulator 2** from 18 to **36** (or any
number you like) — and get the battle-setup UI updates needed to actually use them:
a scrollable army list, taller and faster unit dropdowns, alphabetically sorted unit
lists, and locale-proof decimal input.

Everything is patched at runtime through [BepInEx](https://github.com/BepInEx/BepInEx) —
**no game files are modified**, and uninstalling is a matter of deleting a few files.

> Unofficial fan mod. Not affiliated with or endorsed by Brilliant Game Studios.

## Features

| Area | Vanilla | With this mod |
|---|---|---|
| Armies per battle | 18 (hard-coded) | **36** by default, any value ≥ 18 via config |
| Army list in battle setup | 18 rows exactly fill the screen | Rows live in a **scrollable list** (mouse wheel / drag / scrollbar) |
| Mouse wheel | Always zooms the map preview | Scrolls the army list when the pointer is over it |
| Unit dropdowns | Opened list shows ~5–7 entries | **~20 entries** (400 px tall, configurable) |
| Dropdown list scrolling | 1 px per wheel notch | **40 px per notch** (configurable) |
| Dropdown ordering | Prefab order | **Alphabetical** (selections are preserved) |
| Decimal values (shape, speeds) | Broken on comma-decimal locales (Swedish, German, …): `1.5` silently became `15` | Always `1.5`, accepts `1,5` too — survives save/load |
| Saved battles | Up to 18 armies | Any number of armies |

## Requirements

- **UEBS2** (Steam, Windows, 64-bit) — tested on the v1.5 build
- **BepInEx 5.4.22** — the *x64 Unity Mono* build: [`BepInEx_x64_5.4.22.0.zip`](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.22)

## Installation

1. **Find your game folder.** In Steam: right-click *UEBS2* → *Manage* →
   *Browse local files*. The folder contains `UEBS2.exe`.
2. **Install BepInEx.** Download `BepInEx_x64_5.4.22.0.zip` from the
   [BepInEx 5.4.22 release page](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.22)
   and extract it **directly into that folder**, so that `winhttp.dll` and
   `doorstop_config.ini` end up next to `UEBS2.exe`.
3. **Install the mod.** Download `UEBS2ArmyCap.dll` from this repository's
   [Releases](../../releases) page and copy it into `BepInEx\plugins\`
   (create the `plugins` folder if it doesn't exist).
4. **Start the game.** The first launch takes a few extra seconds while BepInEx
   initialises. The mod is active when the battle setup shows more than one army row
   and a scrollbar next to the army list.

If something seems wrong, check `BepInEx\LogOutput.log` in the game folder — the mod
logs what it patched (see [Troubleshooting](#troubleshooting)).

## Configuration

The config file `BepInEx\config\uebs2.armycap.cfg` is created on first launch:

| Key | Default | Meaning |
|---|---|---|
| `MaxArmies` | `36` | Maximum armies per battle. Minimum 18. Restart after changing. |
| `DropdownPopupHeight` | `400` | Height of the opened dropdown lists in px (vanilla: 150). `0` = vanilla. |
| `DropdownScrollSensitivity` | `40` | Wheel speed inside dropdown lists, px per notch (vanilla: 1). `0` = vanilla. |
| `AlphabeticalUnitLists` | `true` | Sort the Category and Unit dropdown entries A–Z. |
| `ScrollSensitivity` | `50` | Mouse-wheel speed over the army list. |

## Notes

- **Map markers stack downward** like in vanilla when adding many armies — zoom the
  map preview out to reach them all, then drag them into position.
- **Saved battles** round-trip any number of armies. If you lower `MaxArmies` below
  the army count of a saved battle, that battle loads partially (a warning is logged
  instead of the game crashing).
- Values that were already corrupted by the old locale bug (stored as `15` instead of
  `1.5`) need to be re-entered once.

## Uninstall

Delete these from the game folder:

- `BepInEx\plugins\UEBS2ArmyCap.dll`

That restores the 18-army cap but keeps BepInEx. To remove everything, also delete
`BepInEx\`, `winhttp.dll` and `doorstop_config.ini`.

## Building from source

Requirements: the [.NET SDK](https://dotnet.microsoft.com/download) and a copy of
UEBS2 with BepInEx installed (assemblies are referenced from the game folder).

```powershell
dotnet build plugin\UEBS2ArmyCap\UEBS2ArmyCap.csproj -c Release
```

If the game is not in the default Steam location:

```powershell
dotnet build plugin\UEBS2ArmyCap\UEBS2ArmyCap.csproj -c Release -p:GameRoot="D:\Steam\steamapps\common\UEBS2"
```

The plugin is built as `plugin\UEBS2ArmyCap\bin\Release\UEBS2ArmyCap.dll` — copy it
into `BepInEx\plugins\`.

## How it works

The game's `Assembly-CSharp.dll` is patched at runtime with Harmony
(transpilers and patches loaded by BepInEx):

- `BattleMenu.AddArmy` — the hard-coded `if (UnitUiList.Count > 17) return;` becomes
  the configured cap.
- `BattleMenu.Start` — the army rows are wrapped into a masked `ScrollRect` covering
  the original 18-row area, so extra rows scroll instead of running off-screen.
- `BattleMenu.Update` — the mouse-wheel reads are routed through a hook so the wheel
  scrolls the list instead of zooming the map when the pointer is over it.
- `BattleMenu.RefreshUiList` — unit/category lists are sorted alphabetically; each
  row's selection is restored by name so nothing changes unit silently.
- Float↔text conversions (`LoadBattle`, the custom-unit editor, `MinMaxValues`, …) are
  rewritten to use invariant formatting/parsing, fixing decimal corruption on
  comma-decimal locales.

The `tools\` folder contains the Python scripts that were used to inspect the game's
UI layout (via [UnityPy](https://github.com/K0lb3/UnityPy)) during development.

## Good to know

- **Loading times** — If you max out on 36 different kinds of units, it's not uncommon for the game to be stuck on 99% for several minutes before actually launching onto the map. Once started, I've not noticed any performance issues.

## Troubleshooting

- **Nothing happens / no mod features** — open `BepInEx\LogOutput.log` in the game
  folder. You should see lines starting with `[Info :UEBS2 Army Cap]`. If the file
  doesn't exist, BepInEx isn't installed correctly (check that `winhttp.dll` sits
  next to `UEBS2.exe`).
- **Wrong BepInEx build** — you need the **x64 Unity Mono** build (the game is a
  64-bit Mono Unity game). `BepInEx_x64_5.4.22.0.zip` is the correct asset.
- **A patch failed** — the mod isolates patch failures (one broken patch never
  disables the others) and logs errors to `LogOutput.log`. Please attach that log
  when reporting an issue.
- **Game updates** — Steam updates don't touch `BepInEx\`, so the mod survives them.
  Major game updates could of course change the code being patched; the log will say
  so if that happens.

## Credits

- [BepInEx](https://github.com/BepInEx/BepInEx) / [HarmonyX](https://github.com/BepInEx/HarmonyX) — mod loading and runtime patching
- [ILSpy](https://github.com/icsharpcode/ILSpy) — decompilation for research
- [UnityPy](https://github.com/K0lb3/UnityPy) — Unity asset inspection for research
- [Mimo 2.6 pro](https://mimo.mi.com/models/en-US/mimo-v2.6-pro) - The AI model which did all the work

## AI disclaimer

I know that not everyone likes AI, thus I want to be honest and say: Yes, I did use AI to create this mod. Mainly Xiaomi's Mimo 2.6 pro model. (Cost me a total of $3.19, wow!)

## License

[MIT](LICENSE)
