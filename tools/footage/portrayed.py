"""People for the pictures of the HC, made by the painter of the portraits (tools/portraits): real skin, hair and cloth, for those who stand near the camera. folk.py makes the crowd behind them.

The portraits end at the breast and their arms hang down. Here the tailor gets a body whose arms already reach for something, so that the sleeves fall as real cloth over bent elbows, and the hands stay on it.
Somebody is made once (about a minute) and kept in RR_WARDROBE. Nobody here is one of the cast of the game: the seeds are others.

    o = portrayed.stand(Who("giver", "gold", 9102, True, 47, 2, "slick", "bronze", dict(dress="uniform", dress_opt=dict(cut="court")), l=Hand(..), r=Hand(..)), x, y, z, yaw)
"""
import dataclasses, hashlib, math, os, pathlib, sys
import bpy, numpy as np
from mathutils import Matrix, Vector

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent.parent / "portraits"))
import base, dress, dress_form as D, dress_stuff as M, dress_trim as T, head, make, people

STORE = pathlib.Path(os.environ.get("RR_WARDROBE", "/tmp/v6_heads/wardrobe")); unit = lambda v: np.asarray(v, float) / np.linalg.norm(v)
FINGERS = ("index", "middle", "ring", "pinky")

@dataclasses.dataclass
class Hand:
    """Where a hand is, in meters before its owner, who looks towards -y with the left hand at +x: the wrist, where the fingers point, where the palm looks, how far the fingers are closed (degrees per joint), the thumb, and where the elbow goes."""
    wrist: tuple; fingers: tuple; palm: tuple; curl: float = 18; thumb: float = 0; elbow: tuple = (0, .5, -1); spread: float = 0

@dataclasses.dataclass
class Who:
    name: str; color: str; seed: int; male: bool; age: int; skin: int; hair: str; tone: str; dress: dict; l: Hand = None; r: Hand = None
    house: str = ""; turn: float = 0; chin: float = 0; lean: float = 0; gaze: tuple = (0, 0); mood: str = "doubtful"; more: dict = dataclasses.field(default_factory=dict); shape: dict = dataclasses.field(default_factory=dict); cuff: tuple = ("#17161a", "gold"); long: tuple = (); root: float = 1          # root: how much of the tone of the hair lies on the skin at its roots, less for thin light hair that is seen from the side. long: cloth, belt and buckle of a coat that goes on below the belt, for who is seen to the hips

# ------------------------------------------------------------ arms that do something

def joint(v, a, b): w = D.weights(); k = w[a] * w[b]; return (v * k[:, None]).sum(0) / k.sum()
def about(v, R, at, k):
    """Turns points by a part k of the rotation R (a quaternion of mathutils)."""
    axis, a = R.to_axis_angle(); return D.turn(v, tuple(axis), a * k, at) if abs(a) > 1e-6 else v
def limb(s, *names): w = D.weights(); return sum(w[f"{n}_{s}"] for n in names)
DIGITS = [f"{f}_0{i}" for f in ("thumb",) + FINGERS for i in (1, 2, 3)]
def palm_of(v, s): return np.cross(joint(v, f"hand_{s}", f"middle_01_{s}") - joint(v, f"lowerarm_{s}", f"hand_{s}"), joint(v, f"hand_{s}", f"index_01_{s}") - joint(v, f"hand_{s}", f"pinky_01_{s}")) * (1 if s == "l" else -1)

