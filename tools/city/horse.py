"""The white horse of a Triumph, close enough to be looked in the eye.

The body is not put together from tubes. It is a field: bones and muscles are round shapes that melt into each other, and its surface is cut out of
that field, thinned out by Blender, and shaded with the slopes of the field itself, so that a few thousand points show every muscle.
Mane, tail and plume are locks that hang on it, and the harness lies on it because every strap asks the field where the skin is.
Here x is to the side, y up and z ahead, as in Godot. There is no skeleton in the file: every point carries its three bones, and town_horse.gdshader bends them.

    COLOR = color (its root, as for people), A = kind / 16: 0 coat, 1 bare skin, 2 mane and tail, 3 leather, 4 gold, 5 eye, 6 hoof, 7 plume, 8 cloth of the House
    UV = place along a lock, how much of the sky the point sees      UV2 = its bones as a + 32 b + 1024 c, their weights as wa + 256 wb of 255
"""
import json
import math
import os
import random

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from scipy.interpolate import CubicSpline, PchipInterpolator
from scipy.spatial import ConvexHull

from kit import OUT

A = np.array
COAT, SKIN, HAIR, HIDE, GOLD, EYE, HORN, PLUME, CLOTH = range(9)

# ---------------------------------------------------------------- bones: name, parent, joint
SIDE = dict(front=.158, hind=.165)
BONES = [("trunk", -1, (0, 1.22, -.50)), ("neck", 0, (0, 1.36, .52)), ("crest", 1, (0, 1.72, .80)), ("head", 2, (0, 1.96, 1.00)), ("dock", 0, (0, 1.44, -.80)), ("tail", 4, (0, 1.10, -1.02))]
for s, e in (("l", 1), ("r", -1)):
    n = len(BONES)
    BONES += [("arm_" + s, 0, (e * .16, 1.42, .44)), ("fore_" + s, n, (e * .165, .915, .43)), ("cannon_" + s, n + 1, (e * .150, .485, .462)), ("foot_" + s, n + 2, (e * .150, .215, .462))]
for s, e in (("l", 1), ("r", -1)):
    n = len(BONES)
    BONES += [("thigh_" + s, 0, (e * .150, 1.22, -.50)), ("gaskin_" + s, n, (e * .175, .93, -.29)), ("shank_" + s, n + 1, (e * .152, .575, -.69)), ("hoof_" + s, n + 2, (e * .150, .225, -.68))]
BONES += [("bar", -1, (0, 0, 0))]                                       # the bar of the chariot: it stays where it is


# ---------------------------------------------------------------- the field
def cone(a, b, r1, r2, flat=1.0):
    """A bar with round ends between two points. Flat makes it thinner to the side."""
    a, b = A(a, float), A(b, float)
    ba = b - a
    l2 = max(ba @ ba, 1e-9)

    def f(p):
        q = p - a
        t = np.clip(q @ ba / l2, 0, 1)
        o = q - t[:, None] * ba
        if flat != 1:
            o = o * A([flat, 1, 1])
        return (np.sqrt((o * o).sum(1)) - (r1 + (r2 - r1) * t)) / flat ** .5
    r = max(r1, r2)
    return f, np.minimum(a, b) - r, np.maximum(a, b) + r


