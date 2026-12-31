"""The kit of the cities for the pictures that Blender renders: the models of assets/city/*.glb with their own surfaces (the sheet with 32 layers), as town_wall.gdshader shows them, but in light that bounces.

put(model, x, y, z, yaw, size, tint, seed) places one. slab, block, bar and quad build with a surface of the sheet: marble ashlar gold palace curtain grid strip panel roof steel rust slum patch corrugated concrete shops armor vent tiles paving mosaic crops rock leaf pad lamp lampcool lampred paint cloth signs.
x to the right, y away from the camera, z up, in meters. light(..) says once for all how dark it is and what color the House has.
"""
import json, math, os, pathlib, random, struct
import bpy, numpy as np
from mathutils import Matrix, Vector

CITY = pathlib.Path(__file__).resolve().parents[2] / "assets/city"
SURFACES = dict(marble=(0, 8, 8), ashlar=(1, 6, 6), gold=(2, 4, 4), palace=(3, 9, 11.2, 2, 2), curtain=(4, 14, 16, 8, 4), grid=(5, 14, 15, 4, 4), strip=(6, 16, 15, 4, 4), panel=(7, 14, 15, 4, 4), roof=(8, 12, 12), steel=(9, 8, 8), rust=(10, 6, 6), slum=(11, 13, 13, 4, 4), patch=(12, 13, 13, 4, 4), corrugated=(13, 4, 4), concrete=(14, 9, 9), shops=(15, 15, 4.6, 3, 1), armor=(16, 12, 12), vent=(17, 4, 4), tiles=(18, 5, 5), paving=(19, 8, 8), mosaic=(20, 12, 12), crops=(21, 9, 9), rock=(22, 14, 14), leaf=(23, 4, 4), pad=(24, 1, 1), lamp=(25, 4, 4), lampcool=(26, 4, 4), lampred=(27, 4, 4), paint=(28, 6, 6), cloth=(29, 4, 4), signs=(30, 12, 12, 4, 4), news=(31, 1, 1))
WINDOWS = {3: (2, 2), 4: (8, 4), 5: (4, 4), 6: (4, 4), 7: (4, 4), 11: (4, 4), 12: (4, 4), 15: (3, 1), 30: (4, 4)}
# How the picture is lit: night from 0 to 1, the share of windows with a light in them, their tint, the color of the House and its sign (a row and column of sigils.png or None).
now = dict(night=0.0, awake=.42, lamp="ffc98a", owner="b8902e", cloth="8c1f1f", charge="d8a83c", power=1.0, dirt=1.0, wet=0.0)
def light(**k): now.update(k)
def lin(h): return tuple((c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)))

# ------------------------------------------------------------ sums inside a material

class Val:
    """A number or color inside a material, so that a surface reads like a sum."""
    def __init__(s, t, o): s.t, s.o = t, o
    def op(s, how, *a):
        x = s.t.nodes.new("ShaderNodeMath"); x.operation = how
        for i, v in enumerate((s,) + a):
            if isinstance(v, Val): s.t.links.new(v.o, x.inputs[i])
            else: x.inputs[i].default_value = v
        return Val(s.t, x.outputs[0])
    def __add__(s, b): return s.op("ADD", b)
    def __sub__(s, b): return s.op("SUBTRACT", b)
    def __mul__(s, b): return s.op("MULTIPLY", b)
    def __truediv__(s, b): return s.op("DIVIDE", b)
    __radd__ = __add__; __rmul__ = __mul__
    def __rsub__(s, b): return (s * -1) + b
    def floor(s): return s.op("FLOOR")
    def fract(s): return s.op("FLOORED_MODULO", 1.0)
    def above(s, b): return s.op("GREATER_THAN", b)
    def most(s, b): return s.op("MAXIMUM", b)
    def least(s, b): return s.op("MINIMUM", b)
    def sin(s): return s.op("SINE")
    def abs(s): return s.op("ABSOLUTE")
    def pow(s, b): return s.op("POWER", b)
    def is_(s, n): return s.op("COMPARE", float(n), .3)
    def among(s, *n): r = s.is_(n[0]); return r if len(n) == 1 else r.most(s.among(*n[1:]))
    def ramp(s, a, b, lo=0, hi=1):
        x = s.t.nodes.new("ShaderNodeMapRange"); x.interpolation_type = "SMOOTHSTEP"; s.t.links.new(s.o, x.inputs["Value"])
        for k, v in zip(("From Min", "From Max", "To Min", "To Max"), (a, b, lo, hi)): x.inputs[k].default_value = v
        return Val(s.t, x.outputs[0])
class Skin:
    """A material that is being written."""
    def __init__(s, name): s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.t = s.m.node_tree; s.n = s.t.nodes; s.b = s.n.get("Principled BSDF")
    def v(s, o): return Val(s.t, o)
    def color(s, c): x = s.n.new("ShaderNodeRGB"); x.outputs[0].default_value = (*(lin(c) if isinstance(c, str) else c), 1); return s.v(x.outputs[0])
    def mix(s, f, a, b, how="MIX"):
        x = s.n.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = how
        for i, q in ((0, f), (6, a), (7, b)):
            if isinstance(q, Val): s.t.links.new(q.o, x.inputs[i])
            else: x.inputs[i].default_value = q if i == 0 else (*(lin(q) if isinstance(q, str) else (q,) * 3 if not isinstance(q, tuple) else q), 1)
        return s.v(x.outputs[2])
    def times(s, a, b): return s.mix(1.0, a, b, "MULTIPLY")
    def luma(s, c): x = s.n.new("ShaderNodeRGBToBW"); s.t.links.new(c.o, x.inputs[0]); return s.v(x.outputs[0])
    def attr(s, name, out="Color"): x = s.n.new("ShaderNodeAttribute"); x.attribute_name = name; return s.v(x.outputs[out])
    def split(s, c, how="XYZ"): x = s.n.new("ShaderNodeSeparate" + ("XYZ" if how == "XYZ" else "Color")); s.t.links.new(c.o, x.inputs[0]); return [s.v(o) for o in x.outputs[:3]]
    def vec(s, *a):
        x = s.n.new("ShaderNodeCombineXYZ")
        for i, q in enumerate(a):
            if isinstance(q, Val): s.t.links.new(q.o, x.inputs[i])
            else: x.inputs[i].default_value = q
        return s.v(x.outputs[0])
    def image(s, img, at, how="Linear", wrap="REPEAT"): x = s.n.new("ShaderNodeTexImage"); x.image = img; x.interpolation = how; x.extension = wrap; s.t.links.new(at.o, x.inputs[0]); return s.v(x.outputs[0]), s.v(x.outputs[1])
    def noise(s, at, scale=1, detail=4, bend=0, out=0, rough=.5):
        x = s.n.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value = scale; x.inputs["Detail"].default_value = detail; x.inputs["Distortion"].default_value = bend; x.inputs["Roughness"].default_value = rough; s.t.links.new(at.o, x.inputs["Vector"]); return s.v(x.outputs[out])
    def dice(s, at): x = s.n.new("ShaderNodeTexWhiteNoise"); x.noise_dimensions = "3D"; s.t.links.new(at.o, x.inputs["Vector"]); return s.v(x.outputs["Value"])
    def place(s): x = s.n.new("ShaderNodeNewGeometry"); return s.v(x.outputs["Position"])
    def up(s): x = s.n.new("ShaderNodeNewGeometry"); return s.split(s.v(x.outputs["Normal"]))[2]
    def set(s, **k):
        for name, q in k.items():
            i = s.b.inputs[name.replace("_", " ")]
            if isinstance(q, Val): s.t.links.new(q.o, i)
            else: i.default_value = q
        return s.m
    def bump(s, high, strength=.3, deep=.02, under=None):
        x = s.n.new("ShaderNodeBump"); x.inputs["Strength"].default_value = strength; x.inputs["Distance"].default_value = deep; s.t.links.new(high.o, x.inputs["Height"])
        if under is not None: s.t.links.new(under.o, x.inputs["Normal"])
        s.t.links.new(x.outputs[0], s.b.inputs["Normal"]); return s.v(x.outputs[0])