def reach(v, s, h):
    """The arm s of the body v goes to the place of h: shoulder and elbow as a compass with two legs, then the hand turns, half of it in the forearm, and the fingers close."""
    sh, el, wr = joint(v, f"clavicle_{s}", f"upperarm_{s}"), joint(v, f"upperarm_{s}", f"lowerarm_{s}"), joint(v, f"lowerarm_{s}", f"hand_{s}"); a, b = np.linalg.norm(el - sh), np.linalg.norm(wr - el); W = np.array(h.wrist, float); d = np.linalg.norm(W - sh)
    if d > (a + b) * .985: W = sh + (W - sh) * (a + b) * .985 / d; d = (a + b) * .985; print(f"  the arm is too short, the wrist stops at {W.round(3)}", flush=True)
    u = (W - sh) / d; k = (a * a - b * b + d * d) / (2 * d); p = np.array(h.elbow, float) * [1 if s == "l" else -1, 1, 1]; p = unit(p - u * (p @ u)); E = sh + u * k + p * math.sqrt(max(a * a - k * k, 0)); hand = limb(s, "hand", *DIGITS); low = hand + limb(s, "lowerarm"); arm = low + limb(s, "upperarm")
    v = about(v, Vector(el - sh).rotation_difference(Vector(E - sh)), sh, D.smooth_on(arm, 4)); wr = joint(v, f"lowerarm_{s}", f"hand_{s}"); el = joint(v, f"upperarm_{s}", f"lowerarm_{s}"); v = about(v, Vector(wr - el).rotation_difference(Vector(W - el)), el, D.smooth_on(low, 3)); wr = joint(v, f"lowerarm_{s}", f"hand_{s}")
    frame = lambda f, n: Matrix(np.stack([unit(f), unit(n - unit(f) * (np.asarray(n) @ unit(f))), np.cross(unit(f), unit(n - unit(f) * (np.asarray(n) @ unit(f))))], 1).tolist()); now = frame(joint(v, f"hand_{s}", f"middle_01_{s}") - wr, palm_of(v, s)); q = (frame(np.array(h.fingers, float), np.array(h.palm, float)) @ now.transposed()).to_quaternion()
    ax = Vector(unit(wr - el)); t = q.copy(); t.x, t.y, t.z = (Vector((q.x, q.y, q.z)).dot(ax) * ax); t.normalize(); t = t if t.w >= 0 else -t; swing = q @ t.inverted(); along = np.clip(((v - el) @ np.array(ax)) / np.linalg.norm(wr - el), 0, 1); print(f"  {s}: elbow {E.round(2)}, forearm turned by {math.degrees(t.angle):.0f}, wrist bent by {math.degrees(swing.angle):.0f}", flush=True)
    v = about(v, t, el, D.smooth_on(low, 2) * along); v = about(v, swing, wr, D.smooth_on(hand, 3)); f, n = unit(h.fingers), unit(h.palm); n = unit(n - f * (n @ f)); side = np.cross(f, n)
    for i, g in enumerate(FINGERS):
        a = joint(v, f"{g}_02_{s}", f"{g}_03_{s}") - joint(v, f"hand_{s}", f"{g}_01_{s}"); a = math.atan2(a @ side, a @ f); v = D.turn(v, n, (a + math.radians(h.spread * (1.5 - i)) * (1 if s == "l" else -1)) * D.smooth_on(limb(s, *[f"{g}_0{j}" for j in (1, 2, 3)]), 1), joint(v, f"hand_{s}", f"{g}_01_{s}"))      # the dummy spreads its fingers, here they lie side by side
        for j, c in ((1, .8), (2, 1.25), (3, .8)): v = D.turn(v, side, math.radians(h.curl * c * (1 + .12 * i)) * D.smooth_on(limb(s, *[f"{g}_0{q}" for q in (1, 2, 3) if q >= j]), 1), joint(v, f"{g}_0{j - 1}_{s}" if j > 1 else f"hand_{s}", f"{g}_0{j}_{s}"))
    if h.thumb: v = D.turn(v, f, math.radians(h.thumb) * (1 if s == "l" else -1) * D.smooth_on(limb(s, "thumb_01", "thumb_02", "thumb_03"), 2), joint(v, f"hand_{s}", f"thumb_01_{s}"))
    return v

