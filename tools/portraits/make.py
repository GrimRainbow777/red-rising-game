"""Complete people: head, hair, clothes, picture.

    python make.py OUT_DIR name[:moods] ...  [scale=1] [samples=24] [bare]      names as in people.get (also name~3, another face), moods "ldh" or nothing for all three

Hair and clothes are made once for the calm face and stay for all moods, only the face is built again.

    python make.py OUT_DIR cast scale=.6 samples=20      everybody of people.cast(), goes on where it stopped. OUT_DIR/<name>_<mood>.webp"""
import dataclasses, hashlib, os, subprocess, sys, time, types
import bpy, numpy as np, cv2
import base, head, people, studio, paint, eyes
from mathutils import Matrix
for d in ("hair", "dress"):                                       # while three makers work side by side: theirs, as long as they are not merged
    if not os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), d + ".py")): sys.path.append(f"/home/user/w/{d}/tools/portraits")

KIND = dict(obsidian="bone", telemanus="old_gold", raa="iron", silver="silver", white="silver", violet="silver", pink="silver")     # metal in hair and beard
MOODS = dict(l="loyal", d="doubtful", h="hostile")

def places(o):
    d = o.data; n = len(d.vertices) if o.type == "MESH" else len(d.points); a = np.empty(n * 3, "f"); (d.vertices.foreach_get("co", a) if o.type == "MESH" else d.position_data.foreach_get("vector", a)); return a.reshape(-1, 3)
def put(o, q):
    d = o.data; q = np.asarray(q, "f").ravel()
    if o.type == "MESH": d.vertices.foreach_set("co", q); d.update()
    else: d.position_data.foreach_set("vector", q)

def clothes(p, co):
    """The dress of a person for a calm body: (dress, objects)."""
    import dress
    import dress_folk; w = dict(p.wear); what = w.pop("dress", None); pal = w.pop("pal", None); own = w.pop("house", p.house or p.color)
    if isinstance(pal, dict): pal = dataclasses.replace(dress.HOUSES[own], **pal)
    if not what: return None, []
    d = dress.objects(dress.tailor(co, what, own, pal, p.seed, **w.pop("dress_opt", {}))); return d, list(d.objects)

def hairdo(p, co, collide):
    import hair
    w = p.wear
    if not w.get("hair") and not w.get("beard"): return []
    H = hair.Head(co, colliders=collide); kind = w.get("kind", KIND.get(p.house or p.color, "gold" if p.color == "gold" else "iron")); r = hair.dress_hair(H, w.get("hair"), w.get("tone", "honey"), p.seed, beard=w.get("beard"), beard_tone=w.get("beard_tone"), ornament=w.get("ornament"), kind=kind, **w.get("hair_opt", {}))
    for o in r:                                                                           # the rings of the beards are always gold there
        for i, m in enumerate(o.data.materials):
            if m and m.name.startswith("ornament gold") and kind != "gold": o.data.materials[i] = hair.metal(kind)
    return r

