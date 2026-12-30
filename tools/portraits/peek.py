"""A quick look without Cycles, about a second per face: flat paint, one lamp, for judging shapes, moods and folds. python peek.py out.png name[:mood] ..."""
import sys, numpy as np, cv2, bpy
import base, head, skin, eyes

def draw(img, P, F, C, px, x0, z1, zb=None):
    """Back to front, quads as polygons."""
    a = np.cross(P[F[:, 2]] - P[F[:, 0]], P[F[:, 3]] - P[F[:, 1]]); front = a[:, 1] < 0; F, C = F[front], C[front]; o = np.argsort(-P[F][:, :, 1].mean(1)); q = np.stack([(P[F][:, :, 0] - x0) * px, (z1 - P[F][:, :, 2]) * px], -1)[o]; q = np.round(q * 16).astype(np.int32); C = C[o]
    for i in range(len(q)): cv2.fillConvexPoly(img, q[i], C[i].tolist(), cv2.LINE_8, 4)

def face(p, mood="loyal", px=2300, clay=False):
    bpy.ops.wm.read_factory_settings(use_empty=True); h = head.build(p, mood); head.pose(h); x0, x1, z0, z1 = -.125, .125, 1.46, 1.76; img = np.full((int((z1 - z0) * px), int((x1 - x0) * px), 3), 38, "u1"); V, FF, CC = [], [], []; k = 0
    L = np.array([-.52, -.62, .62]); L /= np.linalg.norm(L); R = np.array([.75, .35, .5]); R /= np.linalg.norm(R)
    for o in h.objs:
        if o.type != "MESH" or o.name.startswith(("tears", "line", "stud")): continue
        me = o.data; P = np.empty(len(me.vertices) * 3, "f"); me.vertices.foreach_get("co", P); P = P.reshape(-1, 3).astype(float); F = np.empty(len(me.polygons) * 4, "i"); me.polygons.foreach_get("vertices", F); F = F.reshape(-1, 4); c = np.empty(len(P) * 4, "f"); me.attributes["col"].data.foreach_get("color", c); c = c.reshape(-1, 4)[:, :3]
        import finemesh; N = finemesh.normals(P, F); lit = .10 + 1.15 * np.clip(N @ L, 0, 1) + .35 * np.clip(N @ R, 0, 1) ** 2
        if o.name == "skin" and h.sheet is not None:
            q = skin.Sheet.uv(h.map.R); t = lambda im: im[np.clip(((1 - q[:, 1]) * skin.Sheet.H).astype(int), 0, skin.Sheet.H - 1), np.clip((q[:, 0] * skin.Sheet.W).astype(int), 0, skin.Sheet.W - 1)][:, None]; ia = t(h.sheet.a) * p.ink_alpha; c = c * (1 - ia) + skin.lin(p.ink_color) * ia + (t(h.sheet.glow) * skin.lin(p.ink_glow) if p.ink_glow else 0)
        c = np.full_like(c, .42) if clay and o.name == "skin" else c; c = np.clip(c * lit[:, None], 0, 1) ** (1 / 2.2) * 255; V.append(P); FF.append(F + k); CC.append(c[F].mean(1)); k += len(P)
    draw(img, np.concatenate(V), np.concatenate(FF), np.concatenate(CC)[:, ::-1], px, x0, z1)
    for o in h.objs:
        if o.type == "CURVES":
            n = len(o.data.points); a = np.empty(n * 3, "f"); o.data.position_data.foreach_get("vector", a); a = a.reshape(len(o.data.curves), -1, 3); q = np.stack([(a[..., 0] - x0) * px, (z1 - a[..., 2]) * px], -1); cv2.polylines(img, list(np.round(q * 16).astype(np.int32)), False, (np.array(p.brow_color)[::-1] ** .45 * 150).tolist() if "brow" in o.name else (15, 18, 25), 1, cv2.LINE_AA, 4)
    return img

if __name__ == "__main__":
    import people
    out, *names = sys.argv[1:]; clay = "clay" in names; names = [n for n in names if n != "clay"]; ims = []
    for n in names: w, _, mo = n.partition(":"); ims.append(face(people.get(w), mo or "loyal", clay=clay, px=2300 if len(names) < 5 else 1100))
    n = 6 if len(ims) > 6 else len(ims); ims += [ims[0] * 0] * (-len(ims) % n); im = np.vstack([np.hstack(ims[i:i + n]) for i in range(0, len(ims), n)]); cv2.imwrite(out, im)