ARMS, WRISTS = {}, []
_body, _form = D.Body.__init__, D.form
def _reaching(self, v, arms=11.):
    _body(self, v, arms)
    if arms == 11. and ARMS: [setattr(self, "v", reach(self.v, s, h)) for s, h in ARMS.items()]; WRISTS[:] = [(joint(self.v, f"upperarm_{s}", f"lowerarm_{s}"), joint(self.v, f"lowerarm_{s}", f"hand_{s}")) for s in ARMS]
def _wide(body, low=.70):
    """The room round the tailor's dummy, large enough for arms that reach to the front."""
    if not ARMS: return _form(body, low)
    low = .80; x = np.abs(body.v[body.v[:, 2] > body.top - low, 0]).max() + .06; lo = [-x, min(body.neck[1] - .30, body.v[:, 1].min() - .05), body.top - low]; q = body.faces(); keep = body.v[q][:, :, 2].max(1) > lo[2] - .06; return D.Form(body.v, q[keep], lo, [x, body.neck[1] + .30, body.top + .10])
_fall = dress.S.fall
def _held(key, p, q, form=None, stuff="wool", steps=80, hold=None, **k):
    """Who stretches an arm pulls the sleeve back, and it would leave the cuff: its end stays at the wrist."""
    for el, wr in WRISTS if ARMS else (): L = np.linalg.norm(wr - el); ax = (wr - el) / L; t = (p - el) @ ax / L; r = np.linalg.norm(p - el - np.outer(t * L, ax), axis=1); hold = np.maximum(np.zeros(len(p)) if hold is None else hold, np.clip((t - .80) / .10, 0, 1) * (r < .08))
    return _fall(key, p, q, form, stuff, steps, hold, **k)
D.Body.__init__ = _reaching; D.form = _wide; dress.S.fall = _held

def cuff(b, s, d, cloth, line):
    """The end of a sleeve: a turned cuff with a braid, and linen in it. The portraits never show one."""
    el, wr = joint(b.v, f"upperarm_{s}", f"lowerarm_{s}"), joint(b.v, f"lowerarm_{s}", f"hand_{s}"); L = np.linalg.norm(wr - el); ax = (wr - el) / L; x = unit(np.cross(ax, [0, 0, 1])); y = np.cross(ax, x); n = 72; a = np.arange(n) * math.tau / n
    def ring(p, lo, hi): q = p - el; t = q @ ax / L; q = q[(t > lo) & (t < hi)]; r, g = np.hypot(q @ x, q @ y), np.arctan2(q @ y, q @ x); ok = r < .09; r, g = r[ok], g[ok]; k = np.exp(-((g[None] - a[:, None] + np.pi) % math.tau - np.pi) ** 2 / .12) + 1e-9; return (k * r).sum(1) / k.sum(1)
    sleeve = np.concatenate([p["p"] for p in d.parts if p["name"] == "coat"] or [b.v]); out = np.fmax(ring(sleeve, .74, .92), ring(b.v, .80, 1.02) + .007) + .004; skin = ring(b.v, .90, 1.10) + .004
    def sheet(name, rows, mat): P = np.stack([el + ax * L * t + np.outer(r * np.cos(a), x) + np.outer(r * np.sin(a), y) for t, r in rows]).reshape(-1, 3); q = np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rows) - 1) for i in range(n)]); o = base.mesh(name, P, q); o.data.materials.append(mat); m = o.modifiers.new("t", "SUBSURF"); m.levels = m.render_levels = 1; return o
    r = [sheet("cuff", [(.70, out - .008), (.705, out + .001), (.72, out + .003), (.80, out + .0035), (.90, out + .005), (.985, out + .0065), (.992, out + .005), (.985, out + .002), (.90, out - .001)], M.wool(color=cloth)), sheet("cuff linen", [(.93, out - .002), (1.0, out * .6 + skin * .4 + .002), (1.045, out * .5 + skin * .5 + .003), (1.05, out * .5 + skin * .5 + .001), (1.0, skin + .001)], M.linen(color="#d9d2c4"))]
    for t, w in ((.735, .0016), (.755, .0009)): r.append(sheet("cuff braid", [(t - w / L * 1.4, out + .0022), (t - w / L, out + .0030 + w), (t + w / L, out + .0030 + w), (t + w / L * 1.4, out + .0022)], M.thread(color=line)))
    return r

