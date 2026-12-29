"""Shapes, baking and export for the ship and station models. Used by make_ships.py and make_stations.py (Blender as a Python module, bpy 5).

A Model is built from simple calls in Blender's axes: x to the right, y forwards, z up. In Godot that becomes x, -z and y.
Every face has a Style. The vertices of the finished file carry everything that hull.gdshader needs, so no model has a texture:
    COLOR  = paint (linear) and baked ambient occlusion
    UV     = place on the face in units of the model, for panels and windows
    UV2.x  = -1 bare rock, -2 a crest whose picture fills UV 0 to 1 (rock=2, ships only), 0 to 1 the share of lit windows on painted metal, above 1 a lamp with this power + 1
    UV2.y  = metal: 1 if it takes the color of the House (ships also know 2 and 3, their two hull paints), plus 0 to .95 for the light of nearby lamps. Lamps: 0 steady, above 0 the moment of its blink, -1 the color of the House
"""
import json, math, random, struct
import bpy
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree


def rgb(text):
    c = [int(text[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)


class Style:
    def __init__(self, paint, windows=0, house=False, lamp=0, blink=0, rock=False, smooth=False):
        self.paint, self.windows, self.house, self.lamp, self.blink, self.rock, self.smooth = rgb(paint), windows, house, lamp, blink, rock, smooth

    def but(self, **k):
        s = Style('000000'); s.__dict__.update(self.__dict__)
        for a, b in k.items(): setattr(s, a, rgb(b) if a == 'paint' else b)
        return s


def move(x=0, y=0, z=0): return Matrix.Translation((x, y, z))
def turn(angle, axis='Z'): return Matrix.Rotation(angle, 4, axis)
def scale(x, y=None, z=None): return Matrix.Diagonal((x, x if y is None else y, x if z is None else z, 1))


class Part:
    """All faces of one node that share a bevel."""
    def __init__(self): self.v, self.f, self.uv, self.style, self.smooth = [], [], [], [], []


class Model:
    def __init__(self, seed=1, far=False):
        """Far makes the simple copy for a model that is only some dozen pixels long: small parts are left out, round ones get fewer sides, and no window is lit."""
        self.far, self.lit = far, False; self.M, self.node, self.bevel, self.mirror, self.parts, self.styles, self.rng, self.extra = Matrix(), 'body', 0, False, {}, [], random.Random(seed), {}

    # ---------------------------------------------------------------- the pen

    def at(self, M):
        """Everything inside the with block is placed by M."""
        model = self
        class Placed:
            def __enter__(self): self.old = model.M; model.M = model.M @ M
            def __exit__(self, *_): model.M = self.old
        return Placed()

    def both(self):
        """Everything inside the with block is built twice, mirrored at x = 0 of the whole model."""
        model = self
        class Twice:
            def __enter__(self): model.mirror = True
            def __exit__(self, *_): model.mirror = False
        return Twice()

    def face(self, points, style, uv=None, smooth=None):
        if style not in self.styles: self.styles.append(style)
        if uv is None:
            p = [Vector(q) for q in points]; n = sum(((p[i] - p[0]).cross(p[i + 1] - p[0]) for i in range(1, len(p) - 1)), Vector())
            n = n.normalized() if n.length > 1e-12 else Vector((0, 0, 1)); u = max((p[(i + 1) % len(p)] - p[i] for i in range(len(p))), key=lambda e: e.length).normalized(); w = n.cross(u); uv = [(q.dot(u), q.dot(w)) for q in p]
        for flip in ((False, True) if self.mirror else (False,)):
            part = self.parts.setdefault((self.node, self.bevel), Part()); start = len(part.v)
            for q in points:
                q = self.M @ Vector(q); part.v.append((-q.x if flip else q.x, q.y, q.z))
            ix = list(range(start, start + len(points))); u2 = list(uv)
            if flip != (self.M.determinant() < 0): ix.reverse(); u2.reverse()
            part.f.append(ix); part.uv.append(u2); part.style.append(self.styles.index(style)); part.smooth.append(style.smooth if smooth is None else smooth)

    def shell(self, faces):
        """Adds faces (points, style, uv, smooth) of one solid and turns all of them outwards."""
        mid = sum((Vector(p) for f in faces for p in f[0]), Vector()) / sum(len(f[0]) for f in faces); volume = 0
        for f in faces:
            p = [Vector(q) - mid for q in f[0]]
            for i in range(1, len(p) - 1): volume += p[0].dot(p[i].cross(p[i + 1]))
        for points, style, uv, smooth in faces: self.face(points if volume >= 0 else points[::-1], style, uv if volume >= 0 or uv is None else uv[::-1], smooth)

    # ---------------------------------------------------------------- shapes

    def box(self, size, style, top=None, taper=(1, 1)):
        """A box around the origin. Taper shrinks its upper side."""
        if self.far and max(size) < .045: return
        x, y, z = (s / 2 for s in size); a, b = taper
        c = [(-x, -y, -z), (x, -y, -z), (x, y, -z), (-x, y, -z), (-x * a, -y * b, z), (x * a, -y * b, z), (x * a, y * b, z), (-x * a, y * b, z)]
        for i, f in enumerate([(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]): self.face([c[k] for k in f], top if top and i == 1 else style)

    def loft(self, rings, style, caps=(True, True), smooth=False):
        """Skins a row of outlines with the same number of points each. Style may be a list with one style for each side of the outline."""
        n = len(rings[0]); styles = style if isinstance(style, (list, tuple)) else [style] * n; along = 0; faces = []
        for a, b in zip(rings, rings[1:]):
            mid = lambda r: sum((Vector(p) for p in r), Vector()) / n
            step = (mid(b) - mid(a)).length; round_ = 0
            for i in range(n):
                j = (i + 1) % n; wide = max((Vector(a[j]) - Vector(a[i])).length, (Vector(b[j]) - Vector(b[i])).length); quad = [a[i], a[j], b[j], b[i]]; uv = [(along, round_), (along, round_ + wide), (along + step, round_ + wide), (along + step, round_)]
                keep = [k for k in range(4) if (Vector(quad[k]) - Vector(quad[k - 1])).length > 1e-6]
                if len(keep) > 2: faces.append(([quad[k] for k in keep], styles[i], [uv[k] for k in keep], smooth or styles[i].smooth))
                round_ += wide
            along += step
        if caps[0]: faces.append((list(reversed(rings[0])), styles[0], None, False))
        if caps[1]: faces.append((list(rings[-1]), styles[0], None, False))
        self.shell(faces)

    def tube(self, a, b, ra, rb, style, n=12, caps=(True, True)):
        if self.far:
            if max(ra, rb) < .012: return
            n = min(n, 6)
        a, b = Vector(a), Vector(b); axis = (b - a).normalized(); x = axis.orthogonal().normalized(); y = axis.cross(x)
        self.loft([[p + (x * math.cos(t) + y * math.sin(t)) * r for t in (i * math.tau / n for i in range(n))] for p, r in ((a, ra), (b, rb))], style, caps, True)

    def lathe(self, profile, style, n=48, start=0, end=math.tau, smooth=True, closed=False):
        """Turns an outline of (radius, height) around z. Style may be a list with one style for each piece of the outline. Closed joins the last point to the first."""
        if self.far:
            if max(r for r, _ in profile) < .012: return
            n = min(n, 8)
        pts = list(profile) + ([profile[0]] if closed else []); styles = style if isinstance(style, (list, tuple)) else [style] * (len(pts) - 1); whole = abs(end - start - math.tau) < 1e-6; faces = []
        for k, ((r0, z0), (r1, z1)) in enumerate(zip(pts, pts[1:])):
            size = math.hypot(r1 - r0, z1 - z0); r = max(r0, r1)
            for i in range(n):
                a, b = start + (end - start) * i / n, start + (end - start) * (i + 1) / n
                quad = [(r0 * math.cos(a), r0 * math.sin(a), z0), (r0 * math.cos(b), r0 * math.sin(b), z0), (r1 * math.cos(b), r1 * math.sin(b), z1), (r1 * math.cos(a), r1 * math.sin(a), z1)]; uv = [(a * r, 0), (b * r, 0), (b * r, size), (a * r, size)]
                keep = [0, 1, 2, 3] if r0 > 1e-6 and r1 > 1e-6 else [0, 2, 3] if r0 <= 1e-6 else [0, 1, 2]
                faces.append(([quad[q] for q in keep], styles[k], [uv[q] for q in keep], smooth))
        if not whole and closed:
            for t, back in ((start, False), (end, True)):
                f = [(r * math.cos(t), r * math.sin(t), z) for r, z in pts[:-1]]; faces.append((list(reversed(f)) if back else f, styles[0], None, False))
        self.shell(faces)

    def ring(self, r, wide, high, style, n=96, z=0, top=None, inner=None, start=0, end=math.tau):
        """A hoop with a square section. Wide goes outwards and high along z."""
        a, b, h = r - wide / 2, r + wide / 2, high / 2
        self.lathe([(b, z - h), (b, z + h), (a, z + h), (a, z - h)], [style, top or style, inner or style, top or style], n, start, end, closed=True)

    def blade(self, outline, thick, style, edge, back=None, rim=None):
        """A plate in the xy plane with sharp edges. Its flat middle begins this far in from the edge."""
        pts = [Vector((x, y, 0)) for x, y in outline]; n = len(pts); inner = []
        if sum(a.x * b.y - b.x * a.y for a, b in zip(pts, pts[1:] + pts[:1])) < 0: pts.reverse()
        for i, p in enumerate(pts):
            # Pulled towards the middle by the same distance from both edges, so the slope is even all around.
            e0 = (p - pts[i - 1]).normalized(); e1 = (pts[(i + 1) % n] - p).normalized(); n0 = Vector((-e0.y, e0.x, 0)); n1 = Vector((-e1.y, e1.x, 0)); m = (n0 + n1); m = m / max(m.dot(n0), .25)
            q = p + m * edge; inner.append(q)
        for s in (1, -1):
            up = Vector((0, 0, s * thick / 2)); face = [q + up for q in inner]
            self.face(face if s > 0 else list(reversed(face)), style if s > 0 else back or style, smooth=False)
            for i in range(n):
                j = (i + 1) % n; f = [pts[i], pts[j], inner[j] + up, inner[i] + up]; self.face(f if s > 0 else list(reversed(f)), rim or style, smooth=False)

    def slab(self, outline, thick, style, side=None):
        """A plate in the xy plane with straight sides."""
        top = [(x, y, thick / 2) for x, y in outline]; low = [(x, y, -thick / 2) for x, y in outline]; n = len(top); self.face(top, style, smooth=False); self.face(list(reversed(low)), style, smooth=False)
        for i in range(n): j = (i + 1) % n; self.face([low[i], low[j], top[j], top[i]], side or style, smooth=False)

    def ball(self, r, style, n=16, half=False):
        k = n // 4 if half else n // 2; lo = 0 if half else -math.pi / 2
        self.lathe([(max(r * math.cos(lo + (math.pi / 2 - lo) * i / k), 0), r * math.sin(lo + (math.pi / 2 - lo) * i / k)) for i in range(k + 1)], style.but(smooth=True), n)

    def truss(self, a, b, wide, bays, style, thin=.09):
        a, b = Vector(a), Vector(b); axis = (b - a).normalized(); up = Vector((0, 0, 1)) if abs(axis.z) < .9 else Vector((0, 1, 0)); x = axis.cross(up).normalized() * wide / 2; y = x.cross(axis).normalized() * wide / 2; corner = [x + y, x - y, -x - y, -x + y]
        for o in corner: self.beam(a + o, b + o, wide * thin * 1.6, style)
        for i in range(bays):
            for s in range(4): self.beam(a.lerp(b, i / bays) + corner[s], a.lerp(b, (i + 1) / bays) + corner[(s + 1) % 4], wide * thin, style)

    def beam(self, a, b, wide, style, high=None):
        """A square bar without ends."""
        if self.far and wide < .005: return
        a, b = Vector(a), Vector(b); axis = (b - a).normalized(); up = Vector((0, 0, 1)) if abs(axis.z) < .95 else Vector((0, 1, 0)); x = axis.cross(up).normalized() * wide / 2; y = x.normalized().cross(axis) * (high or wide) / 2
        self.loft([[p + x + y, p - x + y, p - x - y, p + x - y] for p in (a, b)], style, (False, False))

    def greeble(self, size, styles, count, tall=(.2, 1), lamp=None):
        """Small machines scattered over a rectangle in the xy plane. Size is its width, length and the height of the tallest machine."""
        if self.far: return
        w, l, h = size
        for _ in range(count):
            a, b = self.rng.uniform(.06, .3) * min(w, l * .5), self.rng.uniform(.10, .5) * min(w * 1.6, l * .5); z = h * self.rng.uniform(*tall); x, y = self.rng.uniform(-1, 1) * (w - a) / 2, self.rng.uniform(-1, 1) * (l - b) / 2
            with self.at(move(x, y, z / 2)): self.box((a, b, z), self.rng.choice(styles), taper=(self.rng.choice((1, 1, .7)), 1))
            if lamp and self.rng.random() < .25:
                with self.at(move(x, y, z + h * .02)): self.box((a * .3, a * .3, h * .1), lamp)

    # ---------------------------------------------------------------- baking and export

    def finish(self, path, reach=.2, rays=40, light=1.0, more=None):
        """Bevels, bakes and writes the model. Reach is how far ambient occlusion looks. Extra meshes in self.extra take part as they are.
        Without a path it gives back the finished nodes, which more can then add to another model."""
        nodes = {}
        for (node, width), part in self.parts.items():
            m = bpy.data.meshes.new('part'); m.from_pydata(part.v, [], part.f); layer = m.uv_layers.new(name='uv'); layer.data.foreach_set('uv', [c for f in part.uv for p in f for c in p])
            m.attributes.new('style', 'INT', 'FACE').data.foreach_set('value', part.style); m.polygons.foreach_set('use_smooth', part.smooth)
            bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-6); bm.to_mesh(m); bm.free()
            m.set_sharp_from_angle(angle=math.radians(38)); ob = bpy.data.objects.new('part', m); bpy.context.scene.collection.objects.link(ob)
            if width and not self.far:
                mod = ob.modifiers.new('b', 'BEVEL'); mod.width = width; mod.segments = 1; mod.limit_method = 'ANGLE'; mod.angle_limit = math.radians(32); mod.harden_normals = True; mod.use_clamp_overlap = True
            done = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); nodes.setdefault(node, []).append(self._read(done)); bpy.data.objects.remove(ob)
        for node, arrays in self.extra.items(): nodes.setdefault(node, []).append(arrays)
        out = {node: [np.concatenate([a[k] for a in arrays]) for k in range(5)] for node, arrays in nodes.items()}
        self._bake(out, reach, rays, light); packed = {node: self._pack(a) for node, a in out.items()}; write(path, packed | (more or {})) if path else None
        return packed if path is None else sum(len(a[0]) for a in out.values())

    def _read(self, m):
        """Triangles as positions, normals, uvs (n, 3, ...) and a style for each."""
        m.calc_loop_triangles(); t = len(m.loop_triangles); loops = np.zeros(t * 3, np.int32); verts = np.zeros(t * 3, np.int32); faces = np.zeros(t, np.int32); m.loop_triangles.foreach_get('loops', loops); m.loop_triangles.foreach_get('vertices', verts); m.loop_triangles.foreach_get('polygon_index', faces)
        co = np.zeros(len(m.vertices) * 3, np.float32); m.vertices.foreach_get('co', co); no = np.zeros(len(m.loops) * 3, np.float32); m.corner_normals.foreach_get('vector', no); uv = np.zeros(len(m.loops) * 2, np.float32); m.uv_layers[0].data.foreach_get('uv', uv); st = np.zeros(len(m.polygons), np.int32); m.attributes['style'].data.foreach_get('value', st)
        table = np.array([[*s.paint, 0 if self.far and not self.lit else s.windows, s.house, s.lamp, s.blink, s.rock] for s in self.styles], np.float32)
        return co.reshape(-1, 3)[verts].reshape(-1, 3, 3), no.reshape(-1, 3)[loops].reshape(-1, 3, 3), uv.reshape(-1, 2)[loops].reshape(-1, 3, 2), np.repeat(table[st[faces]][:, None], 3, 1), np.ones((t, 3, 2), np.float32)

    def _bake(self, nodes, reach, rays, light):
        """How much of the sky every corner sees, and how much light it gets from the lamps around it."""
        every = np.concatenate([a[0] for a in nodes.values()]); kind = np.concatenate([a[3][:, 0] for a in nodes.values()]); tree = BVHTree.FromPolygons([tuple(p) for p in every.reshape(-1, 3).tolist()], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(every))], all_triangles=True)
        power = kind[:, 5].tolist(); golden = math.pi * (3 - math.sqrt(5)); dirs = []
        for i in range(rays): z = math.sqrt(1 - (i + .5) / rays); r = math.sqrt(1 - z * z); dirs.append((r * math.cos(i * golden), r * math.sin(i * golden), z))
        kept = {}
        for pos, nor, _, what, ao in nodes.values():
            mid = pos.mean(1, keepdims=True); start = pos + (mid - pos) * .06
            for i in range(len(pos)):
                for c in range(3):
                    if what[i, c, 5] > 0: continue
                    key = (*np.round(pos[i, c], 4).tolist(), *np.round(nor[i, c], 1).tolist()); got = kept.get(key)
                    if got is None:
                        n = Vector(nor[i, c]); n = n.normalized() if n.length > 1e-6 else Vector((0, 0, 1)); x = n.orthogonal().normalized(); y = n.cross(x); p = Vector(start[i, c]) + n * reach * .004; dark = lit = 0
                        for a, b, z in dirs:
                            _, _, hit, far = tree.ray_cast(p, x * a + y * b + n * z, reach)
                            if hit is not None:
                                if power[hit] > 0: lit += power[hit] * (1 - far / reach)
                                else: dark += 1 - (far / reach) ** 1.5
                        got = kept[key] = (1 - dark / rays, min(.95, lit / rays * 1.6 * light))
                    ao[i, c] = got

    def _pack(self, a):
        pos, nor, uv, what, ao = (x.reshape(-1, x.shape[-1]) for x in a); lamp = what[:, 5] > 0; rock = what[:, 7] > 0
        color = np.concatenate([what[:, :3], np.where(lamp[:, None], 1, ao[:, :1])], 1)
        x = np.where(lamp, 1 + what[:, 5], np.where(rock, -what[:, 7], np.minimum(what[:, 3], .99))); y = np.where(lamp, np.where(what[:, 4] > 0, -1, what[:, 6]), what[:, 4] + ao[:, 1])
        turned = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1); return turned(pos), turned(nor), uv, np.stack([x, y], 1), color


