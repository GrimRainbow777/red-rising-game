"""What the other Colors wear."""
import numpy as np
from scipy.spatial import ConvexHull
import dress_form as D, dress_trim as T
from dress import *  # noqa
from dress_gold import *  # noqa
from dress_gold import _inward

COLORS = dict(
    red=Pal("#6b4a38", "#8d3a25", "iron", "#9c3a24", "#3a2619", "red", "#4a4038", "#a8977f"), orange=Pal("#9a5a24", "#5b4636", "steel", "#c8741f", "#3a2a1c", "orange", "#5a5550", "#b8a88c"),
    gray=Pal("#33373d", "#1d1f23", "steel", "#5c646e", "#23211f", "gray", "#3f444b", "#7a7468"), white=Pal("#efebe2", "#b9b2a2", "palegold", "#c8c0ae", "#8a7c66", "white", "#cfc8b8", "#efece4"),
    yellow=Pal("#ece0b8", "#b8912c", "brass", "#cfa53a", "#5a4524", "yellow", "#c9b56a", "#efe8d0"), green=Pal("#1b2a24", "#0f1613", "steel", "#3fe08a", "#141a17", "green", "#26332d", "#7b8f86"),
    blue=Pal("#16253d", "#0d1524", "steel", "#6fc4ff", "#101722", "blue", "#243650", "#9db4cc"), brown=Pal("#4b3a2c", "#2f241b", "brass", "#8a6b48", "#2c1f15", "brown", "#4b3a2c", "#d8cfbd"),
    obsidian=Pal("#2a2622", "#1a1715", "iron", "#5f6f86", "#33241a", "obsidian", "#3a3a3d", "#b9ad97"), silver=Pal("#1d4f57", "#c9ccd2", "platinum", "#2b8f97", "#2a2c30", "silver", "#39454d", "#e8e6e0"),
    copper=Pal("#5a3320", "#8c5230", "copper", "#c17a48", "#3b2417", "copper", "#5a3320", "#e6ddcc"), violet=Pal("#4b2a6b", "#1d8f97", "silver", "#b277e0", "#2a1a38", "violet", "#3c2458", "#e6d6f2"),
    pink=Pal("#c9929c", "#8a3f52", "redgold", "#d88a9c", "#6b3a44", "pink", "#a86a78", "#f0dcd8"), gold=HOUSES["society"], rising=HOUSES["rising"])
HOUSES.update({k: v for k, v in COLORS.items() if k not in HOUSES})


def values(k): v = k.v; return v["x"], v["y"], v["z"]
def rect(x, z, x0, z0, w, h, r=.006): dx, dz = np.abs(x - x0) - w / 2 + r, np.abs(z - z0) - h / 2 + r; return -(np.hypot(np.maximum(dx, 0), np.maximum(dz, 0)) + np.minimum(np.maximum(dx, dz), 0) - r)
def downward(l): return l if l.p[0, 2] > l.p[-1, 2] else l.back()


def box(w, h, d, r=.0016, n=3):
    """A box with rounded edges, standing on z = 0."""
    from numpy import linspace as L
    k = 7; a = np.r_[-1, -1 + np.array([.02, .06, .12]), np.linspace(-.8, .8, 5), 1 - np.array([.12, .06, .02]), 1]; m = len(a); X, Y = np.meshgrid(a, a, indexing="ij"); e = np.maximum(np.abs(X), np.abs(Y)); z = d * np.clip((1 - e ** 24) ** .35, 0, 1); p = np.stack([X * w / 2, Y * h / 2, z], -1); s = np.linspace(0, 2 * np.pi, 4 * (m - 1), endpoint=False); ring = np.r_[[(i, 0) for i in range(m - 1)], [(m - 1, i) for i in range(m - 1)], [(m - 1 - i, m - 1) for i in range(m - 1)], [(0, m - 1 - i) for i in range(m - 1)]]; b = p[ring[:, 0], ring[:, 1]].copy(); lo = b.copy(); b[:, 2] = 0; lo[:, 2] = -.004; q = T.grid(m, m)[:, ::1]; q = q if True else q; c = len(ring); base_ = m * m; w1 = np.stack([ring[:, 0] * m + ring[:, 1], np.roll(ring[:, 0] * m + ring[:, 1], -1), np.roll(np.arange(c), -1) + base_, np.arange(c) + base_], 1); p = np.r_[p.reshape(-1, 3), lo]; return p, np.r_[q, w1[:, ::-1]], p[:, :2]


def pocket(s, skin, x0, z0, w, h, stuff, th, side=-1, flap=True, button_=None, lift=.0022, name="pocket"):
    """A pocket sewn on a coat, with a flap and a button."""
    x, y, z = values(skin); front = (y - s.b.neck[1]) * side > .02; ok = np.where(front, 1., -1.); k = T.Skin(skin.p, skin.q, **skin.v); near = (np.abs(x - x0) < w) & (np.abs(z - z0) < h) & front; k = k.part(near); x, y, z = values(k); k.v["box"] = rect(x, z, x0, z0, w, h); g = layer(s, name, k, "box", stuff, lift, stitch=th, inset=.0028)
    if flap: k.v["box"] = np.minimum(rect(x, z, x0, z0 + h * .34, w + .004, h * .36), .2) - .0; k.v["tip"] = z - (z0 + h * .34 - h * .18) - .010 * np.clip(np.abs(x - x0) / (w / 2) - .15, 0, 1); layer(s, name + " flap", k, "box", stuff, lift * 2.1, more=("tip",), stitch=th, inset=.0028)
    if flap and button_: p, n = skin.shot(x0, z0 + h * .245, side, lift * 2.1 + .0012); buttons(s, [(p, n)], *button_, name=name + " button")
    return g


def band(s, skin, val, level, w, stuff, th=None, lift=.0035, thick=.0022, where=None, name="strap"):
    """A strap over the coat along a line on it."""
    out = []
    for l in skin.lines(val, level, .06):
        l = downward(l.even(.003, 5)); s.add(name, T.ribbon(l, w, skin, lift, thick, 11), stuff); out.append(l)
        if th: [s.add(name + " stitches", T.stitches(T.Line(*skin.lay(l.p + l.b * d, lift + thick)), .0036, .0016, .0005), th) for d in (w / 2 - .003, -w / 2 + .003)]
    return out


def buckle(s, at, n, along, w=.040, h=.030, metal=None, r=.0022, name="buckle", bar=True):
    """A square buckle: a frame of wire with a bar and a tongue."""
    a = np.linspace(0, 2 * np.pi, 80, endpoint=False); c, d = np.cos(a), np.sin(a); e = .22; o = np.stack([np.sign(c) * np.abs(c) ** e * w / 2, np.sign(d) * np.abs(d) ** e * h / 2, np.full(80, r * .4)], 1); u = np.zeros((80, 3)); u[:, 2] = 1; parts = [T.tube(T.Line(o, u, True), r, 9)]
    if bar: t = np.linspace(-1, 1, 12)[:, None]; z = np.tile([[0, 0, 1.]], (12, 1)); parts += [T.tube(T.Line(np.c_[t * w / 2, 0 * t, 0 * t + r * .5], z), r * .7, 7), T.tube(T.Line(np.c_[0 * t, (t + 1) * h * .26, .0012 + r * .8 + 0 * t], z), r * .55, 7)]
    s.add(name, T.place(T.join(parts), np.asarray(at) + np.asarray(n) * .003, n, along), ("metal", dict(color=metal or s.pal.trim, rough=.34, old=.4)))


def studs(s, l, gap, r, metal=None, name="rivets", start=.5):
    n = max(1, int(l.length / gap)); q, m, _ = l.at((np.arange(n) + start) * l.length / n); s.add(name, T.join([T.place(T.lathe([(1e-5, r * .55), (r * .5, r * .48), (r * .85, r * .25), (r, 0), (r * .9, -r * .3)], 12), a, b) for a, b in zip(q, m)]), ("metal", dict(color=metal or s.pal.trim, rough=.32)))


