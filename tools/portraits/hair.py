"""Hair, brows and beards as real strands for the heads of base.py.

Everything is worked out in numpy and handed to Cycles as hair curves. The way of a hair: roots are thrown on the scalp of the head (the scalp is
drawn once on the neutral MakeHuman head and follows the vertices, so every head gets its own hairline), a strand grows from each root through a
field of directions that belongs to the style, held off the skin by a distance field of head, shoulders and clothes, then strands gather into locks,
locks get waves or curls, and a few strands go their own way. Braids, knots and coils are bundles laid along a path that starts where the combed hair ends.

    H = Head(b.co, colliders=[clothes])        # b = base.load(..), or co = base.shape(..)
    objects = dress_hair(H, "long_waves", "honey", seed=3)
"""
import os, sys
for d in ("/home/user/w/heads/tools/portraits", os.path.dirname(os.path.abspath(__file__))): sys.path.insert(0, d) if d not in sys.path else None
import bpy, numpy as np
from inspect import signature
from scipy.interpolate import CubicSpline
from scipy.ndimage import gaussian_filter1d, map_coordinates
from scipy.spatial import cKDTree
import base

# ------------------------------------------------------------------------------------------------ small tools

def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)
def dot(a, b): return (a * b).sum(-1, keepdims=True)
def ease(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t
def vec(*c): return np.stack(np.broadcast_arrays(*[np.asarray(x, float) for x in c]), -1)


def spline(points, n):
    """Even points on a smooth line through some points."""
    p = np.asarray(points, float); d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1) ** .5)]; c = CubicSpline(d / d[-1], p)(np.linspace(0, 1, 400))
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; t = np.linspace(0, s[-1], n); return np.stack([np.interp(t, s, c[:, k]) for k in range(3)], 1)


def frames(c, up=None):
    """Tangent and two sides along many curves (M, K, 3), without sudden twists."""
    t = unit(np.gradient(c, axis=-2)); a = np.cross(t[:, 0], [0, 0, 1.]) if up is None else up; a = unit(a - dot(a, t[:, 0]) * t[:, 0]); A = np.empty_like(c); A[:, 0] = a
    for k in range(1, c.shape[1]): a = a - dot(a, t[:, k]) * t[:, k]; a = unit(a); A[:, k] = a
    return t, A, np.cross(t, A)


def wander(rng, n, k, waves=(1, 2, 3)):
    """Smooth random walks (n, k, 3) of size about 1, for the disorder of living hair."""
    u = np.linspace(0, 1, k)[None, :, None]; r = np.zeros((n, k, 3))
    for w in waves: r += np.sin(2 * np.pi * (w * rng.uniform(.6, 1.4, (n, 1, 3)) * u + rng.random((n, 1, 3)))) * rng.normal(0, 1, (n, 1, 3)) / w ** .7
    return r / 1.6

# ------------------------------------------------------------------------------------------------ the head

# Middle and half axes of the skull of the neutral head. All places on a head are named by two angles on it: th runs from 0 at the nose to 180 at the back, ph from 0 at the brows up to 90.
C0, A0 = np.array([0, -.045, 1.56]), np.array([.072, .09, .106])

def angles(r):
    q = (r - C0) / A0; return np.degrees(np.arctan2(np.abs(q[..., 0]), -q[..., 1])), np.degrees(np.arctan2(q[..., 2], np.hypot(q[..., 0], q[..., 1])))


class Head:
    """Surface, places and distance field of one head. V holds the points in the order of base.obj, in meters (co of base.load); colliders are objects (clothes, armor) the hair has to lie on."""

    def __init__(self, V, colliders=(), step=.005):
        ref = base.raw()[0].copy(); ref[:, 2] -= ref[:base.BODY, 2].min(); faces = [f for f in base.raw()[1].tolist() if min(ref[i, 2] for i in f) > 1.10 and max(abs(ref[i, 0]) for i in f) < .3]
        self.P, self.N, self.tri = self._smooth(V, faces, 1); self.R, _, _ = self._smooth(ref, faces, 1); fine, fn, _ = self._smooth(V, faces, 2); self.V = V
        # The best map from the neutral head to this one: tells where a point in the air is in terms of the neutral head.
        s = self.R[:, 2] > 1.5; X = np.c_[self.R[s], np.ones(s.sum())]; m = np.linalg.lstsq(X, self.P[s], rcond=None)[0]; self.M, self.t = m[:3].T, m[3]; self.Mi = np.linalg.inv(self.M); self.c = self.M @ C0 + self.t
        self.scale = float(np.cbrt(abs(np.linalg.det(self.M)))); self.top = float(self.P[self.R[:, 2] > 1.5][:, 2].max())
        self._field(fine, fn, colliders, step)
        # Is there something high round the neck? Then men wear their long hair behind it.
        k = (self.R[:, 2] > 1.385) & (self.R[:, 2] < 1.415) & (np.abs(self.R[:, 0]) > .03) & (np.abs(self.R[:, 0]) < .09); self.collar = bool((self.sdf(self.P[k] + self.N[k] * .003)[0] < -.002).mean() > .5)

    @staticmethod
    def _smooth(v, faces, level):
        used = np.array(sorted({i for f in faces for i in f})); new = np.full(len(v), -1); new[used] = np.arange(len(used)); me = bpy.data.meshes.new("tmp"); me.from_pydata([tuple(p) for p in v[used]], [], [[int(new[i]) for i in f] for f in faces])
        o = bpy.data.objects.new("tmp", me); bpy.context.scene.collection.objects.link(o); o.modifiers.new("s", "SUBSURF").levels = level; e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh()
        P = np.empty(len(q.vertices) * 3, np.float32); q.vertices.foreach_get("co", P); N = np.empty_like(P); q.vertices.foreach_get("normal", N); q.calc_loop_triangles(); T = np.empty(len(q.loop_triangles) * 3, np.int32); q.loop_triangles.foreach_get("vertices", T)
        e.to_mesh_clear(); bpy.data.objects.remove(o); bpy.data.meshes.remove(me); return P.reshape(-1, 3).astype(float), N.reshape(-1, 3).astype(float), T.reshape(-1, 3)

    def _field(self, P, N, colliders, h):
        lo = np.array([-.27, self.c[1] - .22, self.top - .52]); hi = np.array([.27, self.c[1] + .24, self.top + .11]); n = np.ceil((hi - lo) / h).astype(int); self.lo, self.h, self.n = lo, h, n
        g = np.stack(np.meshgrid(*[lo[k] + h * np.arange(n[k]) for k in range(3)], indexing="ij"), -1).reshape(-1, 3); tree = cKDTree(P)
        def signed(q): d, i = tree.query(q, workers=2); s = ((q - P[i]) * N[i]).sum(1); return np.copysign(np.sqrt(s * s + np.clip(d * d - s * s - .0025 ** 2, 0, None)), s)      # to the plane of the nearest point: the way to the point itself is up to two millimeters longer, and hair on the skin would sink into it in spots
        # Far from the skin every fourth place is enough.
        m = np.ceil(n / 4).astype(int) + 1; rough = signed((lo + 4 * h * np.stack(np.meshgrid(*[np.arange(k) for k in m], indexing="ij"), -1)).reshape(-1, 3)).reshape(m); self.h = 4 * h; D = self._at(rough, g); self.h = h; near = np.abs(D) < .03; D[near] = signed(g[near])
        cloth = [q for o in colliders for q in [self._sheet(o, lo, hi)] if len(q)]; field = lambda D: [D, *np.gradient(D)]; self.skin = field(D.reshape(n).astype(np.float32)) if cloth else None
        if cloth:
            # Clothes are open sheets in several layers, so their own sides say nothing. What lies nearer to the body than some cloth close by is under it, and hair is pushed out over the outermost.
            p = np.concatenate(cloth); c = np.floor(p / .003).astype(np.int64); p = p[np.unique((c - c.min(0)) @ np.array([1 << 40, 1 << 20, 1]), return_index=True)[1]]; high = self._at(D.reshape(n), p); near = np.flatnonzero(self._at_box(g, p, .05)); d, i = cKDTree(p).query(g[near], k=6, workers=2, distance_upper_bound=.045); ok = np.isfinite(d[:, 0]); near, d, i = near[ok], d[ok], i[ok]
            under = ((np.r_[high, -9][i] > D[near][:, None] + .0005) & (d < np.maximum(d[:, :1] * 1.6, .012))).any(1); D[near] = np.minimum(D[near], np.where(under, -d[:, 0], d[:, 0]))
            D = gaussian_filter1d(gaussian_filter1d(gaussian_filter1d(D.reshape(n), .6, 0), .6, 1), .6, 2).ravel()
        self.F = field(D.reshape(n).astype(np.float32))

    def bare(self):
        """The same head without the clothes."""
        import copy; h = copy.copy(self); h.F, h.clad = self.skin or self.F, self; return h

    @staticmethod
    def _sheet(o, lo, hi):
        """Points all over a piece of clothing, close enough together that no hair slips through."""
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get()); q = e.to_mesh(); q.calc_loop_triangles(); v = np.empty(len(q.vertices) * 3, np.float32); q.vertices.foreach_get("co", v); t = np.empty(len(q.loop_triangles) * 3, np.int32); q.loop_triangles.foreach_get("vertices", t); e.to_mesh_clear(); m = np.array(o.matrix_world); v = v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]; t = t.reshape(-1, 3)
        if not len(t): return np.empty((0, 3))
        c = v[t]; c = c[((c.max(1) > lo) & (c.min(1) < hi)).all(1)]
        if not len(c): return np.empty((0, 3))
        k = np.minimum(np.linalg.norm(np.cross(c[:, 1] - c[:, 0], c[:, 2] - c[:, 0]), axis=1) / 2 / .003 ** 2, 4000); k = np.floor(k + np.random.default_rng(0).random(len(k))).astype(int); c2 = np.repeat(c, k, 0); b = np.random.default_rng(1).random((len(c2), 2)); f = b.sum(1) > 1; b[f] = 1 - b[f]
        p = np.concatenate([c.reshape(-1, 3), c2[:, 0] + (c2[:, 1] - c2[:, 0]) * b[:, :1] + (c2[:, 2] - c2[:, 0]) * b[:, 1:]]); return p[((p > lo) & (p < hi)).all(1)]

    @staticmethod
    def _at_box(g, p, r): return ((g > p.min(0) - r) & (g < p.max(0) + r)).all(1)

    def _at(self, D, p): return map_coordinates(D, ((p - self.lo) / self.h).reshape(-1, 3).T, order=1, mode="nearest").reshape(p.shape[:-1])
    def sdf(self, p):
        """Distance to the skin (or the cloth) and the way out, at any places."""
        q = ((p - self.lo) / self.h).reshape(-1, 3).T.astype(np.float32); d, x, y, z = [map_coordinates(F, q, order=1, mode="nearest", output=np.float32).reshape(p.shape[:-1]) for F in self.F]; return d.astype(float), unit(np.stack([x, y, z], -1).astype(float))
    def neutral(self, p): return (p - self.t) @ self.Mi.T
    def place(self, th, ph, side=1, up=0.):
        """The point of the skin (plus some height) at two angles; side is +1 for the left of the person (+x)."""
        th, ph = np.radians(th), np.radians(ph); d = vec(side * np.cos(ph) * np.sin(th), -np.cos(ph) * np.cos(th), np.sin(ph)) * A0; p = (C0 + d) @ self.M.T + self.t
        for _ in range(6): s, g = self.sdf(p); p = p - g * (s - up)[..., None]
        return p

    def roots(self, rng, n, density):
        """About n places on the skin, spread by a density over the neutral head: density(th, ph, r) gives 0 to 1. Returns the places with all we know about them."""
        T = self.tri; r = self.R[T]; a = np.linalg.norm(np.cross(self.P[T[:, 1]] - self.P[T[:, 0]], self.P[T[:, 2]] - self.P[T[:, 0]]), axis=1); th, ph = angles(r.mean(1)); m = r.reshape(-1, 3); near = (density(*angles(m), m) > .001).reshape(-1, 3).any(1); w = a * (near | (density(th, ph, r.mean(1)) > .001)); k = rng.choice(len(T), int(n * 2.2), p=w / w.sum()); b = rng.random((len(k), 2)); f = b.sum(1) > 1; b[f] = 1 - b[f]; b = np.c_[1 - b.sum(1), b]
        R = {q: (X[T[k]] * b[..., None]).sum(1) for q, X in (("p", self.P), ("n", self.N), ("r", self.R))}; R["n"] = unit(R["n"]); R["th"], R["ph"] = angles(R["r"]); R["d"] = density(R["th"], R["ph"], R["r"]); keep = rng.random(len(k)) < R["d"]
        R = {q: x[keep][:n] for q, x in R.items()}; R["s"] = np.where(R["r"][:, 0] >= 0, 1., -1.); return R

# ------------------------------------------------------------------------------------------------ where hair grows

LINES = {   # th, ph: hair grows above the line. Forehead, temple, the strip before the ear, over the ear, behind it, neck.
    "man": ([0, 12, 25, 34, 42, 50, 57, 64, 75, 79, 90, 99, 104, 110, 120, 140, 180], [23.5, 24.5, 28.5, 30, 24, 11, 0, -10, -11, 1, 3, 1, -8, -20, -28, -32, -34]),
    "woman": ([0, 18, 30, 40, 48, 55, 63, 75, 79, 90, 99, 104, 110, 120, 140, 180], [24, 24.5, 25.5, 21, 13, 5, -3, -4, 1, 3, 1, -8, -20, -28, -32, -34]),
    "peak": ([0, 6, 14, 25, 34, 42, 50, 57, 64, 75, 79, 90, 99, 104, 110, 120, 140, 180], [22, 23.5, 27, 32, 32.5, 25, 11, 0, -10, -11, 1, 3, 1, -8, -20, -28, -32, -34]),
    "receding": ([0, 12, 24, 36, 45, 52, 58, 64, 75, 79, 90, 99, 104, 110, 120, 140, 180], [36, 41, 51, 53, 36, 14, 0, -9, -10, 1, 3, 1, -8, -20, -28, -32, -34]),
}

LINES["signs"] = [0, 14, 27, 36, 46, 55, 63, 75, 79, 90, 99, 104, 110, 120, 140, 180], [31, 32, 34, 32, 20, 6, -3, -4, 1, 3, 1, -8, -20, -28, -32, -34]      # a high forehead: the Obsidians shave it free for the signs that are pricked there
for _n in ("man", "woman", "peak"):                              # a low, dense hairline over the forehead, the temples stay
    _x, _y = LINES[_n]; LINES[_n] = _x, [b - 4.5 * float(np.interp(a, [0, 34, 55], [1, .8, 0])) for a, b in zip(_x, _y)]

def scalp(line="man", soft=3.5, wild=1.6, seed=0):
    """Density of hair over the scalp: full inside, thinning over a few degrees at an uneven edge."""
    x, y = LINES[line]; f = np.random.default_rng(seed + 77).uniform(0, 6.28, 6)
    def density(th, ph, r):
        a = np.radians(th) * np.sign(r[..., 0] + 1e-9); e = np.interp(th, x, y) + wild * (np.sin(9 * a + f[0]) * .5 + np.sin(17 * a + f[1]) * .35 + np.sin(31 * a + f[2]) * .3); return ease(-soft * .4, soft, ph - e) * (r[..., 2] > 1.44)
    return density

def parted(H, rng, n, density, part, more=9000, wide=.008):
    """Roots for hair with a parting at x = part (a number, or a function of the places). Close to it they stand several times as thick: hair only lies away from a parting, so nothing else covers the first centimeter."""
    x = part if callable(part) else lambda r: part; a = H.roots(rng, n, density); b = H.roots(rng, more, lambda th, ph, r: density(th, ph, r) * ease(wide, 0, np.abs(r[..., 0] - x(r))) * (r[..., 2] > 1.52)); return {k: np.concatenate([a[k], b[k]]) for k in a}


def seam(density, part, wide=.0060):
    """The shade on the scalp without the thin line of a parting: there one sees the skin."""
    x = part if callable(part) else lambda r: part; far = lambda r: np.abs(r[..., 0] - x(r)); f = lambda th, ph, r: density(th, ph, r) * ease(wide * .3, wide, far(r)); f.up = lambda r: mix(.0005, .0011, ease(.008, .020, far(r)))[:, None]; return f

# ------------------------------------------------------------------------------------------------ growing

def grow(H, R, L, K, want, lift=.6, bend=.012, low=.0008, sink=.0006, start=None):
    """Lets strands of length L grow in K points. want(p, s, d, g) gives the direction a strand would like to take at p after the length s, with the height d over the skin and the way out g; it turns there over the length bend."""
    n = len(R["p"]); L = np.broadcast_to(np.asarray(L, float), (n,)); ds = L / (K - 1); P = np.empty((n, K, 3)); p = R["p"] - R["n"] * sink; P[:, 0] = p; low = np.broadcast_to(np.asarray(low, float), (n,)); lift = np.broadcast_to(np.asarray(lift, float), (n,))[:, None]
    d, g = H.sdf(p); w = unit(want(p, 0 * ds, d, g)); w = unit(w - dot(w, R["n"]) * R["n"]); t = unit(R["n"] * lift + w * (1 - lift)) if start is None else start; bend = np.broadcast_to(np.asarray(bend, float), (n,)); turn = (1 - np.exp(-ds / bend))[:, None]
    for k in range(1, K):
        w = unit(want(p, k * ds, d, g)); t = unit(t + (w - t) * turn); q = p + t * ds[:, None]; d, g = H.sdf(q); short = np.clip(low * min(1, k / 2) - d, 0, None); q = q + g * short[:, None]; t = unit(q - p); q = p + t * ds[:, None]; d, g = H.sdf(q); P[:, k] = q; p = q
    return P