def write(path, nodes):
    """A plain glb file with one mesh for each node."""
    blob, views, accessors, meshes = b'', [], [], []
    def put(data, kind, component, target, bounds=False):
        nonlocal blob; raw = data.tobytes(); views.append({'buffer': 0, 'byteOffset': len(blob), 'byteLength': len(raw), 'target': target}); blob += raw + b'\0' * (-len(raw) % 4)
        a = {'bufferView': len(views) - 1, 'componentType': component, 'count': len(data), 'type': kind}
        if bounds: a['min'], a['max'] = data.min(0).tolist(), data.max(0).tolist()
        accessors.append(a); return len(accessors) - 1
    for name, (pos, nor, uv, uv2, color) in nodes.items():
        # Equal corners become one vertex.
        whole = np.concatenate([np.round(pos, 5), np.round(nor, 2), np.round(uv, 4), np.round(uv2, 2), np.round(color, 2)], 1).astype(np.float32); _, first, ix = np.unique(whole, axis=0, return_index=True, return_inverse=True); f = lambda v: v[first].astype('<f4')
        length = np.linalg.norm(nor, axis=1, keepdims=True); nor = nor / np.maximum(length, 1e-9)
        meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': put(f(pos), 'VEC3', 5126, 34962, True), 'NORMAL': put(f(nor), 'VEC3', 5126, 34962), 'TEXCOORD_0': put(f(uv), 'VEC2', 5126, 34962), 'TEXCOORD_1': put(f(uv2), 'VEC2', 5126, 34962), 'COLOR_0': put(f(color), 'VEC4', 5126, 34962)}, 'indices': put(ix.reshape(-1).astype('<u4'), 'SCALAR', 5125, 34963), 'material': 0}]})
    head = json.dumps({'asset': {'version': '2.0', 'generator': 'tools/modelkit.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(meshes)))}], 'nodes': [{'name': m['name'], 'mesh': i} for i, m in enumerate(meshes)], 'meshes': meshes, 'materials': [{'name': 'hull', 'pbrMetallicRoughness': {'metallicFactor': .4, 'roughnessFactor': .5}}], 'buffers': [{'byteLength': len(blob)}], 'bufferViews': views, 'accessors': accessors}, separators=(',', ':')).encode()
    head += b' ' * (-len(head) % 4)
    with open(path, 'wb') as f: f.write(struct.pack('<4sII', b'glTF', 2, 12 + 8 + len(head) + 8 + len(blob)) + struct.pack('<I4s', len(head), b'JSON') + head + struct.pack('<I4s', len(blob), b'BIN\0') + blob)
