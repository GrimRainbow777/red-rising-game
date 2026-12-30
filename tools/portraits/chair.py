"""The empty chair that stands in the arch while nobody holds an office: a high back in the shape of an arch, black leather in pleats, a frame of dark metal, in the light of the portraits.
Run it with the same Python as make.py: python3 tools/portraits/chair.py OUT.png [SAMPLES] [SCALE]"""
import math, sys, os
import bpy, numpy as np
from mathutils import Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import studio
out = sys.argv[1]; samples = int(sys.argv[2]) if len(sys.argv) > 2 else 48; scale = float(sys.argv[3]) if len(sys.argv) > 3 else 1
s = studio.scene(); s.render.image_settings.file_format = "PNG"; s.render.image_settings.color_depth = "8"; s.cycles.max_bounces = 6; s.cycles.glossy_bounces = 4

def stuff(name, color, metal, rough, coat=0., bump=0., grain=300):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*color, 1); b.inputs["Metallic"].default_value = metal; b.inputs["Roughness"].default_value = rough; b.inputs["Coat Weight"].default_value = coat; b.inputs["Coat Roughness"].default_value = .25
    if bump: n = t.nodes.new("ShaderNodeTexVoronoi"); n.inputs["Scale"].default_value = grain; k = t.nodes.new("ShaderNodeBump"); k.inputs["Strength"].default_value = bump; k.inputs["Distance"].default_value = .0012; t.links.new(n.outputs["Distance"], k.inputs["Height"]); t.links.new(k.outputs["Normal"], b.inputs["Normal"])
    return m
leather = stuff("leather", (.022, .021, .024), 0, .42, .25, .35); steel = stuff("steel", (.50, .49, .47), 1, .27); dark = stuff("dark", (.035, .036, .04), .85, .33); wood = stuff("wood", (.012, .011, .012), 0, .22, .8)

def mesh(name, v, f, m, smooth=True):
    d = bpy.data.meshes.new(name); d.from_pydata([tuple(p) for p in v], [], f); d.update(); o = bpy.data.objects.new(name, d); s.collection.objects.link(o); d.materials.append(m)
    if smooth: d.polygons.foreach_set("use_smooth", [True] * len(d.polygons))
    o.parent = root; return o
root = bpy.data.objects.new("root", None); s.collection.objects.link(root)

R, TOP, SEAT = .245, 1.42, .50                                        # half the width of the back, its highest point, the height of the seat
def edge(x, r=R): return TOP - R + math.sqrt(max(0, r * r - x * x))   # the arch above a place across
def tilt(z): return .20 + .16 * (z - SEAT)                            # the back leans away

def pad(r, low, deep, pleats, y=0.):
    """The leather of the back: pleats that rise and run together at the top like the ribs of a vault."""
    n, h = 180, 220; v = []; f = []
    for j in range(h + 1):
        for i in range(n + 1):
            u = i / n * 2 - 1; x = u * r; up = low + (edge(x, r) - low) * (j / h); e = min(1, (r - abs(x)) / .030, (edge(x, r) - up) / .030, (up - low) / .030); puff = math.sqrt(max(0, 1 - (1 - max(0, e)) ** 2))
            rib = abs(math.cos(u * pleats * math.pi / 2)) ** .55; q = (up - low) / (TOP - low); v.append((x, tilt(up) + y - deep * puff * (.50 + .50 * rib) - .012 * puff * math.sin(q * math.pi), up))
    for j in range(h):
        for i in range(n): a = j * (n + 1) + i; f.append((a, a + 1, a + n + 2, a + n + 1))
    return mesh("pad", v, f, leather)

def bar(path, prof, m, name="bar", closed=False):
    """A strip with a square profile (width, depth) along a line of points, with softened edges."""
    c = bpy.data.curves.new(name, "CURVE"); c.dimensions = "3D"; p = c.splines.new("POLY"); p.points.add(len(path) - 1); [setattr(p.points[i], "co", (*q, 1)) for i, q in enumerate(path)]; p.use_cyclic_u = closed
    b = bpy.data.curves.new(name + "p", "CURVE"); b.dimensions = "2D"; w, d = prof[0] / 2, prof[1] / 2; k = min(w, d) * .35; pts = [(-w + k, -d), (w - k, -d), (w, -d + k), (w, d - k), (w - k, d), (-w + k, d), (-w, d - k), (-w, -d + k)]; q = b.splines.new("POLY"); q.points.add(7); [setattr(q.points[i], "co", (*z, 0, 1)) for i, z in enumerate(pts)]; q.use_cyclic_u = True
    bo = bpy.data.objects.new(name + "p", b); s.collection.objects.link(bo); bo.hide_render = True; c.bevel_mode = "OBJECT"; c.bevel_object = bo; c.use_fill_caps = True; o = bpy.data.objects.new(name, c); s.collection.objects.link(o); c.materials.append(m); o.parent = root; return o
