import UnityPy
import sys, glob, os

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

# 1. Get scene list from globalgamemanagers (BuildSettings)
env = UnityPy.load(os.path.join(DATA, "globalgamemanagers"))
for obj in env.objects:
    if obj.type.name == "BuildSettings":
        tree = obj.read_typetree()
        scenes = tree.get("m_Scenes", [])
        print("Scenes in build settings:")
        for i, s in enumerate(scenes):
            print(f"  {i}: {s}")
        levels = tree.get("m_Scenes", [])
        break

# 2. Scan level files for MonoScript named BattleMenu
for path in sorted(glob.glob(os.path.join(DATA, "level*"))):
    if path.endswith(".resS"):
        continue
    try:
        env = UnityPy.load(path)
    except Exception as e:
        print(f"{os.path.basename(path)}: LOAD ERROR {e}")
        continue
    hits = []
    counts = {}
    for obj in env.objects:
        t = obj.type.name
        counts[t] = counts.get(t, 0) + 1
        if t == "MonoScript":
            try:
                tree = obj.read_typetree()
                name = tree.get("m_ClassName", "")
                if name in ("BattleMenu", "ParentUnitMenu"):
                    hits.append((obj.path_id, name))
            except Exception:
                pass
    print(f"{os.path.basename(path)}: scripts={hits} totalObjects={sum(counts.values())}")