def bare(b, s, p, skin):
    """The hand itself. The fine skin of the portraits ends at the shoulders, so it gets its own, with red knuckles and finger tips."""
    w = limb(s, "hand", *DIGITS); el, wr = joint(b.v, f"upperarm_{s}", f"lowerarm_{s}"), joint(b.v, f"lowerarm_{s}", f"hand_{s}"); c = D.Cut(((b.v - el) @ unit(wr - el) > .72 * np.linalg.norm(wr - el)) & (w + limb(s, "lowerarm") > .5), 3); q = c.S @ b.v; R = c.S @ base.raw()[0][:D.SKIN] * 1000; o = base.mesh("hand", q, c.q); tone = head.lin(p.skin); N = head.Noise
    red = c.S @ D.smooth_on(limb(s, *[f"{g}_03" for g in ("thumb",) + FINGERS]), 1) * .55; w = D.weights(); knob = c.S @ D.smooth_on(sum(w[f"{g}_0{j}_{s}"] * (w[f"{g}_0{j - 1}_{s}"] if j > 1 else w[f"hand_{s}"]) for g in FINGERS for j in (1, 2, 3)) * 4, 1); red = np.clip(red + knob * .6, 0, 1)[:, None] * .6
    col = tone * (1 + .035 * N.fbm(R, 16, p.seed)[:, None]) * (1 - red) + tone * [1.08, .70, .66] * red; old = np.clip((p.years - 35) / 40, 0, 1); col *= 1 - .10 * old * np.clip(N.at(R, 5, p.seed + 3) - .8, 0, 1)[:, None]
    for k, a in dict(col=col, rough=np.full(len(q), .50), deep=np.full(len(q), 1.), vrest=R).items(): head.eyes.set_attr(o.data, k, a)
    o.data.materials.append(skin); return o

def skirt(b, d, cloth, hide, metal):
    """A belt, and the skirt of the coat below it, in folds. A portrait ends above."""
    w = D.weights(); trunk = sum(w[k] for k in ("spine_01", "spine_02", "pelvis", "thigh_l", "thigh_r") if k in w) > .6; v = b.v[trunk]; n = 240; a = np.arange(n) * math.tau / n; dirs = np.stack([np.sin(a), -np.cos(a)], 1); c0 = np.array([0, v[np.abs(v[:, 2] - 1.04) < .03, 1].mean()])
    def ring(p, z, h): q = p[np.abs(p[:, 2] - z) < h][:, :2] - c0; r, g = np.linalg.norm(q, axis=1), np.arctan2(q[:, 0], -q[:, 1]); k = np.exp(-((g[None] - a[:, None] + np.pi) % math.tau - np.pi) ** 2 / .02) + 1e-12; return (k * r).sum(1) / k.sum(1)
    waist = ring(v, 1.04, .025); hip = np.maximum(ring(v, .90, .05), waist); coat = np.concatenate([q["p"] for q in d.parts if q["name"] == "coat"]); q = coat[:, :2] - c0; lim = np.interp(np.arctan2(q[:, 0], -q[:, 1]) % math.tau, np.r_[a, math.tau], np.r_[waist, waist[0]]); own = ring(coat[np.linalg.norm(q, axis=1) < lim * 1.30], 1.04, .02); W = np.maximum(own, waist + .010) + .006; W = np.maximum(W, D.nd.gaussian_filter1d(W, 9, mode="wrap")); rnd = np.random.default_rng(4); ph = np.cumsum(rnd.uniform(.6, 1.4, n)); ph *= math.tau * 15 / ph[-1]
    def sheet(name, rows, mat): P = np.stack([np.c_[c0 + dirs * r[:, None], np.full(n, z)] for z, r in rows]).reshape(-1, 3); q = np.array([(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(rows) - 1) for i in range(n)]); o = base.mesh(name, P, q); o.data.materials.append(mat); return o
    down = lambda z: (z, W * (1 - (t := min((1.03 - z) / .16, 1))) + (hip + .030) * t - .004 + .10 * max(0, .90 - z) + .016 * min((1.03 - z) / .20, 1) * np.sin(ph + 1.2 * math.sin(z * 3)))
    r = [sheet("skirt", [down(z) for z in np.linspace(1.045, .42, 60)], M.wool(color=cloth)), sheet("belt", [(z, W + g) for z, g in ((1.022, -.004), (1.021, .002), (1.024, .004), (1.066, .004), (1.069, .002), (1.068, -.004))], M.leather(color=hide))]
    y = c0[1] - W[0] - .006; f = T.badge("society", .050, .0040, 220, "round"); o = base.mesh("buckle", *T.place(f, np.array([0, y, 1.045]), np.array([0, -1., 0]))[:2]); [o.data.attributes.new("h", "FLOAT", "POINT").data.foreach_set("value", np.asarray(f[3], "f").ravel())]; o.data.materials.append(M.metal(color=metal, chased=True, rough=.24)); return r + [o]

