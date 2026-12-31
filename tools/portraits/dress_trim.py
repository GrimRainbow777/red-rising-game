"""Everything that is sewn, riveted or pinned on: seams found on the cloth, patches cut out of it, piping, braid, stitches, buttons, badges, and the drawings for chased metal.

A garment is a Skin: points, faces (three or four corners, -1 for none) and any number of values per point. Lines on it are found as the places where a value is zero, so a seam that was drawn on the
smooth cloth stays in its place when the cloth has fallen into folds.
"""
import math, re
import cv2, numpy as np
from scipy import ndimage as nd, sparse
from scipy.spatial import cKDTree
import dress_form as D
from dress_form import once


class Skin:
    def __init__(s, p, q, **vals): s.p = np.asarray(p, float); q = np.asarray(q, int); s.q = np.c_[q, np.full(len(q), -1)] if q.shape[1] == 3 else q; s.v = {k: np.asarray(a, float) for k, a in vals.items()}; s._n = s._t = None

    @property
    def n(s):
        if s._n is None:
            q = s.q; t = q[:, 3] < 0; p = s.p; d = np.where(t, q[:, 0], q[:, 3]); f = np.cross(p[q[:, 2]] - p[q[:, 0]], p[d] - p[q[:, 1]]); f[t] = np.cross(p[q[t, 1]] - p[q[t, 0]], p[q[t, 2]] - p[q[t, 0]]); o = np.zeros_like(p)
            for i in range(4): k = q[:, i] >= 0; np.add.at(o, q[k, i], f[k])
            s._n = o / np.maximum(1e-12, np.linalg.norm(o, axis=1, keepdims=True))
        return s._n

    @property
    def tree(s):
        if s._t is None: used = np.unique(s.q[s.q >= 0]); s._used = used; s._t = cKDTree(s.p[used])
        return s._t

    def through(s, T, q): return Skin(T @ s.p, q, **{k: T @ a for k, a in s.v.items()})
    def finer(s): T, q = D.split(s.q, len(s.p)); return s.through(T, q)
    def moved(s, d): r = Skin(s.p + (s.n * (np.asarray(d)[:, None] if np.ndim(d) else d)), s.q, **s.v); return r
    def part(s, keep):
        """The faces whose points are all kept."""
        q = s.q[(keep[s.q] | (s.q < 0)).all(1)]; used, inv = np.unique(q[q >= 0], return_inverse=True); r = np.full(q.shape, -1); r[q >= 0] = inv; return Skin(s.p[used], r, **{k: a[used] for k, a in s.v.items()})

    def clip(s, val):
        """Cuts the cloth along val = 0 and keeps the side above."""
        a = s.v[val] if isinstance(val, str) else np.asarray(val); up = a > 0; q = s.q; k = np.where(q >= 0, up[q], True); full = k.all(1); none = ~np.where(q >= 0, up[q], False).any(1); cross = np.nonzero(~full & ~none)[0]; n = len(s.p); new, row, faces = {}, [], []
        def edge(i, j):
            e = (min(i, j), max(i, j))
            if e not in new: t = a[e[0]] / (a[e[0]] - a[e[1]]); new[e] = n + len(row); row.append((e[0], e[1], min(max(t, .001), .999)))
            return new[e]
        for f in cross:
            c = [i for i in q[f] if i >= 0]; o = []
            for i, j in zip(c, c[1:] + c[:1]):
                if up[i]: o.append(i)
                if up[i] != up[j]: o.append(edge(i, j))
            if len(o) == 3: faces.append(o + [-1])
            elif len(o) == 4: faces.append(o)
            elif len(o) == 5: faces.append(o[:4]); faces.append([o[0], o[3], o[4], -1])
            elif len(o) >= 6: faces += [[o[0], o[m], o[m + 1], -1] for m in range(1, len(o) - 1)]
        m = len(row); r = np.array(row).reshape(-1, 3); T = sparse.vstack([sparse.identity(n, format="csr"), sparse.csr_matrix((np.r_[1 - r[:, 2], r[:, 2]], (np.r_[np.arange(m), np.arange(m)], np.r_[r[:, 0], r[:, 1]].astype(int))), (m, n))]).tocsr()
        q = np.concatenate([q[full], np.array(faces, int).reshape(-1, 4)]); used, inv = np.unique(q[q >= 0], return_inverse=True); z = np.full(q.shape, -1); z[q >= 0] = inv; return s.through(T[used], z)

    def lines(s, val, level=0., least=.02):
        """The lines along which a value has this level, as Lines, the longest first."""
        a = (s.v[val] if isinstance(val, str) else np.asarray(val)) - level; up = a > 0; q = s.q; k = np.where(q >= 0, up[q], up[q[:, :1]]); cross = np.nonzero(k.any(1) & ~k.all(1))[0]; link = {}
        for f in cross:
            c = [int(i) for i in q[f] if i >= 0]; o = [(min(i, j), max(i, j)) for i, j in zip(c, c[1:] + c[:1]) if up[i] != up[j]]
            for i in range(0, len(o) - 1, 2): link.setdefault(o[i], []).append(o[i + 1]); link.setdefault(o[i + 1], []).append(o[i])
        return s._chains(link, lambda e: (e[0], e[1], a[e[0]] / (a[e[0]] - a[e[1]])), least)

    def rims(s, least=.02, on=None):
        """The open edges of the cloth. on: only where this value is zero, that is where it was cut along this line."""
        q = s.q; e = []
        for i in range(4):
            j = (i + 1) % 4; a = q[:, i]; b = np.where(q[:, j] >= 0, q[:, j], q[:, 0]); k = a >= 0; e.append(np.stack([a[k], b[k]], 1))
        e = np.sort(np.concatenate(e), 1); e = e[e[:, 0] != e[:, 1]]; u, c = D.base.rows(e, return_counts=True); link = {}; u = u[c == 1]
        if on is not None: z = np.abs(s.v[on]) < 1e-7; u = u[z[u].all(1)]
        for a, b in u: link.setdefault((int(a), int(a)), []).append((int(b), int(b))); link.setdefault((int(b), int(b)), []).append((int(a), int(a)))
        return s._chains(link, lambda e: (e[0], e[0], 0.), least)

    def _chains(s, link, at, least):
        seen, out = set(), []
        for start in sorted(link, key=lambda e: len(link[e])):
            if start in seen: continue
            c = [start]; seen.add(start)
            while True:
                nx = [e for e in link[c[-1]] if e not in seen]
                if not nx: break
                c.append(nx[0]); seen.add(nx[0])
            loop = len(c) > 3 and c[0] in link[c[-1]]; r = np.array([at(e) for e in c]); i, j, t = r[:, 0].astype(int), r[:, 1].astype(int), r[:, 2:3]; p = s.p[i] * (1 - t) + s.p[j] * t; n = s.n[i] * (1 - t) + s.n[j] * t
            l = Line(p, n, loop)
            if l.length >= least: out.append(l)
        return sorted(out, key=lambda l: -l.length)

    def lay(s, p, lift=0., k=5):
        """Lays points on the cloth: each goes to the surface next to it. Returns (points, normals)."""
        sh = np.shape(p); p = np.reshape(p, (-1, 3)); d, i = s.tree.query(p, k=k); i = s._used[i]; w = 1 / (d + 2e-4) ** 2; w /= w.sum(1, keepdims=True); n = (s.n[i] * w[..., None]).sum(1); n /= np.maximum(1e-9, np.linalg.norm(n, axis=1, keepdims=True)); h = (((p[:, None] - s.p[i]) * s.n[i]).sum(2) * w).sum(1)
        return (p - n * (h - np.reshape(np.broadcast_to(lift, sh[:-1]), -1))[:, None]).reshape(sh), n.reshape(sh)

    def shot(s, x, z, side=-1, lift=0.):
        """The point of the cloth seen from the front (side -1) or from behind at x, z."""
        x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float)); key = f"ray{side}"
        if key not in s.v or not hasattr(s, "_ray"): s._ray = {}
        if side not in s._ray:
            u = np.unique(s.q[s.q >= 0]); f = u[s.n[u, 1] * side > .12]; s._ray[side] = f, cKDTree(s.p[f][:, [0, 2]])
        f, t = s._ray[side]; d, i = t.query(np.stack([x.ravel(), z.ravel()], 1), k=14); i = f[i]
        # Of several layers the front one counts.
        y = s.p[i][..., 1] * side; best = y.max(1, keepdims=True); w = (y > best - .03) / (d + 3e-4) ** 2; w /= w.sum(1, keepdims=True); n = s.n[i]; h = s.p[i][..., 1] - (n[..., 0] * (x.ravel()[:, None] - s.p[i][..., 0]) + n[..., 2] * (z.ravel()[:, None] - s.p[i][..., 2])) / np.where(np.abs(n[..., 1]) < .12, .12 * side, n[..., 1])
        p = np.stack([x.ravel(), (h * w).sum(1), z.ravel()], 1); return s.lay(p.reshape(x.shape + (3,)), lift)