def hold(H, P, low):
    """Pushes points that ended under the skin (or under a height low, per point) out again."""
    d, g = H.sdf(P); u = np.linspace(0, 1, P.shape[1]); low = np.broadcast_to(low, d.shape) * ease(0, .12, u); m = np.clip(low - d, 0, None); m[:, 0] = 0; return P + g * m[..., None]


def locks(rng, R, P, n, key=None):
    """Sorts strands into n locks by their roots. Returns the lock of every strand and the strand each lock follows."""
    x = np.c_[R["p"], (R["s"] if key is None else key) * .05]; c = rng.choice(len(x), min(n, len(x)), replace=False)
    for _ in range(3): _, i = cKDTree(x[c]).query(x); m = np.stack([np.bincount(i, x[:, k], len(c)) for k in range(4)], 1) / np.maximum(np.bincount(i, minlength=len(c)), 1)[:, None]; _, c = cKDTree(x).query(m)
    c = np.unique(c); _, i = cKDTree(x[c]).query(x); return i, c


def gather(P, i, c, amount, shape=None):
    """Draws the strands of each lock together: amount (0 to 1) per point along the strand, or per strand and point. shape moves the middle line of each lock."""
    m = P[c]; o = P - m[i]; a = np.broadcast_to(amount, P.shape[:2])[..., None]; return (m if shape is None else shape)[i] + o * (1 - a)


def waves(rng, c, size, length, L, flat=.35, begin=.25, rand=.35):
    """Waves in the middle lines of locks: side to side, a little in and out. size in meters, length of one wave in meters."""
    n, K = c.shape[:2]; u = np.linspace(0, 1, K)[None]; t, a, b = frames(c); s = u * np.broadcast_to(L, (n,))[:, None]; f = 2 * np.pi * (s / (length * rng.uniform(1 - rand, 1 + rand, (n, 1))) + rng.random((n, 1)) * .35); g = size * rng.uniform(1 - rand, 1 + rand, (n, 1)) * ease(0, begin, u)
    return c + (a * np.sin(f)[..., None] + b * (np.cos(f) * flat)[..., None]) * g[..., None]


def curls(rng, c, radius, turn, L, begin=.15, end=1.):
    """Locks that wind like a spring: radius, and the length used by one turn."""
    n, K = c.shape[:2]; u = np.linspace(0, 1, K)[None]; t, a, b = frames(c); s = u * np.broadcast_to(L, (n,))[:, None]; hand = np.where(rng.random((n, 1)) < .5, 1, -1); f = hand * 2 * np.pi * (s / (turn * rng.uniform(.75, 1.3, (n, 1)))) + rng.random((n, 1)) * 6.28
    g = np.broadcast_to(radius, (n,))[:, None] * rng.uniform(.7, 1.25, (n, 1)) * ease(0, begin, u) * mix(1, end, u); return c + (a * (np.cos(f) - np.cos(f[:, :1]))[..., None] + b * (np.sin(f) - np.sin(f[:, :1]))[..., None]) * g[..., None]


def stray(rng, P, share=.03, far=.012, fuzz=.0005):
    """Fine disorder in every strand, and a few strands that leave the others."""
    n, K = P.shape[:2]; u = np.linspace(0, 1, K)[None, :, None]; m = rng.random(n) < share; P = P + wander(rng, n, K, (2, 4, 7)) * fuzz * ease(0, .2, u); long = np.linalg.norm(np.diff(P[m], axis=1), axis=2).sum(1)[:, None, None]; P[m] += 1.5 * np.tanh(wander(rng, m.sum(), K, (1, 2)) / 1.5) * far * np.clip(long / .14, .35, 1) * u ** 1.5 * rng.uniform(.4, 1.3, (m.sum(), 1, 1)); return P, m

# ------------------------------------------------------------------------------------------------ color and thickness

COLORS = {  # dark, middle and light tone of the strands of one head, as linear light
    "ash_gold": ((.300, .175, .075), (.740, .515, .265), (.930, .760, .500)), "honey": ((.310, .140, .032), (.810, .475, .140), (.950, .750, .360)), "bronze": ((.115, .045, .011), (.390, .170, .042), (.690, .370, .125)),
    "white_gold": ((.540, .400, .230), (.860, .730, .500), (.950, .890, .730)), "red_gold": ((.220, .066, .012), (.590, .225, .045), (.840, .430, .115)), "rust": ((.095, .020, .006), (.280, .068, .019), (.500, .160, .045)),
    "white": ((.600, .580, .545), (.900, .880, .835), (.980, .970, .945)), "silver": ((.260, .280, .305), (.540, .570, .610), (.820, .845, .880)), "copper": ((.100, .034, .012), (.260, .098, .035), (.460, .200, .078)),
    "violet": ((.060, .020, .095), (.180, .068, .280), (.390, .190, .520)), "black_green": ((.005, .009, .007), (.015, .027, .020), (.048, .088, .063)), "pink_blond": ((.420, .160, .165), (.790, .385, .385), (.940, .660, .640)),
    "dark_brown": ((.022, .010, .005), (.062, .029, .014), (.150, .077, .038)), "ash": ((.075, .071, .067), (.185, .178, .168), (.355, .343, .327)), "lilac": ((.310, .200, .380), (.620, .460, .720), (.860, .740, .920)), "gray_blond": ((.310, .260, .190), (.620, .555, .450), (.860, .810, .710)),
}


def tones(name):
    """The three tones of a color: a name of COLORS, two of them mixed ("honey+bronze"), or the middle tone as "#c99840"."""
    if name[0] == "#": m = np.array([int(name[i:i + 2], 16) / 255 for i in (1, 3, 5)]); m = np.where(m < .04045, m / 12.92, ((m + .055) / 1.055) ** 2.4); return m ** 1.25 * .38, m, 1 - (1 - np.clip(m, 0, 1)) ** 1.8
    return tuple(np.mean([COLORS[n] for n in name.split("+")], 0))


GRAY = [0.]  # share of white hairs on the head that is being made


RIM = np.array([.53, .82, .22])   # where the cold lamp behind the head stands (studio.lights). Hair lets so much of it through that brown would turn to cream, so the strands on that side are darker.


def tint(rng, tone, P, lock=None, root=.62, tip=1.12, spread=.5):
    """Colors (n, K, 3): every lock and every strand has its own place between the dark and the light tone, roots are darker and tips paler. Light hair is lifted over its true color, for the light that would wander about in it."""
    n, K = P.shape[:2]; u = np.linspace(0, 1, K)[None, :, None]; d, m, l = tones(tone); x = rng.normal(0, .3, n) * spread
    if lock is not None: x += rng.normal(0, .40, lock.max() + 1)[lock] * spread
    # Neighbors share a tone, in streaks two or three millimeters wide: finer than a lock, but wide enough to be seen.
    _, j = np.unique(np.floor(P[:, 0] / .0026).astype(int) @ np.array([1, 4001, 16008001]), return_inverse=True); x += np.clip(rng.normal(-.05, .62, j.max() + 1), -1.6, 1.1)[j] * spread
    x = np.clip(x, -1, 1)[:, None]; c = np.where(x < 0, mix(m, d, -x), mix(m, l, x)); g = (GRAY[0] > 0) & (rng.normal(0, .15, j.max() + 1)[j] + rng.random(n) < GRAY[0]); c[g] = mix(c[g], np.array([.80, .78, .74]), .85); return np.clip(c[:, None] * mix(root, 1, ease(0, .3, u)) * mix(1, tip, u ** 2) * (1 + .8 * ease(.05, .65, m.mean())) * (1 - (.62 - .40 * ease(.05, .65, m.mean())) * ease(.1, .75, unit(P - C0) @ RIM)[..., None]), 0, 1.7)


def width(n, K, r=.00011, tip=.35, rng=None, root=.8):
    u = np.linspace(0, 1, K)[None]; w = r * mix(root, 1, ease(0, .15, u)) * mix(1, tip, ease(.55, 1, u)); return np.broadcast_to(w, (n, K)) * (1 if rng is None else rng.uniform(.7, 1.25, (n, 1)))


def hair_material(shine=1., rough=.30, body=.56):
    """The hair shader of Cycles with some plain color in it. That stands for the light that wanders from strand to strand, which nobody has the time to compute: without it blond hair looks gray and takes twice as long."""
    k = f"hair {shine:.2f} {rough:.2f} {body:.2f}"
    if k in bpy.data.materials: return bpy.data.materials[k]
    m = bpy.data.materials.new(k); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, L = t.nodes.new, t.links.new; h = N("ShaderNodeBsdfHairPrincipled"); o = N("ShaderNodeOutputMaterial"); a = N("ShaderNodeAttribute"); a.attribute_name = "tint"; h.model = "CHIANG"; h.parametrization = "COLOR"
    h.inputs["Roughness"].default_value = rough; h.inputs["Radial Roughness"].default_value = .45; h.inputs["Coat"].default_value = .1 * shine; h.inputs["Random Roughness"].default_value = .25; g = N("ShaderNodeGamma"); g.inputs[1].default_value = 1.75; b = N("ShaderNodeVectorMath"); b.operation = "SCALE"; b.inputs["Scale"].default_value = 1.35
    d = N("ShaderNodeBsdfDiffuse"); x = N("ShaderNodeMixShader"); x.inputs[0].default_value = body; L(a.outputs["Color"], g.inputs[0]); L(g.outputs[0], b.inputs[0]); c = N("ShaderNodeVectorMath"); c.operation = "MINIMUM"; c.inputs[1].default_value = (.96, .96, .96); L(b.outputs[0], c.inputs[0]); L(c.outputs[0], h.inputs["Color"]); L(a.outputs["Color"], d.inputs["Color"]); L(h.outputs[0], x.inputs[1]); L(d.outputs[0], x.inputs[2]); L(x.outputs[0], o.inputs[0]); return m


class Strands:
    """Collects bundles of strands with their colors and thickness, and makes one object of them."""
    def __init__(s): s.P, s.r, s.c = [], [], []
    def add(s, P, r, c): s.P.append(P); s.r.append(np.broadcast_to(r, P.shape[:2])); s.c.append(np.broadcast_to(c, P.shape)); return s
    def count(s): return sum(len(p) for p in s.P)
    MOST = 50000                                                     # more hairs than this nobody can tell apart in a picture of 600 pixels, but they cost a gigabyte
    def make(s, name, material=None):
        k = [i for i, P in enumerate(s.P) if len(P)]; s.P, s.r, s.c = ([x[i] for i in k] for x in (s.P, s.r, s.c)); n = s.count()      # alone() and tame() may have taken a whole small bundle
        if n > s.MOST:
            f, g = s.MOST / n, np.random.default_rng(n); K = [np.sort(g.permutation(len(p))[:max(1, round(len(p) * f))]) for p in s.P]; s.P, s.r, s.c = [p[k] for p, k in zip(s.P, K)], [r[k] * min(f ** -.42, 1.5) for r, k in zip(s.r, K)], [c[k] for c, k in zip(s.c, K)]
        for i, P in enumerate(s.P):                                  # every second point goes where a hair runs so smoothly that its curve hardly moves: the points are what the renderer has to sort
            while P.shape[1] > 9 and np.linalg.norm(P[::7, 1:-1:2] - (P[::7, 0:-2:2] + P[::7, 2::2][:, :len(P[0, 1:-1:2])]) / 2, axis=2).mean() < .0005:
                j = np.unique(np.r_[np.arange(0, P.shape[1], 2), P.shape[1] - 1]); P, s.r[i], s.c[i] = P[:, j], s.r[i][:, j], s.c[i][:, j]
            s.P[i] = P
        d = bpy.data.hair_curves.new(name); d.add_curves([p.shape[1] for p in s.P for _ in range(len(p))]); d.position_data.foreach_set("vector", np.concatenate([p.reshape(-1, 3) for p in s.P]).astype(np.float32).ravel())
        a = d.attributes.get("radius") or d.attributes.new("radius", "FLOAT", "POINT"); a.data.foreach_set("value", np.concatenate([r.reshape(-1) for r in s.r]).astype(np.float32)); a = d.attributes.new("tint", "FLOAT_COLOR", "POINT"); c = np.concatenate([c.reshape(-1, 3) for c in s.c]); a.data.foreach_set("color", np.c_[c, np.ones(len(c))].astype(np.float32).ravel())
        d.materials.append(material or hair_material()); o = bpy.data.objects.new(name, d); bpy.context.scene.collection.objects.link(o); return o


def cap(H, density, tone, strength=.8, dark=.6, name="scalp"):
    """A breath of the color of the hair on the skin under it, so that no bald skin shines through and the edge stays soft. Beside a parting it lies lower than the first hairs (density.up), or it would cover their roots and make a wide band of it. Elsewhere it needs its height: a frown lifts the skin, and that came through in spots."""
    d = density(*angles(H.R), H.R); T = H.tri[(d[H.tri] > .004).any(1)]; u = np.unique(T); new = np.full(len(H.P), -1); new[u] = np.arange(len(u)); me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in H.P[u] + H.N[u] * getattr(density, "up", lambda r: .0011)(H.R[u])], [], [tuple(int(x) for x in t) for t in new[T]]); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    a = me.attributes.new("cover", "FLOAT", "POINT"); a.data.foreach_set("value", (d[u] * strength).astype(np.float32)); m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; n = t.nodes.new("ShaderNodeAttribute"); n.attribute_name = "cover"
    t.links.new(n.outputs["Fac"], b.inputs["Alpha"]); b.inputs["Base Color"].default_value = (*(tones(tone)[0] * dark), 1); b.inputs["Roughness"].default_value = .7; b.inputs["Specular IOR Level"].default_value = .1; me.materials.append(m); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o

# ------------------------------------------------------------------------------------------------ fields

def skull(H, p): return unit((H.neutral(p) - C0) / A0)


def hug(w, d, g, height, pull=.9, soft=.012, inward=1.2):
    """Turns a wish into a way along the skin at some height over it. inward: how hard hair that is too high comes back; heavy hair hangs instead."""
    w = unit(w - g * dot(w, g)); return w + g * (np.clip((height - d) / soft, -inward, 1.2) * pull)[..., None]


def combed(H, height, down=.45, spread=.12, turn=None, way=None, hang=0.):
    """Combed back from the forehead: over the top, back along the sides, down at the neck. turn (radians per strand) lets locks go astray. way(x, y, z, w) may change the direction; hang lets the sides hang off the ears."""
    def want(p, s, d, g):
        x, y, z = np.moveaxis(skull(H, p), -1, 0); w = mix(vec(0, 1, -down), vec(spread * x, np.ones_like(x), .15 + .9 * ease(-.55, -.95, y)), np.maximum(ease(.2, .75, z), ease(.48, .30, np.abs(x)) * ease(-.6, -.8, y))[..., None])      # the lowest hairs in the middle go up too, or single ones lie across the forehead
        w = mix(w, vec(-.1 * x, .15, -1.), ease(.25, .9, y)[..., None])
        if way is not None: w = way(x, y, z, w)
        if turn is not None: w = unit(w - g * dot(w, g)); w = w * np.cos(turn)[:, None] + np.cross(g, w) * np.sin(turn)[:, None]
        return hug(w, d, g, height * ease(0, .025, s + .004), inward=mix(1.2, .15, hang * ease(.35, .1, z)))
    return want


def drawn(H, R, goal, K, height, way=None, pile=.006, lift=.12):
    """Strands pulled over the skull to their own goals, close to the skin, piling up a little where they meet. way(x, y, z) is a direction they start with, before they turn to the goal."""
    n = len(R["p"]); P = np.empty((n, K, 3)); p = R["p"] + R["n"] * .0002; P[:, 0] = p; d, g = H.sdf(p); t = None
    for k in range(1, K):
        u = k / (K - 1); v = goal - p; far = np.linalg.norm(v, axis=1); r = np.maximum(np.linalg.norm(p - H.c, axis=1), .05); arc = 2 * r * np.arcsin(np.clip(far / (2 * r), 0, .95)); w = unit(v)
        if way is not None: x, y, z = np.moveaxis(skull(H, p), -1, 0); w = mix(unit(way(x, y, z)), w, ease(0, .6, u))
        # Round the ear, not over it.
        x, y, z = np.moveaxis(skull(H, p), -1, 0); th, ph = np.degrees(np.arctan2(np.abs(x), -y)), np.degrees(np.arcsin(np.clip(z, -1, 1))); ear = ease(58, 70, th) * ease(114, 102, th) * ease(9, 2, ph) * ease(-34, -24, ph); w = mix(w, vec(0, 1., .7), ear[:, None] * .92)
        h = height * min(1, u / .09) + pile * ease(.55, 1, u); w = hug(w, d, g, h, .8, .01) if u < .93 else w; w = unit(w)
        t = unit(R["n"] * lift + w * (1 - lift)) if t is None else unit(t + (w - t) * (.55 if u < .8 else .8)); q = p + t * (arc / (K - k))[:, None]; d, g = H.sdf(q); q = q + g * np.clip(np.maximum(np.minimum(h, .001 + .3 * height), .0014 * min(1, u / .03)) - d, 0, None)[:, None]; d, g = H.sdf(q); P[:, k] = q; p = q
    return P


def swoop(sd, down=1.):
    """How parted hair starts on its way to a knot: off the parting to the side, past the temples and over the ears, never over the face."""
    def way(x, y, z): th = np.degrees(np.arctan2(x * sd, -y)); w = mix(vec(sd * .15, .45, -down), vec(sd, .35, -.05), ease(.3, .9, z)[:, None]); return mix(w, vec(sd, .60, -.38 * down), (ease(74, 48, th) * ease(.9, .7, z))[:, None])
    return way