def shirt(s, stuff, key="shirt", band_=.020, bare=0., gap=.030, open_=True, thick=.005, folds=.9, chest=.55, lining=None, th=None, w="linen"):
    """A worn shirt with a low collar band, open at the throat. bare: under a cloth round the neck the collar is low in front and open to the sides, and the hem along the slit ends so far below it, or their corners come out of the cloth like shards."""
    b = s.b; k = coat(s, key, w, pad=False, thick=thick, close=.02, blur=.009, folds=folds, chest=chest, grow=1.025, bend=.004, hold=.03, sleeve=.012); x, y, z = values(k); k.v["s1"] = k.v["arm"]; k.v["slit"] = np.where((y < b.neck[1]) & (z > b.pit[2] - .075), np.abs(x) - gap * .55 * smooth(z, b.pit[2] - .080, b.pit[2] + .01) - .001 - bare * 1.6 * smooth(z, b.pit[2] - .030, b.pit[2] - .002), .05); body = k.clip("neck"); body = body.clip("slit") if open_ else body; s.add("shirt", body, stuff)
    if open_:
        for l in body.rims(.02, "slit"):
            if bare: l = l.even(.002, 3); low = l.p[:, 2] < l.p[:, 2].max() - bare; l = T.Line(l.p[low], l.n[low])
            s.add("slit", T.ribbon(l.even(.002, 3), .012, None, .0016, .0012, 7, shift=.0), stuff); [s.add("slit stitches", T.stitches(T.Line(l.even(.002, 3).p + l.even(.002, 3).b * d + l.even(.002, 3).n * .0029, l.even(.002, 3).n)), th) for d in (.0045, -.0045) if th]
    c = collar(s, k, stuff, lining, .0034, h=.006 if bare else band_, back=band_ + .006, gap=gap * 1.25 + bare * 2.4, round_=.005 if bare else .008, lean=.05, tight=.006); s.collar = c
    if th: s.add("collar stitches", T.stitches(c.line(lambda u: c.top(u) - .0035 / c.height(u), lift=c.thick / 2)), th)
    s.cover.append(lambda p: p[:, 2] < b.pit[2] - .09); return k


@outfit
def overalls(s, dust=.8, dirt=.55, tag=True, towel=True):
    """Work clothes: a faded shirt under overalls with wide straps, brass buckles, oil, dust."""
    p = s.pal; b = s.b; th = ("linen", dict(color=p.second, dirt=.4)); sh = ("linen", dict(color=p.second, thread=.0017, dust=dust * .6, dirt=dirt * .7, dirtcolor="#2a1c12", seams=("s1",))); k = shirt(s, sh, th=th, bare=.022 if towel else 0.); s.collar.thick = .0034; over_ = ("linen", dict(color=p.cloth, thread=.0023, dust=dust, dirt=dirt, dirtcolor="#17100b")); x, y, z = values(k); front = y < b.neck[1]; pit = b.pit; ax = np.abs(x); sx = .083
    k.v["bib"] = np.where(front, np.minimum(np.minimum(pit[2] - .092 - z, .112 + .5 * np.clip(pit[2] - .13 - z, 0, .3) - ax), .1), np.minimum(b.nape[2] - .16 - z, .1)); k.v["str"] = ax - sx - np.where(front, .0, -.012 * smooth(b.nape[2] - z, 0, .15)) - .012 * smooth(z, pit[2] - .02, pit[2] + .05); body = k.clip("neck"); g = layer(s, "bib", body, "bib", over_, .0042, stitch=th, inset=.0035); [s.add("bib stitches", T.stitches(l.even(.002, 2)), th) for l in g.lines("bib", .010, .05)]
    body.v["top"] = np.where(front if len(front) == len(body.p) else body.v["y"] < b.neck[1], body.v["z"] - (pit[2] - .118), body.v["z"] - (b.nape[2] - .19)); st = body.clip("top"); ls = band(s, st, "str", 0., .034, over_, th, .0048, .0026)
    for m in (1, -1):
        q, n = body.shot(m * sx, pit[2] - .098, -1, .0085); buckle(s, q, n, (0, 0, 1), .043, .034); q, n = body.shot(m * sx, pit[2] - .121, -1, .0072); buttons(s, [(q, n)], .0082, "flat")
    if tag: k2 = body; pocket(s, g, -.0, pit[2] - .150, .066, .050, over_, th, flap=False, name="chest pocket"); q, n = g.shot(.0, pit[2] - .150, -1, .003); sign(s, q, n, .024, p.mark, metal="iron")
    if towel: scarf_(s, p.accent, form=s.f.below(max(b.nape[2], pit[2]) + .10).over(.010, .02, .009), rows=3, fat=.014, rise=.030, stuff=("linen", dict(color=p.accent, thread=.0024, slub=1.5, dust=dust * .7, dirt=dirt)))
    return k


@outfit
def combat(s, number="XIII", dragon=True, gloss=.0):
    """The gear of a legionnaire: a dark under-suit, a chest piece of duroplastic scuffed to the ground, webbing with pouches, shoulder plates with the number of the legion."""
    p = s.pal; b = s.b; pit = b.pit; k = coat(s, "combat", "linen", pad=False, thick=.005, sleeve=.008, close=.03, blur=.01, folds=.8, chest=.3, grow=1.02); x, y, z = values(k); k.v["s1"] = k.v["arm"]; cloth = ("linen", dict(color=p.lining, thread=.0015, seams=("s1",), dust=.35, dustcolor="#6d655a")); s.add("under-suit", k.clip("neck"), cloth); s.cover.append(under(s)); th = ("linen", dict(color=p.accent)); web = ("linen", dict(color=p.second, thread=.0030, dust=.3, dirt=.25)); hard = ("rubber", dict(color=p.cloth, rough=.5)); s.add("neck", collar_part(s, k), ("rubber", dict(color="#121316")))
    # A smooth shell over the breast for the plates.
    g = s.f.plus(pads(b, .0, .016, .026)); c = region(2); a = np.clip(c.S @ (b.arm["l"] + b.arm["r"]), 0, 1); w = c.S @ b.v
    for i in range(2): w = g.snap(w, .015, .06, .016, only=i > 0); w = D.even(w, c.q, 14 if i == 0 else 4)
    A, q = D.split(c.q, len(w)); w, a = A @ w, A @ a; nk = s.around(w); nk = np.where((w[:, 2] > pit[2] + .045) & (np.abs(w[:, 0]) < .06), -.02, nk); fr = w[:, 1] < b.neck[1]; ax = np.abs(w[:, 0]); zz = w[:, 2]; sh = abs(b.shoulder_l[0]); m = T.Skin(w, q, x=w[:, 0], y=w[:, 1], z=zz, neck=nk, uv=np.stack([w[:, 0], zz], 1)); s.shell = m
    m.v["plate"] = np.minimum.reduce([nk - np.where(fr, .034, .03), (sh - .040 - .030 * smooth(b.shoulder_l[2] + .02 - zz, 0, .10) - ax), (.45 - a) * .1]); paint = ("paint", dict(color=p.cloth, wear=.75)); pl = layer(s, "chest plate", m, "plate", paint, .0065, edge_r=.0034)
    m.v["core"] = np.where(fr, np.minimum(.062 + .10 * np.clip(pit[2] - .06 - zz, 0, .05) - ax, pit[2] - .058 - zz), -.05); layer(s, "chest core", m, "core", paint, .0120, edge_r=.0040); m.v["wing"] = np.where(fr, np.minimum(ax - .074 - .10 * np.clip(pit[2] - .06 - zz, 0, .05), np.minimum(m.v["plate"] - .013, pit[2] - .072 - zz)), -.05); layer(s, "chest side", m, "wing", paint, .0105, edge_r=.0034)
    for l in pl.lines("plate", .0065): studs(s, l, .036, .0026, "steel")
    m.v["str"] = ax - .088; m.v["sup"] = np.where(fr, zz - (pit[2] - .040), zz - (b.nape[2] - .12)); st = m.moved(.0062); st.v = m.v; [None for _ in band(s, st.clip("sup"), "str", 0., .032, web, th, .0030, .0024)]
    for d in (1, -1): q_, n = m.shot(d * .088, pit[2] - .046, -1, .0125); buckle(s, q_, n, (0, 0, 1), .038, .022, "black", .0028)
    # The belt is pulled tight round the trunk and passes behind the arms: the hull of the ribs and of the plates at its height.
    v = b.v[(b.arm["l"] + b.arm["r"] < .12) & (np.abs(b.v[:, 2] - pit[2] + .150) < .030)][:, :2]; o = m.p[(np.abs(zz - pit[2] + .150) < .016) & (ax < .11)][:, :2]; o = o + [0, -.0085] * (o[:, 1:] < b.neck[1]); v = v + .016 * (v - v.mean(0)) / np.linalg.norm(v - v.mean(0), axis=1, keepdims=True); v = np.r_[v, o]; v = v[ConvexHull(v).vertices]; v = np.r_[v, v[:1]]; u = np.r_[0, np.linalg.norm(np.diff(v, axis=0), axis=1).cumsum()]; e = np.linspace(0, u[-1], 361)[:-1]; v = np.stack([T.nd.gaussian_filter1d(np.interp(e, u, v[:, i]), 3, mode="wrap") for i in range(2)], 1); t = np.roll(v, -1, 0) - np.roll(v, 1, 0); n = np.c_[t[:, 1], -t[:, 0], 0 * t[:, 0]] / np.linalg.norm(t, axis=1)[:, None]; n = n * np.sign((n[:, :2] * (v - v.mean(0))).sum()); l = T.Line(np.c_[v, pit[2] - .150 + .03 * np.abs(v[:, 0])], n, True); s.add("belt", T.ribbon(l, .034, None, .0006, .0026, 11), web); [s.add("belt stitches", T.stitches(T.Line(l.p + l.b * d + l.n * .0032, l.n, True), .0036, .0016, .0005), th) for d in (.014, -.014)]
    for x0 in (-.118, -.078, .078, .118): q_, n = m.shot(x0, pit[2] - .172, -1, .012); s.add("pouch", T.place(box(.034, .062, .019), q_, n), web); s.add("pouch flap", T.place(box(.037, .026, .022), q_ + np.array([0, 0, .020]), n), web); q2, n2 = m.shot(x0, pit[2] - .160, -1, .034); buttons(s, [(q2, n2)], .0045, "flat", "black")
    q_, n = m.shot(-.040, pit[2] - .036, -1, .012); s.add("lamp", T.place(box(.016, .030, .014), q_, n, (0, .2, 1)), ("rubber", dict(color="#1b1c1f"))); s.add("lamp light", T.place(T.lathe([(1e-5, .0014), (.0036, .0008), (.0042, -.001)], 20), q_ + n * .0145 + [0, 0, .008], n), ("glow", dict(color="#ffb060", power=5.)))
    if dragon: q_, n = m.shot(.0, pit[2] - .108, -1, .0128); sign(s, q_, n, .050, "text:" + number, metal=p.second, depth=.0008)
    for side in "lr": hardshoulder(s, side, g, paint, number if side == "l" else None, p)