# ------------------------------------------------------------ the surfaces of the sheet

_looks = {}
def _file(name, raw=False):
    i = bpy.data.images.load(str(CITY / name), check_existing=True); i.alpha_mode = "CHANNEL_PACKED"
    if raw: i.colorspace_settings.name = "Non-Color"
    return i
def wall():
    """All of the sheet in one material: the layer comes with the face, the tint of the house and its dice with the object."""
    if "wall" in _looks: return _looks["wall"]
    s = Skin("kit_wall"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, v, _ = s.split(s.v(uv.outputs[0])); layer = (s.attr("layer", "Fac") + .01).floor(); row = (layer / 8).floor(); col = layer - row * 8
    # Half a point of distance to the edge of a cell keeps the neighbours out.
    k = .5 / 768; cu, cv = u.fract() * (1 - 2 * k) + k, v.fract() * (1 - 2 * k) + k; at = s.vec((col + cu) / 8, 1 - (row + cv) / 4); c, metal = s.image(_file("city_color.webp"), at); d, glass = s.image(_file("city_data.webp", True), at); nx, ny, rough = s.split(d, "Color")
    info = s.n.new("ShaderNodeObjectInfo"); tint, seed = s.v(info.outputs["Color"]), s.v(info.outputs["Alpha"]); shade, dirt, glow, own = (lambda q: (*s.split(q, "Color"), s.attr("mark", "Alpha")))(s.attr("mark")); lamp = layer.above(23.5) * (1 - layer.above(27.5)); lamp = lamp.most(layer.among(30, 31))
    soft = 1 - metal.most(glass * (1 - lamp)); gray = s.luma(c); bare = s.mix(soft * .55, c, s.vec(gray * 1.12, gray * 1.12, gray * 1.12)); far = .62 / 1.0
    light_ = s.luma(tint) * .35 + .403; paint = s.mix(1.0, tint, s.vec(far / 1, far / 1, far / 1), "MULTIPLY"); paint = s.mix(1.0, paint, s.vec(light_, light_, light_), "DIVIDE"); col_ = s.mix(soft * .85, bare, s.times(bare, paint)); owner = s.times(s.color(now["owner"]), s.vec(gray * .8 + .35, gray * .8 + .35, gray * .8 + .35)); col_ = s.mix(own * .85, col_, owner)
    # Rain and dust on the walls, and more of it near the ground.
    p = s.place(); px, py, pz = s.split(p); stain = s.noise(s.vec((px + py) * .55, (px - py) * .55, pz * .16), .55, 6) ; col_ = s.times(col_, s.vec(*[(stain * .75 + .60) * now["dirt"] + (1 - now["dirt"])] * 3)); col_ = s.mix((dirt * stain * .6).least(.6) * (1 - lamp), col_, "4a4036")
    grain = s.noise(p, 9, 5); shine = (rough + (grain - .5) * .22).most(.05)
    # Windows: some have a light in them, each its own.
    gu = sum((layer.is_(k) * n[0] for k, n in WINDOWS.items() if k != 30), layer * 0); gv = sum((layer.is_(k) * n[1] for k, n in WINDOWS.items() if k != 30), layer * 0); cell = s.vec((u * gu).floor() + (seed * 91).floor(), (v * gv).floor() + (seed * 53).floor(), layer); one = s.dice(cell); two = s.dice(s.vec((u * gu).floor() + 7.5, (v * gv).floor() + (seed * 71).floor(), layer + 3))
    on = one.above(1 - now["awake"]) * gu.above(.5) * glass.ramp(.3, .6) * now["night"]; inside = s.noise(s.vec(u * gu * 1.0, v * gv * .6, one * 9), 2.6, 3).ramp(.25, .75, .35, 1.25); warm = s.mix(two * .7, now["lamp"], "ffcf94"); warm = s.mix(two.above(.90) * .8, warm, "a6d2ff"); shine_ = s.times(warm, s.vec(*[on * (two * two * 1.5 + .35) * inside * 1.6 * now["power"]] * 3))
    lit = s.times(c, s.vec(*[lamp * glass * (.7 + 3.2 * now["night"]) * now["power"]] * 3)); hot = s.luma(lit) * .55; lit = s.mix(layer.is_(27), lit, s.times(s.vec(hot, hot, hot), (1.0, .17, .025))); own_glow = s.times(s.mix(layer.is_(27), c, (.42, .075, .012)), s.vec(*[glow * (.4 + 1.8 * now["night"]) * now["power"]] * 3))
    e = s.mix(1.0, s.mix(1.0, shine_, lit, "ADD"), own_glow, "ADD"); col_ = s.mix(lamp, col_, s.times(col_, .4)); white = shade * .55 + .45; col_ = s.times(col_, s.vec(white, white, white))
    b = s.n.new("ShaderNodeNormalMap"); b.uv_map = "uv"; b.inputs[0].default_value = .8; s.t.links.new(s.vec(nx, 1 - ny, 1.0).o, b.inputs[1]); s.bump(s.noise(p, 26, 4), .10, .006, s.v(b.outputs[0])); pane = glass * (1 - lamp) * (1 - metal)
    wet = now["wet"]; shine = shine * (1 - wet) + (s.noise(p, .5, 5).ramp(.35, .6) * .30 + .05) * wet if wet else shine
    _looks["wall"] = s.set(Base_Color=col_, Metallic=(metal * .9).most(pane * .25), Roughness=shine.least(1) * (1 - pane) + pane * .08, Emission_Color=e, Emission_Strength=1.0); return _looks["wall"]
def flat(name, tint, rough=.7, metal=0, glow=0, weave=0, wear=.0, bumps=.0, size=1.0, through=0):
    """A color with something to look at: weave = threads, wear = spots and scratches, bumps = dents, through = the share of light that shines through cloth."""
    key = (name, tint, rough, metal, glow)
    if key in _looks: return _looks[key]
    s = Skin(name); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); c = s.color(tint); r = rough
    if wear: spots = s.noise(p, 3 * size, 8, .4, rough=.65); c = s.mix(spots.ramp(.35, .75) * wear, c, s.times(c, .35)); c = s.mix(s.noise(p, .7 * size, 4).ramp(.45, .8) * wear * .6, c, s.times(c, 1.5)); r = (spots - .5) * .5 * wear + rough
    if weave: x, y, z = s.split(p); high = (x * 900 / weave).sin() * (z * 900 / weave).sin() + (y * 900 / weave).sin(); s.bump(high + s.noise(p, 14, 3) * 3, .25, .002)
    if bumps: s.bump(s.noise(p, 4 * size, 8, .3, rough=.62), min(1, bumps), .05 / size)
    if through: s.set(Transmission_Weight=0.0); t = s.n.new("ShaderNodeBsdfTranslucent"); s.t.links.new(c.o, t.inputs[0]); mx = s.n.new("ShaderNodeMixShader"); mx.inputs[0].default_value = through; out = s.n["Material Output"]; s.t.links.new(s.b.outputs[0], mx.inputs[1]); s.t.links.new(t.outputs[0], mx.inputs[2]); s.t.links.new(mx.outputs[0], out.inputs[0])
    s.set(Base_Color=c, Roughness=r, Metallic=metal)
    if glow: s.set(Emission_Color=c, Emission_Strength=glow)
    _looks[key] = s.m; return s.m
