"""A whole head from a small record.

    p = head.Person(male=True, age=50, seed=7, color="gold", ...)       # everything else has sensible values
    h = head.build(p, "loyal")                                          # into the open scene: skin, eyes, lashes, brows
    h.marks, h.co, h.body                                               # as from base.load, but with the mood on: hair and clothes fit themselves to h.neutral
    head.pose(h, objects)                                               # last step: turns head and shoulders, all objects together
"""
import dataclasses, hashlib, math, os, pickle
from dataclasses import dataclass, field
import bpy, numpy as np
import base, finemesh, skin, eyes
from base import merge, way, macro
from skin import Noise, lin, smooth

@dataclass
class Person:
    name: str = "someone"; color: str = "gold"; house: str = ""; male: bool = True; age: int = 35; seed: int = 1
    people: dict = field(default_factory=lambda: {"caucasian": 1.}); muscle: float = .6; weight: float = .45; height: float = .6; noble: float = .7     # noble: how regular the face is. 1 = carved, 0 = as life made it
    bone: float = .5                                    # 0 fine, 1 massive: brow, jaw, cheekbones, neck
    shape: dict = field(default_factory=dict)           # more targets by hand, {"nose-hump": .6} in the short form of base.way or full names
    folds: dict = field(default_factory=dict)           # strength of single folds on top of what age brings
    skin: str = "#d9a27c"; hair: str = "#c79a4a"; iris: tuple = ("#f2c14a", "#b97a16", "#4a2a08"); lips: str = ""; eyewhite: str = ""
    flush: float = .7; weather: float = 0.; tired: float = 0.; pale: float = .3; freckles: float = 0.; stubble: float = .15; dry: float = 0.; flawless: bool = False
    bright: float = 1.; glint: float = 0.; glow: float = .015                # metal in the iris (Golds), light of its own so that the Color reads
    lash: float = 1.; lash_color: tuple = (.02, .012, .008); brow: float = 1.; brow_wide: float = 1.; brow_long: float = 1.; brow_lift: float = 1.; brow_z: float = 0.; arch: float = .5; brow_hex: str = ""; brow_form: tuple = (); brow_up: float = 0.      # brow_form: heights of the five points of eyes.BROW, brow_up: how much higher the left one stands, in mm
    scar: bool = False; cuts: tuple = ()                # cuts: more scars as lists of points like skin.SCAR
    ink: object = None                                  # function (Sheet, Person) that draws on the skin
    ink_color: str = "#22303a"; ink_glow: str = ""; ink_alpha: float = .8; ink_power: float = 2.2
    studs: tuple = ()                                   # implants: (longitude, latitude, size in mm) on the skull
    wear: dict = field(default_factory=dict)            # hair, tone, beard, beard_tone, ornament, kind, hair_opt, dress, house, pal, dress_opt: see hair.dress_hair and dress.tailor
    close: float = 1.                                   # how near the painter stands: under 1 the person fills the picture
    valet: float = 10.                                  # light that only the clothes see: more for black, little for white
    frame: tuple = (640, 768)                           # width and height of the picture
    turn: int = 0                                       # number of the try: another face for the same person, see face()
    first: dict = None                                  # the shape of try 0, the tries keep away from it
    pose: tuple = (0, 0, 0, 0)                          # degrees: shoulders turned, head turned (+ = towards the right edge of the picture), chin up, head leaning
    @property
    def years(s):
        """How old somebody looks. Golds are bred to keep their faces: the years only show from fifty on."""
        return float(np.interp(s.age, [20, 35, 50, 60, 75, 90], [21, 27, 44, 57, 72, 84])) if s.color == "gold" else s.age
    @property
    def bred(s):
        """The young Golds and the Pinks, made by artists. The House Telemanus wants bears."""
        return s.color == "pink" or s.color == "gold" and s.age < 45 and s.house != "telemanus"
    @property
    def brow_color(s):
        c = lin(s.brow_hex or s.hair); y, k = float(c @ [.3, .59, .11]), float(lin(s.skin) @ [.3, .59, .11]); c = c if s.brow_hex else c * min(1, 1.1 * k / y)      # never lighter than the face
        return tuple(c * np.interp(y, [.02, .10, .30, .60], [.55, .42, .40, .42]) * [1, .94, .90] + [.006, .004, .003])      # the tone of the hair, a little darker

# ------------------------------------------------------------ the shape of a face

