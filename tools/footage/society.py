"""The pictures of the news, rendered with Blender, because marble, gold, water and streets live from light that bounces, which the game has not. The people in them are those of the game (folk.py), and so are its houses and ships (kit.py).

usage: [RR_GPU=OPTIX] [RR_CITY=FOLDER] python society.py KEY OUT.png [SAMPLES] [WIDTH]      (OUT_z.png gets the distances for the grading)
KEY is one of the halls below, a stage of events.py, or a city: place_N, battle_2, docks_2, weather. For a city the game has to write it down first, see takes.txt.
Then grade it: tools/make_footage.py RAW KEY, and tools/make_near.py RAW KEY. x to the right, y away from the camera, z up, in meters.
"""
import math, os, pathlib, random, sys
import bpy, bmesh
from mathutils import Vector

what, out = sys.argv[1], sys.argv[2]; samples = int(sys.argv[3]) if len(sys.argv) > 3 else 96; width = int(sys.argv[4]) if len(sys.argv) > 4 else 1600
HERE = pathlib.Path(__file__).resolve().parent; sys.path.insert(0, str(HERE)); import folk
bpy.ops.wm.read_factory_settings(use_empty=True); S = bpy.context.scene; dice = random.Random(7)
lin = lambda h: tuple(((int(h[i:i + 2], 16) / 255 + .055) / 1.055) ** 2.4 if int(h[i:i + 2], 16) > 10 else int(h[i:i + 2], 16) / 3294.6 for i in (0, 2, 4)) + (1,)

# ------------------------------------------------------------ surfaces

def plain(name, tint, rough=.4, metal=0, glow=0, coat=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = lin(tint); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal; b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = .06
    if glow: b.inputs["Emission Color"].default_value = lin(tint); b.inputs["Emission Strength"].default_value = glow
    return m

def marble(name, ground, cloud, vein, scale=.35, rough=.16, much=.6, slab=0):
    """Stone with soft clouds and thin veins that run mostly one way. slab = size of the slabs, with a fine dark joint between them."""
    m = plain(name, ground, rough, coat=.5); t = m.node_tree; n, l = t.nodes, t.links; b = n["Principled BSDF"]; at = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (scale, scale * 1.2, scale * .7); mp.inputs["Rotation"].default_value = (.4, .7, .5); l.new(at.outputs["Object"], mp.inputs["Vector"])
    def noise(s, d, dist): x = n.new("ShaderNodeTexNoise"); x.inputs["Scale"].default_value = s; x.inputs["Detail"].default_value = d; x.inputs["Distortion"].default_value = dist; l.new(mp.outputs["Vector"], x.inputs["Vector"]); return x.outputs["Fac"]
    def math_(op, a, v): x = n.new("ShaderNodeMath"); x.operation = op; l.new(a, x.inputs[0]); x.inputs[1].default_value = v; return x.outputs[0]
    def mix(f, a, c): x = n.new("ShaderNodeMix"); x.data_type = "RGBA"; l.new(f, x.inputs["Factor"]); x.inputs[6].default_value = lin(a) if isinstance(a, str) else (0, 0, 0, 1); x.inputs[7].default_value = lin(c); 
    def ramp(a, lo, hi): x = n.new("ShaderNodeMapRange"); x.interpolation_type = "SMOOTHSTEP"; l.new(a, x.inputs["Value"]); x.inputs["From Min"].default_value = lo; x.inputs["From Max"].default_value = hi; return x.outputs[0]
    # A vein is where a noise crosses its middle.
    thin = ramp(math_("ABSOLUTE", math_("SUBTRACT", noise(1.1, 9, 1.6), .5), 0), .022, 0); wide = ramp(math_("ABSOLUTE", math_("SUBTRACT", noise(.55, 6, 2.2), .5), 0), .05, 0); soft_ = ramp(noise(.8, 5, .6), .35, .75)
    c1 = n.new("ShaderNodeMix"); c1.data_type = "RGBA"; l.new(soft_, c1.inputs["Factor"]); c1.inputs[6].default_value = lin(ground); c1.inputs[7].default_value = lin(cloud)
    c2 = n.new("ShaderNodeMix"); c2.data_type = "RGBA"; l.new(math_("MULTIPLY", wide, much * .5), c2.inputs["Factor"]); l.new(c1.outputs[2], c2.inputs[6]); c2.inputs[7].default_value = lin(vein)
    c3 = n.new("ShaderNodeMix"); c3.data_type = "RGBA"; l.new(math_("MULTIPLY", thin, much), c3.inputs["Factor"]); l.new(c2.outputs[2], c3.inputs[6]); c3.inputs[7].default_value = lin(vein); last = c3.outputs[2]
    if slab:
        sep = n.new("ShaderNodeSeparateXYZ"); l.new(at.outputs["Object"], sep.inputs[0]); joints = None
        for k in "XYZ":
            d = math_("ABSOLUTE", math_("SUBTRACT", math_("FRACT", math_("DIVIDE", sep.outputs[k], slab), 0), .5), 0); j = ramp(d, .4965, .4990); joints = j if joints is None else (lambda x: (l.new(joints, x.inputs[0]), l.new(j, x.inputs[1]), x.outputs[0])[2])(max_(n))
        c4 = n.new("ShaderNodeMix"); c4.data_type = "RGBA"; l.new(math_("MULTIPLY", joints, .7), c4.inputs["Factor"]); l.new(last, c4.inputs[6]); c4.inputs[7].default_value = lin("1a1814"); last = c4.outputs[2]
    l.new(last, b.inputs["Base Color"]); rr = n.new("ShaderNodeMapRange"); l.new(noise(3, 4, 0), rr.inputs["Value"]); rr.inputs["To Min"].default_value = rough * .7; rr.inputs["To Max"].default_value = rough * 1.6; l.new(rr.outputs[0], b.inputs["Roughness"]); return m
def max_(n): x = n.new("ShaderNodeMath"); x.operation = "MAXIMUM"; return x

# ------------------------------------------------------------ shapes

def solid(name, verts, faces, mat, smooth=False, bevel=0):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update(); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); me.materials.append(mat)
    if smooth: [setattr(p, "use_smooth", True) for p in me.polygons]
    if bevel: b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 2; b.limit_method = "ANGLE"
    return o
def box(x, y, z, sx, sy, sz, mat, bevel=.02):
    v = [(x + a * sx / 2, y + b * sy / 2, z + c * sz / 2) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]; return solid("box", v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat, bevel=bevel)
def lathe(x, y, rows, mat, n=64, wave=0, waves=24, smooth=True, cap=True):
    """Rows of (radius, height), from bottom to top. wave = depth of the flutes."""
    v = []; f = []
    for r, z in rows:
        for i in range(n): a = math.tau * i / n; k = r * (1 - wave * (.5 - .5 * math.cos(a * waves)) ** .7) if wave else r; v.append((x + k * math.sin(a), y + k * math.cos(a), z))
    for j in range(len(rows) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    f += [tuple(range(n)), tuple(range((len(rows) - 1) * n, len(rows) * n))] if cap else []; return solid("lathe", v, f, mat, smooth)
def column(x, y, high, r, stone, metal, foot=0):
    box(x, y, foot + .35, r * 3.1, r * 3.1, .7, stone, .04); lathe(x, y, [(r * 1.42, foot + .7), (r * 1.5, foot + .85), (r * 1.42, foot + 1.05), (r * 1.2, foot + 1.12)], metal); lathe(x, y, [(r * 1.12, foot + 1.1), (r, foot + 1.5)] + [(r * (1 - .14 * t * t), foot + 1.5 + (high - 3.2) * t) for t in (.2, .4, .6, .8, 1)], stone, 192, .10)
    lathe(x, y, [(r * .92, foot + high - 1.75), (r * 1.0, foot + high - 1.6), (r * .95, foot + high - 1.4), (r * 1.55, foot + high - .7)], metal); box(x, y, foot + high - .35, r * 3.3, r * 3.3, .7, stone, .04)
def prism(p, y0, y1, mat, bevel=.02): n = len(p); return solid("prism", [(a, y0, b) for a, b in p] + [(a, y1, b) for a, b in p], [tuple(range(n)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], mat, bevel=bevel)
def emblem(x, y, z, r, deep, ring, left, right, wings):
    """The sign of the Society as in the game: ring, pyramid with a light and a dark side, three stepped wings on each side."""
    n, inner = 160, .875; rows = [(1, 0), (1, .75), (.985, 1), (.89, 1), (inner, .75), (inner, 0)]; v = [(x + r * q * math.sin(math.tau * i / n), y - deep * d, z + r * q * math.cos(math.tau * i / n)) for q, d in rows for i in range(n)]; m = len(rows); solid("ring", v, [(j * n + i, j * n + (i + 1) % n, (j + 1) % m * n + (i + 1) % n, (j + 1) % m * n + i) for j in range(m) for i in range(n)], ring)
    P = lambda a, b, d: (x + r * a, y - deep * d, z + r * b); top, bl, mid, b0, t0 = P(-.012, .60, .9), P(-.545, -.40, .35), P(.128, -.40, 2.4), P(-.545, -.40, 0), P(-.012, .6, 0); solid("left", [top, bl, mid, b0, t0, P(.128, -.4, 0)], [(0, 1, 2), (1, 0, 4, 3), (1, 3, 5, 2), (0, 2, 5, 4)], left, bevel=.012 * r)
    top, br, mid, b1, t0 = P(.030, .575, .9), P(.560, -.40, .35), P(.168, -.40, 2.4), P(.560, -.40, 0), P(.03, .575, 0); solid("right", [top, br, mid, b1, t0, P(.168, -.4, 0)], [(0, 2, 1), (1, 3, 4, 0), (1, 2, 5, 3), (0, 4, 5, 2)], right, bevel=.012 * r)
    for e in (-1, 1):
        for k in range(3): hi = .272 - k * .222; lo = hi - .132; rim = lambda q: math.sqrt(inner ** 2 - q * q) - .055; side = lambda q: (.60 - q) * .533 + .105; prism([(x + r * e * a, z + r * b) for a, b in ((side(lo), lo), (rim(lo), lo), (rim(hi), hi), (side(hi), hi))], y, y - deep * .8, wings, .012 * r)
def lathe_ring(x, y, z, r0, r1, mat):
    """A flat ring that looks at the camera."""
    n = 128; solid("halo", [(x + q * math.sin(math.tau * i / n), y, z + q * math.cos(math.tau * i / n)) for q in (r0, r1) for i in range(n)], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], mat)
def cloth(x0, y0, x1, y1, lo, hi, folds, deep, mat):
    nx, ny = int(folds * 14), 24; v = []
    for j in range(ny + 1):
        for i in range(nx + 1): u, t = i / nx, j / ny; f = u * folds * math.tau + .7 * math.sin(u * 11) + .3 * math.sin(t * 3 + u * 7); d = math.sin(f) * deep * (.45 + .55 * (1 - t)); dx, dy = x1 - x0, y1 - y0; k = math.hypot(dx, dy); v.append((x0 + dx * u - dy / k * d, y0 + dy * u + dx / k * d, lo + (hi - lo) * t))
    return solid("cloth", v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)], mat, True)
