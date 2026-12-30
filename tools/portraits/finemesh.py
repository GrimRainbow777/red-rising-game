"""A fine skin over the coarse base mesh. Catmull-Clark as a sparse matrix, so that any value per vertex (places, rest places, masks) goes from coarse to fine by one product."""
import os
import numpy as np, scipy.sparse as sp
import base

def _cc(F, n):
    """One step of Catmull-Clark for quads: matrix (new x old) and the new quads. The old vertices stay first."""
    nf = len(F); E = np.sort(np.stack([F, np.roll(F, -1, 1)], -1).reshape(-1, 2), 1); U, inv, cnt = np.unique(E, axis=0, return_inverse=True, return_counts=True); inv = inv.reshape(-1); ne = len(U)
    fi = np.repeat(np.arange(nf), 4); FP = sp.csr_matrix((np.full(nf * 4, .25), (fi, F.ravel())), (nf, n))
    MID = sp.csr_matrix((np.full(ne * 2, .5), (np.repeat(np.arange(ne), 2), U.ravel())), (ne, n)); EF = sp.csr_matrix((np.ones(nf * 4), (inv, fi)), (ne, nf))
    rim = cnt != 2; w = np.where(rim, 1., .5); EP = sp.diags(w) @ MID + sp.diags(np.where(rim, 0, .25)) @ EF @ FP
    VF = sp.csr_matrix((np.ones(nf * 4), (F.ravel(), fi)), (n, nf)); k = np.maximum(np.asarray(VF.sum(1)).ravel(), 1); VE = sp.csr_matrix((np.ones(ne * 2), (U.ravel(), np.repeat(np.arange(ne), 2))), (n, ne)); m = np.maximum(np.asarray(VE.sum(1)).ravel(), 1)
    edge = np.zeros(n, bool); edge[U[rim].ravel()] = True; VR = VE @ sp.diags(rim.astype(float)); r = np.maximum(np.asarray(VR.sum(1)).ravel(), 1)
    inner = sp.diags(1 / k) @ (sp.diags(1 / k) @ VF @ FP) + sp.diags(2 / k) @ (sp.diags(1 / m) @ VE @ MID) + sp.diags((k - 3) / k); outer = sp.diags(np.full(n, .5)) + sp.diags(.5 / r) @ VR @ MID
    VP = sp.diags((~edge).astype(float)) @ inner + sp.diags(edge.astype(float)) @ outer; e = inv.reshape(nf, 4) + n; c = (np.arange(nf) + n + ne)[:, None]
    new = np.concatenate([np.stack([F[:, i], e[:, i], c[:, 0], e[:, i - 1]], 1) for i in range(4)]); return sp.vstack([VP, EP, FP]).tocsr(), new

class Fine:
    """M @ coarse = fine, F the fine quads, for the part of the body that a portrait shows."""
    def __init__(s, level=3, low=.31, wide=.29):
        f = base.CACHE / f"fine_{level}_{low}_{wide}"; V, F, _, _ = base.raw()
        if f.with_suffix(".npz").exists(): s.M = sp.load_npz(f.with_suffix(".npz")); s.F = np.load(f.with_suffix(".npy"))
        else:
            c = V[F]; keep = (c[..., 2].min(1) > low) & (abs(c[..., 0]).max(1) < wide); F = F[keep]; used = np.unique(F); s.M = sp.csr_matrix((np.ones(len(used)), (np.arange(len(used)), used)), (len(used), base.BODY)); re = np.full(base.BODY, -1); re[used] = np.arange(len(used)); F = re[F]
            for _ in range(level): m, F = _cc(F, s.M.shape[0]); s.M = (m @ s.M).tocsr()
            s.F = F; t = f.with_name(f.name + f".{os.getpid()}.npz"); sp.save_npz(t, s.M); os.replace(t, f.with_suffix(".npz")); t = f.with_name(f.name + f".{os.getpid()}.npy"); np.save(t, F); os.replace(t, f.with_suffix(".npy"))
        s.F = s.F[~s._hidden()]
        s.rest = s.M @ V[:base.BODY]                     # the place on the bare base mesh: the address of a spot of skin, the same for every person and mood
    def _hidden(s):
        """Faces inside the mouth and behind the eyeballs: nobody sees them, and light that wanders under the skin would get lost there and leave the lips green."""
        import cv2
        V, F, U, _ = base.raw(); img = cv2.imread(str(base.MPFB / "textures/mpfb_inside-mouth.jpg"), 0); u = U.mean(1); hole = img[np.clip(((1 - u[:, 1]) * 2047).astype(int), 0, 2047), np.clip((u[:, 0] * 2047).astype(int), 0, 2047)] > 128
        w = np.zeros(base.BODY); w[np.unique(F[hole])] = 1; w[np.unique(F[~hole])] = 0
        near = [set() for _ in range(base.BODY)]
        for f in F:
            for a in f: near[a].update(f)
        for t in ((.0308, -.1085, .7284), (-.0308, -.1085, .7284)):
            i = np.where(np.linalg.norm(V[:base.BODY] - np.array(t), axis=1) < .014)[0]; seen = {int(i[V[i, 1].argmax()])}
            for _ in range(10): seen |= set().union(*(near[a] for a in seen))
            w[list(seen)] = 1
        return (s.M @ w)[s.F].min(1) > .6
    def __call__(s, a): return s.M @ np.asarray(a)[:base.BODY]

def normals(co, F):
    a = np.cross(co[F[:, 2]] - co[F[:, 0]], co[F[:, 3]] - co[F[:, 1]]); n = np.zeros_like(co)
    for k in range(3): n[:, k] = np.bincount(F.ravel(), np.repeat(a[:, k], 4), len(co))
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)

if __name__ == "__main__":
    import time
    for l in (2, 3): t = time.time(); f = Fine(l); print(l, f.M.shape, len(f.F), round(time.time() - t, 2)); t = time.time(); f = Fine(l); print("again", round(time.time() - t, 2)); print(np.linalg.norm(normals(f.rest, f.F), axis=1).min())