# What varies from person to person: target (short form), spread, middle for men, middle for women. noble shrinks the spread.
VARY = [("nose-scale-vert", .35, .1, 0), ("nose-hump", .45, .15, -.1), ("nose-point-width", .35, 0, -.15), ("nose-point", .35, 0, .15), ("nose-width1", .3, 0, -.2), ("nose-width2", .4, 0, -.1), ("nose-width3", .4, 0, -.15), ("nose-curve", .3, .1, -.15), ("nose-base", .3, 0, .1), ("nose-volume", .3, 0, -.15),
        ("nose-greek", .3, .1, 0), ("nose-scale-depth", .25, .1, 0), ("nose-flaring", .3, 0, 0), ("nose-nostrils-width", .3, 0, -.1), ("nose-septumangle", .3, 0, 0), ("chin-height", .24, 0, 0), ("chin-width", .35, .15, -.15), ("chin-prominent", .35, .2, 0), ("chin-prognathism", .2, .05, 0), ("chin-bones", .4, .25, 0), ("chin-cleft", .3, .1, 0), ("chin-jaw-drop", .25, 0, 0),
        ("cheek-bones", .35, .2, .35), ("cheek-inner", .35, -.1, -.1), ("cheek-volume", .35, -.2, -.05), ("cheek-trans", .25, .1, .2), ("mouth-scale-horiz", .35, .1, 0), ("mouth-upperlip-height", .35, -.15, .2), ("mouth-lowerlip-height", .3, -.05, .2), ("mouth-upperlip-volume", .35, -.15, .2), ("mouth-lowerlip-volume", .3, 0, .2), ("mouth-cupidsbow", .4, 0, .3),
        ("mouth-angles", .25, -.1, .05), ("mouth-trans", .25, 0, 0), ("mouth-philtrum-volume", .3, 0, 0), ("mouth-scale-depth", .25, 0, 0), ("eye-height1", .22, -.02, .0), ("eye-height2", .25, -.02, .05), ("eye-height3", .22, -.02, .0), ("eye-corner1", .35, .0, .2), ("eye-corner2", .3, 0, 0), ("eye-push1", .25, 0, 0), ("eye-push2", .25, 0, 0), ("eye-trans", .2, 0, 0),
        ("eye-eyefold", .35, -.25, .05), ("eye-eyefold-angle", .35, .0, .1), ("eye-bag", .3, 0, -.15), ("eyebrows-trans", .35, -.3, .1), ("eyebrows-angle", .16, 0, .05), ("forehead-scale-vert", .25, 0, 0), ("forehead-temple", .3, -.1, 0), ("forehead-nubian", .25, 0, 0), ("head-scale-horiz", .25, 0, -.05), ("head-scale-depth", .25, .1, 0), ("head-fat", .15, -.05, 0), ("head-angle", .2, 0, 0),
        ("ear-scale", .25, -.15, -.25), ("ear-wing", .35, -.35, -.35), ("ear-lobe", .3, 0, 0), ("ear-rot", .25, .15, .1), ("neck-scale-depth", .2, 0, 0)]
OPPOSITE = dict(up="down", down="up", incr="decr", decr="incr", forward="backward", backward="forward")
FORMS = ["head-oval", "head-rectangular", "head-square", "head-diamond", "head-invertedtriangular", "head-triangular", "head-round"]
CROOKED = ["asym-brown-1", "asym-brown-2", "asym-cheek-1", "asym-cheek-2", "asym-eye-1", "asym-eye-3", "asym-eye-5", "asym-eye-7", "asym-jaw-1", "asym-jaw-2", "asym-jaw-3", "asym-mouth-1", "asym-mouth-2", "asym-nose-1", "asym-nose-2", "asym-nose-3", "asym-temple-1", "asym-top-1"]

def pair(name, w):
    """The short form, or a full target name."""
    try: return way(name, w)
    except KeyError: return {f"{s}-{name}": w for s in "lr"} if "l-" + name in base._index() else {name: w}

# How far one feature may go from the middle when everything that pulls at it is added up: people, House, kind of nose, chance (down, up). Every target is lovely at .5 and the mesh breaks beyond 1, and three
# small wishes for the same nose were enough to get there. The curve is soft: small wishes come true as they are, large ones end at the limit.
REACH = {"nose-scale-vert": (.50, .50), "nose-hump": (.50, .70), "nose-point": (.40, .42), "nose-point-width": (.45, .60), "nose-width1": (.45, .60), "nose-width2": (.45, .65), "nose-width3": (.40, .65), "nose-curve": (.45, .50), "nose-base": (.45, .45), "nose-volume": (.40, .60), "nose-scale-depth": (.35, .60), "nose-greek": (.40, .60), "nose-flaring": (.35, .45), "nose-nostrils-width": (.35, .40), "nose-septumangle": (.40, .40),
         "mouth-angles": (.18, .25), "mouth-upperlip-height": (.50, .30), "mouth-lowerlip-height": (.50, .40), "mouth-upperlip-volume": (.60, .45), "mouth-lowerlip-volume": (.55, .50), "mouth-cupidsbow": (.45, .50), "mouth-philtrum-volume": (.30, .40), "mouth-trans": (.45, .45), "mouth-scale-horiz": (.30, .65), "mouth-scale-depth": (.40, .45),
         "cheek-bones": (.50, .48), "cheek-volume": (.60, .42), "cheek-inner": (.45, .50), "cheek-trans": (.45, .45), "chin-height": (.75, .25), "chin-width": (.60, .75), "chin-bones": (.70, .75), "chin-prominent": (.35, .65), "chin-cleft": (.30, .60), "chin-prognathism": (.25, .30), "chin-jaw-drop": (.40, .40), "chin-triangle": (.40, .45),
         "eye-scale": (.30, .78), "eye-height1": (.45, .10), "eye-height2": (.45, .12), "eye-height3": (.45, .14), "eye-corner1": (.45, .60), "eye-corner2": (.45, .45), "eye-push1": (.40, .40), "eye-push2": (.40, .40), "eye-trans": (.35, .35), "eye-trans-in": (.40, .40), "eye-bag": (.50, .50), "eyebrows-trans": (.60, .60), "eyebrows-trans-forward": (.50, .75), "eyebrows-angle": (.28, .28),
         "forehead-scale-vert": (.50, .30), "forehead-nubian": (.35, .40), "forehead-temple": (.45, .45), "head-scale-horiz": (.80, .50), "head-scale-vert": (.40, .40), "head-scale-depth": (.55, .55), "head-fat": (.45, .40), "head-angle": (.35, .35), "neck-scale-horiz": (.90, .80), "neck-scale-vert": (.30, .30), "own-crown": (.90, .50)}
