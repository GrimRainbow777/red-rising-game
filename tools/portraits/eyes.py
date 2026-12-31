"""Eyes that look back: a wet white ball, a colored disc sunk under a bulging clear window, a line of tears on the lower lid, lashes and brows as single hairs."""
import bpy, numpy as np
import base, skin
from skin import Noise, lin, smooth

UP_IN = [14762, 14761, 14760, 14743, 14742, 14744, 14745, 14746, 14747]; UP_ROOT = [14773, 14774, 14775, 14794, 14795, 14791, 14790, 14789, 14788]       # rows of the lash cards of base.obj: on the eyeball, on the edge of the lid
LOW_IN = [14759, 14793, 14758, 14757, 14756, 14755, 14754, 14753, 14752, 14751]; LOW_ROOT = [14776, 14767, 14777, 14778, 14779, 14780, 14781, 14782, 14783, 14784]
UP_TIP = [14806, 14809, 14809, 14816, 14817, 14815, 14814, 14813, 14812]; LOW_TIP = [14830, 14830, 14834, 14835, 14836, 14837, 14838, 14839, 14840, 14841]

_twin = {}
def side(ids, s):
    """The same helper vertices for the right eye."""
    if s == "l": return ids
    if not _twin: V = base.raw()[0]; a = np.arange(14598, 14992); _twin.update({i: a[np.linalg.norm(V[a] - V[i] * [-1, 1, 1], axis=1).argmin()] for i in range(14598, 14992)})
    return [_twin[i] for i in ids]

def resample(p, n):
    from scipy.interpolate import CubicSpline
    return CubicSpline(np.linspace(0, 1, len(p)), p)(np.linspace(0, 1, n))

def ball(co, s): e = co[base.group(f"helper-{s}-eye")]; return (e.min(0) + e.max(0)) / 2, float((e.max(0) - e.min(0)).mean() / 2)

def material(name, **kw):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    for k, v in kw.items(): b.inputs[k.replace("_", " ")].default_value = v
    return m, m.node_tree, b

def attr(nt, name, out="Color"): n = nt.nodes.new("ShaderNodeAttribute"); n.attribute_name = name; return n.outputs[out]

def set_attr(me, name, a):
    a = np.asarray(a, "f")
    if a.ndim == 1: me.attributes.new(name, "FLOAT", "POINT").data.foreach_set("value", a)
    elif a.shape[1] == 3 and name.startswith("v"): me.attributes.new(name, "FLOAT_VECTOR", "POINT").data.foreach_set("vector", a.ravel())
    else: me.attributes.new(name, "FLOAT_COLOR", "POINT").data.foreach_set("color", np.c_[a, np.ones(len(a), "f")].ravel())

def cap(n_ring, n_seg, angles):
    """Quads of a dome around -Y: rings at the given angles."""
    a = np.arange(n_seg) * 2 * np.pi / n_seg; d = np.stack([np.sin(angles)[:, None] * np.sin(a), np.repeat(-np.cos(angles)[:, None], n_seg, 1), np.sin(angles)[:, None] * np.cos(a)], -1).reshape(-1, 3); i = np.arange(n_seg); j = np.roll(i, -1)
    F = np.concatenate([np.stack([k * n_seg + i, k * n_seg + j, (k + 1) * n_seg + j, (k + 1) * n_seg + i], 1) for k in range(n_ring - 1)]); return d, F, np.repeat(angles, n_seg), np.tile(a, n_ring)

IRIS = 7.25     # radius of the colored disc in mm, a little more than life so that the Color reads in a small picture

def close3(P, q):
    from scipy.spatial import cKDTree
    return cKDTree(q).query(P)[0]