# ------------------------------------------------------------ the whole person

_bend = head.bend
def bend(q, move):
    """The head turns, and what is held before the breast does not go with it."""
    q = np.asarray(q, float); k = (head.smooth(.19, .24, -q[:, 1]) * (1 - head.smooth(1.56, 1.60, q[:, 2])))[:, None]; return _bend(q, move) * (1 - k) + q * k
head.bend = bend

def person(w):
    p = people.clothe(people.make(w.color, w.seed, w.male, w.age, w.house, tone=w.skin), "politico"); p.name = w.name; p.wear.pop("beard", None); p.wear.pop("ornament", None); p.wear |= dict(hair=w.hair, tone=w.tone, **w.dress); p.hair = people.TONE[w.tone] if w.tone else p.hair
    for k, v in w.more.items(): p.wear.__setitem__(k, v) if k in ("beard", "ornament", "pal", "house", "hair_opt", "kind") else setattr(p, k, v)
    p.shape = {**p.shape, **w.shape}; p.pose = (0, w.turn, w.chin, w.lean); return p

def built(w):
    """All objects of somebody, standing at the origin."""
    key = STORE / f"hc_{w.name}_{hashlib.md5((repr(w) + pathlib.Path(__file__).read_text(encoding='utf-8').split('# ---- end of the makers')[0]).encode()).hexdigest()[:10]}.blend"
    if key.exists():
        with bpy.data.libraries.load(str(key)) as (src, dst): dst.objects = list(src.objects)
        r = [o for o in dst.objects if o]; [bpy.context.scene.collection.objects.link(o) for o in r]; return r
    STORE.mkdir(parents=True, exist_ok=True); ARMS.clear(); ARMS.update({s: h for s, h in (("l", w.l), ("r", w.r)) if h}); p = person(w); neutral = base.shape(head.face(p)); T_, f, _, mv = head.MOODS[w.mood]; head.MOODS["here"] = T_, f, w.gaze, (0, 0, 0); head.MIEN["here"] = head.MIEN[w.mood]
    d, extra = make.clothes(p, neutral); has = list(ARMS); ARMS.clear()
    for s in has: extra += cuff(d.fit.b, s, d, *w.cuff)
    if w.long: extra += skirt(d.fit.b, d, *w.long)
    extra += make.hairdo(p, neutral, [o for o in extra if o.type == "MESH"])
    for o in extra: m = np.array(o.matrix_world); q = make.places(o); make.put(o, q @ m[:3, :3].T + m[:3, 3]); o.parent = None; o.matrix_world = Matrix.Identity(4)
    under = make.shade(p, neutral, extra); under = under and (under[0] * w.root, under[1]); h = head.build(p, "here", dress=d, under=under); head.pose(h); go = make.follow(h); own = {o.name for o in d.objects}
    for o in extra: q = make.places(o); make.put(o, head.bend(go(q) if o.type == "CURVES" and o.name not in own else q, h.move))
    r = extra + list(h.objs) + [bare(d.fit.b, s, p, h.skin.data.materials[0]) for s in has]; [o.__setitem__("wet", 1) for o in h.objs if o.name.startswith(("tears", "line"))]; bpy.data.libraries.write(str(key), set(r), fake_user=True, compress=True); return r