def leaves():
    if "leaf" in _looks: return _looks["leaf"]
    s = Skin("kit_leaf"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, v, _ = s.split(s.v(uv.outputs[0])); c, a = s.image(_file("leaves.webp"), s.vec(u, 1 - v)); info = s.n.new("ShaderNodeObjectInfo"); own = s.attr("mark", "Alpha"); see = s.split(s.attr("mark"), "Color")[0]; k = s.luma(c) * 1.5 + .45; tint = s.times(s.v(info.outputs["Color"]), s.mix(own, (.88, .95, .92), (1.12, 1.04, .92))); c = s.mix(.75, s.times(c, (.7, .7, .7)), s.times(tint, s.vec(k, k, k))); k = see * .5 + .5; c = s.times(c, s.vec(k, k, k))       # as in town_leaf.gdshader: mostly the color of the plant itself
    t = s.n.new("ShaderNodeBsdfTranslucent"); s.t.links.new(s.times(c, (1.1, 1.2, .5)).o, t.inputs[0]); mx, my, tr = s.n.new("ShaderNodeMixShader"), s.n.new("ShaderNodeMixShader"), s.n.new("ShaderNodeBsdfTransparent"); mx.inputs[0].default_value = .35; s.set(Base_Color=c, Roughness=.62, Specular_IOR_Level=.12); L = s.t.links.new; L(s.b.outputs[0], mx.inputs[1]); L(t.outputs[0], mx.inputs[2]); L(a.above(.45).o, my.inputs[0]); L(tr.outputs[0], my.inputs[1]); L(mx.outputs[0], my.inputs[2]); L(my.outputs[0], s.n["Material Output"].inputs[0]); _looks["leaf"] = s.m; return s.m
def pane(tint="dfe8ee", rough=.03):
    if "glass" in _looks: return _looks["glass"]
    s = Skin("kit_glass"); _looks["glass"] = s.set(Base_Color=(*lin(tint), 1), Roughness=rough, Transmission_Weight=.92, IOR=1.12); return s.m
def flag():
    """Cloth in the color of the House, with the golden sign of the Society on it."""
    if "flag" in _looks: return _looks["flag"]
    s = Skin("kit_flag"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, v, _ = s.split(s.v(uv.outputs[0])); p = s.place(); c = s.color(now["cloth"]); mark = (CITY.parent / "crests" / "society_mark.png")
    if mark.exists(): i = bpy.data.images.load(str(mark), check_existing=True); i.alpha_mode = "CHANNEL_PACKED"; wide, hangs = s.attr("layer", "Fac"), s.attr("mark", "Alpha"); size = wide * .78 * hangs + (1 - hangs) * .8; a_, b_ = (u - .5) * wide / size + .5, (v - .5 + hangs * .16) / size + .5; _, a = s.image(i, s.vec(a_, 1 - b_, 0), wrap="CLIP"); edge = (u - .5).abs().ramp(.462, .468); c = s.mix((a * .95).most(edge * .9), c, now["charge"])
    s.bump(s.noise(p, 7, 3), .3, .02); t = s.n.new("ShaderNodeBsdfTranslucent"); s.t.links.new(c.o, t.inputs[0]); mx = s.n.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .30; s.set(Base_Color=c, Roughness=.62, Sheen_Weight=.3); L = s.t.links.new; L(s.b.outputs[0], mx.inputs[1]); L(t.outputs[0], mx.inputs[2]); L(mx.outputs[0], s.n["Material Output"].inputs[0]); _looks["flag"] = s.m; return s.m

# ------------------------------------------------------------ the models

_files = {}; _made = {}; _fires = {}
def _kit():
    if not _files:
        for f in CITY.glob("*.glb"):
            if f.stem != "people": b = f.read_bytes(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); [_files.__setitem__(x["name"], (j, b[28 + n:], x["mesh"])) for x in j["nodes"] if "mesh" in x]
    return _files
def names(): return sorted(_kit())
def screen():
    """A great screen of the HC between two reports: the sign of the Society."""
    if "screen" in _looks: return _looks["screen"]
    s = Skin("screen"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, v, _ = s.split(s.v(uv.outputs[0])); i = bpy.data.images.load(str(CITY.parent / "crests/society_mark.png"), check_existing=True); i.alpha_mode = "CHANNEL_PACKED"; _, a = s.image(i, s.vec((u - .5) * 2.3 + .5, (v - .5) * 1.3 + .5, 0), wrap="CLIP"); ray = ((u - .5) * (u - .5) * 3 + (v - .5) * (v - .5) * 2).pow(.5); s.set(Base_Color=s.color((.01, .01, .012)), Roughness=.2, Emission_Color=s.mix(a, s.mix(ray.ramp(0, .9), "27406e", "0a1226"), "ffd9a0"), Emission_Strength=1.4); _looks["screen"] = s.m; s.m.cycles.emission_sampling = "NONE"; return s.m
def _mesh(name, v, uv, layer, mark, faces, slot, mats, normals=None):
    news = layer.astype(float).round() == 31
    if news.any():
        # What the HC shows is a picture of its own on every quad, whatever part of the sheet the game takes for it.
        uv = uv.astype(float).copy(); at = np.flatnonzero(news)
        for q in (at[i:i + 4] for i in range(0, len(at), 4)): a, b = uv[q].min(0), uv[q].max(0); uv[q] = (uv[q] - a) / np.maximum(b - a, 1e-6); uv[q, 1] = 1 - uv[q, 1]
        slot = np.where(news[faces[:, 0]], len(mats), slot); mats = [*mats, screen()]
    me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], faces.tolist()); loops = faces.ravel(); q = me.uv_layers.new(name="uv"); q.data.foreach_set("uv", uv[loops].astype(np.float32).ravel()); a = me.attributes.new("layer", "FLOAT", "POINT"); a.data.foreach_set("value", layer.astype(np.float32)); a = me.attributes.new("mark", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", mark.astype(np.float32).ravel())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set("material_index", slot.astype(np.int32)); me.polygons.foreach_set("use_smooth", [normals is not None] * len(faces))
    if normals is not None: q = me.attributes.new("custom_normal", "FLOAT_VECTOR", "CORNER"); q.data.foreach_set("vector", (normals / np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-6))[loops].astype(np.float32).ravel())     # normals_split_custom_set falls over some ships
    me.update(); return me
def _crown(a, nor, uv, two, mark, f):
    """The leaves of a tree. The game turns every spray to the eye (town_leaf.gdshader), and here there are two of each, askew to each other, so that the crown is full from all sides. The light falls on them as on a round crown."""
    unit = lambda q: q / np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-6); h = np.maximum(a[:, 1] * .55, .4); r = a - np.c_[h * 0, h, h * 0]; n = unit(unit(r) + [0, .25, 0]); see = np.clip(np.linalg.norm(r, axis=1) / np.maximum(a[:, 1] * .55, .8), 0, 1); spray = two[:, 1] > .02; mark = mark.copy()
    if not spray.any(): mark[:, 0] = see; return a, n, uv, two, mark, f
    e = mark[:, 1:3] * 2 - 1; y = 1 - np.abs(e).sum(1); fold = np.where((y < 0)[:, None], (1 - np.abs(e[:, ::-1])) * np.where(e >= 0, 1, -1), e); slope = unit(np.c_[fold[:, 0], y, fold[:, 1]]); own = mark[:, 3]; part = np.floor(uv * 2); corner = np.sign(uv * 2 - part - .5) * [1, -1]; upright = part.sum(1) < .5; hang = two[:, 1] > 1.01; tall = np.where(upright, 1.526, 1.0); mid = a + nor * two[:, :1]; m = unit(slope + n * .35); out = []
    for turned in (0, 1):
        dice = np.stack([(own * k + turned * .37) % 1 - .5 for k in (17.3, 51.7, 91.1)], 1); to = unit(m * (1.0 - .8 * turned) + dice * (1.3 + turned)); u = unit(np.cross(np.array([[.013, 1, .007]]), to)); v = np.cross(to, u); t = (own * 13.7 % 1 - .5) * np.where(upright, .5, 6.28)
        tip = np.c_[m[:, 0] * .9, m[:, 0] * 0 - .75, m[:, 2] * .9]; t = np.where(hang, t * .7 + np.arctan2(-(tip * u).sum(1), (tip * v).sum(1)), t); q = corner * np.c_[np.ones_like(tall), tall] * (two[:, 0] / np.sqrt(1 + tall * tall))[:, None]; c, s = np.cos(t), np.sin(t); off = u * (q[:, 0] * c - q[:, 1] * s)[:, None] + v * (q[:, 0] * s + q[:, 1] * c)[:, None]; rel = off / np.maximum(two[:, :1], 1e-6); cloud = np.where(upright & ~hang, .35, 1.0)
        k = mark.copy(); k[:, 0] = np.clip(np.where(hang, two[:, 1] - 1, two[:, 1]) * (1 + .3 * cloud * rel[:, 1]), 0, 1); out.append((np.where(spray[:, None], mid + off, a), np.where(spray[:, None], unit(m + rel * (.6 * cloud)[:, None]), n), k))
    return np.concatenate([o[0] for o in out]), np.concatenate([o[1] for o in out]), np.tile(uv, (2, 1)), np.tile(two, (2, 1)), np.concatenate([o[2] for o in out]), np.concatenate([f, f + len(a)])