def hardshoulder(s, side, g, paint, number, p, rows=3):
    sh = Shoulder(s, side, g, .020); R = sh.far
    for i in range(rows - 1, -1, -1):
        p0, p1 = [(-30, 52), (44, 80), (72, 104)][i]; th = [66, 62, 56][i]; W, H = np.radians(2 * th) * R * .92, np.radians(p1 - p0) * R; lift = [.011, .006, .001][i]
        def f(a, b_, l): t = (a / W - .5) * 2; v = b_ / H; mid = (p0 + p1) / 2; return sh.at(mid + (p0 + (p1 - p0) * v - mid) * (1 - .20 * np.abs(t) ** 3), t * th, lift + .003 * v ** 3 + l)
        plate(s, f"shoulder {side}{i}", f, W, H, None, stuff=paint, rim=.0032, rimstuff=paint)
        if i == 0:
            q, n = f(np.array([W * .5, W * .22, W * .78]), np.array([H * .90] * 3), np.array([.0005] * 3)); s.add("shoulder bolts", T.join([T.place(T.button(.0048, "flat"), a, c) for a, c in zip(q, n)]), ("metal", dict(color="steel", rough=.35)))
            if number: q, n = f(np.array([W * .74]), np.array([H * .52]), np.array([.0006])); bd = T.badge("text:" + number, .048, .0008, 200); s.add("number", (*T.place(bd, q[0], n[0]), bd[3]), ("linen", dict(color=p.second)))


def hood_(s, stuff, lining=None, key="hood", up=True, trim=None, mantle_=.30, loose=.034, th=None):
    """A hood: raised over the head, or lying on the back in soft heaps, with the wide shoulder piece it is sewn to."""
    b = s.b; g = over(s, .012, .05, .014); phi = np.linspace(9, 351, 173); P = poncho(s, g, phi, mantle_, 65, .006, .08, .02, .004); n = P.skin().n.reshape(P.P.shape); n *= np.sign(n[..., 2].mean()); v = np.linspace(0, 1, 65)[None]; rg = np.random.default_rng(s.seed + 2); u = np.linspace(0, 1, 173); wob = np.interp(u, np.linspace(0, 1, 30), rg.normal(0, .5, 30)); P = Sheet(P.P + n * ((.5 + .5 * np.cos(u * 2 * np.pi * 15 + wob * 3))[:, None] * .014 * smooth(v, .02, .5))[..., None]); top = np.linalg.norm(np.diff(P.P[:, 0], axis=0), axis=1).sum(); bot = np.linalg.norm(np.diff(P.P[:, -1], axis=0), axis=1).sum()
    P = P.fall(key + "cape", g, "linen", hold=np.where(v < .02, 1., 0.), steps=70, coarse=2, gap=.004, close=.03, blur=.01, bend=.08, friction=.2, press=.4, grow=(1.05, 1.05, 1.), selfgap=.004); f = cloth2(s, key + " cape", P, stuff, lining, .0030, 2, flip=_inward(P)); s.hoodcape = f
    if up:
        # The head with room for hair. The cloth is the skin that stretches from the crown to the shoulders, read from the middle of the head outward.
        co = s.b.v; top_ = b.top; hc = np.array([0, co[base.MARKS["skull_top"], 1] + .040, top_ - .100]); room = s.f.plus([*pads(s.b), (hc + [0, -.030, .008], hc + [0, .030, .0], .090 + loose * .5, .094 + loose * .5)]); nu, nv = 181, 81; deg = np.linspace(-158, 158, nu)[:, None]; al = np.radians(deg); v = np.linspace(0, 1, nv)[None]; o = np.array([0, hc[1] - .015, b.chin[2] + .115]); w = smooth(np.abs(deg), 95, 158); o = o + np.array([0, 0, -1.]) * (.115 * w)[..., None]
        t0 = np.radians(56 - 7 * np.sin(np.abs(al)) + 14 * w); th_ = t0 + (np.pi - .02 - t0) * v; dr = np.stack([np.sin(al) * np.sin(th_), -np.cos(th_), np.cos(al) * np.sin(th_)], -1); fld = room.field(.13, .022); r = np.full(th_.shape, .30)
        # From outside inward, so that the ear and the hollow of the neck are bridged.
        for _ in range(70): r -= np.clip(room.at(fld, (o + dr * r[..., None]).reshape(-1, 3)).reshape(r.shape) - .010, -.01, .012) * .7
        r = T.nd.gaussian_filter(r, (3, 3), mode="nearest"); r *= 1 + .05 * np.exp(-(v / .10) ** 2) * (1 - w); P = o + dr * r[..., None]; rg = np.random.default_rng(s.seed + 7); wob = np.interp(deg[:, 0], np.linspace(-158, 158, 12), rg.normal(0, 1, 12))[:, None]; fold = np.cos(np.radians(deg) * 13 + wob + v * 2.2) * np.sin(v * np.pi) * smooth(np.abs(deg), 45, 110); P = P + dr * (.013 * fold)[..., None]
        hold = np.where((np.abs(deg) > 150) | (v > .995), 1., 0.) * np.ones((nu, nv)); hold = np.maximum(hold, np.where(v < .02, .06, 0)); H = Sheet(P).fall(key, room, "linen", hold=hold, steps=50, coarse=2, gap=.006, close=.02, blur=.010, bend=.06, press=.35, grow=(1.01, 1.02, 1.01), selfgap=.004); c = np.array([0, hc[1], hc[2] - .04]); fl = (H.skin().n.reshape(H.P.shape) * (H.P - c)).sum() < 0; h = cloth2(s, key, H, stuff, lining, .0034, 2, flip=fl); sg = -1 if fl else 1; l = h.line((0, 1), .0, .0, 600); l = T.Line(l.p, l.n * sg).even(.002, 3); s.add(key + " brim", T.tube(l, .0034, 10), stuff); W = h.size[1]; s.add(key + " stitches", T.stitches(T.Line(*[x if i == 0 else x * sg for i, x in enumerate(h.at(np.linspace(0, 1, 600), np.full(600, .012 / W), sg * .0018))])), th or stuff)
        if trim:
            run = np.pad(np.linalg.norm(np.diff(h.P, axis=1), axis=2).cumsum(1), ((0, 0), (1, 0))); vs = np.linspace(0, 1, h.P.shape[1]); at_ = np.array([np.interp(.024, q, vs) for q in run]); per = np.array([(np.interp(.034, q, vs) - np.interp(.014, q, vs)) / .020 for q in run]); us = np.linspace(0, 1, len(run)); at_, per = [T.nd.gaussian_filter1d(q, 3) for q in (at_, per)]; way = h.at(us, at_)[0]; way = np.r_[0, np.linalg.norm(np.diff(way, axis=0), axis=1).cumsum()]; LL = way[-1]
            def on(a, b_, lift): i = np.interp(a, way, us); q, n = h.at(i, np.interp(i, us, at_) + b_ * np.interp(i, us, per)); return q + n * sg * .0022, n * sg
            s.add(key + " border", relief(on, T.meander(), .016, LL, .0012, .0008), trim); [s.add(key + " line", T.tube(T.Line(*on(np.linspace(0, LL, 500), np.full(500, d), 0.)).even(.002, 1), .0010, 7), trim) for d in (-.0105, .0105)]
        s.top = b.top + .05
    else: scarf_(s, None, form=g, key=key + "heap", rows=2, fat=.034, rise=.046, stuff=stuff)
    return f