class Line:
    """A path on a surface with the way up at every point."""
    def __init__(s, p, n, loop=False):
        s.loop = bool(loop); s.p = np.asarray(p, float); s.n = np.asarray(n, float); s.n = s.n / np.maximum(1e-9, np.linalg.norm(s.n, axis=1, keepdims=True))
        if s.loop and np.linalg.norm(s.p[0] - s.p[-1]) > 1e-9: s.p = np.r_[s.p, s.p[:1]]; s.n = np.r_[s.n, s.n[:1]]
    @property
    def run(s): return np.r_[0, np.cumsum(np.linalg.norm(np.diff(s.p, axis=0), axis=1))]
    @property
    def length(s): return s.run[-1]

    def even(s, step=.003, smooth=2., a=0., b=None):
        """The same path in steps of one length, without the small teeth that the mesh gave it. a, b: only from here to there."""
        r = s.run; b = r[-1] if b is None else b if b > 0 else r[-1] + b; n = max(2, int(round((b - a) / step)) + 1); x = np.linspace(a, b, n); g = lambda q: np.stack([np.interp(x, r, q[:, i]) for i in range(3)], 1); p, m = g(s.p), g(s.n)
        if smooth:
            whole = s.loop and a == 0 and abs(b - r[-1]) < 1e-6; f = lambda q: nd.gaussian_filter1d(q[:-1], smooth, axis=0, mode="wrap") if whole else q + (nd.gaussian_filter1d(np.pad(q, ((12, 12), (0, 0)), mode="reflect", reflect_type="odd"), smooth, axis=0)[12:-12] - q)
            p, m = f(p), f(m)
            if whole: p, m = np.r_[p, p[:1]], np.r_[m, m[:1]]
        return Line(p, m, s.loop and a == 0 and abs(b - r[-1]) < 1e-6) if not (s.loop and a == 0) else _closed(p, m)

    def back(s): return Line(s.p[::-1], s.n[::-1], s.loop)
    @property
    def t(s):
        d = np.gradient(s.p, axis=0)
        if s.loop: d[0] = d[-1] = s.p[1] - s.p[-2]
        return d / np.maximum(1e-12, np.linalg.norm(d, axis=1, keepdims=True))
    @property
    def b(s): c = np.cross(s.n, s.t); return c / np.maximum(1e-9, np.linalg.norm(c, axis=1, keepdims=True))
    def at(s, x): r = s.run; x = np.atleast_1d(x); g = lambda q: np.stack([np.interp(x, r, q[:, i]) for i in range(3)], 1); return g(s.p), g(s.n), g(s.t)