def _lamps(v, n, uv, layer, mark, f, slot):
    """The game draws a small lamp as two pyramids and hides that behind a glare, and a fire as four bent cones. Here lamps get round, and the fires are taken out: the list of them says where a real one has to burn (see fires)."""
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    lit = (layer[f] > 23.5).all(1) & (layer[f] < 27.5).all(1)
    if not lit.any(): return v, n, uv, layer, mark, f, slot, []
    at = np.flatnonzero(lit); _, one = np.unique(np.round(v, 3), axis=0, return_inverse=True); one = one.ravel(); t = one[f[at]]; N = one.max() + 1; _, group = connected_components(coo_matrix((np.ones(len(t) * 2), (np.r_[t[:, 0], t[:, 1]], np.r_[t[:, 1], t[:, 2]])), shape=(N, N)), False); g = group[t[:, 0]]; order = np.argsort(g, kind="stable"); drop, burn, V, F = [], [], [], []; o = len(v); a = np.arange(12) / 12 * math.tau; b = np.arange(1, 6) / 6 * math.pi
    ball_ = np.concatenate([[(0, 0, 1)], np.stack([np.outer(np.sin(b), np.cos(a)), np.outer(np.sin(b), np.sin(a)), np.outer(np.cos(b), np.ones(12))], -1).reshape(-1, 3), [(0, 0, -1)]]); side = [(0, 1 + i, 1 + (i + 1) % 12) for i in range(12)] + [(61, 49 + (i + 1) % 12, 49 + i) for i in range(12)] + [t for j in range(4) for i in range(12) for q in [(1 + j * 12 + i, 1 + j * 12 + 12 + i, 1 + j * 12 + 12 + (i + 1) % 12, 1 + j * 12 + (i + 1) % 12)] for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))]; side = np.array(side)
    for k in np.split(order, np.flatnonzero(np.diff(g[order])) + 1):
        w = np.unique(f[at[k]]); p = np.unique(np.round(v[w], 3), axis=0); lo, hi = p.min(0), p.max(0); size = hi - lo; i = w[0]
        mid = (lo + hi) / 2; rad = np.hypot(p[:, 0] - mid[0], p[:, 1] - mid[1]); wide = rad.max()
        if len(p) >= 30 and rad.min() > .85 * wide and .02 < size[2] < .3 * wide:
            # A ring of light, which the game makes of twenty straight pieces.
            z_ = np.round(p[:, 2], 2); row = [(z, rad[z_ == z].max()) for z in np.unique(z_)]; m = 60; c = np.arange(m) / m * math.tau; out = np.stack([np.cos(c), np.sin(c), c * 0], 1); a, b = np.arange(m), np.roll(np.arange(m), -1); V.append((np.concatenate([out * q + [mid[0], mid[1], z] for z, q in row]), np.concatenate([out] * len(row)), i)); F.append((np.concatenate([np.concatenate([np.c_[a, b, b + m], np.c_[a, b + m, a + m]]) + j * m for j in range(len(row) - 1)]) + o, slot[at[k[0]]])); o += len(row) * m; drop.append(at[k])
        elif len(p) == 7 and .7 < size[0] / max(size[2], 1e-6) < 1.1 or 16 <= len(p) <= 24 and .8 < size[0] / max(size[2], 1e-6) < 1.3 and .9 < size[0] / max(size[1], 1e-6) < 1.12: V.append((ball_ * size[2] * .42 + [(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2], ball_, i)); F.append((side + o, slot[at[k[0]]])); o += 62; drop.append(at[k])
        elif 20 <= len(p) <= 26 and abs(layer[i] - 25) < .5 and size[2] > 1.2 * max(size[0], size[1]) and np.ptp(p[p[:, 2] > hi[2] - .05 * size[2]], 0)[:2].max(initial=0) < .25 * max(size[0], size[1]): burn.append((*(lo + hi)[:2] / 2, lo[2], size[2])); drop.append(at[k])
    if not drop: return v, n, uv, layer, mark, f, slot, []
    keep = np.ones(len(f), bool); keep[np.concatenate(drop)] = False; f, slot = f[keep], slot[keep]
    if V: v = np.concatenate([v] + [q[0] for q in V]); n = np.concatenate([n] + [q[1] for q in V]); uv = np.concatenate([uv] + [np.tile(uv[q[2]], (len(q[0]), 1)) for q in V]); layer = np.concatenate([layer] + [np.full(len(q[0]), layer[q[2]]) for q in V]); mark = np.concatenate([mark] + [np.tile(mark[q[2]], (len(q[0]), 1)) for q in V]); f = np.concatenate([f] + [q[0] for q in F]); slot = np.concatenate([slot] + [np.full(len(q[0]), q[1]) for q in F])
    # Four cones make one fire.
    fires_ = []
    for x, y, z, h in burn:
        near = next((q for q in fires_ if math.hypot(q[0] / q[4] - x, q[1] / q[4] - y) < h * 1.2 and abs(q[2] - z) < h), None)
        if near: near[0] += x; near[1] += y; near[2] = min(near[2], z); near[3] = max(near[3], h); near[4] += 1
        else: fires_.append([x, y, z, h, 1])
    return v, n, uv, layer, mark, f, slot, [(x / c, y / c, z, h) for x, y, z, h, c in fires_]
def fires(o):
    """Lights the bowls of an object: real fire, that shines on what stands around it."""
    import __main__; m = o.matrix_world; k = m.median_scale
    for i, (x, y, z, h) in enumerate(_fires.get(o.data.name.split(".")[0], ())): p = m @ Vector((x, y, z)); __main__.flame(p.x, p.y, p.z - .1 * h * k, h * k * 1.25, h * k * 2.0, 30 + (int(p.x * 7 + p.y) + i) % 11, 1.5); point(p.x, p.y, p.z + h * k * .6, "ff8a34", 260 * (h * k) ** 2, .25 * h * k)
def model(name):
    if name in _made: return _made[name]
    j, data, at = _kit()[name]; V, U, L, M, F, S, N = [], [], [], [], [], [], []; mats = []; o = 0
    def acc(i): a = j["accessors"][i]; w = j["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; r = np.frombuffer(data, {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1"}[a["componentType"]], a["count"] * c, w.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, c); return r / (65535 if a["componentType"] == 5123 else 255) if a.get("normalized") else r
    for p in j["meshes"][at]["primitives"]:
        kind = j["materials"][p["material"]]["name"] if "material" in p else "wall"
        if kind == "glow": continue
        q = p["attributes"]; a = acc(q["POSITION"])
        if kind == "flag": two = acc(q["TEXCOORD_1"]); free = acc(q["COLOR_0"])[:, 2]; t = acc(q["TEXCOORD_0"]); a = a + np.c_[free * 0, free * 0, np.where(two[:, 1] > .5, .05 + (np.sin(t[:, 1] * 5 + t[:, 0] * 2) * .10 + .10) * free, np.sin(t[:, 0] * 9) * .34 * free)]     # what hangs stays before its pole
        nor, uv, two = acc(q["NORMAL"]), acc(q["TEXCOORD_0"]), acc(q["TEXCOORD_1"]); mark = np.c_[acc(q["COLOR_0"])[:, :3], two[:, 1] if kind == "flag" else acc(q["COLOR_0"])[:, 3]].astype(float) if "COLOR_0" in q else np.ones((len(a), 4)); f = acc(p["indices"]).reshape(-1, 3).astype(int)
        if kind == "leaf": a, nor, uv, two, mark, f = _crown(a, nor, uv, two, mark, f)
        V.append(a[:, [0, 2, 1]] * [1, -1, 1]); N.append(nor[:, [0, 2, 1]] * [1, -1, 1]); U.append(uv); L.append(two[:, 0]); M.append(mark); f = f + o; F.append(f); S.append(np.full(len(f), len(mats))); mats.append({"wall": wall, "leaf": leaves, "glass": pane, "flag": flag}.get(kind, wall)()); o += len(a)
    v, n, uv, l, m, f, s, _fires[name] = _lamps(*map(np.concatenate, (V, N, U, L, M, F, S))); _made[name] = _mesh(name, v, uv, l, m, f, s, mats, n); return _made[name]