# And how loud a part of the face may be as a whole: the length of all its wishes together, each measured by its own reach. A nose may be long or broken or broad, not everything at once.
LOUD = {"nose": 1.45, "mouth": 1.30, "cheek": 1.05, "chin": 1.35, "eye": 1.40, "eyebrows": 1.1, "forehead": 1.0, "head": 1.15}
ENDS = (("incr", "decr"), ("up", "down"), ("in", "out"), ("forward", "backward"), ("convex", "concave"))
def nets(T):
    """What is left of the pairs when up and down are added: {(name, end of the plus side, end of the minus side): weight}, and everything that has no other side."""
    net, rest = {}, {}
    for k, v in T.items():
        n, _, e = k.rpartition("-"); q = None if k.startswith(("universal", "asym", "expression")) else next(((a, b) for a, b in ENDS if e in (a, b)), None)
        if q is None: rest[k] = rest.get(k, 0) + v
        else: net[n, *q] = net.get((n, *q), 0) + (v if e == q[0] else -v)
    return net, rest
def plain(n): return n[2:] if n[:2] in ("l-", "r-") else n
BRED = {"nose-width1": (1, .6), "nose-width2": (1, .45), "nose-width3": (1, .35), "nose-point-width": (1, .4), "nose-flaring": (1, .5), "nose-nostrils-width": (1, .5), "nose-volume": (1, .5), "nose-scale-vert": (.55, .8), "nose-septumangle": (.6, .6)}      # Golds and Pinks have no flat, short or broad noses: what is left of the REACH
def calm(T, soft=True, big=False, bred=False):
    """Nobody is a caricature: every feature stays within its REACH, every part of the face within its LOUD. soft=False only cuts off what stands over the limit."""
    net, rest = nets(T); size = {}; rest.update({k: float(np.clip(rest[k], -REACH[k][0], REACH[k][1])) for k in rest if k in REACH}); much = lambda n: 1.18 if big and n.startswith(("chin", "neck", "head", "eyebrows")) else 1.
    for k, v in net.items():
        n = plain(k[0]); lo, hi = np.array(REACH.get(n, (.65, .65))) * (BRED.get(n, 1) if bred else 1)
        if n.startswith("torso"): continue
        m = (hi if v > 0 else lo) * much(n); net[k] = v = m * np.tanh(v / m) if soft else float(np.clip(v, -m, m)); size.setdefault((k[0][:2] if k[0] != n else "", n.split("-")[0]), {})[k] = v / m
    if soft:
        for (_, part), w in size.items():
            e = sum(x * x for x in w.values()) ** .5; c = LOUD.get(part)
            if c and e > .6 * c: c *= 1.12 if big else 1.; t = .6 * c + .4 * c * np.tanh((e - .6 * c) / (.4 * c)); [net.__setitem__(k, net[k] * t / e) for k in w]
        f = [n for n in rest if n in FORMS]; e = sum(rest[n] for n in f)
        if e > .55: rest.update({n: rest[n] * .55 / e for n in f})
    return {**rest, **{f"{n}-{a if v > 0 else b}": float(abs(v)) for (n, a, b), v in net.items() if v}}