def turn(ax=0, ay=0, az=0):
    x, y, z = (math.radians(v) for v in (ax, ay, az))
    X = A([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Y = A([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Z = A([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Y @ X @ Z


def ball(c, r, m=None):
    """An egg. m turns it: its columns are its own axes."""
    c, r = A(c, float), A(r if np.ndim(r) else (r, r, r), float)
    m = np.eye(3) if m is None else m

    def f(p):
        q = (p - c) @ m
        k0, k1 = np.sqrt(((q / r) ** 2).sum(1)), np.sqrt(((q / (r * r)) ** 2).sum(1))
        return k0 * (k0 - 1) / np.maximum(k1, 1e-9)
    b = np.sqrt(((m * r) ** 2).sum(1))
    return f, c - b, c + b


def trunk():
    z = A([-.86, -.80, -.70, -.58, -.45, -.30, -.15, 0, .15, .30, .44, .58, .70, .78])
    top = A([1.36, 1.44, 1.525, 1.585, 1.605, 1.585, 1.548, 1.53, 1.54, 1.578, 1.61, 1.55, 1.42, 1.30])
    low = A([1.20, 1.12, 1.05, 1.01, .985, .960, .925, .90, .880, .868, .870, .90, .99, 1.10])
    wide = A([.05, .12, .19, .245, .268, .272, .285, .292, .286, .262, .225, .195, .15, .08])
    T, L, W = (PchipInterpolator(z, v) for v in (top, low, wide))

    def f(p):
        q = np.clip(p[:, 2], z[0], z[-1])
        t, l, w = T(q), L(q), W(q)
        c, h = (t + l) / 2, (t - l) / 2
        v = (p[:, 1] - c) / h
        w = w * (1 - .26 * np.clip(v, 0, 1) ** 1.6 - .05 * np.clip(-v, 0, 1))
        k = np.sqrt((p[:, 0] / w) ** 2 + np.abs(v) ** 2.15)
        d = (k - 1) * np.minimum(w, h) * .95
        o = p[:, 2] - q
        return np.where(np.abs(o) > 0, np.sqrt(np.maximum(d, 0) ** 2 + o * o), d)
    return f, A([-.32, .82, -.86]), A([.32, 1.63, .78])


HO, HD = A([0, 2.005, 1.015]), math.radians(54)                       # the head: where it hangs, and how steep
HA, HB = A([0, -math.sin(HD), math.cos(HD)]), A([0, math.cos(HD), math.sin(HD)])
HM = np.stack([A([1., 0, 0]), HB, HA], 1)                              # columns: side, brow, length


def H(x, b, a):
    """A point of the head: to the side, out of the brow, down the nose."""
    return HO + A([x, 0, 0]) + HB * b + HA * a


def head_field():
    o = []
    add = lambda s, k=.03: o.append((1, s, k))
    cut = lambda s, k=.02: o.append((-1, s, k))
    add(ball(H(0, -.004, .085), (.080, .082, .135), HM), .04)                       # the skull
    add(ball(H(0, .024, .165), (.092, .046, .120), HM), .03)                        # the broad brow
    add(cone(H(0, .010, .20), H(0, .000, .50), .064, .044, 1.06), .04)              # the nose
    add(cone(H(.012, .040, .24), H(.010, .030, .50), .022, .017), .03)              # the bone on it
    for ear in (1,):
        add(ball(H(.050, -.082, .140), (.040, .102, .112), HM @ turn(0, 0, 8)), .035)   # the round cheek
        add(cone(H(.044, -.140, .180), H(.020, -.052, .48), .034, .026), .040)     # the jaw
        add(ball(H(0, -.050, .30), (.062, .070, .210), HM @ turn(-9)), .045)
        add(cone(H(.082, -.014, .215), H(.056, -.016, .37), .012, .006), .024)     # the ridge below the eye
        add(cone(H(.058, .000, .19), H(.036, .006, .38), .038, .032), .040)
        add(ball(H(.071, .028, .178), (.036, .040, .046), HM), .026)               # the ring of bone round the eye
        add(cone(H(.058, .058, .135), H(.082, .053, .185), .015, .012), .022)      # the brow over it
    # An ear like a leaf that is rolled up, open to the front and a little to the side.
    up, face = turn(8, 0, -13) @ A([0, 1., 0]), turn(0, 24) @ A([0, 0, 1.])
    face = face - up * (face @ up)
    face /= np.linalg.norm(face)
    m, root = np.stack([np.cross(up, face), face, up], 1), H(.046, .058, .010)
    tip = root + up * .150 - A([.014, 0, 0]) + face * .010
    add(cone(root - up * .02, root + up * .03, .024, .023), .022)
    add(ball(root + up * .062, (.0285, .021, .062), m), .014)
    add(cone(root + up * .070, tip, .0215, .0035), .012)
    cut(ball(root + up * .066 + face * .019, (.0185, .018, .050), m), .006)
    cut(cone(root + up * .080 + face * .017, tip + face * .010 - up * .012, .0130, .0030), .006)
    add(ball(H(0, -.012, .550), (.041, .047, .060), HM), .035)                       # the muzzle
    add(ball(H(.036, .015, .554), (.026, .031, .040), HM), .018)                    # the wings of the nose
    add(ball(H(0, -.020, .606), (.036, .036, .024), HM), .022)                       # the upper lip
    add(ball(H(0, -.062, .556), (.030, .024, .042), HM), .020)                       # the lower lip and the chin
    cut(ball(H(.105, .056, .105), (.020, .018, .026), HM), .030)                    # the hollow over the eye
    cut(ball(H(.088, -.040, .385), (.012, .016, .07), HM), .050)                     # between nose and cheek
    cut(cone(H(.060, -.050, .505), H(.0, -.040, .640), .0035, .0035), .010)         # the mouth
    cut(cone(H(.060, .030, .560), H(.050, .002, .592), .0110, .0145), .009)         # the nostril
    cut(ball(H(.050, .010, .588), (.020, .017, .011), HM @ turn(20)), .006)
    # Eyes: a slit in the shape of an almond, and lids that lie over the ball.
    cut(ball(H(.110, .029, .180), (.020, .0190, .0290), HM @ turn(12)), .006)
    for up, r in ((1, .0066), (-1, .0052)):
        arc = [H(.1050 - .0120 * (u * u), .029 + up * (.0185 * (1 - u * u) + .001) - .006 * u, .180 + .0300 * u) for u in np.linspace(-1, 1, 9)]
        for a, b in zip(arc, arc[1:]):
            add(cone(a, b, r, r), .007)
    return o


def body_field():
    o = []
    add = lambda s, k=.05: o.append((1, s, k))
    cut = lambda s, k=.05: o.append((-1, s, k))
    add(trunk())
    # The neck: an arch that is deep at the chest and slim behind the jaw.
    line = [((0, 1.30, .50), .270, 1.62), ((0, 1.45, .60), .235, 1.72), ((0, 1.60, .685), .198, 1.80), ((0, 1.745, .765), .166, 1.80), ((0, 1.865, .860), .138, 1.66), ((0, 1.935, .965), .112, 1.42)]
    for (a, r, f), (b, s, g) in zip(line, line[1:]):
        add(cone(a, b, r, s, (f + g) / 2), .06)
    add(cone((0, 1.72, .56), (0, 2.005, .84), .050, .034, 1.25), .06)                # the crest
    add(cone((0, 1.60, .42), (0, 1.66, .56), .050, .055, 1.2), .07)                  # the withers
    add(cone((.062, 1.82, .985), (.125, 1.20, .665), .045, .070), .05)               # the long muscle from the jaw to the shoulder
    add(ball((.070, 1.72, .73), (.048, .16, .10), turn(38)), .06)
    cut(cone((.112, 1.72, .985), (.112, 1.32, .800), .014, .016), .06)               # the groove for the vein
    # Shoulder, breast and arm
    add(cone((.120, 1.50, .425), (.170, 1.13, .625), .070, .082, 1.25), .05)
    add(cone((.168, 1.42, .47), (.206, 1.17, .612), .012, .018), .06)                # the ridge of the shoulder blade
    add(ball((.160, 1.11, .635), (.072, .095, .080)), .07)
    add(ball((.178, 1.06, .475), (.066, .165, .115), turn(24)), .045)                # the triceps
    add(ball((.080, 1.085, .690), (.080, .130, .080), turn(-8, 8)), .055)            # the breast
    cut(cone((0, 1.22, .850), (0, .98, .800), .008, .012), .050)
    add(ball((.105, .95, .540), (.085, .085, .095)), .07)
    add(cone((.170, .955, .455), (.158, .62, .462), .078, .043), .045)               # the forearm
    add(ball((.176, .845, .505), (.044, .125, .046), turn(4)), .030)
    add(ball((.180, .80, .425), (.034, .120, .034), turn(-5)), .026)
    add(cone((.172, .945, .375), (.172, .90, .385), .030, .024), .035)               # the elbow
    add(cone((.156, .64, .462), (.150, .52, .464), .043, .040), .03)
    add(ball((.150, .485, .470), (.044, .058, .043)), .022)                           # the knee
    add(ball((.150, .492, .434), (.026, .036, .018)), .015)
    add(cone((.150, .45, .468), (.150, .25, .464), .0290, .0265), .022)
    add(cone((.150, .44, .430), (.150, .25, .426), .0165, .0170), .012)              # the sinew
    add(ball((.150, .212, .464), (.038, .040, .041)), .020)
    add(ball((.150, .200, .426), (.024, .022, .020)), .018)
    add(cone((.150, .20, .468), (.150, .10, .528), .0300, .0400), .020)
    # Croup, thigh and hind leg
    add(ball((.130, 1.40, -.51), (.130, .180, .250), turn(-14)), .06)
    add(ball((.080, 1.545, -.50), (.075, .062, .200), turn(-6)), .05)
    add(cone((.105, 1.36, -.735), (.165, .97, -.625), .098, .078), .045)
    add(cone((.120, 1.32, -.60), (.185, 1.02, -.42), .150, .105), .05)
    add(cone((.172, 1.33, -.360), (.178, 1.02, -.345), .080, .072), .07)
    add(ball((.176, .950, -.330), (.056, .070, .060)), .06)                           # the stifle
    cut(cone((.262, 1.30, -.66), (.252, 1.05, -.547), .010, .004), .045)             # between the two muscles of the thigh; further down it would go through the leg
    add(ball((.168, .955, -.530), (.040, .070, .050)), .05)
    cut(ball((.31, 1.22, -.225), (.050, .150, .045), turn(-8)), .08)                 # the flank
    add(cone((.180, .955, -.385), (.156, .610, -.678), .100, .040), .06)             # the gaskin
    add(ball((.194, .835, -.455), (.048, .130, .064), turn(42)), .040)
    add(cone((.165, .90, -.60), (.155, .65, -.750), .032, .020), .045)
    add(ball((.153, .575, -.693), (.038, .066, .050), turn(-10)), .025)              # the hock
    add(cone((.154, .640, -.756), (.152, .53, -.728), .0215, .0190), .018)
    add(cone((.152, .53, -.700), (.150, .255, -.686), .0320, .0275), .022)
    add(cone((.151, .52, -.735), (.150, .255, -.724), .0175, .0175), .012)
    add(ball((.150, .222, -.684), (.038, .041, .042)), .020)
    add(ball((.150, .208, -.722), (.024, .022, .020)), .018)
    add(cone((.150, .21, -.678), (.150, .10, -.612), .0310, .0410), .020)
    add(cone((0, 1.490, -.74), (0, 1.405, -.835), .045, .030), .07)                  # the dock
    return o


BODY, HEAD = body_field(), head_field()


def field(p, ops=None):
    q = p.copy()
    q[:, 0] = np.abs(q[:, 0])
    d = np.full(len(q), .5)
    for sign, (f, lo, hi), k in ops or BODY + HEAD:
        m = np.all((q > lo - k - .012) & (q < hi + k + .012), 1)
        if not m.any():
            continue
        e = f(q[m])
        a = d[m]
        if sign > 0:
            h = np.maximum(k - np.abs(a - e), 0) / k
            d[m] = np.minimum(a, e) - h * h * k / 4
        else:
            h = np.maximum(k - np.abs(a + e), 0) / k
            d[m] = np.maximum(a, -e) + h * h * k / 4
    return d


def slope(p, h=.0022):
    g = np.stack([field(p + A(e) * h) - field(p - A(e) * h) for e in ((1., 0, 0), (0, 1., 0), (0, 0, 1.))], 1)
    return g / np.maximum(np.linalg.norm(g, axis=1)[:, None], 1e-9)


def net(v, step):
    """The surface where the values pass zero, less than zero inside: a point in every cell it runs through, in the middle of where it cuts the edges, and a square round every edge it cuts."""
    inside = v < 0
    corners = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    part = lambda a, c: a[tuple(slice(o, n - 1 + o) for o, n in zip(c, a.shape))]
    count = sum(part(inside, c).astype(np.int8) for c in corners)
    cells = np.argwhere((count > 0) & (count < 8))
    at = [v[tuple((cells + c).T)].astype(float) for c in corners]
    p, m = np.zeros((len(cells), 3)), np.zeros(len(cells))
    for a in range(8):
        for b in range(a + 1, 8):
            way = np.subtract(corners[b], corners[a])
            if np.abs(way).sum() != 1:
                continue
            cut = (at[a] < 0) != (at[b] < 0)
            t = at[a][cut] / (at[a][cut] - at[b][cut])
            p[cut] += A(corners[a]) + way * t[:, None]
            m[cut] += 1
    number = np.full(count.shape, -1)
    number[tuple(cells.T)] = np.arange(len(cells))
    f = []
    for d in range(3):
        one = np.eye(3, dtype=int)
        ends = [slice(None)] * 3, [slice(None)] * 3
        ends[0][d], ends[1][d] = slice(0, -1), slice(1, None)
        e = np.argwhere(inside[tuple(ends[0])] != inside[tuple(ends[1])])
        u, w = one[(d + 1) % 3], one[(d + 2) % 3]
        e = e[np.all((e * (u + w) >= u + w) & ((e < count.shape) | (one[d] > 0)), 1)]
        q = np.stack([number[tuple((e - o).T)] for o in (0 * u, u, u + w, w)], 1)
        out = inside[tuple(e.T)]                                        # the square looks from the inside to the outside
        q[~out] = q[~out][:, ::-1]
        q = q[(q >= 0).all(1)]
        f += [q[:, [0, 1, 2]], q[:, [0, 2, 3]]]
    return (cells + p / m[:, None]) * step, np.concatenate(f)


def skin(lo, hi, step, keep):
    """The surface of the field in a box, as triangles."""
    lo, hi = A(lo, float), A(hi, float)
    x = np.arange(0, hi[0] + step, step)
    y, z = np.arange(lo[1], hi[1], step), np.arange(lo[2], hi[2], step)
    half = np.empty((len(x), len(y), len(z)), np.float32)
    Y, Z = np.meshgrid(y, z, indexing="ij")
    for i, v in enumerate(x):
        half[i] = field(np.stack([np.full(Y.size, v), Y.ravel(), Z.ravel()], 1)).reshape(Y.shape)
    full = np.concatenate([half[:0:-1], half])
    v, f = net(full, step)
    v += A([-x[-1], lo[1], lo[2]])
    ok = keep(v)
    f = f[ok[f].all(1)]
    used = np.unique(f)
    at = np.full(len(v), -1)
    at[used] = np.arange(len(used))
    return v[used], at[f]


def thin(v, f, tris, smooth=1):
    """Fewer triangles, larger where the shape is calm."""
    me = bpy.data.meshes.new("t")
    me.from_pydata(v.tolist(), [], f.tolist())
    ob = bpy.data.objects.new("t", me)
    bpy.context.scene.collection.objects.link(ob)
    d = ob.modifiers.new("d", "DECIMATE")
    d.ratio = tris / len(f)
    d.use_symmetry, d.symmetry_axis = False, "X"
    out = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out.calc_loop_triangles()
    nv = np.empty(len(out.vertices) * 3)
    out.vertices.foreach_get("co", nv)
    nf = np.empty(len(out.loop_triangles) * 3, int)
    out.loop_triangles.foreach_get("vertices", nf)
    bpy.data.objects.remove(ob)
    nv = nv.reshape(-1, 3)
    for _ in range(2):                                                 # back onto the true surface
        nv -= slope(nv) * np.clip(field(nv), -.004, .004)[:, None]
    return nv, nf.reshape(-1, 3)


# ---------------------------------------------------------------- which bone moves what
def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def bones(p):
    """Three bones and their weights for every point."""
    x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]
    w = np.zeros((len(p), len(BONES)))
    neck = step(.04, .30, (y - 1.36) * .65 + (z - .52) * .76)
    crest = step(-.10, .12, (y - 1.72) * .75 + (z - .80) * .66)
    head = step(-.075, .025, (y - 1.93) * .30 + (z - .98) * .95) * step(1.36, 1.44, y)
    w[:, 1], w[:, 2], w[:, 3] = neck * (1 - crest), neck * crest * (1 - head), neck * crest * head
    rest = 1 - neck
    side = p[:, 0] < 0
    for front in (True, False):
        if front:
            a = step(1.44, 1.05, y) * np.maximum(step(.03, .13, x), step(.86, .80, y)) * step(.18, .36, z)
            q = [step(.985, .845, y), step(.525, .445, y), step(.245, .185, y)]
        else:
            a = step(1.44, 1.00, y) * np.maximum(step(.02, .12, x), step(.90, .82, y)) * step(-.10, -.34, z)
            q = [step(1.02, .82, y + .25 * (z + .29)), step(.655, .525, y), step(.258, .195, y)]
        a = a * rest
        rest = rest - a
        for i, f in enumerate(q + [np.zeros(len(p))]):
            for s in (0, 1):
                w[:, 6 + (0 if front else 8) + s * 4 + i] += a * (1 - f) * (side == s)
            a = a * f
    w[:, 0] += rest
    return w


# ---------------------------------------------------------------- what is collected
class Horse:
    def __init__(self):
        self.p, self.n, self.u, self.c, self.k, self.w, self.f, self.count = [], [], [], [], [], [], [], 0

    def put(self, p, n, f, color, kind, u=None, w=None):
        """Points with their normals and triangles. The color is one for all, or one for each."""
        p, n, f = A(p, float).reshape(-1, 3), A(n, float).reshape(-1, 3), A(f, int).reshape(-1, 3)
        self.p.append(p)
        self.n.append(n / np.maximum(np.linalg.norm(n, axis=1)[:, None], 1e-9))
        self.c.append(np.broadcast_to(A(color, float), p.shape).copy())
        self.k.append(np.full(len(p), kind))
        self.u.append(np.zeros(len(p)) if u is None else A(u, float))
        self.w.append(bones(p) if w is None else w)
        self.f.append(f + self.count)
        self.count += len(p)

    def rows(self, r, n, color, kind, round_=False, u=None, w=None, both=False):
        """A net of points in rows."""
        r, n = A(r, float), A(n, float)
        a, b = r.shape[:2]
        q = [(i, j, (j + 1) % b) for i in range(a - 1) for j in range(b if round_ else b - 1)]
        f = [t for i, j, k in q for t in ((i * b + j, i * b + k, i * b + b + k), (i * b + j, i * b + b + k, i * b + b + j))]
        # Every triangle looks the way its normals do.
        P, N = r.reshape(-1, 3), n.reshape(-1, 3)
        f = [t if np.cross(P[t[1]] - P[t[0]], P[t[2]] - P[t[0]]) @ (N[t[0]] + N[t[1]] + N[t[2]]) >= 0 else (t[0], t[2], t[1]) for t in f]
        if np.ndim(color) == 3:
            color = A(color).reshape(-1, 3)
        self.put(P, N, f, color, kind, None if u is None else A(u, float).reshape(-1), w)

    def strap(self, path, nor, wide, bands, thick=.007, w=None):
        """A band that lies on the skin. bands: (share of the width, color, kind), from one edge to the other."""
        path, nor = A(path), A(nor)
        along = np.gradient(path, axis=0)
        along /= np.maximum(np.linalg.norm(along, axis=1)[:, None], 1e-9)
        nor = nor - along * (nor * along).sum(1)[:, None]
        nor /= np.linalg.norm(nor, axis=1)[:, None]
        side = np.cross(along, nor)
        t, at = 0.0, []
        for share, color, kind in bands:
            l, h = -wide / 2 + wide * t, -wide / 2 + wide * (t + share)
            o = thick * (1.45 if kind == GOLD else 1)
            self.rows(np.stack([path + side * l + nor * o, path + side * h + nor * o], 1), np.stack([nor, nor], 1), color, kind, w=w)
            for e, d in ((l, -1), (h, 1)):
                self.rows(np.stack([path + side * e + nor * o, path + side * e - nor * .004], 1), np.stack([side * d, side * d], 1), color, kind, w=w)
            t += share

    def stud(self, at, nor, r, color, kind=GOLD, high=.4, n=7):
        """A round boss on the harness."""
        at, nor = A(at, float), A(nor, float) / np.linalg.norm(nor)
        a = np.cross(nor, A([0, 1., 0]) if abs(nor[1]) < .9 else A([1., 0, 0]))
        a /= np.linalg.norm(a)
        b = np.cross(nor, a)
        rows, ns = [], []
        for q, h, lean in ((1.0, -.15, 1.0), (1.0, .16, .8), (.86, .20, .1), (.80, .14, -.5), (.62, .30, .6), (.32, .30 + high * .4, .3), (.02, .30 + high * .5, 0)):
            rows.append([at + (a * math.cos(i * math.tau / n) + b * math.sin(i * math.tau / n)) * r * q + nor * h * r for i in range(n)])
            ns.append([(a * math.cos(i * math.tau / n) + b * math.sin(i * math.tau / n)) * lean + nor * (1.02 - abs(lean)) for i in range(n)])
        self.rows(rows, ns, color, kind, True)

    def tube(self, path, r, color, kind, n=6, w=None):
        path = A(path, float)
        r = np.broadcast_to(A(r, float), len(path))
        along = np.gradient(path, axis=0)
        along /= np.maximum(np.linalg.norm(along, axis=1)[:, None], 1e-9)
        a = np.cross(along, A([.13, .2, .97]))
        a /= np.linalg.norm(a, axis=1)[:, None]
        b = np.cross(along, a)
        o = np.stack([a * math.cos(i * math.tau / n) + b * math.sin(i * math.tau / n) for i in range(n)], 1)
        self.rows(path[:, None] + o * r[:, None, None], o, color, kind, True, w=w)

    def lock(self, path, out, wide, deep, color, w=None, phase=0.0):
        """A lock of hair: a flat bow that is round to the outside, thin at its end."""
        path, out = A(path), A(out)
        n = len(path)
        along = np.gradient(path, axis=0)
        along /= np.maximum(np.linalg.norm(along, axis=1)[:, None], 1e-9)
        out = out - along * (out * along).sum(1)[:, None]
        out /= np.maximum(np.linalg.norm(out, axis=1)[:, None], 1e-9)
        side = np.cross(along, out)
        s = np.linspace(0, 1, n)
        body = np.minimum(1, .45 + 2.4 * s) * (1 - s ** 2.6) ** .8 + .02
        r, ns, us, cs = [], [], [], []
        for i in range(n):
            a, b = wide * body[i], deep * body[i]
            r.append([path[i] - side[i] * a, path[i] - side[i] * a * .45 + out[i] * b, path[i] + side[i] * a * .45 + out[i] * b, path[i] + side[i] * a])
            ns.append([-side[i] * .9 + out[i] * .45, -side[i] * .35 + out[i], side[i] * .35 + out[i], side[i] * .9 + out[i] * .45])
            us.append([phase, phase + .33, phase + .66, phase + 1.0])
            cs.append([A(color) * (.86 + .14 * s[i])] * 4)
        self.rows(r, ns, A(cs), HAIR, u=us, w=w)


def out_from(mid, ways, reach=.6):
    """The first place where a ray from inside leaves the skin."""
    mid, ways = A(mid, float), A(ways, float)
    ways = ways / np.linalg.norm(ways, axis=1)[:, None]
    n = 150
    t = np.linspace(0, reach, n)
    pts = mid + ways[:, None] * t[None, :, None]
    d = field(pts.reshape(-1, 3)).reshape(len(ways), n)
    i = np.argmax(d > 0, axis=1)
    i = np.where(i == 0, n - 1, i)
    a, b = d[np.arange(len(ways)), i - 1], d[np.arange(len(ways)), i]
    k = t[i - 1] + (t[1] - t[0]) * np.clip(-a / np.maximum(b - a, 1e-9), 0, 1)
    p = mid + ways * k[:, None]
    return p, slope(p)


def hoop(mid, u, v, a0, a1, n, reach=.6):
    """Where a plane through a point cuts the skin, from one angle to another."""
    a = np.radians(np.linspace(a0, a1, n))
    return out_from(mid, np.cos(a)[:, None] * A(u, float) + np.sin(a)[:, None] * A(v, float), reach)


def taut(mid, u, v, p, n):
    """A closed strap goes straight over hollows."""
    u, v = A(u, float) / np.linalg.norm(u), A(v, float)
    q = np.stack([(p - mid) @ u, (p - mid) @ v], 1)
    a, b = q[ConvexHull(q).simplices].transpose(1, 0, 2)
    way = q / np.linalg.norm(q, axis=1)[:, None]
    cross = lambda s, t: s[..., 0] * t[..., 1] - s[..., 1] * t[..., 0]
    with np.errstate(divide="ignore", invalid="ignore"):
        d = cross(a, b - a) / cross(way[:, None], b - a)                 # how far it is to every edge of the hull
    r = np.where(d > 0, d, np.inf).min(1)
    out = np.outer(way[:, 0], u) + np.outer(way[:, 1], v)
    return mid + out * r[:, None], np.where((r - np.linalg.norm(q, axis=1) > .004)[:, None], out, n)


def even(p, n):
    """The same line with points at equal distances."""
    p = A(p, float)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))])
    keep = np.concatenate([[True], np.diff(s) > 1e-6])
    f = CubicSpline(s[keep], p[keep])
    return f(np.linspace(0, s[-1], n))


def lay(points, n, lift=0.0):
    """A line that is pressed onto the skin."""
    p = even(points, n)
    for _ in range(4):
        p = p - slope(p) * (field(p) - lift)[:, None]
    return p, slope(p)


# ---------------------------------------------------------------- the horse itself
WHITE, GRAY, PINK, MANE = A([.90, .885, .855]), A([.40, .37, .36]), A([.66, .53, .49]), A([.93, .905, .86])
LEATHER, GILT, DARKGILT = A([.40, .10, .075]), A([.97, .80, .45]), A([.86, .64, .30])


def coat(p):
    """The color of the coat at a point: white, gray where the skin shows through."""
    c = np.tile(WHITE, (len(p), 1))
    q = (p - HO) @ HM
    x, b, a = np.abs(q[:, 0]), q[:, 1], q[:, 2]
    mix = lambda c, to, k: c + (to - c) * k[:, None]
    face = (p[:, 1] > 1.35) & (p[:, 2] > .95)
    c = mix(c, GRAY, face * .82 * step(.47, .565, a + .20 * np.maximum(-b, 0)))
    c = mix(c, PINK, face * .55 * step(.590, .615, a) * step(.030, .010, x))
    e = np.sqrt((x - .100) ** 2 * .6 + (b - .030) ** 2 * 1.5 + (a - .180) ** 2 * .8)
    c = mix(c, GRAY * .72, face * .85 * step(.036, .014, e))
    hole = np.sqrt((x - .054) ** 2 + ((b - .014) * .62) ** 2 + (a - .578) ** 2)
    c = mix(c, A([.10, .07, .07]), face * .95 * step(.021, .008, hole))
    for y, z, r in ((.485, .47, .06), (.575, -.70, .06)):
        d = np.sqrt((p[:, 1] - y) ** 2 + (p[:, 2] - z) ** 2)
        c = mix(c, GRAY, .30 * step(r, .01, d))
    c = mix(c, GRAY, .38 * step(.30, .08, p[:, 1]))
    c = mix(c, GRAY, .22 * step(.92, .84, p[:, 1]) * (np.abs(p[:, 0]) < .13) * (p[:, 2] < .4) * (p[:, 2] > -.4))
    return c


def eyes(h):
    for e in (1, -1):
        c, r = H(e * .0830, .0290, .1800), .0300
        rows, ns, cs = [], [], []
        ax = HM @ A([e, .12, .10])
        ax /= np.linalg.norm(ax)
        u = np.cross(ax, HA)
        u /= np.linalg.norm(u)
        v = np.cross(ax, u)
        for i in range(7):
            t = math.radians(4 + i * 15)
            d = [ax * math.cos(t) + (u * math.cos(k * math.tau / 14) + v * math.sin(k * math.tau / 14)) * math.sin(t) for k in range(14)]
            rows.append([c + q * r for q in d])
            ns.append(d)
            cs.append([A([.035, .025, .022]) if i < 2 else A([.17, .085, .045]) if i < 4 else A([.30, .24, .21])] * 14)
        h.rows(rows, ns, A(cs), EYE, True)


def hoofs(h):
    for e in (1, -1):
        for z0, z1, long_ in ((.530, .552, 1.0), (-.612, -.594, .96)):
            rows, ns, cs = [], [], []
            n = 18
            for y, r, fwd, c in ((.112, .047, 0, .52), (.100, .053, .1, .40), (.094, .0525, .1, .30), (.055, .0600, .6, .26), (.012, .0665, 1, .30), (.0, .0655, 1, .24)):
                z = z0 + (z1 - z0) * fwd
                row = []
                for k in range(n):
                    a = k * math.tau / n
                    back = max(-math.sin(a), 0)
                    row.append((e * .150 + r * math.cos(a) * (1 - .10 * back), y + .010 * back * (y > .09), z + r * math.sin(a) * (1.18 - .30 * back) * long_))
                rows.append(row)
                ns.append([(math.cos(k * math.tau / n), .42, math.sin(k * math.tau / n)) for k in range(n)])
                cs.append([A([c * 1.02, c * .92, c * .82]) * (1 + .10 * math.sin(k * 5.1 + y * 40)) for k in range(n)])
            h.rows(rows, ns, A(cs), HORN, True)
            p = [(e * .150, .002, z1)] + [rows[-1][k] for k in range(n)]
            h.put(p, [(0, -1, 0)] * len(p), [(0, 1 + k, 1 + (k + 1) % n) for k in range(n)], (.2, .18, .16), HORN)


def fall(root, first, length, n, q, wave, press=.010, grow=.022, stiff=.55):
    """How a lock hangs: it leaves the skin, bends down with its weight, and lies on what is below it."""
    p, d, out = A(root, float), A(first, float), []
    d = d / np.linalg.norm(d)
    s = length / (n - 1)
    a, b = q.uniform(0, 6.3), q.uniform(5, 8)
    pts = [p]
    for i in range(1, n):
        d = d * (1 - stiff * .5) + A([0, -1., 0]) * stiff * .5
        d = d / np.linalg.norm(d)
        g = A([math.sin(a), 0, math.cos(a)]) * wave * math.sin(b * i / n * 1.6 + a)
        p = p + (d + g) * s
        f = field(p[None])[0]
        want = press + grow * i / n
        if f < want:
            p = p + slope(p[None])[0] * (want - f)
        pts.append(p)
    return A(pts)


def mane(h):
    q = random.Random(5)
    crest = even([(0, 1.66, .47), (0, 1.79, .575), (0, 1.905, .68), (0, 2.005, .80), (0, 2.055, .90), (0, 2.072, .985)], 60)
    n = 62
    for i in range(n):
        u = (i + .5) / n
        c = crest[int(u * 59)]
        # Most of it falls to the left, a few locks to the other side.
        for e, share, layer in ((1, 1.0, 0), (1, .66, 1), (-1, .50, 0)):
            if layer and i % 2 or e < 0 and i % 3 == 1:
                continue
            top, nor = lay([c + A([0, .03, 0]), c + A([.001, .03, .002])], 2)
            root = top[0] - nor[0] * .006 + A([e * .006, 0, 0])
            length = (.30 + .16 * math.sin(math.pi * min(u * 1.15, 1))) * share * q.uniform(.85, 1.12)
            path = fall(root, nor[0] * .6 + A([e * (1.1 + .4 * layer), .0, q.uniform(-.30, .0)]), length, 6, q, .14, .006 + .012 * layer, .010, .85)
            out = slope(path) + A([e * .4, .1, 0])
            tone = MANE * q.uniform(.80, 1.0)
            h.lock(path, out, q.uniform(.024, .034), .009, tone, None, q.random() * 7)
    for i in range(13):                                                 # the forelock between the eyes
        x = (i - 6) * .0068
        root = H(x, .062, -.012)
        path = lay([root, H(x * 1.5, .085, .06), H(x * 1.6 + q.uniform(-.010, .010), .080, .14), H(x * 1.0 + q.uniform(-.018, .018), .070, .20 + q.uniform(-.03, .06))], 7, .007 + .005 * (i % 2))[0]
        h.lock(path, slope(path), .0125, .006, MANE * q.uniform(.82, 1), None, q.random() * 7)
    for e in (1, -1):                                                  # hair behind the fetlocks
        for z, bone in ((.408, 9), (-.742, 17)):                       # it lies on the leg and goes with the foot
            for i in range(5):
                x = e * (.150 + (i - 2) * .009)
                path, out = lay([(x, .232, z), (x, .204, z - .004), (x, .176 + .004 * abs(i - 2), z)], 4, .003)
                w = np.zeros((16, len(BONES)))
                w[:, bone + (0 if e > 0 else 4)] = 1
                h.lock(path, out, .0085, .005, MANE * .84, w, q.random() * 7)


def tail(h):
    q = random.Random(8)
    line = CubicSpline([0, .15, .4, .7, 1], A([(0, 1.425, -.80), (0, 1.405, -.93), (0, 1.16, -1.035), (0, .84, -1.055), (0, .56, -1.03)]))
    size = PchipInterpolator([0, .12, .35, .7, 1], [.022, .040, .068, .072, .050])
    s = np.linspace(0, 1, 7)
    for i in range(42):
        a, r = i * 2.39996, (.35 + .65 * math.sqrt((i % 18 + .5) / 18))
        end = q.uniform(.80, 1.04)
        t = s * end
        w1, w2 = q.uniform(0, 6.3), q.uniform(.6, 1.4)
        d = A([math.cos(a) * 1.05, 0, math.sin(a)])
        path = line(t) + d * (size(t) * r)[:, None] + np.stack([np.sin(t * 7 * w2 + w1), 0 * t, np.cos(t * 6 * w2 + w1)], 1) * (.012 * t)[:, None]
        w = np.zeros((28, len(BONES)))
        k = np.repeat(step(.15, .75, t), 4)
        first = np.repeat(step(.0, .12, t), 4)
        w[:, 0], w[:, 4], w[:, 5] = 1 - first, first * (1 - k), first * k
        h.lock(path, np.tile(d, (7, 1)) + A([0, .1, -.1]), q.uniform(.020, .030), .010, MANE * q.uniform(.76, 1), w, q.random() * 7)


def plume(h):
    """Five feathers in a golden cup between the ears, slim, and bent back at the tips."""
    q = random.Random(3)
    foot = lay([H(0, .10, .018), H(.001, .10, .019)], 2)[0][0]
    head = lambda n: np.tile(np.eye(len(BONES))[3], (n, 1))
    up = A([0, .985, .17])
    ring = lambda r, y: [foot + up * y + A([math.cos(k * math.tau / 10) * r, 0, math.sin(k * math.tau / 10) * r]) for k in range(10)]
    prof = [(.020, -.010), (.022, .012), (.012, .020), (.011, .030), (.020, .046), (.022, .060), (.016, .060)]
    h.rows([ring(*v) for v in prof], [[A([math.cos(k * math.tau / 10), .3, math.sin(k * math.tau / 10)]) for k in range(10)] for _ in prof], GILT, GOLD, True, w=head(70))
    for j, (side, tall, back) in enumerate(((0, .37, .13), (-.034, .33, .15), (.034, .33, .15), (-.018, .27, .19), (.018, .27, .19))):
        quill = even([foot + up * .05, foot + A([side * .5, .05 + tall * .40, .030]), foot + A([side * .9, .05 + tall * .78, .004]), foot + A([side * 1.2, .05 + tall, -back * .55]), foot + A([side * 1.35, .05 + tall * .92, -back])], 34)
        h.tube(quill[::3], .0016, (.9, .9, .9), PLUME, 3, head(36))
        along = np.gradient(quill, axis=0)
        along /= np.linalg.norm(along, axis=1)[:, None]
        for i in range(4, 100):
            u = i / 99
            c = u * 33
            k = min(int(c), 32)
            at, way = quill[k] + (quill[k + 1] - quill[k]) * (c - k), along[k]
            size = .050 * min(1, u * 3.4) * (1 - .40 * u) * q.uniform(.80, 1.12)
            e, lean = i % 2 * 2 - 1, q.uniform(-.8, .8)
            d = A([e * math.cos(lean), 0, math.sin(lean)])
            d = d - way * (d @ way)
            d /= np.linalg.norm(d)
            a, b = way * .0042, way * .0030
            m, t = at + d * size * .60 + way * size * .45, at + d * size * 1.02 + way * size * .30 - A([0, size * .28, 0])
            away = (at - foot) * A([1, .15, 1]) + d * .05 + A([0, .012, .012])
            h.put([at - a, at + a, m - b, m + b, t], [away] * 5, [(0, 1, 3), (0, 3, 2), (2, 3, 4)], A([1, 1, 1]) * (.66 + .34 * q.random()), PLUME, w=head(5))


def harness(h):
    edge = lambda c=LEATHER, k=HIDE: [(.15, GILT, GOLD), (.70, c, k), (.15, GILT, GOLD)]
    plain = [(1, LEATHER, HIDE)]
    # ---- the bridle
    p, n = hoop(H(0, -.02, .345), HB, [1, 0, 0], -180, 180, 24, .3)
    h.strap(p, n, .026, edge())                                        # over the nose
    p, n = hoop(H(0, .0, .070), HM @ A([0, 1., -.10]), [1, 0, 0], -88, 88, 17, .3)
    h.strap(p, n, .026, edge())                                        # over the brow
    for e in (1, -1):
        k, m = lay([H(0, .062, -.040), H(e * .055, .040, -.040), H(e * .088, .0, .020), H(e * .100, -.028, .110), H(e * .098, -.036, .22), H(e * .080, -.036, .345), H(e * .062, -.040, .470)], 18)
        h.strap(k, m, .020, plain)                                     # down the cheek
        for t, r in ((5, .022), (13, .017)):
            h.stud(k[t] + m[t] * .006, m[t], r, GILT)
        bit = lay([H(e * .062, -.044, .492), H(e * .062, -.044, .493)], 2)
        c, m = bit[0][0] + bit[1][0] * .008, bit[1][0]
        u = np.cross(m, HA)
        u /= np.linalg.norm(u)
        v = np.cross(m, u)
        ring = [c + (u * math.cos(i * math.tau / 14) + v * math.sin(i * math.tau / 14)) * .030 for i in range(15)]
        h.tube(ring, .0042, GILT, GOLD, 5)
        # The rein runs from the bit through a ring on the back.
        t = np.linspace(0, 1, 16)
        a, b = c - HB * .028, A([e * .085, 1.665, .20])
        rein = a + (b - a) * t[:, None] + A([e * .125, -.13, 0]) * (np.sin(t * math.pi) ** .8)[:, None]
        for _ in range(3):
            f = field(rein)
            rein = rein + slope(rein) * np.maximum(.012 - f, 0)[:, None]
        w = np.zeros((16, len(BONES)))
        k = step(0, 1, t)
        w[:, 3], w[:, 2], w[:, 0] = np.clip(1 - 2.2 * t, 0, 1), 0, 0
        w[:, 1] = (1 - w[:, 3]) * (1 - k)
        w[:, 0] = 1 - w[:, 3] - w[:, 1]
        h.tube(rein, .0055, LEATHER * .8, HIDE, 5, np.repeat(w, 5, 0))
    p, n = taut(H(0, -.03, .03), A([0, 1., .10]), [1, 0, 0], *hoop(H(0, -.03, .03), A([0, 1., .10]), [1, 0, 0], -180, 180, 28))
    h.strap(p, n, .016, plain)                                         # behind the ears and below the throat
    top = lay([H(0, .10, .070), H(0.001, .10, .071)], 2)
    h.stud(top[0][0] + top[1][0] * .006, top[1][0], .024, GILT, n=12)
    # ---- the collar over the breast, with a plate in the shape of a pyramid
    p, n = hoop((0, 1.20, .36), A([0, .02, 1.]), [1, 0, 0], -103, 103, 41)
    h.strap(p, n, .075, [(.10, GILT, GOLD), (.18, LEATHER, HIDE), (.44, (1, 1, 1), CLOTH), (.18, LEATHER, HIDE), (.10, GILT, GOLD)], .010)
    for i in (6, 11, 15, 25, 29, 34):
        h.stud(p[i] + n[i] * .008, n[i], .021, GILT)
    m, d = p[20] + n[20] * .012, n[20]
    right = A([1., 0, 0])
    down = np.cross(right, d)
    down = down * math.copysign(1, -down[1])
    for r, lift, tone in ((.088, 0, DARKGILT), (.070, .008, GILT), (.036, .016, DARKGILT)):
        c = [m + right * math.sin(a) * r - down * math.cos(a) * r * .95 + d * lift for a in (0, math.tau / 3, -math.tau / 3)]
        h.put(c, [d + (v - m) * 4 for v in c], [(0, 1, 2)] if np.cross(c[1] - c[0], c[2] - c[0]) @ d > 0 else [(0, 2, 1)], tone, GOLD)
        for a, b in ((0, 1), (1, 2), (2, 0)):
            o = np.cross(c[b] - c[a], d)
            o = o * math.copysign(1, o @ ((c[a] + c[b]) / 2 - m))
            v = [c[a], c[b], c[b] - d * .012, c[a] - d * .012]
            f = [(0, 1, 2), (0, 2, 3)]
            h.put(v, [o] * 4, f if np.cross(v[1] - v[0], v[2] - v[0]) @ o > 0 else [(0, 2, 1), (0, 3, 2)], tone, GOLD)
    p, n = hoop((0, 1.40, .47), A([0, .97, -.24]), [1, 0, 0], -127, 127, 21)
    h.strap(p, n, .032, edge(), .008)                                  # over the withers, it carries the collar and ends below its edge
    # ---- the cloth on the back in the colors of the House, the girth over it and the rings for the reins
    def cloth(z, wide, bands, thick, a=128, k=33):
        p, n = hoop((0, 1.20, z), A([0, 1., 0]), [1, 0, 0], -a, a, k)
        h.strap(p, n, wide, bands, thick)
        return p, n
    cloth(.12, .34, [(.05, GILT, GOLD), (.90, (1, 1, 1), CLOTH), (.05, GILT, GOLD)], .008, 96)
    for e in (-1, 1):                                                  # the hem with its fringe
        k, m = hoop((0, 1.20, .12), A([0, math.cos(math.radians(96)), 0]) + A([e * math.sin(math.radians(96)), 0, 0]), [0, 0, 1], -29, 29, 15)
        k = k + m * .010
        h.strap(k, m, .022, [(1, GILT, GOLD)], .008)
        for i in range(21):
            t = i / 20 * 13.99
            j = int(t)
            o = k[j] + (k[j + 1] - k[j]) * (t - j)
            h.lock([o, o + A([0, -.022, 0]) + m[j] * .004, o + A([0, -.050, 0]) + m[j] * .002], [m[j]] * 3, .0075, .004, DARKGILT)
            h.k[-1][:] = GOLD
    p, n = cloth(.215, .085, [(.12, GILT, GOLD), (.76, LEATHER, HIDE), (.12, GILT, GOLD)], .017, 180, 33)
    for i in (9, 12, 20, 23):
        h.stud(p[i] + n[i] * .015, n[i], .026, GILT)
    for e in (1, -1):
        base = lay([(e * .085, 1.62, .215), (e * .085, 1.62, .216)], 2)
        c, u = base[0][0] + base[1][0] * .040, base[1][0]
        h.tube([c + (u * math.cos(i * math.tau / 12) + A([e * .8, -.3, 0]) * math.sin(i * math.tau / 12)) * .026 for i in range(13)], .0055, GILT, GOLD, 5)
        # ---- the traces, back to the chariot
        # They lie on the ribs as far as the girth and then hang free, clear of the thighs, to the bar of the chariot (Props.Chariot).
        k, m = lay([(e * .27, 1.205, .32), (e * .28, 1.195, .24), (e * .29, 1.185, .16)], 5, .004)
        k = even(np.concatenate([k, [(e * .312, 1.168, 0), (e * .335, 1.13, -.25), (e * .340, 1.075, -.62), (e * .340, 1.02, -.98), (e * .340, .972, -1.27)]]), 18)
        m = np.where(k[:, 2:] > .10, slope(k), A([e, 0, 0]))
        w = np.zeros((36, len(BONES)))
        w[:, 22] = np.repeat(np.clip((.10 - k[:, 2]) / (.10 - k[-1, 2]), 0, 1), 2)
        w[:, 0] = 1 - w[:, 22]
        h.strap(k, m, .030, plain, .010, w=w)
    p, n = lay([(0, 1.62, .10), (0, 1.62, -.20), (0, 1.66, -.45), (0, 1.58, -.68), (0, 1.47, -.78)], 14)
    h.strap(p, n, .026, plain)                                         # along the back to the tail
    for i in (4, 7, 10):
        h.stud(p[i] + n[i] * .006, n[i], .020, GILT)


def make(body=6800, head=5600, quick=False):
    h = Horse()
    cut = lambda v: (v[:, 1] - 1.93) * .30 + (v[:, 2] - .98) * .95
    for lo, hi, step_, keep, tris in (((-.36, .05, -1.0), (.36, 2.2, 1.5), .010 if quick else .006, lambda v: (cut(v) < -.10) & (v[:, 1] > .098), body),
                                      ((-.16, 1.35, .80), (.16, 2.30, 1.5), .005 if quick else .003, lambda v: cut(v) > -.125, head)):
        v, f = skin(lo, hi, step_, keep)
        v, f = thin(v, f, tris)
        h.put(v, slope(v), f, coat(v), COAT)
        c = h.c[-1]
        h.k[-1] = np.where(c[:, 0] < .62, SKIN, COAT)
    eyes(h)
    hoofs(h)
    mane(h)
    tail(h)
    harness(h)
    plume(h)
    return h


def shade(h):
    """How much of the sky every point sees."""
    p, n, f = np.concatenate(h.p), np.concatenate(h.n), np.concatenate(h.f)
    k = np.concatenate(h.k)
    body = k[f[:, 0]] < HAIR                                             # straps are so near to the coat that they would leave dark smudges on it
    tree, bare = (BVHTree.FromPolygons(p.tolist(), q.tolist()) for q in (f, f[body | np.isin(k[f[:, 0]], (HAIR, HORN, EYE))]))
    rays = [(math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u)) for u, a in (((i + .5) / 96, i * 2.39996) for i in range(96))]
    out = np.ones(len(p))
    for i in range(len(p)):
        if k[i] == PLUME:
            continue
        m = Vector(n[i])
        t = m.cross(Vector((0, 1, 0)) if abs(m.y) < .9 else Vector((1, 0, 0))).normalized()
        b = m.cross(t)
        s = Vector(p[i]) + m * .009
        lost = 0.0
        for x, y, z in rays:
            hit = (bare if k[i] < HAIR else tree).ray_cast(s, t * x + b * y + m * z, .40)
            if hit[0] is not None:
                lost += 1 - (hit[3] / .40) ** .7
        out[i] = max(.10, 1 - lost / len(rays) * 1.1)
    e = np.concatenate([f[body][:, [0, 1]], f[body][:, [1, 2]], f[body][:, [2, 0]]])
    e = np.concatenate([e, e[:, ::-1]])
    n = np.maximum(np.bincount(e[:, 0], minlength=len(p)), 1)
    for _ in range(3):                                                   # and the coat gets the mean of its neighbors
        near = np.bincount(e[:, 0], out[e[:, 1]], len(p)) / n
        out = np.where((k < HAIR) & (near > 0), (out + near) / 2, out)
    return out


