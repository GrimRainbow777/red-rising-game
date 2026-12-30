"""The dummy of the tailor: everything dress.py needs to know about a body before cloth is laid on it.

A Body holds the points of the MakeHuman base mesh (order of base.obj, only the skin: 0 to 13379) with the arms hanging down. A Form is the space
round it as a field of distances, smoothed the way cloth smooths a body: hollows are bridged, muscles vanish. A Shell is a skin of cloth over a form,
cut from the quads of the body, so that every garment knows which part of the body it covers and the same garment can be carried over to another body.
"""
import ctypes, hashlib, json, os, pathlib, subprocess, sys
import numpy as np
from scipy import ndimage as nd, sparse

HERE = pathlib.Path(__file__).resolve().parent
if not (HERE / "base.py").exists(): sys.path.append("/home/user/w/heads/tools/portraits")
import base

RIG = base.MPFB / "rigs/standard/weights.game_engine.json"
SKIN = base.BODY
_cache = {}


def once(key, make):
    if key not in _cache: _cache[key] = make()
    return _cache[key]


def loom():
    def make():
        c = HERE / "dress_cloth.c"; so = base.CACHE / f"loom_{hashlib.md5(c.read_bytes()).hexdigest()[:10]}.so"
        if not so.exists(): t = f"{so}.{os.getpid()}"; subprocess.run(["gcc", "-O3", "-march=native", "-ffast-math", "-shared", "-fPIC", "-w", "-o", t, str(c), "-lm"], check=True); os.replace(t, so)
        return ctypes.CDLL(str(so))
    return once("loom", make)


def edt(s):
    """Distance of every cell to the nearest one that is not set, in cells."""
    a = np.ascontiguousarray(~np.asarray(s, bool), np.uint8); o = np.empty(a.shape, np.float32); loom().edt(a.ctypes.data_as(ctypes.c_void_p), *a.shape, o.ctypes.data_as(ctypes.c_void_p)); return o


def quads(): return base.raw()[1]


def weights():
    """How much every point of the skin follows each bone: a dict of arrays."""
    def make():
        w = {}
        for k, rows in json.load(open(RIG))["weights"].items():
            a = np.zeros(SKIN); r = np.array(rows).reshape(-1, 2); i = r[:, 0].astype(int); ok = i < SKIN; a[i[ok]] = r[ok, 1]; w[k] = a
        return w
    return once("weights", make)


def turn(v, axis, a, at):
    """Rodrigues with an angle of its own for every point."""
    k = np.asarray(axis, float); k = k / np.linalg.norm(k); p = v - at; a = np.asarray(a)[:, None] if np.ndim(a) else a
    return at + p * np.cos(a) + np.cross(np.broadcast_to(k, p.shape), p) * np.sin(a) + k * (p @ k)[:, None] * (1 - np.cos(a))


class Body:
    """The person under the clothes. v: points of the skin, arms down. The landmarks are measured here, so any body will do."""
    def __init__(self, v, arms=11.):
        v = np.array(v, float)[:SKIN]; w = weights(); self.rest = v
        chain = {s: sum(w[k] for k in w if k.endswith("_" + s) and k.split("_")[0] in ("upperarm", "lowerarm", "hand", "thumb", "index", "middle", "ring", "pinky")) for s in "lr"}
        for s, m in (("l", 1), ("r", -1)):
            def joint(a, b): k = w[a] * w[b]; return (v * k[:, None]).sum(0) / k.sum()
            sh, el = joint(f"clavicle_{s}", f"upperarm_{s}"), joint(f"upperarm_{s}", f"lowerarm_{s}"); now = np.degrees(np.arctan2(abs(el[0] - sh[0]), sh[2] - el[2])); drop = np.radians(max(0, now - arms))
            col = joint("spine_03", f"clavicle_{s}") if (w["spine_03"] * w[f"clavicle_{s}"]).sum() > 0 else sh * [.2, 1, 1]
            # The shoulder blade takes a tenth of the way, as in a living shoulder, the arm the rest.
            blade = np.clip(w[f"clavicle_{s}"] + chain[s], 0, 1); k = drop * .10; v = turn(v, [0, 1, 0], m * k * blade, col); sh = turn(sh[None], [0, 1, 0], m * k, col)[0]
            v = turn(v, [0, 1, 0], m * drop * .90 * smooth_on(chain[s], 3), sh); setattr(self, "shoulder_" + s, sh)
        self.v = v; self.arm = {s: smooth_on(chain[s], 2) for s in "lr"}; M = base.MARKS
        self.chin, self.pit, self.nape, self.chest, self.top = v[M["chin"]], v[M["neck_front"]], v[M["back"]], v[M["chest"]], v[:, 2].max(); self.neck = (self.pit + self.nape) / 2
        self.wide = v[M["shoulder_out_l"], 0] - v[base.mirror()[M["shoulder_out_l"]], 0]

    def faces(self): return quads()