@outfit
def hood(s, up=True, cord=True, low=0.):
    """The robe of a White: many layers of pale cloth, the hood raised, a cord and the golden laurel at the breast."""
    p = s.pal; b = s.b; pale = ("linen", dict(color=p.cloth, thread=.0015, sheen=.4, clean=.75, seams=("s1",))); k = coat(s, "robe", "linen", pad=False, thick=.008, sleeve=.012, close=.05, blur=.015, folds=.9, chest=.5, grow=1.03); k.v["s1"] = k.v["arm"]; s.add("robe", k.clip("neck"), pale); s.cover.append(under(s)); c = collar(s, k, ("linen", dict(color=p.second, thread=.0014)), None, .0030, h=.034, back=.040, gap=.014, round_=.006); s.collar = c
    hood_(s, pale, ("linen", dict(color=p.lining, thread=.0016)), up=up, trim=("thread", dict(color=p.trim))); g = s.f.plus(pads(b)).over(.030, .06, .015); a = g.snap(np.array([[0, b.pit[1] - .10, b.pit[2] - .035 - low]]), .010, .02, .01)[0]; n = np.array([0, -1, .28]); bd = T.badge(p.mark, .042, .0036, 220, "round"); s.add("clasp", (*T.place(bd, a, n), bd[3]), ("metal", dict(color=p.trim, chased=True, rough=.26))); s.add("clasp rim", T.place(T.lathe([(.0262, .0008), (.028, .0030), (.030, .0024), (.0305, -.002), (.026, -.007)], 44), a, n), ("metal", dict(color=p.trim, rough=.24)))


@outfit
def medic(s, tools=True):
    """The coat of a Yellow: pale stiff linen buttoned at the side, yellow at every edge, injectors in the pocket."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "medic", "wool", thick=.007, folds=.45, chest=.08); x, y, z = values(k); front = y < b.neck[1]; pale = ("linen", dict(color=p.second, thread=.0012, slub=.3, sheen=.2, rough=.8, seams=("s1", "s2"))); pipe = ("wool", dict(color=p.accent)); th = ("linen", dict(color="#b8ad8c")); k.v["s1"] = k.v["arm"]; k.v["s2"] = np.where(front, np.abs(x) - (.092 + .9 * np.clip(pit[2] - .06 - z, 0, .2) ** 2), .05); body = k.clip("neck"); s.add("coat", body, pale); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y)
    e = -.030 - .070 * smooth(pit[2] + .012 - z, 0, .040) - .0 * z; k.v["flap"] = np.where(front, x - e, -.05); f1 = layer(s, "flap", k.clip("neck"), "flap", pale, .0024, piping=pipe, pipe_r=.0017, soft=("far",), stitch=th, inset=.006); l = downward(longest(f1.lines("flap", .013))); buttons(s, spots(l, .020, .036), .0062, "flat", "brass"); c = collar(s, whole, pale, pipe, piping=pipe, pipe_r=.0018, h=.044, back=.050, round_=.010); s.collar = c
    for m in (1, -1): q, n = c.at(np.array([.075 if m > 0 else .925]), np.array([.5]), c.thick / 2); sign(s, q[0], n[0], .021, metal="brass", name="collar sign")
    pocket(s, f1, .088, pit[2] - .128, .074, .072, pale, th, flap=False, lift=.0125 if tools else .0022)
    if tools:
        for i, (dx, col, h) in enumerate(((-.020, "#e8c23a", .062), (-.004, "#c9e2ea", .052), (.013, "#e8c23a", .070))):
            q, n = f1.shot(.088 + dx, pit[2] - .104 + (h - .05) * .3, -1, .0062); t = np.linspace(0, 1, 30)[:, None]; a = q - np.array([0, 0, h * .4]); e_ = q + np.array([0, .002, h * .6]); r = np.where(t[:, 0] > .93, .0030, np.where(t[:, 0] > .62, .0052, .0046)); s.add("injector", T.tube(T.Line(a + (e_ - a) * t, np.tile(n, (30, 1))), r, 14), ("metal", dict(color="steel", rough=.25))); g_ = a + (e_ - a) * np.array([[.64], [.70], [.76], [.82]]); s.add("injector glass", T.tube(T.Line(g_, np.tile(n, (4, 1))), .0056, 14), ("glow", dict(color=col, power=.9)))
    q, n = f1.shot(-.045, pit[2] - .070, -1, .0015) if False else f1.shot(.040, pit[2] - .052, -1, .0015); pin(s, q, n, .026, "round")


@outfit
def tech(s, screen=True):
    """The jacket of a Green: black-green rubbered cloth, a lopsided high collar, light running in the seams, a cable that goes up to the neck."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "tech", "leather", thick=.007, folds=.6, chest=.12); x, y, z = values(k); front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; k.v["s2"] = np.where(front, z - (pit[2] - .082 + .45 * (np.abs(x) - .10)), z - (b.nape[2] - .10)); st = ("rubber", dict(color=p.cloth, rough=.5, seams=("s1", "s2"))); mat2 = ("linen", dict(color=p.lining, thread=.0026, rough=.7)); lit = ("glow", dict(color=p.accent, power=7.)); body = k.clip("neck"); s.add("jacket", body, st); s.cover.append(under(s)); th = ("linen", dict(color="#3b5a4c"))
    body.v["pan"] = np.where(body.v["y"] < b.neck[1], np.minimum.reduce([body.v["s2"] - .004, -body.v["arm"] - .010, np.abs(body.v["x"]) - .030]), np.minimum(body.v["s2"] - .004, -body.v["arm"] - .010)); layer(s, "panel", body, "pan", mat2, .0026, stitch=th)
    body.v["zip"] = np.where(body.v["y"] < b.neck[1], body.v["x"] + .012 + .16 * np.clip(pit[2] - body.v["z"], 0, .3), .05); l = downward(longest(body.lines("zip", 0.))).even(.002, 4)
    l = T.Line(*body.lay(l.p)); s.add("zip tape", T.ribbon(l, .017, body, .0010, .0010, 9), mat2); n_ = int(l.length / .0042); q, n, t = l.at((np.arange(n_) + .5) * .0042); tooth = box(.0062, .0024, .0022); s.add("zip", T.join([T.place(tooth, a + np.cross(c, d) * (.0012 if i % 2 else -.0012) + c * .002, c, d) for i, (a, c, d) in enumerate(zip(q, n, t))]), ("metal", dict(color="steel", rough=.3)))
    for v, lv in (("s2", -.0035), ("s1", -.0065)):
        for l in body.lines(v, lv, .05): s.add("light", T.tube(l.even(.002, 3), .0011, 8, lift=.0010), lit); s.add("light bed", T.ribbon(l.even(.002, 3), .0060, body, .0004, .0009, 7), ("rubber", dict(color="#0a0d0b")))
    c = collar(s, whole, st, mat2, .0056, h=.052, back=.064, round_=.010, gap=.030, lean=-.02, flare=.06, tight=.010); s.collar = c; s.add("light", T.tube(c.line(.72, .035, .965, lift=c.thick / 2 + .0004), .0011, 8), lit); s.add("neck", collar_part(s, whole), ("linen", dict(color="#0d110f", thread=.0016)))
    if screen:
        q, n = body.shot(.078, pit[2] - .128, -1, .0035); s.add("device", T.place(box(.054, .040, .006), q, n), ("rubber", dict(color="#0c0f0d", rough=.3))); im = blank(.046, .032, 6); rg = s.rng
        for i in range(7): y0 = 10 + i * 25; w = rg.integers(40, 250); im[y0:y0 + 9, 14:14 + w] = 1
        def on(a, b_, lift): P = q + n * .0064 + np.cross([0, 0, 1.], n) * (a - .023)[..., None] + np.array([0, 0, -1.]) * (b_)[..., None]; return P, np.broadcast_to(n, P.shape)
        s.add("screen", relief(on, im, .032, .046, .0002, .0005), ("glow", dict(color=p.accent, power=3.)))
    for m, dx in ((1, .0), (1, .006)):
        a = c.at(np.array([.20 + dx]), np.array([.93]), .004)[0][0]; e = body.shot(.105 + dx, pit[2] - .108, -1, .004)[0]; w = np.array([a, a + [.022, -.018, .006], [e[0] + .018, e[1] - .022, (a[2] + e[2]) / 2 - .01], e]); l = T.line(w, .002); s.add("cable", T.tube(T.Line(l.p, l.n), .0026, 9), ("rubber", dict(color="#101412", rough=.35))); [s.add("plug", T.tube(T.Line(l.p[i:j], l.n[i:j]), .0042, 12), ("metal", dict(color="steel", rough=.3))) for i, j in ((0, 6), (-6, None))]