def _closed(p, n): l = Line(p[:-1], n[:-1]); l.loop = True; l.p, l.n = p, n; return l


def line(pts, step=.003, surface=None, lift=0., smooth=True):
    """A smooth curve through some points (Catmull and Rom), laid on a surface if there is one."""
    c = np.asarray(pts, float)
    if smooth and len(c) > 2:
        q = np.r_[2 * c[:1] - c[1:2], c, 2 * c[-1:] - c[-2:-1]]; o = []
        for i in range(1, len(q) - 2): u = np.linspace(0, 1, 24, endpoint=False)[:, None]; o.append(.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * u + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * u ** 2 + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * u ** 3))
        c = np.concatenate(o + [q[-2:-1]])
    n = np.zeros_like(c); n[:, 1] = -1; l = Line(c, n).even(step, 0)
    if surface is not None: p, n = surface.lay(l.p, lift); l = Line(p, n)
    return l


# ------------------------------------------------------------ shapes along lines

def grid(nu, nv, loop_u=False, loop_v=False):
    """Faces of a net of nu x nv points."""
    i = np.arange(nu * nv).reshape(nu, nv); i = np.r_[i, i[:1]] if loop_u else i; i = np.c_[i, i[:, :1]] if loop_v else i; return np.stack([i[:-1, :-1], i[1:, :-1], i[1:, 1:], i[:-1, 1:]], -1).reshape(-1, 4)


def tube(l, r, sides=8, flat=1., lift=0., caps=True):
    """A cord along a line: (points, faces, uv). r: one radius or one per point, flat: height against width."""
    r = np.broadcast_to(r, len(l.p)); a = np.linspace(0, 2 * np.pi, sides, endpoint=False); n, b = l.n - l.t * (l.n * l.t).sum(1, keepdims=True), l.b; n = n / np.linalg.norm(n, axis=1, keepdims=True)
    p = l.p[:, None] + (b[:, None] * np.cos(a)[None, :, None] + n[:, None] * (np.sin(a) * flat)[None, :, None]) * r[:, None, None] + n[:, None] * np.asarray(lift).reshape(-1, 1, 1); m = len(l.p); q = grid(m, sides, loop_v=True); run = l.run; uv = np.stack([np.broadcast_to(a / (2 * np.pi), (m, sides)) * 2 * np.pi * r.mean(), np.broadcast_to(run[:, None], (m, sides))], -1).reshape(-1, 2); p = p.reshape(-1, 3)
    if caps and not l.loop:
        k = len(p); p = np.r_[p, l.p[:1] + n[:1] * np.ravel(lift)[0], l.p[-1:] + n[-1:] * np.ravel(lift)[-1]]; uv = np.r_[uv, uv[:1], uv[-1:]]; i = np.arange(sides); j = (i + 1) % sides; q = np.r_[q, np.stack([i, j, np.full(sides, k), np.full(sides, -1)], 1), np.stack([j + (m - 1) * sides, i + (m - 1) * sides, np.full(sides, k + 1), np.full(sides, -1)], 1)]
    return p, q, uv


