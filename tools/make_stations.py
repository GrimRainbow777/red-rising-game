"""Models the four orbital places, the landmarks and the settlements on the moons: python3 tools/make_stations.py [name ..].
One unit is the radius of the moon in the middle, or of the station when there is none. Parts that turn on their own are separate nodes; MapStation.cs moves them."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import bpy
import bmesh
from mathutils import Matrix, Vector, noise
from modelkit import Model, Style, move, rgb, scale, turn
from make_ships import engine

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'stations')
TAU = math.tau
STEEL, LIT, DARK, GUN, PALE = Style('8c97a8', .10), Style('8791a2', .42), Style('3d4656', .06), Style('20262f'), Style('d4d8de', .16)
IVORY, HALL, GOLD, RUST, BONE = Style('ece3cf', .10), Style('dcd3c0', .62), Style('dcb56a'), Style('96583f'), Style('c9b99f', .12)
WARM, COLD, WORK, RED, LAVA, WELD = Style('ffc78c', lamp=1.5), Style('b4dcff', lamp=1.5), Style('ffe2b4', lamp=1.5), Style('ff4a38', lamp=3, blink=.2), Style('ff5a1c', lamp=2.2), Style('bfe4ff', lamp=2.9, blink=.6)
GLASS = Style('9fb8c8', .75)


def outline(w, up, low, chine=0, z=0, ridge=.16):
    """A hull section: a flat ridge on top, a long slope down to a sharp side, and a shallower belly."""
    return [(ridge * w, up + z), (w * .62, up * .52 + z), (w, chine + z), (w * .55, -low * .62 + z), (ridge * w, -low + z), (-ridge * w, -low + z), (-w * .55, -low * .62 + z), (-w, chine + z), (-w * .62, up * .52 + z), (-ridge * w, up + z)]
def section(y, *a, **k): return [(x, y, z) for x, z in outline(*a, **k)]


def spin(a, r=0, z=0): return turn(a) @ move(r, 0, z)
def beacon(m, p, size=.022, style=None, blink=0):
    with m.at(move(*p)): m.ball(size, (style or RED).but(blink=blink or m.rng.uniform(.05, 1)), 6)


def craft(m, long, paint, kind=0):
    """A small ship for a berth, bow towards +y."""
    s = lambda y, w, u, l: [(x * long, y * long, z * long) for x, z in ((.16 * w, u), (w, 0), (.5 * w, -l), (-.5 * w, -l), (-w, 0), (-.16 * w, u))]
    if kind == 1:
        with m.at(move(0, .38 * long, 0)): m.box((.13 * long, .20 * long, .12 * long), paint, taper=(.7, .8))
        m.beam((0, -.4 * long, 0), (0, .34 * long, 0), .05 * long, DARK)
        for i in range(4):
            for x in (-.075, .075): m.tube((x * long, (-.27 + i * .145) * long, 0), (x * long, (-.15 + i * .145) * long, 0), .066 * long, .066 * long, PALE if i % 2 else GOLD, 8)
        with m.at(move(0, -.40 * long, 0)): m.box((.2 * long, .14 * long, .15 * long), RUST)
        w = .06
    else:
        m.loft([s(-.42, .075, .07, .055), s(-.30, .105, .085, .065), s(.05, .085, .062, .05), s(.5, .006, .006, .006)], [paint, paint, DARK, DARK, DARK, paint])
        with m.at(move(0, -.26 * long, .095 * long)): m.box((.06 * long, .18 * long, .07 * long), LIT, taper=(.6, .6))
        for x in (1, -1): m.face([(x * .08 * long, -.12 * long, 0), (x * .22 * long, -.42 * long, -.01 * long), (x * .08 * long, -.36 * long, 0)][::x], paint); m.face([(x * .08 * long, -.12 * long, 0), (x * .22 * long, -.42 * long, -.01 * long), (x * .08 * long, -.36 * long, 0)][::-x], STEEL)
        w = .05
    for x in (-w, w):
        with m.at(move(x * long, -.475 * long if kind else -.43 * long, .01 * long)): m.box((.06 * long, .015 * long, .06 * long), COLD)


def frame(m, long, done, paint):
    """A warship on the slip, bow towards +y: ribs, stringers and as much of its skin as is done, from the stern on."""
    def cut(y):
        t = y / long + .5; w = (.050 + .075 * math.sin(math.pi * min(1, .22 + t * .62)) ** 1.5) * (1 - max(0, t - .55) ** 1.4 * 2.6); w = max(w, .008) * long * .95; return [(x, y, z) for x, _, z in section(0, w, w * .85, w * .72, ridge=.2)]
    count = 11; ys = [(-.46 + .96 * i / (count - 1)) * long for i in range(count)]
    built = max(2, round(done * (count - 1)) + 1)
    if done > .15: m.loft([cut(y) for y in ys[:built]], [paint, paint, LIT, STEEL, DARK, STEEL, LIT, paint, paint, STEEL])
    if done >= 1:
        with m.at(move(0, -.26 * long, .085 * long)): m.box((.07 * long, .30 * long, .05 * long), LIT, taper=(.6, .7))
        with m.at(move(0, -.31 * long, .13 * long)): m.box((.045 * long, .10 * long, .06 * long), HALL, GOLD, (.7, .6))
        with m.at(move(0, -.40 * long, .10 * long) @ turn(math.pi / 2, 'Y')): m.blade([(.03 * long, -.08 * long), (.03 * long, .10 * long), (-.10 * long, -.13 * long)], .02 * long, paint, .006 * long, None, GOLD)
        for x in (1, -1):
            with m.at(move(x * .085 * long, -.18 * long, 0) @ turn(x * .2, 'Y')): m.blade([(0, -.20 * long), (x * .11 * long, -.28 * long), (x * .08 * long, -.05 * long), (0, .18 * long)], .022 * long, paint, .010 * long, None, GOLD)
    else:
        for y in ys[max(built - 1, 0) if done > .15 else 0:]:
            ring = cut(y); near = [(0 + x * .8, y, z * .8) for x, _, z in ring]
            for i in range(10): m.beam(ring[i], ring[(i + 1) % 10], .011, RUST if ys.index(y) % 2 else BONE)
        for i in (1, 2, 4, 5, 7, 8):
            for a, b in zip(ys[built - 1 if done > .15 else 0:], ys[(built - 1 if done > .15 else 0) + 1:]): m.beam(cut(a)[i], cut(b)[i], .007, BONE)
        if done > .15:
            for i in (0, 2, 7): p = cut(ys[built - 1])[i]; beacon(m, (p[0] * 1.05, p[1], p[2] * 1.05), .012, WELD, .15 + .27 * i)
    for x in (-.03, .03):
        if done > .5:
            with m.at(move(x * long, -.47 * long, 0)): m.box((.035 * long, .02 * long, .04 * long), DARK if done < 1 else COLD)


def rock(m, radii, seed, craters, cutters, paint, dark, inside, node='body', faces=46000):
    """A lumpy moon with holes cut into it. Cutters are (matrix, radius at the mouth, radius at the end, length) or (matrix, inner, outer, height) of a trench."""
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=6, radius=1); rng = np.random.default_rng(seed); off = Vector((seed * 3.7, seed, -seed)); spots = []
    for r0, r1, n in craters:
        for _ in range(n): d = Vector(rng.normal(size=3)).normalized(); spots.append((d, rng.uniform(r0, r1)))
    for v in bm.verts:
        d = v.co.normalized(); h = .075 * noise.fractal(d * 1.3 + off, 1, 2, 2) + .012 * noise.fractal(d * 6 + off, .8, 2.1, 3)
        for c, r in spots:
            t = (d - c).length / r
            if t < 1.6: h += .075 * r * math.exp(-((t - 1) / .20) ** 2) - .34 * r * max(0, 1 - (t / .93) ** 3.2)
        v.co = Vector((d.x * radii[0], d.y * radii[1], d.z * radii[2])) * (1 + h)
    me = bpy.data.meshes.new('rock'); bm.to_mesh(me); bm.free(); ob = bpy.data.objects.new('rock', me); bpy.context.scene.collection.objects.link(ob); me.materials.append(bpy.data.materials.new('rock')); made = [ob]
    mod = ob.modifiers.new('less', 'DECIMATE'); mod.ratio = faces / len(me.polygons)
    for i, (M, a, b, c, kind) in enumerate(cutters):
        k = Model(); st = Style('808080')
        if kind == 'hole': k.lathe([(.0001, 0), (b, 0), (a, c), (.0001, c)], st, 40)
        else: k.lathe([(a, -c / 2), (b, -c / 2), (b, c / 2), (a, c / 2)], st, 120, closed=True)
        part = k.parts[('body', 0)]; cm = bpy.data.meshes.new('cut'); cm.from_pydata([M @ Vector(v) for v in part.v], [], part.f); b2 = bmesh.new(); b2.from_mesh(cm); bmesh.ops.remove_doubles(b2, verts=b2.verts, dist=1e-5); bmesh.ops.recalc_face_normals(b2, faces=b2.faces); b2.to_mesh(cm); b2.free()
        cm.materials.append(bpy.data.materials.new('metal')); co = bpy.data.objects.new('cut', cm); bpy.context.scene.collection.objects.link(co); made.append(co); mod = ob.modifiers.new('hole', 'BOOLEAN'); mod.object = co; mod.operation = 'DIFFERENCE'; mod.solver = 'EXACT'; mod.material_mode = 'TRANSFER'
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); names = [s.name if s else '' for s in ev.materials]; cut = np.zeros(len(ev.polygons), np.int32); ev.polygons.foreach_get('material_index', cut); metal = np.array([names[i].startswith('metal') if i < len(names) else False for i in cut])
    ev.polygons.foreach_set('use_smooth', ~metal); ev.set_sharp_from_angle(angle=math.radians(50)); ev.calc_loop_triangles(); t = len(ev.loop_triangles)
    get = lambda name, size, kind: (lambda a: (ev.loop_triangles.foreach_get(name, a), a)[1])(np.zeros(t * size, kind)); verts, loops, polys = get('vertices', 3, np.int32), get('loops', 3, np.int32), get('polygon_index', 1, np.int32)
    co = np.zeros(len(ev.vertices) * 3, np.float32); ev.vertices.foreach_get('co', co); co = co.reshape(-1, 3); no = np.zeros(len(ev.loops) * 3, np.float32); ev.corner_normals.foreach_get('vector', no)
    a, b = np.array(rgb(paint)), np.array(rgb(dark)); shade = np.array([min(1, max(0, .5 + .9 * noise.fractal(Vector(p) * 2.1 + off, 1, 2, 5) + .25 * noise.noise(Vector(p) * 14))) for p in co.tolist()])
    for c, r in spots[:40]:
        d = co / np.linalg.norm(co, axis=1, keepdims=True); far = np.linalg.norm(d - np.array(c), axis=1) / r; shade = shade + .34 * np.exp(-((far - 1) / .13) ** 2) - .26 * (far < .85)
    shade = np.clip(shade, 0, 1)[:, None]; tone = (b + (a - b) * shade)[verts].reshape(-1, 3, 3); isit = metal[polys]; tone[isit] = inside.paint
    what = np.zeros((t, 3, 8), np.float32); what[:, :, :3] = tone; what[:, :, 3] = np.where(isit, inside.windows, 0)[:, None]; what[:, :, 7] = np.where(isit, 0, 1)[:, None]
    pos = co[verts].reshape(-1, 3, 3); r = np.hypot(pos[..., 0], pos[..., 1]); uv = np.stack([np.arctan2(pos[..., 1], pos[..., 0]) * .9, pos[..., 2]], -1); hole = np.linalg.norm(pos.mean(1), axis=1); uv[isit] = np.stack([pos[isit][..., 1] + pos[isit][..., 2], pos[isit][..., 0]], -1)
    m.extra[node] = (pos, no.reshape(-1, 3)[loops].reshape(-1, 3, 3), uv.astype(np.float32), what, np.ones((t, 3, 2), np.float32))
    for o in made: bpy.data.objects.remove(o)


def phobos():
    """An oblong dark rock under a crust of city, needles on every side like pins in a cushion, and two great docks around it that cross at right angles."""
    m = Model(2); radii = Vector((1.12, .93, .87)); black, plate, pier = Style('565e6a', .16), Style('747e8c', .30), Style('39404a', .08); sign, line, glass = Style('dfe6ee', lamp=.95), Style('4f9fe0', lamp=1.0), Style('8fa6b8', .62)
    face = turn(math.pi / 2, 'Y'); mouths = [turn(-.62) @ turn(-.55, 'Y') @ face, turn(2.3) @ turn(.6, 'Y') @ face]
    rock(m, radii, 4, [(.22, .34, 5), (.10, .20, 16)], [(M @ move(0, 0, .48), .20, .17, .9, 'hole') for M in mouths] + [(turn(a, 'X') @ turn(b, 'Y'), .84, 1.4, .035, 'trench') for a, b in ((.5, .3), (-.9, .5))], '8b8178', '4a4541', Style('3b424d', .6), faces=15000)
    for M in mouths:
        with m.at(M):
            m.lathe([(.155, .50), (.155, .99), (.21, 1.01), (.21, .96)], [LIT, WARM, STEEL], 28); m.ring(.13, .02, .02, WORK, 28, z=.62)
    # The crust: low blocks between the towers, and boulevards that shine through them.
    golden = math.pi * (3 - math.sqrt(5))
    def out(d): lo, la = math.atan2(d.y, d.x), math.asin(max(-1, min(1, d.z))); return turn(lo) @ turn(math.pi / 2 - la, 'Y') @ move(0, 0, 1 / math.sqrt(sum((d[i] / radii[i]) ** 2 for i in range(3))) * .985)
    def shore(d, near): return any(math.acos(max(-1, min(1, d.dot((M @ Vector((0, 0, 1))).normalized())))) < near for M in mouths)
    for i in range(520):
        z = 1 - 2 * (i + .5) / 520; r = math.sqrt(1 - z * z); d = Vector((r * math.cos(i * golden * 1.7), r * math.sin(i * golden * 1.7), z))
        if shore(d, .25) or noise.noise(d * 2.3) < -.22: continue
        with m.at(out(d) @ turn(m.rng.uniform(0, 3))): m.box((m.rng.uniform(.04, .10), m.rng.uniform(.04, .12), m.rng.uniform(.05, .10)), [plate, black, LIT, STEEL][i % 4], taper=(.85, .85))
    for a, b, lamp in ((.5, .3, Style('ff9a5c', lamp=1.7)), (-.9, .5, Style('6fc4ff', lamp=1.7))):
        with m.at(turn(a, 'X') @ turn(b, 'Y') @ scale(1.0, .86, 1)): m.ring(1.0, .06, .012, lamp, 90)
    # The needles. Those that stand clear of both docks may grow as tall as they like.
    many = 190
    for i in range(many):
        z = 1 - 2 * (i + .5) / many; r = math.sqrt(1 - z * z); d = Vector((r * math.cos(i * golden), r * math.sin(i * golden), z))
        if shore(d, .20): continue
        free = min(abs(d.z), abs(d.y)) > .30; tall = m.rng.uniform(.14, .30) if not free else m.rng.uniform(.26, .52) + (.34 if i % 9 == 0 else 0); w = .022 + .045 * tall + .012 * m.rng.random(); skin = [glass, LIT, HALL, glass, plate][i % 5]; tip = [STEEL, GOLD, PALE][i % 3]
        with m.at(out(d) @ turn(m.rng.uniform(0, 3))):
            m.lathe([(w * 1.5, 0), (w * 1.1, tall * .16), (w, tall * .18), (w * .72, tall * .62), (w * .84, tall * .64), (w * .5, tall * .70), (.004, tall)], [black, tip, skin, tip, skin, STEEL], 6, smooth=False)
            if tall > .40 or i % 6 == 0: beacon(m, (0, 0, tall), .011)
    # The docks: black hoops with white signs, red lamps, and ships along both of their edges.
    for R, tip, start in ((1.52, Matrix(), .30), (1.74, turn(math.pi / 2, 'X'), .52)):
        with m.at(tip):
            m.lathe([(R - .075, -.10), (R - .03, -.18), (R + .045, -.18), (R + .08, -.12), (R + .08, .12), (R + .045, .18), (R - .03, .18), (R - .075, .10)], [plate, black, plate, black, plate, black, plate, LIT], 96, smooth=False, closed=True)
            m.ring(R - .078, .008, .03, WORK, 96); m.ring(R + .080, .006, .007, line, 96, z=.112); m.ring(R + .080, .006, .007, line, 96, z=-.112); m.ring(R + .01, .05, .03, STEEL, 96, z=.192); m.ring(R + .01, .05, .03, STEEL, 96, z=-.192)
            for i in range(4):
                with m.at(turn(start + i * TAU / 4)): m.truss((.86, 0, 0), (R - .07, 0, 0), .07, 6, STEEL); m.beam((.84, 0, 0), (R - .06, 0, 0), .030, LIT)
            for i in range(32):
                a = i * TAU / 32
                # The two docks run through each other's gaps, so nothing lies in the berths there.
                if min(abs(math.sin(a)), 1) < .13: continue
                with m.at(turn(a) @ move(R, 0, 0)):
                    if i % 4 == 1:
                        for y, w in ((-.075, .050), (0, .075), (.06, .022)):
                            with m.at(move(.084, y, 0)): m.box((.006, w, .085), sign)
                    if i % 4 == 3: m.bevel = .004; m.box((.23, .15, .26), plate, taper=(.8, .8)); m.bevel = 0; m.lathe([(.05, .13), (.035, .22), (.05, .23), (.004, .34)], [glass, GOLD, STEEL], 8); beacon(m, (0, 0, .35), .016)
                    for s in (1, -1):
                        beacon(m, (.08, .10, s * .145), .012, RED, (i % 8) / 8 + .06); m.beam((.02, 0, s * .18), (.02, 0, s * .30), .022, pier)
                        if (i * 5 + (s > 0) + (R > 1.6) * 3) % 4: 
                            with m.at(move(.02 + .055 * s, 0, s * .27) @ turn(math.pi / 2 * s)): craft(m, .24 if i % 3 else .17, [PALE, STEEL, BONE, IVORY][(i + (s > 0)) % 4], 1 if i % 3 != 1 else 0)
    # Fat little freighters come up from Mars.
    for i in range(14):
        a, b = m.rng.uniform(0, TAU), m.rng.uniform(-.6, .6); r = m.rng.uniform(1.95, 2.12)
        with m.at(turn(a) @ turn(b, 'Y') @ move(r, 0, 0) @ turn(m.rng.uniform(-.4, .4))): craft(m, .085, BONE if i % 2 else PALE, 1)
    return m, dict(reach=.28, rays=22)


def flaminius():
    """The front door of the capital: an ivory cathedral that hangs in space, between a wheel of halls and a wheel of docks."""
    m = Model(4); m.bevel = .003
    m.lathe([(.05, -.42), (.115, -.36), (.125, -.22), (.105, -.20), (.105, -.08), (.135, -.05), (.135, .02), (.10, .06), (.095, .24), (.15, .28), (.165, .33), (.15, .38), (.085, .42), (.075, .55), (.095, .58), (.06, .64), (.030, .68), (.022, .86), (.0045, 1.10)], [STEEL, LIT, GOLD, HALL, GOLD, IVORY, IVORY, HALL, GOLD, HALL, IVORY, IVORY, HALL, GOLD, IVORY, GOLD, IVORY, GOLD], 24)
    m.lathe([(.137, -.02), (.143, -.015), (.137, -.01)], COLD, 24); m.lathe([(.166, .325), (.173, .33), (.166, .335)], WARM, 24); beacon(m, (0, 0, 1.105), .012)
    m.lathe([(.05, -.42), (.035, -.60), (.05, -.62), (.03, -.70), (.012, -.92), (.002, -1.06)], [DARK, GOLD, STEEL, STEEL, STEEL], 12); beacon(m, (0, 0, -1.06), .012, COLD.but(lamp=2.6))
    # Buttresses, and a crown of petals around the spire.
    for i in range(8):
        with m.at(spin(i * TAU / 8, .09, 0) @ turn(math.pi / 2, 'X')):
            m.blade([(0, .08), (.085, -.02), (.10, .10), (.05, .26), (.0, .30)], .016, IVORY, .006, None, GOLD); m.blade([(.0, -.38), (.10, -.52), (.085, -.34), (.04, -.18), (0, -.16)], .014, STEEL, .006, None, GOLD)
    for i in range(12):
        with m.at(spin(i * TAU / 12, .12, .385) @ turn(.55, 'Y') @ turn(math.pi / 2)): m.blade([(-.028, 0), (.028, 0), (.034, .10), (0, .20), (-.034, .10)], .010, GOLD if i % 2 else IVORY, .008)
    for i in range(6):
        with m.at(turn(i * TAU / 6)): m.tube((.09, 0, .56), (.105, 0, .74), .006, .002, IVORY, 6); beacon(m, (.105, 0, .745), .006)
    # The wheel of halls.
    m.node = 'halls'; m.bevel = 0; z = .14; n = 96
    m.lathe([(.50, z - .035), (.525, z - .06), (.60, z - .06), (.625, z - .03), (.625, z + .03), (.60, z + .06), (.525, z + .06), (.50, z + .035)], [IVORY, STEEL, GOLD, HALL, GOLD, IVORY, IVORY, HALL], n, smooth=False, closed=True); m.ring(.497, .008, .018, WARM, n, z); m.ring(.5625, .035, .010, GOLD, n, z + .062); m.ring(.627, .006, .012, WARM, n, z)
    for i in range(6):
        with m.at(turn(i * TAU / 6)):
            m.tube((.10, 0, z), (.51, 0, z), .026, .020, IVORY, 8, (False, False)); m.tube((.12, 0, z + .13), (.51, 0, z + .04), .007, .007, GOLD, 5, (False, False)); m.tube((.12, 0, z - .11), (.51, 0, z - .04), .007, .007, STEEL, 5, (False, False))
            with m.at(move(.5625, 0, z + .06)): m.lathe([(.040, 0), (.034, .035), (.045, .045), (.030, .070), (.006, .085), (.002, .16)], [HALL, GOLD, IVORY, IVORY, GOLD], 12); beacon(m, (0, 0, .16), .006)
        with m.at(spin((i + .5) * TAU / 6, .5625, z + .058)): m.ball(.044, GLASS, 14, True)
    # The wheel of docks.
    m.node = 'docks'; z = -.24; n = 96
    m.lathe([(.755, z - .03), (.775, z - .045), (.83, z - .045), (.85, z - .02), (.85, z + .02), (.83, z + .045), (.775, z + .045), (.755, z + .03)], [STEEL, DARK, STEEL, LIT, PALE, STEEL, PALE, LIT], n, smooth=False, closed=True); m.ring(.853, .006, .014, COLD, n, z); m.ring(.62, .018, .022, STEEL, n, z)
    for i in range(4):
        with m.at(turn(i * TAU / 4 + .4)): m.truss((.11, 0, z), (.76, 0, z), .055, 9, STEEL)
    for i in range(16):
        with m.at(turn(i * TAU / 16)):
            with m.at(move(.80, 0, z)): m.box((.13, .052, .115), PALE, IVORY, (.8, .7)); m.box((.135, .030, .03), WARM)
            m.beam((.84, 0, z), (1.02, 0, z), .024, STEEL, .018); m.beam((.87, 0, z + .012), (1.01, 0, z + .012), .008, COLD, .004); beacon(m, (1.025, 0, z), .009, None, i / 16 + .03)
            if i % 4 != 3:
                with m.at(move(.955, .046, z) @ turn(-math.pi / 2)): craft(m, [.24, .17, .20][i % 3], [IVORY, PALE, STEEL][i % 3], 1 if i % 5 == 1 else 0)
            if i % 3 == 0:
                with m.at(move(.935, -.040, z) @ turn(-math.pi / 2)): craft(m, .14, BONE)
    return m, dict(reach=.16, rays=32)


def venus():
    """The shipyards: a spine as long as a city with eight open slips, where the ships of the Society grow from bare ribs to armor."""
    m = Model(6); m.bevel = .003
    eight = lambda r: [(r * math.cos(i * TAU / 8 + TAU / 16), r * math.sin(i * TAU / 8 + TAU / 16)) for i in range(8)]
    m.loft([[(x, a, b) for a, b in eight(.062)] for x in (-1.16, 1.16)], [IVORY, HALL, IVORY, IVORY, IVORY, HALL, IVORY, DARK]); m.bevel = 0
    for x in range(-11, 12):
        if abs(x) > 1: m.loft([[(x * .1 + d, a, b) for a, b in eight(.072)] for d in (-.008, .008)], GOLD if x % 4 == 0 else STEEL)
    m.truss((-1.14, 0, .105), (1.14, 0, .105), .06, 26, BONE); m.beam((-1.14, 0, -.066), (1.14, 0, -.066), .022, WORK, .008)
    # The tower of the masters in the middle.
    m.lathe([(.03, -.46), (.05, -.30), (.12, -.24), (.16, -.14), (.16, -.08), (.13, -.06), (.13, .06), (.16, .08), (.175, .15), (.15, .20), (.10, .23), (.085, .36), (.115, .39), (.115, .43), (.06, .48), (.025, .52), (.018, .70), (.004, .92)], [STEEL, STEEL, LIT, STEEL, GOLD, HALL, GOLD, HALL, IVORY, GOLD, HALL, GOLD, HALL, IVORY, GOLD, IVORY, GOLD], 24); beacon(m, (0, 0, .925), .013); beacon(m, (0, 0, -.47), .013, COLD.but(lamp=2.6))
    for i in range(8):
        with m.at(spin(i * TAU / 8 + .2, .13, .19) @ turn(.45, 'Y') @ turn(math.pi / 2)): m.blade([(-.03, 0), (.03, 0), (.03, .08), (0, .15), (-.03, .08)], .010, IVORY, .007, None, GOLD)
    # Piers between the slips, a crane on each, and a rail along their ends.
    for x in (-1.12, -.70, -.27, .27, .70, 1.12):
        for s in (1, -1):
            with m.at(scale(1, 1, 1) if s > 0 else turn(math.pi)):
                px = x * s
                with m.at(move(px, .47, .02)): m.box((.050, .84, .055), BONE, LIT); m.box((.018, .84, .064), GOLD); m.box((.054, .70, .010), WORK)
                with m.at(move(px, .91, .045)): m.box((.10, .09, .16), IVORY, GOLD, (.7, .7)); m.box((.104, .06, .03), WARM)
                m.tube((px, .91, .12), (px, .91, .24), .008, .003, STEEL, 6); beacon(m, (px, .91, .245), .012)
    for s in (1, -1):
        for x0, x1 in ((-1.12, -.27), (.27, 1.12)): m.beam((x0, s * .935, .03), (x1, s * .935, .03), .026, STEEL); m.beam((x0, s * .10, .03), (x1, s * .10, .03), .03, STEEL)
    m.bevel = .0025
    for i, (x, s, done) in enumerate([(-.91, 1, 1), (-.485, 1, .30), (.485, 1, 1), (.91, 1, .62), (-.91, -1, .45), (-.485, -1, 1), (.485, -1, 0), (.91, -1, 1)]):
        with m.at(move(x, s * .52, .01) @ (Matrix() if s > 0 else turn(math.pi))):
            m.bevel = .0025 if done else 0; frame(m, .72, done, [IVORY, PALE, Style('c9a566', .1)][i % 3]); m.bevel = 0
            # Arches over the slip, and a bridge crane that hangs under them.
            for y in (-.30, -.02, .26):
                arch = [(-.185, y, -.02), (-.185, y, .12), (-.11, y, .185), (.11, y, .185), (.185, y, .12), (.185, y, -.02)]
                for a, b in zip(arch, arch[1:]): m.beam(a, b, .014, GOLD if done < 1 else STEEL)
                beacon(m, (0, y, .195), .009, WORK.but(lamp=2.4, blink=0))
            for w in (-.11, .11): m.beam((w, -.32, .185), (w, .28, .185), .010, STEEL)
            if done < 1:
                y = -.32 + .60 * done
                with m.at(move(0, y + .05, .17)): m.box((.24, .05, .025), GOLD)
                m.beam((.03, y + .05, .17), (.03, y + .05, .09), .006, DARK); beacon(m, (.03, y + .05, .085), .011, WELD, .4 + .1 * i); beacon(m, (-.08, y + .02, .06), .010, WELD, .1 * i + .05)
    # Wings that catch the light, and fins that shed the heat, at both ends.
    for s in (1, -1):
        with m.at(Matrix() if s > 0 else turn(math.pi)):
            m.tube((1.16, 0, 0), (1.38, 0, 0), .040, .018, STEEL, 10)
            for i in range(6):
                with m.at(turn(i * TAU / 6, 'X') @ move(1.27, 0, 0) @ turn(math.pi / 2, 'X')): m.slab([(-.075, .05), (.075, .05), (.055, .27), (-.055, .27)], .008, Style('3f5a92'), BONE); m.beam((-.065, .16, 0), (.065, .16, 0), .010, BONE); m.beam((-.055, .272, 0), (.055, .272, 0), .014, GOLD)
            beacon(m, (1.385, 0, 0), .012)
    m.node = 'wheel'; m.lathe([(.315, -.025), (.335, -.045), (.375, -.045), (.395, -.02), (.395, .02), (.375, .045), (.335, .045), (.315, .025)], [IVORY, STEEL, GOLD, HALL, GOLD, IVORY, IVORY, HALL], 64, smooth=False, closed=True); m.ring(.397, .006, .012, WARM, 64)
    for i in range(4):
        with m.at(turn(i * TAU / 4 + TAU / 8)): m.tube((.12, 0, 0), (.32, 0, 0), .016, .014, IVORY, 8, (False, False))
        with m.at(spin(i * TAU / 4 + TAU / 8, .355, .04)): m.ball(.032, GLASS, 12, True)
    return m, dict(reach=.17, rays=32)


def dockyards():
    """The yards above Ganymede: one gray crescent, a third of the way around the moon, with warships side by side in its slips like the teeth of a comb."""
    m = Model(8); R = 1.72; half = math.radians(62); a0, a1 = -half, half; n = 72; slate, hull = Style('7d8894', .22), Style('5a6470', .10)
    m.lathe([(1.60, -.06), (1.63, -.12), (1.72, -.14), (1.80, -.10), (1.80, .06), (1.75, .13), (1.65, .13), (1.60, .07)], [LIT, DARK, hull, slate, PALE, slate, slate, HALL], n, a0, a1, smooth=False, closed=True)
    m.ring(1.803, .008, .020, WORK, n, z=-.02, start=a0, end=a1); m.ring(1.597, .008, .024, COLD, n, start=a0, end=a1); m.ring(1.70, .05, .016, STEEL, n, z=.137, start=a0, end=a1)
    # A lighter gallery floats above the dock on struts, for the masters of the yard.
    m.lathe([(1.66, .24), (1.68, .22), (1.75, .22), (1.77, .245), (1.75, .275), (1.68, .275)], [HALL, STEEL, HALL, PALE, GOLD, PALE], n, a0 * .72, a1 * .72, smooth=False, closed=True)
    for i in range(27):
        a = a0 + (a1 - a0) * (i + .5) / 27
        with m.at(turn(a)):
            for y in (-.022, .022): m.beam((1.66, y * 2, .13), (1.70, y, .23), .010, STEEL) if abs(a) < half * .72 else None
            with m.at(move(1.70, 0, .135)): m.greeble((.12, .10, .055), [slate, STEEL, LIT, hull], 4, lamp=WARM)
            with m.at(move(1.70, 0, -.14) @ turn(math.pi, 'X')): m.greeble((.12, .10, .07), [hull, DARK, STEEL], 4)
    count = 13
    for i in range(count + 1):
        a = a0 + (a1 - a0) * (.02 + .96 * i / count)
        with m.at(turn(a)):
            # Between two slips stands a pier with a crane.
            m.beam((1.79, 0, -.02), (2.17, 0, -.02), .034, slate, .055); m.beam((1.82, 0, .012), (2.15, 0, .012), .012, WORK, .006); beacon(m, (2.18, 0, 0), .013, None, i / 14 + .03)
            m.beam((1.86, 0, 0), (1.86, 0, .17), .016, STEEL); m.beam((1.80, 0, .17), (2.12, 0, .17), .012, GOLD if i % 3 == 0 else STEEL); m.beam((1.86, 0, .20), (2.10, 0, .172), .005, STEEL); beacon(m, (2.12, 0, .175), .009, WORK.but(lamp=2.4, blink=0))
        if i == count: continue
        a += (a1 - a0) * .48 / count; done = [1, .5, 1, 0, 1, .7, 1, .3, 1, 1, .6, 1, 0][i]
        with m.at(turn(a) @ move(2.0, 0, -.01) @ turn(-math.pi / 2)): m.bevel = .002 if done else 0; frame(m, .40, done, [slate, PALE, Style('8e8478', .1), hull][i % 4]); m.bevel = 0
    # The two horns: a tower of command at one end, stores of helium at the other.
    with m.at(turn(a1) @ move(1.70, 0, 0)):
        m.bevel = .006; m.box((.24, .16, .30), slate, taper=(.8, .8)); m.bevel = 0
        m.lathe([(.09, .14), (.075, .30), (.12, .34), (.12, .39), (.06, .43), (.045, .62), (.07, .65), (.05, .70), (.010, .74), (.003, .98)], [HALL, STEEL, GOLD, HALL, STEEL, LIT, GOLD, PALE, STEEL], 14); beacon(m, (0, 0, .98), .020, None, .1); m.lathe([(.09, -.14), (.05, -.34), (.012, -.38), (.003, -.58)], [LIT, STEEL, STEEL], 12); beacon(m, (0, 0, -.58), .014)
    with m.at(turn(a0) @ move(1.70, 0, 0)):
        m.bevel = .006; m.box((.22, .14, .26), slate, taper=(.85, .85)); m.bevel = 0
        for x in (-.07, .07):
            for z in (-.09, .03, .15):
                with m.at(move(x, -.12, z - .03)): m.ball(.055, PALE if z < .1 else BONE, 12)
    return m, dict(reach=.20, rays=26)


def deimos():
    """The small moon of Mars, a base of the navy: a collar of armor on the smooth rock, guns that look outwards, and warships at two long moorings."""
    m = Model(12); armor = Style('6b7480', .18)
    rock(m, (1.0, .84, .78), 9, [(.30, .42, 3), (.10, .20, 14), (.04, .09, 60)], [(move(0, 0, 0), .74, 1.4, .10, 'trench'), (turn(.5) @ turn(math.pi / 2, 'Y') @ move(0, 0, .42), .26, .22, .9, 'hole')], 'b8a48e', '7a6b5c', Style('454d59', .5), faces=16000)
    m.ring(.80, .06, .07, armor, 80); m.ring(.835, .012, .02, COLD, 80)
    for i in range(12):
        with m.at(spin(i * TAU / 12, .94)):
            m.bevel = .006; m.box((.16, .30, .20), armor, taper=(.8, .8)); m.bevel = 0; m.box((.165, .18, .02), WORK)
            if i % 3 == 0:
                with m.at(move(.05, 0, .10)): m.ball(.06, STEEL, 12, True); [m.tube((.02, y, .03), (.24, y, .09), .010, .008, DARK, 6) for y in (-.02, .02)]
    for s in (1, -1):
        with m.at(Matrix() if s > 0 else turn(math.pi) @ turn(.5)):
            m.truss((.98, 0, 0), (1.78, 0, 0), .06, 9, STEEL); beacon(m, (1.80, 0, 0), .020)
            for k, x in enumerate((1.24, 1.60)):
                for y in (1, -1): m.beam((x, 0, 0), (x, y * .13, 0), .02, STEEL)
                with m.at(move(x, .19, 0) @ turn(-math.pi / 2)): craft(m, .46 - .10 * k, PALE)
                with m.at(move(x, -.19, 0) @ turn(-math.pi / 2)): craft(m, .38, armor)
    for la, lo, h in ((60, 20, .34), (-55, 200, .30), (40, 130, .24)):
        with m.at(turn(math.radians(lo)) @ turn(math.pi / 2 - math.radians(la), 'Y') @ move(0, 0, .74)): m.lathe([(.12, 0), (.08, .10), (.05, .12), (.04, h), (.07, h + .02), (.01, h + .06)], [armor, LIT, STEEL, HALL, STEEL], 10); beacon(m, (0, 0, h + .07), .02)
    return m, dict(reach=.25, rays=26)


def hold():
    """Asgard: a black station in the sky over the southern ice of Mars, and the stone needles below it in which the clans live."""
    m = Model(14); stone, hall, snow, frost = Style('2c313b'), Style('3a414e', .62), Style('dfe9f0'), Style('9fd4ff', lamp=2.2); cliff = Style('6b6562', rock=True)
    # The station hangs like a mountain upside down, and carries a crown of halls in three steps.
    m.lathe([(.01, -1.05), (.13, -.78), (.20, -.60), (.42, -.42), (.55, -.24), (.92, -.12), (1.0, -.02), (.97, .06), (.70, .07)], [stone, stone, hall, stone, stone, hall, STEEL, STEEL], 11, smooth=False); m.lathe([(.72, .068), (.0001, .078)], snow, 11, smooth=False); m.ring(.99, .03, .025, frost, 44, z=.02)
    m.lathe([(.56, .06), (.50, .26), (.38, .28), (.33, .50), (.24, .53), (.18, .86), (.10, .90), (.05, 1.30), (.004, 1.75)], [hall, snow, hall, STEEL, hall, GOLD, stone, stone], 9, smooth=False); beacon(m, (0, 0, 1.76), .05, frost, .1)
    for i in range(11):
        tall = .55 + .28 * ((i * 5) % 4) / 3
        with m.at(spin(i * TAU / 11 + .1, .76, .05)): m.lathe([(.095, 0), (.075, tall * .55), (.09, tall * .58), (.05, tall * .66), (.004, tall)], [hall, STEEL, stone, snow if i % 3 == 0 else stone], 6, smooth=False)
        with m.at(spin(i * TAU / 11 + .3, .60, -.30) @ turn(math.pi, 'X')): m.lathe([(.07, -.1), (.05, .22), (.004, .55 + .1 * (i % 3))], [stone, stone], 5, smooth=False)
    for i in range(4):
        with m.at(spin(i * TAU / 4 + .5, 1.0, .0)): m.box((.46, .11, .05), stone); m.box((.40, .03, .056), frost); beacon(m, (.25, 0, .05), .035)
    # The Spires. The ground lies 2 units below.
    for i in range(44):
        r = .25 + 1.45 * math.sqrt(i / 44); a = i * 2.399; tall = m.rng.uniform(.35, .85) * (1.3 - .5 * r); w = m.rng.uniform(.05, .11)
        with m.at(move(r * math.cos(a), r * math.sin(a), -2.08) @ turn(m.rng.uniform(-.13, .13), 'X') @ turn(m.rng.uniform(-.13, .13), 'Y')):
            m.lathe([(w * 2.1, 0), (w * 1.2, tall * .2), (w * .85, tall * .55), (w * .55, tall * .75), (.01, tall)], [cliff, cliff, cliff, snow], 6, smooth=False)
            if i % 2 == 0: beacon(m, (w * .95, 0, tall * .36), .022, WARM.but(lamp=2.2), 0)
    return m, dict(reach=.3, rays=26)


def hilda():
    """Hildas Station, where the road leaves the belt for Jupiter: a star with five arms full of berths, and a mast for the radio."""
    m = Model(15); hull, side = Style('9aa3ae', .22), Style('5d6774', .45)
    m.lathe([(.05, -.34), (.20, -.26), (.30, -.10), (.32, 0), (.30, .10), (.20, .20), (.12, .23), (.10, .40), (.14, .43), (.05, .50), (.012, .54), (.004, .95)], [STEEL, side, HALL, HALL, side, GOLD, LIT, GOLD, HALL, STEEL, STEEL], 20, smooth=False); beacon(m, (0, 0, .96), .035); m.ring(.325, .02, .03, WORK, 40)
    for i in range(5):
        with m.at(turn(i * TAU / 5 + math.pi / 2)):
            # An arm is a long blade with a ridge, broad at the hub and sharp at its end.
            cut = lambda x, w, h: [(x, -w, 0), (x, -w * .5, h), (x, 0, h * 1.35), (x, w * .5, h), (x, w, 0), (x, w * .5, -h), (x, 0, -h * 1.2), (x, -w * .5, -h)]
            m.loft([cut(.16, .20, .085), cut(.42, .155, .075), cut(.85, .085, .050), cut(1.22, .012, .012)], [side, hull, hull, side, side, STEEL, STEEL, side]); beacon(m, (1.24, 0, 0), .034, None, i / 5 + .04)
            m.beam((.34, 0, .098), (1.12, 0, .030), .018, WARM, .012)
            for x in (.48, .64, .80, .95):
                w = .155 - .16 * (x - .42)
                for s in (1, -1):
                    m.beam((x, s * w, 0), (x, s * (w + .07), 0), .018, STEEL); beacon(m, (x + .04, s * w * 1.02, .01), .013, COLD.but(lamp=2.2), 0)
                    if (i * 3 + round(x * 20) + s) % 3:
                        with m.at(move(x, s * (w + .10), 0)): craft(m, .20, [PALE, BONE, IVORY][(i + s) % 3], 1)
            with m.at(turn(math.pi / 5)): m.beam((.28, 0, 0), (.46, 0, 0), .04, STEEL); m.beam((.46, -.06, 0), (.46, .06, 0), .03, GOLD); beacon(m, (.50, 0, 0), .02, WARM.but(lamp=2.2), 0)
    # Ships wait in line before the gate.
    for i in range(5):
        with m.at(move(.60 + .20 * i, -1.02 - .05 * i, .02 * i) @ turn(math.pi / 2 + .24)): craft(m, .15, BONE if i % 2 else PALE, 1)
    return m, dict(reach=.25, rays=24)


# ---------------------------------------------------------------- settlements on the moons

def ground(lat, lon):
    """Places things upright on the ground of a moon with radius 1. Longitude 0 faces +z in Godot, which is -y here."""
    la, lo = math.radians(lat), math.radians(lon); return turn(lo - math.pi / 2) @ turn(math.pi / 2 - la, 'Y') @ move(0, 0, 1)


def town(m, size, dome, wall, towers, lamp, tall=1, seed=0):
    """A cluster around one large dome or tower."""
    r = m.rng; r.seed(seed)
    m.lathe([(size * 1.14, -.03), (size * 1.02, .010), (size * .90, .014), (size * .30, .016)], [wall.but(windows=.1), wall.but(windows=.8), STEEL.but(windows=.7)], 20)
    for i in range(6): beacon(m, (size * .98 * math.cos(i * TAU / 6 + seed), size * .98 * math.sin(i * TAU / 6 + seed), .02), size * .055, lamp)
    if dome: m.lathe([(size * .44, 0), (size * .44, size * .10), (size * .40, size * .11)], [wall, GOLD], 20); m.ball(size * .40, dome, 20, True)
    for i in range(towers):
        a = i * 2.4 + seed; d = size * (.55 + .32 * ((i * .37) % 1)); h = size * tall * r.uniform(.25, .95) * (1.5 if not dome and i == 0 else 1); w = size * r.uniform(.07, .13)
        if not dome and i == 0: d = 0; w *= 1.5
        with m.at(spin(a, d)):
            if dome and i % 3 == 0: m.ball(size * r.uniform(.14, .20), dome, 12, True)
            else: m.lathe([(w * 1.25, 0), (w, h * .72), (w * .5, h * .86), (w * .12, h)], [wall if i % 2 else HALL, wall, wall], 8, smooth=False)


def moon(name):
    m = Model(20); m.rng.seed(name)
    white, grass, ice = Style('e6e6e2', .5), Style('7fb3a0', .85), Style('cfe4f2', .5)
    if name == 'ganymede':
        for i, (la, lo, s) in enumerate([(12, 8, .17), (-22, 62, .13), (34, 78, .14), (-8, 128, .16), (26, 170, .12), (-30, -150, .15), (10, -100, .17), (-28, -45, .14), (38, -52, .12), (-55, 20, .10)]):
            with m.at(ground(la, lo)): town(m, s, grass, white, 9, WARM, 1.0, i)
    elif name == 'io':
        rockwall = Style('5a4c46', .45)
        for i, (la, lo, s) in enumerate([(16, 12, .17), (-26, 58, .13), (30, 100, .14), (-14, 150, .16), (12, -150, .14), (-32, -100, .14), (22, -62, .16), (-18, -20, .12)]):
            with m.at(ground(la, lo)):
                # A keep of black stone: walls in a square, a hall that leans inwards, and a fire inside.
                for k in range(4):
                    with m.at(spin(k * TAU / 4, s * .78)): m.box((s * .22, s * 1.5, s * .34), rockwall, taper=(.6, .96))
                    with m.at(spin(k * TAU / 4 + TAU / 8, s * 1.08)): m.lathe([(s * .20, -.01), (s * .15, s * .42), (s * .19, s * .46), (s * .16, s * .56), (.0001, s * .56)], [rockwall, rockwall, LAVA, rockwall], 6, smooth=False)
                m.lathe([(s * .52, 0), (s * .34, s * .62), (s * .40, s * .66), (s * .26, s * .95), (s * .05, s * 1.15)], [rockwall.but(windows=.6), LAVA, rockwall, rockwall], 6, smooth=False)
        for la, lo in ((48, 40), (-46, 100), (4, 75), (50, -110), (-50, -50), (2, -115), (-5, 180)):
            # A low cone with a small mouth, and lava that runs down on one side.
            with m.at(ground(la, lo) @ turn(la * .7) @ scale(1.25, .9, 1)):
                m.lathe([(.16, -.020), (.095, .018), (.040, .050), (.024, .046), (.0001, .036)], [Style('c2a860', rock=True, smooth=True), Style('8f7040', rock=True, smooth=True), Style('4a3426', rock=True), Style('ff6a20', lamp=1.5)], 11)
                for k in range(3):
                    a, b = k * .8 - .5, k * .8 - .5 + .35 * (-1) ** k; m.beam((.035 * math.cos(a), .035 * math.sin(a), .050), (.085 * math.cos(a), .085 * math.sin(a), .024), .011, Style('ff6a20', lamp=1.4)); m.beam((.085 * math.cos(a), .085 * math.sin(a), .024), (.15 * math.cos(b), .15 * math.sin(b), -.008), .008, Style('d8501c', lamp=1.0))
    elif name == 'europa':
        for i, (la, lo, s) in enumerate([(10, 5, .15), (-24, 48, .12), (28, 70, .13), (-10, 115, .15), (30, 160, .11), (-26, -155, .13), (14, -105, .15), (-30, -60, .12), (36, -40, .11)]):
            with m.at(ground(la, lo)):
                town(m, s, None, white, 7, COLD, 1.5, i)
                for k in range(5):
                    with m.at(spin(k * TAU / 5 + i, s * 1.45)): m.lathe([(s * .32, -.01), (s * .30, .014), (s * .22, .014), (.0001, .016)], [white, COLD, white], 12); m.ball(s * .17, ice, 10, True)
                    m.beam((s * math.cos(k * TAU / 5 + i), s * math.sin(k * TAU / 5 + i), .004), (s * 1.3 * math.cos(k * TAU / 5 + i), s * 1.3 * math.sin(k * TAU / 5 + i), .0), s * .07, STEEL)
    elif name == 'callisto':
        wall = Style('8b8478', .3)
        for i, (la, lo, s) in enumerate([(14, 10, .19), (-26, 60, .15), (28, 95, .15), (-12, 145, .18), (20, -155, .14), (-28, -105, .16), (16, -60, .17), (-48, -10, .12)]):
            with m.at(ground(la, lo)):
                m.lathe([(s * 1.22, -.03), (s * 1.05, s * .22), (s * .93, s * .22), (s * .88, -.01)], [Style('6d655b', rock=True, smooth=True), WARM if i % 2 else wall, wall], 24)
                for k in range(8):
                    with m.at(spin(k * TAU / 8, s * 1.0)): m.lathe([(s * .13, 0), (s * .11, s * .36), (s * .15, s * .40), (s * .06, s * .48)], [wall, wall, STEEL], 8, smooth=False)
                    with m.at(spin(k * TAU / 8 + .3, s * .58)): m.box((s * .36, s * .13, s * .18), wall.but(windows=.7), STEEL, (.95, .6))
                m.lathe([(s * .24, 0), (s * .20, s * .42), (s * .27, s * .46), (s * .20, s * .56), (s * .04, s * .60), (s * .015, s * .95)], [HALL, WARM, STEEL, STEEL, STEEL], 12)
    elif name == 'ceres':
        # The war reserve: rows of round tanks half sunk into the ground, pipes between them, and the guns that watch them.
        wall = Style('8d9098', .3)
        for i, (la, lo, s, rows) in enumerate([(12, 14, .20, 3), (-20, 44, .13, 2), (30, 74, .15, 2), (-8, 112, .18, 3), (24, 158, .14, 2), (-26, -152, .16, 3), (10, -104, .18, 3), (-32, -52, .13, 2), (38, -34, .12, 2)]):
            with m.at(ground(la, lo) @ turn(i * .7)):
                m.box((s * 2.3, s * 1.7, .012), Style('5b5e66', .1), STEEL, (.97, .96))
                for a in range(4):
                    for b in range(rows):
                        with m.at(move((a - 1.5) * s * .54, (b - (rows - 1) / 2) * s * .52, .008)):
                            m.lathe([(s * .23, -.01), (s * .23, s * .13)], [PALE if (a + b) % 3 else GOLD], 16); m.ball(s * .225, PALE if (a + b) % 3 else BONE, 16, True); beacon(m, (0, 0, s * .27), s * .035, WARM)
                    m.beam(((a - 1.5) * s * .54, -s * .8, .016), ((a - 1.5) * s * .54, s * .8, .016), s * .07, STEEL)
                for k in (-1, 1): m.beam((-s * 1.05, k * s * .80, .02), (s * 1.05, k * s * .80, .02), s * .09, STEEL)
                with m.at(move(s * 1.32, 0, 0)): m.lathe([(s * .26, -.01), (s * .20, s * .50), (s * .27, s * .56), (s * .18, s * .72), (s * .02, s * .78), (s * .012, s * 1.25)], [wall.but(windows=.8), WARM, STEEL, STEEL, STEEL], 10); beacon(m, (0, 0, s * 1.27), s * .05)
                for k in range(4):
                    with m.at(spin(k * TAU / 4 + TAU / 8, s * 1.42)): m.lathe([(s * .12, -.01), (s * .09, s * .16), (s * .11, s * .18), (.0001, s * .20)], [wall, wall, STEEL], 8, smooth=False); m.beam((0, 0, s * .16), (s * .05, 0, s * .52), s * .035, GUN)
                with m.at(move(-s * 1.55, 0, 0)): m.box((s * .7, s * 1.1, .010), Style('6d717a', .2)); [m.beam((-s * .25, k * s * .28, .008), (s * .25, k * s * .28, .008), s * .05, WORK) for k in (-1, 0, 1)]
                with m.at(move(-s * 1.55, s * .1, s * .22)): craft(m, s * .8, BONE, 1)
    elif name == 'titan':
        amber, brass = Style('ffa030', lamp=1.7), Style('a07a48', .7)
        for i, (la, lo, s) in enumerate([(14, 5, .17), (-18, 40, .13), (34, 52, .12), (4, 85, .15), (-32, 100, .12), (26, 130, .14), (-10, 165, .16), (30, -150, .12), (-24, -125, .14), (12, -90, .16), (-34, -55, .13), (32, -40, .13), (-50, 10, .10)]):
            with m.at(ground(la, lo)): town(m, s, None, brass, 11, amber, 1.7, i); beacon(m, (0, 0, s * .1), s * .16, amber)
    elif name == 'iapetus':
        works = [Style('8f8578', .45), STEEL, RUST, LIT]
        for i in range(40):
            lo = i * 9
            if i % 8 == 7: continue
            with m.at(ground(1.5 * math.sin(i * 1.7), lo)):
                m.box((.075, .15, .085), works[i % 4], taper=(.55, .9))
                with m.at(move(0, 0, .042)): m.greeble((.07, .13, .05), works, 4, lamp=WARM)
                if i % 4 == 0: m.lathe([(.035, 0), (.022, .14), (.028, .15), (.020, .17)], [RUST, GOLD, LAVA], 8); beacon(m, (0, 0, .175), .010)
        m.ring(1.0, .10, .030, Style('57504a', rock=True), 96)
        for i, (la, lo, s) in enumerate([(30, 20, .13), (-28, 75, .12), (32, 130, .12), (-30, -150, .13), (28, -95, .13), (-26, -35, .12)]):
            with m.at(ground(la, lo)): town(m, s, GLASS, white, 6, WARM, .9, i)
    else:
        for i, (la, lo, s) in enumerate([(8, 6, .15), (-22, 55, .13), (30, 80, .12), (-6, 125, .15), (28, 175, .12), (-24, -130, .14), (12, -80, .15), (-28, -30, .12), (44, -20, .10)]):
            with m.at(ground(la, lo)):
                town(m, s, ice, white, 6, COLD, .9, i)
                # A harbor cut into the ice: a long basin of light with cranes.
                with m.at(turn(i * 1.3) @ move(s * 1.7, 0, 0)): m.box((s * 1.3, s * .56, .022), STEEL); m.box((s * 1.15, s * .30, .030), COLD); [m.beam((k * s * .4, -s * .2, .01), (k * s * .4 + .01, s * .1, s * .5), s * .05, GOLD) for k in (-1, 0, 1)]
        for i in range(4):
            with m.at(ground(-72 - i % 2 * 6, i * 90 + 20)): m.lathe([(.10, -.02), (.05, .05), (.035, .055), (.03, .02)], [ice.but(windows=0), COLD, COLD], 14)
    return m, dict(reach=.10, rays=24)


MOONS = ('ganymede', 'io', 'europa', 'callisto', 'ceres', 'titan', 'iapetus', 'enceladus')
MODELS = {f.__name__: f for f in (phobos, flaminius, venus, dockyards, deimos, hold, hilda)} | {n: (lambda n=n: moon(n)) for n in MOONS}
if __name__ == '__main__':
    for name in sys.argv[1:] or MODELS:
        m, bake = MODELS[name](); print(name, m.finish(os.path.join(OUT, name + '.glb'), **bake), 'triangles', flush=True)