@outfit
def pilot(s):
    """The suit of a Blue: tight, dark, pressed into small cells, the ring for the helmet round the neck, thin lines of light."""
    p = s.pal; b = s.b; pit = b.pit; k = coat(s, "pilot", "leather", pad=False, thick=.0035, sleeve=.002, close=.016, blur=.006, folds=.14, chest=.10, raised=26.); x, y, z = values(k); front = y < b.neck[1]; ax = np.abs(x); k.v["s1"] = k.v["arm"] + .012; k.v["s2"] = np.where(front, ax - (.050 + .55 * np.clip(pit[2] - .035 - z, 0, .06) + .0 * z), .05); k.v["s3"] = np.where(front, z - (pit[2] - .035 + .28 * (ax - .05)), z - (b.nape[2] - .06)); suit = ("rubber", dict(color=p.cloth, hexes=.0042, seams=("s1", "s2", "s3"), rough=.40)); flat = ("rubber", dict(color=p.lining, rough=.36, coat=.2)); lit = ("glow", dict(color=p.accent, power=5.)); body = k.clip("neck"); s.add("suit", body, suit); s.cover.append(under(s))
    body.v["mid"] = np.where(body.v["y"] < b.neck[1], np.minimum(-body.v["s2"] - .003, body.v["neck"] - .020), -.05); layer(s, "breast", body, "mid", flat, .0030); body.v["yoke"] = np.minimum(body.v["s3"] - .003, np.minimum(-body.v["s1"] - .004, np.where(body.v["y"] < b.neck[1], body.v["s2"] - .003 + .0, .05))); body.v["yoke"] = np.minimum(body.v["yoke"], body.v["neck"] - .020); layer(s, "yoke", body, "yoke", ("rubber", dict(color=p.plate, rough=.34, coat=.25)), .0036)
    for v in ("s1",):
        for l in body.lines(v, 0., .05): s.add("light", T.tube(l.even(.002, 3), .0009, 7, lift=.0006), lit)
    for l in body.lines("mid", .008, .05): s.add("light", T.tube(l.even(.002, 3), .0008, 7, lift=.0036), lit)
    c = Collar(s, k, h=.020, back=.026, lean=-.35, gap=.0002, round_=.0004, tight=.010); s.collar = c; u = np.linspace(0, 1, 361)
    for v, r, lift, stf in ((.10, .0062, .002, ("metal", dict(color="steel", rough=.28, brushed=.6))), (.95, .0068, .003, ("metal", dict(color="steel", rough=.22, brushed=.6))), (.52, .0030, .0030, lit)): q, n = c.at(u, np.full(361, v), lift); s.add("ring", T.tube(T.Line(q[:-1], n[:-1], True).even(.002, 2), r, 14), stf)
    q, n = c.at(u, np.full(361, .52), .0); s.add("ring wall", T.ribbon(T.Line(q[:-1], n[:-1], True).even(.002, 2), .024, None, .0, .0006, 7), flat); q, n = c.at(np.linspace(0, 1, 17)[:-1], np.full(16, .95), .0098); s.add("ring locks", T.join([T.place(box(.011, .007, .003), a, m) for a, m in zip(q, n)]), ("metal", dict(color="black", rough=.35)))
    s.add("neck", collar_part(s, k), ("rubber", dict(color="#0c121c"))); q, n = body.shot(0, pit[2] - .088, -1, .0040); sign(s, q, n, .036, metal="silver")
    for m in (1, -1):
        q, n = body.shot(m * .104, pit[2] - .108, -1, .002); s.add("port", T.place(T.lathe([(1e-5, .0005), (.0050, .0005), (.0055, .0040), (.0085, .0045), (.0100, .0030), (.0105, -.002)], 28), q, n), ("metal", dict(color="steel", rough=.28))); s.add("port light", T.place(T.lathe([(1e-5, .0014), (.0030, .0012), (.0034, .0002)], 18), q, n), lit)