def smooth_on(f, n):
    """A value on the points of the skin, passed n times to the neighbors."""
    def make():
        q = quads(); a = np.concatenate([q[:, i] for i in range(4)]); b = np.concatenate([q[:, (i + 1) % 4] for i in range(4)]); m = sparse.coo_matrix((np.ones(len(a) * 2), (np.r_[a, b], np.r_[b, a])), (SKIN, SKIN)).tocsr(); m.data[:] = 1
        return sparse.diags(1 / np.maximum(1, np.asarray(m.sum(1)).ravel())) @ m
    m = once("lap", make)
    for _ in range(n): f = .5 * f + .5 * (m @ f)
    return f


class Form:
    """Distances to the body on a grid of 4 mm: negative inside. close: hollows narrower than twice this are bridged. blur: how much the muscles vanish."""
    H = .004

    def __init__(self, v, faces, lo, hi):
        self.lo = np.array(lo, float); self.n = np.ceil((np.array(hi) - lo) / self.H).astype(int) + 1; self.solid = self._fill(v, faces); self.memo = {}

    def _fill(self, v, faces):
        """Counts how often a line along Y passes the skin before it reaches each cell."""
        tri = np.concatenate([faces[:, [0, 1, 2]], faces[:, [0, 2, 3]]]); p = (v - self.lo) / self.H; flips = np.zeros(self.n + [0, 1, 0], np.int8)
        a, b, c = p[tri[:, 0]], p[tri[:, 1]], p[tri[:, 2]]
        # Grid lines are moved by a hair, so that none runs exactly through an edge.
        ex, ez = .3137e-3, .2719e-3
        for A, B, C in zip(a, b, c):
            x0, x1 = min(A[0], B[0], C[0]), max(A[0], B[0], C[0]); z0, z1 = min(A[2], B[2], C[2]), max(A[2], B[2], C[2])
            i = np.arange(max(0, int(np.ceil(x0 - ex))), min(self.n[0] - 1, int(np.floor(x1 - ex))) + 1); k = np.arange(max(0, int(np.ceil(z0 - ez))), min(self.n[2] - 1, int(np.floor(z1 - ez))) + 1)
            if not len(i) or not len(k): continue
            X, Z = np.meshgrid(i + ex, k + ez, indexing="ij"); d = (B[0] - A[0]) * (C[2] - A[2]) - (C[0] - A[0]) * (B[2] - A[2])
            if abs(d) < 1e-12: continue
            s = ((X - A[0]) * (C[2] - A[2]) - (C[0] - A[0]) * (Z - A[2])) / d; t = ((B[0] - A[0]) * (Z - A[2]) - (X - A[0]) * (B[2] - A[2])) / d; ok = (s >= 0) & (t >= 0) & (s + t <= 1)
            if ok.any():
                y = A[1] + s * (B[1] - A[1]) + t * (C[1] - A[1]); I, K = np.nonzero(ok); J = np.clip(np.ceil(y[ok]).astype(int), 0, self.n[1]); np.add.at(flips, (I + i[0], J, K + k[0]), 1)
        return (np.cumsum(flips, 1)[:, :-1] % 2).astype(bool)

    def field(self, close=0., blur=0.):
        key = (round(close, 4), round(blur, 4))
        if key not in self.memo:
            s = self.solid
            if close:
                # Room round the box, or the bridges would lean on its walls. Below, where the body is cut, it goes on.
                m = int(close / self.H) + 2; w = np.pad(np.pad(s, ((m, m), (m, m), (0, m))), ((0, 0), (0, 0), (m, 0)), mode="edge"); s = (edt(edt(~w) * self.H < close) * self.H > close)[m:-m, m:-m, m:-m]
            f = (edt(~s) - edt(s)) * self.H
            self.memo[key] = nd.gaussian_filter(f, max(.8, blur / self.H)).astype(np.float32)
        return self.memo[key]

    def plus(self, cones):
        """The same form with round cones added (from, to, radius, radius): pads in the shoulders, a chest plate, a fur underneath."""
        g = np.stack(np.meshgrid(*[self.lo[i] + np.arange(self.n[i]) * self.H for i in range(3)], indexing="ij"), -1); s = self.solid.copy()
        for a, b, ra, rb in cones: a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; t = np.clip(((g - a) @ d) / max(1e-9, d @ d), 0, 1); s |= np.linalg.norm(g - a - t[..., None] * d, axis=-1) < ra + (rb - ra) * t
        o = object.__new__(Form); o.lo, o.n, o.solid, o.memo = self.lo, self.n, s, {}; return o

    def over(self, thick, close=0., blur=0.):
        """The form with a garment on it, for the next layer."""
        o = object.__new__(Form); o.lo, o.n, o.memo = self.lo, self.n, {}; o.solid = self.field(close, blur) < thick; return o

    def below(self, z):
        """The form without what is higher than z: a body without a head, so that capes do not hang from the hair."""
        o = object.__new__(Form); o.lo, o.n, o.memo = self.lo, self.n, {}; o.solid = self.solid.copy(); o.solid[:, :, int((z - self.lo[2]) / self.H):] = False; return o

    def at(self, f, p): return nd.map_coordinates(f, ((p - self.lo) / self.H).T, order=1, mode="nearest")

    def grad(self, f, p):
        g = np.stack([self.at(f, p + d) - self.at(f, p - d) for d in np.eye(3) * self.H], 1); return g / np.maximum(1e-9, np.linalg.norm(g, axis=1, keepdims=True))

    def snap(self, p, off, close=0., blur=0., steps=8, only=False):
        """Moves points along the slope of the field until they lie off meters above the form. only: just lifts those that lie too deep."""
        f = self.field(close, blur); p = np.array(p, float); off = np.broadcast_to(off, len(p))
        for _ in range(steps):
            d = off - self.at(f, p)
            if only: d = np.maximum(d, 0)
            p += self.grad(f, p) * d[:, None]
        return p