def rope(l, r, strands=2, pitch=.011, sides=6):
    """A twisted cord: strands wound round each other."""
    f = l.even(min(pitch / 9, .0016), 1.5); ph = f.run / pitch * 2 * np.pi; n, b = f.n, f.b; out = []
    for k in range(strands): a = ph + 2 * np.pi * k / strands; m = np.cos(a)[:, None] * b + np.sin(a)[:, None] * n; out.append(tube(Line(f.p + m * r * .52 + n * r * .8, m, False), r * .56, sides))
    return join(out)


def join(parts):
    """Several (points, faces, uv, ...) as one."""
    o = 0; P, Q, U = [], [], []
    for p, q, u in (x[:3] for x in parts): q = np.asarray(q); q = np.c_[q, np.full(len(q), -1)] if q.shape[1] == 3 else q; P.append(p); Q.append(np.where(q >= 0, q + o, -1)); U.append(u); o += len(p)
    return np.concatenate(P), np.concatenate(Q), np.concatenate(U)


def ribbon(l, w, surface=None, lift=.0008, thick=.0012, n=9, round_=.35, shift=0.):
    """A flat band along a line, lying on a surface, with rounded edges: (points, faces, uv across and along). w: one width or one per point, shift: how far its middle lies beside the line."""
    w = np.broadcast_to(w, len(l.p)); x = np.linspace(-1, 1, n); x = np.sign(x) * (1 - (1 - np.abs(x)) ** 1.35); p = l.p[:, None] + l.b[:, None] * ((x[None] * w[:, None] / 2) + np.asarray(shift).reshape(-1, 1))[..., None]; hump = np.minimum(1, (1 - np.abs(x)) / max(round_ * .2, 1e-3)) ** .5; hump[0] = hump[-1] = 0
    p, m = surface.lay(p, 0) if surface is not None else (p, np.repeat(l.n[:, None], n, 1)); p = p + m * (lift * (hump[None, :, None] > 0) - .0006 * (hump[None, :, None] == 0) + thick * hump[None, :, None]); return p.reshape(-1, 3), grid(len(l.p), n), np.stack([np.broadcast_to(x[None] * w[:, None] / 2, (len(w), n)), np.broadcast_to(l.run[:, None], (len(w), n))], -1).reshape(-1, 2)


def stitches(l, size=.0034, gap=.0016, r=.00042, lift=.0002, lean=0., jitter=.12, seed=1):
    """A row of stitches: short threads that dive into the cloth at both ends."""
    n = max(1, int(l.length / (size + gap))); rng = np.random.default_rng(seed); at = (np.arange(n) + .5) * l.length / n; h = size / 2; k = 5; u = np.linspace(-1, 1, k); parts = []; x = (at[:, None] + u[None] * h * (1 + rng.normal(0, jitter, (n, 1)))).clip(0, l.length); p, nn, t = l.at(x.ravel()); b = np.cross(nn, t); s = np.tile(u, n)[:, None]
    p = p + b * s * h * lean + nn * (lift + r * .9 * np.cos(u * np.pi / 2 * 1.15))[None].repeat(n, 0).reshape(-1, 1); sides = 5; a = np.linspace(0, 2 * np.pi, sides, endpoint=False); q = p[:, None] + (b[:, None] * np.cos(a)[None, :, None] + nn[:, None] * np.sin(a)[None, :, None]) * r; q = q.reshape(n, k * sides, 3); f = grid(k, sides, loop_v=True)
    return q.reshape(-1, 3), (f[None] + np.arange(n)[:, None, None] * k * sides).reshape(-1, 4), np.tile(np.stack([np.tile(a, k) * r, np.repeat(u, sides) * h], 1), (n, 1))