@outfit
def livery(s, silk=False):
    """What servants wear: a plain buttoned tunic with a narrow collar, white linen at the throat, the badge of the House on it."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "livery", "wool", thick=.006, folds=.55, chest=.10, pad=False); x, y, z = values(k); front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; k.v["mid"] = np.where(front, x - .019, .05); cl = ("silk", dict(color=p.cloth, rough=.45, seams=("s1",), second=p.second)) if silk else ("linen", dict(color=p.cloth, thread=.0014, rough=.86, sheen=.3, seams=("s1",))); th = ("linen", dict(color=p.second if silk else p.accent)); pipe = ("wool", dict(color=p.accent)) if not silk else ("thread", dict(color=p.trim)); body = k.clip("neck"); s.add("tunic", body, cl); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y); k.v["flap"] = np.where(front, x + .017, -.05); f1 = layer(s, "placket", k.clip("neck"), "flap", cl, .0020, soft=("far",), stitch=th, inset=.003); f1.v["in2"] = f1.v["x"] - .017; l = downward(longest(f1.lines("in2", 0.))); s.add("placket stitches", T.stitches(l.even(.002, 2)), th); f1.v["ax"] = f1.v["x"]; l = downward(longest(f1.lines("ax", 0.))); buttons(s, spots(l.even(.002, 2), .014, .030), .0054, "dome")
    c = collar(s, whole, cl, None, .0034, piping=pipe, pipe_r=.0013, h=.036, back=.042, round_=.010, gap=.010); s.collar = c; white = ("linen", dict(color="#e4dfd4", thread=.0011, sheen=.2)); i = Collar(s, whole, h=.043, back=.049, gap=.012, round_=.010, lean=.11, tight=.0055, like=c); collar_plain(s, i, white, .0018)
    q, n = c.at(np.array([.068]), np.array([.5]), c.thick / 2); pin(s, q[0], n[0], .019, "shield", name="badge"); [s.add("shoulder seam", T.tube(l.even(.002, 3), .0011, 7), pipe) for l in body.lines("s1", 0., .05)]


def collar_plain(s, c, stuff, thick=.002, name="inner collar", low=.25):
    e0, e1 = c.ends(); u = np.linspace(e0, e1, 240); t = c.top(u)[:, None] * np.linspace(low, 1, 12)[None]; U = np.repeat(u[:, None], 12, 1)
    for d in (1, -1): p, n = c.at(U, t, d * thick / 2); q = T.grid(240, 12); s.add(name, (p.reshape(-1, 3), q if d > 0 else q[:, ::-1], np.stack([U * c.len, t * c.height(U)], -1).reshape(-1, 2)), stuff)
    s.add(name, T.tube(c.edge(), thick * .55, 8), stuff); s.top = max(s.top, c.rows[-1][:, 2].max())


@outfit
def obsidian(s, fur=True, teeth=True):
    """The dress of the ice: scales of black iron sewn on hide, crossed straps with a ring, teeth on a cord, a white pelt over one shoulder."""
    p = s.pal; b = s.b; pit = b.pit; k = coat(s, "hide", "leather", pad=False, thick=.008, sleeve=.006, close=.03, blur=.010, folds=.45, chest=.25, raised=30.); x, y, z = values(k); front = y < b.neck[1]; ax = np.abs(x); k.v["s1"] = k.v["arm"]; k.v["scoop"] = k.v["neck"] - np.where(front, .012 + .030 * np.exp(-(ax / .03) ** 2), .004); hide = ("leather", dict(color=p.hide, wear=.7, grain=.0030, seams=("s1",))); body = k.clip("scoop"); s.add("hide", body, hide); th = ("leather", dict(color="#a08a66", wear=.2)); s.cover.append(lambda q: (q[:, 2] < pit[2] - .095)); [s.add("hem", T.tube(l.even(.002, 3), .0036, 9), hide) for l in body.rims(.05, "scoop")]
    for l in body.lines("scoop", .010, .05): s.add("lacing", T.stitches(l.even(.002, 3), .0095, .0040, .0011, .0004, lean=.9), th)
    # Scales, row over row, each a small bent plate with a hole and a rivet.
    n = 9; a, r = np.meshgrid(np.linspace(-1, 1, n), np.linspace(0, 1, n), indexing="ij"); w = np.where(r < .45, 1, np.sqrt(np.clip(1 - ((r - .45) / .55) ** 2, 0, 1))); P = np.stack([a * .0118 * w, -r * .031 + .010, .0030 * (1 - (a * w) ** 2) + .0012 * r], -1); P[:, 0, 2] -= .001; one = (P.reshape(-1, 3), T.grid(n, n)[:, ::1], P.reshape(-1, 3)[:, :2]); one = one if np.cross(P[1, 0] - P[0, 0], P[0, 1] - P[0, 0])[2] > 0 else (one[0], one[1][:, ::-1], one[2]); g = s.rng; parts, riv = [], []; edge = T.tube(T.Line(np.r_[P[0], P[1:, -1], P[-1][::-1][1:]] + [0, 0, .0002], np.tile([[0, 0, 1.]], (n * 3 - 2, 1))), .0008, 6); one = T.join([one, edge]); sc, i = 1.0, 0
    for zz in np.arange(pit[2] - .30, pit[2] - .012, .0165):
        i += 1; xs = np.arange(-.150, .151, .0215) + (.01075 if i % 2 else 0); q, m = body.shot(xs, np.full(len(xs), zz), -1, .0024); ok = (m[:, 1] < -.30) & (np.interp(np.abs(xs), [0, .04, .10, .15], [pit[2] - .055, pit[2] - .035, pit[2] - .004, pit[2] + .01]) > zz) & (np.abs(q[:, 0]) < abs(b.shoulder_l[0]) - .028)
        for c_, m_ in zip(q[ok], m[ok]): m_ = m_ + g.normal(0, .055, 3) + [0, 0, -.10]; c_ = c_ + [g.normal(0, .0011), 0, g.normal(0, .0014)]; g.random() < .975 and parts.append(T.place(one, c_, m_, (g.normal(0, .10), 0, 1), g.uniform(.90, 1.08))); riv.append((c_ + m_ * .0030 + [0, 0, .004], m_))
    s.add("scales", T.join(parts), ("metal", dict(color="iron", rough=.40, hammer=.10, old=.8, patina="#1d120b", scratch=1.))); s.add("scale rivets", T.join([T.place(T.lathe([(1e-5, .0011), (.0012, .0008), (.0016, 0)], 8), a_, m_) for a_, m_ in riv]), ("metal", dict(color="bronze", rough=.4)))
    g2 = over(s, .012, .03, .01); sk = body.moved(.0068); sk.v = body.v; strap = ("leather", dict(color="#4a3322", wear=.8)); hub = body.shot(.012, pit[2] - .115, -1, .010)
    for m, e in ((1, .125), (-1, -.118)): a0 = body.shot(e, pit[2] + .028, -1, .010)[0]; l = T.line([a0, (a0 + hub[0]) / 2 + [0, -.004, 0], hub[0]], .003); q, m_ = body.lay(l.p, .0085); l = T.Line(q, m_).even(.003, 3); s.add("strap", T.ribbon(l, .030, None, .0, .0034, 11), strap); [s.add("strap stitches", T.stitches(T.Line(l.p + l.b * d + l.n * .0034, l.n), .0050, .0022, .0007), th) for d in (.012, -.012)]; studs(s, T.Line(l.p + l.n * .003, l.n), .030, .0038, "iron", "studs")
    l = T.line([hub[0], body.shot(-.03, pit[2] - .19, -1, .010)[0], body.shot(-.06, pit[2] - .27, -1, .010)[0]], .003); q, m_ = body.lay(l.p, .0085); s.add("strap", T.ribbon(T.Line(q, m_).even(.003, 3), .034, None, .0, .0034, 11), strap); u = np.linspace(0, 2 * np.pi, 80, endpoint=False); o = np.stack([np.cos(u) * .025, np.sin(u) * .025, np.zeros(80)], 1); up = np.tile([[0, 0, 1.]], (80, 1)); s.add("iron ring", T.place(T.tube(T.Line(o, up, True), .0044, 12), hub[0] + hub[1] * .006, hub[1]), ("metal", dict(color="iron", rough=.4, old=.6, hammer=.4)))
    if teeth:
        N = poncho(s, s.f, np.linspace(0, 360, 181)[:-1], .20, 61, .002, .012, .006, ring=on_neck(s, s.f, .030)); N.loop = True; sg = -1 if _inward(N) else 1; u = np.linspace(0, 1, 721)[:-1]; q, m = N.at(u, (.016 + .048 * (.5 + .5 * np.cos(u * 2 * np.pi)) ** 2) / .20); m = m * sg; l = T.Line(q + m * .001, m, True).even(.002, 3); s.add("cord", T.rope(l, .0017, 2, .006), strap); t = np.linspace(0, 1, 12); rg = s.rng
        for j in np.r_[np.arange(0, 9), -np.arange(1, 9)]:
            h = .034 * (1 - .055 * abs(j)) * rg.uniform(.85, 1.1); at = l.at(np.array([(j * .0155) % l.length]))[0:2]; a_, m_ = at[0][0], at[1][0]; d = np.array([0, 0, -1.]); d = d - m_ * (d @ m_) * .8; d /= np.linalg.norm(d); side = np.cross(m_, d); pth = a_ + m_ * .0025 + d * (t * h)[:, None] + side * (np.sin(t * 1.6) * h * .20 * (1 if j >= 0 else -1))[:, None] + m_ * (np.sin(t * np.pi) * .002)[:, None]; s.add("tooth", T.tube(T.Line(pth, np.tile(m_, (12, 1))), .0040 * (1 - t ** 1.6) + .0005, 9), ("bone", dict(color="#d6c6a2")))
            if j % 3 == 0: s.add("bead", T.tube(T.Line(pth[:2] - d * .002, np.tile(m_, (2, 1))), .0052, 10), ("metal", dict(color="bronze", rough=.4, old=.5)))
    if fur: g3 = over(s, .012); P = poncho(s, g3, np.linspace(30, 188, 121), .23, 41, .008 + .024 * np.sin(np.pi * np.linspace(.06, 1, 41))[None] * np.ones((121, 1)), .08, .02, .006); fl = _inward(P); P = P.flip() if fl else P; cloth2(s, "pelt", P, ("leather", dict(color="#6b5d4c", wear=.2)), None, .004, 2); q, m, t, uv = seed_on(s, P, 120000); pelt(s, "pelt fur", q, m, t, .050 * (.55 + .45 * smooth(uv[1], 0, .25)), "#c2b8a8", "#ffffff", "#efe8db", white=.35, clump=.75, lie=.52)
    s.top = max(s.top, pit[2] + .03)


@outfit
def brocade(s, figure=None, ground=None, chain=True):
    """The coat of a rich Silver: heavy silk with a pattern woven in metal, wide lapels of satin, a cravat with a pearl."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "brocade", "velvet", thick=.009, folds=.30, chest=.06); x, y, z = values(k); front = y < b.neck[1]; ax = np.abs(x); k.v["s1"] = k.v["arm"]; br = ("brocade", dict(ground=ground or p.cloth, figure=figure or p.trim, img="damask", size=.105, seams=("s1",))); sat = ("silk", dict(color=p.hide, rough=.40, crumple=.07)); vest = ("brocade", dict(ground=p.second, figure=p.trim, img="damask", size=.05)); shirt_ = ("linen", dict(color="#ece8df", thread=.0010, sheen=.3))
    op = np.where(front, ax - .070 * smooth(z, pit[2] - .30, pit[2] + .02) - .004, .05); k.v["open"] = op; coat_ = k.clip("neck").clip("open"); s.add("coat", coat_.moved(.0030), br); s.cover.append(under(s)); [s.add("coat edge", T.tube(l.even(.002, 3), .0018, 8, lift=.0030), sat) for l in coat_.rims(.05, "open")]; inner = whole.moved(-.0010); inner.v = whole.v; inner.v["ves"] = np.where(front, .10 - ax, -.05); ve = inner.clip("neck").clip("ves"); s.add("waistcoat", ve, vest); ve.v["m"] = ve.v["x"]; l = downward(longest(ve.lines("m", 0.))); buttons(s, spots(l.even(.002, 3), .100, .026), .0058, "dome")
    # Lapels: a shawl of satin that rolls over at the neck and runs down along the opening.
    wide = .026 + .040 * smooth(pit[2] + .03 - z, 0, .10) * smooth(z, pit[2] - .34, pit[2] - .10); k.v["lap"] = np.minimum(np.where(front, wide - op, .034 - k.v["neck"]), .2); lp = layer(s, "lapel", k.clip("neck").clip("open"), "lap", sat, .0085, edge_r=.0036, more=("open",)); [s.add("lapel piping", T.tube(l.even(.002, 3), .0011, 7, lift=.0008), ("thread", dict(color=p.trim))) for l in lp.lines("lap", .0055, .05)]
    c = collar(s, whole, sat, None, .0062, h=.040, back=.062, gap=.125, round_=.030, lean=-.05, flare=.16, tight=.014); s.collar = c; i = Collar(s, whole, h=.050, back=.054, gap=.004, round_=.010, lean=.10, tight=.006); collar_plain(s, i, shirt_, .002, low=0.); cravat(s, whole, ("silk", dict(color="#e9e3d6", rough=.40, crumple=.12)), p)
    if chain: q0 = whole.shot(.062, pit[2] - .115, -1, .012)[0]; q1 = whole.shot(-.006, pit[2] - .150, -1, .004)[0]; t = np.linspace(0, 1, 60)[:, None]; w = q0 + (q1 - q0) * t; w[:, 2] -= .028 * 4 * (t * (1 - t))[:, 0]; w = whole.lay(w, .006); s.add("watch chain", T.rope(T.Line(*w), .0015, 2, .0055), ("metal", dict(color=p.trim, rough=.2)))
    q, n = lp.shot(.076, pit[2] - .055, -1, .003); sign(s, q, n, .023, metal=p.trim)