# Six tries that chance alone deals look like brothers: 58 small wishes mostly cancel each other out. So the tries are sent into six corners as far apart as it goes, in the five directions
# in which a face changes most to the eye. Every single feature only moves a little for it, all of them towards the same corner.
FAR = 9.0, 8.5                                          # how far from the middle, in mm over the whole face: people of the crowd, and Golds, Pinks
_views = {}
def views(male):
    """What a weight of 1 of a feature does to the face in the five main directions, in mm: function (name of the feature) -> 5 numbers."""
    if male not in _views:
        mid = macro(float(male), 32, None, .5, .5, .5, .7); v = base.shape(mid); on = np.flatnonzero((base.raw()[0][:base.BODY, 2] > .640) & (base.raw()[0][:base.BODY, 1] < -.095)); eye = lambda v: v[np.r_[base.group("helper-l-eye"), base.group("helper-r-eye")]].mean(0); done = {}
        see = v[on]; heavy = lambda c, r: np.exp(-np.minimum(np.linalg.norm((see - c)[:, ::2], axis=1), np.linalg.norm((see * [-1, 1, 1] - c)[:, ::2], axis=1)) ** 2 / r ** 2); w = (1 + 1.6 * heavy(v[base.group("helper-l-eye")].mean(0), .020) + 1. * heavy(v[base.MARKS["mouth"]], .026) + .7 * heavy(v[base.MARKS["nose_tip"]], .016))[:, None]      # what one looks at in a face: eyes, mouth, nose
        def move(n):
            if n not in done: q = base.shape(merge(mid, pair(n, .3))); done[n] = (w * ((q[on] - eye(q)) - (v[on] - eye(v)))).ravel() / .3 * 1000 / len(on) ** .5
            return done[n]
        A = np.stack([move(n) * s for n, s, *_ in VARY]); D = np.linalg.svd(A, full_matrices=False)[2][:5]; _views[male] = lambda n: D @ move(n)
    return _views[male]
def corner(p, dice, wide):
    """The dice of a try, pushed towards the corner of its number. Corner 0 is where the first try stands."""
    see = views(p.male); s = np.array([v[1] * wide * (not v[0].startswith(("neck", "ear"))) for v in VARY]); A = np.stack([see(v[0]) for v in VARY], 1) * s; at = lambda d, shape: A @ np.asarray(d) + sum((see(n) * w for n, w in shape.items() if n not in ("own-crown",)), np.zeros(5))
    r = np.random.default_rng(p.seed * 7919 + 13); d0 = [r.normal(0, 1) for _ in VARY]; q = np.random.default_rng((p.seed, 977)); B = q.normal(0, 1, (5, 5)); B[:, 0] = at(d0, p.first or {}); B = np.linalg.qr(B)[0] * np.sign(B[:, 0] @ np.linalg.qr(B)[0][:, 0])
    X = np.eye(6) - 1 / 6; X = X @ np.linalg.svd(X)[2][:5].T; X /= np.linalg.norm(X, axis=1)[:, None]; H = np.linalg.qr(np.c_[X[0], np.eye(5)[:, :4]])[0]; H *= np.sign(H[:, 0] @ X[0]); goal = B @ (H.T @ X[p.turn % 6]) * FAR[p.color in ("gold", "pink")]
    return list(np.asarray(dice) + A.T @ np.linalg.solve(A @ A.T + .02 * np.trace(A @ A.T) / 5 * np.eye(5), goal - at(dice, p.shape)))

def face(p):
    """All targets of a person without a mood. p.turn is the number of the try: another throw of the dice for the face, but the neck, which the collars are made for, stays."""
    r = np.random.default_rng(p.seed * 7919 + 13); q = np.random.default_rng((p.seed * 7919 + 13, p.turn)) if p.turn else r; out = [macro(1. if p.male else 0., p.years if p.male else min(p.years, 27 + (p.years - 27) * .55), p.people, p.muscle, p.weight, p.height, .5 + .45 * p.noble)]; wide = .84 - .40 * p.noble
    dice = [r.normal(0, 1) for _ in VARY]; dice = [d if n.startswith("neck") else q.normal(0, 1) for d, (n, *_) in zip(dice, VARY)] if p.turn else dice
    if p.turn: dice = corner(p, dice, wide)
    for d, (n, s, m, f) in zip(dice, VARY): out.append(pair(n, float(np.clip((m if p.male else f) * .7 + d * s * wide, -.8, .8))))
    r = q; forms = r.dirichlet(np.ones(len(FORMS)) * .45) * np.array([1, 1.1, .9, .7, 1, .6 * (1 - p.noble), .5 * (1 - p.noble)]) * .45; out.append(dict(zip(FORMS, map(float, forms))))
    b = p.bone - .5; out += [pair("chin-bones", b * .9), pair("chin-width", b * .5), pair("cheek-bones", b * .4), pair("neck-scale-horiz", b * 1.1), pair("neck-scale-depth", b * .8), pair("head-scale-horiz", -b * .1), pair("nose-width1", b * .4), pair("forehead-nubian", -b * .5), pair("torso-scale-horiz", b * .9)]
    out += [pair("eye-scale", .36 if p.male else .54), pair("eye-height2", .02 if p.male else .04), pair("eye-height3", .0 if p.male else .04), pair("neck-scale-vert", -.05 if p.male else .1), pair("neck-scale-horiz", -.28 if p.male and p.color == "gold" else 0.), pair("ear-trans", 0.0)]
    for n in r.choice(CROOKED, 5, replace=False): out.append({f"{n}-{r.choice(['l', 'r'])}": float(r.uniform(.05, .28) * (1.2 - p.noble) * (.45 if p.color == "gold" else 1))})
    out += [pair(n, w) for n, w in p.shape.items()]; big = p.color == "obsidian" or p.house == "telemanus"; T = merge(calm(merge(*out), big=big, bred=p.bred), {"own-round": .55, "own-lids": .55 if p.male else .7}); return proportion(p, T)