def mesh(h, name="horse"):
    p, n, f, c, k, u, w = (np.concatenate(v) for v in (h.p, h.n, h.f, h.c, h.k, h.u, h.w))
    see = shade(h)
    top = np.argsort(-w, 1)[:, :3]
    q = np.take_along_axis(w, top, 1)
    q = np.round(q / q.sum(1)[:, None] * 255)
    q[:, 0] = 255 - q[:, 1] - q[:, 2]
    me = bpy.data.meshes.new(name)
    me.from_pydata([(a, -d, b) for a, b, d in p], [], f.tolist())
    me.materials.append(bpy.data.materials.new("horse"))
    me.polygons.foreach_set("use_smooth", [True] * len(f))
    i = np.empty(len(me.loops), int)
    me.loops.foreach_get("vertex_index", i)
    col = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
    col.data.foreach_set("color", np.concatenate([c, (k[:, None] + .5) / 16], 1)[i].ravel())
    uv, uv2 = me.uv_layers.new(name="UVMap"), me.uv_layers.new(name="UV2")
    uv.data.foreach_set("uv", np.stack([u, 1 - see], 1)[i].ravel())
    uv2.data.foreach_set("uv", np.stack([top[:, 0] + 32 * top[:, 1] + 1024 * top[:, 2], 1 - (q[:, 0] + 256 * q[:, 1])], 1)[i].ravel())
    me.normals_split_custom_set_from_vertices([(a, -d, b) for a, b, d in n])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob, len(f), p


def save(group, makers):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rows = []
    for name, m in makers.items():
        ob, tris, p = mesh(m(), name)
        size = p.max(0) - p.min(0)
        rows.append(dict(name=name, size=[round(float(v), 1) for v in size], tris=tris, mats=["horse"], owner=True))
    path = os.path.join(OUT, group + ".glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_yup=True, export_apply=False, export_normals=True, export_tangents=False, export_texcoords=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False,
                              export_materials="EXPORT", export_animations=False, export_skins=False, export_morph=False, export_lights=False, export_cameras=False)
    print(f"{group}: {sum(r['tris'] for r in rows)} triangles, {os.path.getsize(path) / 1e6:.1f} MB")
    return rows


MODELS = dict(horse=make)