def round_(r, y, low=.42, n=90):
    """The line of the back from its left foot over the arch to its right foot."""
    a = [(-r, z) for z in np.linspace(low, TOP - R, 14)] + [(-r * math.cos(t), TOP - R + r * math.sin(t)) for t in np.linspace(0, math.pi, n)][1:-1] + [(r, z) for z in np.linspace(TOP - R, low, 14)]; return [(x, tilt(z) + y, z) for x, z in a]
def box(at, size, m, bevel=.008, turn=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at, rotation=turn); o = bpy.context.object; o.scale = size; bpy.ops.object.transform_apply(location=False, rotation=False); b = o.modifiers.new("b", "BEVEL"); b.width = bevel; b.segments = 4; o.data.materials.append(m); o.parent = root; [setattr(p, "use_smooth", True) for p in o.data.polygons]; return o
def cushion(at, size, m, n=5):
    o = box(at, size, m, .02); o.modifiers.clear(); u = o.modifiers.new("b", "BEVEL"); u.width = min(size) * .45; u.segments = 8; return o

pad(R - .034, SEAT + .02, .052, 7); 
bar(round_(R - .018, -.006), (.036, .030), wood, "inner"); bar(round_(R + .010, .004), (.026, .070), dark, "frame"); bar(round_(R - .001, -.034), (.007, .010), steel, "line"); bar(round_(R + .023, -.030), (.005, .008), steel, "line2")
# The shell behind the leather.
n = 60; xs = np.linspace(-R, R, n); mesh("shell", [(x, tilt(edge(x)) + .02, edge(x)) for x in xs] + [(x, tilt(.42) + .02, .42) for x in xs], [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)], wood)
# The sign of a House on the crown of the arch: a triangle that stands on its point, still without an emblem.
def wedge(c, w, h, d, m): x, y, z = c; mesh("sign", [(x - w, y, z + h / 2), (x + w, y, z + h / 2), (x, y, z - h / 2), (x - w * .82, y - d, z + h * .41), (x + w * .82, y - d, z + h * .41), (x, y - d, z - h * .32)], [(3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)], m, False)
wedge((0, tilt(TOP + .012) - .030, TOP + .012), .060, .092, .020, steel); wedge((0, tilt(TOP + .012) - .049, TOP + .015), .043, .066, .006, wood)
# The seat, and two arms that end in a wedge.
cushion((0, -.03, SEAT - .02), (.46, .47, .115), leather); box((0, -.03, SEAT - .105), (.52, .50, .070), wood); box((0, -.283, SEAT - .105), (.50, .008, .010), steel, .002)
for k in (-1, 1):
    arm = [(k * (.278 + .012 * math.sin(t * math.pi)), .235 - .52 * t, SEAT + .235 - .022 * t * t) for t in np.linspace(0, 1, 26)]
    bar(arm, (.046, .062), wood, "arm"); bar([(x, y, z + .033) for x, y, z in arm], (.012, .066), leather, "rest"); bar([(x, y, z - .026) for x, y, z in arm], (.006, .068), steel, "armline")
    box((k * .279, -.290, SEAT + .185), (.066, .022, .062), dark, .006); wedge((k * .279, -.302, SEAT + .185), .022, .040, .008, steel)
    box((k * .279, -.250, SEAT + .06), (.036, .036, .30), wood, .006); box((k * .279, -.270, SEAT + .06), (.008, .004, .26), steel, .001); box((k * .279, .215, SEAT + .06), (.036, .036, .30), wood, .006)
    box((k * .235, -.25, .20), (.045, .045, .40), wood, .006)
root.rotation_euler = (0, 0, math.radians(-19)); root.location = (-.02, 0, 0)

# The light of the portraits, moved to the chair.
F = (0, -.05, 1.12); studio.area("key", (-1.7, -1.5, 2.35), F, .50, 118, (1, .84, .66)); studio.area("fill", (1.9, -2.0, 1.3), F, 1.8, 7, (.75, .84, 1)); studio.area("rim", (1.15, 1.25, 1.75), F, .5, 74, (.62, .76, 1)); studio.area("back", (-1.2, 1.1, 1.8), F, .4, 26, (1, .86, .70)); studio.area("sheen", (-.25, -2.6, 1.9), (0, 0, 1.1), 1.1, 16, (1, .94, .88))
cam = studio.camera(size=1.06, top=1.545, dist=3.4, height=1.36); cam.data.shift_x = 0
s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = 640, 768, int(scale * 100); s.cycles.samples = samples; s.render.filepath = out; bpy.ops.render.render(write_still=True)