def slide(w, g, side, front, lie):
    """Hair that lies on a shoulder (lie 0 to 1) goes on to the front or to the back. Without this it follows the slope of the shoulder outwards and ends there as a loose tuft."""
    t = unit(w); t = t - g * dot(t, g); t[:, 0] -= side * np.clip(t[:, 0] * side, 0, None); t[:, 1] += np.where(front < 0, -.7, .7); return mix(unit(w), unit(t - g * dot(t, g)), lie[:, None])


def over(H, p, w):
    """Over the rim of a high collar loose hair swings out in time. When it fell straight upon the rim it broke there into a tuft, and at the nape it ran down inside and climbed out again. Where a wing still stands beside it, it stays inside."""
    q = H.neutral(p); r = q[:, 2]; k = ease(1.465, 1.485, r) * ease(1.615, 1.59, r) * ease(.6, .4, unit((q - C0) / A0)[:, 2]); near = k > 0
    if near.any():
        p, k = p[near], k[near]; out = unit((q[near] - C0) * [1, 1, 0]); d = lambda o, z: H.sdf(p + out * o - [0, 0, z])[0]; wing = np.min([d(.030, 0), d(.050, 0), d(.070, 0), d(.090, 0)], 0); w[near] += out * (1.1 * k * ease(.007, -.004, np.minimum(d(0, .014), d(0, .028))) * ease(.004, .012, wing))[:, None]
    return w


def girth(H):
    """How far from the middle of the neck hair has to hang to pass everything below it, a collar for example: a function of places of the neutral head. It widens slowly from above, so that hair falls past a rim and is not thrown out by it."""
    a, z, x = np.linspace(-np.pi, np.pi, 73), np.arange(1.46, 1.64, .005), np.arange(.03, .135, .003); g = np.stack(np.meshgrid(a, z, x, indexing="ij"), -1); q = vec(np.sin(g[..., 0]) * g[..., 2], C0[1] - np.cos(g[..., 0]) * g[..., 2], g[..., 1]); r = np.where(H.sdf(q @ H.M.T + H.t)[0] < .001, g[..., 2], .045).max(2)
    for k in range(1, len(z)): r[:, k] = np.maximum(r[:, k], r[:, k - 1] - .0016)
    r = gaussian_filter1d(np.maximum(r, gaussian_filter1d(r, 1.5, 0, mode="wrap")), 1.5, 1); return lambda q: map_coordinates(r, [(np.arctan2(q[:, 0], C0[1] - q[:, 1]) + np.pi) / (a[1] - a[0]), (q[:, 2] - z[0]) / .005], order=1, mode="nearest")


def winged(H, side):
    """1 for strands on the side where a high wing of the collar stands out beside the neck, else 0."""
    g = np.stack(np.meshgrid(np.arange(.105, .165, .004), (-.03, -.01, .01), (1.50, 1.52, 1.54)), -1).reshape(-1, 3); a, b = [float((H.sdf(g * [k, 1, 1] @ H.M.T + H.t)[0] < .002).sum() > 8) for k in (-1, 1)]; return np.where(side > 0, b, a)


def falling(H, side, height, front, top_=.95, back=.28, cheek=.10, open_face=62, tucked=1.):
    """Loose hair from a parting: over the top and past the temples to the side, down along the head, and in the air under the ears down onto the shoulders. front (-1 to 1): before or behind the shoulder. Nothing falls inside open_face degrees from the nose. tucked=0 is for short wisps, which end above any collar."""
    wing = tucked * winged(H, side); front = np.where(wing > 0, .3, front)
    def want(p, s, d, g):
        q = H.neutral(p); x, y, z = np.moveaxis(unit((q - C0) / A0), -1, 0); r = q[:, 2]; air = ease(1.53, 1.47, r); top = ease(.35, top_, z); th = np.degrees(np.arctan2(x * side, -y)); face = ease(open_face + 6, open_face - 14, th) * ease(.88, .70, z)
        w = mix(vec(side * cheek, back * ease(0, -.8, y) + .05, -1.), vec(side, .22 + .25 * (y < 0), .1), top[:, None]); w = mix(w, vec(side * 1., .55, -.42), face[:, None])
        # What goes behind the shoulder turns back already beside the neck. If it came down on top of the shoulder, it would lie there in a loop.
        away = np.clip(front, 0, 1) * ease(1.63, 1.57, r) * ease(.72, .5, z); w[:, 1] += .75 * away; w[:, 0] -= side * .12 * away
        # Beside a wing there is no way over the shoulder: the hair is put behind the ear and falls down the back, inside of the collar.
        tuck = wing * ease(1.625, 1.59, r); w = mix(w, vec(-side * .5 * ease(95, 125, th), 1.3 * ease(150, 118, th), -.55 - .6 * ease(105, 140, th)), tuck[:, None]); air = air * (1 - wing * ease(150, 118, th))
        # On the shoulders the hair slides to the front or to the back, not outwards.
        lie = ease(1.50, 1.42, r) * ease(.05, .015, d); w = mix(w, vec(side * (.05 - .18 * lie) + side * .8 * face, (.32 + .5 * lie) * front * ease(1.50, 1.42, r) + .3 * face, -1.), air[:, None])
        w = mix(hug(w, d, g, height * ease(0, .05, s + .003), inward=mix(1.2, .12, ease(.40, .12, z))), slide(w, g, side, front, ease(1.54, 1.49, r) * ease(.05, .015, d) * ease(.2, .6, g[:, 2])) + g * np.clip((height * .5 - d) / .02, 0, 1)[:, None], air[:, None])
        return over(H, p, w)
    return want


def cut(P, keep):
    """Cuts strands at a share of their length (n) and spreads their points again."""
    n, K = P.shape[:2]; t = np.linspace(0, 1, K)[None] * keep[:, None] * (K - 1); i = np.clip(t.astype(int), 0, K - 2); f = (t - i)[..., None]; a = np.arange(n)[:, None]; return P[a, i] * (1 - f) + P[a, i + 1] * f


def even(rng, P, i, z, rough=.012):
    """Cuts long hair at one height, a little uneven, or it ends in thin strings."""
    return cut(P, below(P, z + rng.normal(0, rough, i.max() + 1)[i] + rng.normal(0, .004, len(i))))


def below(P, z):
    """Share of a strand that lies above the height z (per strand)."""
    K = P.shape[1]; m = P[:, :, 2] < z[:, None]; m[:, :K // 6] = False; return np.where(m.any(1), m.argmax(1) / (K - 1), 1.)


def finish(H, rng, S, P, R, i, tone, r=.00011, low=None, share=.03, far=.012, fuzz=.0005, tip=.35, curl=False, **k):
    """Last steps of combed and loose hair: disorder, off the skin, thickness, color. curl: short curls, which end where they meet the ear."""
    P, m = stray(rng, P, share, far, fuzz); d = (H.sdf(P)[0] < -.006) & (H.neutral(P)[..., 2] < 1.485); d[:, :4] = False
    if d.any(): keep = np.where(d.any(1), np.maximum(d.argmax(1), 3) / (P.shape[1] - 1), 1.); P = cut(P, keep)   # hair that slips under a collar ends there (behind the ears it does not: it stood there in frayed tufts)
    P = hold(H, P, .0010 if low is None else low)
    if curl:      # one that grew into the ear was pushed out on the far side in one leap, and straight wisps stood there
        s = np.linalg.norm(np.diff(P, axis=1), axis=2); d = s > np.maximum(.006, 4 * np.median(s, axis=1))[:, None]; P = cut(P, np.where(d.any(1), np.maximum(d.argmax(1), 2) / (P.shape[1] - 1), 1.))
    w = width(len(P), P.shape[1], r, tip, rng) * mix(.55, 1, ease(.1, .9, R["d"]))[:, None]; w = np.where(m[:, None], w * .7, w); S.add(P, w, tint(rng, tone, P, i, **k)); return P


def twice(rng, R, P, i, c, n, first, second, shape=None, key=None, tight=1., fan=0.):
    """Two orders of locks: strands into n small ones after the big ones. first and second are (least, most) of the drawing together, tight weakens it per strand, fan opens the ends again, so that long hair ends in a brush and not in a string."""
    v = np.linspace(0, 1, P.shape[1]); P = gather(P, i, c, np.outer(rng.uniform(*first, len(c))[i] * tight, ease(.05, .7, v) * mix(1, 1 - fan, ease(.55, 1, v))), shape); j, e = locks(rng, R, P, n, key); return gather(P, j, e, np.outer(rng.uniform(*second, len(e))[j] * tight, ease(0, .8, v)))

# ------------------------------------------------------------------------------------------------ bundles: tails, braids, knots

def sides(c, H=None, out=None):
    """Tangent, way across and way out along one path (M, 3); out comes from the skin when a head is given."""
    t = unit(np.gradient(c, axis=0))
    if out is None: out = H.sdf(c)[1] if H is not None else np.broadcast_to([0, -1., 0], c.shape)
    out = unit(out - t * dot(out, t))
    for _ in range(6): out[1:-1] = (out[:-2] + 2 * out[1:-1] + out[2:]) / 4
    out = unit(out - t * dot(out, t)); return t, np.cross(out, t), out


def disk(rng, n, edge=.6):
    """Places in a round cross-section, more of them near the rim, where they are seen."""
    a = rng.random(n) * 2 * np.pi; r = rng.random(n) ** (.5 * edge); return np.cos(a) * r, np.sin(a) * r


def plait(rng, S, c, wide, tone, H=None, out=None, n=9000, pitch=2.3, flat=.62, fuzz=.0006, r=.00012, seed_tone=.5, **k):
    """A braid of three along a path c (M, 3). wide: half of its width per point. Strands that come loose make it live."""
    M = len(c); t, a, o = sides(c, H, out); wide = np.broadcast_to(np.asarray(wide, float), (M,)); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1) / (pitch * 2 * (wide[1:] + wide[:-1]) / 2))] * 2 * np.pi
    for b in range(3):
        f = s + b * 2 * np.pi / 3; m = c + a * (wide * .56 * np.sin(f))[:, None] + o * (wide * flat * .52 * np.sin(2 * f))[:, None]; tb = unit(np.gradient(m, axis=0)); ob = unit(o - tb * dot(o, tb)); ab = np.cross(ob, tb); q = n // 3; x, y = disk(rng, q); tw = rng.normal(0, .10, q)[:, None] + .5 * np.sin(f)[None]
        X = x[:, None] * np.cos(tw) - y[:, None] * np.sin(tw); Y = x[:, None] * np.sin(tw) + y[:, None] * np.cos(tw); P = m[None] + (ab[None] * X[..., None] * .50 + ob[None] * Y[..., None] * .50 * (flat + .2)) * wide[None, :, None]
        P = P + wander(rng, q, M, (3, 6, 11)) * fuzz; z = rng.random(q) < .05; P[z] += wander(rng, z.sum(), M, (2, 5, 9)) * .0022; i = (np.floor((np.arctan2(y, x) / np.pi + 1) * 8).astype(int) % 16); S.add(P, width(q, M, r, .7, rng, 1), tint(rng, tone, P, i, root=1, tip=1.05, spread=seed_tone, **k))
    return c


def tuft(rng, S, c, wide, tone, n=2500, H=None, spread=1., r=.00011, **k):
    """The loose end after the last ring of a braid: a brush of uneven hair that opens a little and thins out."""
    M = len(c); t, a, o = sides(c, H); x, y = disk(rng, n, 1.4); u = np.linspace(0, 1, M); w = wide * mix(.62, .62 + .55 * spread, ease(0, .6, u)) * mix(1, .55, u ** 2); L = rng.uniform(.35, 1, n) ** .6; j = rng.integers(0, 7, n); sway = wander(rng, 7, M, (1, 2)) * wide * .35 * u[None, :, None]
    P = c[None] + (a[None] * x[:, None, None] + o[None] * y[:, None, None]) * w[None, :, None] + sway[j]; P = cut(P + wander(rng, n, M, (1, 2, 4)) * wide * .10 * u[None, :, None], L); S.add(P, width(n, M, r, .3, rng, 1), tint(rng, tone, P, j, root=.95, **k))


def coil(rng, S, middle, axis, radius, tone, H=None, n=9000, turns=1.35, tall=.72, K=64, r=.00012, swirl=.0, **k):
    """A knot: hair wound round an axis like wool on a ball, in a few thick turns with valleys between them."""
    axis = unit(np.asarray(axis, float)); e = unit(np.cross(axis, [1., .1, .2])); f = np.cross(axis, e); g = 5; q = n // g; u = np.linspace(0, 1, K)[None]
    for b in range(g):
        # Each turn is a rope that climbs from the edge of the knot to its middle.
        x, y = disk(rng, q, .5); lat = np.radians(mix(-22, 78, (b + .5) / g + .16 * u)); a0 = b * 2.4 + swirl; th = a0 + 2 * np.pi * turns * u * (1 + .15 * b / g); rr = radius * (1 + .05 * np.sin(b * 2.1)); rope = radius * .30 * mix(1, .75, b / g) * np.sin(np.pi * np.clip(u * .96 + .02, 0, 1)) ** .35
        d = e * (np.cos(lat) * np.cos(th))[..., None] + f * (np.cos(lat) * np.sin(th))[..., None] + axis * (np.sin(lat) * tall)[..., None]; m = np.asarray(middle) + d * (rr * .80); t = unit(np.gradient(m, axis=1)); o = unit(d - t * dot(d, t)); s = np.cross(o, t); tw = 1.6 * u + rng.normal(0, .12, q)[:, None]
        X = x[:, None] * np.cos(tw) - y[:, None] * np.sin(tw); Y = x[:, None] * np.sin(tw) + y[:, None] * np.cos(tw); P = m + (s * X[..., None] + o * Y[..., None]) * rope[..., None]; P = P + wander(rng, q, K, (2, 5, 9)) * .0006; z = rng.random(q) < .03; P[z] += wander(rng, z.sum(), K, (1, 3)) * .003
        P = hold(H, P, .001) if H is not None else P; i = np.floor((np.arctan2(y, x) / np.pi + 1) * 6).astype(int); S.add(P, width(q, K, r, .6, rng, 1), tint(rng, tone, P, i, root=.9, tip=1.02, **k))


def ball(middle, radius, tone, dark=.35):
    """A dark core, so that nobody looks through a knot."""
    a, z = np.meshgrid(np.linspace(0, 2 * np.pi, 24, endpoint=False), np.linspace(-np.pi / 2, np.pi / 2, 14), indexing="ij"); v = (np.asarray(middle) + radius * vec(np.cos(a) * np.cos(z), np.sin(a) * np.cos(z), np.sin(z))).reshape(-1, 3); me = bpy.data.meshes.new("core"); me.from_pydata(v.tolist(), [], [(i * 14 + j, (i + 1) % 24 * 14 + j, (i + 1) % 24 * 14 + j + 1, i * 14 + j + 1) for i in range(24) for j in range(13)])
    m = bpy.data.materials.new("core"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*(tones(tone)[0] * dark), 1); b.inputs["Roughness"].default_value = .9; me.materials.append(m); o = bpy.data.objects.new("core", me); bpy.context.scene.collection.objects.link(o); EXTRA.append(o); return o

EXTRA = []   # meshes a style makes besides its strands
MARKS = {}   # places a style leaves for ornaments: name -> (points, way out, size)

# ------------------------------------------------------------------------------------------------ styles for men

STYLES = {}
def style(f): STYLES[f.__name__] = f; return f


def short(H, rng, S, tone, R, L, h, n=420, small=4200, K=22, down=.45, spread=.12, astray=.12, lift=.4, bend=.012, wave=.0022, way=None, first=(.4, .8), second=(.3, .75), tight=1., **k):
    """Combed hair of any length that stays on the head. L and h per strand are the length and the height of the outer hair."""
    i, c = locks(rng, R, R["p"][:, None], n); q = len(c); L = L * rng.uniform(.8, 1.1, q)[i] * rng.uniform(.88, 1.05, len(i)); h = h * rng.uniform(.25, 1, len(i)) ** .6 * rng.uniform(.75, 1.2, q)[i]
    P = grow(H, R, L, K, combed(H, h, down, spread, rng.normal(0, astray, q)[i], way), lift, bend); return finish(H, rng, S, twice(rng, R, P, i, c, small, first, second, waves(rng, P[c], wave, .055, L[c]), None, tight), R, i, tone, **k)


@style
def swept(H, rng, tone, S, n=52000, line="man", volume=1., **o):
    """Short at the sides, longer on top, brushed back with a little height at the forehead."""
    R = H.roots(rng, n, scalp(line)); u = skull(H, R["p"]); top = ease(.25, .7, u[:, 2]); front = ease(.1, .8, -u[:, 1]) * top
    short(H, rng, S, tone, R, mix(.026, .085, top) * mix(1, 1.15, front), volume * (mix(.0038, .012, top) + .011 * front), lift=.18 * (1 - top) + .25 * top + .45 * front, bend=mix(.008, .02, front), tight=mix(.45, 1, top)); return scalp(line)


@style
def slick(H, rng, tone, S, n=52000, line="peak", volume=1., **o):
    """Combed back flat and shining, every hair in its place."""
    R = H.roots(rng, n, scalp(line)); u = skull(H, R["p"]); top = ease(.2, .7, u[:, 2]); front = ease(.2, .9, -u[:, 1]) * top
    short(H, rng, S, tone, R, mix(.05, .12, top), volume * (.0035 + .003 * top + .004 * front), n=260, small=1500, K=26, astray=.05, lift=.2, bend=.01, wave=.0010, first=(.25, .5), second=(.5, .85), share=.012, far=.006, fuzz=.0003); return scalp(line)


