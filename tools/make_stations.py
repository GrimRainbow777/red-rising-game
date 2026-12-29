"""Models the four orbital places, the landmarks and the settlements on the moons: python3 tools/make_stations.py [name ..].
One unit is the radius of the moon in the middle, or of the station when there is none. Parts that turn on their own are separate nodes; MapStation.cs moves them."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import bpy
import bmesh
from mathutils import Matrix, Vector, noise
from modelkit import Model, Style, move, rgb, scale, turn
from make_ships import section, engine

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'assets', 'stations')
TAU = math.tau
STEEL, LIT, DARK, GUN, PALE = Style('8c97a8', .10), Style('8791a2', .42), Style('3d4656', .06), Style('20262f'), Style('d4d8de', .16)
IVORY, HALL, GOLD, RUST, BONE = Style('ece3cf', .10), Style('dcd3c0', .62), Style('dcb56a'), Style('96583f'), Style('c9b99f', .12)
WARM, COLD, WORK, RED, LAVA, WELD = Style('ffc78c', lamp=1.5), Style('b4dcff', lamp=1.5), Style('ffe2b4', lamp=1.5), Style('ff4a38', lamp=3, blink=.2), Style('ff5a1c', lamp=2.2), Style('bfe4ff', lamp=2.9, blink=.6)
GLASS = Style('9fb8c8', .75)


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
    """A moon with its heart taken out: one vast harbor mouth, a lit trench around its waist, towers for the helium, and six long quays that close around it like petals."""
    m = Model(2); face = turn(math.pi / 2, 'Y')
    mouth = turn(-.45) @ turn(-.10, 'Y') @ face; back = turn(2.5) @ turn(.35, 'Y') @ face; side = turn(1.35) @ turn(-.30, 'Y') @ face
    holes = [(mouth @ move(0, 0, .28), .47, .40, 1.2, 'hole'), (back @ move(0, 0, .55), .22, .19, .9, 'hole'), (side @ move(0, 0, .60), .17, .15, .9, 'hole'), (move(0, 0, 0), .80, 1.4, .085, 'trench')]
    rock(m, (1.04, .97, .90), 4, [(.26, .40, 6), (.12, .22, 26), (.05, .10, 110)], holes, 'cdbfae', '7d7064', Style('4a5262', .5))
    # The harbor inside the moon: terraces, piers and ships.
    for M, r, z0, n in ((mouth, .40, .30, 3), (back, .19, .57, 1), (side, .15, .62, 1)):
        with m.at(M):
            for i in range(n + 1):
                z = z0 + i * .13; m.lathe([(r * 1.02, z), (r * .80, z), (r * .80, z + .035), (r * 1.02, z + .035)], [DARK, LIT, STEEL, DARK], 40); m.lathe([(r * .815, z + .036), (r * .83, z + .046), (r * .845, z + .036)], WARM if i % 2 == 0 else COLD, 40)
            m.lathe([(r * 1.11, z0 + .40 + .10 * (n > 1)), (r * 1.26, z0 + .43 + .13 * (n > 1)), (r * 1.26, z0 + .49 + .13 * (n > 1)), (r * 1.08, z0 + .52 + .13 * (n > 1)), (r * 1.02, z0 + .40 + .1 * (n > 1))], [STEEL, PALE, STEEL, GOLD], 40)
            for i in range(max(6, n * 4)):
                a = i * TAU / max(6, n * 4)
                with m.at(turn(a) @ move(r * 1.25, 0, z0 + .53 + .13 * (n > 1))): m.box((.05, .04, .05), PALE, GOLD, (.6, .6)); beacon(m, (0, 0, .04), .013)
            if n > 1:
                for i in range(3):
                    a = i * TAU / 3 + .4; m.beam((r * .85 * math.cos(a), r * .85 * math.sin(a), .47), (0, 0, .47), .035, STEEL)
                with m.at(move(.02, 0, .50) @ turn(math.pi / 2, 'X')): craft(m, .40, IVORY)
                with m.at(move(-.17, .12, .44) @ turn(math.pi / 2, 'X')): craft(m, .26, BONE, 1)
                with m.at(move(.16, -.17, .50) @ turn(math.pi / 2, 'X')): craft(m, .24, PALE)
                m.lathe([(r * .7, .295), (r * .5, .295)], WORK, 32)
    # The trench: a lamp line and little bridges.
    m.ring(.812, .015, .022, WARM, 120)
    for i in range(18):
        with m.at(spin(i * TAU / 18 + .1, .93)): m.box((.16, .05, .03), STEEL)
    # Towers where the helium leaves.
    for s in (1, -1):
        with m.at(scale(1, 1, s) if s > 0 else turn(math.pi, 'X')):
            m.lathe([(.30, .74), (.27, .90), (.20, .93), (.18, 1.06), (.13, 1.09), (.11, 1.22), (.16, 1.25), (.16, 1.32), (.09, 1.35), (.04, 1.40), (.022, 1.62), (.004, 1.80)], [STEEL, GOLD, LIT, STEEL, LIT, GOLD, HALL, IVORY, STEEL, STEEL, STEEL], 16); beacon(m, (0, 0, 1.80), .020)
            for i in range(6):
                with m.at(spin(i * TAU / 6, .20, .98) @ turn(math.pi / 2, 'X')): m.blade([(-.06, -.12), (.13, -.18), (.05, .02), (-.05, .16)], .03, PALE, .012, None, GOLD)
    for i, (la, lo, h) in enumerate([(.62, .7, .26), (.75, 2.2, .20), (.55, 3.9, .28), (-.60, .3, .24), (-.72, 1.8, .22), (-.5, 4.4, .28), (.35, 5.3, .2), (-.3, 2.9, .2), (.3, 2.0, .18)]):
        with m.at(turn(lo) @ turn(math.pi / 2 - la, 'Y') @ move(0, 0, .86)):
            m.lathe([(.12, 0), (.10, .08), (.075, .10), (.055, .12 + h * .5), (.075, .13 + h * .5), (.05, .15 + h * .6), (.014, .12 + h)], [RUST, STEEL, LIT, GOLD, STEEL, STEEL], 10); beacon(m, (0, 0, .13 + h), .016)
            for k in range(4):
                with m.at(spin(k * TAU / 4 + .5, .14, .05)): m.ball(.045, PALE if k % 2 else BONE, 10, True)
    # Six quays grow out of the southern pole and open around the moon like the petals of a flower. The harbors lie along their inner sides.
    bronze, inner = Style('a9825a', .12), Style('6f6a66', .55)
    way = [(.16, -1.30), (.62, -1.27), (1.08, -1.05), (1.38, -.66), (1.52, -.20), (1.52, .26), (1.43, .68), (1.27, 1.04), (1.14, 1.30)]; wide = [.05, .10, .15, .19, .20, .19, .155, .10, .018]
    def along(t):
        i = min(int(t * 8), 7); k = t * 8 - i; (r0, z0), (r1, z1) = way[i], way[i + 1]; return r0 + (r1 - r0) * k, z0 + (z1 - z0) * k, math.atan2(r1 - r0, z1 - z0), wide[i] + (wide[i + 1] - wide[i]) * k
    for p in range(6):
        with m.at(turn(p * TAU / 6 + .2)):
            rings = []
            for i in range(25):
                r, z, lean, w = along(min(i / 24, .9999)); ox, oz = math.cos(lean), -math.sin(lean); d = .050 * min(1, w * 9)
                rings.append([(r + ox * u, v, z + oz * u) for u, v in ((-d * .5, -w), (d * .1, -w * 1.04), (d, -w * .45), (d, w * .45), (d * .1, w * 1.04), (-d * .5, w), (-d * .75, w * .4), (-d * .75, -w * .4))])
            m.loft(rings, [STEEL, bronze, PALE, bronze, STEEL, inner, inner, inner])
            m.beam((.10, 0, -1.28), (.60, 0, -1.22), .05, STEEL)
            for i in range(1, 13):
                t = .18 + i * .058; r, z, lean, w = along(t)
                with m.at(move(r, 0, z) @ turn(lean, 'Y')):
                    # From here x points away from the moon and z along the petal.
                    m.box((.012, w * 1.7, .012), WORK if i % 3 else GOLD); beacon(m, (.02, w * 1.06, 0), .012, RED if i % 4 == 0 else WARM.but(lamp=2.2), 0 if i % 4 else i / 13); beacon(m, (.02, -w * 1.06, 0), .012, WARM.but(lamp=2.2), 0)
                    if i % 2:
                        for side in (1, -1):
                            m.beam((-.04, side * w * .55, 0), (-.17, side * w * .60, 0), .022, STEEL)
                            with m.at(move(-.135, side * (w * .60 + .035), .0)): craft(m, .20 if i % 4 == 1 else .15, [IVORY, BONE, PALE][(i + p) % 3], (i + p) % 5 == 0) if (i * 7 + p * 3 + side) % 4 else None
                    elif i % 4 == 0:
                        with m.at(move(.05, 0, 0) @ turn(math.pi / 2, 'Y')): m.lathe([(.055, 0), (.045, .05), (.062, .06), (.05, .09), (.010, .11), (.003, .22)], [HALL, GOLD, IVORY, bronze, STEEL], 10); beacon(m, (0, 0, .22), .011)
            r, z, _, _ = along(.9999); beacon(m, (r, 0, z), .022, RED, p / 6 + .05)
    # The stem below: engines of the elevator, and the line that hangs down towards Mars.
    m.lathe([(.05, -1.10), (.20, -1.18), (.24, -1.28), (.17, -1.36), (.12, -1.38), (.10, -1.52), (.05, -1.56), (.012, -1.60), (.006, -1.90)], [STEEL, bronze, HALL, GOLD, LIT, STEEL, STEEL, STEEL], 18)
    for i in range(5): beacon(m, (0, 0, -1.62 - i * .062), .012, COLD.but(lamp=2.4), i * .2 + .02)
    # A thin hoop ties the petals together and carries the trains between them.
    m.node = 'ring'; m.ring(1.60, .018, .05, STEEL, 120, z=.02); m.ring(1.612, .008, .016, WARM, 120, z=.02)
    for i in range(12):
        with m.at(spin(i * TAU / 12, 1.62, .02)): m.box((.03, .11, .045), PALE, GOLD); m.box((.034, .08, .012), WORK)
    return m, dict(reach=.30, rays=26)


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
    """A house of the old faith that floats over the southern ice of Mars: a disc of black stone under tall pale sails, and a beam that never goes out."""
    m = Model(14); stone, sail, frost = Style('2b2f38', .20), Style('dfe6ea', .06), Style('9fd4ff', lamp=2.0)
    m.lathe([(.01, -.95), (.10, -.70), (.22, -.52), (.30, -.34), (.62, -.20), (.95, -.08), (1.0, 0), (.96, .05), (.70, .06)], [stone.but(windows=0)] * 5 + [stone.but(windows=.6), GOLD, STEEL], 28, smooth=False); m.lathe([(.70, .06), (.0001, .07)], Style('b9c4cc'), 28); m.ring(1.0, .03, .03, frost, 56, z=-.02)
    m.lathe([(.30, .06), (.26, .26), (.34, .30), (.30, .38), (.16, .44), (.12, .80), (.03, .92)], [stone, HALL, GOLD, stone, HALL, stone], 9, smooth=False); beacon(m, (0, 0, .95), .05, frost)
    for i in range(9):
        with m.at(spin(i * TAU / 9, .66, .05) @ turn(-.22, 'Y') @ turn(math.pi / 2, 'X')): m.blade([(-.10, 0), (.16, 0), (.24, .50), (.10, 1.05 + .12 * (i % 3)), (-.02, .55)], .030, sail, .02, None, GOLD)
        with m.at(spin((i + .5) * TAU / 9, .80, .05)): m.lathe([(.07, 0), (.05, .16), (.02, .20)], [stone.but(windows=.7), GOLD], 7, smooth=False)
    m.tube((0, 0, -.95), (0, 0, -2.9), .020, .045, frost, 8, (False, False))
    return m, dict(reach=.3, rays=26)


def hilda():
    """A lonely inn between Mars and Jupiter: two wheels at the ends of an hourglass of cables, and a lamp in its waist."""
    m = Model(15); teal = Style('4f8f8c', .3)
    for z, r in ((.72, .62), (-.72, .78)):
        m.lathe([(r - .07, z - .04), (r - .04, z - .08), (r + .04, z - .08), (r + .08, z), (r + .04, z + .08), (r - .04, z + .08)], [HALL, STEEL, teal, teal, IVORY, HALL], 40, smooth=False, closed=True); m.ring(r + .082, .012, .022, WARM, 40, z=z)
        for i in range(12): a = i * TAU / 12; m.beam((r * math.cos(a), r * math.sin(a), z), (.10 * math.cos(a + 1.1), .10 * math.sin(a + 1.1), 0), .012, STEEL)
    m.lathe([(.05, -1.15), (.07, -.60), (.13, -.18), (.20, 0), (.13, .18), (.07, .60), (.05, 1.15), (.004, 1.5)], [STEEL, HALL, IVORY, IVORY, HALL, STEEL, STEEL], 14); m.ring(.20, .03, .05, WORK, 32); beacon(m, (0, 0, 1.5), .05); beacon(m, (0, 0, -1.17), .05)
    with m.at(move(.96, 0, -.72) @ turn(math.pi / 2)): craft(m, .30, BONE)
    return m, dict(reach=.25, rays=20)


def ceres():
    """A gray dwarf world with bright salt in its craters, and the tanks of a great store of helium-3."""
    m = Model(16); rock(m, (1.0, 1.0, .93), 13, [(.22, .34, 5), (.08, .18, 26), (.04, .08, 70)], [], '8f8b86', '55524f', Style('454d59', .5), faces=9000)
    for la, lo, r in ((20, -60, .10), (16, -52, .05), (-30, 60, .07), (5, 150, .08)):
        with m.at(turn(math.radians(lo)) @ turn(math.pi / 2 - math.radians(la), 'Y') @ move(0, 0, .985)): m.lathe([(r, -.03), (r * .8, .012), (.0001, .016)], Style('f2f2ee', rock=True, smooth=True), 14)
    for i in range(7):
        with m.at(turn(i * .20 - 1.9) @ turn(math.pi / 2 - .10, 'Y') @ move(0, 0, .99)): m.lathe([(.07, 0), (.07, .10), (.045, .14), (.0001, .15)], [PALE, STEEL, GOLD], 12); beacon(m, (0, 0, .16), .02)
    return m, dict(reach=.2, rays=20)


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
            with m.at(ground(la, lo)): m.lathe([(.15, -.020), (.085, .035), (.045, .075), (.034, .062), (.0001, .058)], [Style('b08a3c', rock=True, smooth=True), Style('5a3c22', rock=True, smooth=True), LAVA, LAVA], 20)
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


MOONS = ('ganymede', 'io', 'europa', 'callisto', 'titan', 'iapetus', 'enceladus')
MODELS = {f.__name__: f for f in (phobos, flaminius, venus, dockyards, deimos, hold, hilda, ceres)} | {n: (lambda n=n: moon(n)) for n in MOONS}
if __name__ == '__main__':
    for name in sys.argv[1:] or MODELS:
        m, bake = MODELS[name](); print(name, m.finish(os.path.join(OUT, name + '.glb'), **bake), 'triangles', flush=True)
