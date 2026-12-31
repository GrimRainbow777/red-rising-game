"""Clothes and armor for the portraits, from the collar to the lower edge of the bust.

    import base, dress
    b = base.load(...)                              # base.py
    d = dress.wear(b, "uniform", house="augustus")  # hangs the arms of b.obj down, dresses it, hides the skin under the cloth
    d.objects                                       # the new objects of Blender, all children of nothing: turn them together with b.obj
    d.neck                                          # how high the collar stands (z), so that hair and beard can make room

OUTFITS lists what there is. Every outfit takes pal=Pal(...) for its colors or house="lune" for those of a House, seed for small differences, and its own words (see the function of the outfit).
Without Blender: tailor(points of the body, outfit, ...) gives the same clothes as arrays, d.parts.
"""
import dataclasses
import numpy as np
import dress_form as D, dress_sim as S, dress_trim as T
from dress_form import base


@dataclasses.dataclass
class Pal:
    """The colors of a wardrobe. cloth: the garment, lining: what shows inside and at the edges, trim: the metal, accent: sash, enamel and piping, hide: leather and straps, mark: the emblem that is worn."""
    cloth: str = "#17161a"; lining: str = "#7d1a1c"; trim: str = "gold"; accent: str = "#8f1a1d"; hide: str = "#2a1a12"; mark: str = "society"; plate: str = "#0c0c0f"; second: str = "#c9c2b2"


HOUSES = dict(
    augustus=Pal("#211f24", "#8c1418", "gold", "#94151a", "#26150f", "augustus", "#0b0a0d", "#3a0c0e"),
    bellona=Pal("#16264f", "#c3ccd8", "silver", "#2f62b5", "#1d2230", "bellona", "#17264a", "#8fa3c4"),
    julii=Pal("#1d1b20", "#d2500c", "gold", "#e2600f", "#1b1311", "julii", "#0d0c0e", "#5a1f06"),
    lune=Pal("#d9d3c6", "#4b2f78", "palegold", "#553a86", "#c9bda6", "lune", "#e2dccf", "#6a4c9c"),
    telemanus=Pal("#4d1513", "#2e1a10", "bronze", "#7c1f19", "#3a2114", "telemanus", "#3a1412", "#6e4524"),
    raa=Pal("#5d6670", "#2c343d", "steel", "#7d8b98", "#3a3f44", "raa", "#4a525b", "#c5ccd2"),
    society=Pal("#1b1b1f", "#5c5c64", "gold", "#8a7440", "#241c16", "society"),
    rising=Pal("#2a1512", "#6e1a14", "iron", "#a8241a", "#30201a", "rising", "#5a1512"))


class Fit:
    """One person at the tailor. Parts are arrays until wear() makes objects of them."""
    def __init__(s, points, pal, seed=0):
        s.b = D.Body(points); s.f = D.form(s.b); s.pal = pal; s.rng = np.random.default_rng(seed); s.seed = seed; s.parts = []; s.cover = []; s.top = s.b.pit[2]; b = s.b
        s.nc = np.array([0, (b.pit[1] + b.nape[1]) / 2, (b.pit[2] + b.nape[2]) / 2]); s.nr = np.array([abs(points[base.MARKS["neck_base_l"], 0]) + .012, (b.nape[1] - b.pit[1]) / 2 + .008])

    def add(s, name, part, stuff, sub=0, **vals):
        """part: a Skin or (points, faces, uv[, height]). stuff: (name of a function in dress_stuff.py, its arguments)."""
        if isinstance(part, T.Skin): p, q = part.p, part.q; uv = part.v.get("uv", np.stack([p[:, 0], p[:, 2]], 1)); vals = {**{k: a for k, a in part.v.items() if k.startswith(("s1", "s2", "s3", "s4", "h", "k", "wear"))}, **vals}
        else:
            p, q, uv = part[:3]
            if len(part) > 3: vals = {"h": part[3], **vals}
        s.parts.append(dict(name=name, p=np.asarray(p, float), q=np.asarray(q), uv=np.asarray(uv, float), stuff=stuff, sub=sub, vals=vals)); return part

    def around(s, p):
        """Distance to the neck as seen from above: 0 on the seam of the collar, more outside, in meters."""
        return (np.hypot(p[:, 0] / s.nr[0], (p[:, 1] - s.nc[1]) / s.nr[1]) - 1) * s.nr.mean()


# ------------------------------------------------------------ small helpers

def smooth(x, a, b): t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def longest(ls):
    """Of several lines the one that runs down the breast."""
    return max(ls, key=lambda l: np.ptp(l.p[:, 2]) - np.ptp(l.p[:, 0]) * .8 - .2 * (l.p[:, 1].mean() > 0))
def spots(l, first, step, last=.0): x = np.arange(first, l.length - last, step); p, n, t = l.at(x); return list(zip(p, n))


def under(s, high=.012):
    """The skin below the seam of the collar cannot be seen."""
    c = s.nc; d = (s.b.nape[2] - s.b.pit[2]) / (s.b.nape[1] - s.b.pit[1])
    def f(p): return (p[:, 2] < s.b.pit[2] + (p[:, 1] - s.b.pit[1]) * d + high - .022 * np.exp(-(p[:, 0] / .030) ** 2) * (p[:, 1] < c[1]) + np.clip((s.around(p) + .012) * 6, 0, .035)) & (p[:, 2] < s.b.nape[2] + .12)
    return f


# ------------------------------------------------------------ the coat under everything

def pads(b, out=.008, up=.026, r=.030):
    c = []
    for sh, m in ((b.shoulder_l, 1), (b.shoulder_r, -1)): c.append((np.array([m * .115, b.neck[1] + .012, b.nape[2] - .012]), np.array([sh[0] + m * out, sh[1] + .004, sh[2] + up]), .022, r))
    return c


