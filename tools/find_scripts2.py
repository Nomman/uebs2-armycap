import UnityPy
import glob, os

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

targets = ["resources.assets"] + sorted(glob.glob(os.path.join(DATA, "sharedassets*.assets")))
for path in targets:
    base = os.path.basename(path)
    try:
        env = UnityPy.load(path)
    except Exception as e:
        print(f"{base}: LOAD ERROR {e}")
        continue
    n_scripts = 0
    hits = []
    for obj in env.objects:
        if obj.type.name == "MonoScript":
            n_scripts += 1
            try:
                tree = obj.read_typetree()
                name = tree.get("m_ClassName", "")
                if name in ("BattleMenu", "ParentUnitMenu", "MapListing"):
                    hits.append((obj.path_id, tree.get("m_Namespace",""), name))
            except Exception:
                pass
    print(f"{base}: MonoScripts={n_scripts} hits={hits}")