def cravat(s, skin, stuff, p, gem=True):
    """A silk cloth tied round the high collar, with a knot and two falls."""
    b = s.b; pit = b.pit; phi = np.linspace(180, 540, 121)[:-1]; a = np.radians(phi); d = heading(phi); nv = 25; v = np.linspace(0, 1, nv)[None]; h = pit[2] + (b.nape[2] - pit[2]) * (.5 - .5 * np.cos(a)); R = np.hypot(d[:, 0] * (s.nr[0] - .003), d[:, 1] * (s.nr[1] - .000))[:, None] + .004 + .006 * np.sin(v * np.pi) + .0022 * np.abs(np.sin(v * 9 + np.sin(a)[:, None] * 2)); P = s.nc * [1, 1, 0] + d[:, None] * R[..., None]; P[..., 2] = h[:, None] + .034 - .030 * v + .001; P = Sheet(P, True); cloth2(s, "cravat band", P, stuff, None, .0018, 2, flip=_inward(P)); f0 = skin.shot(0., pit[2] - .010, -1, .010)
    for m, z1, tw in ((-1, -.105, .010), (1, -.120, -.004)):
        nu, nv = 41, 45; u = np.linspace(-1, 1, nu)[:, None]; v = np.linspace(0, 1, nv)[None]; w = .010 + .026 * v ** .7; X = tw * v + u * w + m * .003; Z = pit[2] + .004 + (z1 - .004) * v - .006 * np.abs(u) * v; q, n = skin.shot(X, Z, -1, 0.); rip = .0045 * np.abs(np.sin(u * 5.5 + m + v * .8)) * (1 - .3 * v); lift = .008 + (.0055 if m > 0 else 0) + rip + .012 * np.exp(-(v / .18) ** 2) + .002 * np.cos(u * 1.5); q = q + n * lift[..., None] * np.ones_like(X)[..., None]; sh = Sheet(q); cloth2(s, "cravat fall", sh, stuff, None, .0016, 2, flip=(sh.skin().n[:, 1].mean() > 0))
    g = T.lathe([(1e-5, .0125), (.006, .0118), (.0105, .0085), (.0128, .003), (.0120, -.002), (.008, -.005)], 32); kn = (g[0] * [1.05, .95, 1.0] * (1 + .05 * np.sin(np.arctan2(g[0][:, 1], g[0][:, 0]) * 5))[:, None], g[1], g[2]); at = f0[0] + np.array([0, -.004, .004]); s.add("cravat knot", T.place(kn, at, (0, -1, .2)), stuff)
    if gem: q = at + np.array([0, -.016, -.032]); q, n = skin.shot(0., pit[2] - .044, -1, .030); st = T.lathe([(1e-5, .0056), (.0030, .0050), (.0052, .0030), (.0060, 0), (.0054, -.0016)], 24); s.add("pin stone", T.place(st, q, n), ("enamel", dict(color=p.accent))); s.add("pin setting", T.place(T.lathe([(.0056, .0008), (.0070, .0026), (.0084, .0016), (.0086, -.001), (.007, -.003)], 28), q, n), ("metal", dict(color=p.trim, rough=.18)))