def eye(co, s, p, look, seed=0, pupil=.36):
    """The ball for one side. look = direction in the space of the head (unit vector), p.iris = (inner, outer, rim) as #hex."""
    c, r = ball(co, s); R = r * 1000; ti = np.arcsin(IRIS / R); th = np.r_[np.linspace(.004, ti, 56), np.linspace(ti * 1.03, 1.75, 44)]; d, F, T, A = cap(len(th), 220, th); q = T / ti; inside = q <= 1.0001
    # the disc: a shallow bowl behind the window, deepest at the hole
    rad = np.full(len(T), R); y = np.where(inside, R * np.cos(ti) - .35 - .55 * (1 - q) * 1.2, R * np.cos(T)); P = np.stack([np.where(inside, np.sin(ti) * R * q, R * np.sin(T)) * np.sin(A), -y, np.where(inside, np.sin(ti) * R * q, R * np.sin(T)) * np.cos(A)], 1)
    # fibers: thin rays that part and meet, brighter around the hole, dark at the border
    r0 = np.random.default_rng(seed + (0 if s == "l" else 1)); inner, outer, rim = (lin(h) for h in p.iris[:3]); k = np.stack([np.cos(A) * 6, np.sin(A) * 6, q * .9], 1); fib = Noise.at(k * 8, 9, seed + 41) * .5 + Noise.at(k * [22, 22, 3], 9, seed + 42) * .42 + Noise.at(k * [46, 46, 4], 9, seed + 43) * .25
    zone = smooth(.38, .95, q + .06 * Noise.at(k * 6, 9, seed + 44)); col = (inner * (1 - zone[:, None]) + outer * zone[:, None]) * p.bright * float(np.interp(lin(p.skin) @ [.3, .59, .11], [.08, .45], [.42, .62])); col = col * np.clip(1 + .70 * fib, .2, 2.4)[:, None]; collar = np.exp(-((q - .52 - .03 * Noise.at(k * 9, 9, seed + 45)) / .07) ** 2); col = col * (1 + .45 * collar[:, None])
    if len(p.iris) > 3: b = .97 * np.exp(-((q - .81 - .03 * Noise.at(k * 7, 9, seed + 49)) / .13) ** 2)[:, None]; col = col * (1 - b) + lin(p.iris[3]) * np.clip(1 + .5 * fib, .4, 1.8)[:, None] * b      # a ring of a second color
    # light falls in from above and wakes the lower half of the disc, the upper half lies under the lid
    lamp = np.interp(np.cos(A) * q, [-1, -.2, .35, 1], [1.0, .92, .60, .32]) * (1 + .12 * np.cos(A - np.pi * .8) * q); col = col * lamp[:, None]; dark = smooth(.86 if len(p.iris) > 3 else .70, .98, q); col = col * (1 - dark[:, None] * .88) + rim * .25 * dark[:, None] * .88; hole = 1 - smooth(pupil * .93, pupil * 1.05, q + .012 * Noise.at(k * 16, 9, seed + 46)); col = col * (1 - hole[:, None]) + .002 * hole[:, None]
    # the white: never white. Yellowish and red towards the corners, thin veins, a soft gray border around the disc
    D = d * 15; ves = np.maximum(Noise.at(D * [1, 1, 2.6], 4, seed + 47), 0) * .5 + np.maximum(1 - abs(Noise.at(D * [.7, 1, 2.2], 5, seed + 48)) * 7, 0); far = smooth(ti * 1.2, 1.15, T); w = np.array([.66, .63, .59]) * float(np.interp(lin(p.skin) @ [.3, .59, .11], [.08, .35], [.80, 1.])) * (1 - .10 * far[:, None]); w = w * (1 - np.clip(ves * far * (.35 + .6 * p.tired), 0, 1)[:, None] * [.10, .42, .42]); edge = 1 - smooth(1.0, 1.16, q); w = w * (1 - edge[:, None] * .6) + np.array([.10, .10, .10]) * edge[:, None] * .6
    if p.eyewhite: w = w * 0 + lin(p.eyewhite)
    col = np.where(inside[:, None], col, w); rough = np.where(inside, .4, .16); M = facing(look); W = (P / 1000) @ M.T + c; lid = close3(W, resample(co[side(UP_IN, s)], 80)) * 1000; col = col * (1 - (.66 * np.exp(-(lid / 1.9) ** 2) + .14 * np.exp(-(lid / 5) ** 2)))[:, None]      # the lid throws its shade on the ball
    o = base.mesh(f"eye_{s}", W, F); set_attr(o.data, "col", np.clip(col, 0, .95)); set_attr(o.data, "shine", np.where(inside, p.glint, 0.)); set_attr(o.data, "lit", np.where(inside, 1. - hole, 0.) * (1 - .8 * dark))
    m, nt, b = material("eye", Roughness=.3); L = nt.links; L.new(attr(nt, "col"), b.inputs["Base Color"]); L.new(attr(nt, "col"), b.inputs["Emission Color"]); mu = nt.nodes.new("ShaderNodeMath"); mu.operation = "MULTIPLY"; L.new(attr(nt, "lit", "Fac"), mu.inputs[0]); mu.inputs[1].default_value = p.glow; L.new(mu.outputs[0], b.inputs["Emission Strength"]); L.new(attr(nt, "shine", "Fac"), b.inputs["Metallic"]); b.inputs["Subsurface Weight"].default_value = .0; b.inputs["Specular IOR Level"].default_value = .2; o.data.materials.append(m)
    # the clear window over it and the film of tears over everything: only a reflection, light goes through untouched
    tw = np.r_[np.linspace(.004, ti * 1.25, 30), np.linspace(ti * 1.3, 1.75, 30)]; d, F, T, A = cap(len(tw), 96, tw); q = T / (ti * 1.12); h = R + .09 + 1.25 * np.maximum(0, 1 - q ** 2) ** 1.25; g = base.mesh(f"tears_{s}", d * h[:, None] / 1000 @ M.T + c, F); g.data.materials.append(clear()); g.visible_shadow = False
    return [o, g]

