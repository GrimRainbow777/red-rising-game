"""The Society's own pictures, rendered with Blender, because marble and gold live from light that bounces, which the game has not.

usage: heavy python3 society.py address|black|throne OUT.png [SAMPLES] [WIDTH]
Then grade it like the others: tools/make_footage.py RAW KEY. Everything is built here out of numbers, nothing is loaded. x to the right, y away from the camera, z up, in meters.
"""
import math, random, sys
import bpy, bmesh
from mathutils import Vector

what, out = sys.argv[1], sys.argv[2]; samples = int(sys.argv[3]) if len(sys.argv) > 3 else 96; width = int(sys.argv[4]) if len(sys.argv) > 4 else 1600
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
def lathe(x, y, rows, mat, n=64, wave=0, waves=24, smooth=True):
    """Rows of (radius, height), from bottom to top. wave = depth of the flutes."""
    v = []; f = []
    for r, z in rows:
        for i in range(n): a = math.tau * i / n; k = r * (1 - wave * (.5 - .5 * math.cos(a * waves)) ** .7) if wave else r; v.append((x + k * math.sin(a), y + k * math.cos(a), z))
    for j in range(len(rows) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    f += [tuple(range(n)), tuple(range((len(rows) - 1) * n, len(rows) * n))]; return solid("lathe", v, f, mat, smooth)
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
    m = bpy.data.materials.new("air"); m.use_nodes = True; t = m.node_tree; t.nodes.remove(t.nodes["Principled BSDF"]); v = t.nodes.new("ShaderNodeVolumeScatter"); v.inputs["Color"].default_value = lin(tint); v.inputs["Density"].default_value = density; v.inputs["Anisotropy"].default_value = aniso; t.links.new(v.outputs[0], t.nodes["Material Output"].inputs["Volume"]); a, b, c, d, e, f = box_; o = box((a + b) / 2, (c + d) / 2, (e + f) / 2, b - a, d - c, f - e, m, 0); o.visible_shadow = False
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
    for e in (-1, 1): lathe(e * 7.4, 24.4, [(.55, 1.5), (.5, 1.6), (.14, 1.9), (.10, 3.6), (.16, 3.7), (.75, 4.1), (.82, 4.25), (.7, 4.25), (.3, 4.05)], gold); lathe(e * 7.4, 24.4, [(.05, 4.15), (.30, 4.3), (.34, 4.5), (.24, 4.8), (.12, 5.1), (.02, 5.45)], plain("fire", "ffa64a", 1, 0, 30), 24)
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
    spot((-9, -8, 38), (-.4, 32, 11.2), 24, "c4d4f4", 90000, .8, .5); spot((17, 2, 33), (1, 32, 11), 30, "8fa6d8", 26000, .8, .6); area((0, 24, 30), (0, 33, 9), 14, 1.5, "b4c8f0", 2600)
    air(.006, "dfe6ff"); world("6a7a9a", .02); eye((0, -5.5, 2.1), (0, 32, 7.7), 53)

def throne():
    stone = marble("stone", "121114", "1b1a1f", "8a7a55", .20, .10, .55, 3.6); step_ = marble("step", "17161a", "222127", "b09a62", .3, .09, .6); seat = marble("seat", "0c0b0d", "17161a", "9a8450", .5, .08, .5); lead = plain("lead", "1a1613", .5, .6)
    box(0, 14, -.5, 90, 110, 1, stone, 0); high = 40
    # The window: tall, with a round head, towards a sun that has just come up.
    for e in (-1, 1): box(e * 23, 36, high / 2, 30, 2, high, stone, 0); box(e * 24, 10, high / 2, 1, 60, high, stone, 0)
    n = 40; R = 8; arch = [(-8.02, 40), (-8.02, 22)] + [(-R * math.cos(math.pi * i / n), 22 + R * math.sin(math.pi * i / n)) for i in range(n + 1)] + [(8.02, 22), (8.02, 40)]; 
    for i in range(len(arch) - 1): (a, b), (c, d) = arch[i], arch[i + 1]; solid("arch", [(a, 35, b), (c, 35, d), (c, 35, 40), (a, 35, 40), (a, 37, b), (c, 37, d)], [(0, 1, 2, 3), (0, 4, 5, 1)], stone)
    for i in range(-3, 4): h = 22 + math.sqrt(max(0, R * R - (i * 2.0) ** 2)); box(i * 2.0, 36, h / 2, .22, .3, h, lead, 0)
    for k in range(1, 9): z = k * 3.4; w = R if z < 22 else math.sqrt(max(0, R * R - (z - 22) ** 2)); box(0, 36, z, 2 * w, .3, .18, lead, 0)
    for i in range(n): a, b = math.pi * i / n, math.pi * (i + 1) / n; solid("rim", [(-(R + q) * math.cos(t), y, 22 + (R + q) * math.sin(t)) for y in (34.7, 35.05) for q in (0, .7) for t in (a, b)], [(0, 1, 3, 2), (0, 4, 5, 1), (2, 3, 7, 6)], gold)
    for e in (-1, 1): box(e * 8.35, 34.88, 11, .7, .35, 22, gold, .03)
    for e in (-1, 1):
        for k in range(6): column(e * 13.2, 28 - k * 8.6, 34, 1.5, stone, gold)
        box(e * 13.2, 6, 35, 4.6, 62, 2, stone, .05); [box(e * 2.9, -4, .005, .14, 46, .01, gold, 0)]
    steps(8, 19.8, 20, 17, .34, .95, step_, gold); top = .34 * 8; y = 30.0
    box(0, y, top + .45, 3.0, 2.5, .9, seat, .05); box(0, y + 1.0, top + 3.3, 2.7, .55, 5.4, seat, .04); prism([(-1.35, top + 6), (1.35, top + 6), (0, top + 8.6)], y + .73, y + 1.27, seat, .04); [box(e * 1.42, y - .1, top + 1.35, .36, 2.1, .9, seat, .04) for e in (-1, 1)]; [box(e * 1.42, y - .1, top + 1.84, .42, 2.2, .10, gold, .02) for e in (-1, 1)]
    for e in (-1, 1): box(e * 1.38, y + .70, top + 3.4, .09, .08, 5.2, gold, .01); prism([(e * 1.42, top + 6), (e * 1.33, top + 6), (0, top + 8.5), (0, top + 8.68)], y + .66, y + .74, gold, 0)
    # The rays of a sun that rises behind the seat.
    for i in range(25): a = math.pi * i / 24; r0, r1 = 3.0, 6.4 if i % 2 == 0 else 4.9; c, s_ = math.cos(a), math.sin(a); w0, w1 = .13, .03; z = top + 3.6; prism([(c * r0 - s_ * w0, z + s_ * r0 + c * w0), (c * r0 + s_ * w0, z + s_ * r0 - c * w0), (c * r1 + s_ * w1, z + s_ * r1 - c * w1), (c * r1 - s_ * w1, z + s_ * r1 + c * w1)], y + 1.5, y + 1.6, gold, 0)
    lathe(0, 0, [(.01, 0), (.01, .01)], gold, 8)
    # The morning itself: a sky that is brightest at the horizon.
    m = plain("sky", "ffffff", 1); t = m.node_tree; b = t.nodes["Principled BSDF"]; g = t.nodes.new("ShaderNodeValToRGB"); co = t.nodes.new("ShaderNodeTexCoord"); sp = t.nodes.new("ShaderNodeSeparateXYZ"); rg = t.nodes.new("ShaderNodeMapRange"); rg.inputs["From Min"].default_value = -30; rg.inputs["From Max"].default_value = 150; t.links.new(co.outputs["Object"], sp.inputs[0]); t.links.new(sp.outputs["Z"], rg.inputs[0]); t.links.new(rg.outputs[0], g.inputs[0]); e_ = g.color_ramp.elements; e_[0].position = 0; e_[0].color = lin("e8824a"); e_[1].position = 1; e_[1].color = lin("5f86bd"); 
    for p, c in ((.2, "ffc27a"), (.38, "ffd9a4"), (.6, "c9c0c4")): q = e_.new(p); q.color = lin(c)
    t.links.new(g.outputs[0], b.inputs["Emission Color"]); b.inputs["Emission Strength"].default_value = 1.05; b.inputs["Base Color"].default_value = (0, 0, 0, 1); solid("sky", [(-260, 300, -60), (260, 300, -60), (260, 300, 260), (-260, 300, 260)], [(0, 1, 2, 3)], m).visible_shadow = False
    sun((-.10, -.955, -.27), "ffcf92", 9, .7); area((0, 10, 38), (0, 14, 0), 24, 40, "aebfe6", 2600); spot((-9, 2, 26), (0, 30, 5), 20, "ffe2b8", 9000, 1, .7)
    air(.0016, "fff0dc", aniso=.45); world("7f92b8", .05); eye((1.1, -9.5, 1.7), (.1, 32, 8.4), 50)

{"address": address, "black": black, "throne": throne}[what]()
r = S.render; r.engine = "CYCLES"; c = S.cycles; c.device = "CPU"; c.samples = samples; c.use_adaptive_sampling = True; c.adaptive_threshold = .03; c.use_denoising = True; c.denoiser = "OPENIMAGEDENOISE"; c.max_bounces = 7; c.diffuse_bounces = 4; c.glossy_bounces = 4; c.volume_bounces = 0; c.sample_clamp_indirect = 6; c.sample_clamp_direct = 30; c.caustics_reflective = c.caustics_refractive = False; c.use_light_tree = True
r.resolution_x, r.resolution_y = width, width * 9 // 16; r.image_settings.file_format = "PNG"; r.filepath = out; S.view_settings.view_transform = "AgX"; S.view_settings.look = "AgX - Medium High Contrast"; r.threads_mode = "FIXED"; r.threads = 4; bpy.ops.render.render(write_still=True)