@style
def side_part(H, rng, tone, S, n=54000, line="man", part=.026, volume=1., **o):
    """A clean parting on one side, the top laid over to the other, short at the neck."""
    way_ = lambda r: part + .0025 * np.sin(r[..., 1] * 70); R = parted(H, rng, n, scalp(line), way_, 7000); u = skull(H, R["p"]); s = np.sign(part); lid = way_(R["r"]); other = (R["r"][:, 0] * s < lid * s) & (u[:, 1] < .55); gap = np.abs(R["r"][:, 0] - lid) < .0007; keep = ~(gap & (u[:, 2] > .3) & (u[:, 1] < .35)); R = {k: v[keep] for k, v in R.items()}; u, other = u[keep], other[keep]
    top = ease(.3, .75, u[:, 2]); front = ease(.2, .85, -u[:, 1]) * top; go = np.where(other, -s, s)
    def way(x, y, z, w): t = ease(.25, .7, z) * ease(.75, .1, y); return mix(w, vec(go, .55 + .25 * (y < -.3), .12), t[:, None])
    near = ease(.0, np.where(other, .046, .012), np.abs(R["r"][:, 0] - part));      # the high side rises slowly from the parting, or its shadow makes a broad dark band of it
    R["s"] = go; short(H, rng, S, tone, R, np.where(other, mix(.028, .098, top), mix(.026, .05, top)), volume * (mix(.0038, .010, top) + np.where(other, .009 * front, 0)) * mix(.35, 1, near), lift=np.where(other, .2 + .1 * top + .3 * front, .18) * mix(.3, 1, near), bend=mix(.008, .018, front), way=way, down=.7, astray=.10, wave=.0025, tight=np.where(other, mix(.45, 1, top), .4)); return seam(scalp(line), way_)


@style
def curly(H, rng, tone, S, n=46000, line="man", volume=1., length=1., radius=.0075, **o):
    """Thick short curls, the head of a Bellona."""
    R = H.roots(rng, n, scalp(line, 4)); u = skull(H, R["p"]); top = ease(.1, .75, u[:, 2]); i, c = locks(rng, R, R["p"][:, None], 560); q = len(c); L = length * mix(.035, .085, top) * rng.uniform(.75, 1.15, q)[i] * rng.uniform(.93, 1.03, len(i)); h = volume * mix(.007, .020, top) * rng.uniform(.3, 1, q)[i] ** .7; K = 40; v = np.linspace(0, 1, K)
    P = grow(H, R, L, K, combed(H, h, .8, .6, rng.normal(0, .55, q)[i]), .7, .016); P = gather(P, i, c, np.outer(rng.uniform(.5, .8, q)[i], ease(0, .5, v)), curls(rng, P[c], radius, .036, L[c], .35, .8)); j, e = locks(rng, R, P, 3000); P = gather(P, j, e, np.outer(rng.uniform(.2, .7, len(e))[j], ease(.2, .8, v)))
    finish(H, rng, S, P, R, i, tone, low=.0012, share=.03, far=.008, fuzz=.0005, curl=True); return scalp(line, 4)


@style
def coils(H, rng, tone, S, n=60000, line="man", volume=1., length=.030, **o):
    """Tight small coils cut to a round shape."""
    R = H.roots(rng, n, scalp(line, 3)); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 1700); q = len(c); L = length * 1.6 * mix(.45, 1, ease(-.1, .8, u[:, 2])) * rng.uniform(.85, 1.1, q)[i]; K = 36; v = np.linspace(0, 1, K)
    P = grow(H, R, L * .62, K, lambda p, s, d, g: g + vec(0 * d, .1, .25), .95, .05); P = gather(P, i, c, np.outer(rng.uniform(.4, .75, q)[i], ease(0, .4, v)), curls(rng, P[c], .0030, .0115, L[c], .15, 1)); finish(H, rng, S, P, R, i, tone, share=.05, far=.004, fuzz=.0006, r=.00010); return scalp(line, 3)


@style
def shoulder(H, rng, tone, S, n=66000, line="man", length=.33, volume=1., wave=.006, **o):
    """Long hair of a man: brushed back from the forehead, behind the ears, down to the shoulders in soft locks of different length."""
    # Strands lie in locks, locks in big locks as wide as a finger. Every big lock has its own length and its own distance from the neck, or all together are one closed sheet, a hood.
    R = H.roots(rng, n, scalp(line)); I, C = locks(rng, R, R["p"][:, None], 74); loose = rng.random(len(C)); u = skull(H, R["p"]); side = R["s"][C][I]; wing = winged(H, side); rim = girth(H); i, c = locks(rng, R, R["p"][:, None], 260, I * 1.); q = len(c)
    # High round the neck stands a collar: more than half of the locks go down inside of it, or one looks into a dark hollow between the neck and the hair. Beside a wing all do.
    inside = (wing > 0) | (H.collar & (loose < .62) & (R["th"][C] < 150))[I]
    L = length * 1.15 * rng.uniform(.88, 1.05, q)[i] * rng.uniform(.93, 1.03, len(i)); front = ease(.2, .9, -u[:, 1]) * ease(.3, .7, u[:, 2]); h = volume * (.010 + .004 * ease(0, .7, u[:, 2]) + .008 * front) * rng.uniform(.4, 1, q)[i] ** .7 * rng.uniform(.7, 1.1, len(i)); turn = rng.normal(0, .10, q)[i]; front_ = np.where(R["th"][C] < 112, rng.choice([-1., .4], len(C), p=[.65, .35]), .5)[I]; front_ = np.where(H.collar, .5, front_); near = np.where(inside, .040, .014) * loose[I] * volume + .001
    def way(m):
        h_, side_, f_, near_, in_ = h[m], side[m], front_[m], near[m], inside[m]; back = combed(H, h_, .75, .22, turn[m], hang=.8)
        def want(p, s, d, g):
            n_ = H.neutral(p); r = n_[:, 2]; air = ease(1.535, 1.475, r)[:, None]; x, y, z = np.moveaxis(skull(H, p), -1, 0); lie = ease(1.50, 1.42, r) * ease(.05, .015, d) * ~in_; w = vec(side_ * (mix(.10, .02, ease(0, .5, y)) - .2 * lie), (1 + 1.2 * lie) * mix(.16 * ease(.6, -.1, y), f_ * .35, ease(1.49, 1.42, r)), -1.); th, ph = angles(n_); ear = (ease(58, 70, th) * ease(112, 102, th) * ease(11, 4, ph) * ease(-34, -26, ph))[:, None]; air = air * (1 - ear); w = mix(w, vec(-side_ * .25 * ease(88, 104, th), 1., .45 * ease(102, 86, th)), ear)
            w = mix(back(p, s, d, g), slide(w, g, side_, f_, lie * ease(.35, .75, g[:, 2])) + g * np.clip((h_ * .5 - d) / .02, 0, 1)[:, None], np.maximum(air, ease(-.2, .6, y)[:, None] * ease(.75, .4, z)[:, None] * .85))
            # Behind the ears it keeps to the neck, or to the collar. When it only fell there, it hung as wide as the ears and the rim of the collar drove it out still farther. Inside of a collar it comes a little forward, where it is seen.
            o = (n_ - C0) * [1, 1, 0]; far = np.linalg.norm(o, axis=1); go = np.clip((np.where(in_, np.minimum(.062 + near_, rim(n_) - .012), rim(n_) + near_) - far) / .015, -.7, .7); fall = o / far[:, None] * go[:, None] + vec(0 * r, .06 - in_ * .40 * ease(1.55, 1.51, r) * ease(88, 100, th), -1.); return mix(unit(w), unit(fall), (ease(1.63, 1.56, r) * ease(92, 110, th) * (1 - lie))[:, None])
        return want
    P = np.empty((len(i), 46, 3)); both = [(m, G, {k: v[m] for k, v in R.items()}) for m, G in ((~inside, H), (inside, H.bare())) if m.any()]      # between the collar and the neck the field of the clothes would push everything out over the rim
    for m, G, Q in both: P[m] = grow(G, Q, L[m], 46, way(m), .3 + .35 * front[m], .018, .0012)
    z = H.top - np.where(wing > 0, .235 + .070 * rng.random(len(C))[I], length + .015 - .10 * rng.random(len(C))[I] ** 1.6) + rng.normal(0, .010, q)[i] + .022 * rng.random(len(i)) ** 2; P = cut(P, below(P, z)); L = np.linalg.norm(np.diff(P, axis=1), axis=2).sum(1); v = np.linspace(0, 1, 46)
    P = gather(P, I, C, np.outer(rng.uniform(.45, .85, len(C))[I], ease(.30, .75, v)), waves(rng, P[C], wave, .12, L[C], .6, .7)); P = twice(rng, R, P, i, c, 3400, (.35, .75), (.3, .75), waves(rng, P[c], wave * .5, .095, L[c], .5, .5), I * 1., fan=.3); P, _ = stray(rng, P, .03, .014)
    for m, G, Q in both:
        # What was drawn together through the ear or a rim comes out and lies round it softly. What still is deep in there ends, or it stands out as a frayed tuft.
        p = P[m]
        for _ in range(3): p = hold(G, p, .0012); p[:, 5:] = mix(p, gaussian_filter1d(p, 1.6, axis=1, mode="nearest"), ease(4, 10, np.arange(46))[None, :, None])[:, 5:]
        d = (G.sdf(p)[0] < -.003) | (G is not H) & (H.neutral(p)[..., 2] < 1.43); d[:, :6] = False; p = cut(p, np.where(d.any(1), d.argmax(1) / 45, 1.)); finish(G, rng, S, p, Q, i[m], tone, low=.0012, share=0, tip=.45, spread=.75)
    return scalp(line)


@style
def tied(H, rng, tone, S, n=52000, line="man", tail=True, high=-2, volume=1., **o):
    """Drawn back tight and tied at the back of the head, with a tail down the neck."""
    R = H.roots(rng, n, scalp(line)); G = H.place(180, high, 1, .012); i, c = locks(rng, R, R["p"][:, None], 240); q = len(c); x, y = disk(rng, len(i), 1); goal = G + np.c_[x * .008, 0 * x, y * .008]; h = volume * .0045 * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i]
    P = drawn(H, R, goal, 30, h); finish(H, rng, S, twice(rng, R, P, i, c, 1500, (.1, .35), (.35, .8)), R, i, tone, share=.02, far=.006, fuzz=.0003, tip=.8)
    if tail: down = spline([G, G + [0, .03, -.005], G + [.004, .045, -.05], G + [.012, .045, -.12], G + [.016, .05, -.21]], 40); tuft(rng, S, down, .016, tone, 9000, H, 1.3)
    MARKS["tie"] = (G + [0, .008, 0], np.array([0, 1., 0]), .011); return scalp(line)


def shaved(H, rng, S, tone, keep, n=26000, length=.0016, line="man", r=.00006):
    """What the razor leaves: keep(th, ph, r) gives where the skin shows stubble."""
    f = scalp(line, 6); g = lambda th, ph, q: f(th, ph, q) * keep(th, ph, q); R = H.roots(rng, n, g); P = grow(H, R, length * rng.uniform(.6, 1.2, len(R["p"])), 4, combed(H, np.full(len(R["p"]), .002)), .75, .01); S.add(P, width(len(P), 4, r, .7, rng), tint(rng, tone, P, None, root=.8)); return g


@style
def crest(H, rng, tone, S, n=36000, line="man", volume=1., wide=.027, length=.068, **o):
    """Shaved sides and a crest from the forehead to the neck."""
    f = scalp(line); half = lambda ph: wide * mix(.75, 1, ease(20, 60, ph)); inside = lambda th, ph, r: ease(1.12, .92, np.abs(r[..., 0]) / half(ph)) * (ph > -14); R = H.roots(rng, n, lambda th, ph, r: f(th, ph, r) * inside(th, ph, r)); u = skull(H, R["p"]); front = ease(.0, .9, -u[:, 1])
    edge = np.clip(np.abs(R["r"][:, 0]) / wide, 0, 1); L = length * mix(1, .6, ease(.3, 1, u[:, 1])) * mix(1, .62, edge); h = volume * mix(.029, .012, ease(0, .9, u[:, 1])) * mix(1, .45, edge)
    short(H, rng, S, tone, R, L, h, n=200, small=2400, K=24, astray=.12, lift=.78, bend=.045, wave=.003, spread=.0, way=lambda x, y, z, w: vec(-.25 * x, 1., mix(.45, -.8, ease(0, .8, y))))
    shaved(H, rng, S, tone, lambda th, ph, r: 1 - inside(th, ph, r)); return lambda th, ph, r: f(th, ph, r) * mix(.28, 1, inside(th, ph, r))


@style
def cropped(H, rng, tone, S, n=80000, line="man", length=.007, volume=1., **o):
    """Cropped like a soldier's."""
    R = H.roots(rng, n, scalp(line, 2.5)); u = skull(H, R["p"]); top = ease(.3, .8, u[:, 2]); L = length * mix(.45, 1.25, top) * rng.uniform(.75, 1.1, len(top)); i, c = locks(rng, R, R["p"][:, None], 1500); a = rng.normal(0, .3, len(c))[i]
    P = grow(H, R, L, 7, combed(H, L * .6, .9, .3, a), .55, .012, .0004); P = gather(P, i, c, np.outer(rng.uniform(.1, .45, len(c))[i], np.linspace(0, 1, 7))); S.add(P, width(len(P), 7, .00009, .5, rng) * mix(.5, 1, R["d"])[:, None], tint(rng, tone, P, i, root=.7, spread=.45)); return scalp(line, 2.5)


@style
def thin(H, rng, tone, S, n=26000, line="receding", length=.055, **o):
    """Receding and thin, combed back over what is left."""
    f = scalp(line, 7, 2.5); g = lambda th, ph, r: f(th, ph, r) * mix(1, .38, ease(35, 65, ph)); R = H.roots(rng, n, g); u = skull(H, R["p"]); top = ease(.35, .8, u[:, 2])
    short(H, rng, S, tone, R, mix(.024, length, top), .004 + .003 * top, n=260, small=1700, astray=.16, lift=.25, bend=.01, wave=.002, r=.0001, share=.06, far=.012); return lambda th, ph, r: g(th, ph, r) * .7


@style
def wreath(H, rng, tone, S, n=30000, **o):
    """Bald on top, a short ring of hair round the back."""
    f = scalp("receding", 5, 2); edge = lambda th, ph: ph - np.interp(th, [58, 66, 80, 105, 140, 180], [2, 9, 18, 22, 19, 14]); g = lambda th, ph, r: f(th, ph, r) * ease(13, -7, edge(th, ph)); R = H.roots(rng, n, g); back = ease(62, 112, R["th"]); L = mix(.0075, .026, back) * mix(.45, 1, ease(8, -10, edge(R["th"], R["ph"]))) * rng.uniform(.6, 1.1, len(back)); short(H, rng, S, tone, R, L, .0012 + .10 * L, n=420, small=2600, down=.75, astray=.16, lift=.22, share=.05, far=.005, tight=mix(.25, .55, back), r=.0001, tip=.2); return lambda th, ph, r: g(th, ph, r) * .7


@style
def bald(H, rng, tone, S, n=52000, line="receding", length=.0010, **o):
    """Shaved to the skin, a shadow of stubble where hair would grow."""
    shaved(H, rng, S, tone, lambda th, ph, r: 1., n, length, line, .00004); f = scalp(line, 12, 1); return lambda th, ph, r: f(th, ph, r) * .22


@style
def ice_braid(H, rng, tone, S, n=30000, line="man", length=.42, side=1, volume=1., **o):
    """Shaved sides, the long hair of the top drawn back into one thick braid that lies over the shoulder. For the people of the ice."""
    f = scalp(line); keep = lambda th, ph, r: ease(.052, .044, np.abs(r[..., 0])) * ease(4, 12, ph); R = H.roots(rng, n, lambda th, ph, r: f(th, ph, r) * keep(th, ph, r)); G = H.place(180, 14, 1, .014); i, c = locks(rng, R, R["p"][:, None], 130); q = len(c); x, y = disk(rng, len(i), 1); goal = G + np.c_[x * .012, 0 * x, y * .012]; h = volume * .009 * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i]
    P = drawn(H, R, goal, 30, h, pile=.008); finish(H, rng, S, twice(rng, R, P, i, c, 900, (.25, .6), (.35, .8)), R, i, tone, share=.03, far=.008, tip=.9); braid_over(H, rng, S, tone, G, side, .017, length); shaved(H, rng, S, tone, lambda th, ph, r: 1 - keep(th, ph, r), line=line); return lambda th, ph, r: f(th, ph, r) * mix(.25, 1, keep(th, ph, r))

# ------------------------------------------------------------------------------------------------ styles for women

def lay(H, p, way, height):
    """A place on top of everything that is worn: comes from outside along a way until it is at some height over cloth or skin."""
    way = unit(np.asarray(way, float)); q = np.asarray(p, float) + way * .24
    for _ in range(60):
        d = H.sdf(q[None])[0][0] - height
        if d < .0004: break
        q = q - way * max(d * .7, .0005)
    return q