def sparks(h, bend):
    """Where the window of the studio stands in the eyes, as a painter sets it with the last touch: [(place in the world, size, strength)] on the wet film, high on the side of the light and only where no lid hides it."""
    out = []; s = bpy.context.scene; cam = np.array(s.camera.location); dg = bpy.context.evaluated_depsgraph_get()
    def free(q): v = q - cam; L = np.linalg.norm(v); hit, at, _, _, o, _ = s.ray_cast(dg, s.camera.location, v / L); return not hit or o.name.startswith(("tears", "eye", "lash", "line")) or (np.array(at) - cam) @ v / L > L
    for t in "lr":
        c, r = ball(h.co, t); M = facing(h.look[t])
        def on(x, z): a = np.array([x, 0, z]) * IRIS / 1000; a[1] = -np.sqrt((r + .0011) ** 2 - a[0] ** 2 - a[2] ** 2); return bend((M @ a + c)[None], h.move)[0]
        for x, z, big in ((-.38, .44, 1.), (-.42, .28, .95), (-.44, .12, .85), (-.42, -.04, .75), (-.38, -.20, .65)):
            if free(on(x, z)) and free(on(x, z + .17)): out.append((on(x, z), big, 1. if t == "r" else .9)); break
    return out

def clear():
    """Reflects like water, otherwise not there. Cheaper and calmer than true glass."""
    if "clear" in bpy.data.materials: return bpy.data.materials["clear"]
    m = bpy.data.materials.new("clear"); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new("ShaderNodeOutputMaterial"); x = nt.nodes.new("ShaderNodeMixShader"); f = nt.nodes.new("ShaderNodeFresnel"); f.inputs[0].default_value = 1.42; t = nt.nodes.new("ShaderNodeBsdfTransparent"); g = nt.nodes.new("ShaderNodeBsdfGlossy"); g.inputs["Roughness"].default_value = .035
    nt.links.new(f.outputs[0], x.inputs[0]); nt.links.new(t.outputs[0], x.inputs[1]); nt.links.new(g.outputs[0], x.inputs[2]); nt.links.new(x.outputs[0], o.inputs[0]); return m

def facing(look):
    """Rotation that turns -Y towards look and keeps the top up."""
    y = -np.asarray(look, float); y /= np.linalg.norm(y); x = np.cross(y, [0, 0, 1]); x /= np.linalg.norm(x); return np.stack([x, y, np.cross(x, y)], 1)

def tearline(co, s, mm=.42):
    """The thread of water where the lower lid touches the eye. It catches the light and joins both."""
    c, r = ball(co, s); a = resample(co[side(LOW_IN, s)], 40); b = resample(co[side(LOW_ROOT, s)], 40); mid = a * .72 + b * .28; mid = c + (mid - c) * ((r + .00022) / np.linalg.norm(mid - c, axis=1))[:, None] * 1.0; return tube(f"line_{s}", mid[2:-1], mm / 1000 * np.sin(np.linspace(.35, np.pi - .35, 37)) ** .5, clear())