def form(body, low=.70):
    """The form of the upper body: from the ribs to above the head."""
    x = np.abs(body.v[body.v[:, 2] > body.top - low, 0]).max() + .06; lo = [-x, body.neck[1] - .30, body.top - low]; hi = [x, body.neck[1] + .30, body.top + .10]; q = body.faces(); keep = body.v[q][:, :, 2].max(1) > lo[2] - .06; return Form(body.v, q[keep], lo, hi)


# ------------------------------------------------------------ cloth

def split(q, n):
    """One step of Catmull and Clark for quads as a matrix: matrix @ values of the coarse points = values of the fine points. It carries places, weights and colors, for every body."""
    m = len(q); a = np.sort(np.stack([q, np.roll(q, -1, 1)], 2).reshape(-1, 2), 1); e, back, cnt = np.unique(a, axis=0, return_inverse=True, return_counts=True); back = back.reshape(m, 4); k = len(e); rim = cnt == 1
    F = sparse.csr_matrix((np.full(m * 4, .25), (np.repeat(np.arange(m), 4), q.ravel())), (m, n)); mid = sparse.csr_matrix((np.full(k * 2, .5), (np.repeat(np.arange(k), 2), e.ravel())), (k, n))
    ef = sparse.csr_matrix((np.ones(m * 4), (back.ravel(), np.repeat(np.arange(m), 4))), (k, m)); inner = sparse.diags((~rim).astype(float)); E = inner @ (.5 * mid + .25 * (ef @ F)) + sparse.diags(rim.astype(float)) @ mid
    pf = sparse.csr_matrix((np.ones(m * 4), (q.ravel(), np.repeat(np.arange(m), 4))), (n, m)); pe = sparse.csr_matrix((np.ones(k * 2), (e.ravel(), np.repeat(np.arange(k), 2))), (n, k)); nf = np.maximum(1, np.asarray(pf.sum(1)).ravel()); ne = np.maximum(1, np.asarray(pe.sum(1)).ravel())
    edge = np.zeros(n, bool); edge[e[rim].ravel()] = True; I = sparse.identity(n, format="csr")
    smooth = sparse.diags(1 / nf) @ (sparse.diags(1 / nf) @ pf @ F + 2 * sparse.diags(1 / ne) @ pe @ mid + sparse.diags(nf - 3) @ I); pr = pe @ sparse.diags(rim.astype(float)); nr = np.maximum(1, np.asarray(pr.sum(1)).ravel())
    hem = .5 * I + .5 * sparse.diags(1 / nr) @ pr @ mid; lone = nf == 1; V = sparse.diags((~edge).astype(float)) @ smooth + sparse.diags((edge & ~lone).astype(float)) @ hem + sparse.diags((edge & lone).astype(float)) @ I
    f = np.arange(m) + n + k; ei = back + n; new = np.stack([np.stack([q[:, i], ei[:, i], f, ei[:, i - 1]], 1) for i in range(4)], 1).reshape(-1, 4); return sparse.vstack([V, E, F]).tocsr(), new


