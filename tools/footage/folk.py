"""The people of the game for the pictures that Blender renders: reads assets/city/people.glb and bends the limbs as town_figure.gdshader does.

stand(figure, x, y, z, yaw, paint, pose, own) puts somebody there. x to the right, y away from the camera, z up, yaw in degrees: 0 looks at the camera. paint is the color of the clothes, own (0 to 1) tells two people apart.
Those with the same figure, paint, pose and own share one body, so that a full hall costs little.
"""
import json, math, pathlib, struct
import bpy, numpy as np
from mathutils import Matrix

ROOT = pathlib.Path(__file__).resolve().parents[2]; CLOTH, SECOND, SKIN, HAIR, METAL, PLAIN, GLOW, FACE, SIGIL, LEATHER, SILK, OWNER, VISOR, BOOT, LACQUER = range(15)
A = lambda *rows: np.array([[float(x) for x in r.split()] for r in rows])
EYES = A(".80 .50 .07", ".50 .56 .62", ".70 .72 .76", ".52 .20 .05", ".04 .32 .95", ".72 .60 .08", ".06 .50 .12", ".42 .12 .70", ".85 .28 .03", ".24 .27 .30", ".16 .07 .03", ".004 .004 .004", ".85 .25 .42", ".34 .05 .025")
HAIRS = A(".62 .36 .05", ".45 .48 .52", ".75 .72 .66", ".20 .05 .015", ".28 .32 .38", ".45 .24 .05", ".03 .045 .02", ".07 .03 .10", ".36 .08 .012", ".10 .10 .095", ".045 .02 .01", ".72 .70 .66", ".55 .25 .18", ".36 .055 .016")
MARK = A(".95 .65 .15", ".80 .84 .88", ".95 .95 .95", ".72 .33 .15", ".10 .35 .95", ".90 .75 .12", ".10 .60 .18", ".45 .15 .75", ".95 .35 .05", ".42 .45 .48", ".25 .12 .05", ".03 .03 .03", ".95 .40 .55", ".75 .06 .03")
PLAINS = A(".42 .36 .27", ".09 .055 .035", ".10 .11 .12", ".025 .025 .03", ".09 .09 .045", ".04 .055 .10", ".24 .15 .08")
OWN = np.array([.9, .62, .16]) ** 2.2     # the metal of the House