def braid_over(H, rng, S, tone, G, side, wide, length=.42, n=10000):
    """A braid from a knot of hair at G round the neck and over the shoulder down the chest, on top of collar and cloth."""
    c = H.c; z = H.top; h = wide * .85; P = [G, G + H.M @ np.array([side * .018, .016, -.026])]
    for x, y, down, way in ((.078, .030, .222, (side, .8, .5)), (.092, -.010, .262, (side * .8, .1, .9)), (.098, -.060, .305, (side * .5, -.5, .9)), (.092, -.100, .365, (side * .25, -1, .5)), (.086, -.120, .445, (side * .2, -1, .3))): P.append(lay(H, [side * x, c[1] + y, z - down], way, h))
    if P[2][2] > P[1][2] - .008:      # a wing or a collar stands higher than the braid begins, so there is no way over the shoulder: it hangs down the back, inside of it
        c = spline([G, H.place(140, -34, side, h), H.place(156, -46, side, h), H.place(168, -58, side, h)], 90); plait(rng, S, c, wide * mix(.75, 1, ease(0, .15, np.linspace(0, 1, 90))), tone, H, n=n); return c
    # On broad shoulders and high collars some places come out higher than the ones before. The braid only goes down.
    q = P[:2] + [p for k, p in enumerate(P[2:], 2) if p[2] < min(o[2] for o in P[:k]) - .012]; c = spline(q, 400)
    for k in np.flatnonzero((H.sdf(c)[0] < 0) & (c[:, 2] > P[2][2])): c[k] = lay(H, c[k], (side * .5, .3, .9), h)      # over the edge of a collar, not through it
    for _ in range(3): d, g = H.sdf(c); c = c + g * np.clip(h - d, 0, .02)[:, None]; c = np.r_[c[:1], gaussian_filter1d(c, 9, axis=0, mode="nearest")[1:]]
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))]; c = c[s < length]; c = c[np.linspace(0, len(c) - 1, 150).astype(int)]
    d, g = H.sdf(c); c = c + g * np.clip(wide * .8 - d, 0, None)[:, None]; u = np.linspace(0, 1, len(c)); plait(rng, S, c, wide * mix(1, .72, u) * mix(.75, 1, ease(0, .08, u)), tone, H, n=n); t = unit(c[-1] - c[-4]); e = spline([c[-1] - t * .004, c[-1] + t * .02, c[-1] + t * .05 + [0, 0, -.01]], 14); tuft(rng, S, e, wide * .72, tone, 2200, H)
    MARKS["braid"] = (c, H.sdf(c)[1], wide); MARKS["braid_end"] = (c[-1], t, wide * .5); return c


@style
def long_waves(H, rng, tone, S, n=64000, line="woman", part=.012, length=.34, volume=1., wave=.007, spread=.5, **o):
    """Long and loose with a parting, in slow waves over the shoulders."""
    lid = lambda r: part + .003 * np.sin(r[..., 1] * 60); R = parted(H, rng, n, scalp(line), lid); side = np.where(R["r"][:, 0] > lid(R["r"]), 1., -1.); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 300, side); q = len(c); side = side[c][i]; th = R["th"][c][i]; L = length * 1.22 * rng.uniform(.9, 1.05, q)[i] * rng.uniform(.93, 1.03, len(i)); h = volume * mix(.35, 1, ease(0, .05, np.abs(R["r"][:, 0] - part))) * mix(.012, .02, ease(-.4, .6, u[:, 2])) * rng.uniform(.15, 1, q)[i] ** .7 * rng.uniform(.75, 1.1, len(i))
    front = np.where(rng.random(q)[i] < .5 + .5 * (th < 75), -1., 1.) * ease(150, 105, th); front = np.where(th > 118, .6, front); P = grow(H, R, L, 48, falling(H, side, h, front), .35, .016, .0015, -.0002); wing = winged(H, side) > 0
    if wing.any():      # beside a wing the hair falls on inside of it, along the neck. In the field of the clothes it found no way there and ended at the ear in a lump.
        G = H.bare(); Q = {k: v[wing] for k, v in R.items()}; way = falling(G, side[wing], h[wing], front[wing]); near = .056 + .016 * rng.random(q)[i][wing]
        def want(p, s, d, g): n_ = G.neutral(p); o = (n_ - C0) * [1, 1, 0]; far = np.linalg.norm(o, axis=1); r = n_[:, 2]; return mix(unit(way(p, s, d, g)), unit(o / far[:, None] * np.clip((near - far) / .015, -.7, .7)[:, None] + vec(0 * r, -.10, -1.)), ease(1.64, 1.56, r)[:, None])
        P[wing] = grow(G, Q, L[wing], 48, want, .35, .016, .0015, -.0002); P[wing] = cut(P[wing], below(P[wing], H.top - .238 + .045 * rng.random(q)[i][wing] ** 2 + rng.normal(0, .004, wing.sum())))
    P = even(rng, P, i, H.top - length - .035); P = twice(rng, R, P, i, c, 3600, (.2, .6), (.3, .7), waves(rng, P[c], wave, .10, L[c], .5, .45), side, fan=.8)
    for m, B in ((~wing, H), (wing, H.bare())) if wing.any() else ((slice(None), H),): finish(B, rng, S, P[m], {k: v[m] for k, v in R.items()}, i[m], tone, low=.0012, share=.025, far=.018, tip=.6, spread=spread)
    return seam(scalp(line), lid)


@style
def straight(H, rng, tone, S, n=62000, line="woman", part=.0, length=.38, volume=.75, **o):
    """Long, straight and plain, parted in the middle."""
    return long_waves(H, rng, tone, S, n, line, part, length, volume, *((.0080, 1.3) if tone == "white" else (.0018,)))      # white hair has no tones of its own that would tell one lock from the next, it needs more wave and more shade


def level(H, P, i, most=.0195):
    """On the top of a head no lock may stand more than most above all those round it. A curl that does looks like the ear of a cat, with a hole under it. It is laid down among the others, all other locks stay as they are."""
    q = i.max() + 1; m = np.stack([P[i == k].mean(0) for k in range(q)]); r = np.linalg.norm(m - H.c, axis=-1); u = (m - H.c) / r[..., None]; on = (skull(H, m)[..., 2] >= .35) & (np.arange(m.shape[1]) > 3); T = cKDTree(u.reshape(-1, 3)); own = np.repeat(np.arange(q), m.shape[1]); f = r.ravel(); high = np.zeros(q, bool)
    def above(a, k, but): j = np.array(T.query_ball_point(u[a, k], .16)); j = j[(own[j] != a) & ~but[own[j]]]; return r[a, k] - np.sort(f[j])[-max(1, len(j) // 12)] if len(j) else 0.
    for a in range(q): high[a] = max([above(a, k, high & False) for k in np.flatnonzero(on[a])] or [0]) > most
    for a in np.flatnonzero(high): d = np.array([max(above(a, k, high) - .004, 0) if on[a, k] else 0. for k in range(m.shape[1])]); P[i == a] -= (u[a] * gaussian_filter1d(d, 2.5, mode="nearest")[:, None])[None]
    return P


@style
def long_curls(H, rng, tone, S, n=62000, line="woman", part=.018, length=.30, volume=1., **o):
    """A thick mane of curls."""
    R = parted(H, rng, n, scalp(line, 4), part); side = np.where(R["r"][:, 0] > part, 1., -1.); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 420, side); q = len(c); side = side[c][i]; th = R["th"][c][i]; L = length * rng.uniform(.7, 1.08, q)[i] * rng.uniform(.95, 1.02, len(i)); h = volume * mix(.35, 1, ease(0, .05, np.abs(R["r"][:, 0] - part))) * mix(.022, .032, ease(-.4, .6, u[:, 2])) * mix(1, .6, ease(.3, .9, -u[:, 1])) * rng.uniform(.12, 1, q)[i] ** .6
    front = np.where(rng.random(q)[i] < .5 + .5 * (th < 75), -1., 1.) * ease(150, 105, th); P = grow(H, R, L, 60, falling(H, side, h, front, cheek=.25), .75, .022, .0015, -.0002); v = np.linspace(0, 1, 60); P = gather(P, i, c, np.outer(rng.uniform(.5, .78, q)[i], ease(0, .45, v)), curls(rng, P[c], .0105, .058, L[c], .35, .9)); P = level(H, P, i); j, e = locks(rng, R, P, 2600, side); P = gather(P, j, e, np.outer(rng.uniform(.2, .7, len(e))[j], ease(.1, .8, v))); finish(H, rng, S, P, R, i, tone, low=.0015, share=.03, far=.012); return seam(scalp(line, 4), part)


@style
def jaw(H, rng, tone, S, n=60000, line="woman", part=.030, volume=1., wave=.0035, below_jaw=.0, jagged=.012, **o):
    """Loose and cut at the jaw with a blade, in uneven ends."""
    R = parted(H, rng, n, scalp(line), part); side = np.where(R["r"][:, 0] > part, 1., -1.); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 300, side); q = len(c); side = side[c][i]; h = volume * mix(.35, 1, ease(0, .05, np.abs(R["r"][:, 0] - part))) * mix(.010, .019, ease(-.4, .6, u[:, 2])) * rng.uniform(.15, 1, q)[i] ** .7 * rng.uniform(.75, 1.1, len(i)); th = R["th"][c][i]
    P = grow(H, R, np.full(len(i), .30), 48, falling(H, side, h, ease(60, 130, th) * .5 - .1, back=.18), .5, .016, .0012, -.0002); z = H.place(0, -44)[2] + .028 - below_jaw + .012 * ease(70, 150, th) + rng.normal(0, jagged, q)[i] + rng.normal(0, .003, len(i)); P = cut(P, below(P, z)); L = np.linalg.norm(np.diff(P, axis=1), axis=2).sum(1); finish(H, rng, S, twice(rng, R, P, i, c, 3400, (.45, .8), (.3, .75), waves(rng, P[c], wave, .09, L[c], .4, .5), side), R, i, tone, low=.0012, share=.025, far=.012, tip=.55); return seam(scalp(line), part)


@style
def undercut(H, rng, tone, S, n=46000, line="woman", side=1, volume=1., wave=.006, length=.25, **o):
    """One side shaved, all the rest thrown over to the other."""
    f = scalp(line); edge = lambda th, ph, r: ph - np.interp(th, [0, 26, 34, 46, 60, 90, 150, 180], [0, 8, 20, 34, 40, 42, 56, 56]) - .9 * np.sin(r[..., 1] * 420); keep = lambda th, ph, r: np.where(r[..., 0] * side > 0, ease(-1.5, 1.5, edge(th, ph, r)), 1.); long = lambda th, ph, r: f(th, ph, r) * keep(th, ph, r); a, b = H.roots(rng, n, long), H.roots(rng, 7000, lambda th, ph, r: long(th, ph, r) * (r[..., 0] * side > 0) * ease(9, 0, edge(th, ph, r))); R = {k: np.concatenate([a[k], b[k]]) for k in a}      # the razor went from the corner of the forehead over the temple to the back, and along its way the hair stands thick, for it all lies away from there
    go = np.full(len(R["p"]), -float(side)); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 260); q = len(c); th = np.where(R["s"][c][i] == side, 60, R["th"][c][i]); front = ease(.1, .9, -u[:, 1]) * ease(.3, .8, u[:, 2]); h = volume * (.014 + .012 * front) * rng.uniform(.2, 1, q)[i] ** .7 * rng.uniform(.75, 1.1, len(i)); L = length * rng.uniform(.75, 1.05, q)[i] * rng.uniform(.93, 1.03, len(i))
    P = grow(H, R, L * 1.5, 54, falling(H, go, h, ease(60, 120, th) - .5, back=.30, cheek=.2), .35 + .4 * front, .022, .0015); P = even(rng, P, i, H.place(0, -44)[2] + .16 - length * .85 + .02 * ease(60, 150, th), .016); finish(H, rng, S, twice(rng, R, P, i, c, 2900, (.45, .8), (.3, .75), waves(rng, P[c], wave, .10, L[c], .5, .4), fan=.8), R, i, tone, low=.0012, share=.03, far=.015, tip=.6); shaved(H, rng, S, tone, lambda th, ph, r: 1 - keep(th, ph, r), 16000, .0022, line); return lambda th, ph, r: f(th, ph, r) * mix(.3, 1, keep(th, ph, r))


@style
def tight_bun(H, rng, tone, S, n=54000, line="woman", high=48, size=.034, volume=1., **o):
    """Everything pulled back hard into one knot high at the back."""
    R = H.roots(rng, n, scalp(line)); G = H.place(180, high, 1, .010); _, ax = H.sdf(G[None]); ax = ax[0]; i, c = locks(rng, R, R["p"][:, None], 220); q = len(c); a = rng.random(len(i)) * 6.28; e = unit(np.cross(ax, [1., 0, 0])); f = np.cross(ax, e); d = unit(R["p"] - G); goal = G + unit(d - ax * dot(d, ax)) * size * .72 + (e * np.cos(a)[:, None] + f * np.sin(a)[:, None]) * .006 + ax * .002
    h = volume * .0040 * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i]; P = drawn(H, R, goal, 30, h, pile=.005); finish(H, rng, S, twice(rng, R, P, i, c, 1500, (.08, .3), (.35, .8)), R, i, tone, share=.018, far=.005, fuzz=.0003, tip=.9); m = G + ax * size * .38; ball(m + ax * size * .1, size * .66, tone); coil(rng, S, m, ax, size, tone, H); MARKS["knot"] = (m, ax, size); return scalp(line)


SLEEK = "slick tied braided_crown braid twin_knots two_braids half_up chignon tight_bun topknot ice_braid long_waves long_curls straight swept".split()


def baby(H, rng, S, tone, line="woman", n=1500, length=.017):
    """The finest hairs in front of the hairline, short and going their own ways. Without them combed hair ends like the edge of a cap."""
    f, b = scalp(line), scalp(line); R = H.roots(rng, n, lambda th, ph, r: f(th, ph + 3.6, r) * (1 - b(th, ph - 1.2, r)) * ease(128, 100, th)); k = len(R["p"]); i, c = locks(rng, R, R["p"][:, None], 170); q = len(c)
    w = vec(R["s"] * .35, .75, .55) + rng.normal(0, .35, (q, 3))[i] + rng.normal(0, .22, (k, 3)); w = np.where((R["th"] > 62)[:, None], vec(0 * R["s"], .35, -.9) + rng.normal(0, .3, (q, 3))[i], w); h = rng.uniform(.001, .005, k); bow = rng.normal(0, .5, (q, 3))[i]
    P = grow(H, R, length * rng.uniform(.45, 1.25, q)[i] * rng.uniform(.6, 1.1, k), 12, lambda p, s, d, g: hug(w + bow * (s / length)[:, None] ** 2, d, g, h * ease(0, .008, s)), .3, .006, .0004); finish(H, rng, S, P, R, i, tone, r=.00006, low=.0003, share=0, tip=.2)


@style
def chignon(H, rng, tone, S, n=58000, line="woman", part=.010, size=.038, volume=1., side=.12, high=56, loose=True, **o):
    """Parted, drawn softly up into a knot that stands behind the crown, where it is seen from the front too, a soft strand left free at each temple."""
    lid = lambda r: part + .002 * np.sin(r[..., 1] * 70); R = parted(H, rng, n, scalp(line), lid); sd = np.where(R["r"][:, 0] > lid(R["r"]), 1., -1.); G = H.place(180 - 40 * abs(side), high, np.sign(side) or 1, .012); _, ax = H.sdf(G[None]); ax = unit(ax[0]); u = skull(H, R["p"]); i, c = locks(rng, R, R["p"][:, None], 240, sd); q = len(c); sd = sd[c][i]; d = unit(R["p"] - G); goal = G + unit(d - ax * dot(d, ax)) * size * .7 + rng.normal(0, .003, (len(i), 3))
    h = volume * mix(.4, 1, ease(0, .035, np.abs(R["r"][:, 0] - part))) * (.0065 + .008 * ease(.0, .8, u[:, 2])) * mix(.35, 1, ease(-.74, -.25, u[:, 1])) * rng.uniform(.2, 1, len(i)) ** .6 * rng.uniform(.7, 1.3, q)[i]; P = drawn(H, R, goal, 40, h, swoop(sd), .006, .3); finish(H, rng, S, twice(rng, R, P, i, c, 1800, (.3, .6), (.35, .8), waves(rng, P[c], .0034, .062, np.full(len(c), .2)), sd), R, i, tone, share=.025, far=.010, tip=.9)
    m = G + ax * size * .40; ball(m + ax * size * .1, size * .66, tone); coil(rng, S, m, ax, size, tone, H, turns=1.1, tall=.8)
    if loose: wisps(H, rng, S, tone, 170, .175, (60, 3), .0065, True)
    MARKS["knot"] = (m, ax, size); return seam(scalp(line), lid)