def spot_(x, y, z=0, yaw=0, size=1, bow=0):
    """Where somebody stands. bow: how far the whole body leans to the front, from the hips."""
    return Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(size, 4) @ Matrix.Translation((0, 0, .95)) @ Matrix.Rotation(math.radians(bow), 4, "X") @ Matrix.Translation((0, 0, -.95))
def stand(w, *a, **k):
    r = built(w); m = spot_(*a, **k)
    for o in r: o.matrix_world = m
    return r, lambda q: np.array(m @ Vector(q))
# ---- end of the makers

def eye(S, at, to, wide, focus=None, stop=2.8):
    """The camera, and how far away it is sharp."""
    c = bpy.data.cameras.new("c"); c.sensor_width = 36; c.lens = 18 / math.tan(math.radians(wide) / 2); o = bpy.data.objects.new("c", c); S.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); S.camera = o; c.clip_end = 2000; c.clip_start = .05
    if focus is not None: c.dof.use_dof = True; c.dof.focus_distance = (Vector(focus) - Vector(at)).length; c.dof.aperture_fstop = stop
    S.cycles_curves.shape = "RIBBONS"; return o

def only(lamp, objs):
    """This lamp falls on these objects alone."""
    c = bpy.data.collections.new("only"); [c.objects.link(o) for o in objs]; lamp.light_linking.receiver_collection = c; return lamp

def nape(objs):
    """From behind, where no portrait looks, the seam of a collar dips deep at the nape and the collar with it, like a neckline cut out in a V. Here its upper edge goes on as high as at the sides, and leans to the neck."""
    get = lambda o: np.array([v.co for v in o.data.vertices]); own = [o for o in objs if o.type == "MESH" and o.name.split(".")[0] in ("collar", "collar inside", "collar edge", "collar piping")]; p = get(next(o for o in own if o.name.split(".")[0] == "collar")); c = (p[:, :2].max(0) + p[:, :2].min(0)) / 2; at = lambda q: np.degrees(np.arctan2(q[:, 0] - c[0], q[:, 1] - c[1]))
    g = np.arange(-75, 76, 1.5); a = at(p); near = [p[np.abs(a - t) < 1.6, 2] for t in g]; lo, hi = np.array([z.min() for z in near]), np.array([z.max() for z in near]); up = np.maximum(np.interp(g, [-75, 75], hi[[0, -1]]) - .010 * np.cos(np.radians(g * 1.2)) - hi, 0)
    for o in own:
        q = get(o); a = at(q); k = np.clip((q[:, 2] - np.interp(a, g, lo)) / np.interp(a, g, hi - lo), 0, 1) * np.interp(a, g, up, 0, 0); r = q[:, :2] - c; q[:, 2] += k; q[:, :2] -= r / np.linalg.norm(r, axis=1, keepdims=True) * k[:, None] * .22; o.data.vertices.foreach_set("co", q.ravel()); o.data.update()

def lined(objs):
    """A cape folds over at the nape and shows its dark lining there. On these it is of the cloth of the cape."""
    cloth = next(o for o in objs if o.name.split(".")[0] == "cape").data.materials[0]; [o.data.materials.__setitem__(0, cloth) for o in objs if o.name.startswith("cape inside")]