# Legs: hip forward, knee bent, foot tilted. Arms: forward, outward, elbow bent, lower arm turned in. Spine: lean, twist, look, nod. Then how far the hips sink, and whether both hands hold a rifle.
P = lambda ll=(.03, .05, 0), lr=(-.02, .04, 0), al=(.04, .10, .22, .10), ar=(.02, .10, .22, .10), sp=(0, 0, 0, 0), drop=0, holds=0: (ll, lr, al, ar, sp, drop, holds)
KL = dict(ll=(1.42, 1.50, 0), lr=(-.04, 1.60, .9), drop=.435); SIT = dict(ll=(1.50, 1.55, 0), lr=(1.46, 1.52, 0), al=(.35, .10, .95, .30), ar=(.38, .10, 1.0, .35))
POSES = {
    "stands": P(), "waits": P(al=(-.38, .12, .62, .95), ar=(-.38, .12, .62, .95), sp=(-.02, 0, .15, 0)), "guards": P(al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), holds=1), "halberd": P(ar=(.10, .10, 0, 0)),
    "kneels": P(**KL, al=(.55, .06, .95, .35), ar=(-.10, .12, .35, 0), sp=(.16, 0, 0, .34)), "vows": P(**KL, al=(.55, .06, .95, .35), ar=(.30, .10, 1.95, 1.15), sp=(.10, 0, 0, .10)), "looks": P(**KL, al=(.55, .06, .95, .35), ar=(-.10, .12, .35, 0), sp=(.02, 0, 0, -.12)),
    "hails": P(ar=(2.75, .16, .12, 0), sp=(-.06, 0, 0, -.16)), "speaks": P(al=(-.10, .30, .9, .8), ar=(.95, .30, .75, .05), sp=(.04, .10, .1, -.06)), "calls": P(al=(1.05, .65, .45, .0), ar=(1.05, .65, .45, .0), sp=(-.03, 0, 0, -.10)), "fist": P(ar=(.30, .10, 1.95, 1.15), sp=(0, 0, 0, .06)),
    "cheers": P(ar=(2.55, .12, .55, .2), sp=(-.02, 0, 0, -.12)), "raises": P(al=(2.4, .15, .7, .2), ar=(2.5, .12, .55, .2), sp=(-.04, 0, 0, -.12)), "talks": P(ar=(.35, .12, 1.25, .35), al=(-.15, .40, 1.3, .9), sp=(.02, .1, .3, 0)),
    "offers": P(al=(.85, .04, .75, .10), ar=(.85, .04, .75, .10), sp=(.06, 0, 0, .10)), "takes": P(ar=(.95, .04, .50, .05), al=(.05, .10, .30, .1), sp=(.08, -.08, 0, .12)), "bears": P(al=(.55, .04, 1.15, .38), ar=(.55, .04, 1.15, .38), sp=(.02, 0, 0, .18)),
    "hands": P(al=(.15, .02, 1.05, .45), ar=(.15, .02, 1.05, .45), sp=(.05, 0, 0, .14)),
    "sits": P(**SIT, sp=(.06, 0, 0, .06)), "sits_l": P(**SIT, sp=(.10, .12, .45, .05)), "sits_r": P(**SIT, sp=(-.04, -.1, -.45, -.04)), "sits_up": P(ll=(1.5, 1.5, 0), lr=(1.5, 1.45, 0), al=(.30, .10, 1.0, .75), ar=(.62, .10, 1.75, .5), sp=(.12, 0, 0, .1)), "sits_hail": P(ll=(1.5, 1.5, 0), lr=(1.5, 1.45, 0), al=(.35, .1, .95, .3), ar=(2.5, .2, .3, 0), sp=(0, 0, 0, -.1)),
    "slumps": P(ll=(1.62, 1.75, 0), lr=(1.55, 1.6, 0), al=(.75, .12, .85, .55), ar=(.75, .12, .85, .55), sp=(.30, 0, 0, .35)),
    "walks": P(ll=(.38, .12, 0), lr=(-.30, .55, .5), al=(-.25, .07, .28, .1), ar=(.28, .07, .45, .1), sp=(.05, -.07, 0, 0), drop=.02),
}
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
def turn(v, n, axis, p, a):
    """Turns points and their normals around an axis through p, each by its own angle."""
    i, k = ((1, 2), (2, 0), (0, 1))[axis]; s, c = np.sin(a), np.cos(a); w = v - p; v = v.copy(); m = n.copy(); v[:, i] = w[:, i] * c - w[:, k] * s + p[i]; v[:, k] = w[:, i] * s + w[:, k] * c + p[k]; m[:, i] = n[:, i] * c - n[:, k] * s; m[:, k] = n[:, i] * s + n[:, k] * c; return v, m