def wisps(H, rng, S, tone, n=30, length=.17, at=(67, 2), wave=.004, one=False):
    """A few loose strands that fall before the ears, or one on each side."""
    for s in (1., -1.):
        for m in range(1 if one else rng.integers(1, 3)):
            a, b = at[0] - 5 * m + rng.uniform(-2, 2), at[1] + 8 * m; R = H.roots(rng, n, lambda th, ph, r: ((np.abs(th - a) < 3.5) & (np.abs(ph - b) < 3) & (r[..., 0] * s > 0)) * 1.); k = len(R["p"]); i = np.zeros(k, int); c = np.array([k // 2]); L = length * rng.uniform(.65, 1.1) * rng.uniform(.55, 1, k); P = grow(H, R, L, 40, falling(H, np.full(k, s), np.full(k, .007), np.full(k, -.5), back=.05, cheek=.05, open_face=40, tucked=0.), .35, .012, .0015)
            P = gather(P, i, c, np.outer(rng.uniform(.0, .75, k), ease(0, .4, np.linspace(0, 1, 40))), waves(rng, P[c], wave, .075, np.full(1, length), .6, .5)); finish(H, rng, S, P, R, i, tone, share=.06, far=.008)


def ring_path(H, front=47, side=36, back=12, up=.006, n=300, tilt=0):
    """A closed way round the crown of the head."""
    a = np.linspace(0, 2 * np.pi, n, endpoint=False); th = np.degrees(np.abs((a + np.pi) % (2 * np.pi) - np.pi)); ph = np.interp(th, [0, 45, 90, 140, 180], [front, mix(front, side, .55), side, mix(side, back, .75), back]); ph = gaussian_filter1d(ph, n * .03, mode="wrap"); s = np.where(a <= np.pi, 1., -1.); return H.place(th, ph, s, up)


@style
def braided_crown(H, rng, tone, S, n=56000, line="woman", wide=.0145, volume=1., front=47, side=34, back=8, **o):
    """A thick braid laid round the head like a crown, the hair swept up into it from all sides."""
    R = H.roots(rng, n, scalp(line)); c = ring_path(H, front, side, back, wide * .72); t = cKDTree(c); i, e = locks(rng, R, R["p"][:, None], 320); q = len(e); _, k = t.query(R["p"]); a = np.arctan2(*(R["p"] - H.c)[:, :2].T); shift = np.where(np.linalg.norm((R["p"] - H.c)[:, :2], axis=1) < 0, 0, 7) * R["s"]; goal = c[(k + shift.astype(int)) % len(c)] + rng.normal(0, .0022, (len(i), 3)) - H.sdf(R["p"])[1] * wide * .35
    h = volume * (.004 + .003 * ease(.2, .8, skull(H, R["p"])[:, 2])) * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i]; P = drawn(H, R, goal, 26, h, pile=.004, lift=.3); finish(H, rng, S, twice(rng, R, P, i, e, 1900, (.2, .5), (.35, .8)), R, i, tone, share=.02, far=.006, fuzz=.0004, tip=.9); cc = np.r_[c, c[:12]]; plait(rng, S, spline(cc[::6], 420), wide, tone, H, n=13000); MARKS["ring"] = (c, H.sdf(c)[1], wide); wisps(H, rng, S, tone, 26, .14); return scalp(line)


@style
def braid(H, rng, tone, S, n=56000, line="woman", side=1, wide=.0195, length=.40, part=None, volume=1., **o):
    """One long braid over the shoulder."""
    part = -.018 * side if part is None else part; R = parted(H, rng, n, scalp(line), part); sd = np.where(R["r"][:, 0] > part, 1., -1.); G = H.place(150, -24, side, .014); i, c = locks(rng, R, R["p"][:, None], 240, sd); q = len(c); sd = sd[c][i]; u = skull(H, R["p"]); goal = G + rng.normal(0, .0055, (len(i), 3)); h = volume * mix(.4, 1, ease(0, .035, np.abs(R["r"][:, 0] - part))) * (.006 + .008 * ease(0, .8, u[:, 2])) * rng.uniform(.2, 1, len(i)) ** .6 * rng.uniform(.75, 1.25, q)[i]
    P = drawn(H, R, goal, 34, h, swoop(sd, .7), .006, .35); finish(H, rng, S, twice(rng, R, P, i, c, 1800, (.25, .55), (.35, .8), waves(rng, P[c], .002, .07, np.full(len(c), .2)), sd), R, i, tone, share=.025, far=.010, tip=.9); braid_over(H, rng, S, tone, G, side, wide, length); wisps(H, rng, S, tone, 28, .16); return seam(scalp(line), part)


@style
def half_up(H, rng, tone, S, n=62000, line="woman", part=.006, length=.35, wave=.005, high=22, volume=1., **o):
    """The upper hair drawn back into a small knot, the lower hair long and loose, with a thin braid from each temple."""
    f = scalp(line); lid = lambda th: np.interp(th, [0, 50, 75, 100, 140, 180], [-90, 2, 22, 26, 22, 16]); up = lambda th, ph: ease(-3, 3, ph - lid(th)); G = H.place(180, high, 1, .012); ax = unit(H.sdf(G[None])[1][0])
    R = parted(H, rng, int(n * .55), lambda th, ph, r: f(th, ph, r) * (up(th, ph) > .5), part, 7000); sd = np.where(R["r"][:, 0] > part, 1., -1.); i, c = locks(rng, R, R["p"][:, None], 200, sd); q = len(c); sd = sd[c][i]; d = unit(R["p"] - G); goal = G + unit(d - ax * dot(d, ax)) * .012 + rng.normal(0, .002, (len(i), 3)); h = volume * mix(.4, 1, ease(0, .035, np.abs(R["r"][:, 0] - part))) * (.006 + .007 * ease(0, .8, skull(H, R["p"])[:, 2])) * rng.uniform(.2, 1, len(i)) ** .6 * rng.uniform(.75, 1.25, q)[i]
    P = drawn(H, R, goal, 32, h, swoop(sd, .35), .005, .35); finish(H, rng, S, twice(rng, R, P, i, c, 1500, (.2, .5), (.35, .8), waves(rng, P[c], .002, .07, np.full(q, .2)), sd), R, i, tone, share=.02, far=.008, tip=.9)
    R = H.roots(rng, int(n * .6), lambda th, ph, r: f(th, ph, r) * (up(th, ph) <= .5)); side = R["s"]; i, c = locks(rng, R, R["p"][:, None], 190, side); q = len(c); side = side[c][i]; th = R["th"][c][i]; L = length * 1.1 * rng.uniform(.88, 1., q)[i] * rng.uniform(.93, 1.03, len(i)); h = volume * .016 * rng.uniform(.15, 1, q)[i] ** .7 * rng.uniform(.75, 1.1, len(i)); front = np.where(th > 116 + 6 * rng.normal(0, 1, q)[i], .6, -1.)      # little hair is left below the knot: all from the sides falls before the shoulder, or single locks bend round the neck
    P = even(rng, grow(H, R, L, 46, falling(H, side, h, front, back=.45), .35, .014, .0015), i, H.top - length - .035); finish(H, rng, S, twice(rng, R, P, i, c, 2200, (.2, .6), (.3, .7), waves(rng, P[c], wave, .10, L[c], .5, .45), side, fan=.8), R, i, tone, low=.0012, share=.025, far=.015, tip=.6)
    m = G + ax * .009; ball(m, .013, tone); coil(rng, S, m, ax, .020, tone, H, 5000, 1.1); MARKS["knot"] = (m, ax, .020); a = np.linspace(0, 1, 60); v = []
    for s in (1., -1.): c = shell(H, S, H.place(mix(56, 172, a), mix(14, high, a) + 9 * np.sin(np.pi * a), s, .001), 97, .0040); plait(rng, S, spline(c[::4], 130), .0078, tone, H, n=2800, fuzz=.0003); v.append(c)
    return seam(f, part)


@style
def twin_knots(H, rng, tone, S, n=56000, line="woman", at=(108, 47), size=.027, volume=1., **o):
    """Two knots high on both sides, like small horns."""
    R = H.roots(rng, n, scalp(line)); s = R["s"]; i, c = locks(rng, R, R["p"][:, None], 240, s); q = len(c); s = s[c][i]; G = {k: H.place(*at, k, .010) for k in (1., -1.)}; g = np.where(s[:, None] > 0, G[1.], G[-1.]); ax = H.sdf(g)[1]; d = unit(R["p"] - g); goal = g + unit(d - ax * dot(d, ax)) * size * .7 + rng.normal(0, .003, (len(i), 3))
    h = volume * .0042 * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i]; P = drawn(H, R, goal, 30, h, pile=.005); finish(H, rng, S, twice(rng, R, P, i, c, 1600, (.08, .3), (.35, .8), None, s), R, i, tone, share=.018, far=.005, fuzz=.0003, tip=.9)
    for k in (1., -1.): a = unit(H.sdf(G[k][None])[1][0] + [0, 0, .5]); m = G[k] + a * size * .4; ball(m, size * .74, tone); coil(rng, S, m, a, size, tone, H, 7000, swirl=k)
    return scalp(line)


@style
def topknot(H, rng, tone, S, n=30000, line="man", high=62, size=.024, volume=1., **o):
    """Shaved sides, the hair of the top bound into a knot."""
    f = scalp(line); keep = lambda th, ph, r: ease(.054, .046, np.abs(r[..., 0])) * ease(14, 22, ph); R = H.roots(rng, n, lambda th, ph, r: f(th, ph, r) * keep(th, ph, r)); G = H.place(180, high, 1, .010); ax = unit(H.sdf(G[None])[1][0] + [0, .25, 0]); i, c = locks(rng, R, R["p"][:, None], 120); q = len(c); d = unit(R["p"] - G); goal = G + unit(d - ax * dot(d, ax)) * size * .65 + rng.normal(0, .002, (len(i), 3))
    P = drawn(H, R, goal, 28, volume * .006 * rng.uniform(.2, 1, len(i)) ** .7 * rng.uniform(.7, 1.3, q)[i], pile=.006); finish(H, rng, S, twice(rng, R, P, i, c, 900, (.2, .5), (.35, .8)), R, i, tone, share=.03, far=.007, tip=.9); m = G + ax * size * .5; ball(m, size * .72, tone); coil(rng, S, m, ax, size, tone, H, 7000, 1.1, .85); MARKS["knot"] = (m, ax, size)
    shaved(H, rng, S, tone, lambda th, ph, r: 1 - keep(th, ph, r)); return lambda th, ph, r: f(th, ph, r) * mix(.25, 1, keep(th, ph, r))


@style
def two_braids(H, rng, tone, S, n=56000, line="woman", part=0., wide=.0155, length=.40, volume=1., **o):
    """Parted down to the neck, a braid over each shoulder."""
    R = parted(H, rng, n, scalp(line), part); keep = np.abs(R["r"][:, 0] - part) > .0006; R = {k: v[keep] for k, v in R.items()}; sd = np.where(R["r"][:, 0] > part, 1., -1.); i, c = locks(rng, R, R["p"][:, None], 240, sd); q = len(c); sd = sd[c][i]; G = {k: H.place(126, -24, k, .012) for k in (1., -1.)}; goal = np.where(sd[:, None] > 0, G[1.], G[-1.]) + rng.normal(0, .0045, (len(i), 3))
    h = volume * (.005 + .005 * ease(0, .8, skull(H, R["p"])[:, 2])) * rng.uniform(.2, 1, len(i)) ** .6 * rng.uniform(.75, 1.25, q)[i]; P = drawn(H, R, goal, 34, h, swoop(sd, .7), .006, .3); finish(H, rng, S, twice(rng, R, P, i, c, 1800, (.2, .5), (.35, .8), waves(rng, P[c], .0015, .07, np.full(q, .2)), sd), R, i, tone, share=.02, far=.008, tip=.9)
    for k in (1., -1.): braid_over(H, rng, S, tone, G[k], k, wide, length * rng.uniform(.94, 1.04), 7500)
    wisps(H, rng, S, tone, 28, .15); return seam(scalp(line), part)


@style
def spikes(H, rng, tone, S, n=46000, line="man", length=.043, volume=1., **o):
    """Bronze hair set up in points, for the vain."""
    R = H.roots(rng, n, scalp(line)); u = skull(H, R["p"]); top = ease(.35, .8, u[:, 2]); i, c = locks(rng, R, R["p"][:, None], 230); q = len(c); L = mix(.016, length, top) * rng.uniform(.75, 1.15, q)[i] * rng.uniform(.85, 1.03, len(i)); up = rng.normal(0, .22, (q, 3))[i]
    P = grow(H, R, L, 18, lambda p, s, d, g: mix(hug(vec(0, 1, -.6), d, g, .005), unit(g + vec(0, .35, .55) + up), top[:, None]), mix(.3, .9, top), mix(.01, .04, top)); v = np.linspace(0, 1, 18); P = gather(P, i, c, np.outer(np.where(top > .4, rng.uniform(.75, .95, q)[i], .4), ease(.1, 1, v))); finish(H, rng, S, P, R, i, tone, share=.02, far=.006); return scalp(line)


# ------------------------------------------------------------------------------------------------ beards

# Where the red of the lips ends on the neutral head, above and below: x and z in mm, the same numbers as in skin.lips, which paints it.
RED = [([0, 3.5, 6, 12, 19, 24, 27, 29], [667.6, 669.6, 669.3, 667.5, 664.8, 663.2, 662.2, 661.0]), ([0, 6, 12, 18, 23, 27, 29], [649.6, 650.2, 652, 654.8, 657.5, 659.2, 661.0])]


class Rim:
    """The closed line round the lips as one sees it from the front: up and lo are (n, 2) points (x, z) in meters from the right corner to the left."""
    def __init__(s, up, lo): s.up, s.lo, s.tree = up, lo, cKDTree(np.concatenate([up, lo]))
    def off(s, x, z):
        """How far a place is from the red of the lips, less than 0 on them, and the way out."""
        q = np.stack([x, z], -1).reshape(-1, 2); d, i = s.tree.query(q, workers=2); on = np.where((q[:, 0] > s.up[0, 0]) & (q[:, 0] < s.up[-1, 0]) & (q[:, 1] < np.interp(q[:, 0], *s.up.T)) & (q[:, 1] > np.interp(q[:, 0], *s.lo.T)), -1., 1.); return (d * on).reshape(np.shape(x)), (unit(q - s.tree.data[i]) * on[:, None]).reshape(*np.shape(x), 2)
    @staticmethod
    def drawn(k, a=np.linspace(-29, 29, 117)): return np.c_[a, np.interp(np.abs(a), *RED[k])]


def off_lips(r):
    """The same for places on the neutral head."""
    global NEUTRAL
    if NEUTRAL is None: NEUTRAL = Rim(*[Rim.drawn(k) / 1000 - [0, base.raw()[0][:base.BODY, 2].min()] for k in (0, 1)])
    return NEUTRAL.off(r[..., 0], r[..., 2])
NEUTRAL = None


class Mouth:
    """The lips of the actual face. H.neutral() is one straight map for the whole head and misses the mouth by five to seven millimeters, for mouths sit higher or lower and are wide or narrow: hair that was led by it hung over the lips."""
    def __init__(M, H):
        P, R = H.P, H.R * 1000 + [0, 0, base.raw()[0][:base.BODY, 2].min() * 1000]; k = np.flatnonzero((np.abs(R[:, 0]) < 48) & (np.abs(R[:, 2] - 660) < 30) & (R[:, 1] < -115)); y = R[k, 1]; k = k[[y[i] < y[n].min() + 3.2 for i, n in enumerate(cKDTree(R[k][:, ::2]).query_ball_point(R[k][:, ::2], 2.5))]]      # not the bags of skin behind the lips
        def spots(q): d, i = cKDTree(R[k][:, ::2]).query(q, 6); w = np.exp(-(d / 2.4) ** 2) + 1e-6; return np.stack([np.linalg.lstsq(np.c_[np.ones(6), R[k][j][:, ::2] - c] * v[:, None], P[k][j] * v[:, None], rcond=None)[0][0] for c, j, v in zip(q, i, w)])      # by a plane through the six nearest points: their mean would shift the line
        up, lo = spots(Rim.drawn(0)), spots(Rim.drawn(1)); M.rim = Rim(up[:, ::2], lo[:, ::2]); M.x = up[58, 0]; M.z = up[[0, -1], 2].mean(); M.y = up[[0, -1], 1].max() + .012
    def off(M, p): e, n = M.rim.off(p[..., 0], p[..., 2]); return np.where(p[..., 1] < M.y, e, 1.), n                      # what is far behind the lips is not near them


def mouth(H):
    if "mouth" not in H.__dict__: H.mouth = Mouth(H)
    return H.mouth


def beard_line(cheek=0., moustache=True, chin_only=False, soft=1., old=False):
    """Where a beard grows, drawn on the neutral head in meters. cheek lifts or lowers the line on the cheeks; chin_only leaves the cheeks bare. old: only for stubble, with wider bare skin round the mouth."""
    def density(th, ph, r):
        x, y, z = np.abs(r[..., 0]), r[..., 1], r[..., 2]; wob = .0012 * np.sin(x * 900 + y * 700) + .0008 * np.sin(y * 1900 - x * 500)
        top = np.interp(-y, [.066, .076, .086, .100, .118, .134, .150], [1.548, 1.540, 1.512, 1.4935, 1.4835, 1.4790, 1.4600]) + cheek + wob; low = np.interp(-y, [.045, .062, .085, .105, .14], [1.480, 1.468, 1.441, 1.428, 1.408]) + wob
        k = ease(0, .006 * soft, top - z) * ease(0, .006 * soft, z - low) * ease(.063, .068, -y + .10 * np.clip(1.495 - z, 0, .12))
        if old: k = np.where((z > 1.4710) & (x < .036) & (y < -.115), 0, k * (1 - ease(1.18, .92, np.sqrt((x / .0300) ** 2 + ((z - 1.4770) / .0112) ** 2)) * (y < -.115)))
        else: e, n = off_lips(r); near = mix(.0030, .0004, ease(.15, .70, np.abs(n[..., 0]))); k = np.where(y < -.115, k * ease(near, near + .0020, e) * ((n[..., 1] < .35) | (x > .036)), k)      # close beside the corners, a little farther under the lower lip
        if chin_only: k = k * ease(.034, .027, x) * ease(-.108, -.118, y)
        if moustache and not old: up = np.interp(x, [0, .005, .018, .030, .037], [1.4955, 1.4970, 1.4972, 1.4925, 1.4845]); k = np.maximum(k, ease(-.0005, .003, up - z) * ease(.0009, .0020, e) * ease(.039, .035, x) * (y < -.110) * (n[..., 1] > -.2))      # not down to the lip itself, the skin takes the tone of the hair two millimeters round every root
        elif moustache: up = np.interp(x, [0, .005, .018, .030, .037], [1.4972, 1.5000, 1.4990, 1.4935, 1.4850]); lo = np.interp(x, [0, .018, .028, .036], [1.4868, 1.4862, 1.4815, 1.4685]); k = np.maximum(k, ease(-.0005, .003 * soft, up - z) * ease(-.0008, .0015, z - lo) * ease(.039, .035, x) * (y < -.110) * mix(.75, 1, ease(.0, .004, x)))
        return np.where(z < 1.56, k, 0)
    return density