def tube(name, p, r, mat, n=8):
    t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); u = np.cross(t, [0, 0, 1.]); u /= np.linalg.norm(u, axis=1, keepdims=True); v = np.cross(t, u); a = np.arange(n) * 2 * np.pi / n
    P = (p[:, None] + (np.cos(a)[None, :, None] * u[:, None] + np.sin(a)[None, :, None] * v[:, None]) * np.broadcast_to(r, len(p))[:, None, None]).reshape(-1, 3); i = np.arange(n); j = np.roll(i, -1); F = np.concatenate([np.stack([k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i], 1) for k in range(len(p) - 1)]); o = base.mesh(name, P, F); o.data.materials.append(mat); return o

# ------------------------------------------------------------ hairs

def strands(name, P, radius, mat):
    """P (hairs, points, 3) in meters, radius (hairs, points) or one number in meters."""
    n, k, _ = P.shape; cu = bpy.data.hair_curves.new(name); cu.add_curves([k] * n); cu.position_data.foreach_set("vector", np.asarray(P, "f").ravel()); a = cu.attributes.get("radius") or cu.attributes.new("radius", "FLOAT", "POINT"); a.data.foreach_set("value", np.broadcast_to(np.asarray(radius, "f"), (n, k)).ravel()); o = bpy.data.objects.new(name, cu); bpy.context.scene.collection.objects.link(o); cu.materials.append(mat); return o

def hair_mat(name, color, rough=.42, vary=.25):
    """Hair from a plain color (linear)."""
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new("ShaderNodeOutputMaterial"); h = nt.nodes.new("ShaderNodeBsdfHairPrincipled"); h.parametrization = "COLOR"; h.inputs["Color"].default_value = (*color, 1); h.inputs["Roughness"].default_value = rough; h.inputs["Radial Roughness"].default_value = .5; h.inputs["Random Roughness"].default_value = .2
    try: h.inputs["Random Color"].default_value = vary
    except KeyError: pass
    nt.links.new(h.outputs[0], o.inputs[0]); return m

def lashes(co, s, p, seed=0):
    """Upper and lower lashes, each hair leaves the edge of the lid and curls away from the eye."""
    r = np.random.default_rng(seed + (3 if s == "l" else 4)); c, _ = ball(co, s); out = []
    for ins, root, tip, n, length, bend in ((UP_IN, UP_ROOT, UP_TIP, 110, p.lash * (8.6 if not p.male else 6.2), 1), (LOW_IN, LOW_ROOT, LOW_TIP, 48, p.lash * (3.6 if not p.male else 3.0), -1)):
        a, b, t = (resample(co[side(i, s)], n) for i in (ins, root, tip)); u = np.linspace(0, 1, n); b = b * .92 + a * .08; d = t - b; d /= np.linalg.norm(d, axis=1, keepdims=True); d[:, 2] -= .30 * bend; along = np.gradient(b, axis=0); along /= np.linalg.norm(along, axis=1, keepdims=True); d += along * (.15 + .5 * u[:, None]) + r.normal(0, .10, d.shape); d /= np.linalg.norm(d, axis=1, keepdims=True)
        L = length / 1000 * (.45 + .55 * np.sin(np.pi * np.clip(u * .85 + .12, 0, 1)) ** .8) * r.uniform(.72, 1.08, n); k = np.linspace(0, 1, 7)[None, :, None]; P = b[:, None] + d[:, None] * L[:, None, None] * k + np.array([0, -.10, .62 * bend]) * (L[:, None, None] * k ** 2.1); out.append(P[r.random(n) < (.97 if bend > 0 else .8)])
    k = np.linspace(1, .12, 7); m = hair_mat("lash", p.lash_color); return [strands(f"lash{i}_{s}", P, ((.000085 if p.male else .000135) if i == 0 else .000050) * k, m) for i, P in enumerate(out)]

BROW = [(8.5, 744.2), (19, 747), (31, 749.8), (42, 749.6), (54, 742.5)]     # middle of the brow from the nose outwards, on the bare base mesh
def brow_line(p):
    """The middle of the brow as a spline over 0..1 and its half width there, in mm."""
    from scipy.interpolate import CubicSpline
    b = np.array(BROW, float)
    if p.brow_form: b[:, 1] = p.brow_form
    else: b[:, 1] += np.array([-.5, .2, 1.6, 2.4, -.5]) * 2 * (p.arch - .5)
    b[:, 1] += p.brow_z; w = p.brow_wide * (1.32 if p.male else 1.28); return CubicSpline(np.linspace(0, 1, 5), b), lambda u: np.interp(u, [0, .12, .5, .8, 1], [1.9, 3.0, 2.8, 1.8, .7]) * w