def put(name, x, y, z=0, yaw=0, size=1, tint="d8d0c2", seed=None):
    """yaw 0 shows the front to the camera. size is one number or three (across, deep, high)."""
    if name.startswith(("tree_", "cypress", "shrub")) and tint in ("d8d0c2", "ffffff"): tint = ("6b8041", "718b46", "5b723a", "647c3f", "7c9149")[int(x * 7.3 + y * 3.1) % 5]      # leaves are gray in the model, the green comes with the plant
    o = bpy.data.objects.new(name, model(name)); bpy.context.scene.collection.objects.link(o); a, b, c = (size,) * 3 if not isinstance(size, tuple) else size; o.matrix_world = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(yaw), 4, "Z") @ Matrix.Diagonal((a, b, c, 1)); o.color = (*lin(tint), seed if seed is not None else (x * .137 + y * .311 + z * .071) % 1); fires(o); return o

class Build:
    """One mesh out of quads and boxes with surfaces of the sheet."""
    def __init__(s, tint="d8d0c2", dirt=.3, own=0, glow=0): s.v, s.uv, s.l, s.m, s.f = [], [], [], [], []; s.tint, s.mark = tint, (1, dirt, glow, own)
    def quad(s, a, b, c, d, surface, size=None, low=1):
        """Corners against the clock as seen from outside, from the lower left one."""
        k = SURFACES[surface]; w, h = size or ((Vector(b) - Vector(a)).length, (Vector(d) - Vector(a)).length); n = len(s.v)
        if len(k) > 3 and surface != "signs": w, h = max(1, round(w / (k[1] / k[3]))) / k[3], max(1, round(h / (k[2] / k[4]))) / k[4]
        else: w, h = w / k[1], h / k[2]
        s.v += [a, b, c, d]; s.uv += [(0, 0), (w, 0), (w, -h), (0, -h)]; s.l += [k[0]] * 4; s.m += [(low, *s.mark[1:])] * 2 + [s.mark] * 2; s.f.append((n, n + 1, n + 2, n + 3))
    def block(s, x, y, z, sx, sy, sz, surface, top=None, yaw=0):
        """z is the foot of it, not the middle."""
        t = math.radians(yaw); P = lambda a, b, c: (x + a * math.cos(t) - b * math.sin(t), y + a * math.sin(t) + b * math.cos(t), z + c); X, Y = sx / 2, sy / 2
        for a, b, c, d in (((-X, -Y), (X, -Y), sx, 0), ((X, -Y), (X, Y), sy, 0), ((X, Y), (-X, Y), sx, 0), ((-X, Y), (-X, -Y), sy, 0)): s.quad(P(*a, 0), P(*b, 0), P(*b, sz), P(*a, sz), surface, (c, sz))
        s.quad(P(-X, -Y, sz), P(X, -Y, sz), P(X, Y, sz), P(-X, Y, sz), top or surface); s.quad(P(-X, Y, 0), P(X, Y, 0), P(X, -Y, 0), P(-X, -Y, 0), top or surface); return s
    def bar(s, a, b, wide, high, surface):
        a, b = Vector(a), Vector(b); d = (b - a).normalized(); e = d.cross(Vector((0, 0, 1)) if abs(d.z) < .97 else Vector((1, 0, 0))).normalized() * wide / 2; u = e.cross(d).normalized() * high / 2; q = [-e - u, e - u, e + u, -e + u]
        for i in range(4): p, t = q[i], q[(i + 1) % 4]; s.quad(tuple(a + p), tuple(b + p), tuple(b + t), tuple(a + t), surface)
        s.quad(*[tuple(a + p) for p in q], surface); s.quad(*[tuple(b + p) for p in q[::-1]], surface); return s
    def done(s, name="built", bevel=0):
        me = _mesh(name, np.array(s.v, float), np.array(s.uv, float), np.array(s.l, float), np.array(s.m, float), np.array(s.f), np.zeros(len(s.f)), [wall()]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); o.color = (*lin(s.tint), .37)
        if bevel: b = o.modifiers.new("w", "WELD"); b.merge_threshold = .0005; b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 2; b.limit_method = "ANGLE"
        return o
def slab(x0, x1, y0, y1, z, surface, tint="d8d0c2", dirt=.2): b = Build(tint, dirt); b.quad((x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z), surface); return b.done()
def block(x, y, z, sx, sy, sz, surface, tint="d8d0c2", yaw=0, top=None, bevel=.015): return Build(tint).block(x, y, z, sx, sy, sz, surface, top, yaw).done("block", bevel)

# ------------------------------------------------------------ sky, smoke and small things

def sky(high, low, sun=None, tint="ffe0b0", glow=1.0, clouds=0.0, cloud="ffffff", shade="8088a0", power=1.0, stars=0.0, seed=3.0, wide=.25, scale=1.0):
    """The sky as a world: high and low are its colors above and at the horizon, sun the way towards the sun. Clouds lie flat and grow smaller to the horizon."""
    w = bpy.data.worlds.new("sky"); bpy.context.scene.world = w; w.use_nodes = True; s = Skin.__new__(Skin); s.t = w.node_tree; s.n = s.t.nodes; g = s.n.new("ShaderNodeTexCoord"); d = s.v(g.outputs["Generated"]); x, y, z = s.split(d); up = z.most(0.0); c = s.mix(up.ramp(-.05, .55).pow(.65), low, high)
    if sun is not None:
        k = Vector(sun).normalized(); near = (x * k.x + y * k.y + z * k.z).most(0.0); c = s.mix(near.pow(1 / wide * 12) * .55 * glow, c, tint); c = s.mix(1.0, c, s.times(s.color(tint), s.vec(*[(near.pow(420) * 3 + near.pow(60) * .5) * glow] * 3)), "ADD")
    if stars: q = s.n.new("ShaderNodeTexVoronoi"); q.inputs["Scale"].default_value = 190; s.t.links.new(d.o, q.inputs["Vector"]); f = s.v(q.outputs["Distance"]).ramp(.075, .01) * s.dice(s.v(q.outputs["Color"])).pow(6) * stars * up.ramp(.02, .25); c = s.mix(1.0, c, s.vec(f, f, f), "ADD")
    if clouds:
        flat_ = s.vec(x / (up + .09) * scale, y / (up + .09) * scale, seed); body = s.noise(flat_, .55, 9, .25, rough=.60); thick = body.ramp(.66 - .30 * clouds, .86 - .22 * clouds); edge = s.noise(s.vec(x / (up + .09) * scale + .06, y / (up + .09) * scale + .03, seed), .55, 9, .25, rough=.60); lit = (body - edge) * 6 + .5
        c = s.mix(thick * up.ramp(.0, .10) * .92, c, s.mix(lit.ramp(.1, .9), shade, cloud))
    b = s.n["Background"]; s.t.links.new(c.o, b.inputs[0]); b.inputs[1].default_value = power; return w