def bribe(S, area):
    """A Gold holds out a chest, seen over the shoulder of whoever takes it. In all these stories that is a Gold too. Gives back where the chest is, and how it is turned."""
    turn = math.radians(18); hold = lambda m: Hand((m * .178, -.306, 1.166), (-m * .42, -1, .0), (-m * .45, 0, 1), 14, 0, (.55, .55, -1), 2)
    giver = Who("giver", "gold", 9102, True, 47, 2, "slick", "ash_gold", dict(dress="uniform", dress_opt=dict(cut="guard")), hold(1), hold(-1), turn=10, chin=-3, lean=2, gaze=(12, -2), cuff=("#1b1b1f", "gold"), long=("#17161a", "#2a1812", "gold"))
    taker = Who("taker", "gold", 9203, False, 52, 1, "chignon", "gray_blond", dict(dress="uniform", dress_opt=dict(cut="night", boards=False), pal=dict(cloth="#4a5666", lining="#20262e", accent="#c9b98a", trim="gold")), None, Hand((-.04, -.46, 1.477), (.50, -.88, -.20), (0, -.15, -1), 18, 0, (.8, .2, -.6), 2), turn=-10, chin=-7, gaze=(0, -10), cuff=("#46525f", "gold"), root=.3, more=dict(hair_opt=dict(loose=False, gray=.22)))          # no loose strand at the temple: against the light it looks like a tusk
    a, at = stand(giver, -.10, 0, 0, 18, 1.03); b, _ = stand(taker, .46, -.772, -.012, 225, .97); nape(b); [setattr(o, "hide_render", True) for o in b if o.name.startswith("scalp")]; [o.data.vertices.foreach_set("co", np.where((q := np.array([v.co for v in o.data.vertices]))[:, 2:] < 1.25, q + [0, .05, 0], q).ravel()) for o in a if o.name.startswith("flap piping")]; wet = [o for o in a if o.get("wet")]
    # The shade under the hair of the portraits is a dark stain behind an ear that is seen from the side. The end of the piping would hang out below the chest like a thread. The headline of the HC covers the lower third and the presenter the left one: what the picture is about lies above and beside them.
    eye(S, (.20, -2.75, 1.60), (.02, 0, 1.375), 36, at((0, -.12, 1.62)), 3.2)
    x, y, z = at((0, -.40, 1.215)); f = at((0, -.12, 1.62)); area((x, y - .02, z + .20), f, .10, .22, "ffbe78", .8); area(f + [-1.2, -.8, .5], f, .45, .45, "ffdcb8", 1.9); only(area(f + [.5, -1.5, .5], f, .6, .6, "ffe9d0", 12), wet)
    return (x, y, z), turn

