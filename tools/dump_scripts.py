import UnityPy
import os, json

DATA = r"C:\Program Files (x86)\Steam\steamapps\common\UEBS2\UEBS2_Data"

env = UnityPy.load(os.path.join(DATA, "globalgamemanagers.assets"))
mapping = {}
by_asm = {}
for obj in env.objects:
    if obj.type and obj.type.name == "MonoScript":
        t = obj.read_typetree()
        asm = t.get("m_AssemblyName", "?")
        name = t.get("m_ClassName", "?")
        mapping[obj.path_id] = {"class": name, "ns": t.get("m_Namespace", ""), "asm": asm}
        by_asm.setdefault(asm, []).append(name)

for asm, names in sorted(by_asm.items()):
    print(f"{asm}: {len(names)} scripts")

print("\nAssembly-CSharp scripts:")
acs = sorted(n for n in by_asm.get("Assembly-CSharp", []))
print(acs)

out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
os.makedirs(out_dir, exist_ok=True)
with open(os.path.join(out_dir, "monoscripts.json"), "w") as f:
    json.dump({str(k): v for k, v in mapping.items()}, f, indent=1)
print("\nsaved mapping,", len(mapping), "entries")