def lathe(profile, sides=28):
    """Turned on a lathe: profile (radius, height) from the middle outward: (points, faces, uv). It stands on z = 0 and looks up."""
    c = np.asarray(profile, float); a = np.linspace(0, 2 * np.pi, sides, endpoint=False); p = np.stack([c[:, :1] * np.cos(a), c[:, :1] * np.sin(a), np.repeat(c[:, 1:], sides, 1)], -1); return p.reshape(-1, 3), grid(len(c), sides, loop_v=True)[:, ::-1], p.reshape(-1, 3)[:, :2]


def place(part, at, up, top=(0, 0, 1), size=1.):
    """Puts a small part (made around zero, looking up along z, its top along y) on a point of a surface."""
    p, q, u = part[:3]; z = np.asarray(up, float); z = z / np.linalg.norm(z); y = np.asarray(top, float); y = y - z * (y @ z); y /= np.linalg.norm(y); x = np.cross(y, z); return np.asarray(at) + (p * size) @ np.stack([x, y, z]), q, u


def button(r=.0075, style="dome"):
    if style == "dome": a = np.linspace(0, np.pi / 2, 9); c = [(math.sin(t) * r * .82, r * .16 + math.cos(t) * r * .34) for t in a] + [(r * .90, r * .15), (r * .97, r * .20), (r, r * .12), (r * .97, -r * .05), (r * .6, -r * .12)]
    elif style == "flat": c = [(0, r * .12), (r * .62, r * .12), (r * .70, r * .22), (r * .92, r * .24), (r, r * .12), (r * .96, -r * .05), (r * .6, -r * .1)]
    else: c = [(0, r * .55), (r * .35, r * .5), (r * .62, r * .32), (r * .7, r * .16), (r * .85, r * .2), (r, r * .08), (r * .95, -r * .1)]
    return lathe([(1e-5, c[0][1])] + list(c[1:]), 32)


# ------------------------------------------------------------ drawings for relief. White is high, sizes are pixels.

def pillow(mask, width, power=.5, floor=0.):
    """A flat drawing becomes a relief: every white area swells from its edge inward over this many pixels."""
    d = nd.distance_transform_edt(mask > .5); h = np.clip(d / width, 0, 1); return np.where(mask > .5, floor + (1 - floor) * (1 - (1 - h) ** 2) ** power, 0.)


def sigil(f, n=512):
    """A Sigil out of its SVG as it lies in the game: polygons in a square, the plane behind paler. Nothing else can draw it on every machine, and a copy as PNG grows old."""
    t = f.read_text(encoding="utf8"); k = 2 * n * 16 / float(re.search(r'viewBox="0 0 ([\d.]+)', t)[1]); a = np.zeros((2 * n, 2 * n))
    for q in re.findall(r"<path[^>]*>", t):
        d = re.search(r'\sd="([^"]*)', q)[1]; o = re.search(r'fill-opacity="([\d.]+)', q); assert not set(re.sub(r"[\d.\s,-]", "", d)) - set("MLZ"), f"{f.name}: only straight lines"; m = np.zeros((2 * n, 2 * n), np.uint8)
        cv2.fillPoly(m, [np.round(np.array(re.findall(r"-?[\d.]+", c), float).reshape(-1, 2) * k).astype(np.int32) for c in d.split("M")[1:]], 255, cv2.LINE_8, 4); a = np.maximum(a, m * float(o[1] if o else 1))
    return cv2.resize(a, (n, n), interpolation=cv2.INTER_AREA)


def emblem(name, size=320, width=9):
    """The mark of a House as a relief, 0..1, first row on top. The new marks have the same file names."""
    def make():
        A = next((p / "assets" for p in (D.HERE.parent, D.HERE.parents[1]) if (p / "assets/crests").exists())); f = A / "crests" / f"{name}_mark.png"
        # The Sigils of the Colors ("red", "white") and words ("text:XIII") can be worn too. The plane behind of a Sigil is half as high.
        if name.startswith("text:"): a = np.zeros((300, 200 * len(name)), np.uint8); cv2.putText(a, name[5:], (20, 220), cv2.FONT_HERSHEY_DUPLEX, 7, 255, 22, cv2.LINE_AA)
        elif f.exists(): a = cv2.imread(str(f), cv2.IMREAD_UNCHANGED); a = a[..., 3] * (a[..., :3].max(2) / 255.) if a.shape[2] == 4 else a[..., 0]
        else: a = sigil(A / "sigils" / f"{name}.svg")
        ys, xs = np.nonzero(a > 60); a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; h, w = a.shape; k = (size - 16) / max(h, w)
        a = cv2.resize(a.astype("f"), None, fx=k, fy=k, interpolation=cv2.INTER_AREA if k < 1 else cv2.INTER_CUBIC) / 255; o = np.zeros((size, size), "f"); y, x = (size - a.shape[0]) // 2, (size - a.shape[1]) // 2; o[y:y + a.shape[0], x:x + a.shape[1]] = a; r = pillow(o, width * size / 320, .55, .35); r = r if f.exists() or name.startswith("text:") else np.maximum(r, .5 * pillow(np.clip(o / .45, 0, 1), width * size / 320, .55, .35)); wide = nd.gaussian_filter((o > .3).astype(float), size * .05); return np.clip(nd.gaussian_filter(r, size / 420) * (.62 + .38 * np.clip(wide * 1.3, 0, 1)), 0, 1)
    return once(("emblem", name, size, width), make)