def kneel(S, area):
    """Somebody without a name kneels, and whoever takes the oath lays both hands on the bowed head."""
    low = spot_(-.35, 16.36, -.47, 72, 1.0, 12); high = spot_(.36, 16.44, 0, -76, 1.06); at = lambda q: high.inverted() @ (low @ Vector(q)); turn = (high.inverted() @ low).to_3x3()
    def lay(m):
        """The hand of the side m on the crown, the fingers towards the back of the head."""
        c = np.array(at((0, -.030, 1.650))); d = unit(np.array([m * .42, .30, .92])); w = c + d * .122 + np.array([0, .085, .012]); return Hand(tuple(w.round(4)), (-m * .10, -1, -.18), tuple((-d).round(4)), 13, 0, (.55, .45, -1), 3)
    one = Who("kneeler", "gold", 9310, True, 25, 2, "swept", "honey", dict(dress="rimcoat", dress_opt=dict(scarf=False), pal=dict(cloth="#55524a", lining="#2a2723", accent="#6b6558", trim="iron", hide="#33271c")), turn=0, chin=-14, lean=0, gaze=(0, -24), mood="loyal", long=("#55524a", "#33271c", "iron"))
    lord = Who("lord", "gold", 9320, True, 52, 5, "coils", "bronze", dict(dress="uniform", dress_opt=dict(cut="court"), pal=dict(cloth="#d8d1c2", lining="#5a1420", accent="#7a1a26", trim="gold")), lay(1), lay(-1), turn=3, chin=-15, gaze=(0, -30), mood="loyal", cuff=("#d8d1c2", "gold"), long=("#d8d1c2", "#2a1812", "gold"), more=dict(beard="short_full"))
    a = built(one); b = built(lord); [o.__setattr__("matrix_world", low) for o in a]; [o.__setattr__("matrix_world", high) for o in b]; f = np.array(high @ Vector((0, -.12, 1.62))); g = np.array(low @ Vector((0, -.12, 1.62)))
    eye(S, (-.55, 12.32, .95), (-.03, 16.4, 1.225), 37.4, f, 1.0)
    for q in (area((-2.1, 14.9, 2.2), (.1, 16.4, 1.5), .6, .6, "ffe2c0", 62), area((1.8, 14.0, 1.2), (0, 16.4, 1.2), 1.2, 1.2, "a9bcec", 9), area((1.9, 19.0, 3.0), (.2, 16.4, 1.5), .9, .9, "ffc07a", 170), area((-1.9, 18.8, 2.4), (-.2, 16.4, 1.1), .8, .8, "ffc88c", 80)): q.visible_glossy = False; only(q, a + b)          # the guards behind them stay dark
    only(area(f + [-1.2, -1.2, .3], f, .5, .5, "ffe9d0", 9), [o for o in a + b if o.get("wet")])

def oath(S, area):
    """The last ones of a full hall, seen from behind over their shoulders: one of them swears, and far in front of them is the throne.
    He stands on the right: on the left the presenter of the HC would hide him, and his hand would look like hers."""
    suit = lambda cloth, plate, side="l": dict(dress="caped", dress_opt=dict(under="armor", side=side), pal=dict(cloth=cloth, lining="#17161a", accent=cloth, trim="gold", plate=plate, second="#2a282c"))
    who = [Who("swears", "gold", 9440, True, 31, 2, "swept", "ash_gold", dict(dress="uniform", dress_opt=dict(cut="night", boards=False), pal=dict(cloth="#1d1c22", lining="#5a1420", accent="#7a1a26", trim="gold")), None, Hand((-.345, -.13, 1.70), (.03, -.10, 1), (0, -1, -.08), 4, 0, (1, .15, -.8), 2)),
        Who("sworn_b", "gold", 9420, False, 29, 1, "chignon", "honey", suit("#22365e", "#8f939c", "r"), turn=-9, chin=2, root=.5, more=dict(hair_opt=dict(loose=False))), Who("sworn_c", "gold", 9430, True, 44, 5, "cropped", "dark_brown", suit("#cfc6b4", "#5c4526"), turn=-5, chin=3), Who("sworn_a", "gold", 9410, True, 33, 2, "slick", "bronze", suit("#6e1c22", "#2a2a31"), turn=7, chin=2)]
    got = [stand(w, x, y, 0, yaw, z)[0] for w, (x, y, yaw, z) in zip(who, ((.395, -6.35, 181, 1.05), (-.47, -6.45, 187, 1.0), (1.50, -5.0, 176, 1.05), (-1.30, -5.0, 184, 1.06)))]; al = sum(got, []); nape(got[0]); [lined(o) for o in got[1:]]
    eye(S, (.10, -8.4, 1.66), (-.02, 27, 4.75), 47, (.1, -6.4, 1.7), 6.3)
    for q in (area((-3.6, -8.6, 3.4), (0, -5.6, 1.6), 1.2, 1.2, "b4c4ec", 45), area((.4, -3.0, 3.6), (0, -6, 1.6), 1.6, 1.6, "ffc88c", 130)): q.visible_glossy = False; only(q, al)
