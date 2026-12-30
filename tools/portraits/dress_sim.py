"""Lets cloth fall on a body: fall() takes a mesh as arrays, runs the loom (dress_cloth.c) and gives the points back. Results are kept on disk."""
import ctypes, hashlib, time
import numpy as np
import dress_form as D
from dress_form import base

STUFFS = dict(  # softness of the threads along, across the diagonal, and against bending (0 is hard)
    wool=(1e-9, 4e-8, 3e-6), silk=(1e-9, 3e-7, 3e-4), linen=(1e-9, 6e-8, 2e-5), leather=(1e-10, 5e-9, 2e-7), velvet=(1e-9, 8e-8, 8e-6), heavy=(1e-10, 2e-8, 8e-7), soft=(1e-9, 2e-7, 5e-5))


def threads(q, reach=(2, 4)):
    """Edges, diagonals, and the threads against bending: straight on from a point over two and over four edges. The long ones make folds as wide as those of thick cloth."""
    k = 4; n = int(q.max()) + 1; c = lambda i, j: np.stack([q[:, i % k], q[:, j % k]], 1); edge = np.unique(np.sort(np.concatenate([c(i, i + 1) for i in range(k)]), 1), axis=0); dia = np.concatenate([c(0, 2), c(1, 3)])
    # Across an edge i, i+1 lie two quads. Behind i comes the corner i-1 of the one and the corner next to i of the other.
    e = np.concatenate([np.c_[c(i, i + 1), q[:, (i - 1) % k]] for i in range(k)] + [np.c_[c(i + 1, i), q[:, (i + 2) % k]] for i in range(k)]); key = e[:, 0].astype(np.int64) * n + e[:, 1]; o = np.argsort(key, kind="stable"); key, e = key[o], e[o]; two = np.nonzero(key[1:] == key[:-1])[0]
    A, M, B = e[two, 2], e[two, 0], e[two + 1, 2]; calm = np.bincount(edge.ravel(), minlength=n)[M] == 4; A, M, B = A[calm], M[calm], B[calm]; go = np.r_[A.astype(np.int64) * n + M, B.astype(np.int64) * n + M]; to = np.r_[B, A]; o = np.argsort(go); go, to = go[o], to[o]
    def on(a, b): i = np.searchsorted(go, a.astype(np.int64) * n + b).clip(0, len(go) - 1); return np.where((go[i] == a.astype(np.int64) * n + b) & (a >= 0) & (b >= 0), to[i], -1)
    a, b, c_ = np.r_[A, B], np.r_[M, M], np.r_[B, A]; far = {2: np.stack([a, c_], 1)}; last, now = b, c_
    for r in range(3, max(reach) + 1): last, now = now, on(last, now); far[r] = np.stack([a, now], 1)
    return edge, dia, [np.unique(np.sort(far[r][far[r][:, 1] >= 0], 1), axis=0) for r in reach]


def fall(key, p, q, form=None, stuff="wool", steps=80, hold=None, home=None, grow=1., gap=.003, close=0., blur=0., selfgap=0., rest=None, gravity=1., friction=.25, damp=2.5, sub=14, push=None, bend=1., press=1.):
    """p, q: the cloth where it starts. rest: the cloth where its threads have their true length (p if left out). grow: one number, or three for x, y, z, by which the threads are longer than that: more length, more folds.
    form: a Form or (field, Form). hold: 0..1 per point. push: a wind per point in m/s2. press: per point, how much the cloth resists being pushed together: near 0 it is padded and stays smooth, at 1 it breaks into folds."""
    p = np.ascontiguousarray(p, float).copy(); q = np.asarray(q); n = len(p); rest = np.ascontiguousarray(p if rest is None else rest, float).copy(); home = p.copy() if home is None else np.ascontiguousarray(home, float); hold = np.zeros(n) if hold is None else np.ascontiguousarray(hold, float)
    fld = None if form is None else np.ascontiguousarray(form.field(close, blur), np.float32); gap = np.ascontiguousarray(np.broadcast_to(np.asarray(gap, float), n)).copy(); h = hashlib.md5()
    press = np.ascontiguousarray(np.broadcast_to(np.asarray(press, float), n)).copy()
    for a in (p, q, rest, home, hold, gap, press, np.asarray(push if push is not None else 0.)): h.update(np.ascontiguousarray(np.round(np.asarray(a, float), 6)).tobytes())
    if fld is not None: h.update(np.round(fld[::3, ::3, ::3], 4).tobytes())
    h.update(repr((STUFFS[stuff], steps, grow, close, blur, selfgap, gravity, friction, damp, sub, bend)).encode()); f = base.CACHE / f"cloth_{key}_{h.hexdigest()[:12]}.npy"
    if f.exists(): return np.load(f).astype(float)
    t = time.time(); edge, dia, far = threads(q); L = rest * np.broadcast_to(grow, 3); e = np.concatenate([edge, dia, *far]); r = np.linalg.norm(L[e[:, 0]] - L[e[:, 1]], axis=1); s, d, b = STUFFS[stuff]; c = np.concatenate([np.full(len(edge), s), np.full(len(dia), d), np.full(len(far[0]), b * bend), np.full(len(far[1]), b * bend * 4)])
    # The threads are taken in a random order, or the folds would follow the numbering.
    o = np.random.default_rng(3).permutation(len(e)); e = np.ascontiguousarray(e[o], np.int32); r = np.ascontiguousarray(r[o]); c = np.ascontiguousarray(c[o]); pr = np.ascontiguousarray(press[e].mean(1)); P = lambda a: None if a is None else a.ctypes.data_as(ctypes.c_void_p); D_ = ctypes.c_double
    dim = np.array(form.n if form is not None else [2, 2, 2], np.int32); lo = np.array(form.lo if form is not None else [0, 0, 0], float); pu = None if push is None else np.ascontiguousarray(push, float).copy()
    D.loom().fall(n, P(p), P(home), P(hold), len(e), P(e), P(r), P(c), P(pr), P(fld), P(dim), P(lo), D_(D.Form.H), P(gap), D_(friction), D_(0), D_(0), D_(-9.81 * gravity), steps, sub, D_(damp), D_(selfgap), P(rest), P(pu))
    np.save(f, p.astype("f")); print(f"cloth {key}: {n} points, {time.time() - t:.0f}s, moved {np.linalg.norm(p - home, axis=1).mean() * 1000:.1f} mm", flush=True); return p
