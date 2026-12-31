#!/usr/bin/env python3
"""Makes the city models: assets/city/GROUP.glb, the table in KIT.md and tools/city/kit.json.

    python3 tools/city/build.py               all groups
    python3 tools/city/build.py midtown       only the named ones
Needs the Blender module (pip install bpy). The surfaces are painted by textures.py.
"""
import importlib
import json
import os
import sys

from kit import OUT, save

GROUPS = ["highborn", "midtown", "lowtown", "mines", "military", "worlds", "nature", "vehicles", "people", "horse", "banners", "famous1", "famous2", "famous3", "famous4", "streets"]
HERE = os.path.dirname(os.path.abspath(__file__))
LIST = os.path.join(HERE, "kit.json")


def write_kit(table):
    """The table of names in KIT.md."""
    out = [open(os.path.join(HERE, "KIT.head.md")).read()]
    for g, rows in table.items():
        far = {r["name"][:-4]: r["tris"] for r in rows if r["name"].endswith("_far")}
        out.append(f"\n### {g}\n| Name | Size | Triangles | Far | Surfaces | Owner's color |\n| --- | --- | --- | --- | --- | --- |\n")
        for r in rows:
            if not r["name"].endswith(("_far", "_mid")):
                out.append(f"| {r['name']} | {' x '.join(f'{v:g}' for v in r['size'])} | {r['tris']} | {far.get(r['name'], '')} | {', '.join(r['mats'])} | {'yes' if r['owner'] else ''} |\n")
    open(os.path.join(OUT, "KIT.md"), "w", encoding="utf-8", newline="\n").write("".join(out))


if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if not a.startswith("-")] or GROUPS
    for g in names:
        one = importlib.import_module(g)
        rows = getattr(one, "save", save)(g, one.MODELS)
        table = json.load(open(LIST)) if os.path.exists(LIST) else {}
        table[g] = rows
        json.dump({k: table[k] for k in GROUPS if k in table}, open(LIST, "w"), indent=1)
        for r in rows:
            print(f"  {r['name']:22}{r['size']}  {r['tris']}  {r['mats']}")
        write_kit(json.load(open(LIST)))