def glowing(name, light, glass, power=1):
    """A painted sheet that shines by itself (light) and colors what stands behind it (glass, 1 is clear)."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); i, g, e, b, a, o = (n.new("ShaderNode" + k) for k in ("TexImage", "TexImage", "Emission", "BsdfTransparent", "AddShader", "OutputMaterial")); i.image, g.image = folk.image(name, light), folk.image("glass", glass); i.extension = g.extension = "EXTEND"; l.new(g.outputs[0], b.inputs[0]); e.inputs[1].default_value = power; l.new(i.outputs[0], e.inputs[0]); l.new(e.outputs[0], a.inputs[0]); l.new(b.outputs[0], a.inputs[1]); l.new(a.outputs[0], o.inputs[0]); return m
def flame(x, y, z, wide, high, seed, power=1):
    """A fire in a bowl: a painted sheet without an edge, that adds light, and colors a bright wall behind it like orange glass. It is turned to the camera once that stands (see the end)."""
    np = folk.np; w, h = 192, 288; rng = np.random.default_rng(seed); v, u = np.mgrid[0:h, 0:w]; u, v = (u + .5) / w * 2 - 1, (v + .5) / h
    def noise(across, up, turn=0):
        """Smooth noise with so many cells, that streams up."""
        a = rng.random((up + 2, across + 2)); p, q = (u + 1) / 2 * across, v * up; i, j = p.astype(int), q.astype(int); p, q = p - i, q - j; p, q = p * p * (3 - 2 * p), q * q * (3 - 2 * q); return (a[j, i] * (1 - p) + a[j, i + 1] * p) * (1 - q) + (a[j + 1, i] * (1 - p) + a[j + 1, i + 1] * p) * q
    sway = ((noise(3, 3) - .5) * .62 + (noise(5, 7) - .5) * .34 + (noise(10, 15) - .5) * .16) * folk.smooth(.05, .8, v); heat = np.zeros((h, w)); low = .03 + .07 * np.clip(abs(u) / .55, 0, 1) ** 2     # its foot is round
    for at, top, broad in ((.02, .97, .24), (-.34, .60, .17), (.36, .68, .17), (.16, .80, .17), (-.16, .76, .17), (.58, .40, .12), (-.58, .36, .12)):     # tongues: where, how high, how broad. Each goes its own way, so that they come apart further up
        t = v / (top * rng.uniform(.80, 1.04)); half = broad * np.clip(1 - t, 0, 1) ** 1.05 * (.80 + 1.6 * np.minimum(t, .22)); c = u + sway * .8 + (noise(2, 4) - .5) * .42 * folk.smooth(.1, .9, t) - at * (.62 + .9 * np.minimum(t, .35)); heat = 1 - (1 - heat) * (1 - .86 * np.clip(1 - (c / np.maximum(half, 1e-3)) ** 2, 0, 1) ** 1.1 * np.clip(1 - t, 0, 1) ** .55)
    heat *= .62 + .62 * noise(6, 5); heat = np.clip(heat * folk.smooth(low - .03, low + .07, v) * folk.smooth(1, .85, abs(u)), 0, 1.1); base = np.exp(-(u / .42) ** 2 - ((v - .12) / .10) ** 2) * folk.smooth(low - .03, low + .05, v)
    c = (heat ** 1.2)[..., None] * lin("ff4a06")[:3] * .9 + (heat ** 2.4)[..., None] * lin("ffa81c")[:3] * 1.5 + (heat ** 5)[..., None] * lin("ffe060")[:3] * 2.2 + (base * .30)[..., None] * lin("ff5a10")[:3]
    m = glowing("flame", c, 1 - np.clip(heat * 1.7, 0, 1)[..., None] * [.08, .55, .985], power)
    o = solid("flame", [(-wide / 2, 0, 0), (wide / 2, 0, 0), (wide / 2, 0, high), (-wide / 2, 0, high)], [(0, 1, 2, 3)], m); q = o.data.uv_layers.new(name="uv"); q.data.foreach_set("uv", [k for f in o.data.loops for k in (o.data.vertices[f.vertex_index].co.x / wide + .5, o.data.vertices[f.vertex_index].co.z / high)]); o.location = (x, y, z); o.visible_shadow = False; return o
def blade():
    """The tool of the miners as somebody paints it by hand: hook, back of the blade and grip, as in FootageSets4Test.Hook. 1 where there is paint, 16 to 9."""
    c, d = folk.np.meshgrid(folk.np.linspace(-1.78, 1.78, 640), folk.np.linspace(-1, 1, 360)); c, d = c * 1.04, d * 1.04; np = folk.np; g, far = np.arctan2(d - .02, c - .02), np.hypot(c - .02, d - .02); q = np.where(g <= -2.6, 1, np.clip((g + .55) / (math.pi + .55), 0, 1)); rim = .80 - .10 * q; wide = .03 + .30 * np.sin(math.pi * np.minimum(1, q * .8 + .06)) ** .8; edge = np.where((g < -.55) & (g > -2.6), -1, np.minimum(rim - far, far - rim + wide)); grip = np.minimum(.085 - abs(c + .42 - .12 * (d + .4)), np.minimum(d + .92, .05 - d)); return np.clip(np.maximum(edge, grip) * 90 + .5, 0, 1)[..., None]
def steps(n, y, wide, deep, rise, run, stone, edge):
    """Steps that get narrower. y is the front of the lowest one."""
    for i in range(n): w = wide - i * run * 1.5; box(0, y + i * run + deep / 2, rise * (i + .5), w, deep, rise, stone, .015); box(0, y + i * run - .004, rise * (i + 1) - .035, w, .02, .05, edge, 0)

# ------------------------------------------------------------ light and camera

def area(at, to, sx, sy, tint, watts):
    d = bpy.data.lights.new("area", "AREA"); d.shape = "RECTANGLE"; d.size, d.size_y = sx, sy; d.color = lin(tint)[:3]; d.energy = watts; o = bpy.data.objects.new("area", d); S.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); o.visible_camera = False; return o
def spot(at, to, angle, tint, watts, size=.3, blend=.4):
    d = bpy.data.lights.new("spot", "SPOT"); d.spot_size = math.radians(angle); d.spot_blend = blend; d.shadow_soft_size = size; d.color = lin(tint)[:3]; d.energy = watts; o = bpy.data.objects.new("spot", d); S.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); return o
def sun(to, tint, power, size=.6):
    d = bpy.data.lights.new("sun", "SUN"); d.color = lin(tint)[:3]; d.energy = power; d.angle = math.radians(size); o = bpy.data.objects.new("sun", d); S.collection.objects.link(o); o.rotation_euler = Vector(to).to_track_quat("-Z", "Y").to_euler()
def air(density, tint="ffffff", box_=(-60, 60, -40, 70, 0, 60), aniso=.35):
    m = bpy.data.materials.new("air"); m.use_nodes = True; t = m.node_tree; t.nodes.remove(t.nodes["Principled BSDF"]); v = t.nodes.new("ShaderNodeVolumeScatter"); v.inputs["Color"].default_value = lin(tint); v.inputs["Density"].default_value = density; v.inputs["Anisotropy"].default_value = aniso; t.links.new(v.outputs[0], t.nodes["Material Output"].inputs["Volume"]); a, b, c, d, e, f = box_; o = box((a + b) / 2, (c + d) / 2, (e + f) / 2, b - a, d - c, f - e, m, 0); o.visible_shadow = False; o.name = "air"  # so that the picture of the distances leaves it out
def world(tint, power): w = bpy.data.worlds.new("w"); S.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = lin(tint); w.node_tree.nodes["Background"].inputs[1].default_value = power
def eye(at, to, wide):
    c = bpy.data.cameras.new("c"); c.sensor_width = 36; c.lens = 18 / math.tan(math.radians(wide) / 2); o = bpy.data.objects.new("c", c); S.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector(to) - Vector(at)).to_track_quat("-Z", "Y").to_euler(); S.camera = o; c.clip_end = 2000; return c

# ------------------------------------------------------------ the three halls

gold = plain("gold", "d6a24a", .24, 1); steel = plain("steel", "6f7888", .30, 1)

def address():
    white = marble("white", "f2efe8", "e4dfd5", "a79d8d", .45, .20, .36); wall = marble("wall", "eae6de", "dcd6cb", "9f9585", .26, .34, .42, 3.2); floor = marble("floor", "ebe7de", "dad4c8", "958a78", .30, .08, .5, 3.0); dark = marble("dark", "3a3632", "2c2926", "b09a70", .3, .12, .5)
    box(0, 14, -.5, 90, 110, 1, floor, 0); box(0, 34, 20, 34, 1, 40, wall, 0)
    # The wall opens into a round niche behind the sign, and light falls into it from above.
    lathe(0, 0, [(.01, 0), (.01, .01)], white, 8)
    for e in (-1, 1): box(e * 27, 34 - 3, 20, 20, 7, 40, wall, .05); box(e * 26, 10, 20, 1, 60, 40, wall, 0)
    for e in (-1, 1):
        for k in range(6): column(e * 12.6, 27 - k * 8.2, 25, 1.35, white, gold)
        box(e * 12.6, 6, 25.9, 4.4, 60, 1.8, white, .06); box(e * 12.6, 6, 27.1, 5.2, 60, .5, gold, .05)
    box(0, 8, 38, 60, 70, 1, wall, 0)
    steps(7, 19.5, 21, 22, .30, .85, white, gold)
    # A strip of dark stone leads to the steps and up to the empty place.
    box(0, 0, .004, 4.4, 39, .008, dark, 0); [box(e * 2.35, 0, .006, .10, 39, .012, gold, 0) for e in (-1, 1)]
    emblem(0, 33.2, 13.0, 6.5, .72, gold, white, white, gold)
    # A line of light behind the ring, so that the sign stands before a halo.
    halo = plain("halo", "ffd9a0", 1, 0, 26); lathe_ring(0, 33.36, 13.0, 6.62, 6.30, halo)
    # Where the Sovereign stands when she speaks: a round plate and nothing else.
    lathe(0, 27.2, [(2.0, 2.1), (2.0, 2.28), (1.9, 2.34)], gold, 96); lathe(0, 27.2, [(1.84, 2.1), (1.84, 2.37)], dark, 96)
    # The bowls stand on the uppermost step, the only one that is deep enough for a foot.
    for e in (-1, 1): lathe(e * 5.95, 25.4, [(.55, 2.1), (.5, 2.2), (.14, 2.5), (.10, 4.2), (.16, 4.3), (.75, 4.7), (.82, 4.85), (.7, 4.85), (.3, 4.65)], gold); flame(e * 5.95, 25.4, 4.72, 1.75, 2.3, 5 + e, .6)
    area((0, 24, 36), (0, 33, 12), 16, 3, "fff3e0", 9500); area((0, 8, 37), (0, 10, 0), 18, 40, "f6f7ff", 8500); sun((.72, .50, -.62), "ffdfae", 0)
    for k in range(5): spot((-22, 22.9 - k * 8.2 - 6, 33), (4, 24 - k * 8.2, 0), 15, "ffdca4", 60000, .5, .25)
    world("dfe6f2", .16); eye((0, -14.5, 2.3), (0, 33, 8.7), 52)

def black():
    stone = marble("stone", "0b0b0d", "141417", "5b5a58", .22, .13, .5, 3.4); step_ = marble("step", "101012", "1a1a1e", "77736a", .3, .10, .5); veil = plain("veil", "08080a", .85); wax = plain("wax", "e8d8b8", .6); wax.node_tree.nodes["Principled BSDF"].inputs["Subsurface Weight"].default_value = .4
    box(0, 14, -.5, 90, 110, 1, stone, 0); box(0, 33, 20, 60, 1, 40, stone, 0); iron = plain("iron", "4d5563", .34, 1); emblem(0, 32.4, 10.9, 5.6, .62, iron, iron, iron, iron)
    for e in (-1, 1):
        for k in range(5): column(e * 14.4, 26 - k * 8.4, 25, 1.35, stone, iron)
        cloth(e * 9.6, 31.4, e * 18, 30.2, .2, 32, 7, .42, veil)
    steps(6, 20.5, 25, 20, .34, 1.25, step_, iron)
    flame = plain("flame", "ffa23c", 1, 0, 110); heart = plain("heart", "ffe2a8", 1, 0, 60)
    for i in range(6):
        for _ in range(34 if i < 5 else 22):
            w = 25 - i * 1.875; x = dice.uniform(-w / 2 + .3, w / 2 - .3)
            if abs(x) < 1.3 and i < 5: continue
            y = 20.5 + i * 1.25 + dice.uniform(.18, 1.0); z = .34 * (i + 1); h = dice.uniform(.10, .55); r = dice.uniform(.045, .075); lathe(x, y, [(r, z), (r, z + h), (r * .7, z + h + .01)], wax, 14); lathe(x, y, [(.008, z + h + .03), (.026, z + h + .07), (.018, z + h + .12), (.002, z + h + .19)], flame, 10)
    spot((-9, -8, 52), (-.4, 32, 11.2), 27, "c4d4f4", 200000, .8, .5); spot((17, 2, 46), (1, 32, 11), 34, "8fa6d8", 80000, .8, .6); [area((e * 17, 11, 37), (e * 14, 31, 10), 6, 6, "7f98cc", 7000) for e in (-1, 1)]     # so high that the polished wall does not mirror them into the camera; area((0, 24, 30), (0, 33, 9), 14, 1.5, "b4c8f0", 2600)
    air(.006, "dfe6ff"); world("6a7a9a", .02); eye((0, -5.5, 2.1), (0, 32, 7.7), 53)

def backdrop(name, x, y, z, wide, high, power):
    """One of the painted skies of paint.py, that shines by itself."""
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n["Principled BSDF"]; i = n.new("ShaderNodeTexImage"); i.image = bpy.data.images.load(str(HERE / name)); i.extension = "EXTEND"; l.new(i.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = power; b.inputs["Base Color"].default_value = (0, 0, 0, 1); b.inputs["Specular IOR Level"].default_value = 0
    o = solid("sky", [(x - wide / 2, y, z), (x + wide / 2, y, z), (x + wide / 2, y, z + high), (x - wide / 2, y, z + high)], [(0, 1, 2, 3)], m); u = o.data.uv_layers.new(name="uv"); u.data.foreach_set("uv", [c for q in o.data.loops for c in ((o.data.vertices[q.vertex_index].co.x - x) / wide + .5, (o.data.vertices[q.vertex_index].co.z - z) / high)]); o.visible_shadow = False; o.visible_diffuse = False

def morning(bowls=2):
    """The hall of the Morning Throne: black marble, columns, and one great window towards the rising sun. The throne stands at y = 30. bowls: how many fires burn on each side, the front ones go first."""
    stone = marble("stone", "19181c", "242329", "8a7a55", .20, .14, .5, 3.6); step_ = marble("step", "26252b", "33323a", "b09a62", .3, .10, .6); seat = marble("seat", "0c0b0d", "17161a", "9a8450", .5, .26, .5); lead = plain("lead", "0c0a09", .5, .6)
    box(0, -6, -.5, 90, 150, 1, stone, 0); high = 44; top = .34 * 8; y = 30.0; n = 40; R = 7.2; head = 26
    for e in (-1, 1): box(e * 22.2, 36, high / 2, 30, 2, high, stone, 0); box(e * 25, 0, high / 2, 1, 90, high, stone, 0)
    arch = [(-R - .02, high), (-R - .02, head)] + [(-R * math.cos(math.pi * i / n), head + R * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(R + .02, head), (R + .02, high)]
    for i in range(len(arch) - 1): (a, b), (c, d) = arch[i], arch[i + 1]; solid("arch", [(a, 35, b), (c, 35, d), (c, 35, high), (a, 35, high), (a, 37, b), (c, 37, d)], [(0, 1, 2, 3), (0, 4, 5, 1)], stone)
    # The bars of the window rise like rays from the place of the throne.
    for i in range(-2, 3): h = head + math.sqrt(max(0, R * R - (i * 2.4) ** 2)); box(i * 2.4, 36, h / 2, .24, .3, h, lead, 0)
    for q in range(1, 7): z = q * 4.6; w = R if z < head else math.sqrt(max(0, R * R - (z - head) ** 2)); box(0, 36, z, 2 * w, .3, .20, lead, 0)
    for i in range(n): a, b = math.pi * i / n, math.pi * (i + 1) / n; solid("rim", [(-(R + q) * math.cos(t), yy, head + (R + q) * math.sin(t)) for yy in (34.6, 35.05) for q in (0, .8) for t in (a, b)], [(0, 1, 3, 2), (0, 4, 5, 1), (2, 3, 7, 6)], gold)
    for e in (-1, 1): box(e * (R + .4), 34.82, head / 2, .8, .45, head, gold, .03)
    for e in (-1, 1):
        for k in range(8): column(e * 13.4, 29 - k * 8.6, 38, 1.55, stone, gold)
        box(e * 13.4, -4, 39, 4.8, 80, 2, stone, .05); box(e * 13.4, -4, 40.2, 5.4, 80, .5, gold, .05); [box(e * 3.0, -12, .005, .16, 62, .01, gold, 0)]
    steps(8, 19.8, 21, 17, .34, .95, step_, gold)
    # A block of black onyx twice as high as a Gold, and the rays of a sun that rises behind it.
    box(0, y, top + .5, 3.6, 2.8, 1.0, seat, .05); box(0, y + 1.1, top + 3.7, 3.2, .6, 6.2, seat, .05); prism([(-1.6, top + 6.8), (1.6, top + 6.8), (0, top + 9.6)], y + .8, y + 1.4, seat, .04)
    for e in (-1, 1): box(e * 1.62, y - .1, top + 1.6, .44, 2.4, 1.2, seat, .05); box(e * 1.62, y - .1, top + 2.24, .52, 2.5, .12, gold, .03); box(e * 1.62, y - 1.36, top + 1.55, .5, .12, 1.3, gold, .03); box(e * 1.60, y + .76, top + 3.9, .12, .10, 5.8, gold, .01); prism([(e * 1.66, top + 6.8), (e * 1.54, top + 6.8), (0, top + 9.45), (0, top + 9.66)], y + .72, y + .82, gold, 0)
    box(0, y - .1, top + 1.05, 2.6, 2.3, .16, plain("cushion", "5a1420", .7), .06); z = top + 4.0
    for i in range(25): a = math.pi * i / 24; r0, r1 = 3.4, 7.4 if i % 2 == 0 else 5.6; c, s_ = math.cos(a), math.sin(a); w0, w1 = .15, .03; prism([(c * r0 - s_ * w0, z + s_ * r0 + c * w0), (c * r0 + s_ * w0, z + s_ * r0 - c * w0), (c * r1 + s_ * w1, z + s_ * r1 - c * w1), (c * r1 - s_ * w1, z + s_ * r1 + c * w1)], y + 1.5, y + 1.66, gold, 0)
    for i in range(48): a, b = math.pi * i / 48, math.pi * (i + 1) / 48; prism([(math.cos(a) * 3.2, z + math.sin(a) * 3.2), (math.cos(a) * 3.5, z + math.sin(a) * 3.5), (math.cos(b) * 3.5, z + math.sin(b) * 3.5), (math.cos(b) * 3.2, z + math.sin(b) * 3.2)], y + 1.45, y + 1.7, gold, 0)
    for e in (-1, 1):
        for k in range(2 - bowls, 2): x, yy = e * (8.9 - 1.1 * k - 1.0 * (bowls == 1)), 21.4 + 3.2 * k; zz = on_steps(x, yy); lathe(x, yy, [(.5, zz), (.45, zz + .1), (.12, zz + .3), (.10, zz + 2.4), (.8, zz + 2.9), (.86, zz + 3.0), (.7, zz + 3.0), (.3, zz + 2.85)], gold); flame(x, yy, zz + 2.86, 1.6, 1.9, 7 + e + 3 * k); area((x, yy, zz + 3.9), (x, yy, zz + 9), .6, .6, "ff9a48", 120)
    backdrop("dawn.png", 0, 92, -9, 46, 76, .95); world("6f86b8", .05)
    sun((-.13, -.95, -.29), "ffc583", 7.5, .8); area((0, -4, 43), (0, 4, 0), 20, 60, "9fb4e6", 9000); area((-4, -24, 26), (0, 30, 7), 12, 12, "d8e0f6", 8000); S.collection.objects[-1].visible_glossy = False
    for e in (-1, 1):
        area((e * 23.5, -4, 30), (e * 13, -4, 12), 70, 6, "8fa6dc", 16000)
        for k in range(8): spot((e * 11.0, 28 - k * 8.6, .3), (e * 12.9, 29.2 - k * 8.6, 16), 62, "ffbe7c", 3200, .3, .9)

def on_steps(x, y): return max([0] + [.34 * (i + 1) for i in range(8) if y >= 19.8 + .95 * i and abs(x) + .3 < (21 - i * 1.425) / 2])      # how high the steps of the throne are at this point
def throne():
    morning(); air(.0011, "ffe9cc", aniso=.5)
    for e in (-1, 1): [folk.stand("palace_guard", e * x, y, on_steps(x, y), 0, "3f2450", "halberd", .3 + .1 * k) for k, (x, y) in enumerate(((10.4, 18.0), (7.3, 20.4), (6.1, 23.9)))]
    eye((.9, -21, 1.55), (0, 32, 9.6), 47)

def oath():
    morning(1); air(.0011, "ffe9cc", aniso=.5); tone = ["cfc6b4", "2a2a31", "d8ab4e", "6e1c22", "2a2a31", "2c4270"]
    for r in range(5):
        for i in range(12): x = (i - 5.5) * 1.42 + (.9 if i > 5 else -.9); k = r * 12 + i; folk.stand("gold_knight" if (i * 5 + r * 3) % 7 else "gold_knight_f", x + .10 * dice.uniform(-1, 1), 17.0 - r * 2.0 + .1 * dice.uniform(-1, 1), 0, 180 + dice.uniform(-3, 3), tone[(i // 3 + (r // 3) * 2) % 6], "kneels" if (k * 7) % 5 else "vows", round((k * .37) % 1 * 7) / 7)
    folk.stand("gold_lord", 0, 27.4, .34 * 8, 0, "e6e0d2", "calls", .4); [folk.stand("palace_guard", e * (7.2 - k * .9), 20.4 + k * 3.4, on_steps(7.2 - k * .9, 20.4 + k * 3.4), 0, "3f2450", "halberd", .3) for e in (-1, 1) for k in range(2)]
    area((-9, -14, 14), (0, 8, .5), 9, 9, "cdd8f6", 5200); import portrayed; portrayed.oath(S, area)

def praetorians():
    morning(); air(.0011, "ffe9cc", aniso=.5)
    for e in (-1, 1):
        for k in range(9): folk.stand("palace_guard", e * 2.55, -4.2 + k * 2.7, 0, -e * 24, "4a2a63", "halberd", .2 + .07 * k)
        for k in range(5): folk.stand("giant_black", e * 4.6, -2.2 + k * 5.2, 0, -e * 20, "35203f", "guards", .5)
    area((-13, -16, 9), (1, -1, 1.8), 7, 7, "b9cdfb", 2600); eye((-.35, -12.2, .95), (.12, 24, 5.4), 46)

def senate_1():
    white = marble("white", "f1eee7", "e2ddd2", "a99f8f", .45, .22, .36); wall = marble("wall", "e6e1d8", "d6cfc3", "9f9585", .26, .34, .42, 2.6); dark = marble("dark", "17171c", "101014", "a8905e", .3, .12, .5); r0, wide, rise = 8.4, 2.05, 1.08
    # Ten levels, a funnel of white stone. The benches have the next level for a back.
    box(0, 0, -.25, 18, 18, .5, dark, 0); ring = []
    for i in range(10): r, z = r0 + i * wide, .55 + i * rise; ring += [(r, z), (r + 1.0, z), (r + 1.0, z + .44), (r + wide, z + .44)]
    lathe(0, 0, [(r0, 0)] + ring + [(r0 + 10 * wide, .55 + 10 * rise), (r0 + 10 * wide + 4, .55 + 10 * rise)], white, 192, smooth=False, cap=False)
    for i in range(11): r, z = r0 + i * wide, .55 + i * rise; lathe(0, 0, [(r - .03, z - .09), (r - .03, z + .012), (r + .10, z + .012), (r + .10, z - .02)], gold, 192, smooth=False, cap=False)
    aisles = [math.pi / 2 + math.pi / 4 + k * math.pi / 2 for k in range(4)] + [math.pi / 2]     # where stairs run down between the benches
    for a in aisles:
        c, s_ = math.cos(a), math.sin(a)
        for i in range(30): r = r0 - .35 + i * wide / 3; o = box(0, 0, 0, wide / 3 + .02, 1.7, .36, white, .01); o.location = (c * (r + wide / 6), s_ * (r + wide / 6), .36 * (i + 1) - .17 + .02); o.rotation_euler = (0, 0, a)
    # Wall, columns and dome.
    rim = r0 + 10 * wide + 3.4; base = .55 + 10 * rise; lathe(0, 0, [(rim, base - 1), (rim, base + 13)], wall, 192, cap=False)
    for k in range(32): a = math.tau * (k + .5) / 32; x, y = math.cos(a) * (rim - 1.6), math.sin(a) * (rim - 1.6); lathe(x, y, [(.95, base), (.95, base + .3), (.72, base + .45), (.70, base + 1), (.62, base + 9.6)], white, 40, .10, 16); lathe(x, y, [(.63, base + 9.5), (.72, base + 9.7), (.66, base + 9.9), (1.0, base + 10.5)], gold, 40)
    lathe(0, 0, [(rim - 2.8, base + 10.5), (rim - 2.8, base + 11.7), (rim - 3.1, base + 11.9), (rim - 3.1, base + 12.3), (rim, base + 12.3)], white, 192, smooth=False, cap=False); lathe(0, 0, [(rim - 2.84, base + 10.9), (rim - 2.84, base + 11.2), (rim - 2.7, base + 11.2)], gold, 192, smooth=False, cap=False)
    R = rim - 1.2; O = 6.0; prof = [(R * math.cos(t), base + 12.3 + 13.5 * math.sin(t)) for t in [math.pi / 2 * j / 24 for j in range(25)] if R * math.cos(t) > O]; lathe(0, 0, prof, wall, 96, cap=False)
    for k in range(32):
        a = math.tau * k / 32; c, s_ = math.cos(a), math.sin(a)
        for (p, z), (q, w) in zip(prof[:-1], prof[1:]): n = Vector((c * (q - p), s_ * (q - p), w - z)); v = [(c * g - s_ * h, s_ * g + c * h, m) for g, m, h in ((p - .25, z - .2, -.16), (p - .25, z - .2, .16), (q - .25, w - .2, .16), (q - .25, w - .2, -.16))]; solid("rib", v, [(0, 1, 2, 3)], gold)
    # The pyramid over everybody, on a plate of dark stone between the columns.
    y = rim - 2.9; box(0, y + .5, base + 5.6, 10.4, .8, 10.4, dark, .06); emblem(0, y, base + 5.6, 4.6, .55, gold, white, white, gold)
    # The podium.
    lathe(0, 0, [(3.3, 0), (3.3, .28), (2.5, .28), (2.5, .56), (1.8, .56), (1.8, .84), (.01, .84)], white, 96, smooth=False); [lathe(0, 0, [(r + .02, z - .06), (r + .02, z + .01), (r - .06, z + .012)], gold, 96, smooth=False, cap=False) for r, z in ((3.3, .28), (2.5, .56), (1.8, .84))]
    lathe(0, 0, [(5.3, .006), (5.6, .006)], gold, 96, smooth=False, cap=False); prism([(-.8, .84), (.8, .84), (.62, 1.9), (-.62, 1.9)], -1.05, -.55, white, .03); box(0, -.80, 1.93, 1.5, .7, .06, gold, .02)
    folk.stand("gold_lord", 0, .1, .84, 0, "17171d", "calls", .4); [folk.stand("palace_guard", 4.4 * math.cos(a), 4.4 * math.sin(a), 0, math.degrees(a) + 90, "3f2450", "halberd", .3) for a in (math.pi * .30, math.pi * .70, -.2 * math.pi, 1.2 * math.pi)]
    who = [("gold_lord", "e4ded0"), ("gold_lady", "ddd6c6"), ("gold_officer", "e6e0d4"), ("gold_lord", "17171d"), ("gold_lady", "8a6a34"), ("gold_officer_f", "e6e0d4"), ("gold_lord", "3a2028"), ("gold_officer", "17171d"), ("gold_lady", "28344a")]; does = ["sits", "sits_l", "sits_r", "sits_up", "sits", "sits_l", "sits"]
    for i in range(10):
        r = r0 + i * wide + 1.28; n = int(math.tau * r / .92)
        for k in range(n):
            a = math.tau * (k + .3 * (i % 3)) / n; d = min(abs((a - q + math.pi) % math.tau - math.pi) for q in aisles)
            if d * r < 1.25 or dice.random() < .13: continue
            f, p = who[dice.randrange(9)]; x, y = r * math.cos(a), r * math.sin(a)
            if (x - 2.6) ** 2 + (y + 23.4) ** 2 < 2.2: continue
            up = dice.random() < .035; folk.stand(f, x, y, .55 + i * rise - (0 if not up else 0), math.degrees(a) - 90, p, ("calls" if dice.random() < .4 else "speaks") if up else does[dice.randrange(7)], dice.randrange(4) / 4 + .1) if not up else folk.stand(f, x - .75 * math.cos(a), y - .75 * math.sin(a), .55 + i * rise, math.degrees(a) - 90, p, "calls" if dice.random() < .5 else "speaks", .4)
    spot((3, 3, base + 40), (0, 0, 0), 19, "fff0d8", 150000, .5, .5); area((0, 0, base + 24.5), (0, 0, 0), 11, 11, "dfe8ff", 2300); area((0, -8, base + 11), (0, rim, base + 5), 14, 3, "ffdcae", 1500)
    for k in range(16): a = math.tau * (k + .5) / 16; spot((math.cos(a) * (rim - 3.2), math.sin(a) * (rim - 3.2), base + .3), (math.cos(a) * (rim - .3), math.sin(a) * (rim - .3), base + 9), 70, "ffc98a", 700, .3, .8)
    air(.0024, "fff4e4", (-32, 32, -32, 32, 0, 40), .4); world("cfdcf2", .10); eye((2.6, -23.4, 10.5), (-.4, 8, 6.0), 70)

def kneel():
    morning(); air(.0011, "ffe9cc", aniso=.5); import portrayed; portrayed.kneel(S, area)
    [folk.stand("palace_guard", .95 + e * (2.25 + .75 * k), 22.2 + k * 2.85, .34 * (3 + 3 * k), 0, "3f2450", "halberd", .3) for e in (-1, 1) for k in range(2)]

def lights(n, y, tall):
    """A city far away at night: towers and their windows."""
    dark = plain("tower", "0c1220", .8); lit = [plain(f"lit{k}", c, 1, 0, 9) for k, c in enumerate(("ffc27a", "ffe2b0", "9fc4ff"))]
    panes = ([], [], [])
    for _ in range(n):
        x, w, h, d = dice.uniform(-60, 60), dice.uniform(2.5, 6), tall * dice.uniform(.25, 1) ** 1.6, dice.uniform(0, 30); box(x, y + d, h / 2 - 20, w, w, h + 40, dark, 0)
        for _ in range(int(h * w * .35)): a, b = x + dice.uniform(-.45, .45) * w, dice.uniform(-16, h); panes[dice.randrange(3)].extend([(a + e * .17, y + d - w / 2 - .05, b + f * .11) for e, f in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
    for v, m in zip(panes, lit): solid("panes", v, [(q, q + 1, q + 2, q + 3) for q in range(0, len(v), 4)], m)

def bribe():
    stone = marble("stone", "aeb4bd", "9aa1ac", "5c6470", .4, .30, .4); floor = marble("floor", "3a3f49", "2d323b", "7d8590", .3, .10, .5, 1.6); dark = plain("dark", "15181f", .7); wood = plain("wood", "42200f", .36, 0, 0, .5)
    box(0, 10, -.5, 60, 60, 1, floor, 0)
    for i in range(5): column(-9.1 + i * 4.9, 4.2, 9, .62, stone, plain("bronze", "7a5a34", .35, 1))
    for i in range(5): column(-9.1 + i * 4.9, 10.5, 9, .62, stone, gold)
    box(0, 4.2, 9.6, 40, 2.4, 1.4, stone, .05); box(0, 10.5, 9.6, 40, 2.4, 1.4, stone, .05); box(0, 7.3, 10.6, 40, 9, .8, dark, 0)
    for i in range(27): lathe(-9.1 + i * .7, 12.4, [(.10, 0), (.10, .1), (.05, .25), (.12, .5), (.05, .8), (.10, .95), (.10, 1.0)], stone, 14)
    box(0, 12.4, 1.06, 40, .34, .14, stone, .02); lights(60, 90, 52); backdrop("dusk.png", 0, 150, -40, 260, 130, .10)
    import portrayed; (x, y, z), a = portrayed.bribe(S, area); before = set(S.collection.objects)
    # The small box, with something in it that shines. It lies in the hands of whoever gives it, and is turned the way he stands.
    c, s_ = math.cos(a), math.sin(a); at = lambda a, b, h: (x + a * c - b * s_, y + a * s_ + b * c, z + h); lid = math.radians(-112); n = 32
    def part(a, b, h, sx, sy, sz, mat, bevel=.003): o = box(0, 0, 0, sx, sy, sz, mat, bevel); o.location = at(a, b, h); o.rotation_euler = (0, 0, math.atan2(s_, c))
    def bow(a0, a1, q0, q1, mat):
        """A piece of the arched lid, from its closed place turned open around the hinge at the back."""
        v = []
        for a in (a0, a1):
            for q in (q0, q1): v += [at(a, .083 + b * math.cos(lid) - h * math.sin(lid), .100 + b * math.sin(lid) + h * math.cos(lid)) for b, h in ((-.083 + q * math.cos(math.pi * i / n), q * math.sin(math.pi * i / n)) for i in range(n + 1))]
        k = n + 1; solid("bow", v, [f for i in range(n) for f in ((i, i + 1, k + i + 1, k + i), (2 * k + i, 2 * k + i + 1, 3 * k + i + 1, 3 * k + i), (i, i + 1, 2 * k + i + 1, 2 * k + i), (k + i, k + i + 1, 3 * k + i + 1, 3 * k + i))] + [(0, k, 3 * k, 2 * k), (n, k + n, 3 * k + n, 2 * k + n)], mat, True)
    part(0, 0, .006, .30, .166, .012, wood); bow(-.15, .15, .076, .083, wood)
    for e in (-1, 1):
        part(0, e * .078, .05, .30, .010, .10, wood); part(e * .145, 0, .05, .010, .166, .10, wood); bow(e * .15, e * .141, .001, .083, wood)
        part(e * .105, -.0845, .05, .020, .004, .104, gold, .001); bow(e * .095, e * .115, .074, .0855, gold)
    part(0, 0, .098, .306, .172, .006, gold, .001); velvet = plain("velvet", "3a0a14", .9); part(0, 0, .06, .28, .15, .07, velvet, 0); bow(-.140, .140, .070, .0755, velvet); part(0, -.086, .086, .034, .006, .034, gold)
    # Coins with a rim and the pyramid on both sides.
    coin = plain("coin", "ffd070", .22, 1); m = lathe(0, 0, [(.0150, -.0007), (.0156, -.0014), (.0172, -.0012), (.0176, 0), (.0172, .0012), (.0156, .0014), (.0150, .0007)], coin, 40, smooth=False); v = [(q * math.sin(math.tau * i / 3), q * math.cos(math.tau * i / 3) - .001, h) for h, q in ((-.0014, .009), (.0014, .009)) for i in range(3)]; w = solid("sign", v, [(0, 1, 2), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], coin)
    for i in range(210):
        a, b = dice.uniform(-.128, .128), dice.uniform(-.066, .066); p = at(a, b, .092 + .060 * max(0, 1 - (a / .15) ** 2 - (b / .095) ** 2) * dice.uniform(.45, 1)); e = (dice.uniform(-.55, .55), dice.uniform(-.55, .55), dice.uniform(0, 6))
        for q in (m, w): o = bpy.data.objects.new("coin", q.data); S.collection.objects.link(o); o.location = p; o.rotation_euler = e; o.scale = (1.22,) * 3
    for o in (m, w): bpy.data.objects.remove(o)
    small = folk.Matrix.Translation((x, y, z)) @ folk.Matrix.Scale(.84, 4) @ folk.Matrix.Translation((-x, -y, -z)); [o.__setattr__("matrix_basis", small @ o.matrix_basis) for o in set(S.collection.objects) - before]
    area(at(0, -.03, .17), at(0, 0, 2), .20, .08, "ffc26a", 1.6); area(at(.05, -.35, .50), at(0, 0, .1), .25, .25, "fff0d4", 3); area(at(-.25, -1.1, .30), at(0, 0, .04), .3, .3, "ffd2a4", 3.2); sun((-.50, -.66, -.42), "a9c4ff", 5, 1); area((6, -5, 4.5), (0, 0, 1.2), 3, 3, "8fb0f0", 150); area((-5, 6.6, 3.4), (-.4, 0, 1.4), 1.4, 2.4, "ffb468", 150)
    air(.010, "a9bfe8", (-30, 30, -6, 30, 0, 12), .5); world("3a5488", .10)

def treaty():
    stone = marble("stone", "3b3a40", "2f2e34", "8d8676", .3, .22, .45, 3); floor = marble("floor", "2a2930", "201f25", "8a8170", .3, .10, .5, 2); top = marble("top", "141316", "1c1b20", "a08d5c", .7, .07, .5); lead = plain("lead", "17130f", .5, .7); wood = plain("wood", "3a2013", .4, 0, 0, .5); leather = plain("leather", "2a1512", .5); paper = plain("paper", "f3e9d2", .8); wax = plain("wax", "7a0f14", .35)
    box(0, 8, -.5, 50, 60, 1, floor, 0); y = 15
    for i in range(6): x = -12.5 + i * 5; box(x, y, 6, 1.3, 1.4, 12, stone, .05); box(x, y - .72, 6, .16, .06, 12, gold, 0)
    box(0, y, 11.2, 40, 1.5, 2.4, stone, .05); box(0, y, .4, 40, 1.5, .8, stone, .05); [box(0, y + .3, z, 40, .10, .10, lead, 0) for z in (4.2, 7.6)]; [box(-15 + i * 1.25, y + .3, 6, .08, .10, 12, lead, 0) for i in range(25)]
    for e in (-1, 1): box(e * 13, 4, 6, 1, 40, 12, stone, 0); [box(e * 12.4, -2 + k * 5, 6, .5, .9, 12, gold if k % 2 else stone, .03) for k in range(4)]
    box(0, 4, 12.4, 30, 40, .6, stone, 0); backdrop("dusk.png", 0, 70, -14, 74, 34, 1.7)
    box(0, 4.6, .98, 2.9, 12.4, .12, top, .03); box(0, 4.6, .90, 2.7, 12.2, .08, gold, .02); [box(0, -.4 + k * 5, .43, 1.5, .6, .86, stone, .04) for k in range(3)]
    left = [("gold_lord", "6d1522", "sits_r"), ("gold_officer", "7a1a26", "sits"), ("gold_lady", "8a2430", "sits_r"), ("gold_officer", "6d1522", "sits_l"), ("gold_lord", "5a1018", "sits")]; right = [("gold_lady", "e6e0d4", "sits_l"), ("gold_officer_f", "e6e0d4", "sits_up"), ("gold_lord", "ddd6c6", "sits"), ("gold_officer", "e6e0d4", "sits_r"), ("gold_lord", "e0d9ca", "sits_l")]
    for e, side in ((-1, left), (1, right)):
        for k, (f, p, w) in enumerate(side):
            yy = 1.0 + k * 2.1; folk.stand(f, e * 2.12, yy, 0, -e * 90, p, w, .13 + .2 * k); box(e * 2.35, yy, .50, .72, .74, .10, leather, .03); box(e * 2.62, yy, .92, .10, .76, 1.84, wood, .03); box(e * 2.56, yy, 1.05, .06, .62, 1.2, leather, .03); box(e * 2.62, yy, 1.86, .13, .80, .07, gold, .01); [box(e * 2.35 + a * .32, yy + b * .32, .23, .06, .06, .46, wood, 0) for a in (-1, 1) for b in (-1, 1)]
        for k in range(4): folk.stand("gold_knight_helm" if k % 2 else "palace_guard", e * 6.6, 1.5 + k * 3.4, 0, -e * 70, "5a1420" if e < 0 else "d9d2c4", "halberd", .3)
    folk.stand("white_f", 0, 12.2, 0, 0, "f1ede2", "bears", .4)
    def sheet(x, y, w, d, a, z=1.046): o = box(0, 0, 0, w, d, .006, paper, 0); o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(a)); return o
    sheet(.05, .75, .62, .88, 5); lathe(.20, .52, [(.055, 1.05), (.06, 1.058), (.045, 1.068)], wax, 24); [sheet(*q) for q in ((-.75, 1.4, .3, .42, -12), (.8, 2.4, .3, .42, 10), (-.8, 3.6, .3, .42, 4), (.72, 4.9, .3, .42, -8), (.1, 3.2, .4, .56, -4), (-.7, 6.6, .3, .42, 9))]; o = box(0, 0, 0, .012, .30, .012, gold, 0); o.location = (-.22, .60, 1.07); o.rotation_euler = (0, 0, .5)
    fire = plain("fire", "ffb050", 1, 0, 60); candle = plain("candle", "f0e2c0", .6)
    for k, (x, yy) in enumerate(((0, 2.3), (0, 5.4), (0, 8.4))):
        lathe(x, yy, [(.16, 1.04), (.15, 1.07), (.03, 1.10), (.025, 1.34), (.05, 1.36)], gold, 32)
        for a in (-.17, 0, .17): lathe(x + a, yy, [(.04, 1.36), (.02, 1.40), (.018, 1.41)], gold, 16); lathe(x + a, yy, [(.016, 1.41), (.016, 1.58 + .05 * (a == 0))], candle, 12); lathe(x + a, yy, [(.002, 1.60 + .05 * (a == 0)), (.012, 1.63 + .05 * (a == 0)), (.002, 1.69 + .05 * (a == 0))], fire, 10)
        box(x, yy, 1.38, .36, .02, .02, gold, 0); area((x, yy, 1.8), (x, yy, 0), .3, .3, "ffb566", 26)
    sun((-.12, -.94, -.16), "ff9a52", 3.2, 1.5); area((-3, -3, 7), (0, 3, 1), 6, 4, "ffdcb4", 420); area((8, 3, 9), (0, 4, 1), 5, 5, "8fa8e0", 260); air(.006, "ffcf9e", (-12, 12, -5, 14.5, 0, 12), .5); world("5a6a94", .12); eye((.60, -3.3, 2.25), (-.06, 6, 1.45), 50)

def strike_1():
    rock = plain("rock", "6a4634", .9); t = rock.node_tree; n, l = t.nodes, t.links; no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 1.1; no.inputs["Detail"].default_value = 12; no.inputs["Roughness"].default_value = .68; co = n.new("ShaderNodeTexCoord"); l.new(co.outputs["Object"], no.inputs["Vector"]); bu = n.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = 1; bu.inputs["Distance"].default_value = .5; l.new(no.outputs[0], bu.inputs["Height"]); l.new(bu.outputs[0], n["Principled BSDF"].inputs["Normal"]); ra = n.new("ShaderNodeValToRGB"); l.new(no.outputs[0], ra.inputs[0]); ra.color_ramp.elements[0].position = .35; ra.color_ramp.elements[0].color = lin("4a2f24"); ra.color_ramp.elements[1].position = .68; ra.color_ramp.elements[1].color = lin("8c5f46"); l.new(ra.outputs[0], n["Principled BSDF"].inputs["Base Color"])
    iron = plain("iron", "8a7460", .5, .75); t = iron.node_tree; n, l = t.nodes, t.links; no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = .5; no.inputs["Detail"].default_value = 9; co = n.new("ShaderNodeTexCoord"); l.new(co.outputs["Object"], no.inputs["Vector"]); ra = n.new("ShaderNodeValToRGB"); l.new(no.outputs[0], ra.inputs[0]); ra.color_ramp.elements[0].position = .36; ra.color_ramp.elements[0].color = lin("6a4834"); ra.color_ramp.elements[1].position = .74; ra.color_ramp.elements[1].color = lin("a39382"); l.new(ra.outputs[0], n["Principled BSDF"].inputs["Base Color"])
    from mathutils import noise
    def rough(p, k, a): return noise.fractal(Vector(p) * k, 1, 2, 5) * a
    m = 110; v = [((i / m - .5) * 120, (j / m) * 90 - 12, rough(((i / m) * 120, (j / m) * 90, 0), .16, .32)) for j in range(m + 1) for i in range(m + 1)]; solid("ground", v, [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(m) for i in range(m)], rock, True)
    m, h = 420, 130; v = []
    for j in range(h + 1):
        for i in range(m + 1): a = math.pi * (i / m * 1.5 - .25); q = Vector((math.cos(a) * 4, math.sin(a) * 4, j / h * 2.2)); r = 41 - 5 * noise.ridged_multi_fractal(q, .8, 2.1, 6, 1, 2) - 3.4 * abs(noise.fractal(q * 3.1, .7, 2.2, 6)) - 1.2 * (int(j / h * 9 + noise.noise(q * 1.5) * 1.4) % 2) - 9 * (j / h) ** 2.4 * 1.8; v.append((math.cos(a) * r, 14 + math.sin(a) * r, j / h * 46 - 1))
    solid("cave", v, [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(h) for i in range(m)], rock, True)
    o = folk.piece("famous1.glb", "claw_drill", iron); o.location = (3.0, 31, 26.5); o.scale = (.265,) * 3; o.rotation_euler = (0, 0, .5); lamp = plain("lamp", "ffa850", 1, 0, 16)
    tone = ["7a3a24", "6a3a2a", "5a3a2c", "6e3a2a", "57483c"]; 
    # They sit on the bare ground: knees drawn up, or one leg stretched out.
    knees = folk.P(ll=(2.22, 1.72, 0), lr=(2.12, 1.50, 0), al=(1.0, .10, .42, .55), ar=(1.0, .10, .42, .55), sp=(.24, 0, 0, .10), drop=.42); tired = folk.P(ll=(2.10, 1.45, 0), lr=(2.24, 1.80, 0), al=(.98, .08, .50, .75), ar=(.98, .08, .50, .75), sp=(.36, 0, 0, .38), drop=.42); leg = folk.P(ll=(2.24, 1.78, 0), lr=(1.52, .06, 0), al=(1.0, .10, .42, .55), ar=(.10, .22, .30, .1), sp=(.10, .10, .2, .02), drop=.42)
    row = [("miner_m", knees), ("miner_f", tired), ("miner_m", leg), ("red_man", tired), ("miner_m", tired), ("miner_f", leg), ("red_man", knees), ("miner_f", knees)]
    for r in range(9):
        for i in range(17 + r): 
            x = (i - 8 - r / 2) * 1.35 + dice.uniform(-.3, .3); y = 2.6 + r * 1.75 + dice.uniform(-.3, .3)
            if dice.random() < .12 or (y < 4.6 and abs(x - .5) < 1.9): continue
            f, p = row[dice.randrange(8)]; z = rough((x + 60, y + 12, 0), .16, .32); folk.stand(f, x, y, z, dice.uniform(-28, 28), tone[dice.randrange(5)], p, dice.randrange(5) / 5 + .1)
            if dice.random() < .16: lathe(x + .5, y - .5, [(.05, z), (.05, z + .16)], lamp, 10)
    for x, y, a, f in ((-1.75, 1.9, 10, "miner_m"), (3.0, 2.2, -18, "miner_f")): folk.stand(f, x, y, rough((x + 60, y + 12, 0), .16, .32), a, "7a3a24", "waits", .3 + a / 60)
    # What they have laid down.
    for i in range(13): o = box(0, 0, 0, .05, dice.uniform(.9, 1.4), .05, iron, .01); o.location = (.55 + dice.uniform(-.55, .55), 1.1 + dice.uniform(-.35, .35), .12 + .05 * (i // 4)); o.rotation_euler = (dice.uniform(-.1, .1), 0, dice.uniform(-1.3, 1.3))
    for x, y in ((-.25, .75), (.65, .55), (1.45, .95), (.35, 1.75)): lathe(x, y, [(.10, .08), (.10, .13), (.07, .14), (.07, .32), (.10, .33), (.08, .38), (.02, .42)], iron, 18); lathe(x, y, [(.071, .16), (.071, .30)], lamp, 18)
    area((.6, .4, .9), (.7, 3, .9), .8, .5, "ffa850", 170)
    for x, y, z, p in ((-17, 22, 8, 2600), (20, 27, 11, 2600), (-27, 36, 15, 3600), (27, 40, 13, 3600), (3, 45, 7, 6000)): lathe(x, y, [(.02, z), (.35, z + .1), (.35, z + .35), (.02, z + .5)], lamp, 16); d = bpy.data.lights.new("p", "POINT"); d.energy = p; d.color = lin("ff9c48")[:3]; d.shadow_soft_size = .4; q = bpy.data.objects.new("p", d); S.collection.objects.link(q); q.location = (x, y - .7, z)
    spot((-12, 4, 34), (3, 27, 8), 34, "ffe0b4", 90000, .6, .5); spot((18, 38, 40), (3, 26, 6), 44, "9fc0ff", 150000, .6, .5); area((-9, -7, 7), (0, 4, 1), 4, 4, "ffc890", 1500); area((10, -6, 9), (0, 5, 1), 5, 5, "8fb0e8", 1500)
    air(.0021, "ffdcb8", (-45, 45, -14, 60, -1, 46), .4); world("4a3a34", .06); eye((.55, -6.4, 1.75), (1.0, 18, 3.5), 55)
def plague():
    """A ward at night. What happens behind the curtains is only seen as shadows on them."""
    tile = marble("tile", "56604f", "4c5547", "39402f", .5, .16, .3, .8); wall = plain("wall", "5e6a5a", .7); steel_ = plain("steel_", "8d958c", .35, .9); linen = plain("linen", "cfd6c4", .9); veil = bpy.data.materials.new("veil"); veil.use_nodes = True; n, l = veil.node_tree.nodes, veil.node_tree.links; n.clear(); a, b, m, o = n.new("ShaderNodeBsdfDiffuse"), n.new("ShaderNodeBsdfTranslucent"), n.new("ShaderNodeMixShader"), n.new("ShaderNodeOutputMaterial"); a.inputs[0].default_value = lin("b9c4a4"); b.inputs[0].default_value = lin("e6efcc"); m.inputs[0].default_value = .72; l.new(a.outputs[0], m.inputs[1]); l.new(b.outputs[0], m.inputs[2]); l.new(m.outputs[0], o.inputs[0])
    box(0, 4, -.5, 60, 40, 1, tile, 0); box(0, 11, 3, 60, .5, 6, wall, 0); box(0, 4, 5.4, 60, 40, .5, wall, 0); [box(-15 + i * 5, 4, 4.95, .35, 30, .5, steel_, .02) for i in range(7)]; box(0, 3.6, 3.28, 60, .06, .06, steel_, 0); tube = plain("tube", "e9f5dc", 1, 0, 14)
    for k in range(-3, 4):
        x = k * 4.6; cloth(x - 2.05, 3.6, x + 2.05, 3.6, .38, 3.24, 8, .10, veil); [box(x + e * 2.3, 7, 1.9, .10, 6.6, 3.8, wall, 0) for e in (-1, 1)]
        box(x - .3, 6.4, .62, 2.3, 1.0, .10, steel_, .02); box(x - .3, 6.4, .78, 2.25, .98, .24, linen, .08); box(x + .55, 6.4, .98, .46, .62, .20, linen, .08); [box(x - .3 + e * 1.1, 6.4 + f * .42, .3, .05, .05, .6, steel_, 0) for e in (-1, 1) for f in (-1, 1)]
        o = folk.stand("red_man", 0, 0, 0, 0, "8a8474", "stands", .3 + .1 * k); o.matrix_world = folk.Matrix.Translation((x - 1.25, 6.4, 1.02)) @ folk.Matrix.Rotation(math.pi / 2, 4, "Y") @ folk.Matrix.Rotation(-math.pi / 2, 4, "Z") if k % 3 != 1 else folk.Matrix.Translation((0, 0, -9))
        box(x + 1.15, 5.9, 1.3, .035, .035, 2.6, steel_, 0); box(x + 1.15, 5.9, 2.6, .5, .035, .035, steel_, 0); box(x + .97, 5.9, 2.36, .17, .08, .32, linen, .03)
        spot((x - .1, 10.4, 2.3), (x, 3.6, 1.5), 74, "f1f7d2" if k % 2 else "e4f2d8", 900 if k != 2 else 260, .10, .3); box(x, 2.2, 5.08, 1.4, .12, .05, tube, 0) if k % 3 == 0 else None
    folk.stand("yellow_f", -.95, 5.0, 0, 150, "d8c27a", "takes", .3); folk.stand("yellow_m", .95, 4.7, 0, -120, "d8c27a", "bears", .6); folk.stand("yellow_m", -4.2, 4.9, 0, 200, "d8c27a", "offers", .8); folk.stand("yellow_f", 5.4, 4.9, 0, 170, "d8c27a", "bears", .5)
    # Those who wait.
    folk.stand("red_woman", .42, .3, 0, 172, "6a3a2c", "stands", .5); folk.stand("child_m", -.28, .22, 0, 188, "5a4a34", "stands", .7); folk.stand("red_man", 3.6, 1.6, 0, 205, "4a3a30", "waits", .2); box(-4.4, 1.9, .42, 2.6, .5, .08, steel_, .02); [box(-4.4 + e * 1.1, 1.9, .2, .06, .4, .4, steel_, 0) for e in (-1, 1)]
    for x, f, q in ((-5.2, "red_wife", "slumps"), (-4.3, "miner_m", "slumps")): folk.stand(f, x, 1.9, 0, 6, "6a4a38", q, .4)
    air(.006, "e8f2d0", (-16, 16, -6, 10.6, 0, 5.1), .3); world("5a6a5c", .05); area((-6, -7, 4.4), (0, 1, 1), 3, 3, "a9c4d8", 260); eye((-1.15, -5.1, 1.42), (.32, 4, 1.62), 52)

def uprising_1():
    """A street of the low Colors, the line of Grays at its end, and somebody with a flag between them."""
    wall = [plain(f"wall{k}", c, .85) for k, c in enumerate(("3a2c26", "33302e", "40302a", "2c2a2c"))]; trim = plain("trim", "221c1a", .7); road = marble("road", "2c2a29", "232120", "3a3632", .8, .32, .4, 2.2); glass = plain("glass", "0b0e14", .08); lit = [plain(f"lit{k}", c, 1, 0, p_) for k, (c, p_) in enumerate((("ffa850", 2.2), ("ffbe74", 2.8), ("ff8c3c", 1.6)))]; shop = plain("shop", "ff9c4a", 1, 0, .55); rust = plain("rust", "4a3226", .6, .4); red = plain("flag", "a01414", .7); red.node_tree.nodes["Principled BSDF"].inputs["Subsurface Weight"].default_value = .3; cloths = [plain(f"cl{k}", c, .9) for k, c in enumerate(("8a7a68", "6a3a34", "4a5464", "a89a84"))]
    box(0, 30, -.5, 60, 100, 1, road, 0)
    for e in (-1, 1):
        y = -8
        while y < 74:
            w, h, d = dice.uniform(9, 14), dice.uniform(17, 30), dice.uniform(-.7, .7); x = e * (10.6 + d); box(x + e * 5, y + w / 2, h / 2, 10, w, h, wall[dice.randrange(4)], .05); box(x, y + w / 2, h, 1, w + .2, .5, trim, .03); n = int(w / 2.3)
            for f in range(int((h - 4.6) / 3)):
                z = 5.6 + f * 3; box(x - e * .06, y + w / 2, z - 1.45, .25, w, .16, trim, 0)
                for k in range(n):
                    yy = y + (k + .5) * w / n; q = dice.random(); box(x - e * .02, yy, z, .10, 1.24, 1.7, trim, 0); box(x - e * .06, yy, z, .08, 1.04, 1.5, lit[dice.randrange(3)] if q < .30 else glass, 0); box(x - e * .11, yy, z, .06, .07, 1.5, trim, 0)
                    if q > .80: box(x - e * .75, yy, z - 1.05, 1.4, 1.9, .10, rust, 0); [box(x - e * (1.42 if a else .75), yy + b, z - .62, .04 if a else 1.4, 1.9 if a else .04, .06, rust, 0) for a, b in ((1, 0), (0, -.93), (0, .93))]; [box(x - e * 1.42, yy - .9 + g * .3, z - .84, .03, .03, .42, rust, 0) for g in range(7)]
            box(x - e * .10, y + w / 2, 1.9, .16, w * .72, 2.5, shop if dice.random() < .45 else glass, 0); a = box(0, 0, 0, 1.7, w * .8, .06, cloths[1], 0); a.location = (x - e * .8, y + w / 2, 3.45); a.rotation_euler = (0, e * .35, 0); y += w + (.0 if dice.random() < .7 else 3.2)
    for k in range(9):
        y, z = 9 + k * 6.5, dice.uniform(8.5, 15); box(0, y, z, 21, .03, .03, trim, 0)
        for j in range(12): x = -8.5 + j * 1.5 + dice.uniform(-.3, .3); h = dice.uniform(.8, 1.5); (cloth(x, y, x + dice.uniform(.7, 1.1), y, z - h, z, 2, .05, cloths[dice.randrange(4)]) if dice.random() < .62 else None)
    # The Grays, their shields and their searchlights.
    shield = plain("shield", "2e3846", .25, .5)
    for r in range(3): [folk.stand("trooper" if k % 4 else "trooper_f", (k - 9) * 1.02 + .5 * (r % 2), 38 + r * 1.7, 0, dice.uniform(-6, 6), "3a3f48", "guards", .1 + .2 * (k % 4)) for k in range(19)]
    for k in range(19): o = box(0, 0, 0, .94, .06, 1.75, shield, .03); o.location = ((k - 9) * 1.0, 37.1, .98); o.rotation_euler = (-.10, 0, 0)
    beamer = plain("beamer", "e6efff", 1, 0, 30)
    for x, z, w in ((-4.6, 4.6, 15000), (4.8, 4.9, 15000), (0.4, 7.6, 24000)): box(x, 44, z / 2, 2.6, 4.6, z, trim, .2); o = lathe(0, 0, [(.5, 0), (.5, .02)], beamer, 24); o.location = (x, 41.6, z); o.rotation_euler = (math.pi / 2, 0, 0); spot((x, 41.4, z), (x * .35 - .4, 0, 2.2), 34, "cfe0ff", w, .35, .6)
    # The flag, and who carries it.
    top = 1.35; fx, fy = -.75, 11.5; box(fx, fy, top / 2, 1.7, 1.5, top, rust, .03); box(fx + 1.3, fy + .6, .45, .9, .9, .9, rust, .03); folk.stand("red_man", fx, fy, top, 170, "6a2a1e", "raises", .45); o = lathe(0, 0, [(.028, 0), (.024, 4.6)], trim, 12); o.location = (fx + .24, fy - .1, top + .55); o.rotation_euler = (.04, .10, 0)
    v = []; nx, ny = 46, 26
    for j in range(ny + 1):
        for i in range(nx + 1): u, w = i / nx, j / ny; v.append((fx + .66 + u * 3.3, fy - .1 + math.sin(u * 7.5 + w * 1.3) * .34 * u ** .6, top + 3.25 + w * 1.85 - .55 * u * u + math.sin(u * 6 + 1) * .10 * u))
    solid("flag", v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)], red, True)
    # The tool of the miners on it.
    np = folk.np; mask = blade()
    n, l = red.node_tree.nodes, red.node_tree.links; im = n.new("ShaderNodeTexImage"); im.image = folk.image("sign", np.array([.36, .008, .010]) * (1 - mask) + np.array([.78, .76, .74]) * mask); l.new(im.outputs[0], n["Principled BSDF"].inputs["Base Color"]); f = bpy.data.objects["flag"].data; u = f.uv_layers.new(name="uv"); u.data.foreach_set("uv", [w for a in f.loops for w in ((a.vertex_index % (nx + 1)) / nx, (a.vertex_index // (nx + 1)) / ny)])
    who = [("red_man", "7a3626"), ("red_woman", "6e4a38"), ("red_wife", "8a3a28"), ("miner_m", "6a3222"), ("docker_m", "5c4a40"), ("red_man", "4e4238"), ("brown_m", "6a5440"), ("miner_f", "7a3c28"), ("red_woman", "54301f")]; does = ["cheers", "raises", "hails", "cheers", "fist", "raises", "stands"]
    for r in range(27):
        for k in range(15):
            x = (k - 7) * 1.12 + .55 * (r % 2) + dice.uniform(-.28, .28); y = .2 + r * 1.12 + dice.uniform(-.25, .25)
            if math.hypot(x - fx, y - fy) < 1.7 or (y < 2.2 and abs(x - .9) < 1.0) or dice.random() < .08: continue
            f, p = who[dice.randrange(9)]; folk.stand(f, x, y, 0, 180 + dice.uniform(-24, 24), p, does[dice.randrange(7)], dice.randrange(5) / 5 + .1)
    # Something burns behind them on the left, and sparks fly over the street.
    flame = [plain(f"flame{k}", c, 1, 0, p_) for k, (c, p_) in enumerate((("ff5a10", 3), ("ff7a1e", 5), ("ff8a2a", 9)))]
    for q, w in (((-9, 27, 3.0), 6500), ((-8, 12, 5), 900), ((8.2, 6, 3.6), 700)): d = bpy.data.lights.new("p", "POINT"); d.energy = w; d.color = lin("ff7c30")[:3]; d.shadow_soft_size = 1; o = bpy.data.objects.new("p", d); S.collection.objects.link(o); o.location = q
    sp = []; [sp.extend([(a + e * g, b, c + f * g) for e, f in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for a, b, c, g in ((dice.uniform(-9, 5), dice.uniform(5, 30), dice.uniform(1.5, 14), dice.uniform(.006, .019)) for _ in range(420))]; solid("sparks", sp, [(q, q + 1, q + 2, q + 3) for q in range(0, len(sp), 4)], flame[2])
    area((4, -6, 7), (0, 4, 1.5), 5, 5, "ff9a5a", 420); air(.0036, "dcd6d6", (-10.2, 10.2, -7, 46, 0, 30), .55); world("1c2a50", .22); eye((.85, -3.4, 2.05), (-.35, 14, 3.75), 50)

def base():
    """Grays cut a ring out of the steel door behind which the Rising hides. The mine around it is one closed skin of rock."""
    from mathutils import noise
    def stone(name, dark, light, scale, bump):
        m = plain(name, dark, .88); t = m.node_tree; n, l = t.nodes, t.links; b = n["Principled BSDF"]; co = n.new("ShaderNodeTexCoord"); no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = scale; no.inputs["Detail"].default_value = 11; no.inputs["Roughness"].default_value = .64; l.new(co.outputs["Object"], no.inputs["Vector"]); ra = n.new("ShaderNodeValToRGB"); l.new(no.outputs[0], ra.inputs[0])
        ra.color_ramp.elements[0].position = .34; ra.color_ramp.elements[0].color = lin(dark); ra.color_ramp.elements[1].position = .70; ra.color_ramp.elements[1].color = lin(light); l.new(ra.outputs[0], b.inputs["Base Color"]); bu = n.new("ShaderNodeBump"); bu.inputs["Strength"].default_value = .8; bu.inputs["Distance"].default_value = bump; l.new(no.outputs[0], bu.inputs["Height"]); l.new(bu.outputs[0], b.inputs["Normal"]); return m
    rock = stone("rock", "43302a", "7d5a49", 1.3, .16); ground = stone("ground", "33221b", "5e4234", 1.7, .10); door = stone("door", "3d4347", "6c6a64", .8, .008); door.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = .75; door.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .42; frame = stone("frame", "2c3033", "4f4b45", .9, .010); frame.node_tree.nodes["Principled BSDF"].inputs["Metallic"].default_value = .6; frame.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = .5; dark = plain("dark", "0b0b0d", .6)
    # Somebody has painted the blade of the miners on the door, and it peels.
    n, l = door.node_tree.nodes, door.node_tree.links; b = n["Principled BSDF"]; old = b.inputs["Base Color"].links[0].from_socket; co = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Rotation"].default_value = (-math.pi / 2, 0, 0); mp.inputs["Scale"].default_value = (1 / 8.2, 1, 1 / 4.6); mp.inputs["Location"].default_value = (.5, .5 - 2.95 / 4.6, 0); l.new(co.outputs["Object"], mp.inputs["Vector"])
    im = n.new("ShaderNodeTexImage"); im.image = folk.image("sign", blade().repeat(3, 2)); im.extension = "CLIP"; l.new(mp.outputs[0], im.inputs[0]); no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = 2.6; no.inputs["Detail"].default_value = 9; no.inputs["Roughness"].default_value = .7; l.new(co.outputs["Object"], no.inputs["Vector"]); mr = n.new("ShaderNodeMapRange"); l.new(no.outputs[0], mr.inputs[0]); mr.inputs["From Min"].default_value = .40; mr.inputs["From Max"].default_value = .54
    k = n.new("ShaderNodeMath"); k.operation = "MULTIPLY"; l.new(im.outputs[0], k.inputs[0]); l.new(mr.outputs[0], k.inputs[1]); mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; l.new(k.outputs[0], mx.inputs["Factor"]); l.new(old, mx.inputs[6]); mx.inputs[7].default_value = lin("8c0f0a"); l.new(mx.outputs[2], b.inputs["Base Color"]); me = n.new("ShaderNodeMapRange"); l.new(k.outputs[0], me.inputs[0]); me.inputs["To Min"].default_value = .75; me.inputs["To Max"].default_value = 0; l.new(me.outputs[0], b.inputs["Metallic"])
    # The ground is wet in its hollows, so that the light of the door lies on it.
    n, l = ground.node_tree.nodes, ground.node_tree.links; no = n.new("ShaderNodeTexNoise"); no.inputs["Scale"].default_value = .55; no.inputs["Detail"].default_value = 5; co = n.new("ShaderNodeTexCoord"); l.new(co.outputs["Object"], no.inputs["Vector"]); mr = n.new("ShaderNodeMapRange"); mr.interpolation_type = "SMOOTHSTEP"; l.new(no.outputs[0], mr.inputs[0]); mr.inputs["From Min"].default_value = .44; mr.inputs["From Max"].default_value = .56; mr.inputs["To Min"].default_value = .16; mr.inputs["To Max"].default_value = .85; l.new(mr.outputs[0], n["Principled BSDF"].inputs["Roughness"])
    gate = 21.0; m, h = 640, 460; v = []
    def sway(p): return Vector([noise.noise(p + Vector((a, 0, a))) for a in (0, 17.3, 41.9)]) * 1.4     # noise_vector gives another rock every time
    def blocks(p, k, turn): c = noise.voronoi(p * k)[1][0]; n = sway(c * 5.7 + Vector((turn, 0, 0))); return n.x * .5 + (p * k - c).dot(n) * .9     # rock breaks in blocks: every cell is a plane of its own
    for j in range(h + 1):
        y = -9 + (gate + 1.6 + 9) * j / h; near = folk.smooth(gate - 5, gate - .6, y)
        for i in range(m + 1):
            a = math.pi * (1.10 - 1.20 * i / m); wide, high = 10.2 - 2.7 * near, 9.2 - 1.5 * near; c, s = math.cos(a), math.sin(a); x, z = c * wide * (1 - .10 * abs(s) ** 3), (abs(s) ** .72 * (1 if s >= 0 else -1)) * high; q = Vector((x * .30, y * .30, z * .30)); k = 1 - .62 * float(near); p = q + sway(q * 2.1) * .10
            d = (1.5 * noise.fractal(q * .8, 1, 2, 3) + 1.5 * blocks(p, .9, 0) + .75 * blocks(p, 2.3, 9) + .30 * blocks(p, 6.1, 17) + .10 * noise.fractal(q * 9, .8, 2.1, 4) - .1) * k; r = max(math.hypot(x, z), .1); v.append((x - x / r * d, y + .35 * noise.noise(q * 3) * k, z - z / r * d))
    solid("cave", v, [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(h) for i in range(m)], rock)
    m = 200; up = lambda x, y: .16 * noise.fractal(Vector((x * .5, y * .5, 0)), 1, 2, 5) + .05 * noise.noise(Vector((x * 2.3, y * 2.3, 4))); solid("ground", [((i / m - .5) * 24, j / m * 32 - 9, up((i / m - .5) * 24, j / m * 32 - 9)) for j in range(m + 1) for i in range(m + 1)], [(j * (m + 1) + i, j * (m + 1) + i + 1, (j + 1) * (m + 1) + i + 1, (j + 1) * (m + 1) + i) for j in range(m) for i in range(m)], ground, True)
    for _ in range(70): e = dice.choice((-1, 1)); x, y, g = e * dice.uniform(5.6, 8.6), dice.uniform(2, 20), dice.uniform(.10, .42); o = lathe(0, 0, [(g * .55, 0), (g, g * .4), (g * .8, g), (g * .3, g * 1.3)], rock, 7, smooth=False); o.location = (x, y, up(x, y) - .06); o.rotation_euler = (dice.uniform(-.4, .4), dice.uniform(-.4, .4), dice.uniform(0, 6))
    # The door: two leaves in a frame that is let into the rock.
    for e in (-1, 1):
        box(e * 7.0, gate - .2, 4, 2.4, 2.0, 9.4, frame, .10); box(e * 2.92, gate + .4, 3.6, 5.76, .5, 7.2, door, .03)
        for k in range(8): box(e * 2.92, gate + .06, .55 + k * .93, 5.5, .22, .30, door, .05)
        for x in (.22, 2.92, 5.62): box(e * x, gate + .02, 3.6, .34, .34, 7.2, door, .05); [lathe(0, 0, [(.055, 0), (.055, .05), (.02, .07)], frame, 10).__setattr__("matrix_world", folk.Matrix.Translation((e * x, gate - .15, .32 + r * .465)) @ folk.Matrix.Rotation(math.pi / 2, 4, "X")) for r in range(15)]
        for z in (1.5, 5.8): box(e * 5.75, gate - .22, z, .7, .5, 1.1, frame, .06)
    box(0, gate - .2, 8.1, 16.4, 2.0, 1.8, frame, .10); [box(x, gate - 1.24, 8.1, .35, .12, 1.5, dark, .02) for x in (-4.5, -1.5, 1.5, 4.5)]
    # Rails lead in, and cables run along the walls.
    for e in (-1, 1): box(e * .55 - .2, 6, .17, .07, 30, .12, frame, .015)
    for k in range(38): box(-.2, -8 + k * .76, .07, 1.7, .22, .10, dark, .02)
    # The cut: white where the torch is, and it cools the longer ago that was.
    mid, R, tip, full, n = 2.95, 2.35, -.95, 4.9, 132; at = lambda a, r, y: (r * math.cos(a), y, mid + r * math.sin(a)); hot = [plain(f"hot{k}", c, 1, 0, p) for k, (c, p) in enumerate((("fff0c4", 60), ("ffc060", 34), ("ff8a28", 18), ("ff5c10", 10), ("f03c08", 5), ("c02206", 2.4)))]; tx, ty, tz = at(tip, R, gate - .2)
    for i in range(n): a, b, w = tip + full * i / n, tip + full * (i + 1) / n, .055 * (1 - .35 * i / n); solid("cut", [at(a, R - w, gate - .17), at(a, R + w, gate - .17), at(b, R + w, gate - .17), at(b, R - w, gate - .17)], [(0, 1, 2, 3)], hot[min(5, int(6 * (i / n) ** .75))])
    lathe(tx, ty, [(.01, tz - .07), (.06, tz - .04), (.07, tz), (.06, tz + .04), (.01, tz + .07)], plain("core", "fff4dc", 1, 0, 160), 16)
    def lamp(x, y, z, tint, watts, size): d = bpy.data.lights.new("p", "POINT"); d.energy = watts; d.color = lin(tint)[:3]; d.shadow_soft_size = size; o = bpy.data.objects.new("p", d); S.collection.objects.link(o); o.location = (x, y, z)
    lamp(tx - .15, ty - .55, tz + .1, "ffd9a0", 950, .10); lamp(0, gate - 1.5, mid, "ff7a34", 620, 1.2)
    # Sparks fly from there in arcs, and jump once more where they hit the ground.
    here = Vector((.9, -.4, 1.5)); fly = [[], [], []]
    for _ in range(900):
        p = Vector((tx, ty - .05, tz)); v = Vector((dice.gauss(-.5, 2.1), -abs(dice.gauss(2.2, 2.0)), dice.gauss(1.4, 2.0))); t0 = dice.uniform(.02, 1.0) ** 1.3; long = dice.uniform(.03, .075); w = dice.uniform(.0025, .0065); row = []; t = 0
        while t < t0 + long:
            p = p + v * .01; v.z -= .098
            if p.z < .06: p.z = .06; v = Vector((v.x * .6, v.y * .6, -v.z * .38))
            t += .01
            if t >= t0 and (p - Vector((tx, ty, tz))).length < 4.5: row.append(p.copy())
        for a, b in zip(row, row[1:]): side = (b - a).cross(a - here); side = side.normalized() * w if side.length > 1e-9 else Vector((w, 0, 0)); fly[min(2, int(t0 * 3.2))].extend([tuple(a - side), tuple(a + side), tuple(b + side), tuple(b - side)])
    for k, (c, p) in enumerate((("ffe6b0", 60), ("ffb850", 34), ("ff7a24", 16))): solid("sparks", fly[k], [(q, q + 1, q + 2, q + 3) for q in range(0, len(fly[k]), 4)], plain(f"spark{k}", c, 1, 0, p))
    # Those who will go in, on both sides of the way, and one who cuts. The Gold does not look for cover.
    gray = "3a3c42"; duck = folk.P(**folk.KL, al=(.42, .12, 1.42, .78), ar=(-.05, .22, 1.28, .72), sp=(.10, 0, 0, -.04), holds=1); cut = folk.P(**folk.KL, al=(.95, .04, .55, .30), ar=(1.05, .02, .35, .05), sp=(.16, 0, .10, .06))
    folk.stand("trooper", tx + .72, gate - 1.45, .05, 200, gray, cut, .3)
    for e in (-1, 1):
        for j in range(5): x, y = e * (2.75 + .5 * (j % 2)) + dice.uniform(-.2, .2), gate - 4.4 - j * 2.25 + dice.uniform(-.35, .35); folk.stand("trooper_f" if (j + e) % 4 == 1 else "trooper", x, y, up(x, y), 180 - e * 6 + dice.uniform(-8, 8), gray, "guards", .15 + .17 * j)
        for j in range(3): x, y = e * 4.6 + dice.uniform(-.2, .2), gate - 3.4 - j * 3.3 + dice.uniform(-.3, .3); folk.stand("trooper", x, y, up(x, y), 180 - e * 14, gray, duck, .2 + .25 * j)
    folk.stand("trooper", 3.05, 4.5, up(3.05, 4.5), 172, gray, "guards", .55); folk.stand("gold_knight_helm", -1.75, gate - 7.4, up(-1.75, gate - 7.4), 174, "7c7466", "stands", .5)
    # A few lamps of the mine still burn, and the lights of the ship look in from behind.
    bulb = plain("bulb", "ffa040", 1, 0, 2.4); bpy.context.view_layer.update(); see = bpy.context.evaluated_depsgraph_get()
    for e, y in ((-1, 11), (1, 13), (-1, 17)):
        ok, p, *_ = S.ray_cast(see, (0, y, 3.3), (e, 0, .12))
        if ok: x = p.x - e * .25; lathe(x, y, [(.02, p.z - .16), (.09, p.z - .14), (.09, p.z + .12), (.02, p.z + .14)], bulb, 14); box(x + e * .12, y, p.z, .30, .24, .10, frame, .02); lamp(x - e * .25, y - .1, p.z, "ff9c4c", 60, .10)
    area((-2.5, -6, 5.6), (.5, 12, 1), 5, 3, "8fb2ea", 620); spot((-4.6, -6, 6.2), (.4, gate, 2.4), 22, "a9c8ff", 5200, .5, .5); spot((5.6, -7, 6.4), (-1.6, 15, 0), 20, "a9c8ff", 3200, .5, .5)
    air(.0065, "ffe2cc", (-12, 12, -9, gate - .3, -1, 11), .55); world("2a2630", .05); eye(here, (-.05, gate, 2.75), 60)

if what.startswith("place_") or what in ("battle_2", "docks_2", "weather"): import places; places.build(what)
elif what not in globals(): import events; events.run(what)
else: globals()[what]()
r = S.render; r.engine = "CYCLES"; c = S.cycles; c.device = "CPU"; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .04 if samples < 200 else .012; c.use_denoising = True; c.denoiser = "OPENIMAGEDENOISE"; c.max_bounces = 5; c.transparent_max_bounces = 48; c.diffuse_bounces = 3; c.glossy_bounces = 3; c.volume_bounces = S.get("scatter", 0); c.sample_clamp_indirect = 6; c.sample_clamp_direct = 30; c.caustics_reflective = c.caustics_refractive = False; c.use_light_tree = True
for x in S.objects:
    if x.name.startswith("flame"): d = S.camera.location - x.location; x.rotation_euler = (0, 0, math.atan2(d.x, -d.y))
# With RR_GPU=OPTIX (or CUDA, HIP, ONEAPI, METAL) the graphics card does the work, in seconds instead of minutes.
if gpu := os.environ.get("RR_GPU"): q = bpy.context.preferences.addons["cycles"].preferences; q.compute_device_type = gpu; q.refresh_devices(); [setattr(d, "use", d.type == gpu) for d in q.devices]; c.device = "GPU"
r.resolution_x, r.resolution_y = width, width * 9 // 16; r.image_settings.file_format = "PNG"; r.filepath = out; S.view_settings.look = "AgX - Medium High Contrast" if S.view_settings.look == "None" else S.view_settings.look; r.threads_mode = "FIXED"; r.threads = 4; bpy.ops.render.render(write_still=True)

# The distances, written as the game writes them (see make_footage.distance): the logarithm in red, the rest between two steps as a wave in green.
m = bpy.data.materials.new("far"); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear(); cam = n.new("ShaderNodeCameraData")
def calc(op, a, b=0): x = n.new("ShaderNodeMath"); x.operation = op; l.new(a, x.inputs[0]); x.inputs[1].default_value = b; return x.outputs[0]
q = calc("DIVIDE", calc("LOGARITHM", calc("MULTIPLY", cam.outputs["View Distance"], 2), math.e), math.log(120000)); wave = calc("ABSOLUTE", calc("SUBTRACT", calc("MULTIPLY", calc("FRACT", calc("MULTIPLY", q, 16)), 2), 1)); mix = n.new("ShaderNodeCombineColor"); l.new(q, mix.inputs[0]); l.new(wave, mix.inputs[1]); e = n.new("ShaderNodeEmission"); l.new(mix.outputs[0], e.inputs[0]); o = n.new("ShaderNodeOutputMaterial"); l.new(e.outputs[0], o.inputs[0])
for x in S.objects:
    if x.name.startswith(("air", "flame", "rim", "cutglow")) or x.type == "LIGHT": x.hide_render = True
S.view_layers[0].material_override = m; S.world = None; S.camera.data.dof.use_dof = False; S.view_settings.exposure = 0; c.samples = 1; c.use_denoising = False; c.use_adaptive_sampling = False; c.pixel_filter_type = "BOX"; c.filter_width = .01; S.view_settings.view_transform = "Raw"; S.view_settings.look = "None"; r.filepath = str(pathlib.Path(out).with_suffix("")) + "_z.png"; bpy.ops.render.render(write_still=True)