def leaf(im, x, y, a, l, w, h=1., bend=.0, vein=True):
    """One leaf with a middle vein, laid over what is there. Angles in radians, sizes in pixels."""
    n = 26; t = np.linspace(0, 1, n); mid = np.stack([t * l, bend * l * np.sin(t * np.pi * .5) ** 2], 1); half = w / 2 * np.sin(np.pi * np.clip(t, 0, 1) ** .72) ** .85 * (1 - .15 * t); d = np.gradient(mid, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); nn = np.stack([-d[:, 1], d[:, 0]], 1); out = np.r_[mid + nn * half[:, None], (mid - nn * half[:, None])[::-1]]; c, s = math.cos(a), math.sin(a); R = np.array([[c, s], [-s, c]]); P = out @ R + [x, y]; M = mid @ R + [x, y]
    x0, y0 = np.floor(P.min(0)).astype(int) - 2; x1, y1 = np.ceil(P.max(0)).astype(int) + 3; k = 4; m = np.zeros(((y1 - y0) * k, (x1 - x0) * k), np.uint8); cv2.fillPoly(m, [np.round((P - [x0, y0]) * k).astype(np.int32)], 255); r = pillow(m / 255., max(2, w * k * .5), .6, .25)
    if vein: v = np.zeros_like(m); cv2.polylines(v, [np.round((M - [x0, y0]) * k).astype(np.int32)], False, 255, max(1, int(w * k * .10)), cv2.LINE_AA); r = r * (1 - .55 * v / 255.)
    r = cv2.resize(r, (x1 - x0, y1 - y0), interpolation=cv2.INTER_AREA) * h; H, W = im.shape
    # The drawing goes on at the other end, so that bands repeat.
    ys = np.arange(y0, y1); ok = (ys >= 0) & (ys < H); xs = np.arange(x0, x1) % W; sub = im[np.ix_(ys[ok], xs)]; im[np.ix_(ys[ok], xs)] = np.where(r[ok] > .02, np.maximum(r[ok], sub * .0 + r[ok]), sub)


def stroke(im, pts, w, h=1.):
    """A round bar along a path, thicker or thinner along the way."""
    P = np.asarray(pts, float); H, W = im.shape; w = np.broadcast_to(w, len(P))
    for (x0, y0), (x1, y1), a, b in zip(P[:-1], P[1:], w[:-1], w[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / max(.6, min(a, b) * .25)))
        for t in np.linspace(0, 1, n, endpoint=False):
            x, y, r = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, (a + (b - a) * t) / 2; i0, i1, j0, j1 = int(y - r - 1), int(y + r + 2), int(x - r - 1), int(x + r + 2); yy, xx = np.mgrid[i0:i1, j0:j1]; d = np.hypot(xx - x, yy - y); v = np.clip(1 - (d / r) ** 2, 0, 1) ** .5 * h * np.clip(r - d + .5, 0, 1); ok = (yy[:, 0] >= 0) & (yy[:, 0] < H); ix = np.ix_(yy[ok, 0], xx[0] % W); im[ix] = np.maximum(im[ix], v[ok])


def scroll(h=128, seed=0):
    """A running vine: a wave with a curl and leaves in every bow. Width = 4 heights, repeats."""
    def make():
        W = h * 4; im = np.zeros((h, W)); x = np.linspace(0, W, 200); y = h / 2 + np.sin(x / W * 4 * np.pi) * h * .27; stroke(im, np.stack([x, y], 1), h * .075, .8)
        for k in range(4):
            s = 1 if k % 2 == 0 else -1; cx = W * (k + .5) / 4; cy = h / 2 - s * h * .02; a = np.linspace(0, 2.6 * np.pi, 90); r = h * .345 * (1 - a / a[-1]) ** .8 + h * .035; px = cx - r * np.cos(a + .35); py = cy + s * r * np.sin(a + .35); stroke(im, np.stack([px, py], 1), np.linspace(h * .075, h * .05, 90), .85); stroke(im, [(px[-1], py[-1]), (px[-1] + 1, py[-1])], h * .17, 1.)
            for t, l, w_, tw in ((14, .30, .13, .9), (26, .27, .12, .95), (38, .22, .10, 1.), (50, .17, .085, 1.)):
                dx, dy = px[t + 1] - px[t], py[t + 1] - py[t]; g = math.atan2(-(dy), dx) + s * tw; leaf(im, px[t], py[t], g, h * l, h * w_, .95, bend=-s * .25)
        for k in range(4): s = 1 if k % 2 == 0 else -1; x0 = W * (k + 1) / 4; [leaf(im, x0, h / 2, math.pi / 2 * -s + d, h * .40, h * .15, .9, bend=d * .4) for d in (-.75, .75, 0.)]
        return np.clip(nd.gaussian_filter(im, h / 200, mode=("nearest", "wrap")), 0, 1)
    return once(("scroll", h), make)