# What a painter measures with the thumb: parts of the height of the head from chin to crown. (women from, to, men from, to, lever that moves it)
RATIO = dict(eyes=(.482, .516, .494, .530, "own-crown"), width=(.628, .692, .630, .735, "head-scale-horiz"), chin=(.162, .203, .166, .208, "chin-height"), lips=(.047, .074, .047, .074, "mouth-trans-up"), mouth=(.134, .180, .143, .215, "mouth-scale-horiz"), jaw=(.405, .475, .455, .555, "chin-bones"), neck=(.415, .485, .530, .680, "neck-scale-horiz"))
def ratios(T):
    v, M = base.shape(T), base.MARKS; c = v[M["chin"], 2]; h = v[:base.BODY, 2].max() - c; x = lambda n: 2 * abs(v[M[n], 0]) / h; z = lambda i: (v[i, 2].mean() - c) / h; m = z([M["mouth"]])
    return np.array([z(base.group("helper-l-eye")), x("skull_side_l"), m, z([M["nose_base"]]) - m, x("mouth_l"), x("jaw_l"), x("neck_side_l")])
_kept = {}
def proportion(p, T):
    """Pulls a face that chance made too tall, too narrow or too long back into what is human, softly: inside the limits everybody keeps what they have."""
    key = repr((sorted(T.items()), p.bred)); big = p.color == "obsidian" or p.house == "telemanus"
    if key not in _kept:
        R = [(r[0], r[1]) if not p.male else (r[2], r[3] * (1.12 if big and k in ("neck", "jaw") else 1)) for k, r in RATIO.items()]; L = [r[4] for r in RATIO.values()]; T = dict(T)
        for _ in range(3):
            q = ratios(T); want = []
            for a, (lo, hi) in zip(q, R): mid, half = (lo + hi) / 2, (hi - lo) / 2; want.append(mid + half * np.tanh((a - mid) / half * .9))
            J = np.stack([(ratios(merge(T, pair(n, .25))) - q) / .25 for n in L], 1); w = np.linalg.lstsq(np.vstack([J, .02 * np.eye(len(L))]), np.r_[np.array(want) - q, np.zeros(len(L))], rcond=None)[0]; T = calm(merge(T, *[pair(n, float(np.clip(x, -.8, .8))) for n, x in zip(L, w)]), False, big, p.bred)      # not at any price: a lever stops where the feature it moves would break
        for k, v in ("chin-bones-decr", .6), ("chin-cleft-incr", .15 if p.house != "bellona" else .45): T[k] = min(T.get(k, 0), v)      # deeper, and the chin casts a ragged shadow on itself
        _kept[key] = T
    return dict(_kept[key])

# ------------------------------------------------------------ moods

SSS = "BURLEY"       # the random walks lose the red light inside lips and lids, and take twice the time
E = "expression/units/caucasian/"
def units(**k): return {E + n.replace("_", "-"): w for n, w in k.items()}
MOODS = {
    # targets, folds that come with it, gaze (degrees: side, up), how the head moves (turn, chin, lean)
    "loyal": (units(mouth_corner_puller=.40, eyebrows_left_up=.22, eyebrows_right_up=.22, eyebrows_left_inner_up=.10, eyebrows_right_inner_up=.10) | pair("mouth-angles", .09), dict(glabella=-.8, root=-.3, nose=-.1, mouth=-.3), (0, -2), (0, 1.5, 0)),
    "doubtful": (units(eyebrows_left_extern_up=.65, eyebrows_left_up=.55, eyebrows_right_down=.30, eye_right_slit=.28, eye_left_slit=.05, mouth_compression=.32, mouth_depression=.09, nose_right_elevation=.08), dict(glabella=.35, brow1=.35, brow2=.3), (13, -2), (-7, .5, -2.5)),
    "hostile": (units(eyebrows_left_down=.85, eyebrows_right_down=.85, eye_left_slit=.12, eye_right_slit=.12, nose_compression=.35, nose_left_dilatation=.5, nose_right_dilatation=.5, nose_left_elevation=.18, nose_right_elevation=.18, mouth_compression=.50, mouth_depression=.26, neck_platysma=.15) | pair("mouth-angles", -.16), dict(glabella=1.0, root=.7, nose=.35, chin=.35), (0, -3.5), (2, -3.2, 0)),
}

BEARDED = units(mouth_corner_puller=.38, eye_left_slit=.10, eye_right_slit=.10, eyebrows_left_up=.12, eyebrows_right_up=.12)      # a beard hides the corners of the mouth: whoever smiles under one has to smile more
# What the mood does to the drawing of the brows: (how far they go towards the soft ones, mm for each of the five points of eyes.BROW from the nose outwards)
SOFT = (745.6, 748.2, 749.9, 749.2, 744.6)
MIEN = {"loyal": (.45, (.9, .8, .5, .2, 0)), "doubtful": (.35, (.3, .2, 0, 0, 0)), "hostile": (0, (-1.3, -.8, 0, .5, .4))}
def mien(p, mood):
    t, d = MIEN[mood]; return dataclasses.replace(p, brow_form=tuple(a * (1 - t) + b * t + c for a, b, c in zip(p.brow_form, SOFT, d)), brow_up=p.brow_up * (1 - t)) if p.brow_form else p