REGION = {}
def region(level, elbow=.6):
    """The quads of the body that a coat covers: ribs to neck, and the arms down to the elbow."""
    def make():
        w = D.weights(); arm = w["upperarm_l"] + w["upperarm_r"]; low = w["lowerarm_l"] + w["lowerarm_r"]; t = w["spine_02"] + w["spine_03"] + w["clavicle_l"] + w["clavicle_r"]
        return D.Cut((t + arm + low * elbow > .55) | ((w["neck_01"] > .01) & (w["head"] < .45)), level)
    return D.once(("region", level, elbow), make)


def coat(s, key="coat", stuff="wool", pad=True, thick=.007, sleeve=.007, close=.045, blur=.014, folds=.4, chest=.05, raised=38., grow=1.01, bend=.002, form=None, steps=70, neck=0., hold=.12, padding=None, detail=1):
    """A coat that fits: cut for arms that are a little raised, as tailors do, and then hung on a body whose arms are down, which gives the folds at the armpit and along the sleeve.
    folds / chest: how much cloth breaks into folds on the sleeve and on the padded front. Values of the result: x y z (where the cloth lay before it fell, for drawing seams), neck, arm (distance to the seam of the sleeve, outside is more)."""
    b, w = s.b, D.weights(); up = D.once(("raised", s.b.rest.tobytes(), raised), lambda: (lambda u: (u, D.form(u)))(D.Body(b.rest, arms=raised))); pd = pads if padding is None else padding; g = form or (s.f.plus(pd(b)) if pad else s.f); gu = up[1].plus(pd(up[0])) if pad else up[1]
    c = region(1); a = np.clip(c.S @ (b.arm["l"] + b.arm["r"]), 0, 1); off = thick + sleeve * a
    def lay(g, b): p = c.S @ b.v; p = g.snap(p, off, close, blur); p = D.even(p, c.q, 6); return g.snap(p, off, close, blur, only=True)
    p, rest = lay(g, b), lay(gu, up[0]); at = p.copy(); nk = s.around(p) - neck; nk = np.where(p[:, 2] > b.pit[2] - .09, nk, .1); nk = np.where((p[:, 2] > b.pit[2] + .045) & (np.abs(p[:, 0]) < .06), -.02, nk)
    h = np.where(nk < .004, 1., hold * np.clip(1 - a * 2.5, 0, 1) * np.clip((p[:, 2] - b.pit[2] + .25) / .1, 0, 1)); pr = np.clip(folds * chest + a * 2.2 * folds, 0, folds); k = dict(close=.012, blur=.004, friction=.4, gap=thick * .65, grow=grow, bend=bend)
    p = S.fall(key + "1", p, c.q, g, stuff, steps, rest=rest, hold=h, press=pr, **k); p = D.even(p, c.q, 2); A, q = D.split(c.q, len(p)); h2 = A @ h
    p = S.fall(key + "2", A @ p, q, g, stuff, 14, rest=A @ rest, hold=np.where(h2 > .99, 1, h2), press=A @ pr, **k); B, q = D.split(q, len(p)); C = (B @ A).tocsr(); p = B @ p; at = C @ at
    if detail > 1: E, q = D.split(q, len(p)); C = (E @ C).tocsr(); p, at = E @ p, E @ at
    m = np.sign(at[:, 0]); x = np.abs(at[:, 0]); sh = abs(b.shoulder_l[0]); z0, z1 = b.shoulder_l[2] + .05, b.shoulder_l[2] - .10; t = np.clip((z0 - at[:, 2]) / (z0 - z1), 0, 1); hole = sh + .014 - .050 * np.sin(t * np.pi / 2) ** 1.5 - .008 * np.sin(t * np.pi); arm = np.minimum((x - hole) * .96, (C @ a - .22) * .12)
    r = T.Skin(p, q, x=at[:, 0], y=at[:, 1], z=at[:, 2], neck=C @ nk + TUCK, arm=arm, a=C @ a, uv=_grain(at, C @ a, b)); r.S = C; r.p = r.p - r.n * (.0045 * np.clip(1 - r.v["neck"] / TUCK, 0, 1.5) * (np.abs(r.v["neck"]) < .02))[:, None]; return r     # what goes on under the collar sinks behind it


def _grain(at, a, b):
    """How the threads run: upright on the body, along the arm on the sleeves."""
    lift = np.arctan2(at[:, 1] - b.neck[1], .22) * .22; return np.stack([at[:, 0] + np.sign(at[:, 0]) * lift * .4, at[:, 2] + lift * .5], 1)


def roll(l, r): return T.tube(l, r, 8)


def layer(s, name, skin, val, stuff, lift=.0024, edge=None, edge_r=None, piping=None, pipe_r=.0015, soft=(), more=(), stitch=None, inset=.005):
    """A second piece of cloth on a coat: cut out where val > 0, lifted, with a rolled or piped edge. more: values that cut it too. soft: values where it runs into the coat without an edge."""
    if "neck" in skin.v: skin = skin.clip(skin.v["neck"] - TUCK * .7)      # only the coat goes on under the collar, a second layer would push through it
    k = skin.clip(val)
    for v in (*more, *soft): k = k.clip(v)
    up = np.ones(len(k.p))
    for v in soft: t = np.clip(k.v[v] / .02, 0, 1); up *= t * t * (3 - 2 * t)
    k = k.moved(lift * up + .0002); s.add(name, k, stuff); r = edge_r or max(.0009, lift * .5)
    for v in (val, *more):
        for i, l in enumerate(k.rims(.01, v)):
            e = l.even(.0025, 2.5); s.add(f"{name} edge", T.tube(T.Line(e.p - e.n * r * .9, e.n, e.loop), r, 8), edge or stuff)
            if piping: s.add(f"{name} piping", T.tube(T.Line(e.p - e.n * .0003, e.n, e.loop), pipe_r, 8), piping)
        if stitch:
            for l in k.lines(v, inset, .02): s.add(f"{name} stitches", T.stitches(l.even(.002, 2)), stitch)
    return k


