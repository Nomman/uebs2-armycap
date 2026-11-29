import UnityPy
import os, struct
from collections import Counter

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

# Check globalgamemanagers.assets for MonoScripts
env = UnityPy.load(os.path.join(DATA, "globalgamemanagers.assets"))
c = Counter()
scripts = []
for obj in env.objects:
    c[obj.type.name if obj.type else "?"] += 1
    if obj.type and obj.type.name == "MonoScript":
        try:
            t = obj.read_typetree()
            scripts.append((obj.path_id, t.get("m_ClassName")))
        except Exception as e:
            scripts.append((obj.path_id, f"ERR {e}"))
print("globalgamemanagers.assets types:", dict(c))
print("MonoScripts:", scripts[:50], "..." if len(scripts) > 50 else "")
print("total monoscripts:", len(scripts))