@outfit
def clerk(s, pens=True):
    """The coat of a Copper: narrow, brown, buttoned to the chin, and full of small pockets, each for one kind of paper."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "clerk", "wool", thick=.0065, folds=.45, chest=.08); x, y, z = values(k); front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; k.v["s2"] = np.where(front, np.abs(x) - (.105 + .5 * np.clip(pit[2] - .06 - z, 0, .2) ** 2), .05); cl = ("wool", dict(color=p.cloth, seams=("s1",), sheen=.3)); dark = ("velvet", dict(color=p.hide)); th = ("linen", dict(color=p.accent)); pipe = ("thread", dict(color=p.trim)); body = k.clip("neck"); s.add("coat", body, cl); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y); k.v["flap"] = np.where(front, x + .012, -.05); f1 = layer(s, "front", k.clip("neck"), "flap", cl, .0020, soft=("far",), stitch=th, inset=.0035); f1.v["c"] = f1.v["x"]; l = downward(longest(f1.lines("c", 0.))).even(.002, 2); buttons(s, spots(l, .010, .0175), .0050, "dome")
    for x0, z0, w, h in ((.060, -.062, .038, .034), (.106, -.066, .040, .040), (.060, -.104, .038, .036), (.106, -.114, .040, .042), (.062, -.150, .042, .040), (.110, -.162, .040, .040), (-.052, -.058, .040, .032), (-.100, -.070, .042, .046), (-.052, -.098, .040, .036), (-.100, -.126, .042, .052), (-.054, -.144, .042, .042)): own = pens and x0 == -.100 and z0 == -.070; pocket(s, f1 if x0 > 0 else whole, x0, pit[2] + z0, w, h, cl, th, flap=not own, button_=(.0038, "dome"), lift=.0074 if own else .0022)      # the pocket of the pens is open and deep
    c = collar(s, whole, dark, None, .0036, piping=pipe, pipe_r=.0014, h=.040, back=.046, round_=.012, gap=.016); s.collar = c; white = ("linen", dict(color="#e9e3d5", thread=.0011, sheen=.2)); i = Collar(s, whole, h=.050, back=.055, gap=.018, round_=.004, lean=.10, tight=.0055, like=c); collar_plain(s, i, white, .0018)
    for m in (1, -1): q, n = c.at(np.array([.07 if m > 0 else .93]), np.array([.5]), c.thick / 2); sign(s, q[0], n[0], .019, metal=p.trim, name="collar sign")
    if pens:
        # They stand in the pocket: from 2 cm under its edge up along the chest, with the clip outside.
        for dx, cl_, h in ((-.112, "copper", .024), (-.101, "black", .031), (-.090, "silver", .020)):
            top = pit[2] - .047; (a, e), m = whole.shot(np.array([dx, dx + .001]), np.array([top - .020, top + h]), -1, .0040); n = m.mean(0) / np.linalg.norm(m.mean(0)); mid = whole.shot(dx, top, -1, .0040)[0]; t = np.linspace(0, 1, 30)[:, None]; out = max(0., float((mid - a - (e - a) * .4) @ n)); a, e = a + n * out, e + n * out; col = ("metal", dict(color=cl_, rough=.25)); s.add("pen", T.tube(T.Line(a + (e - a) * t, np.tile(n, (30, 1))), np.interp(t[:, 0], [0, .95, .985, 1], [.0029, .0029, .0022, .0008]), 14), col)
            c = np.stack([e + (a - e) * .06 + n * .0030, e + (a - e) * .08 + n * .0052, mid + n * (.0062 + out), mid - [0, 0, .010] + n * .0064]); s.add("clip", T.tube(T.line(c, .001), .0010, 8), ("metal", dict(color="copper" if cl_ == "black" else cl_, rough=.2)))
    necklace(s, "chain", form=over(s, .010), off=.003, metal="copper", gem=p.hide)


@outfit
def violet(s, wing=True):
    """The coat of a Violet, who would rather be stared at: shot silk, one side of the collar a great pleated wing, petals over one shoulder, stones along a crooked closing."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "violet", "silk", thick=.006, folds=.5, chest=.12); x, y, z = values(k); front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; si = ("silk", dict(color=p.cloth, second=p.lining, rough=.32, seams=("s1",), crumple=.06)); li = ("silk", dict(color=p.lining, second=p.accent, rough=.36, crumple=.06)); pipe = ("thread", dict(color=p.trim)); body = k.clip("neck"); s.add("coat", body, si); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y); t = pit[2] + .01 - z; e = .050 - 1.35 * np.clip(t, 0, .085) + .9 * np.clip(t - .085, 0, .08) - 1.1 * np.clip(t - .165, 0, .3); k.v["flap"] = np.where(front, x - e, -.05) * .62; f1 = layer(s, "flap", k.clip("neck"), "flap", li, .0030, piping=pipe, soft=("far",)); l = downward(longest(f1.lines("flap", .012))).even(.002, 3); st = T.lathe([(1e-5, .0060), (.0035, .0053), (.0062, .0030), (.0070, 0), (.0062, -.002)], 24); se = T.lathe([(.0064, .0008), (.0080, .0028), (.0095, .0016), (.0097, -.001), (.008, -.003)], 28); sp = spots(l, .024, .034); s.add("stones", T.join([T.place(st, a, n) for a, n in sp]), ("enamel", dict(color=p.accent))); s.add("settings", T.join([T.place(se, a, n) for a, n in sp]), ("metal", dict(color=p.trim, rough=.18)))
    c = collar(s, whole, si, li, .0034, piping=pipe, h=.050, back=.056, round_=.012, gap=.012); s.collar = c
    if wing:
        # A fan of pleats that rises from the seam of the collar, from the throat round the left side to the back.
        nu, nv = 241, 33; u = np.linspace(.02, .60, nu)[:, None]; v = np.linspace(0, 1, nv)[None]; q, n = c.at(np.repeat(u, nv, 1), np.zeros((nu, nv)), .004); t_ = (u - .02) / .58; h = .050 + .115 * np.sin(np.clip(t_ * 1.12, 0, 1) * np.pi) ** .8; o = np.stack([n[..., 0], n[..., 1], 0 * n[..., 0]], -1); o /= np.linalg.norm(o, axis=-1, keepdims=True); pl = np.arcsin(np.sin(t_ * 24 * np.pi) * .985) / 1.5; P = q + np.array([0, 0, 1.]) * (h * v * (1 - .16 * v))[..., None] + o * (h * (.10 + .62 * v ** 1.6) * v + .010 * pl * (.35 + v))[..., None]; W = Sheet(P); cloth2(s, "wing", W, li, si, .0016, 2, flip=_inward(W)); s.add("wing edge", T.tube(W.finer(2).line((0, 1), 1., 0., 900), .0016, 8), pipe); s.top = max(s.top, P[..., 2].max())
        g = over(s, .010); sh = Shoulder(s, "r", s.f.plus(pads(b)), .012)
        for r in range(5, -1, -1):
            m = 8 - r % 2
            for j in range(m):
                th = (j - (m - 1) / 2) * 21; ps = -40 + r * 21; a, w = np.meshgrid(np.linspace(0, 1, 21), np.linspace(-1, 1, 13), indexing="ij"); wd = np.sin(np.pi * a ** .62) ** .75 * (1 - .12 * a) + .012; q, n = sh.at(ps + a * 46, th + w * wd * 13.0 + 3 * np.sin(j * 2.1 + r) * a, .003 + .020 * a ** 1.6 + .0035 * np.abs(w) ** 1.5 * wd + .0012 * np.cos(w * 9) * wd); pe = Sheet(q); c_ = q.reshape(-1, 3).mean(0) - sh.c; fl = (pe.skin().n.mean(0) @ c_) < 0; cloth2(s, "petal", pe, li if r % 2 else si, None, .0010, 1, flip=fl, edge=False); e = np.r_[pe.P[:, 0], pe.P[::-1, -1]]; en = np.r_[pe.skin().n.reshape(pe.P.shape)[:, 0], pe.skin().n.reshape(pe.P.shape)[::-1, -1]] * (-1 if fl else 1); s.add("petal edge", T.tube(T.Line(e, en), .00075, 6), pipe); s.add("petal rib", T.tube(pe.line((0, 1), .5, .0008 * (-1 if fl else 1), 20), .0006, 5), pipe)


@outfit
def rebel(s, patch=True):
    """The jacket of the Rising: black canvas, patched, a plate from a dead man on one shoulder, a red cloth at the neck, the slingBlade."""
    p = s.pal; b = s.b; pit = b.pit; k = whole = coat(s, "rebel", "linen", thick=.008, folds=.75, chest=.25, grow=1.02); x, y, z = values(k); front = y < b.neck[1]; k.v["s1"] = k.v["arm"]; cl = ("linen", dict(color=p.cloth, thread=.0022, dust=.4, dirt=.16, seams=("s1",))); th = ("linen", dict(color="#8a7a66")); body = k.clip("neck"); s.add("jacket", body, cl); s.cover.append(under(s)); k.v["far"] = np.minimum(-k.v["arm"] - .004, b.neck[1] - .03 - y); k.v["flap"] = np.where(front, x + .020, -.05); f1 = layer(s, "front", k.clip("neck"), "flap", cl, .0036, soft=("far",), stitch=th, inset=.006); f1.v["c"] = f1.v["x"]; l = downward(longest(f1.lines("c", 0.))).even(.002, 2); buttons(s, spots(l, .050, .055), .0085, "flat", "iron"); pocket(s, f1, .084, pit[2] - .120, .072, .068, cl, th, button_=(.0062, "flat", "iron")); pocket(s, whole, -.086, pit[2] - .120, .068, .068, cl, th, button_=(.0062, "flat", "iron"))
    c = collar(s, whole, cl, ("leather", dict(color=p.hide)), .0052, h=.046, back=.056, round_=.016, gap=.050, lean=-.04, flare=.10, tight=.012); s.collar = c; s.add("collar stitches", T.stitches(c.line(lambda u: c.top(u) - .006 / c.height(u), lift=c.thick / 2)), th); scarf_(s, p.accent, form=s.f.below(max(b.nape[2], pit[2]) + .10).over(.010, .02, .009), rows=4, fat=.022, rise=.046, stuff=("linen", dict(color=p.accent, thread=.0024, slub=1.6, dust=.3, dirt=.3))); hardshoulder(s, "l", s.f.plus(pads(b)), ("paint", dict(color=p.accent, wear=1.)), None, p)
    if patch: q, n = whole.shot(-.080, pit[2] - .055, -1, .0015); sign(s, q, n, .040, "rising", metal="#b9ab95", depth=.0012)