# ------------------------------------------------------------ collars

TUCK = .003                                      # so far the cloth goes on under the seam of the collar


class Collar:
    """A standing collar as a surface: at(u, v) with u from the left end of the opening round the back to the right end (0..1) and v from the seam up (0..1). Everything that sits on a collar is made from this function."""
    def __init__(s, fit, skin, h=.056, back=.060, lean=.10, gap=.006, round_=.018, inset=.0, seat=.001, tight=.007, flare=0., like=None):
        l = skin.lines("neck", TUCK)[0]; p = l.p[:-1] if l.loop else l.p; i = int(np.argmin(np.abs(p[:, 0]) + 9 * (p[:, 1] > fit.nc[1]))); p = np.roll(p, -i, 0)
        if p[min(6, len(p) - 1), 0] < p[0, 0]: p = np.roll(p[::-1], 1, 0)
        p = unfold(np.r_[p, p[:1]], fit); n = np.zeros_like(p); n[:, 2] = 1; e = T.Line(p, n).even(.0025, 4); m = len(e.p); s.len = e.length; s.fit = fit; s.gap, s.round, s.h, s.back = gap, round_, h, back; s.u = np.linspace(0, 1, m); s.seam = e.p - [0, 0, seat]
        c = fit.nc; d = s.seam - c; out = np.stack([d[:, 0] / fit.nr[0] ** 2, d[:, 1] / fit.nr[1] ** 2, np.zeros(m)], 1); s.out = out / np.linalg.norm(out, axis=1, keepdims=True); s.lean, s.tight, s.flare = lean, tight, flare; f = fit.f; s.cap = None; H = s.height(s.u); s.rows = []
        # Where the jaw is low, the collar is lower, or the chin would stand in it.
        z = np.arange(.012, H.max() + .010, .002); up = f.at(f.field(), (s.seam[:, None] + s.out[:, None] * (tight - .001) + np.array([0, 0, 1.]) * z[:, None]).reshape(-1, 3)).reshape(m, -1); base_ = np.maximum(up[:, :3].max(1), .001)[:, None]; hit = (up < np.minimum(base_ * .6, .002)) & (z > .016); cap = np.where(hit.any(1), z[hit.argmax(1)] - .005, 1.); cap = T.nd.minimum_filter1d(cap, 9, mode="wrap"); s.cap = T.nd.gaussian_filter1d(np.minimum(cap, H + .004), 5, mode="wrap") if hit.any() else None
        if like is not None: s.cap = None if like.cap is None else np.interp(s.u, like.u, like.cap) + min(h - like.h, .006)      # the linen in a collar shows above it all the way round
        H = s.height(s.u)
        # Straight up from the seam, a little toward the neck, but never into it. The rows are smoothed along the ring, because a collar is stiff.
        for v in np.linspace(0, 1, 9): q = s.seam + np.array([0, 0, 1.]) * (H * v)[:, None] - s.out * (lean * H * v)[:, None] + s.out * (flare * H * v ** 3)[:, None]; q = f.snap(q, tight * min(1., .35 + 2.6 * v), .01, .006, only=True); s.rows.append(q)
        s.rows = np.array(s.rows); s.rows[1:, :, :2] = _loop_blur(s.rows[1:, :, :2], 5); s.rows = _col_blur(s.rows)
    def height(s, u): t = np.cos(np.asarray(u) * 2 * np.pi) * .5 + .5; h = s.back + (s.h - s.back) * t ** 1.2; return h if s.cap is None else np.minimum(h, np.interp(u, s.u, s.cap))
    def top(s, u):
        """The corners at the opening are round."""
        d = np.clip(np.minimum(u, 1 - np.asarray(u)) * s.len - s.gap / 2, 0, None); r = s.round; H = s.height(u); return np.where(d < r, 1 - (r - np.sqrt(np.clip(r * r - (r - d) ** 2, 0, None))) / H, 1.)
    def at(s, u, v, lift=0.):
        u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); a = u.ravel() * (s.rows.shape[1] - 1); c = np.clip(v.ravel(), 0, 1) * (len(s.rows) - 1); g = lambda a, c: np.stack([T.nd.map_coordinates(s.rows[..., i], [c, a], order=3, mode="nearest") for i in range(3)], 1); p = g(a, c); e = 1e-2; du = g(a + 30 * e, c) - g(a - 30 * e, c); dv = g(a, c + e) - g(a, c - e); n = np.cross(du, dv); n /= np.maximum(1e-12, np.linalg.norm(n, axis=1, keepdims=True)); n *= np.sign((n * s.out[np.clip(a.round().astype(int), 0, len(s.out) - 1)]).sum(1))[:, None]
        return (p + n * np.ravel(np.broadcast_to(lift, u.shape))[:, None]).reshape(u.shape + (3,)), n.reshape(u.shape + (3,))
    def ends(s): e = s.gap / 2 / s.len; return e, 1 - e
    def line(s, v, a=None, b=None, lift=0., n=400):
        """A line round the collar. v may be a function of u."""
        e0, e1 = s.ends(); u = np.linspace(e0 if a is None else a, e1 if b is None else b, n); w = v(u) if callable(v) else np.full(n, v); p, m = s.at(u, w, lift); return T.Line(p, m)
    def edge(s, lift=0., inset=0.):
        """From the seam up along the opening, round the back and down again."""
        e0, e1 = s.ends(); k = 24; u = np.r_[np.full(k, e0), e0 + (np.linspace(0, 1, 60) ** 2) * (s.round * 1.15 / s.len), np.linspace(e0 + s.round * 1.2 / s.len, e1 - s.round * 1.2 / s.len, 300), e1 - (np.linspace(1, 0, 60) ** 2) * (s.round * 1.15 / s.len), np.full(k, e1)]; t = s.top(u); v = t.copy(); v[:k] = np.linspace(0, t[0], k); v[-k:] = np.linspace(t[-1], 0, k); p, n = s.at(u, v, lift); l = T.Line(p, n); return l.even(.0022, 1.5)


