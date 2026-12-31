"""The body under every portrait: the MakeHuman base mesh (CC0) in Blender meters, z up, the face looks towards -Y.
Every person is scaled so that the head measures HEAD from chin to crown and the chin is at CHIN: hair, cloth and camera work in one size, and a giant shows by the
width of the shoulders and the neck, not by the size of the head.

    import base
    b = base.load(base.sample("gold_man"))      # or: obj, marks = base.load({...target name: weight...})
    b.obj        the mesh object, body only, the vertex order of base.obj (so vertex 962 is always the same spot of the neck)
    b.marks      named landmarks as Vectors, see MARKS and marks() below. "_l" is the left of the person (+X), "_r" the right (-X)
    b.co         numpy (19158, 3): the place of EVERY vertex of base.obj, helpers too (base.group("helper-tights") are ready made clothes)
    b.old2new    vertex of base.obj -> vertex of b.obj, -1 when it was a helper

Target names are the file names without ".target" ("nose-hump-incr", "l-ear-wing-decr") or with folders where the name alone is not unique
("expression/units/caucasian/mouth-open"). macro() turns sex, age, people, muscle, weight and height into the big targets.
"""
import gzip, json, os, pathlib
import numpy as np

MESH = pathlib.Path(os.environ.get("RR_MESH", "/home/user/mh"))      # clones of github.com/makehumancommunity/makehuman and .../mpfb2, both CC0
MH = MESH / "makehuman/makehuman/data"; MPFB = MESH / "mpfb2/src/mpfb/data"
CACHE = pathlib.Path(os.environ.get("RR_CACHE", "/tmp/rr_portraits")); CACHE.mkdir(parents=True, exist_ok=True)
HEAD, CHIN = .235, 1.50  # so the crown of every head is at 1.735
BODY = 13380            # the vertices 0..13379 of base.obj are the skin, everything behind them are helpers
_mem = {}

# ------------------------------------------------------------ the raw mesh

def turn(v):
    """MakeHuman (y up, face to +z, decimeters) -> Blender (z up, face to -y, meters)."""
    v = np.asarray(v, float); return np.stack([v[..., 0], -v[..., 2], v[..., 1]], -1) * .1

def raw():
    """verts (19158,3), quads of the skin (n,4), their uv (n,4,2) and the groups of base.obj: name -> vertex numbers."""
    if "raw" in _mem: return _mem["raw"]
    V, T, F, U, G, g = [], [], [], [], {}, ""
    for l in open(MH / "3dobjs/base.obj"):
        p = l.split()
        if l.startswith("v "): V.append([float(x) for x in p[1:4]])
        elif l.startswith("vt "): T.append([float(x) for x in p[1:3]])
        elif l.startswith("g "): g = p[1]
        elif l.startswith("f "):
            i = [tuple(int(x or 1) - 1 for x in a.split("/")[:2]) for a in p[1:]]; G.setdefault(g, []).append([a for a, _ in i])
            if g == "body": F.append([a for a, _ in i]); U.append([T[b] for _, b in i])
    _mem["faces"] = G; _mem["raw"] = turn(V), np.array(F), np.array(U), {k: np.unique(np.array(v)) for k, v in G.items()}
    return _mem["raw"]

def group(name): return raw()[3][name]
def group_faces(name): raw(); return _mem["faces"][name]

# ------------------------------------------------------------ targets

def _index():
    if "index" not in _mem:
        d = {}
        for root, ext in ((MPFB / "targets", ".target.gz"), (MH / "targets", ".target")):
            for f in sorted(root.rglob("*" + ext)):
                n = f.name[:-len(ext)]; d[f.relative_to(root).as_posix()[:-len(ext)]] = f; d.setdefault(n, f)
        _mem["index"] = d
    return _mem["index"]

