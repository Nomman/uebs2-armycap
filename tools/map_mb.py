import UnityPy
import os, struct, json

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

# 1. script path_id -> class name
env = UnityPy.load(os.path.join(DATA, "globalgamemanagers.assets"))
script_map = {}
for obj in env.objects:
    if obj.type and obj.type.name == "MonoScript":
        t = obj.read_typetree()
        script_map[obj.path_id] = t.get("m_ClassName")
del env

# 2. level0 objects
env = UnityPy.load(os.path.join(DATA, "level0"))
objs = {}
for obj in env.objects:
    objs[obj.path_id] = obj

def raw(obj):
    return obj.get_raw_data()

mb_info = {}   # path_id -> (class, gameobject path_id)
for path_id, obj in objs.items():
    if obj.type and obj.type.name == "MonoBehaviour":
        r = raw(obj)
        # layout: PPtr m_GameObject (int32 fileID, int64 pathID) | int32 m_Enabled | PPtr m_Script | string m_Name
        go_file, go_path = struct.unpack_from("<Iq", r, 0)
        sc_file, sc_path = struct.unpack_from("<Iq", r, 16)
        cls = script_map.get(sc_path, f"?{sc_path}")
        mb_info[path_id] = (cls, go_path)

from collections import Counter
print("MB classes in level0 (top 40):")
for cls, n in Counter(c for c, _ in mb_info.values()).most_common(40):
    print(f"   {cls}: {n}")

targets = {"BattleMenu": [], "ParentUnitMenu": [], "MapListing": [], "TBMMenuManager": []}
for pid, (cls, go) in mb_info.items():
    if cls in targets:
        targets[cls].append((pid, go))
print("\ntargets:", {k: v for k, v in targets.items()})

out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
os.makedirs(out_dir, exist_ok=True)
json.dump({"script_map": {str(k): v for k, v in script_map.items()},
           "mb": {str(k): v for k, v in mb_info.items()}},
          open(os.path.join(out_dir, "level0_mb.json"), "w"))
print("saved")