def brow_shade(m, p):
    """The skin under the brow is darker, so that the hairs stand on something: weight for every fine vertex."""
    from scipy.spatial import cKDTree
    if p.brow < .05: return None
    C, half = brow_line(p); u = np.linspace(.02, .97, 120); q = m.R[:, [0, 2]] * [1, 1]; q[:, 1] -= np.sign(q[:, 0]) * p.brow_up / 2; q[:, 0] = np.abs(q[:, 0]); d, i = cKDTree(C(u)).query(q, distance_upper_bound=12); i = np.minimum(i, 119); return np.where(np.isfinite(d) & (m.R[:, 1] < -60), .30 * min(1, p.brow) * np.interp(u[i], [0, .2, .8, 1], [.5, 1, .9, .4]) * np.exp(-(np.minimum(d, 99) / (half(u)[i] * 1.25)) ** 2), 0.)

def brows(m, co, nor, p, seed=0):
    """co, nor: the shaped fine mesh. Hairs stand up at the nose, lie down along the arch and thin out at the end."""
    r = np.random.default_rng(seed + 7); objs = []; n = int(520 * p.brow)
    if n < 5: return []
    C, wide = brow_line(p); mat = hair_mat("brow", p.brow_color, .5)
    for f in (1, -1):
        u = r.beta(1.05, 1.25, 2 * n); u = np.sort(u[r.random(2 * n) < .30 + .40 * np.clip(.5 + .5 * Noise.at(np.c_[u * 60, u * 0, u * 0 + f], 9, seed + 71), 0, 1) * np.interp(u, [0, .12, .75, 1], [.55, 1, .9, .6])]); u = u[np.sort(r.permutation(len(u))[:n])] if len(u) > n else u; m_ = n; n = len(u); v = r.normal(0, .50, n); v = np.where(np.abs(v) > 1.25, v * .4, v); half = wide(u); at = C(u) + [0, f * p.brow_up / 2]; t = C(u, 1); t /= np.linalg.norm(t, axis=1, keepdims=True); nn = np.stack([-t[:, 1], t[:, 0]], 1)
        root = at + nn * (v * half)[:, None] + r.normal(0, .55, (n, 2)) * [1, .6]; up = np.interp(u, [0, .15, .4, .7, 1], [1.15, .75, .42, .16, .02]) - .42 * v * np.interp(u, [0, .3, 1], [.2, 1, 1]) + r.normal(0, .20, n); L = np.interp(u, [0, .2, .6, 1], [6, 8.2, 8, 5]) * r.uniform(.65, 1.1, n) * p.brow_long; k = np.linspace(0, 1, 6)
        ang = up[:, None] * (1 - .55 * k[None]); dxz = np.cos(ang)[..., None] * t[:, None] + np.sin(ang)[..., None] * nn[:, None]; path = root[:, None] + np.cumsum(np.concatenate([np.zeros((n, 1, 2)), dxz[:, 1:] * (L / 5)[:, None, None]], 1), 1); i, w = m.at(path.reshape(-1, 2)); i = np.where(f < 0, flip_index(m)[i], i) if f < 0 else i
        h = (np.array([0, .30, .55, .72, .82, .85]) * r.uniform(.6, 1.7, n)[:, None] * p.brow_lift).ravel() / 1000 + .00004; P = (co[i] * w[..., None]).sum(1) + (nor[i] * w[..., None]).sum(1) * h[:, None]; objs.append(strands(f"brow_{'l' if f > 0 else 'r'}", P.reshape(n, 6, 3), np.where(r.random(n) < .3, .00011, .000060)[:, None] * np.array([1, 1, .95, .8, .5, .15]), mat)); n = m_
    return objs

def flip_index(m):
    """fine vertex -> its twin on the other side"""
    if not hasattr(m, "_twin"): from scipy.spatial import cKDTree; m._twin = cKDTree(m.R).query(m.R * [-1, 1, 1])[1]
    return m._twin