def _rise(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
# Targets of our own, written as a formula over the bare mesh in meters. One unit is a lot.
OWN = {
    "own-crown": lambda V: np.stack([0 * V[:, 0], 0 * V[:, 0], np.maximum(V[:, 2] - .752, 0) * _rise(.752, .800, V[:, 2]) * .25], 1),                                                      # the skull above the brows higher
    "own-round": lambda V: np.stack([V[:, 0] * (.075 * _rise(.735, .79, V[:, 2]) * _rise(-.110, -.070, V[:, 1]) - .055 * _rise(.755, .80, V[:, 2]) * (1 - _rise(-.110, -.070, V[:, 1]))), np.maximum(V[:, 1] + .055, 0) * .16 * _rise(.70, .77, V[:, 2]), .008 * _rise(.795, .840, V[:, 2]) * np.maximum(1 - (V[:, 0] / .07) ** 2, 0)], 1),                             # a round, full skull behind and above the temples
    "own-lids": lambda V: np.stack([0 * V[:, 0], 0 * V[:, 0], .0016 * np.exp(-((np.abs(V[:, 0]) - .0315) / .0080) ** 2 - ((V[:, 2] - .7345) / .0045) ** 2) * (V[:, 1] < -.105)], 1),       # the upper lid as an arch: its middle higher, the corners stay
}

def target(name):
    """(vertex numbers, offsets in Blender meters) of one target."""
    k = "t:" + name
    if k not in _mem and name in OWN:
        V = raw()[0]; d = OWN[name](V); i = np.nonzero(np.abs(d).max(1) > 1e-7)[0]; _mem[k] = i, d[i]
    if k not in _mem:
        f = CACHE / (name.replace("/", "+") + ".npz")
        if f.exists(): z = np.load(f); _mem[k] = z["i"], z["d"]
        else:
            p = _index().get(name)
            if p is None: raise KeyError(f"no target {name}")
            a = np.array([[float(x) for x in l.split()[:4]] for l in (gzip.open(p, "rt") if p.suffix == ".gz" else open(p)) if l.strip() and l[0] not in '#"']).reshape(-1, 4)
            _mem[k] = a[:, 0].astype(int), turn(a[:, 1:]); t = f.with_name(f"{f.stem}.{os.getpid()}.tmp.npz"); np.savez(t, i=_mem[k][0], d=_mem[k][1]); os.replace(t, f)
    return _mem[k]

def both(name, w):
    """One weight for the left and the right side: both("ear-wing-incr", .4). A negative weight takes the opposite target."""
    if w < 0:
        for a, b in (("incr", "decr"), ("up", "down"), ("in", "out"), ("backward", "forward"), ("convex", "concave")):
            for x, y in ((a, b), (b, a)):
                if name.endswith("-" + x): return {f"{s}-{name[:-len(x)]}{y}": -w for s in "lr"}
    return {f"{s}-{name}": w for s in "lr"}

def way(name, w):
    """way("nose-hump", -.3) -> nose-hump-decr .3. For all pairs decr/incr, down/up, backward/forward, out/in, concave/convex."""
    for a, b in (("decr", "incr"), ("down", "up"), ("backward", "forward"), ("out", "in"), ("concave", "convex"), ("compress", "uncompress")):
        if f"{name}-{b}" in _index(): return {f"{name}-{b if w > 0 else a}": abs(w)}
        if "l-" + f"{name}-{b}" in _index(): return {f"{s}-{name}-{b if w > 0 else a}": abs(w) for s in "lr"}
    raise KeyError(name)

def macro(male=1., age=30, people=None, muscle=.5, weight=.5, height=.5, ideal=.5):
    """The big targets. male 0..1, age in years 18..90, people {"caucasian": .7, "asian": .3}, the rest 0..1 with .5 as the middle."""
    people = people or {"caucasian": 1.}; s = sum(people.values()); old = min(max((age - 25) / 65, 0), 1)
    ages = {"young": 1 - old, "old": old}; sexes = {"male": male, "female": 1 - male}; out = {}
    if age < 25: y = (25 - age) / 13; ages = {"young": 1 - y, "child": y}
    def three(v, name): return {f"min{name}": max(0, 1 - 2 * v), f"average{name}": 1 - abs(2 * v - 1), f"max{name}": max(0, 2 * v - 1)}
    m, w = three(muscle, "muscle"), three(weight, "weight")
    def put(n, x):
        if x > 1e-4: out[n] = out.get(n, 0) + x
    for sx, a in sexes.items():
        for ag, c in ages.items():
            for p, d in people.items(): put(f"{p}-{sx}-{ag}", a * c * d / s)
            for mu, e in m.items():
                for we, f in w.items():
                    x = a * c * e * f; put(f"universal-{sx}-{ag}-{mu}-{we}", x)
                    if x > 1e-4 and height != .5: put(f"{sx}-{ag}-{mu}-{we}-{'max' if height > .5 else 'min'}height", x * abs(height - .5) * 2)
                    if x > 1e-4 and ideal != .5: put(f"{sx}-{ag}-{mu}-{we}-{'ideal' if ideal > .5 else 'uncommon'}proportions", x * abs(ideal - .5) * 2)
                    if x > 1e-4 and sx == "female": put(f"female-{ag}-{mu}-{we}-averagecup-maxfirmness", x * .5)
    return out

def merge(*ds):
    """Adds the weights of several dicts."""
    out = {}
    for d in ds:
        for k, v in d.items(): out[k] = out.get(k, 0) + v
    return out

def shape(targets):
    """All 19158 vertices with the targets put on, in the common size."""
    v = raw()[0].copy()
    for n, w in targets.items():
        if w: i, d = target(n); v[i] += d * w
    c = v[MARKS["chin"], 2]; h = v[:BODY, 2].max() - c; v *= HEAD / h; v[:, 2] += CHIN - v[MARKS["chin"], 2]; return v

# ------------------------------------------------------------ landmarks

# On the skin. Those with "_l" get their "_r" from the mirrored vertex.
MARKS = dict(
    skull_top=881, skull_front=1013, hairline=5554, forehead=983, brow=3750, nose_root=227, nose_tip=297, nose_base=5072, lip=467, mouth=509, chin_front=733, chin=5296,
    throat=797, adam=803, neck_front=1522, neck_pit=1526, chest=1399, nape=855, skull_back=962, neck_back=1491, back=1595,
    brow_in_l=7001, brow_l=7002, brow_out_l=7005, temple_l=10411, cheek_l=6988, mouth_l=7207, jaw_l=7691, jaw_front_l=11849, skull_side_l=7702,
    neck_side_l=7532, neck_base_l=7533, trapezius_l=8171, shoulder_l=8236, shoulder_out_l=8280, collar_in_l=8207)
# In the middle of a joint of the skeleton.
JOINTS = dict(eye_l="joint-l-eye", eye_r="joint-r-eye", neck="joint-neck", head="joint-head", jaw_joint="joint-jaw", clavicle_l="joint-l-clavicle", clavicle_r="joint-r-clavicle", shoulder_joint_l="joint-l-shoulder", shoulder_joint_r="joint-r-shoulder", elbow_l="joint-l-elbow", elbow_r="joint-r-elbow", spine="joint-spine-1", mouth_inside="joint-mouth")

def mirror():
    """vertex -> its twin on the other side of the body."""
    if "mirror" not in _mem:
        f = CACHE / "mirror.npy"
        if f.exists(): _mem["mirror"] = np.load(f)
        else:
            from mathutils import kdtree
            v = raw()[0]; t = kdtree.KDTree(BODY); [t.insert(p, i) for i, p in enumerate(v[:BODY])]; t.balance()
            _mem["mirror"] = np.array([t.find((-p[0], p[1], p[2]))[1] for p in v[:BODY]]); np.save(CACHE / f"m{os.getpid()}.npy", _mem["mirror"]); os.replace(CACHE / f"m{os.getpid()}.npy", f)
    return _mem["mirror"]

def ear_verts(side="l"):
    """The vertices of the outer ear (the shell that stands off the head)."""
    i, d = target("l-ear-wing-incr"); w = np.linalg.norm(d, axis=1); i = i[(w > w.max() * .12) & (i < BODY)]
    return i if side == "l" else mirror()[i]

def marks(co):
    """Landmarks of a shaped body as Vectors, sizes as floats: head_height (chin to top), head_width, ear_top/ear_low/ear_back/ear_front/ear_out per side, eye radius."""
    from mathutils import Vector as V
    m = {}
    for n, i in MARKS.items():
        m[n] = V(co[i])
        if n.endswith("_l"): m[n[:-1] + "r"] = V(co[mirror()[i]])
    for n, g in JOINTS.items(): m[n] = V(co[group(g)].mean(0))
    for s in "lr":
        e = co[ear_verts(s)]; x = 1 if s == "l" else -1
        for n, k in (("top", e[:, 2].argmax()), ("low", e[:, 2].argmin()), ("back", e[:, 1].argmax()), ("front", e[:, 1].argmin()), ("out", (e[:, 0] * x).argmax())): m[f"ear_{n}_{s}"] = V(e[k])
        g = co[group(f"helper-{s}-eye")]; m[f"eyeball_{s}"] = V((g.min(0) + g.max(0)) / 2); m["eye_radius"] = float((g.max(0) - g.min(0)).max() / 2)
    b = co[:BODY]; h = b[b[:, 2] > m["chin"].z]; m["skull_top"] = V(h[h[:, 2].argmax()])
    m["head_height"] = m["skull_top"].z - m["chin"].z; m["head_width"] = m["skull_side_l"].x - m["skull_side_r"].x; m["shoulder_width"] = m["shoulder_out_l"].x - m["shoulder_out_r"].x
    return m

# ------------------------------------------------------------ the object

class Body:
    """obj, marks = base.load(...) works too."""
    def __init__(s, obj, marks, co): s.obj, s.marks, s.co = obj, marks, co; s.old2new = np.r_[np.arange(BODY), np.full(len(co) - BODY, -1)]
    def __iter__(s): return iter((s.obj, s.marks))

def rows(a, **k):
    """np.unique(a, axis=0) for pairs of whole numbers from 0 on, ten times as fast and in the same order."""
    n = int(a.max()) + 1 if len(a) else 1; r = np.unique(a[:, 0].astype(np.int64) * n + a[:, 1], **k); u = r[0] if k else r; u = np.stack([u // n, u % n], 1).astype(a.dtype); return (u, *r[1:]) if k else u

def mesh(name, co, faces, uv=None, smooth=True):
    """A mesh object from numpy arrays, linked into the scene."""
    import bpy
    me = bpy.data.meshes.new(name); co = np.asarray(co, "f").reshape(-1, 3); F = faces if isinstance(faces, np.ndarray) else None
    if F is None: k = np.array([len(f) for f in faces], np.int32); i = np.fromiter((int(v) for f in faces for v in f), np.int32, int(k.sum()))
    else: ok = F >= 0; k = ok.sum(1).astype(np.int32); i = F[ok].astype(np.int32)                                                                  # -1 in a row: a triangle among quads
    me.vertices.add(len(co)); me.vertices.foreach_set("co", co.ravel()); me.loops.add(len(i)); me.loops.foreach_set("vertex_index", i); me.polygons.add(len(k)); me.polygons.foreach_set("loop_start", np.r_[0, np.cumsum(k)[:-1]].astype(np.int32)); me.update(calc_edges=True)
    if uv is not None: me.uv_layers.new(name="uv").data.foreach_set("uv", np.asarray(uv, "f").ravel())
    if smooth: me.polygons.foreach_set("use_smooth", np.ones(len(me.polygons), bool))
    me.update(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

def load(targets, name="body"):
    """The person as a mesh object with the uv of MakeHuman, plus landmarks. See the top of this file."""
    co = shape(targets); _, F, U, _ = raw(); return Body(mesh(name, co[:BODY], F, U), marks(co), co)

# ------------------------------------------------------------ six people to try hair and clothes on

def sample(who="gold_man"):
    """Rough shapes of the six people of the pilot. head.py makes the real ones, but sizes and proportions stay about like this."""
    C = {"caucasian": 1.}
    return {
        "gold_man": lambda: macro(1, 50, C, .75, .5, .75, .9), "gold_woman": lambda: macro(0, 25, C, .65, .45, .7, .9),
        "copper_man": lambda: macro(1, 72, C, .35, .55, .4, .5), "red_man": lambda: macro(1, 38, C, .7, .35, .2, .4),
        "blue_woman": lambda: macro(0, 30, {"caucasian": .6, "asian": .4}, .3, .3, .6, .7), "obsidian_man": lambda: macro(1, 35, {"caucasian": .7, "african": .3}, 1., .65, 1., .6),
    }[who]()

if __name__ == "__main__":
    import time
    for w in ("gold_man", "gold_woman", "copper_man", "red_man", "blue_woman", "obsidian_man"):
        t = time.time(); b = load(sample(w), w); m = b.marks
        print(f"{w:13} {time.time() - t:5.1f}s top {m['skull_top'].z:.3f} chin {m['chin'].z:.3f} head {m['head_height']:.3f} x {m['head_width']:.3f} shoulders {m['shoulder_width']:.3f} eye r {m['eye_radius']:.4f} pit {m['neck_pit'].z:.3f}")
    print({k: tuple(round(x, 3) for x in v) if hasattr(v, 'x') else round(v, 3) for k, v in m.items()})