def off_the_lip(H, height, own, sweep=.8, tail=.1):
    """The way of a moustache: from under the nose down and to its side, along the border of the upper lip, round the corner of the mouth and down beside it. own: how far over the border each hair keeps (n). tail: how much the ends go outwards beyond the corners. In the middle it falls straight, or the skin under the nose shows as a gap."""
    M = mouth(H)
    def want(p, s, d, g):
        e, n = M.off(p); x = p[:, 0] - M.x; sd = np.where(x < 0, -1., 1.); a = np.abs(x); out = n[:, 0] * sd; one = np.ones_like(a); side = ease(.001, .012, a); mine = own * side; w = mix(np.stack([np.tanh(a / .010) * sweep, -.62 * one], 1), np.stack([n[:, 1], -out], 1), (ease(mine + .0040, mine, e) * side)[:, None])
        w = mix(w, np.stack([tail * one, -one], 1), np.maximum(ease(.45, .90, out), ease(.001, -.002, p[:, 2] - M.z))[:, None]) * np.stack([sd, one], 1); w = w - n * (np.clip((w * n).sum(1), None, 0) * ease(mine + .0008, mine - .0004, e) * side)[:, None]
        return hug(vec(w[:, 0], .3 * ease(.012, .035, a), w[:, 1]), d, g, height * ease(0, .006, s + .001) * mix(.25, 1, ease(-.001, .007, e)))
    return want


def spare(H, rng, S):
    """No hair of a beard crosses the lips: it ends at their border (a little over it above the mouth), and what only grazes them is moved aside."""
    M = mouth(H)
    for k, P in enumerate(S.P):
        n, K = P.shape[:2]; own = rng.uniform(-.0006, .0006, (n, 1)); far = lambda P: (lambda e, w: (e - np.where(w[..., 1] > .6, -.0006, .0010) - own, w))(*M.off(P)); e = far(P)[0]; j = np.where(e.min(1) < -.0012, (e < 0).argmax(1), K); r = np.arange(n); b = np.minimum(j, K - 1); a = np.maximum(b - 1, 0)
        keep = np.where(j < K, (a + np.clip(e[r, a] / np.maximum(e[r, a] - e[r, b], 1e-7), 0, 1)) / (K - 1), 1.); P = cut(P, keep); gone = (j == 0) | (keep * np.linalg.norm(np.diff(P, axis=1), axis=2).sum(1) < .0008) & (j < K)
        for _ in range(2): e, w = far(P); q = np.clip(-e, 0, .003); P = P + np.stack([w[..., 0] * q, 0 * q, w[..., 1] * q], -1)
        S.P[k], S.r[k], S.c[k] = P[~gone], S.r[k][~gone], S.c[k][~gone]


def bearded(H, reach, narrow=.0, drop=1., M=None):
    """The way of a beard: along the cheek to the chin, off the lip to both sides, and in the air straight down over the chest, drawing together. M: the mouth, which it goes round."""
    def want(p, s, d, g):
        r = H.neutral(p); x, y, z = r[:, 0], r[:, 1], r[:, 2]; a = np.abs(x); sd = np.sign(x + 1e-6); lip = ease(1.4795, 1.4855, z) * ease(-.112, -.122, y) * ease(.045, .034, a) * (z < 1.507); w = vec(-sd * .10 * ease(.03, .06, a), -.35, -1.); w = mix(w, vec(sd * 1., -.05 + .4 * ease(.012, .035, a), -.42 - 1.3 * ease(.018, .036, a)), lip[:, None]) if M is None else w
        if M is not None: e, n = M.off(p); t = np.clip((w[:, ::2] * n).sum(1), None, 0) * ease(.0045, .0015, e); w = w - vec(n[:, 0] * t, 0, n[:, 1] * t)
        air = ease(.004, .016, d) * ease(.006, .022, s); return mix(hug(w, d, g, reach * ease(0, .02, s)), vec(-x * narrow * 14, -.10 * ease(.03, 0, s) - .3 * ease(-.10, -.07, y), -drop), air[:, None])
    return want


def whiskers(H, rng, n, density):
    """The roots of a beard. The mouth is a hollow with a skin of its own, and more than a third of the hairs would stand in there and come out through the lips and the throat. Under a collar nothing grows either: the space between chin and collar counts as covered, and hair from there was pulled out over the edge in long stiff strokes."""
    R = H.roots(rng, int(n * 1.8), density); r = R["r"]; k = ((r[:, 0] / .056) ** 2 + ((r[:, 1] + .066) / .09) ** 2 > .78) | (r[:, 2] < 1.468) & (R["n"][:, 2] < -.3); k &= H.sdf(R["p"] + R["n"] * .003)[0] > -.003; return {q: x[k][:n] for q, x in R.items()}


def throat(R): r = R["r"]; return ease(1.474, 1.460, r[:, 2]) * np.maximum(ease(-.106, -.088, r[:, 1]), ease(-.2, -.6, R["n"][:, 2]) * ease(-.140, -.122, r[:, 1]))      # 1 on the neck and under the jaw. There the scissors were: hair that hangs down from there stands like a brush under the beard


def on_lip(r): return (r[..., 2] > 1.4710) & (np.abs(r[..., 0]) < .039) & (r[..., 1] < -.11) & (off_lips(r)[1][..., 1] > -.2)
def split(R): m = on_lip(R["r"]); return {k: v[~m] for k, v in R.items()}                        # without the moustache: lip() makes that of every beard
def clear(f, k): return lambda th, ph, r: f(th, ph, r) * k * np.where(r[..., 1] < -.11, ease(.0010, .0045, off_lips(r)[0]), 1)      # the shade on the skin: its mesh is coarse, and close to the mouth it lay on the lips as a dark smear


BEARDS = {}
def beard(f): BEARDS[f.__name__] = f; return f


def chin(H): return H.V[base.MARKS["chin"]], H.V[base.MARKS["chin_front"]]


def under_lip(th, ph, r): x, z = np.abs(r[..., 0]), r[..., 2]; return ease(1.4668, 1.4652, z) * ease(1.444, 1.450, z) * ease(.026, .017, x) * (r[..., 1] < -.11)
def patch(H, rng, tone, S, n=5200):
    """The short hair right under the lower lip, dense where the long hair of the chin leaves a gap."""
    R = whiskers(H, rng, n, under_lip); grown(H, rng, tone, S, under_lip, R, .0075 * mix(1, .6, np.clip(np.abs(R["r"][:, 0]) / .02, 0, 1)), .0030, 0, n=70, small=700, K=10, wave=.0006, length=.02, first=(.2, .5), second=(.2, .5))
    lip(H, rng, tone, S, .0085, n, .0022)      # and the lip
def tame(H, S, most, chin=.25):
    """Beside the jaw and on the neck a beard lies close: a hair ends where it leaves the skin by more than this (chin: how much more in the middle), and what grows inside a collar goes. Otherwise the collar pushes it out, and wisps stand beside the neck."""
    T = cKDTree(H.P[H.R[:, 2] > 1.36])
    for i, P in enumerate(S.P):
        n, K = P.shape[:2]; q = P.reshape(-1, 3); x = np.abs(H.neutral(q)[:, 0]).reshape(n, K); d = T.query(q, distance_upper_bound=.09)[0].reshape(n, K); far = d > most + np.interp(x, [.030, .052], [chin, 0]); far[:, :2] = False; m = far.any(1); inside = (H.sdf(P[:, min(2, K - 1)])[0] < -.0005) | (m & (far.argmax(1) < 4) & (x[:, 0] > .05))
        if m.any(): P = cut(P, np.where(m, np.maximum(far.argmax(1) - 1, 2) / (K - 1), 1.))
        S.P[i], S.r[i], S.c[i] = P[~inside], S.r[i][~inside], S.c[i][~inside]
def alone(H, S, box=.005, few=16):
    """Below the ears a hair ends where it would stand alone in the air: strays beside the neck look like dirt."""
    if not S.P: return
    keys = [np.floor(P / box).astype(np.int64) @ np.array([1 << 40, 1 << 20, 1]) + (1 << 50) for P in S.P]; pairs = [np.unique(np.stack([k.ravel(), np.repeat(np.arange(len(k)), k.shape[1]) + 10 ** 7 * i], 1), axis=0)[:, 0] for i, k in enumerate(keys)]; u, c = np.unique(np.concatenate(pairs), return_counts=True)
    for i, (P, k) in enumerate(zip(S.P, keys)):
        lone = (c[np.searchsorted(u, k)] < few) & (H.neutral(P.reshape(-1, 3)).reshape(P.shape)[..., 2] < 1.50) ; lone[:, :3] = False; m = lone.any(1)
        if m.any(): keep = np.where(m, np.maximum(lone.argmax(1) - 1, 2) / (P.shape[1] - 1), 1.); P = cut(P, keep); stub = m & (H.neutral(P[:, -1])[:, 2] > 1.462) & (keep > .25); S.P[i], S.r[i], S.c[i] = P[~stub], S.r[i][~stub], S.c[i][~stub]      # one that would end right under the ear goes: such stubs stand there like a frayed brush


@beard
def stubble(H, rng, tone, S, n=46000, length=.0042, **o):
    """Three days without a razor: real hairs, a little in tufts and not equally thick everywhere. No shade over the skin, it made a smooth smear of them (the skin itself takes the tone of the roots in make.shade)."""
    g = beard_line(.004, soft=1.6, old=True); f = lambda th, ph, r: g(th, ph, r) * (.72 + .28 * np.sin(r[..., 0] * 830 + 2 * np.sin(r[..., 2] * 610)) * np.sin(r[..., 2] * 940 + r[..., 1] * 520)); R = whiskers(H, rng, n, f); i, c = locks(rng, R, R["p"][:, None], 2600); L = length * rng.uniform(.6, 1.15, len(c))[i] * rng.uniform(.5, 1.2, len(i)); P = grow(H, R, L, 6, bearded(H, length * .5), .45, .006, .0003)
    P = gather(P, i, c, np.outer(rng.uniform(.1, .6, len(c))[i], np.linspace(0, 1, 6))); S.add(P, width(len(P), 6, .00008, .5, rng), tint(rng, tone, P, i, root=.8))


def grown(H, rng, tone, S, f, R, L, reach, narrow, n=360, small=2400, K=26, wave=.002, length=.05, lift=.45, bend=.010, first=(.35, .7), second=(.3, .75), curl=0, low=.0006, **k):
    i, c = locks(rng, R, R["p"][:, None], n); q = len(c); L = L * rng.uniform(.75, 1.1, q)[i] * rng.uniform(.8, 1.05, len(i)); reach = reach * rng.uniform(.3, 1, len(i)) ** .6; P = grow(H, R, L, K, bearded(H, reach, narrow, M=mouth(H)), lift, bend, .0004); m = curls(rng, P[c], curl, length, L[c], .3, .8) if curl else waves(rng, P[c], wave, length, L[c]); return finish(H, rng, S, twice(rng, R, P, i, c, small, first, second, m), R, i, tone, low=low, r=.00012, share=.04, far=.004, fuzz=.0005, **k)


@beard
def short_full(H, rng, tone, S, n=26000, length=.012, **o):
    """A short full beard with clean edges."""
    f = beard_line(); R = whiskers(H, rng, n, f); clad = getattr(H, "clad", H); k = (throat(R) < .35) | (clad.sdf(R["p"] + R["n"] * .003)[0] > -.003); R = split({q: x[k] for q, x in R.items()}); L = length * mix(.5, 1.5, ease(1.52, 1.43, R["r"][:, 2])) * (1 - .7 * throat(R)); grown(H, rng, tone, S, f, R, L, length * .45, .1, n=700, K=14, wave=.0008, length=.02); lip(H, rng, tone, S, length * 1.1, 9000, .0030); return clear(f, .7)


def lip(H, rng, tone, S, length, n=12000, height=.0040, tail=.1, ends=.9):
    """The moustache of every beard: combed off the lip to both sides and round the corners of the mouth, however these lie in this face. ends: how long the hairs beside the corners are, against those under the nose."""
    f = beard_line(); g = lambda th, ph, r: f(th, ph, r) * on_lip(r); R = whiskers(H, rng, n, g); i, c = locks(rng, R, R["p"][:, None], 80); q = len(c); m = len(i); L = length * mix(1.1, ends, ease(.008, .034, np.abs(R["r"][:, 0]))) * rng.uniform(.75, 1.1, q)[i] * rng.uniform(.8, 1.05, m); P = grow(H, R, L, 20, off_the_lip(H, height * rng.uniform(.3, 1, m) ** .6, .0040 * rng.random(m), tail=tail), .40, .006, .0004)
    finish(H, rng, S, twice(rng, R, P, i, c, 600, (.45, .75), (.4, .8), waves(rng, P[c], .0009, .030, L[c])), R, i, tone, low=.0006, r=.00012, share=.03, far=.003, fuzz=.0004); return g


@beard
def full(H, rng, tone, S, n=30000, length=.045, **o):
    """A full beard a hand wide."""
    f = beard_line(.002); R = split(whiskers(H, rng, n, f)); L = length * mix(.35, 1.15, ease(1.51, 1.43, R["r"][:, 2])) * (1 - .7 * throat(R)); grown(H, rng, tone, S, f, R, L, .010, .5, curl=.0022, length=.022); lip(H, rng, tone, S, .025); return clear(f, .8)


@beard
def pointed(H, rng, tone, S, n=15000, length=.030, **o):
    """Chin and lip only, trimmed to a point."""
    f = beard_line(chin_only=True); R = split(whiskers(H, rng, n, f)); L = length * mix(1, .45, np.clip(np.abs(R["r"][:, 0]) / .028, 0, 1)); grown(H, rng, tone, S, f, R, L, .005, 1.6, n=170, small=1100, K=18, wave=.0008, length=.03, first=(.4, .7)); lip(H, rng, tone, S, .017, 9000, .0034); return clear(f, .75)


@beard
def moustache(H, rng, tone, S, n=12000, length=.028, **o):
    """A moustache with brushed out ends, and a day of stubble."""
    g = lip(H, rng, tone, S, length, n, .0040, 1.7, .5); lip(H, rng, tone, S, .010, 5000, .0024); stubble(H, rng, tone, S, 24000, .0022); return clear(g, .8)


@beard
def long_beard(H, rng, tone, S, n=36000, length=.17, **o):
    """The long beard of an old man, in soft waves over the chest."""
    f = beard_line(.004); R = split(whiskers(H, rng, n, f)); L = length * mix(.30, 1.1, ease(1.52, 1.43, R["r"][:, 2])) * mix(1, .75, ease(.0, .06, np.abs(R["r"][:, 0]))); grown(H, rng, tone, S, f, R, L, .016, .28, n=240, small=2400, K=40, wave=.0045, length=.075, bend=.014, first=(.35, .7), low=.001); lip(H, rng, tone, S, .034, height=.0050); return clear(f, .85)


def plaited(H, rng, tone, S, goals, wide, length, n=40000, rings=3, mass=.05, kind="gold"):
    """A beard drawn together under the chin into one or two braids."""
    f = beard_line(.003); A = split(whiskers(H, rng, n, f)); goals = np.array(goals); t = np.argmin(np.linalg.norm(A["p"][:, None, :1] - goals[None, :, :1], axis=2), 1) if len(goals) > 1 else np.zeros(len(A["p"]), int)
    # From the skin to the ring: down the cheek first, then in one bow to the goal.
    k = len(t); i, c = locks(rng, A, A["p"][:, None], 200, t * 2.); K = 30; u = np.linspace(0, 1, K)[None, :, None]; p0 = A["p"] - A["n"] * .0005; w = unit(bearded(H, np.full(k, .004))(p0, np.zeros(k), np.zeros(k), A["n"])); far = np.linalg.norm(goals[t] - p0, axis=1)[:, None]; rim = .12 + .88 * beard_line(.003, soft=3.5)(A["th"], A["ph"], A["r"])[:, None]; bulge = rng.uniform(.25, 1, len(c))[i][:, None] * rim; x, y = disk(rng, k, 1); e = goals[t] + np.c_[x, y, 0 * x] * wide * .5
    p1 = p0 + (w * .30 + A["n"] * .13 * bulge) * far; p2 = e + (np.array([0, -.10, 1.]) * .33 + vec(np.sign(p0[:, 0] - goals[t][:, 0]) * .15, 0, 0) * bulge) * far; P = ((1 - u) ** 3) * p0[:, None] + 3 * u * (1 - u) ** 2 * p1[:, None] + 3 * u ** 2 * (1 - u) * p2[:, None] + u ** 3 * e[:, None]
    for _ in range(3): d, g = H.sdf(P); w = ease(1.452, 1.466, H.neutral(P)[..., 2]) * ease(0, .1, u[..., 0]); P = P - g * (np.clip(d - .0015 - .005 * bulge, 0, None) * w)[..., None]; P = np.concatenate([P[:, :1], gaussian_filter1d(P, 1.2, axis=1, mode="nearest")[:, 1:-1], P[:, -1:]], 1)      # above the jaw it lies on the cheek, the bow alone cut the corner through the air
    P = twice(rng, A, P, i, c, 2200, (.1, .35), (.2, .55), waves(rng, P[c], .0016, .05, np.full(len(c), .08)), t * 2.); finish(H, rng, S, P, A, i, tone, low=.0008 + .006 * rim * rng.uniform(.2, 1, k)[:, None] * np.sin(np.pi * u[..., 0]), r=.00012, share=.03, far=.005, tip=.9); lip(H, rng, tone, S, .034, height=.0050)
    # Shorter hair that did not make it into the braid fills the cheeks and the chin.
    if mass: Q = split(whiskers(H, rng, 24000, f)); grown(H, rng, tone, S, f, Q, mass * mix(.35, 1.1, ease(1.51, 1.43, Q["r"][:, 2])) * (1 - .7 * throat(Q)), .009, .8, n=200, small=1200, curl=.0018, length=.024)
    MARKS["beard"] = []
    for g in goals:
        end = g + [np.sign(g[0]) * .008, -.004, -length]; q = spline([g + [0, .002, .010], g, mix(g, end, .5) + [0, -.004, 0], end], 90); d, o = H.sdf(q); q = q + o * np.clip(wide * .9 - d, 0, None)[:, None]; v = np.linspace(0, 1, 90); plait(rng, S, q, wide * mix(1, .7, v), tone, None, np.broadcast_to([0, -1., .1], q.shape), 5200, r=.00012); d = unit(q[-1] - q[-4]); tuft(rng, S, spline([q[-1] - d * .003, q[-1] + d * .016, q[-1] + d * .036], 12), wide * .72, tone, 1400)
        for h in np.linspace(.08, .97, rings): j = int(h * 89); EXTRA.append(ring(q[j], unit(q[min(j + 1, 89)] - q[max(j - 1, 0)]), wide * mix(1, .7, h) * .80, wide * .75, kind))
    return clear(f, .85)