def unfold(p, fit):
    """Where the cloth of the coat fell into a fold at the throat its neckline doubles back, and the collar on it would be folded too. It then becomes a plain ring: one place for every direction seen from the middle of the neck."""
    q = (p[:, :2] - fit.nc[:2]) / fit.nr; a = np.unwrap(np.arctan2(q[:, 0], -q[:, 1])); s = a - a[0]
    if (np.maximum.accumulate(s) - s).max() < .12: return p
    g = np.linspace(0, 2 * np.pi, 241); d = (g[:, None] - s + np.pi) % (2 * np.pi) - np.pi; w = np.exp(-(d / .06) ** 2) * np.r_[0, np.linalg.norm(np.diff(p, axis=0), axis=1)] + 1e-12; w /= w.sum(1, keepdims=True); r = w @ np.linalg.norm(q, axis=1); g += a[0]; print("  collar unfolded", flush=True)
    return np.stack([fit.nc[0] + np.sin(g) * r * fit.nr[0], fit.nc[1] - np.cos(g) * r * fit.nr[1], w @ p[:, 2]], 1)


def _loop_blur(a, k): return T.nd.gaussian_filter1d(a[:, :-1], k, axis=1, mode="wrap")[:, np.r_[0:a.shape[1] - 1, 0]]
def _col_blur(a): b = a.copy(); b[1:-1] = .25 * a[:-2] + .5 * a[1:-1] + .25 * a[2:]; return b


def collar(s, skin, stuff, lining=None, thick=.0036, piping=None, pipe_r=.0016, stitch=None, uvscale=1., **k):
    """The collar itself: outside, lining, rolled or piped edge."""
    c = Collar(s, skin, **k); e0, e1 = c.ends(); nu, nv = 260, 16; u = np.linspace(e0, e1, nu); near = np.minimum(u - e0, e1 - u); u = np.where(True, u, near); t = c.top(u)[:, None] * np.linspace(0, 1, nv)[None]; U = np.repeat(u[:, None], nv, 1); H = c.height(U)
    for nm, lift, st in (("collar", thick / 2, stuff), ("collar inside", -thick / 2, lining or stuff)):
        p, n = c.at(U, t, lift); q = T.grid(nu, nv); s.add(nm, (p.reshape(-1, 3), q if lift > 0 else q[:, ::-1], np.stack([U * c.len, t * H], -1).reshape(-1, 2) * uvscale), st)
    e = c.edge(); s.add("collar edge", T.tube(e, thick / 2 * 1.02, 10), stuff)
    if piping: s.add("collar piping", T.tube(c.edge(thick * .15), pipe_r, 10), piping)
    if stitch: s.add("collar stitches", T.stitches(c.edge_in(.0045, thick / 2) if hasattr(c, "edge_in") else c.line(lambda u: c.top(u) - .0045 / c.height(u), lift=thick / 2)), stitch)
    c.thick = thick; s.top = max(s.top, float(np.max(c.rows[-1][:, 2]))); return c


# ------------------------------------------------------------ nets of cloth that hang: capes, drapes, hoods, fur