def laurel(h=128):
    """Pairs of leaves along a stem, berries between them. Width = 2 heights, repeats."""
    def make():
        W = h * 2; im = np.zeros((h, W)); stroke(im, [(0, h / 2), (W, h / 2)], h * .06, .7)
        for k in range(4):
            x = W * k / 4
            for s in (1, -1): leaf(im, x, h / 2 + s * h * .02, s * .62, h * .62, h * .25, .95, bend=-s * .16)
            leaf(im, x + h * .05, h / 2, 0, h * .46, h * .17, 1.)
            for s in (1, -1): stroke(im, [(x + h * .52, h / 2 + s * h * .30), (x + h * .521, h / 2 + s * h * .30)], h * .12, .9)
        return np.clip(im, 0, 1)
    return once(("laurel", h), make)


def meander(h=96):
    """The Greek key. Width = 1 height, repeats."""
    def make():
        g = np.array([[1, 1, 1, 1, 1, 1, 1, 1], [0, 0, 0, 0, 0, 0, 0, 0], [1, 1, 1, 1, 1, 1, 1, 0], [1, 0, 0, 0, 0, 0, 1, 0], [1, 0, 1, 1, 1, 0, 1, 0], [1, 0, 1, 0, 0, 0, 1, 0], [1, 0, 1, 1, 1, 1, 1, 0], [1, 0, 0, 0, 0, 0, 0, 0], [1, 1, 1, 1, 1, 1, 1, 1]], float); m = cv2.resize(g, (h, h), interpolation=cv2.INTER_NEAREST); return pillow(np.c_[m, m, m], h * .05, .6, .4)[:, h:2 * h]
    return once(("meander", h), make)


def feathers(w=256, rows=6, cols=6, tip=.55):
    """Feathers or scales in rows, each over the next. Repeats both ways."""
    def make():
        h = w; cw, rh = w / cols, h / rows; im = np.zeros((h, w)); y, x = np.mgrid[0:h, 0:w].astype(float); best = np.zeros((h, w))
        for r in range(rows + 1, -3, -1):
            for c in range(-1, cols + 1):
                cx = (c + .5 + (r % 2) * .5) * cw; top = r * rh; u = (x - cx) / (cw * .54); v = (y - top) / (rh * 1.9); half = np.where(v < tip, 1., np.sqrt(np.clip(1 - ((v - tip) / (1 - tip)) ** 2, 0, 1))); ins = (v > 0) & (v < 1) & (np.abs(u) < half); e = np.minimum(1, (half - np.abs(u)) * 3.2) * np.minimum(1, (1 - v) * 5); vein = 1 - .45 * np.exp(-(u / .07) ** 2) - .14 * (np.sin((v * 1.5 + np.abs(u) * .8) * 34) > .2) * (np.abs(u) > .1); val = (.3 + .5 * v + .2 * e) * np.clip(e * 1.4, .15, 1) * vein; best = np.where(ins, val, best)
        return np.clip(nd.gaussian_filter(best, .6, mode="wrap"), 0, 1)
    return once(("feathers", w, rows, cols, tip), make)


