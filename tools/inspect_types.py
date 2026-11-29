import UnityPy
import os
from collections import Counter

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

for level in ["level14", "level16", "level0"]:
    path = os.path.join(DATA, level)
    env = UnityPy.load(path)
    c = Counter()
    mono = []
    for obj in env.objects:
        c[obj.type.name if obj.type else "?"] += 1
        if obj.type and obj.type.name == "MonoBehaviour":
            mono.append(obj)
    print(f"== {level}: {dict(c)}")
    # sample a few MonoBehaviours
    for obj in mono[:5]:
        try:
            tree = obj.read_typetree()
            keys = list(tree.keys())[:8]
            script = tree.get("m_Script")
            name = tree.get("m_Name", "")
            print(f"   MB path_id={obj.path_id} name={name!r} m_Script={script} keys={keys}")
        except Exception as e:
            print(f"   MB path_id={obj.path_id} ERROR {e}")