def smoke(x, y, z, wide, high, density=1.0, tint="8a8078", seed=1, lean=(0, 0), soft=1.0, glow=None, plume=0):
    """A column or a cloud of smoke as a real volume, so that fire lights it from inside and no edge can show."""
    s = Skin("air_smoke"); s.n.remove(s.b); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); a, b, c = s.split(p); a, b = a - c * lean[0], b - c * lean[1]; up = c + .5; far = (a * a + b * b).pow(.5) * 2; far = far / ((up * plume + 1 - plume) if plume else 1.0) if plume else far; body = far.ramp(1.0, .25) * up.ramp(0, .06) * up.ramp(1, .55 if not plume else .15); size = high / wide; n = s.noise(s.vec(a * 2.2 + seed, b * 2.2, up * 2.2 * size * .8), 1.25, 8, .5, rough=.62); f = (body * 1.15 + n * soft - .72 * soft).ramp(.05, .55) * density
    v = s.n.new("ShaderNodeVolumePrincipled"); v.inputs["Color"].default_value = (*lin(tint), 1); v.inputs["Anisotropy"].default_value = .25; s.t.links.new(f.o, v.inputs["Density"])
    if glow: v.inputs["Emission Color"].default_value = (*lin(glow[0]), 1); s.t.links.new((f * up.ramp(.35, 0) * glow[1]).o, v.inputs["Emission Strength"])
    s.t.links.new(v.outputs[0], s.n["Material Output"].inputs["Volume"]); q = [(i, j, k) for i in (-.5, .5) for j in (-.5, .5) for k in (-.5, .5)]; me = bpy.data.meshes.new("smoke"); me.from_pydata(q, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); me.materials.append(s.m); o = bpy.data.objects.new("air_smoke", me); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z + high / 2); o.scale = (wide, wide, high); return o
def blast(x, y, z, r, seed=1, heat=1.0):
    """An explosion where nothing falls and no wind blows: a ragged ball, white hot inside, then orange, and dark smoke at its rim."""
    s = Skin("air_blast"); s.n.remove(s.b); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); a, b, c = s.split(p); far = (a * a + b * b + c * c).pow(.5); wild = s.noise(s.vec(a + seed * 3.7, b, c), 3.2, 9, .8, rough=.68) - .5; body = 1 - far + wild * 2.6; f = body.ramp(.38, .72) * (4 / r); hot = (body + wild * .8).ramp(.50, 1.25)
    v = s.n.new("ShaderNodeVolumePrincipled"); v.inputs["Color"].default_value = (*lin("3a322c"), 1); s.t.links.new(f.o, v.inputs["Density"]); s.t.links.new(s.mix(hot.ramp(.15, .8), "ff4208", "ffc878").o, v.inputs["Emission Color"]); s.t.links.new((f * (hot * hot * 9 + .03) * heat).o, v.inputs["Emission Strength"])
    s.t.links.new(v.outputs[0], s.n["Material Output"].inputs["Volume"]); q = [(i, j, k) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]; me = bpy.data.meshes.new("blast"); me.from_pydata(q, [], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); me.materials.append(s.m); o = bpy.data.objects.new("air_blast", me); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z); o.scale = (r, r, r); return o
def point(x, y, z, tint, watts, size=.1): d = bpy.data.lights.new("p", "POINT"); d.energy = watts; d.color = lin(tint); d.shadow_soft_size = size; o = bpy.data.objects.new("p", d); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z); return o
def ball(x, y, z, r, mat, squash=1.0, rings=16):
    key = ("ball", mat.name, rings)
    if key not in _made:
        me = bpy.data.meshes.new("ball"); n = rings * 2; v = [(math.sin(math.pi * j / rings) * math.cos(math.tau * i / n), math.sin(math.pi * j / rings) * math.sin(math.tau * i / n), math.cos(math.pi * j / rings)) for j in range(rings + 1) for i in range(n)]; me.from_pydata(v, [], [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for j in range(rings) for i in range(n)]); me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.materials.append(mat); _made[key] = me
    o = bpy.data.objects.new("ball", _made[key]); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z); o.scale = (r, r, r * squash); return o

# ------------------------------------------------------------ crowds

RACK = dict(Gold=("gold_officer gold_officer_f gold_lord gold_lady gold_lady", "17171d ece8de 17171d ece8de 6d1522 1c2c4e 23493c"), Silver=("silver_m silver_f", "3d4a5c 8e99a8 23272f b9c0ca 54465c"), Copper=("copper_m copper_f", "8a4d2c 6d3b22 9c6a44 54382c"), White=("white_m white_f", "f1ede2 e4ddcc f6f4ee"), Blue=("blue_m blue_f", "1f3f7a 2c5597 16294f 39649c"), Yellow=("yellow_m yellow_f", "e6dcae d8c27a efe9d2 c7a94c"), Green=("green_m green_f", "39633c 28472f 5f7f4a 3f5a50"),
    Violet=("violet_m violet_f violet_f", "6b3a94 a24f8e 3f3a86 c08a3e 2f7f86"), Orange=("orange_m orange_f orange_m", "b8642a 8a5a34 c98a4a 5d6068"), Gray=("trooper trooper trooper_f", "5a5f66"), Brown=("brown_m brown_f", "8a6a48 6b4e35 a58a66 5c5a48"), Obsidian=("giant_m giant_f giant_black", "4a4038"), Pink=("pink_f pink_f pink_m", "d995a6 efd3d0 9c4560 c9a0c4 7f5a8c"), Red=("red_man red_woman red_wife red_man", "9a4a34 7d3a2c b0704a 6a5a4c"), Miner=("miner_m miner_f miner_m red_man", "6a4a3a 5a4436 74503c"), Child=("child_m child_f", "a8563c 6f7f8a b89a5a 7a8a5c"), Docker=("docker_m docker_f orange_m", "c2662a a35424 4d5a68"), Troops=("trooper trooper_f trooper", "3f434a"))

# ------------------------------------------------------------ ships

def ship(name, at, ahead, long, main="2a2e38", second="7a2020", trim="d0a040", power=1.0, up=(0, 0, 1), roll=0, jet=None):
    """A ship of assets/ships: at its middle, so many meters long, its bow towards ahead."""
    key = ("ship", name, main, second, trim, power)
    if key not in _made:
        b = (CITY.parent / "ships" / f"{name}.glb").read_bytes(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); data = b[28 + n:]; p = j["meshes"][next(x["mesh"] for x in j["nodes"] if x["name"] == "body")]["primitives"][0]
        def acc(i): a = j["accessors"][i]; w = j["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; r = np.frombuffer(data, {5126: "<f4", 5123: "<u2", 5125: "<u4", 5121: "u1"}[a["componentType"]], a["count"] * c, w.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, c); return r / (65535 if a["componentType"] == 5123 else 255) if a.get("normalized") else r
        q = p["attributes"]; v = acc(q["POSITION"])[:, [0, 2, 1]] * [1, -1, 1]; nn = acc(q["NORMAL"])[:, [0, 2, 1]] * [1, -1, 1]; col = acc(q["COLOR_0"]).astype(float); kind, mark = acc(q["TEXCOORD_1"]).T; f = acc(p["indices"]).reshape(-1, 3).astype(int); slot = np.floor(np.maximum(mark, 0) + .02); base = col[:, :3].copy()
        for k, c, g in ((1, trim, 1.15), (2, main, 1.35), (3, second, 1.35)): base[slot == k] *= np.array(lin(c)) * g
        base[kind < -1.5] = lin(second); lamp = kind > 1; blue = (kind > 4) & (col[:, 2] > col[:, 0]); glow = np.where(lamp, (kind - 1) * np.where(blue, 2.2 * power, 1.1), np.maximum(mark - slot, 0) * 1.5); base[lamp] = np.where((mark[lamp] < -.5)[:, None], np.array(lin(trim)), col[lamp][:, :3])
        if ("shipskin",) not in _looks:
            s = Skin("ship"); c = s.attr("mark"); g = s.attr("layer", "Fac"); uv = s.n.new("ShaderNodeUVMap"); uv.uv_map = "uv"; u, w_, _ = s.split(s.v(uv.outputs[0])); cell = lambda a, d: s.dice(s.vec((u * a).floor(), (w_ * d).floor(), 1.5)); one, two = cell(15, 30), cell(3.75, 7.5); dirt = s.noise(s.vec(u * 2.4, w_ * 19, 0), 1, 6); k = (one * .34 + .80) * (two * .36 + .80) * (dirt * .6 + .68); seam = ((u * 15).fract() - .5).abs().ramp(.47, .5).most(((w_ * 30).fract() - .5).abs().ramp(.47, .5)); k = k * (1 - seam * .45); c2 = s.times(c, s.vec(k, k, k)); s.bump(seam * -1 + one * .4, .25, .002); _looks[("shipskin",)] = s.set(Base_Color=c2, Roughness=one * .25 + .30, Metallic=.45, Emission_Color=c, Emission_Strength=g * 3)
        _made[key] = _mesh(name, v, acc(q["TEXCOORD_0"]).astype(float), glow, np.c_[base, col[:, 3]], f, np.zeros(len(f)), [_looks[("shipskin",)]], nn)
    o = bpy.data.objects.new(name, _made[key]); bpy.context.scene.collection.objects.link(o); d = Vector(ahead).normalized(); x = d.cross(Vector(up)).normalized(); m = Matrix((x, d, x.cross(d))).transposed(); m = Matrix.Rotation(math.radians(roll), 3, d) @ m; o.matrix_world = Matrix.Translation(at) @ m.to_4x4() @ Matrix.Scale(long, 4); return o

# ------------------------------------------------------------ water, worlds, falling stars

def water(x0, x1, y0, y1, z=0, tint="0c2430", waves=.35, size=1.0, rough=.06):
    """Deep water with waves of three sizes, that carries the picture of whatever stands behind it."""
    s = Skin("water"); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); a, b, _ = s.split(p); q = s.vec(a * .55, b, 0); s.bump(s.noise(q, .30 / size, 3, .4) * 2.2 + s.noise(q, 1.6 / size, 4, .6) * .55 + s.noise(q, 7 / size, 3) * .10, waves, .35 * size); s.set(Base_Color=s.color(tint), Roughness=rough, IOR=1.33, Specular_IOR_Level=.6)
    me = bpy.data.meshes.new("water"); me.from_pydata([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [], [(0, 1, 2, 3)]); me.materials.append(s.m); o = bpy.data.objects.new("water", me); bpy.context.scene.collection.objects.link(o); return o
def planet(name, x, y, z, r, turn=(0, 0, 0), clouds=.8, power=0.0):
    """A world of the game as a ball in the sky."""
    s = Skin(name); c = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); a, b, h = s.split(c); u = b.op("ARCTAN2", a) / math.tau + .5; v = h.op("ARCSINE") / math.pi + .5; w = CITY.parent / "worlds"; i = bpy.data.images.load(str(w / f"{name}_albedo.webp"), check_existing=True); col, _ = s.image(i, s.vec(u, v, 0))
    if clouds: j = bpy.data.images.load(str(w / f"{name}_clouds.webp"), check_existing=True); j.colorspace_settings.name = "Non-Color"; k, _ = s.image(j, s.vec(u, v, 0)); g, _, _ = s.split(k); col = s.mix(g * clouds, col, "f4f6fa")
    s.set(Base_Color=col, Roughness=.9, Specular_IOR_Level=.05)
    if power: s.set(Emission_Color=col, Emission_Strength=power)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=128, ring_count=64, radius=1); o = bpy.context.object; o.location = (x, y, z); o.scale = (r,) * 3; o.rotation_euler = [math.radians(q) for q in turn]; o.data.materials.append(s.m); bpy.ops.object.shade_smooth(); return o