def damask(n=512, kind=0):
    """A figure for brocade that repeats: an open flower in a frame of leaves, every second row shifted by half."""
    def make():
        im = np.zeros((n, n * 2)); W = n * 2
        def flower(cx, cy, k):
            def both(x, y, a, l, w, b=0., h=1.): leaf(im, cx + x * k, cy + y * k, a, l * k, w * k, h, b); leaf(im, cx - x * k, cy + y * k, math.pi - a, l * k, w * k, h, -b)
            for a, l, w, b in ((1.25, .19, .07, .2), (.95, .22, .08, .25), (.62, .23, .08, .3), (.25, .21, .075, .3), (-.15, .17, .065, .25)): both(.02, .06, a, l, w, b)
            leaf(im, cx, cy + .02 * k, math.pi / 2, .25 * k, .10 * k); both(.0, .10, -.9, .20, .06, -.45); both(.0, .18, -.55, .17, .055, -.5); both(0., .10, -1.35, .16, .05, -.2); stroke(im, [(cx, cy + .06 * k), (cx, cy + .42 * k)], .018 * k, .8)
            stroke(im, [(cx, cy + .05 * k), (cx + 1, cy + .05 * k)], .07 * k, 1.)
        for cx, cy in ((n * .5, n * .28), (n * 1.5, n * .28)): flower(cx, cy, n * .95)
        # The frame: two waves that meet and part, with small leaves.
        y = np.linspace(-n * .02, n * 1.02, 200)
        for cx in (0, n, 2 * n - .01):
            for s in (1, -1):
                x = cx + s * (.05 + .16 * (.5 + .5 * np.cos(y / n * 2 * np.pi))) * n; stroke(im, np.stack([x, y], 1), n * .016, .7)
                for i in range(6, 196, 13): leaf(im, x[i], y[i], math.atan2(-(y[i + 1] - y[i]), x[i + 1] - x[i]) + (1 if i % 2 else -1) * .8, n * .075, n * .03, .85)
        a = im[:, :n]; b = np.roll(im[:, :n], n // 2, 0); r = np.zeros((n, n)); half = cv2.resize(a, (n // 2, n // 2), interpolation=cv2.INTER_AREA); r[:n // 2, :n // 2] = half; r[n // 2:, :n // 2] = half; sh = np.roll(half, n // 4, 0); r[:n // 2, n // 2:] = sh; r[n // 2:, n // 2:] = sh; return np.clip(r, 0, 1)
    return once(("damask", n, kind), make)


def sample(im, u, v, repeat=(False, True)):
    """Reads a drawing at u (across, 0..1 from top row to bottom row) and v (along, in units of its width)."""
    h, w = im.shape; y = u * (h - 1); x = v * w; mode = ["grid-wrap" if r else "nearest" for r in repeat]
    if repeat[1]: x = np.mod(x, w); im = np.c_[im, im[:, :2]]
    if repeat[0]: y = np.mod(u * h, h); im = np.r_[im, im[:2]]
    return nd.map_coordinates(im, [np.ravel(y), np.ravel(x)], order=1, mode="nearest").reshape(np.shape(u))


def badge(name, size=.03, depth=.0022, res=None, plate=None, cut=.12):
    """The emblem of a House as a small relief, cut free along its outline: (points, faces, uv, height). plate: "round" or "shield" keeps a ground under it instead (height 0 there)."""
    n = res or 200; im = emblem(name, n); y, x = np.mgrid[0:n, 0:n] / (n - 1.) - .5; h = im; p = np.stack([x * size, -y * size, h * depth], -1)
    if plate:
        s = 1.32; x, y = x * s, y * s; im2 = cv2.resize(im, (int(n / s), int(n / s)), interpolation=cv2.INTER_AREA); h = np.zeros((n, n)); o = (n - im2.shape[0]) // 2; h[o:o + im2.shape[0], o:o + im2.shape[1]] = im2; r = shape(plate, x, y); rim = np.exp(-((r + .035) / .022) ** 2); inside = r < .012; k = h * .8 * (r < -.05); p = np.stack([x * size, -y * size, k * depth + rim * depth * .8 - np.clip(r, -.004, .02) * size * .4 + (-r.clip(-.5, 0)) * size * .10], -1); q = grid(n, n)[:, ::-1]; q = q[inside.ravel()[q].all(1)]; return p.reshape(-1, 3), q, np.stack([x, y], -1).reshape(-1, 2) * size, np.maximum(k, rim).ravel()
    ins = nd.binary_dilation(im > cut, iterations=1); p[..., 2] = np.where(im > cut, p[..., 2], -.0006); q = grid(n, n)[:, ::-1]; q = q[ins.ravel()[q].all(1)]; return p.reshape(-1, 3), q, np.stack([x, y], -1).reshape(-1, 2) * size, h.ravel()


def shape(kind, x, y):
    """Signed distance (roughly) to the edge of a plate one unit wide, negative inside."""
    if kind == "round": return np.hypot(x, y) - .62
    if kind == "triangle": return np.maximum(y - .42, np.abs(x) * .87 - (y + .62) * .5) * .9  # a pyramid
    half = np.where(y < .05, .56, .56 * np.sqrt(np.clip(1 - ((y - .05) / .62) ** 1.9, 0, 1))); return np.maximum(np.abs(x) - half, np.maximum(-y - .58, y - .67))