def shade(p, neutral, objs):
    """Where hair grows the skin takes its tone, fading out over a few millimeters: no bare scalp between the locks and no hard line at the forehead. (weight per fine vertex, color)"""
    from scipy.spatial import cKDTree
    r = [places(o)[np.array([c.first_point_index for c in o.data.curves])] for o in objs if o.type == "CURVES" and len(o.data.curves) > 200]
    if not r: return None
    P = head.fine_map(3).fine(neutral); r = np.concatenate(r); T = cKDTree(r[:: max(1, len(r) // 60000)]); near = head.fine_map(3).fine(np.isfinite(T.query(neutral[:base.BODY], distance_upper_bound=.045)[0]).astype(float)) > 0; q = np.full(len(P), 12.); d = T.query(P[near], k=6, distance_upper_bound=.012)[0]; q[near] = np.where(np.isfinite(d), d, .012).mean(1) * 1000; k = .55 * np.exp(-(q / 3.6) ** 2)
    return k, head.lin(people.TONE.get(p.wear.get("tone"), p.hair)) * .42

def follow(h):
    """Hair and beard go with the skin under them when the face changes for a mood, or a beard laid on the calm face covers the mouth."""
    from scipy.spatial import cKDTree
    a = h.neutral[:base.BODY]; b = h.co[:base.BODY] - a; hot = np.linalg.norm(b, axis=1) > 1e-4
    if not hot.any(): return lambda q: q
    tree = cKDTree(a); lo, hi = a[hot].min(0) - .06, a[hot].max(0) + .06                 # only the hair near what moves, a head has millions of points
    def go(q):
        on = np.flatnonzero(((q > lo) & (q < hi)).all(1)); out = np.array(q, float)
        if len(on): d, i = tree.query(q[on], k=4, workers=3); w = 1 / (d + 1e-4); out[on] += (b[i] * w[..., None]).sum(1) / w.sum(1)[:, None] * np.exp(-(d[:, 0] / .03) ** 2)[:, None]
        return out
    return go

CACHE = os.environ.get("RR_WARDROBE", "/tmp/v6_heads/wardrobe")     # 45 MB for everybody: the clothes of a try (name~3) are not kept
class Kept:
    """What head.build() has to know about a dress that comes out of the wardrobe."""
    def __init__(s, body, gone): s.fit = types.SimpleNamespace(b=types.SimpleNamespace(v=body)); s.gone = gone
def token(p, neutral):
    """Changes with the body, the wishes and the programs of the tailor and the hairdresser."""
    here = os.path.dirname(os.path.abspath(__file__)); h = hashlib.md5(np.round(neutral[:base.BODY], 5).tobytes()); h.update(repr((sorted(p.wear.items(), key=str), p.seed, p.house, p.color, p.hair)).encode()); [h.update(open(f"{here}/{f}", "rb").read()) for f in sorted(os.listdir(here)) if f.startswith(("hair", "dress", "helm")) and f.endswith((".py", ".c")) and "test" not in f and "sheet" not in f]; return f"{CACHE}/{p.name}_{h.hexdigest()[:10]}"
def keep_(f, extra, cloth, d, gone, under):
    os.makedirs(CACHE, exist_ok=True); bpy.data.libraries.write(f + ".tmp.blend", set(extra), fake_user=True, compress=True); np.savez(f + ".tmp.npz", names=[o.name for o in extra], cloth=[o.name for o in cloth], body=np.zeros(0) if d is None else np.asarray(d.fit.b.v)[:base.BODY], gone=np.zeros(0) if gone is None else gone, k=np.zeros(0) if under is None else under[0], tone=np.zeros(3) if under is None else under[1]); os.replace(f + ".tmp.blend", f + ".blend"); os.replace(f + ".tmp.npz", f + ".npz")
def take(f):
    a = np.load(f + ".npz"); names = [str(n) for n in a["names"]]
    with bpy.data.libraries.load(f + ".blend") as (src, dst): dst.objects = list(names)                 # Blender puts the objects themselves into this very list
    o = dict(zip(names, dst.objects)); [bpy.context.scene.collection.objects.link(x) for x in o.values()]; return list(o.values()), [o[str(n)] for n in a["cloth"]], Kept(a["body"], a["gone"]) if len(a["body"]) else None, (a["k"], a["tone"]) if len(a["k"]) else None

def person(p, moods=("loyal", "doubtful", "hostile"), out=None, scale=1., samples=24, bare=False, zoom=None, keep=False):
    """All pictures of one person: mood -> 8 bit RGBA."""
    t = time.time(); studio.scene().render.use_persistent_data = False; studio.lights(tone=float(head.lin(p.skin) @ [.3, .59, .11]), yaw=p.pose[1]); neutral = base.shape(head.face(p)); d, extra, cloth = None, [], []; f = None if bare or "~" in p.name else token(p, neutral); old = f is not None and os.path.exists(f + ".npz")
    if old: extra, cloth, d, under = take(f); print(f"  from the wardrobe {time.time() - t:.0f}s", flush=True)
    elif not bare: d, extra = clothes(p, neutral); t1 = time.time(); extra += hairdo(p, neutral, [o for o in extra if o.type == "MESH"]); print(f"  dressed {t1 - t:.0f}s hair {time.time() - t1:.0f}s", flush=True)
    if p.wear.get("helm"): import helm; extra += helm.build(p.seed)
    for o in extra if not old else ():                                                    # own transforms are baked in once
        M = np.array(o.matrix_world); q = places(o); put(o, q @ M[:3, :3].T + M[:3, 3]); o.parent = None; o.matrix_world = Matrix.Identity(4)
    if not old: cloth = [] if d is None else list(d.objects); under = shade(p, neutral, extra)
    calm = [places(o) for o in extra]; pics = {}; cam = None
    for m in moods:
        before = set(bpy.data.objects); h = head.build(p, m, dress=d, under=under); head.pose(h)
        if f and not old: old = True; keep_(f, extra, cloth, d, getattr(h, "gone", None), under)
        go = follow(h)
        for o, q in zip(extra, calm): put(o, head.bend(go(q) if o.type == "CURVES" and o not in cloth else q, h.move))
        if cloth: studio.valet(cloth, p.valet)
        studio.ember([o for o in extra if o.type == "CURVES"] + [o for o in h.objs if o.name.startswith("brow")], head.lin(people.TONE.get(p.wear.get("tone"), p.hair)))
        l = studio.catch([o for o in h.objs if o.name.startswith(("tears", "line"))])
        pics[m] = studio.picture(h, None if out is None else f"{out}/{p.name}_{m}", scale, samples, zoom, keep)
        for o in set(bpy.data.objects) - before: bpy.data.objects.remove(o, do_unlink=True)
        for c in list(bpy.data.collections): bpy.data.collections.remove(c)
        bpy.data.orphans_purge(do_recursive=True) if hasattr(bpy.data, "orphans_purge") else None
    print(f"  {p.name} {time.time() - t:.0f}s, done", flush=True); return pics

if __name__ == "__main__":
    out, *a = sys.argv[1:]; os.makedirs(out, exist_ok=True); o = dict(x.split("=") for x in a if "=" in x); bare = "bare" in a; names = [n for n in a if "=" not in n and n not in ("bare", "cast")] + (people.cast() if "cast" in a else [])
    done = lambda n: all(os.path.exists(f"{out}/{n}_{m}.webp") for m in MOODS.values())
    for i, n in enumerate(names):
        if "cast" in a and done(n): continue
        if len(names) > 1:                                                                # a process for each person: Blender does not give memory back
            r = subprocess.run([sys.executable, __file__, out, n, *(["bare"] if bare else []), *(f"{k}={v}" for k, v in o.items())]).returncode; print(f"{i + 1}/{len(names)} {n} {'ok' if r == 0 else 'FAILED'}", flush=True); continue
        n, _, m = n.partition(":"); p = people.get(n); p.name = n; person(p, [MOODS[c] for c in m or "ldh"], out, float(o.get("scale", 1)), int(o.get("samples", 24)), bare)