def comet(at, way, long, r, tint="ffb060", power=30, name="comet"):
    """Something that falls through the air so fast that it burns: a hot head and a tail that fades. way = where it falls to."""
    key = (name, tint, power)
    if key not in _looks:
        m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.remove(n["Principled BSDF"]); t = n.new("ShaderNodeTexCoord"); x = n.new("ShaderNodeSeparateXYZ"); l.new(t.outputs["Object"], x.inputs[0]); p = n.new("ShaderNodeMath"); p.operation = "POWER"; p.inputs[1].default_value = 2.4; l.new(x.outputs[2], p.inputs[0]); ramp = n.new("ShaderNodeValToRGB"); cold = lin(tint)[2] > lin(tint)[0]; ramp.color_ramp.elements[0].color = (.03, .12, .9, 1) if cold else (.9, .10, .01, 1); ramp.color_ramp.elements[0].position = .15; ramp.color_ramp.elements[1].color = (.75, .90, 1, 1) if cold else (1, .92, .75, 1); q = ramp.color_ramp.elements.new(.7); q.color = (*lin(tint)[:3], 1); l.new(p.outputs[0], ramp.inputs[0])
        lw = n.new("ShaderNodeLayerWeight"); lw.inputs[0].default_value = .5; f = n.new("ShaderNodeMath"); f.operation = "MULTIPLY_ADD"; f.inputs[1].default_value = -1; f.inputs[2].default_value = 1; l.new(lw.outputs["Facing"], f.inputs[0]); g = n.new("ShaderNodeMath"); g.operation = "MULTIPLY"; l.new(f.outputs[0], g.inputs[0]); l.new(p.outputs[0], g.inputs[1]); e = n.new("ShaderNodeEmission"); l.new(ramp.outputs[0], e.inputs[0]); w = n.new("ShaderNodeMath"); w.operation = "MULTIPLY"; w.inputs[1].default_value = power; l.new(g.outputs[0], w.inputs[0]); l.new(w.outputs[0], e.inputs[1]); a = n.new("ShaderNodeAddShader"); b = n.new("ShaderNodeBsdfTransparent"); l.new(e.outputs[0], a.inputs[0]); l.new(b.outputs[0], a.inputs[1]); l.new(a.outputs[0], n["Material Output"].inputs[0]); _looks[key] = m
        v, fc = [], []; k = 14; rows = ((0, .08), (.35, .30), (.7, .62), (.9, 1), (.97, .9), (1, .35)); [v.append((math.cos(math.tau * i / k) * w_, math.sin(math.tau * i / k) * w_, h)) for h, w_ in rows for i in range(k)]; fc = [(j * k + i, j * k + (i + 1) % k, j * k + k + (i + 1) % k, j * k + k + i) for j in range(len(rows) - 1) for i in range(k)]; me = bpy.data.meshes.new(name); me.from_pydata(v, [], fc); me.polygons.foreach_set("use_smooth", [True] * len(fc)); me.materials.append(_looks[key]); _made[key] = me
    d = Vector(way).normalized(); o = bpy.data.objects.new("air_" + name, _made[key]); bpy.context.scene.collection.objects.link(o); o.location = Vector(at) - d * long; o.rotation_euler = d.to_track_quat("Z", "Y").to_euler(); o.scale = (r, r, long); return o

# ------------------------------------------------------------ the white horses of a Triumph