# ------------------------------------------------------------ building

class Head:
    """What build() gives back: objs (all parts), skin (the fine mesh object), fine (co, nor), neutral and mood bodies with marks."""
    sheet = None

_map = {}
def fine_map(level=3):
    if level not in _map:                                                                  # two seconds of work, the same for everybody: kept on the disk
        d = os.path.dirname(os.path.abspath(__file__)); f = f"{base.CACHE.as_posix()}/map{level}_{hashlib.md5(b''.join(open(os.path.join(d, n), 'rb').read() for n in ('skin.py', 'finemesh.py', 'base.py'))).hexdigest()[:10]}.pickle"
        try: _map[level] = pickle.load(open(f, "rb"))
        except (OSError, EOFError, pickle.PickleError, AttributeError): m = _map[level] = skin.Map(finemesh.Fine(level)); eyes.flip_index(m); os.makedirs(os.path.dirname(f), exist_ok=True); pickle.dump(m, open(f"{f}.{os.getpid()}", "wb"), 4); os.replace(f"{f}.{os.getpid()}", f)
    return _map[level]

def build(p, mood="loyal", level=3, dress=None, under=None):
    """under: (weight, color) of the skin below the hair. dress: what dress.tailor() gave for the calm body; the arms go down and the skin under the cloth goes away."""
    T, more, gaze, move = MOODS[mood]; T = merge(T, BEARDED) if mood == "loyal" and p.wear.get("beard") not in (None, "stubble") else T; h = Head(); p = mien(p, mood); h.person, h.mood = p, mood; bare = face(p); h.neutral = base.shape(bare); co = base.shape(merge(bare, T))
    # The common size is measured on the calm face, so that a mood never makes the whole head grow.
    h.co = co; h.marks = base.marks(h.neutral); m = fine_map(level); h.map = m; P = m.fine(co); F = m.fine.F
    if dress is not None: P = P + m.fine(np.asarray(dress.fit.b.v)[:base.BODY] - h.neutral[:base.BODY])
    N = finemesh.normals(P, F); s = p.seed * 101
    old = np.clip((p.years * .4 + p.age * .6 - 26) / 41, 0, 1.15); base_folds = dict(brow=.10 + .9 * old ** 1.2, glabella=.75 * old, root=.4 * old, crow=1.05 * old ** 1.1, under=.95 * old, tear=.25 + .6 * old, nose=.18 + .62 * old, mouth=.62 * old ** 1.5, chin=.48 + .25 * old, wing=.85, cheek=.55 * old ** 2 * (1 - p.weight), neck=.75 * old, lip=.8 * old ** 2)
    if not p.male: base_folds = {k: v * (.45 + .45 * min(old, .7) if k != "wing" else .85) for k, v in base_folds.items()}
    names = {k: base_folds.get(k, base_folds.get(k.rstrip("0123456789"), 0)) + p.folds.get(k, p.folds.get(k.rstrip("0123456789"), 0)) * (1 if p.male else .7) + more.get(k, more.get(k.rstrip("0123456789"), 0)) * (.55 + .45 * old) * (1 if p.male else .6) for k in skin.FOLDS}
    key = np.minimum(np.linalg.norm(m.fine(co) - eyes.ball(co, "l")[0], axis=1) - eyes.ball(co, "l")[1], np.linalg.norm(P - eyes.ball(co, "r")[0], axis=1) - eyes.ball(co, "r")[1]) * 1000
    d = skin.folds(m, names, s) + skin.texture(m, p.years, .55 if p.flawless else 1 + .5 * p.weather, s) * smooth(.5, 3, key); col, rough, deep = skin.paint(m, p, key, s); tone = lin(p.skin)
    if under is not None: col = col * (1 - under[0][:, None]) + under[1] * under[0][:, None]
    b = eyes.brow_shade(m, p)
    if b is not None: col = col * (1 - b[:, None]) + np.array(p.brow_color) * 1.4 * b[:, None]
    for t in "lr":                                                      # the crease over the lid, following its arch
        l = eyes.resample(co[eyes.side(eyes.UP_ROOT, t)], 60) * 1000; l[:, 2] += 4.6 * np.sin(np.linspace(.25, np.pi - .35, 60)) ** .7; l[:, 1] -= .6; q, i = skin.close(l, P * 1000, 6); k = (.42 * np.sin(np.linspace(.15, np.pi - .2, 60))[np.minimum(i, 59)] * np.exp(-(np.minimum(q, 99) / 1.25) ** 2))[:, None]; col = col * (1 - k) + tone * [.42, .28, .24] * k
    if p.lash > .05:                                                    # the roots of the lashes draw a dark line round the eye
        for t in "lr":
            for ids, a, w in ((eyes.UP_ROOT, .96, 1.3), (eyes.LOW_ROOT, .34, .6)): q, _ = skin.close(eyes.resample(co[eyes.side(ids, t)], 60) * 1000, P * 1000, 4); k = (a * min(1, p.lash) * np.exp(-(q / (w * (1 if p.male else 1.35))) ** 2))[:, None]; col = col * (1 - k) + np.array(p.lash_color) * 1.5 * k
    for i, c in enumerate(([skin.SCAR] if p.scar else []) + list(p.cuts)):
        a, mask, rim = skin.scar(m, c, seed=s + i, **(dict(depth=1.0, width=.62) if i == 0 and p.scar else dict(depth=.7, width=.8))); d += a; k = mask[:, None] * .60; col = col * (1 - k) + tone * [1.14, .95, .92] * k; col *= 1 - rim[:, None] * [.08, .15, .14]; rough -= .10 * mask
    P = P + N * (d / 1000)[:, None]; N = finemesh.normals(P, F); h.P, h.N = P, N
    if dress is not None: gone = dress.gone if getattr(dress, "gone", None) is not None else __import__("dress").hidden(dress, P); h.gone = gone; F = F[~gone[F].all(1)]
    helm = bool(p.wear.get("helm"))
    if helm: F = F[(P[F, 2] < 1.478).any(1)]                              # nobody's face: under the closed helm is no head, or nose and forehead come through the iron
    o = base.mesh("skin", P, F); h.skin = o; h.objs = [o]; eyes.set_attr(o.data, "col", col); eyes.set_attr(o.data, "rough", rough); eyes.set_attr(o.data, "deep", deep); eyes.set_attr(o.data, "vrest", m.R)
    sheet = None
    if p.ink:
        sheet = h.sheet = skin.Sheet(m); p.ink(sheet, p); uv = o.data.uv_layers.new(name="ink"); uv.data.foreach_set("uv", skin.Sheet.uv(m.R).astype("f")[F].ravel())
    o.data.materials.append(material(p, sheet))
    # the eyes look at the painter whatever the head does, plus the glance of the mood
    yaw, chin = math.radians(p.pose[1] + move[0]), math.radians(p.pose[2] + move[1]); gx, gz = math.radians(gaze[0]) - yaw * .92, math.radians(gaze[1]) - chin * .9; look = np.array([math.sin(gx) * math.cos(gz), -math.cos(gx) * math.cos(gz), math.sin(gz)])
    h.look = {}
    for t in "lr":
        e = look + np.array([-.012 if t == "l" else .012, 0, 0]); h.look[t] = e / np.linalg.norm(e)
        if not helm: h.objs += eyes.eye(co, t, p, h.look[t], s) + [eyes.tearline(co, t)] + (eyes.lashes(co, t, p, s) if p.lash > .05 else [])
    for lo, la, size in () if helm else p.studs: h.objs.append(stud(m, P, N, lo, la, size))
    if not helm: h.objs += eyes.brows(m, P, N, p, s)
    h.move = (p.pose[0], p.pose[1] + move[0], p.pose[2] + move[1], p.pose[3] + move[2]); return h