@beard
def braided(H, rng, tone, S, length=.13, wide=.0155, kind="gold", **o):
    """The great beard of a giant: one braid with rings."""
    c, f = chin(H); return plaited(H, rng, tone, S, [[0, f[1] - .004, c[2] - .040]], wide, length, kind=kind)


@beard
def forked(H, rng, tone, S, length=.105, wide=.0110, kind="gold", **o):
    """A beard parted into two braids."""
    c, f = chin(H); return plaited(H, rng, tone, S, [[-.019, f[1] - .002, c[2] - .036], [.019, f[1] - .002, c[2] - .036]], wide, length, rings=2, kind=kind)

# ------------------------------------------------------------------------------------------------ ornaments

METALS = {"gold": ((1., .62, .20), .34), "old_gold": ((.72, .42, .14), .4), "silver": ((.88, .89, .92), .32), "iron": ((.16, .16, .17), .42), "bone": ((.62, .55, .42), .5), "black": ((.02, .02, .022), .2), "copper": ((.78, .32, .16), .3)}


def metal(name="gold"):
    """Metal is only as rich as what it mirrors, and a studio is black. So it carries its own room, like the metal on the clothes: a tall warm window on the left, a thin cool one on the right, candle light from the floor. No lamps, so nothing else gets brighter."""
    if (k := "ornament " + name) in bpy.data.materials: return bpy.data.materials[k]
    c, r = METALS[name]; m = bpy.data.materials.new(k); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*c, 1); b.inputs["Metallic"].default_value = 0 if name == "bone" else .88; b.inputs["Roughness"].default_value = r; b.inputs["Emission Strength"].default_value = .3 if name == "bone" else 1.; m.cycles.emission_sampling = "NONE"
    def nd(kind, op=None, *a):
        x = t.nodes.new("ShaderNode" + kind)
        if op: x.operation = op
        for s, v in zip(x.inputs, a):
            if hasattr(v, "node"): t.links.new(v, s)
            else: s.default_value = v
        return x.outputs["Value"] if kind == "VectorMath" and op == "DOT_PRODUCT" else x.outputs[0]
    def step(x, a, z, k): r = t.nodes.new("ShaderNodeMapRange"); r.interpolation_type = "SMOOTHSTEP"; t.links.new(x, r.inputs[0]); r.inputs[1].default_value, r.inputs[2].default_value, r.inputs[4].default_value = min(a, z), max(a, z), k if a < z else 0; r.inputs[3].default_value = 0 if a < z else k; return r.outputs[0]
    geo = t.nodes.new("ShaderNodeNewGeometry"); ref = nd("VectorMath", "REFLECT", nd("VectorMath", "MULTIPLY", geo.outputs["Incoming"], (-1, -1, -1)), geo.outputs["Normal"]); z = t.nodes.new("ShaderNodeSeparateXYZ"); t.links.new(ref, z.inputs[0]); light = (.018, .02, .026)
    for x, tint in ((step(nd("VectorMath", "DOT_PRODUCT", ref, tuple(unit(np.array([-.80, -.60, .25])))), .60, .93, .75), (1, .93, .82)), (step(nd("VectorMath", "DOT_PRODUCT", ref, tuple(unit(np.array([.80, -.62, .05])))), .92, .985, .40), (.72, .85, 1)), (step(z.outputs[2], -.25, -.85, .2), (1, .8, .6))): k3 = nd("CombineXYZ", None, x, x, x); light = nd("VectorMath", "ADD", nd("VectorMath", "MULTIPLY", k3, tint), light)
    t.links.new(nd("VectorMath", "MULTIPLY", light, c), b.inputs["Emission Color"])
    n = t.nodes.new("ShaderNodeTexNoise"); n.inputs["Scale"].default_value = 420; n.inputs["Detail"].default_value = 4; q = t.nodes.new("ShaderNodeBump"); q.inputs["Strength"].default_value = .12; q.inputs["Distance"].default_value = .0004; g = t.nodes.new("ShaderNodeTexCoord"); t.links.new(g.outputs["Object"], n.inputs["Vector"]); t.links.new(n.outputs[0], q.inputs["Height"]); t.links.new(q.outputs[0], b.inputs["Normal"]); return m


def solid(name, v, f, kind="gold", thick=0., smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(np.asarray(v).tolist(), [], [list(map(int, q)) for q in f]); me.polygons.foreach_set("use_smooth", [smooth] * len(me.polygons)); me.materials.append(metal(kind)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if thick: m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = thick; m.offset = 0
    return o


def turned(c, axis, profile, kind="gold", n=40, name="ring"):
    """A shape from the lathe: profile is a list of (distance from the axis, height along it), closed."""
    axis = unit(np.asarray(axis, float)); e = unit(np.cross(axis, [.3, 1., .2])); f = np.cross(axis, e); a = np.linspace(0, 2 * np.pi, n, endpoint=False); p = np.asarray(profile, float); m = len(p); d = e * np.cos(a)[:, None] + f * np.sin(a)[:, None]; v = (np.asarray(c) + d[:, None] * p[None, :, :1] + axis * p[None, :, 1:]).reshape(-1, 3)
    return solid(name, v, [(i * m + j, i * m + (j + 1) % m, ((i + 1) % n) * m + (j + 1) % m, ((i + 1) % n) * m + j) for i in range(n) for j in range(m)], kind)


def ring(c, axis, radius, tall, kind="gold"):
    """A ring for a braid: a band with two raised edges and a groove."""
    t, h = radius * .16, tall / 2; return turned(c, axis, [(radius, -h), (radius + t * 1.5, -h), (radius + t * 1.7, -h * .72), (radius + t, -h * .55), (radius + t, -h * .1), (radius + t * .6, 0), (radius + t, h * .1), (radius + t, h * .55), (radius + t * 1.7, h * .72), (radius + t * 1.5, h), (radius, h)], kind)


def shell(H, S, p, share=90, floor=.002, calm=3):
    """The height of the outside of the hair at places of the head: points (n, 3) moved out to it. calm smooths along a path."""
    q = np.concatenate([x[:, 2::3].reshape(-1, 3) for x in S.P if len(x) > 2]); q = q[:: max(1, len(q) // 400000)]; v = q - H.c; r = np.linalg.norm(v, axis=1); u = unit(p - H.c); d, i = cKDTree(v / r[:, None]).query(u, k=80, distance_upper_bound=.12); ok = np.isfinite(d); x = np.where(ok, np.r_[r, 0][i], np.nan); own = np.linalg.norm(p - H.c, axis=1)
    with np.errstate(all="ignore"): h = np.nanpercentile(np.where(ok.any(1)[:, None], x, 0), share, axis=1)
    h = np.maximum(np.where(np.isfinite(h), h, 0), own) + floor; return H.c + u * (gaussian_filter1d(h, calm, mode="nearest") if calm else h)[:, None]


def leaves(items, kind="gold", name="laurel"):
    """Many leaves in one mesh: items are (foot, direction, way out, length, width, bow)."""
    V, F = [], []; a = np.linspace(0, 1, 9)
    for p, d, o, l, w, bow in items:
        d = unit(np.asarray(d, float)); o = unit(o - d * (o @ d)); s = np.cross(d, o); h = np.sin(np.pi * a ** .8) ** .8 * (1 - a * .15) * w / 2; h[-1] = 0; z = bow * l * a * (1 - a) * 2.2; m = p + d * (a * l)[:, None] + o * z[:, None]; b = len(V)
        for i in range(9): V += [m[i] - s * h[i] + o * h[i] * .10, m[i] - s * h[i] * .5 + o * h[i] * .32, m[i] - o * h[i] * .05, m[i] + s * h[i] * .5 + o * h[i] * .32, m[i] + s * h[i] + o * h[i] * .10]
        F += [(b + i * 5 + j, b + i * 5 + j + 1, b + i * 5 + j + 6, b + i * 5 + j + 5) for i in range(8) for j in range(4)]
    return solid(name, V, F, kind, .0007)


def tube(c, r, kind="gold", closed=False, n=8, name="wire", flat=1., out=None):
    t, a, o = sides(c, None, out); w = np.linspace(0, 2 * np.pi, n, endpoint=False); r = np.broadcast_to(r, (len(c),))[:, None, None]; v = c[:, None] + (a[:, None] * np.cos(w)[None, :, None] + o[:, None] * np.sin(w)[None, :, None] * flat) * r; m = len(c); return solid(name, v.reshape(-1, 3), [(i * n + j, i * n + (j + 1) % n, ((i + 1) % m) * n + (j + 1) % n, ((i + 1) % m) * n + j) for i in range(m if closed else m - 1) for j in range(n)], kind)


ORNAMENTS = {}
def ornament(f): ORNAMENTS[f.__name__] = f; return f


@ornament
def laurel(H, S, rng, kind="gold", front=33, side=14, back=6, **o):
    """Two branches of golden laurel that almost meet over the forehead."""
    r = []
    for s in (1., -1.):
        th = np.linspace(168, 7, 34); ph = np.interp(th, [0, 45, 90, 140, 180], [front, mix(front, side, .5), side, mix(side, back, .6), back]); c = shell(H, S, H.place(th, ph, s, .001)); c = spline(c[::3], 34); t, a, out = sides(c, H); r.append(tube(c, .0011, kind)); it = []
        for k in range(1, 34):
            grow_ = .75 + .25 * np.sin(np.pi * k / 34); up = a[k] * np.sign(a[k][2]); f = rng.normal(0, .05, 3)
            it += [(c[k], t[k] + up * .62 + out[k] * .20 + f, out[k], .031 * grow_, .0112 * grow_, .22), (c[k], t[k] - up * .58 + out[k] * .20 - f, out[k], .029 * grow_, .0108 * grow_, .22), (c[k] + out[k] * .001, t[k] + out[k] * .38 + f * 2, out[k], .023 * grow_, .0085 * grow_, .2)]
        r.append(leaves(it, kind))
    return r


@ornament
def circlet(H, S, rng, kind="gold", front=31, side=22, back=16, stone=None, **o):
    """A narrow band round the head with a drop on the forehead."""
    c = shell(H, S, ring_path(H, front, side, back, .001, 160), 95, .0012); c = spline(np.r_[c[::8], c[:1]].tolist(), 200)[:-1]; out = H.sdf(c)[1]; r = [tube(c, .0011, kind, True, out=out), tube(c + [0, 0, .0036], .0008, kind, True, out=out), tube(c - [0, 0, .0036], .0008, kind, True, out=out)]; p = c[0] + out[0] * .002; b = [(p + [0, 0, .010], [0, -.1, -1.], out[0], .030, .013, .15)]; b += [(p + [q * .006, 0, .002], [q * 1., 0, .28], out[0], .020, .007, .1) for q in (1, -1)]; r.append(leaves(b, kind, "drop")); return r


@ornament
def crescent(H, S, rng, kind="gold", front=34, side=25, back=16, size=.032, **o):
    """The moon of House Lune on a thin band."""
    c = shell(H, S, ring_path(H, front, side, back, .001, 160), 95, .0010); c = spline(np.r_[c[::8], c[:1]].tolist(), 200)[:-1]; out = H.sdf(c)[1]; r = [tube(c, .0012, kind, True, out=out)]; p = c[0] + unit(out[0] + [0, -.6, 0]) * .003 + [0, 0, size * .45]; a = np.linspace(-125, 125, 40) * np.pi / 180; w = (np.cos(a * .72) ** .8 * size * .19)[:, None]; o_ = unit(np.array([0, -1., .25])); up = unit(np.cross([1., 0, 0], o_)); up = up * np.sign(up[2]); m = p + np.array([1., 0, 0]) * (np.sin(a) * size * .5)[:, None] - up * (np.cos(a) * size * .5)[:, None]; n = np.array([1., 0, 0]) * np.sin(a)[:, None] - up * np.cos(a)[:, None]
    v = np.concatenate([np.stack([m - n * w, m + o_ * w * .35, m + n * w, m - o_ * w * .25], 1).reshape(-1, 3)]); r.append(solid("moon", v, [(i * 4 + j, i * 4 + (j + 1) % 4, i * 4 + 4 + (j + 1) % 4, i * 4 + 4 + j) for i in range(39) for j in range(4)], kind, smooth=False)); return r


@ornament
def pins(H, S, rng, kind="gold", n=2, **o):
    """Long pins through the knot, with heads like small spears."""
    if "knot" not in MARKS: return []
    m, ax, s = MARKS["knot"]; r = []; e = unit(np.cross(ax, [0, 1., .3])); f = np.cross(ax, e)
    for k in range(n): q = np.radians([35, 145, 90][k]) ; d = unit(e * np.cos(q) + f * np.sin(q) + ax * .12); d = d * np.sign(d[2] + 1e-6); c = m + ax * s * .45; a, b = c - d * s * 1.45, c + d * s * 1.75; r.append(tube(np.linspace(a, b, 12), np.linspace(.0006, .0015, 12), kind)); t = unit(b - a); r.append(turned(b, t, [(0, -.001), (.0024, 0), (.0034, .0025), (.0018, .0045), (.0036, .008), (.0044, .012), (.0022, .021), (0, .027)], kind, 20, "head of a pin")); r.append(turned(a, -t, [(0, 0), (.0007, 0), (0, .006)], kind, 8, "point"))
    return r


@ornament
def rings(H, S, rng, kind="gold", n=3, **o):
    """Rings on the braid, one at its end, and a clasp where a tail is tied."""
    r = []
    if "braid" in MARKS: c, out, w = MARKS["braid"]; r += [ring(c[j], unit(c[j + 1] - c[j - 1]), w * mix(1, .72, j / len(c)) * .90, w * .75, kind) for j in np.linspace(len(c) * .42, len(c) - 3, n).astype(int)]
    if "tie" in MARKS: p, d, w = MARKS["tie"]; r.append(ring(p, d, w, w * 1.1, kind))
    if "ring" in MARKS: c, out, w = MARKS["ring"]; r.append(leaves([(c[j] + out[j] * w * .55 - unit(np.cross(out[j], c[j] - c[j - 1])) * w * .55, unit(np.cross(out[j], c[j] - c[j - 1])), out[j], w * 1.1, w * .5, .25) for j in range(0, 300, 15)], kind, "clasps"))
    return r


@ornament
def beads(H, S, rng, kind="gold", n=26, size=.0036, **o):
    """Small beads of metal woven into the hair."""
    P = max(S.P, key=len); k = rng.choice(len(P), n * 300); j = rng.integers(P.shape[1] // 3, P.shape[1] - 2, n * 300); p = P[k, j]; d, g = H.sdf(p); r = np.linalg.norm(p - H.c, axis=1); near = r > np.linalg.norm(shell(H, S, p, 92, 0, 0) - H.c, axis=1) - .0008; p, k, j = p[near], k[near], j[near]; keep = []
    for a in range(len(p)):
        if len(keep) < n and all(np.linalg.norm(p[a] - p[b]) > .014 for b in keep): keep.append(a)
    return [ring(p[a], unit(P[k[a], j[a] + 1] - P[k[a], j[a] - 1]), size * .8, size * 2.4, kind) for a in keep]

# ------------------------------------------------------------------------------------------------ all of it

def dress_hair(H, name, tone="honey", seed=1, beard=None, beard_tone=None, ornament=None, kind="gold", scalp_shade=.95, beard_opt=None, ornament_opt=None, gray=0., **o):
    """Makes the hair of one head and returns its objects: strands, knots, the shade on the scalp, beard, ornaments. name is one of STYLES (or None), beard one of BEARDS, ornament one or several of ORNAMENTS ("laurel rings"). tone: see tones(). gray: share of white hairs. kind: the metal of rings and pins, one of METALS."""
    EXTRA.clear(); MARKS.clear(); GRAY[0] = gray; rng = np.random.default_rng(seed); r = []; S = Strands()
    if kind == "bone" and name != "bald": o.setdefault("line", "signs")
    if name:
        density = STYLES[name](H, rng, tone, S, **o)
        if name in SLEEK: baby(H, rng, S, tone, o.get("line") or signature(STYLES[name]).parameters["line"].default)
        alone(H, S); r += [S.make(name)] if S.count() else []
        if density is not None and scalp_shade: r.append(cap(H, density, tone, scalp_shade))
    for q in (ornament or "").split(): r += ORNAMENTS[q](H, S, rng, kind, **(ornament_opt or {}))
    if beard:
        B = Strands(); H = H.bare() if beard in ("stubble", "moustache", "short_full") else H; density = BEARDS[beard](H, rng, beard_tone or tone, B, **{"kind": kind, **(beard_opt or {})})
        if beard not in ("stubble", "moustache"): patch(H, rng, beard_tone or tone, B); grown_ = density; density = lambda th, ph, r: np.maximum(grown_(th, ph, r), .8 * under_lip(th, ph, r))
        great = beard in ("full", "long_beard", "braided", "forked"); tame(H, B, .020 if great else .006, .25 if great else .04); alone(H, B)
        if beard != "stubble": spare(H, rng, B)
        r.append(B.make(beard)); r += [] if density is None else [cap(H, density, beard_tone or tone, scalp_shade * .65, name="beard shade")]
    return r + list(EXTRA)