_FRONT = np.array([(.160, 1.42, .44), (.165, .915, .43), (.150, .485, .462), (.150, .215, .462), (.150, 0, .625)]); _HIND = np.array([(.150, 1.22, -.50), (.175, .93, -.29), (.152, .575, -.69), (.150, .225, -.68), (.150, 0, -.52)])
def horse(x, y, z=0, yaw=0, phase=0.0, own=0.0, plume="a01420", size=1.08):
    """The horse of tools/city/horse.py, in a step of its walk (phase counts the steps). The bones are those of src/Horse.cs. It looks as people do: towards the camera."""
    if "horse" not in _made:
        b = pathlib.Path(os.environ.get("RR_HORSE", CITY / "horse.glb")).read_bytes(); n = struct.unpack("<I", b[12:16])[0]; j = json.loads(b[20:20 + n]); data = b[28 + n:]; p = j["meshes"][0]["primitives"][0]
        def acc(i): a = j["accessors"][i]; w = j["bufferViews"][a["bufferView"]]; c = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]; r = np.frombuffer(data, {5126: "<f4", 5123: "<u2", 5125: "<u4"}[a["componentType"]], a["count"] * c, w.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, c); return r / 65535 if a.get("normalized") else r
        q = p["attributes"]; _made["horse"] = [acc(q[k]).astype(float) for k in ("POSITION", "NORMAL", "COLOR_0", "TEXCOORD_0", "TEXCOORD_1")] + [acc(p["indices"]).reshape(-1, 3).astype(int)]
    v, nn, col, uv, u2, tri = _made["horse"]; turn = phase * math.tau; carries = .62; wide = 1.5 / 1.08 * carries / 2; rows = np.tile(np.eye(3, 4), (23, 1, 1)); S = math.sin; C = math.cos; smooth = lambda a, b, t: (lambda q: q * q * (3 - 2 * q))(min(1, max(0, (t - a) / (b - a))))
    def turned(a, axis): c, s = C(a), S(a); return np.array({"x": ((1, 0, 0), (0, c, -s), (0, s, c)), "y": ((c, 0, s), (0, 1, 0), (-s, 0, c)), "z": ((c, -s, 0), (s, c, 0), (0, 0, 1))}[axis])
    def about(joint, r, to=None): joint = np.array(joint, float); m = np.eye(4); m[:3, :3] = r; m[:3, 3] = (joint if to is None else to) - r @ joint; return m
    Rx = lambda a: turned(a, "x"); long = lambda q: math.hypot(q[1], q[2]); angle = lambda q: math.atan2(q[2], q[1]); near = lambda a: a - math.tau if a > math.pi else a + math.tau if a < -math.pi else a; lerp = lambda a, b, t: a + (b - a) * t; clip = lambda q: max(-1, min(1, q))
    fore, back = -.038 + .022 * C(2 * turn - .25), -.020 + .016 * C(2 * turn - 3.5); pitch = -(fore - back) / .94; sway = .018 * S(turn - .6); trunk = about((0, 1.22, -.5), turned(.018 * S(turn + .4), "y") @ Rx(pitch) @ turned(.016 * S(turn - .8), "z"), np.array((sway, 1.22 + back, -.5))); rows[0] = trunk[:3]
    nod = .05 * C(2 * turn + 2.5); look = .16 * S(own * 40); neck = trunk @ about((0, 1.36, .52), Rx(-.02 + nod * .6 - pitch * .5) @ turned(look, "y")); crest = neck @ about((0, 1.72, .80), Rx(.03 + nod * .4) @ turned(look, "y")); head = crest @ about((0, 1.96, 1), Rx(.06 - nod * .5) @ turned(look * .7, "y")); dock = trunk @ about((0, 1.44, -.80), Rx(-.06 + .03 * S(2 * turn)) @ turned(.1 * S(turn + .8), "z"))
    for k, m in ((1, neck), (2, crest), (3, head), (4, dock), (5, dock @ about((0, 1.10, -1.02), Rx(.05 * S(2 * turn - .9)) @ turned(.14 * S(turn - .1), "z")))): rows[k] = m[:3]
    for i in range(4):
        front = i < 2; side = i % 2 * -2 + 1; j = _FRONT if front else _HIND; q = (phase - (.25 if front else 0) - (.5 if side < 0 else 0)) % 1; u = max(0, (q - carries) / (1 - carries)); go = lerp(wide, -wide, q / carries) if u <= 0 else lerp(-wide, wide, smooth(-.06, .94, u) * 1.004); lift = 0 if u <= 0 else S(math.pi * u ** .85) ** 1.5 * (.17 if front else .12); most = 1.45 if front else 1.15
        tip = .8 * smooth(.44, carries, q) if u <= 0 else (lerp(.8, most, smooth(0, .32, u)) if u < .32 else lerp(most, -.1, smooth(.32, .9, u))) + .1 * smooth(.9, 1, u); mirror = np.array((side, 1, 1)); top = (trunk @ np.append(j[0] * mirror, 1))[:3]; top = np.array((j[0][0] * side + sway, top[1], top[2] + (go * .24 if front else 0))); foot = j[4] + (0, lift, go) + Rx(tip) @ (j[3] - j[4])
        if front:
            r, l1, l2 = long(j[1] - j[0]), long(j[2] - j[1]), long(j[3] - j[2]); pole = (l1 + l2) * .9992; reach = min(long(foot - top), (r + pole) * .9998); firm = near(angle(foot - top) + math.acos(clip((r * r + reach * reach - pole * pole) / (2 * r * reach))) - angle(j[1] - j[0])); a = lerp(-math.asin(max(-.6, min(.6, go * .4 / r))) - .1 * lift / .17, firm, 1 - smooth(.5, carries + .02, q) if q < carries + .02 else smooth(.62, 1, u))
            elbow = top + Rx(a) @ (j[1] - j[0]); to = foot - elbow; d = min(long(to), (l1 + l2) * .9996); b = angle(to) - math.acos(clip((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d))) - angle(j[2] - j[1]); k = elbow + Rx(b) @ (j[2] - j[1]); c = near(angle(elbow + np.array((0, to[1], to[2])) / long(to) * d - k) - angle(j[3] - j[2])); b = near(b)
        else: l = j[1] - j[0] + j[3] - j[2]; m = j[2] - j[1]; to = foot - top; ll, ml = long(l), long(m); d = min(long(to), (ll + ml) * .998); more = math.acos(clip((d * d - ll * ll - ml * ml) / (2 * ll * ml))) - near(angle(m) - angle(l)); a = near(angle(to) - angle(l + Rx(more) @ m)); b = a + more; c = a
        j1 = top + Rx(a) @ (j[1] - j[0]) * (0, 1, 1); j1[0] = side * j[1][0] + sway * .8; knee = j1 + Rx(b) @ (j[2] - j[1]); knee[0] = side * j[2][0] + sway * .4; low = knee + Rx(c) @ (j[3] - j[2]); low[0] = side * j[3][0]; o = 6 + (0 if front else 8) + (4 if side < 0 else 0)
        for k, (n, r, at) in enumerate(((0, a, top), (1, b, j1), (2, c, knee), (3, tip, low))): rows[o + k] = about(j[n] * mirror, Rx(r), at)[:3]
    pack, share = (u2[:, 0] + .5).astype(int), (u2[:, 1] + .5).astype(int); w = np.stack([share % 256, share // 256], 1) / 255; w = np.c_[w, 1 - w.sum(1)]; m = sum(rows[b] * w[:, k, None, None] for k, b in enumerate((pack % 32, pack // 32 % 32, pack // 1024))); V = np.einsum("nij,nj->ni", m[:, :, :3], v) + m[:, :, 3]; N = np.einsum("nij,nj->ni", m[:, :, :3], nn); kind = (col[:, 3] * 16).astype(int); base = col[:, :3] ** 2; base[kind == 7] *= np.array(lin(plume)[:3]); base[kind == 8] *= np.array(lin(now["cloth"])[:3]); base[kind < 3] *= .86 + .08 * (own * 7.3 % 1)
    if "coat" not in _looks:
        def look_(name, rough, metal, grain, sheen=0, thin=0):
            s = Skin(name); c = s.attr("mark"); p = s.v(s.n.new("ShaderNodeTexCoord").outputs["Object"]); a, b, h = s.split(p); g = s.noise(s.vec(a * 6 * grain, b * 6 * grain, h * 1.5 * grain), 3, 5); c = s.mix(g.ramp(.3, .8) * .35, c, s.times(c, .55)); s.bump(g, .25, .006); s.set(Base_Color=c, Roughness=rough, Metallic=metal, Sheen_Weight=sheen); s.set(Subsurface_Weight=thin); s.b.inputs["Subsurface Radius"].default_value = (.02, .012, .008); s.b.inputs["Subsurface Scale"].default_value = 1; return s.m
        _looks["coat"] = [look_("coat", .55, 0, 1, .25, .06), look_("mane", .42, 0, 4, .3), look_("harness", .38, 0, 1), look_("trappings", .26, 1, .6), look_("horseeye", .05, 0, .1)]
    w = np.cross(V[tri[:, 1]] - V[tri[:, 0]], V[tri[:, 2]] - V[tri[:, 0]]); back_ = np.einsum("ni,ni->n", w, N[tri].sum(1)) < 0; tri = np.where(back_[:, None], tri[:, ::-1], tri)     # a lock of hair is a sheet: the side with the normals has to be its front, or it turns black
    slot = np.array([0, 0, 1, 2, 3, 4, 2, 1, 1])[kind[tri[:, 0]]]; me = _mesh("horse", V[:, [0, 2, 1]] * [1, -1, 1], uv, np.zeros(len(V)), np.c_[base, np.ones(len(V))], tri, slot, _looks["coat"], N[:, [0, 2, 1]] * [1, -1, 1]); o = bpy.data.objects.new("horse", me); bpy.context.scene.collection.objects.link(o); o.location = (x, y, z); o.scale = (size,) * 3; o.rotation_euler = (0, 0, math.radians(yaw)); return o