class Cut:
    """The cloth of a garment before it is laid on: some quads of the body, made finer. S carries any value of the skin over to the cloth."""
    def __init__(self, keep, level):
        q = quads(); q = q[keep[q].all(1)]; used, q = np.unique(q, return_inverse=True); q = q.reshape(-1, 4); S = sparse.csr_matrix((np.ones(len(used)), (np.arange(len(used)), used)), (len(used), SKIN))
        for _ in range(level): A, q = split(q, S.shape[0]); S = (A @ S).tocsr()
        self.S, self.q = S, q


def normals(p, q):
    n = np.cross(p[q[:, 2]] - p[q[:, 0]], p[q[:, 3]] - p[q[:, 1]]) if q.shape[1] == 4 else np.cross(p[q[:, 1]] - p[q[:, 0]], p[q[:, 2]] - p[q[:, 0]]); o = np.zeros_like(p)
    for i in range(q.shape[1]): np.add.at(o, q[:, i], n)
    return o / np.maximum(1e-12, np.linalg.norm(o, axis=1, keepdims=True))


def even(p, q, n=1, w=.5, fix=None):
    """Smooths a mesh: every point goes a part of the way to the middle of its neighbors."""
    k = len(p); a = np.concatenate([q[:, i] for i in range(q.shape[1])]); b = np.concatenate([q[:, (i + 1) % q.shape[1]] for i in range(q.shape[1])]); m = sparse.coo_matrix((np.ones(len(a) * 2), (np.r_[a, b], np.r_[b, a])), (k, k)).tocsr(); m.data[:] = 1; m = sparse.diags(1 / np.maximum(1, np.asarray(m.sum(1)).ravel())) @ m
    for _ in range(n): d = w * (m @ p - p); p = p + (d if fix is None else d * (~fix)[:, None])
    return p