_raw = None; _nodes = {}; _parts = {}; _skins = {}; _bodies = {}
def load(name):
    global _raw
    if _raw is None:
        b = (ROOT / "assets/city/people.glb").read_bytes(); n = struct.unpack("<I", b[12:16])[0]; _raw = (json.loads(b[20:20 + n]), b[28 + n:]); _nodes.update({x["name"]: x["mesh"] for x in _raw[0]["nodes"] if "mesh" in x})
    if name in _parts: return _parts[name]
    j, data = _raw; q = j["meshes"][_nodes[name]]["primitives"][0]
    def acc(i): a = j["accessors"][i]; v = j["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; return np.frombuffer(data, {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]], a["count"] * c, v.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, c).astype(np.float64 if a["componentType"] == 5126 else np.int64)
    at = q["attributes"]; _parts[name] = (acc(at["POSITION"]), acc(at["NORMAL"]), acc(at["TEXCOORD_0"]), acc(at["TEXCOORD_1"]), acc(at["COLOR_0"]) / 65535, acc(q["indices"]).reshape(-1, 3)); _parts[name] = fill(*_parts[name]); return _parts[name]
def fill(V, N, uv, u2, col, tri):
    """The clothes are open below the arms, where the game never looks. A body of cloth inside closes them for a raised arm."""
    K = u2[0, 1] - 2 * int(u2[0, 1] * .5); body = (u2[:, 0].astype(int) == 0) & ((col[:, 3] * 16).astype(int) == CLOTH); rows = []
    for y in np.linspace(1.10, 1.44, 7) * K:
        q = V[body & (abs(V[:, 1] - y) < .07 * K)]
        if len(q) < 6: return V, N, uv, u2, col, tri
        rows.append((y, abs(q[:, 0]).max() * .93, q[:, 2].min() * .90, q[:, 2].max() * .90))
    k = 20; a = np.arange(k) * math.tau / k; c, s = np.sign(np.cos(a)) * abs(np.cos(a)) ** .7, np.sign(np.sin(a)) * abs(np.sin(a)) ** .7; o = len(V); v = np.concatenate([np.c_[c * w, np.full(k, y), (hi + lo) / 2 + s * (hi - lo) / 2] for y, w, lo, hi in rows]); n = np.concatenate([np.c_[c, 0 * a, s]] * len(rows)); f = [(o + j * k + i, o + (j + 1) * k + i, o + (j + 1) * k + (i + 1) % k) for j in range(len(rows) - 1) for i in range(k)] + [(o + j * k + i, o + (j + 1) * k + (i + 1) % k, o + j * k + (i + 1) % k) for j in range(len(rows) - 1) for i in range(k)]; m = len(v)
    return np.r_[V, v], np.r_[N, n / np.linalg.norm(n, axis=1, keepdims=True)], np.r_[uv, np.zeros((m, 2))], np.r_[u2, np.tile([u2[0, 0] % 1, K], (m, 1))], np.r_[col, np.tile([.9, .9, .9, (CLOTH + .5) / 16], (m, 1))], np.r_[tri, np.array(f)]

def bend(name, pose, own):
    V, N, uv, u2, col, tri = load(name); limb = u2[:, 0].astype(int); option = (u2[:, 1] * .5).astype(int); part = u2[:, 0] - limb; K = u2[0, 1] - 2 * option[0]; ll, lr, al, ar, (lean, twist, look, nod), drop, holds = pose; s2, s4 = own * 17.31 % 1, own * 131.3 % 1
    v, n = V.copy(), N.copy(); hip, knee = .93 * K, .49 * K; zero = np.zeros(3); body = np.array([0, hip, 0])
    def some(mask, f):
        if mask.any(): v[mask], n[mask] = f(v[mask], n[mask], part[mask])
    for m, g in ((1, ll), (2, lr)):
        def leg(v, n, _): low = smooth(knee + .08 * K, knee - .08 * K, v[:, 1]); sole = smooth(.15 * K, .07 * K, v[:, 1]); v, n = turn(v, n, 0, np.array([0, .075 * K, 0]), (g[2] + (g[0] - g[1]) * .9) * sole); v, n = turn(v, n, 0, np.array([0, knee, 0]), g[1] * low); return turn(v, n, 0, body, -g[0] * smooth(hip + .06 * K, hip - .10 * K, v[:, 1] - (v[:, 1] < hip - .1)))
        some(limb == m, leg)
    for m, a, e in ((3, al, 1), (4, ar, -1)):
        def arm(v, n, p): low = smooth(1.215 * K, 1.105 * K, v[:, 1]); elbow = np.array([e * (p[0] * K + .035 * K), 1.16 * K, 0]); top = np.array([e * p[0] * K, 1.44 * K, 0]); v, n = turn(v, n, 0, elbow, -a[2] * low); v, n = turn(v, n, 1, elbow, -e * a[3] * low); v, n = turn(v, n, 2, top, e * a[1] + 0 * low); return turn(v, n, 0, top, -a[0] + 0 * low)
        some(limb == m, arm)
    def skirt(v, n, p):
        d = np.maximum(hip - v[:, 1], 0); up = np.minimum(d, .44 * K); dn = np.maximum(d - .44 * K, 0)
        if ll[0] > 1.3 and lr[0] > 1.3: low = smooth(knee + .08 * K, knee - .08 * K, v[:, 1]); v, n = turn(v, n, 0, np.array([0, knee, 0]), ll[1] * low); return turn(v, n, 0, body, -ll[0] * smooth(0, .14 * K, d))
        zl = np.sin(ll[0]) * up + np.sin(ll[0] - ll[1]) * dn; zr = np.sin(lr[0]) * up + np.sin(lr[0] - lr[1]) * dn; t = smooth(-.1, .1, v[:, 0]); one = zr * (1 - t) + zl * t; f = v[:, 2] > 0; all_ = np.where(f, np.maximum(np.maximum(zl, zr), 0), np.minimum(np.minimum(zl, zr), 0)); q = np.where(f, .78, .55); v[:, 2] += (one * (1 - q) + all_ * q) * np.where(f, 1.02, .92); return v, n
    some(limb == 6, skirt)
    def cape(v, n, p):
        w = p * p
        if ll[0] < 1.3 or lr[0] < 1.3: d = smooth(-.05 * K, .42 * K, hip - v[:, 1]); v[:, 2] += d * (min(min(math.sin(ll[0]) + math.sin(ll[0] - ll[1]), math.sin(lr[0]) + math.sin(lr[0] - lr[1])), 0) * .40 * K - .095 * K)
        q = own * 50; v[:, 2] += np.sin(q - p * 4.5 + v[:, 0] * 5) * .03 * w; v[:, 0] += np.sin(q * .7 - p * 3) * .025 * w; return v, n
    some(limb == 5, cape)
    def head(v, n, p): neck = np.array([0, 1.56 * K, 0]); w = smooth(1.34 * K, 1.60 * K, v[:, 1]); v, n = turn(v, n, 1, neck, look * w); return turn(v, n, 0, neck, nod * w)
    some(limb == 7, head)
    if ar[2] > 0: some(limb == 8, lambda v, n, p: turn(*turn(v, n, 2, np.array([-p[0] * K, 1.44 * K, 0]), -ar[1] + 0 * p), 0, np.array([-p[0] * K, 1.44 * K, 0]), -ar[0] + 0 * p))
    if not holds: some(limb == 9, lambda v, n, p: (v * [-1, 1, -1] - [0, 0, .02], n * [-1, 1, -1]))
    w = np.where(limb == 0, smooth(hip, 1.3 * K, V[:, 1]), np.where(limb == 5, 1 - part, np.isin(limb, (3, 4, 7, 9)) * 1.0)); v, n = turn(v, n, 1, zero, twist * w); v, n = turn(v, n, 0, body, lean * w)
    v[limb != 7] *= [.95 + .12 * s4, 1, .95 + .12 * s4]; v[:, 1] -= (hip - .55 if ll[0] > 1.3 and lr[0] > 1.3 else 0) + drop * K
    if drop > .1: f = (limb == 5) | (limb == 6); v[f, 2] -= np.maximum(.03 - v[f, 1], 0) * .8; v[f, 1] = np.maximum(v[f, 1], .012 + .02 * part[f])
    shown = (option == 0) | ((option < 4) & (option == 1 + int(s2 * 2.999))) | ((option == 5) & (s4 < .4)); keep = shown[tri].all(1); return v, n, uv, u2, col, tri[keep], K

def face(caste):
    """The face, painted as the shader paints it: what the skin is multiplied with, and over it eyes, brows and mouth."""
    k = 512; y, x = np.mgrid[0:k, 0:k]; px, py = (x + .5) / k * .24 - .12, (y + .5) / k * .24 - .12; a = .0006; st = lambda e: np.clip(e / a * .5 + .5, 0, 1); qx = np.abs(px) - .031; col = np.ones((k, k, 3)); mix = lambda c, t, w: c * (1 - w[..., None]) + np.asarray(t) * w[..., None]
    red = np.exp(-((np.abs(px) - .04) ** 2 + (py + .03) ** 2) / .02 ** 2); col = col * (1 + red[..., None] * (np.array([1.06, .90, .88]) - 1)); lid = .0058 * (1 - np.minimum(np.abs(qx) / .015, 1) ** 2); eye = st(lid - np.abs(py)) * (np.abs(qx) < .015); col *= (1 - .28 * smooth(.022, .006, np.hypot(qx * .9, py * 1.5)))[..., None]; c = np.hypot(qx, py - .0006)
    ball = mix(np.ones((k, k, 3)) * [.44, .41, .38], EYES[caste] * .8, st((.0092 if caste == 11 else .0068) - c)); ball = mix(ball, [.004] * 3, st(.003 - c)); ball += (st(.0014 - np.hypot(qx - .0018, py - .003)) * .7)[..., None]; ball *= (smooth(-.001, .004, lid - py) * .65 + .35)[..., None]
    over = np.zeros((k, k)); paint = np.zeros((k, k, 3))
    def lay(t, w): nonlocal over, paint; paint = mix(paint, t, w / np.maximum(w + over * (1 - w), 1e-6)); over = w + over * (1 - w)
    lay(ball, eye); lay([.03, .015, .01], st(.001 - np.abs(py - lid - .0006)) * (np.abs(qx) < .016) * .9); arch = .0185 + .003 * (1 - ((qx - .003) / .018) ** 2); wide = .003 * smooth(.023, .006, qx) * smooth(-.021, -.013, qx)
    if caste != 4: lay(HAIRS[caste] * .5, st(wide - np.abs(py - arch)) * (wide > .0006) * .88)
    mouth = .0062 * (1 - np.minimum(np.abs(px) / .0225, 1) ** 2); lay([.30, .10, .07], st(mouth - np.abs(py + .0605)) * (np.abs(px) < .0225) * .7); lay([.06, .02, .015], st(.0009 - np.abs(py + .06 + 2.5 * px * px)) * (np.abs(px) < .0205) * .8); return col, paint, over

def image(name, a, srgb=False):
    h, w = a.shape[:2]; i = bpy.data.images.new(name, w, h, alpha=True, float_buffer=not srgb); i.colorspace_settings.name = "sRGB" if srgb else "Non-Color"; full = np.ones((h, w, 4), np.float32); full[..., :a.shape[2]] = a; i.pixels.foreach_set(full.ravel()); i.pack(); return i
def skin(kind, caste=0):
    """One material for each kind of cloth, metal or skin. The color comes with the points."""
    key = (kind, caste if kind == FACE else 0)
    if key in _skins: return _skins[key]
    m = bpy.data.materials.new(f"folk{key}"); m.use_nodes = True; t = m.node_tree; nd, l = t.nodes, t.links; b = nd["Principled BSDF"]; at = nd.new("ShaderNodeAttribute"); at.attribute_name = "tint"; b.inputs["Specular IOR Level"].default_value = .4; out = at.outputs["Color"]; uv = nd.new("ShaderNodeUVMap"); uv.uv_map = "uv"
    rough, metal = {SKIN: (.55, 0), FACE: (.55, 0), HAIR: (.45, 0), METAL: (.34, .95), LACQUER: (.30, .85), LEATHER: (.42, 0), BOOT: (.38, 0), SILK: (.56, 0), VISOR: (.10, .6), SIGIL: (.35, .7), GLOW: (.5, 0)}.get(kind, (.82, 0)); b.inputs["Roughness"].default_value, b.inputs["Metallic"].default_value = rough, metal
    if kind in (CLOTH, SECOND, PLAIN, OWNER, SILK): b.inputs["Sheen Weight"].default_value = .35 if kind == SILK else .15
    if kind in (CLOTH, SECOND, PLAIN, OWNER, SILK):
        b.inputs["Specular IOR Level"].default_value = .18 if kind != SILK else .30
        # Folds that hang down, and a weave that only a close camera sees. Without them everybody looks as if made of clay.
        co = nd.new("ShaderNodeTexCoord"); mp = nd.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1, 1, .38); l.new(co.outputs["Object"], mp.inputs[0]); hi = None
        for size, bend, share in ((7, 1.4, 1), (19, .8, .35), (240, 0, .035)):
            no = nd.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = size; no.inputs["Detail"].default_value = 2; no.inputs["Distortion"].default_value = bend; l.new(mp.outputs[0], no.inputs["Vector"]); q = nd.new("ShaderNodeMath"); q.operation = "MULTIPLY_ADD"; q.inputs[1].default_value = share; l.new(no.outputs[0], q.inputs[0])
            if hi: l.new(hi, q.inputs[2])
            else: q.inputs[2].default_value = 0
            hi = q.outputs[0]
        bu = nd.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = .30 if kind != SILK else .12; bu.inputs["Distance"].default_value = .03; l.new(hi, bu.inputs["Height"]); l.new(bu.outputs[0], b.inputs["Normal"])
        no = nd.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 4; no.inputs["Detail"].default_value = 5; l.new(co.outputs["Object"], no.inputs["Vector"]); q = nd.new("ShaderNodeMapRange"); q.inputs["To Min"].default_value = .84; q.inputs["To Max"].default_value = 1.12; l.new(no.outputs[0], q.inputs[0]); x = nd.new("ShaderNodeVectorMath"); x.operation = "SCALE"; l.new(out, x.inputs[0]); l.new(q.outputs[0], x.inputs["Scale"]); out = x.outputs[0]
    if kind in (SKIN, FACE): b.inputs["Subsurface Weight"].default_value = .12; b.inputs["Subsurface Radius"].default_value = (.02, .008, .004); b.inputs["Subsurface Scale"].default_value = 1
    if kind == FACE:
        col, paint, over = face(caste); mp = nd.new("ShaderNodeVectorMath"); mp.operation = "MULTIPLY_ADD"; mp.inputs[1].default_value = (1 / .24,) * 3; mp.inputs[2].default_value = (.5,) * 3; l.new(uv.outputs[0], mp.inputs[0]); a, c = nd.new("ShaderNodeTexImage"), nd.new("ShaderNodeTexImage"); a.image, c.image = image("fa", col), image("fb", np.dstack([paint, over])); c.image.alpha_mode = "CHANNEL_PACKED"
        for q in (a, c): q.extension = "EXTEND"; l.new(mp.outputs[0], q.inputs[0])
        x = nd.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs["Factor"].default_value = 1; l.new(out, x.inputs[6]); l.new(a.outputs[0], x.inputs[7]); y = nd.new("ShaderNodeMix"); y.data_type = "RGBA"; l.new(c.outputs[1], y.inputs["Factor"]); l.new(x.outputs[2], y.inputs[6]); l.new(c.outputs[0], y.inputs[7]); out = y.outputs[2]
    if kind == HAIR: no = nd.new("ShaderNodeTexNoise"); mp = nd.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (260, 14, 1); l.new(uv.outputs[0], mp.inputs[0]); l.new(mp.outputs[0], no.inputs["Vector"]); no.inputs["Scale"].default_value = 1; bu = nd.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = .5; bu.inputs["Distance"].default_value = .006; l.new(no.outputs[0], bu.inputs["Height"]); l.new(bu.outputs[0], b.inputs["Normal"])
    if kind == GLOW: l.new(out, b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 3
    if kind == SIGIL:
        i = nd.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(str(ROOT / "assets/city/sigils.png"), check_existing=True); f = nd.new("ShaderNodeVectorMath"); f.operation = "MULTIPLY_ADD"; f.inputs[1].default_value = (1, -1, 1); f.inputs[2].default_value = (0, 1, 0); l.new(uv.outputs[0], f.inputs[0]); l.new(f.outputs[0], i.inputs[0]); g = nd.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = .42; l.new(i.outputs[1], g.inputs[0]); l.new(g.outputs[0], b.inputs["Alpha"])
    l.new(out, b.inputs["Base Color"]); _skins[key] = m; return m

def body(figure, paint, pose, own):
    key = (figure, paint, str(pose), round(own, 3))
    if key in _bodies: return _bodies[key]
    v, n, uv, u2, col, tri, K = bend(figure, POSES[pose] if isinstance(pose, str) else pose, own); kind = (col[:, 3] * 16).astype(int); caste = np.minimum(((u2[:, 0] % 1) * 16).astype(int), 13); s2, s4 = own * 17.31 % 1, own * 131.3 % 1; luma = lambda c: (c @ [.2126, .7152, .0722])[..., None]
    c = np.array([int(paint[i:i + 2], 16) / 255 for i in (0, 2, 4)]); cloth_ = np.isin(kind, (CLOTH, SILK, SECOND, OWNER)); base = np.where(cloth_[:, None], np.maximum(col[:, :3], .80), col[:, :3]) ** 2;     # the game has painted dark corners below the arms, and here light finds its own way
    cloth = c ** 1.75; soft = cloth * .84 + luma(cloth) * .16; second = PLAINS[int(s2 * 6.999)] * (1 - .25 - .5 * s4) + (soft * .7 + .015) * (.25 + .5 * s4)
    for ks, t in (((CLOTH, SILK), soft), ((LACQUER,), cloth), ((SECOND,), second), ((OWNER,), OWN), ((SKIN, FACE), np.array([1.0, .97, .94])), ((HAIR,), np.ones(3) * (.75 + .5 * s4))): base[np.isin(kind, ks)] *= t
    q = np.isin(kind, (SKIN, FACE)); base[q] = (base[q] * .74 + luma(base[q]) * .26) * 1.05; q = kind == SIGIL; at = np.clip((uv[q] * 4).astype(int), 0, 3); base[q] = MARK[np.minimum(at[:, 1] * 4 + at[:, 0], 13)]
    use, back = np.unique(tri, return_inverse=True); tri = back.reshape(-1, 3); v, n, uv, base, kind, caste = v[use], n[use], uv[use], base[use], kind[use], caste[use]; flip = lambda a: a[:, [0, 2, 1]] * [1, -1, 1]     # from the space of the game to that of Blender
    me = bpy.data.meshes.new(figure); me.from_pydata(flip(v).tolist(), [], tri.tolist()); me.polygons.foreach_set("use_smooth", [True] * len(tri)); a = me.attributes.new("tint", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[base, np.ones(len(base))].astype(np.float32).ravel()); u = me.uv_layers.new(name="uv"); u.data.foreach_set("uv", uv[tri.ravel()].astype(np.float32).ravel())
    kinds = [(k, int(caste[(kind == k)][0])) for k in np.unique(kind)]; [me.materials.append(skin(*k)) for k in kinds]; slot = {k[0]: i for i, k in enumerate(kinds)}; me.polygons.foreach_set("material_index", [slot[k] for k in kind[tri[:, 0]]]); nn = flip(n); nn /= np.maximum(np.linalg.norm(nn, axis=1, keepdims=True), 1e-6); me.normals_split_custom_set_from_vertices(nn.tolist()); me.update(); _bodies[key] = me; return me

def stand(figure, x, y, z=0, yaw=0, paint="17171d", pose="stands", own=.5, size=1):
    o = bpy.data.objects.new(figure, body(figure, paint, pose, own)); bpy.context.scene.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Scale(size, 4); return o

def piece(file, name, mat):
    """A thing of the kit of the cities, all in one material."""
    b = (ROOT / "assets/city" / file).read_bytes(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); data = b[28 + n:]; q = j["meshes"][next(x["mesh"] for x in j["nodes"] if x["name"] == name)]["primitives"]; me = bpy.data.meshes.new(name); v, f, o = [], [], 0
    def acc(i): a = j["accessors"][i]; w = j["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC3": 3}[a["type"]]; return np.frombuffer(data, {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]], a["count"] * c, w.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, c)
    for p in q: a = acc(p["attributes"]["POSITION"]); v.append(a[:, [0, 2, 1]] * [1, -1, 1]); f.append(acc(p["indices"]).reshape(-1, 3).astype(int) + o); o += len(a)
    me.from_pydata(np.concatenate(v).tolist(), [], np.concatenate(f).tolist()); me.materials.append(mat); me.update(); x = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(x); return x
