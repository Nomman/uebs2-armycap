import UnityPy
import os, struct, json

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"
env = UnityPy.load(os.path.join(DATA, "level0"))
objs = {o.path_id: o for o in env.objects}

def read(obj):
    return obj.read_typetree()

# map component path_id -> (type, gameobject path_id)
comp_type = {}
mb_script = {}
env2 = UnityPy.load(os.path.join(DATA, "globalgamemanagers.assets"))
script_map = {o.path_id: o.read_typetree().get("m_ClassName") for o in env2.objects if o.type and o.type.name == "MonoScript"}
del env2

for pid, o in objs.items():
    comp_type[pid] = o.type.name
    if o.type.name == "MonoBehaviour":
        r = o.get_raw_data()
        sc_file, sc_path = struct.unpack_from("<Iq", r, 16)
        mb_script[pid] = script_map.get(sc_path, f"?{sc_path}")

def go_components(go_pid):
    t = read(objs[go_pid])
    comps = []
    for c in t.get("m_Component", []):
        p = c.get("component", c).get("m_PathID") if isinstance(c, dict) else c
        comps.append(p)
    return t, comps

def describe(pid, indent=0, maxdepth=3):
    o = objs.get(pid)
    if o is None:
        return
    tname = o.type.name
    if tname == "GameObject":
        t, comps = go_components(pid)
        name = t.get("m_Name", "")
        active = t.get("m_IsActive", "?")
        parts = []
        for c in comps:
            ct = comp_type.get(c, "?")
            if ct == "MonoBehaviour":
                ct = f"MB:{mb_script.get(c, '?')}"
            parts.append(ct)
        print("  " * indent + f"[{pid}] GO {name!r} active={active} comps={parts}")
        if indent >= maxdepth:
            return
        for c in comps:
            if comp_type.get(c) in ("RectTransform", "Transform"):
                dump_transform(c, indent + 1, maxdepth)
                break
    elif tname in ("RectTransform", "Transform"):
        dump_transform(pid, indent, maxdepth)

def dump_transform(pid, indent, maxdepth):
    t = read(objs[pid])
    amin = t.get("m_AnchorMin"); amax = t.get("m_AnchorMax")
    apos = t.get("m_AnchoredPosition"); sdel = t.get("m_SizeDelta"); piv = t.get("m_Pivot")
    rot = t.get("m_LocalRotation"); pos = t.get("m_LocalPosition"); scale = t.get("m_LocalScale")
    kids = [k.get("m_PathID") for k in t.get("m_Children", [])]
    father = t.get("m_Father", {}).get("m_PathID")
    is_rt = objs[pid].type.name == "RectTransform"
    def fmt(v):
        if v is None: return "?"
        return f"({v.get('x', v.get('X', '?')):.1f},{v.get('y', v.get('Y', '?')):.1f})" if isinstance(v, dict) else str(v)
    line = "  " * indent + f"  <RT {pid} father={father}"
    if is_rt:
        line += f" anchorMin={fmt(amin)} anchorMax={fmt(amax)} apos={fmt(apos)} sizeDelta={fmt(sdel)} pivot={fmt(piv)} scale={fmt(scale)}"
    else:
        line += f" localPos={fmt(pos)} scale={fmt(scale)}"
    line += f" children={len(kids)}>"
    print(line)
    for k in kids:
        describe(k, indent + 1, maxdepth)

print("=== GameObject 707 (ParentUnitMenu row) + ancestors ===")
# walk fathers
chain = []
t = read(objs[707])
go_t, comps = go_components(707)
rt = [c for c in comps if comp_type.get(c) in ("RectTransform", "Transform")][0]
cur = rt
while cur:
    chain.append(cur)
    ft = read(objs[cur])
    cur = ft.get("m_Father", {}).get("m_PathID")
for c in reversed(chain):
    dump_transform(c, 0, 0)

print()
print("=== tree of rows-parent ===")
rows_parent_rt = chain[1] if len(chain) > 1 else chain[0]
t = read(objs[rows_parent_rt])
go_pid = t.get("m_GameObject", {}).get("m_PathID")
describe(go_pid, 0, maxdepth=1)
