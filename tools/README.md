# Development tools

Small Python scripts used to reverse-engineer the game's battle-setup UI while
developing the mod. They are **not** needed to use or build the mod — they are kept
for documentation and future development.

They read the game's asset files read-only and print or write analysis data to
`tools/out/` (git-ignored).

| Script | Purpose |
|---|---|
| `find_battlemenu.py` | Dumps the scene list and looks for the `BattleMenu` script in the level files |
| `find_scripts2.py` | Scans `resources.assets`/`sharedassets*` for MonoScript objects |
| `inspect_gga.py` | Finds the MonoScript registry in `globalgamemanagers.assets` |
| `dump_scripts.py` | Maps script path IDs to class names → `out/monoscripts.json` |
| `inspect_types.py` | Dumps object type counts and MonoBehaviour headers of a scene |
| `map_mb.py` | Maps MonoBehaviours in the menu scene to their classes → `out/level0_mb.json` |
| `dump_tree.py` | Dumps the UI RectTransform hierarchy around the army rows |

Dependencies: `pip install UnityPy`. The game path is defined at the top of each
script (`C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data` by default).