class Sheet:
    """A net of points (along, down, 3). at(u, v) reads it like a smooth surface, so that braid, embroidery and fur can be put on it after it has fallen."""
    def __init__(s, P, loop=False): s.P = np.asarray(P, float); s.loop = loop; s.spline = None
    @property
    def q(s): return T.grid(*s.P.shape[:2], loop_u=s.loop)
    def skin(s): p = s.P.reshape(-1, 3); return T.Skin(p, s.q, uv=s.uv().reshape(-1, 2))
    def uv(s):
        """How far every point lies from the middle, measured on the cloth itself, so that the threads have one size everywhere."""
        P = s.P; a = np.linalg.norm(np.diff(P, axis=0), axis=2).cumsum(0); b = np.linalg.norm(np.diff(P, axis=1), axis=2).cumsum(1); a = np.pad(a, ((1, 0), (0, 0))); b = np.pad(b, ((0, 0), (1, 0))); a = a - a[len(a) // 2]; return np.stack([T.nd.gaussian_filter1d(a, 3, axis=1), T.nd.gaussian_filter1d(b, 3, axis=0)], -1)
    @property
    def size(s): return tuple(np.linalg.norm(np.diff(s.P, axis=i), axis=2).sum(i).mean() for i in (0, 1))
    def fall(s, key, form, stuff="wool", rest=None, hold=None, selfgap=0., coarse=1, press=1., **k):
        """coarse=2: first with every second thread, which gives wide folds, then once more with all of them, only to settle. The net needs an odd number of points then."""
        if coarse > 1:
            c = coarse; cut = lambda a: a if np.ndim(a) < 2 else np.broadcast_to(a, s.P.shape[:2])[::c, ::c]; r = Sheet(s.P[::c, ::c], s.loop).fall(key + "a", form, stuff, None if rest is None else np.asarray(rest).reshape(s.P.shape)[::c, ::c], None if hold is None else cut(hold), selfgap, press=cut(press), **{a: cut(b) for a, b in k.items()}); return Sheet(r.finer(c).P, s.loop).fall(key + "b", form, stuff, rest, hold, 0., press=np.asarray(press) * .25, **{**k, "steps": 14})
        k["press"] = press; n = s.P.shape[0] * s.P.shape[1]; h = None if hold is None else np.broadcast_to(hold, s.P.shape[:2]).reshape(n); r = S.fall(key, s.P.reshape(-1, 3), s.q, form, stuff, rest=None if rest is None else np.asarray(rest).reshape(-1, 3), hold=h, selfgap=selfgap, **{a: (np.broadcast_to(b, s.P.shape[:2]).reshape(n) if np.ndim(b) == 2 else b) for a, b in k.items()}); return Sheet(r.reshape(s.P.shape), s.loop)
    def finer(s, a, b=None):
        nu, nv = s.P.shape[:2]; b = b or a; u = np.linspace(0, nu if s.loop else nu - 1, (nu if s.loop else nu - 1) * a + 1); u = u[:-1] if s.loop else u; v = np.linspace(0, nv - 1, (nv - 1) * b + 1); return Sheet(s._read(*np.meshgrid(u, v, indexing="ij")), s.loop)
    def _read(s, i, j):
        P = np.concatenate([s.P[-4:], s.P, s.P[:4]]) if s.loop else s.P; o = 4 if s.loop else 0
        if s.spline is None: s.spline = [T.nd.spline_filter(P[..., k], 3, mode="nearest") for k in range(3)]
        return np.stack([T.nd.map_coordinates(f, [np.ravel(i) + o, np.ravel(j)], order=3, mode="nearest", prefilter=False) for f in s.spline], -1).reshape(np.shape(i) + (3,))
    def at(s, u, v, lift=0.):
        nu, nv = s.P.shape[:2]; u, v = np.broadcast_arrays(np.asarray(u, float), np.asarray(v, float)); i, j = u * (nu if s.loop else nu - 1), v * (nv - 1); e = .35; lo = 0 if not s.loop else -3; hi = nu - 1 if not s.loop else nu + 2; p = s._read(i, j); du = s._read((i + e).clip(lo, hi), j) - s._read((i - e).clip(lo, hi), j); dv = s._read(i, (j + e).clip(0, nv - 1)) - s._read(i, (j - e).clip(0, nv - 1)); n = np.cross(du, dv); n /= np.maximum(1e-12, np.linalg.norm(n, axis=-1, keepdims=True)); return p + n * np.asarray(lift, float).reshape(np.shape(lift) + (1,)) if np.ndim(lift) else p + n * lift, n
    def line(s, u, v, lift=0., n=300):
        """A line on the net: u and v are numbers or pairs (from, to)."""
        f = lambda a: np.linspace(*a, n) if np.ndim(a) else np.full(n, float(a)); p, m = s.at(f(u), f(v), lift); return T.Line(p, m)
    def rim(s, inset=0., lift=0.):
        """All round the edge (for a loop: use line)."""
        a, b = s.size; x, y = inset / a, inset / b; t = np.linspace(0, 1, 200); o = np.zeros(200); u = np.r_[t, o + 1, t[::-1], o] * (1 - 2 * x) + x; v = np.r_[o, t, o + 1, t[::-1]] * (1 - 2 * y) + y; p, n = s.at(u, v, lift); return T.Line(p[:-1], n[:-1], True)
    def flip(s): return Sheet(s.P[::-1], s.loop)


def heading(phi): a = np.radians(phi); return np.stack([np.sin(a), -np.cos(a), np.zeros_like(a)], -1)


def poncho(s, form, phi, long, n, off=.004, close=.06, blur=.015, start=0., ring=None):
    """Lines that run from the neck over the shoulders and down, in every direction phi (0 the front, 90 the left of the person, 180 the back). A net for everything that hangs from the neck."""
    phi = np.asarray(phi, float); d = heading(phi); f = form.field(close, blur); off = np.broadcast_to(off, (len(phi), n)); st = np.broadcast_to(start, len(phi))
    if ring is None: k = (np.abs(np.sin(np.radians(phi)) / (s.nr[0] + .001)) ** 2 + np.abs(np.cos(np.radians(phi)) / (s.nr[1] + .001)) ** 2) ** -.5 + st; p = s.nc + d * k[:, None]; p[:, 2] = s.b.nape[2] + .10
    else: p = np.array(ring, float)
    if ring is None:
        for _ in range(60): x = form.at(f, p) - off[:, 0]; p[:, 2] -= np.clip(x, -.004, .008)
    P = [p]; h = long / (n - 1); sub = 4
    for i in range(1, n):
        for _ in range(sub):
            g = form.grad(f, p); a, b = (g * d).sum(1), g[:, 2]; l = np.maximum(1e-6, np.hypot(a, b)); t = d * (b / l)[:, None]; t[:, 2] = -a / l; p = p + t * h / sub; x = off[:, i] - form.at(f, p); g = form.grad(f, p); g = d * (g * d).sum(1)[:, None] + g * [0, 0, 1]; g /= np.maximum(.3, np.linalg.norm(g, axis=1, keepdims=True)); p = p + g * np.clip(x, -.02, .02)[:, None]
        P.append(p)
    return Sheet(np.stack(P, 1))


def fan(nu, nv, top, bottom, long):
    """The cut of a cape: a piece of a ring. top and bottom: the lengths of its edges."""
    r = np.linspace(0, long, nv); w = top + (bottom - top) * r / long; a = (bottom - top) / long; ro = top / max(a, 1e-6); u = np.linspace(-.5, .5, nu); an = u[:, None] * a; R = ro + r[None]; return np.stack([np.sin(an) * R, np.zeros((nu, nv)), -np.cos(an) * R], -1) if a > 1e-3 else np.stack([u[:, None] * w[None], np.zeros((nu, nv)), -np.broadcast_to(r, (nu, nv))], -1)


def cloth2(s, name, sh, stuff, lining=None, thick=.0022, fine=2, edge=True, flip=False, edge_stuff=None, facing=0.):
    """A sheet with two sides and rounded edges. facing: so far from its first edge the lining is the cloth of the outside, as a tailor does it, because an edge that turns over shows it."""
    f = sh.finer(fine) if fine > 1 else sh; k = f.skin(); m = -1 if flip else 1
    if flip: k = T.Skin(k.p, k.q[:, ::-1], **k.v)
    s.add(name, k.moved(thick / 2), stuff); b = T.Skin(k.p, k.q[:, ::-1], **k.v); own = (b.q // f.P.shape[1]).max(1) < facing / f.size[0] * f.P.shape[0]
    for w, st in ((own, stuff), (~own, lining or stuff)): w.any() and s.add(name + " inside", T.Skin(b.p, b.q[w], **b.v).moved(thick / 2), st)
    
    if edge: l = (f.rim() if not sh.loop else None); [s.add(name + " edge", T.tube(x.even(.002, 1.), thick / 2 * 1.03, 8), edge_stuff or stuff) for x in ([l] if l else [f.line((0, 1), 0.), f.line((0, 1), 1.)])]
    return f


def pelt(s, name, p, n, t, long=.035, root="#2c2017", tip="#a88f6c", mid=None, thick=.00011, lie=.55, clump=.6, white=0., curl=.10, k=7, under_=.4, vary=.35, fall_=.35, size=.012):
    """Fur: a strand on every point p, combed along t. lie: how flat it lies, clump: how much the tips stick together, white: how many hairs are white, under_: the part that is short wool."""
    g = s.rng; m = len(p); short = g.random(m) < under_; L = np.broadcast_to(long, m) * g.uniform(1 - vary, 1 + vary, m) * np.where(short, .5, 1.); j = g.normal(0, 1, (m, 3)); t = t + j * .22; t -= n * (t * n).sum(1, keepdims=True); t /= np.maximum(1e-9, np.linalg.norm(t, axis=1, keepdims=True)); u = np.linspace(0, 1, k)[None, :, None]; rise = (1 - lie) * 1.15; b = np.cross(n, t)
    x = p[:, None] + t[:, None] * L[:, None, None] * (u * .92 + .0 * u) + n[:, None] * L[:, None, None] * rise * (1 - (1 - u) ** 1.8 - .45 * u ** 2.2) + b[:, None] * L[:, None, None] * curl * np.sin(u * 3 + g.uniform(0, 6, m)[:, None, None]) * u; x[..., 2] -= (L[:, None] * fall_ * u[None, :, 0] ** 2)[0]
    if clump: c = g.permutation(m)[:max(8, m // 45)]; d, i = T.cKDTree(p[c]).query(p + j * size * .25); w = clump * np.exp(-(d / size) ** 2); aim = x[c][i]; x += (aim - x + (p - p[c][i])[:, None] * (1 - u * .9)) * (u ** 1.6) * w[:, None, None]
    s.parts.append(dict(name=name, p=x, q=None, uv=thick * g.uniform(.7, 1.3, m) * np.where(short, .75, 1.), stuff=("fur", dict(root=root, tip=tip, mid=mid)), sub=0, vals=dict(r=g.random(m), w=np.where(g.random(m) < white, 1., 0.) * g.uniform(.6, 1, m)))); return x


def seed_on(s, sh, n, u=(0, 1), v=(0, 1), even=True):
    """n chance points on a sheet, with the way up and the way down the cloth, thick everywhere the same."""
    g = s.rng; a = g.uniform(*u, n * 3), g.uniform(*v, n * 3); f = sh.finer(1); P = sh.P; c = np.linalg.norm(np.cross(np.gradient(P, axis=0), np.gradient(P, axis=1)), axis=2); w = T.nd.map_coordinates(c, [a[0] * (P.shape[0] - 1), a[1] * (P.shape[1] - 1)], order=1); i = g.random(n * 3) < w / w.max(); a = a[0][i][:n], a[1][i][:n]; p, m = sh.at(*a); q, _ = sh.at(a[0], np.minimum(1, a[1] + .02)); r, _ = sh.at(a[0], np.maximum(0, a[1] - .02)); t = q - r; return p, m, t / np.maximum(1e-9, np.linalg.norm(t, axis=1, keepdims=True)), a


# ------------------------------------------------------------ small things that many outfits share

def relief(f, im, wide, long, depth, res=.00045, cut=.10, repeat=1., flip=False, ground=None, taper=None):
    """A drawing as embroidery or chasing on any surface. f(a, b, lift) gives points and normals for a: along (0..long) and b: across (-wide/2 .. wide/2). What lies under cut is left away, unless ground is a depth for it."""
    nb = max(8, int(wide / res)); na = max(8, int(long / res)); a = np.linspace(0, long, na); b = np.linspace(-.5, .5, nb) * wide; A, B = np.meshgrid(a, b, indexing="ij"); ratio = im.shape[1] / im.shape[0]; h = T.sample(im[::-1] if flip else im, B / wide + .5, A / (wide * ratio) * repeat)
    if taper is not None: h = h * taper(A, B)
    p, n = f(A, B, 0.); p = p + n * (np.where(h > cut, h * depth, -.0004) if ground is None else ground + h * depth)[..., None]; q = T.grid(na, nb); d = np.cross(p[1:, :-1] - p[:-1, :-1], p[:-1, 1:] - p[:-1, :-1])
    if (d * n[:-1, :-1]).sum() < 0: q = q[:, ::-1]
    if ground is None: keep = T.nd.binary_dilation(h > cut).ravel(); q = q[keep[q].all(1)]
    return p.reshape(-1, 3), q, np.stack([B, A], -1).reshape(-1, 2), h.ravel()


def beside(l, surface=None, shift=0.):
    """The surface along a line, for relief(): a runs along it, b beside it."""
    r = l.run
    def f(a, b, lift):
        g = lambda q: np.stack([np.interp(a.ravel(), r, q[:, i]) for i in range(3)], 1); p, n, t = g(l.p), g(l.n), g(l.t); c = np.cross(n, t); c /= np.maximum(1e-9, np.linalg.norm(c, axis=1, keepdims=True)); p = p + c * (b.ravel() + shift)[:, None]
        l_ = np.broadcast_to(lift, a.shape).ravel()
        if surface is not None: p, n = surface.lay(p, l_)
        else: p = p + n * l_[:, None]
        n = n / np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)); return p.reshape(a.shape + (3,)), n.reshape(a.shape + (3,))
    return f


def pin(s, at, n, size=.026, plate="shield", mark=None, name="pin", metal=None, enamel=None, up=(0, 0, 1), depth=.0022):
    """The House pin: a plate of enamel in a metal rim, with the emblem on it."""
    p = s.pal; b = T.badge(mark or p.mark, size, depth, 170, plate); part = T.place(b, np.asarray(at) + np.asarray(n) * .0012, n, up); s.add(name, (*part, b[3]), ("inlay", dict(ground=enamel or p.accent, line=metal or p.trim, groundmetal=.15, rough=.12, lo=.10, hi=.16, scratch=.1)))


def sign(s, at, n, size=.024, mark=None, name="sign", metal=None, up=(0, 0, 1), depth=.0030, flat=False):
    """The emblem alone, cut out of metal."""
    b = T.badge(mark or s.pal.mark, size, depth, 190); part = T.place(b, np.asarray(at) + np.asarray(n) * .0008, n, up); s.add(name, (*part, b[3]), ("metal", dict(color=metal or s.pal.trim, chased=True, rough=.24)))


def buttons(s, places, r=.0072, style="dome", metal=None, name="buttons", up=(0, 0, 1)): 
    if len(places): s.add(name, T.join([T.place(T.button(r, style), p, n, up) for p, n in places]), ("metal", dict(color=metal or s.pal.trim, rough=.2)))


def board(s, skin, side, stuff=None, w=.050, border=True, rank=1, metal=False, long=None):
    """A shoulder board: stiff, along the shoulder, with braid round it, a laurel in bullion, triangles of rank and a button near the neck."""
    b = s.b; m = 1 if side == "l" else -1; sh = getattr(b, "shoulder_" + side); a = np.array([m * (s.nr[0] + .012), b.neck[1] + .012, b.nape[2] + .10]); e = np.array([sh[0] + m * .022, sh[1] + .002, sh[2] + .10]); x = np.linspace(0, 1, 40)[:, None]; top = a + (e - a) * x; g, n = skin.lay(np.c_[top[:, :2], s.f.snap(top, .02, .03, .01)[:, 2]], 0.); g[:, 2] = np.maximum.reduce([np.interp(np.linspace(0, 1, 40), [0, 1], [g[0, 2], g[-1, 2]]), g[:, 2]]); g[:, 2] = T.nd.gaussian_filter1d(g[:, 2], 6, mode="nearest"); n = T.nd.gaussian_filter1d(n, 8, axis=0, mode="nearest"); l = T.Line(g + n * .003, n).even(.002, 2); L = l.length; r = l.run
    W = lambda a: w * np.sqrt(np.clip(1 - np.clip((w * .55 - a) / (w * .55), 0, 1) ** 2, .02, 1)) * (1 + .10 * a / L); f0 = beside(l); bow = lambda b_, a: -(np.abs(b_) / w) ** 2 * .009
    def f(a, b_, lift): p, n = f0(a, b_, 0.); return p + n * (lift + bow(b_, a))[..., None], n
    na, nb = 90, 15; A, X = np.meshgrid(np.linspace(0, L, na), np.linspace(-1, 1, nb), indexing="ij"); B = X * W(A) / 2; hump = np.where(np.abs(X) > .995, -.0035, 0.); p, n = f(A, B, .0025 + hump); q = T.grid(na, nb); q = q if (np.cross(p[1, 0] - p[0, 0], p[0, 1] - p[0, 0]) @ n[0, 0]) > 0 else q[:, ::-1]; st = stuff or ("wool", dict(color=s.pal.accent)); s.add(f"board {side}", (p.reshape(-1, 3), q, np.stack([B, A], -1).reshape(-1, 2)), st)
    # Cloth under it on both sides, where it stands off from a narrow shoulder: otherwise one looks through between board and coat.
    a = np.linspace(L * .04, L * .86, 60)[:, None]; low = np.linspace(0, 1, 5)[None]; dip = .018 * low * np.minimum(1, np.minimum(a - L * .04, L * .86 - a) / (L * .12))
    for x in (-1, 1): p, n = f(a + 0 * low, x * (W(a) / 2 - .003) + 0 * low, .001 - dip); q = T.grid(60, 5); s.add(f"board {side} felt", (np.r_[p.reshape(-1, 3), p.reshape(-1, 3)], np.r_[q, q[:, ::-1] + 300], np.zeros((600, 2))), ("wool", dict(color=s.pal.cloth)))
    if border:
        for i, (ins, rr) in enumerate(((.0025, .0021), (.0068, .0011))):
            u = np.r_[np.linspace(L, w * .56, 60), np.linspace(w * .56, 0, 60) ** 1.0]; ww = W(u) / 2 - ins; aa = np.r_[u, u[::-1]] + np.r_[np.linspace(0, ins, 120), np.linspace(ins, 0, 120)]; bb = np.r_[ww, -ww[::-1]]; p, n = f(aa, bb, np.full(240, .0030)); ln = T.Line(p, n).even(.0018, 1.2); s.add(f"board {side} braid {i}", T.rope(ln, rr, 2, .0062) if i == 0 else T.tube(ln, rr, 7), ("thread", dict(color=s.pal.trim)))
    s.add(f"board {side} laurel", relief(lambda a, b_, l_: f(a + w * .55, b_, np.full(a.shape, .0028)), T.laurel(), w * .52, L - w * .95, .0016), ("thread", dict(color=s.pal.trim, size=.0008)))
    p, n = f(np.array([w * .30]), np.array([0.]), np.array([.003])); buttons(s, [(p[0], n[0])], .0068, name=f"board {side} button"); return f, L


# ------------------------------------------------------------ out of the workshop

class Dress:
    def __init__(s, fit): s.fit, s.parts, s.objects, s.neck = fit, fit.parts, [], fit.top


OUTFITS = {}
def outfit(f): OUTFITS[f.__name__] = f; return f


HOME = dict(overalls="red", combat="gray", hood="white", medic="yellow", tech="green", pilot="blue", obsidian="obsidian", brocade="silver", clerk="copper", violet="violet", rebel="rising", rimcoat="raa")


def tailor(points, what="uniform", house="society", pal=None, seed=0, **k):
    """The clothes as arrays: Dress.parts. The dress of a Color comes in the colors of that Color, if no House is named that it serves."""
    s = Fit(np.asarray(points, float)[:D.SKIN], pal or HOUSES[HOME.get(what, house) if house in (None, "society") else house], seed); OUTFITS[what](s, **k); return Dress(s)


def objects(d, names=None):
    """Makes objects of Blender out of the parts."""
    import bpy, dress_stuff as M
    for a in d.parts:
        if a["stuff"][0] == "fur": d.objects.append(_hair(a)); continue
        o = base.mesh(a["name"], a["p"], np.asarray(a["q"], int)); _uv(o, a["uv"]); d.objects.append(o)
        for k, v in a["vals"].items(): x = o.data.attributes.new(k, "FLOAT", "POINT"); x.data.foreach_set("value", np.asarray(v, "f").ravel())
        o.data.materials.append(getattr(M, a["stuff"][0])(**a["stuff"][1]))
        if a["sub"]: x = o.modifiers.new("fine", "SUBSURF"); x.levels = x.render_levels = a["sub"]
    return d


def _uv(o, uv): me = o.data; i = np.empty(len(me.loops), np.int32); me.loops.foreach_get("vertex_index", i); (me.uv_layers.new(name="uv")).data.foreach_set("uv", np.asarray(uv, "f")[i].ravel())


def _hair(a):
    """Strands: p (n, k, 3), uv holds the radius, vals r and w per strand."""
    import bpy, dress_stuff as M
    n = len(a["p"]); MOST = 60000
    if n > MOST: j = np.sort(np.random.default_rng(n).permutation(n)[:MOST]); a = {**a, "p": a["p"][j], "uv": a["uv"].reshape(n, -1)[j].ravel() * min((n / MOST) ** .45, 1.6), "vals": {q: np.asarray(v)[j] for q, v in a["vals"].items()}}
    p = a["p"]; n, k = p.shape[:2]; h = bpy.data.hair_curves.new(a["name"]); h.add_curves([k] * n); h.points.foreach_set("position", p.astype("f").ravel()); t = np.tile(np.linspace(0, 1, k), n); rad = (a["uv"].ravel()[:, None] * np.linspace(1, .12, k)[None] ** .8).ravel(); h.points.foreach_set("radius", rad.astype("f")); x = h.attributes.new("t", "FLOAT", "POINT"); x.data.foreach_set("value", t.astype("f"))
    for q in ("r", "w"): x = h.attributes.new(q, "FLOAT", "CURVE"); x.data.foreach_set("value", np.asarray(a["vals"][q], "f"))
    o = bpy.data.objects.new(a["name"], h); bpy.context.scene.collection.objects.link(o); h.materials.append(M.fur(**a["stuff"][1])); return o


def hidden(d, points, margin=.02):
    """Which points of the skin lie under the clothes and can go: True for those that nobody sees."""
    s = d.fit; p = np.asarray(points, float); r = np.zeros(len(p), bool)
    for f in s.cover: r |= f(p)
    return r


def wear(who, what="uniform", house="society", pal=None, seed=0, **k):
    """Dresses a base.Body: lowers its arms, builds the clothes as objects, takes away the skin under them."""
    d = objects(tailor(who.co, what, house, pal, seed, **k)); stand(who, d); return d


def stand(who, d):
    import bmesh
    me = who.obj.data; v = np.empty(len(me.vertices) * 3, "f"); me.vertices.foreach_get("co", v); v = v.reshape(-1, 3); n = min(D.SKIN, len(v)); v[:n] = d.fit.b.v[:n]; me.vertices.foreach_set("co", v.ravel()); me.update(); who.co[:D.SKIN] = d.fit.b.v; gone = hidden(d, v)
    if gone.any(): b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table(); bmesh.ops.delete(b, geom=[b.verts[i] for i in np.nonzero(gone)[0]], context="VERTS"); b.to_mesh(me); b.free(); me.update()


import dress_gold, dress_folk  # noqa: the outfits themselves