def stud(m, P, N, lo, la, size):
    """A plug of steel set into the bone: a ring and a dark lens."""
    a, b = math.radians(lo), math.radians(la); d = np.array([math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)]); r = m.R - skin.Sheet.C; i = np.argmax((r / np.linalg.norm(r, axis=1, keepdims=True)) @ d); n = eyes.facing(N[i]); g, F, T, A = eyes.cap(9, 20, np.linspace(.01, np.pi / 2, 9)); prof = np.array([0, .30, .52, .60, .70, .86, 1., 1.12, 1.16]), np.array([.30, .26, .16, .42, .62, .66, .52, .10, -.4]); k = np.repeat(np.arange(9), 20)
    q = np.stack([prof[0][k] * np.sin(A), -prof[1][k], prof[0][k] * np.cos(A)], 1) * size * 1.5 / 1000; o = base.mesh("stud", q @ n.T + P[i], F); s = "stud" ; mt = bpy.data.materials.get(s) or eyes.material(s, Base_Color=(.42, .44, .46, 1), Metallic=1., Roughness=.28)[0]; o.data.materials.append(mt); return o

def material(p, sheet=None):
    m = bpy.data.materials.new("skin"); m.use_nodes = True; nt = m.node_tree; L = nt.links; b = nt.nodes["Principled BSDF"]; new = nt.nodes.new; col = eyes.attr(nt, "col")
    if sheet is not None:
        def img(a, name): i = bpy.data.images.new(name, sheet.W, sheet.H, float_buffer=False, is_data=True); q = np.zeros((sheet.H, sheet.W, 4), "f"); q[..., :3] = a[::-1, :, None]; q[..., 3] = 1; i.pixels.foreach_set(q.ravel()); t = new("ShaderNodeTexImage"); t.image = i; u = new("ShaderNodeUVMap"); u.uv_map = "ink"; L.new(u.outputs[0], t.inputs[0]); return t.outputs[0]
        a = img(sheet.a, "ink"); mu = new("ShaderNodeMath"); mu.operation = "MULTIPLY"; L.new(a, mu.inputs[0]); mu.inputs[1].default_value = p.ink_alpha; mx = new("ShaderNodeMix"); mx.data_type = "RGBA"; L.new(mu.outputs[0], mx.inputs["Factor"]); L.new(col, mx.inputs[6]); mx.inputs[7].default_value = (*lin(p.ink_color), 1); col = mx.outputs[2]
        if p.ink_glow: g = img(sheet.glow, "glow"); gm = new("ShaderNodeMath"); gm.operation = "MULTIPLY"; gm.inputs[1].default_value = p.ink_power; L.new(g, gm.inputs[0]); L.new(gm.outputs[0], b.inputs["Emission Strength"]); b.inputs["Emission Color"].default_value = (*lin(p.ink_glow), 1)
    L.new(col, b.inputs["Base Color"]); L.new(eyes.attr(nt, "rough", "Fac"), b.inputs["Roughness"]); b.subsurface_method = SSS; b.inputs["Subsurface Weight"].default_value = 1; b.inputs["Subsurface Radius"].default_value = (1, .40, .22); b.inputs["IOR"].default_value = 1.4; b.inputs["Specular IOR Level"].default_value = float(np.interp(lin(p.skin) @ [.3, .59, .11], [.05, .15, .40], [.27, .32, .40]))      # dark skin shines no more than pale skin, it only shows it more
    mu = new("ShaderNodeMath"); mu.operation = "MULTIPLY"; L.new(eyes.attr(nt, "deep", "Fac"), mu.inputs[0]); mu.inputs[1].default_value = .0042; L.new(mu.outputs[0], b.inputs["Subsurface Scale"]); b.inputs["Coat Weight"].default_value = float(np.interp(lin(p.skin) @ [.3, .59, .11], [.10, .40], [.03, .08])); b.inputs["Coat Roughness"].default_value = .28; b.inputs["Sheen Weight"].default_value = .06; b.inputs["Sheen Roughness"].default_value = .35
    # pores: small pits, finer than a pixel, they break the shine
    v = new("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = .75; L.new(eyes.attr(nt, "vrest", "Vector"), v.inputs["Vector"]); n = new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = .42; n.inputs["Detail"].default_value = 3; L.new(eyes.attr(nt, "vrest", "Vector"), n.inputs["Vector"])
    ad = new("ShaderNodeMath"); ad.operation = "ADD"; L.new(v.outputs["Distance"], ad.inputs[0]); L.new(n.outputs[0], ad.inputs[1]); bu = new("ShaderNodeBump"); bu.inputs["Strength"].default_value = (.16 if p.flawless else .34) * (1 + .4 * p.weather); bu.inputs["Distance"].default_value = .00045; L.new(ad.outputs[0], bu.inputs["Height"]); L.new(bu.outputs[0], b.inputs["Normal"]); return m

# ------------------------------------------------------------ turning head and shoulders

def bend(q, move):
    """Turns places (n, 3) in meters: the shoulders as a whole, the head on top of them, the neck in between follows softly. Works for skin, hair and cloth alike."""
    body, yaw, chin, lean = (math.radians(a) for a in move); q = np.asarray(q, float); c = np.array([0, -.035, 1.475]); w = smooth(1.40, 1.53, q[:, 2] - .5 * (q[:, 1] + .05)); out = q - c
    def rot(v, axis, a):
        i, j = [(1, 2), (2, 0), (0, 1)][axis]; s, k = np.sin(a), np.cos(a); v = v.copy(); x, y = v[:, i].copy(), v[:, j].copy(); v[:, i], v[:, j] = x * k - y * s, x * s + y * k; return v
    out = rot(out, 1, w * lean); out = rot(out, 0, -w * chin); out = rot(out, 2, w * (yaw - body)); return rot(out, 2, np.full(len(q), body)) + c

def pose(h, extra=()):
    """The last step before the picture. extra: objects of hair and clothes in the neutral pose (meshes, hair curves; their own transform is baked in first)."""
    for o in list(h.objs) + list(extra):
        d = o.data; M = np.array(o.matrix_world)
        if o.type == "MESH": n = len(d.vertices); a = np.empty(n * 3, "f"); d.vertices.foreach_get("co", a)
        elif o.type == "CURVES": a = np.empty(len(d.points) * 3, "f"); d.position_data.foreach_get("vector", a)
        else: continue
        q = a.reshape(-1, 3); q = q @ M[:3, :3].T + M[:3, 3]; q = bend(q, h.move).astype("f").ravel()
        if o.type == "MESH": d.vertices.foreach_set("co", q); d.update()
        else: d.position_data.foreach_set("vector", q)
        o.matrix_world = np.eye(4).tolist() if False else __import__("mathutils").Matrix.Identity(4)
