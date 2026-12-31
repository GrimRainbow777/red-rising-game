"""The workbench for people: one body as a set of rules, and clothes that are cut from it.

Everything is given for a grown person of 1.80 m, x to the side, y to the back, z up, the face to -y, and is scaled at the end. There is no skeleton:
every point says which limb it belongs to, and town_figure.gdshader bends the limbs. So all bodies share their joints: hip .93, knee .49, shoulder 1.44, elbow 1.16.

What a point carries:
  COLOR.rgb  the root of its color, with the shade of corners in it. Cloth is multiplied with the paint of the copy.
  COLOR.a    (kind + .5) / 16, see KINDS
  UV         a place on the face or the Sigil in meters or tiles, else meters on the cloth
  UV2.x      limb + a part of one: how far the shoulder is from the middle (arms), the number of the Color (head), how free cloth hangs (cape, skirt)
  UV2.y      scale of the body + 2 * option. Options 1 to 3 are hair, of which each copy shows one. 4 to 6 are things that some copies have.
"""
import math
import random

import bpy
import bmesh
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

KINDS = CLOTH, SECOND, SKIN, HAIR, METAL, PLAIN, GLOW, FACE, SIGIL, LEATHER, SILK, OWNER, VISOR, BOOT, LACQUER = range(15)      # LACQUER is metal in the paint of the copy
BODY, LEG_L, LEG_R, ARM_L, ARM_R, CAPE, SKIRT, HEAD, ITEM, RIFLE = range(10)
COLORS = ["Gold", "Silver", "White", "Copper", "Blue", "Yellow", "Green", "Violet", "Orange", "Gray", "Brown", "Obsidian", "Pink", "Red"]
TAU = math.tau


def hx(h):
    """A color as it is written in pictures, turned into light."""
    v = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4 for c in v)


def tone(k):
    return (k, k, k)


def curve(table, z):
    """Smooth values between the lines of a table whose first column rises."""
    n = len(table)
    if z <= table[0][0]:
        return table[0][1:]
    if z >= table[-1][0]:
        return table[-1][1:]
    i = next(k for k in range(n - 1) if table[k + 1][0] >= z)
    a, b, c, d = table[max(i - 1, 0)], table[i], table[i + 1], table[min(i + 2, n - 1)]
    h = c[0] - b[0]
    t = (z - b[0]) / h
    out = []
    for k in range(1, len(b)):
        m0 = (c[k] - a[k]) / max(c[0] - a[0], 1e-6) * h
        m1 = (d[k] - b[k]) / max(d[0] - b[0], 1e-6) * h
        out.append((2 * t ** 3 - 3 * t * t + 1) * b[k] + (t ** 3 - 2 * t * t + t) * m0 + (3 * t * t - 2 * t ** 3) * c[k] + (t ** 3 - t * t) * m1)
    return tuple(out)


def bump(x, at, wide):
    return math.exp(-((x - at) / wide) ** 2)


def oval(a, e=2.0):
    """A point of a rounded square. a = 0 is the front, and it goes on to +x."""
    s, c = math.sin(a), math.cos(a)
    return math.copysign(abs(s) ** (2 / e), s), math.copysign(abs(c) ** (2 / e), c)


#        z    half width, to the front, to the back
MAN = [(.75, .030, .050, .060), (.80, .085, .078, .090), (.86, .150, .098, .122), (.93, .166, .101, .127), (1.02, .149, .097, .104), (1.09, .140, .095, .092), (1.20, .163, .118, .105),
       (1.31, .184, .134, .118), (1.38, .194, .128, .122), (1.44, .190, .102, .112), (1.485, .150, .080, .096), (1.52, .078, .060, .072), (1.56, .058, .058, .062), (1.62, .056, .055, .060)]
WOMAN = [(.75, .030, .048, .062), (.80, .090, .078, .095), (.86, .160, .096, .130), (.93, .176, .100, .132), (1.02, .142, .094, .100), (1.09, .122, .086, .082), (1.20, .138, .100, .088),
         (1.31, .152, .112, .098), (1.38, .160, .102, .100), (1.44, .156, .084, .092), (1.485, .124, .066, .078), (1.52, .062, .050, .058), (1.56, .046, .047, .051), (1.62, .045, .046, .050)]
#       z    x out, y, half width, half depth
ARM = [(.905, .052, -.038, .024, .029), (.96, .050, -.030, .029, .034), (1.06, .044, -.012, .040, .043), (1.12, .040, -.002, .040, .043), (1.17, .036, .004, .038, .042), (1.25, .027, .004, .044, .049),
       (1.34, .013, .002, .051, .057), (1.395, .002, 0, .053, .061), (1.432, -.012, 0, .047, .056), (1.458, -.036, 0, .035, .044), (1.474, -.066, 0, .020, .028)]
LEG = [(.08, .088, .012, .034, .040), (.16, .088, .012, .037, .042), (.28, .089, .018, .050, .056), (.36, .089, .016, .053, .059), (.45, .089, .004, .050, .054), (.51, .089, -.002, .053, .058),
       (.62, .089, 0, .065, .072), (.78, .087, .004, .080, .092), (.88, .084, .006, .084, .102), (.95, .080, .006, .070, .092)]
#        h   to the front, to the back, half width: the head around the height of the eyes
SKULL = [(-.120, .052, .020, .024), (-.110, .080, .034, .040), (-.092, .087, .046, .052), (-.072, .083, .062, .059), (-.058, .084, .072, .063), (-.040, .084, .082, .067), (-.020, .082, .090, .071),
         (0, .080, .096, .0735), (.018, .085, .100, .0755), (.040, .087, .102, .0765), (.064, .081, .099, .0745), (.086, .065, .084, .0635), (.103, .041, .056, .043), (.112, .012, .016, .013)]
EYES = 1.685


class Figure:
    """detail: 2 near, 1 middle, 0 far."""

    def __init__(self, name, color, detail, tall=1.80, wide=1.0, woman=False, head=1.0, skin="c08a68", hair="3a2a1e"):
        self.name, self.color, self.detail, self.k, self.w, self.woman = name, COLORS.index(color), detail, tall / 1.80, wide, woman
        self.table = WOMAN if woman else MAN
        self.head_size, self.skin, self.hair = head, hx(skin), hx(hair)
        self.shoulder = .160 if woman else .190
        self.thick = wide * (.84 if woman else 1.0)                  # arms and legs
        self.parts, self.shown = [], None
        self.rnd = random.Random(name)
        self.sleeve = [0, 0]

    # ---------------------------------------------------------- parts

    def grid(self, rows, kind, color, limb=BODY, frac=0.0, opt=0, uv=None, closed=True, caps=(True, True), at=1, crease=50, shrink=True, all_rows=False):
        """A net of points, row by row from the bottom up, each row counter-clockwise from above. at is the lowest detail that still shows the part.
        color, frac and uv may be functions of the row and the place in the row."""
        if self.detail < at or (self.detail == 0 and opt > 1):
            return
        n, m = len(rows), len(rows[0])
        ri, ci = list(range(n)), list(range(m))
        if self.detail < 2 and shrink:
            keep = max(2, min(n, (n + 4) // 3 if self.detail == 1 else 3 if n > 7 and m > 11 else 2))
            if not all_rows:
                ri = sorted({round(i * (n - 1) / (keep - 1)) for i in range(keep)})
            keep = min(m, max(4, (m + 1) // 2 if m < 12 else m * 2 // 5) if self.detail == 1 else 4 if m > 8 else 3) if closed else max(2, (m + 1) // (2 if self.detail == 1 else 4))
            ci = sorted({round(i * m / keep) % m for i in range(keep)}) if closed else sorted({round(i * (m - 1) / (keep - 1)) for i in range(keep)})
        grow = {2: 1.0, 1: 1.045, 0: 1.12}[self.detail] if closed else 1.0
        pts, at_ = [], []
        for i in ri:
            r = [Vector(p) for p in rows[i]]
            mid = sum(r, Vector((0, 0, 0))) / len(r)
            for j in ci:
                pts.append(mid + (r[j] - mid) * grow)
                at_.append((i, j))
        w, faces = len(ci), []
        for a in range(len(ri) - 1):
            for b in range(w if closed else w - 1):
                c = (b + 1) % w
                faces.append([a * w + b, a * w + c, (a + 1) * w + c, (a + 1) * w + b])
        if closed and w > 2:
            for end, on in ((0, caps[0]), (len(ri) - 1, caps[1])):
                if on:
                    f = [end * w + b for b in range(w)]
                    faces.append(f if end else f[::-1])
        value = lambda v, i, j: v(i, j) if callable(v) else v
        info = [(value(color, *q), value(frac, *q), value(uv, *q) if uv else (.35 * math.atan2(p.x, -p.y), p.z)) for q, p in zip(at_, pts)]
        kinds = [kind(at_[f[0]][0], at_[f[0]][1]) if callable(kind) else kind for f in faces]
        self.parts.append((pts, faces, kinds, limb, info, opt, crease))

    def tube(self, path, kind, color, limb=BODY, n=6, frac=0.0, opt=0, at=1, caps=(True, True), up=(0, 1, 0), crease=50, uv=None):
        """A pipe along points (x, y, z, radius) or (x, y, z, half width, half depth)."""
        pts, rows = [Vector(p[:3]) for p in path], []
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            u = Vector(up)
            s = u.cross(d) if abs(u.dot(d)) < .95 else Vector((1, 0, 0)).cross(d)
            s.normalize()
            o = d.cross(s)
            a, b = path[i][3], path[i][4] if len(path[i]) > 4 else path[i][3]
            rows.append([p + s * a * math.cos((j + .5) * TAU / n) + o * b * math.sin((j + .5) * TAU / n) for j in range(n)])
        self.grid(rows, kind, color, limb, frac, opt, uv, closed=True, caps=caps, at=at, crease=crease)

    def box(self, mid, size, kind, color, limb=BODY, frac=0.0, opt=0, at=1, turn=0.0, tilt=0.0, bevel=0.0):
        """turn is around z, tilt around x, in degrees."""
        w, d, h = (s / 2 for s in size)
        ct, st, cx, sx = math.cos(math.radians(turn)), math.sin(math.radians(turn)), math.cos(math.radians(tilt)), math.sin(math.radians(tilt))

        def p(x, y, z):
            y, z = y * cx - z * sx, y * sx + z * cx
            return (mid[0] + x * ct - y * st, mid[1] + x * st + y * ct, mid[2] + z)
        b = bevel
        ring = lambda q, z: [p(-w + q, -d + q, z), p(w - q, -d + q, z), p(w - q, d - q, z), p(-w + q, d - q, z)]
        self.grid([ring(b, -h), ring(0, -h + b), ring(0, h - b), ring(b, h)] if b else [ring(0, -h), ring(0, h)], kind, color, limb, frac, opt, at=at, crease=25, shrink=False)

    def ball(self, mid, size, kind, color, limb=BODY, n=8, rows=5, frac=0.0, opt=0, at=1, low=-1.0, high=1.0):
        """Part of an ellipsoid."""
        a0, a1 = math.asin(low), math.asin(high)
        out = []
        for i in range(rows):
            a = a0 + (a1 - a0) * i / (rows - 1)
            c = max(math.cos(a), .04)
            out.append([(mid[0] + size[0] * c * math.sin(j * TAU / n), mid[1] - size[1] * c * math.cos(j * TAU / n), mid[2] + size[2] * math.sin(a)) for j in range(n)])
        self.grid(out, kind, color, limb, frac, opt, at=at)

    # ---------------------------------------------------------- the body as rules

    def waist(self, z, a, grow=0.0):
        """A point on the trunk at a height, seen in a direction."""
        hw, f, b = curve(self.table, z)
        x, y = oval(a, 2.35 if z < 1.46 else 2.0)
        w = self.w if z < 1.46 else self.w + (1 - self.w) * min(1, (z - 1.46) / .08)
        d = (f if y > 0 else b) * (.45 + .55 * w)
        px, py = x * (hw * w + grow), -y * (d + grow)
        if self.woman and y > 0:
            py -= .040 * bump(z, 1.315, .062) * (bump(px, .070 * w, .052) + bump(px, -.070 * w, .052)) * y ** .5
        elif y > 0:
            py -= .010 * bump(z, 1.34, .06) * (bump(px, .08, .06) + bump(px, -.08, .06))
        return px, py

    def ring(self, z, grow=0.0, n=16, lift=None):
        out = []
        for i in range(n):
            a = i * TAU / n
            x, y = self.waist(z, a, grow)
            out.append((x, y, z + (lift(a) if lift else 0)))
        return out

    def trunk(self, z0, z1, kind=CLOTH, color=tone(1), grow=.012, n=14, rows=None, opt=0, at=0, caps=(False, False), limb=BODY, crease=50):
        """Cloth around the trunk from one height to another."""
        k = rows or max(3, round((z1 - z0) / .075) + 1)
        g = grow if callable(grow) else lambda t: grow
        zs = [z0 + (z1 - z0) * i / (k - 1) for i in range(k)]
        if self.detail == 2 and z1 > 1.47 and not rows:              # the shoulders are round
            zs = sorted([z for z in zs if z < 1.42] + [z for z in (1.425, 1.452, 1.472, 1.492, 1.508) if z0 < z < z1 - .008] + [z1])
        self.grid([self.ring(z, g((z - z0) / (z1 - z0)), n) for z in zs], kind, color, limb, opt=opt, at=at, caps=caps, crease=crease)

    def panel(self, z0, z1, a0, a1, kind, color, grow=.02, n=5, rows=6, opt=0, at=1, limb=BODY, wide=None):
        """A piece of cloth on one side of the trunk only: aprons, sashes, plates. a0 and a1 are directions in degrees, 0 is the front."""
        out = []
        for i in range(rows):
            t = i / (rows - 1)
            z = z0 + (z1 - z0) * t
            k = wide(t) if wide else 1
            out.append([(*self.waist(z, math.radians(a0 + (a1 - a0) * (.5 + (j / (n - 1) - .5) * k)), grow), z) for j in range(n)])
        self.grid(out, kind, color, limb, opt=opt, at=at, closed=False)

    def arm_at(self, s, z, grow=0.0):
        x, y, a, b = curve(ARM, z)
        return s * (self.shoulder * self.w + x * self.k ** 0), y, a * self.thick + grow, b * self.thick + grow

    def arms(self, z0=.905, z1=1.474, kind=CLOTH, color=tone(1), grow=.009, n=8, rows=9, opt=0, at=0, sides=(1, -1), flare=0.0, caps=(True, True)):
        for s in sides:
            out = []
            zs = [z0 + (z1 - z0) * i / (rows - 1) for i in range(rows)]
            if self.detail == 2 and z1 > 1.47:
                zs = [z for z in zs if z < 1.41] + [1.415, 1.440, 1.458, z1]
            for z in zs:
                x, y, a, b = self.arm_at(s, z, grow + flare * max(0, 1 - (z - z0) / .22) ** 1.5)
                out.append([(x + a * math.sin(j * TAU / n), y - b * math.cos(j * TAU / n), z) for j in range(n)])
            self.grid(out, kind, color, ARM_L if s > 0 else ARM_R, self.shoulder * self.w, opt, at=at, caps=caps)

    def arm_tube(self, s, path, kind, color, **kw):
        self.tube(path, kind, color, ARM_L if s > 0 else ARM_R, frac=self.shoulder * self.w, **kw)

    def legs(self, z0=.08, z1=.95, kind=SECOND, color=tone(1), grow=.010, n=8, rows=8, opt=0, at=0, flare=0.0, caps=(True, True), sides=(1, -1)):
        for s in sides:
            out = []
            for i in range(rows):
                z = z0 + (z1 - z0) * i / (rows - 1)
                x, y, a, b = curve(LEG, z)
                q = grow + flare * max(0, 1 - (z - z0) / .25)
                a, b = a * self.thick + q, b * self.thick + q
                x = x * (.35 + .65 * self.w)
                out.append([(s * x + a * math.sin(j * TAU / n), y - b * math.cos(j * TAU / n), z) for j in range(n)])
            self.grid(out, kind, color, LEG_L if s > 0 else LEG_R, opt=opt, at=at, caps=caps)

    def boots(self, top=.34, kind=BOOT, color=hx("1c1917"), grow=.016, heavy=1.0, sole=hx("0c0b0a"), at=0):
        """A foot with its heel, and a shaft up to a height."""
        if not self.detail:
            return self.legs(0, max(.30, top), kind, color, grow)
        if top > .10:
            self.legs(.07, top, kind, color, grow, rows=max(3, round((top - .07) / .08) + 1), at=at)
        x0 = .088 * (.35 + .65 * self.w)
        for s in (1, -1):
            limb, k, out = LEG_L if s > 0 else LEG_R, heavy * (.88 if self.woman else 1), []
            for y, z, w, h in ((.075, .030, .026, .026), (.062, .048, .036, .046), (.02, .056, .040, .056), (-.05, .044, .043, .042), (-.12, .032, .047, .030), (-.165, .026, .040, .023), (-.190, .020, .022, .014)):
                # rows go from the toe to the heel, so that the outside stays outside
                out.append([(s * (x0 + .008) + w * k * math.cos(j * TAU / 8 + TAU / 16), y * (.6 + .4 * k), max(.002, z + h * math.sin(j * TAU / 8 + TAU / 16))) for j in range(8)])
            self.grid(out, kind, lambda i, j: sole if 4 <= j % 8 <= 7 else color, limb, at=at)

    def hands(self, kind=SKIN, color=None, sigil=True, fist=False, sides=(1, -1)):
        if not self.detail:
            return
        c = color or self.skin
        k = self.thick ** .6
        for s in sides:
            x0, y0 = s * (self.shoulder * self.w + .052), -.038
            limb, f = ARM_L if s > 0 else ARM_R, self.shoulder * self.w
            P = lambda x, y, z: (x0 + s * x * k, y0 + y * k, .905 + (z - .905) * (.5 + .5 * k))
            near, skin = self.detail == 2, kind == SKIN
            palm = [(.797, .011, .037, -.001), (.808, .0145, .041, -.001), (.832, .016, .041, 0), (.862, .0165, .034, .001), (.884, .019, .028, .001), (.900, .0242, .0292, 0), (.925, .019, .024, 0)] if near else [(.795, .013, .037, .002), (.83, .016, .042, 0), (.87, .015, .036, 0), (.905, .020, .025, 0), (.925, .020, .025, 0)]
            self.grid([[P(a * math.sin(j * TAU / 10) + .001, y - b * math.cos(j * TAU / 10), z) for j in (range(10) if s > 0 else range(9, -1, -1))] for z, a, b, y in palm], kind, c, limb, f, at=0)
            tip = lambda i, j: tuple(v * w for v, w in zip(c, (1.02, .90, .88))) if skin and i < 2 else c
            if near:
                # Four fingers of three joints each, a little more bent from the first to the last, or closed around something.
                for n, (y, r, l) in enumerate(((-.0290, .0088, .074), (-.0095, .0092, .083), (.0100, .0088, .077), (.0285, .0076, .060))):
                    x, z, bend, joints = .001, .806, .10 + .07 * n, [(.001, y * .96, .822, r)]
                    joints.append((x, y, z, r * 1.06))
                    for part, turn in ((.46, 1.35 if fist else .26), (.31, 1.45 if fist else .34), (.23, .75 if fist else .26)):
                        bend += turn
                        x, z = x - math.sin(bend) * l * part, z - math.cos(bend) * l * part
                        joints.append((x, y * (.92 if fist else 1 - .10 * len(joints) / 5), z, r * (1.0 if part > .4 else .90 if part > .3 else .60)))
                    self.arm_tube(s, [(*P(*q[:3]), q[3] * k) for q in joints[::-1]], kind, tip, n=6, at=2)
                thumb = ((-.004, -.012, .884, .0125), (-.009, -.032, .858, .0142), (-.013, -.046, .834, .0108), (-.022, -.050, .812, .0098), (-.027, -.051, .797, .0060)) if not fist else ((-.004, -.012, .884, .0125), (-.010, -.034, .856, .0142), (-.020, -.042, .828, .0108), (-.034, -.034, .808, .0098), (-.040, -.022, .800, .0060))
                self.arm_tube(s, [(*P(*q[:3]), q[3] * k) for q in thumb[::-1]], kind, tip, n=6, at=2)
            elif fist:
                self.ball(P(-.018, -.004, .805), (.026 * k, .036 * k, .030 * k), kind, c, limb, 7, 4, f, at=1)
            if sigil:
                u, v = self.color % 4 / 4, self.color // 4 / 4
                z, r, o = .846, .0225 * k, .0175
                q = [P(o, r / k, z), P(o, -r / k, z), P(o + .001, -r / k, z + r * 2), P(o + .001, r / k, z + r * 2)]
                if s > 0:
                    q = [q[1], q[0], q[3], q[2]]
                self.grid([[q[0], q[1]], [q[3], q[2]]] if s > 0 else [[q[0], q[1]], [q[3], q[2]]], SIGIL, tone(1), limb, f, closed=False, at=2,
                          uv=lambda i, j: (u + .25 * j, v + .25 * (1 - i)))

    def badge(self, x, z, size=.045, grow=.03):
        """The Sigil as a pin on the breast."""
        u, v, r = self.color % 4 / 4, self.color // 4 / 4, size / 2
        a = math.asin(max(-1, min(1, x / (.17 * self.w))))
        px, py = self.waist(z, a, grow)
        self.grid([[(px - r, py, z - r), (px + r, py + .004, z - r)], [(px - r, py, z + r), (px + r, py + .004, z + r)]], SIGIL, tone(1), closed=False, at=2, uv=lambda i, j: (u + .25 * j, v + .25 * (1 - i)))

    def neck(self, z0=1.47, kind=SKIN, color=None):
        self.grid([self.ring(z, .001, 10) for z in (z0, 1.52, 1.56, 1.60, 1.63)], kind, color or self.skin, at=1, caps=(False, False))

    def collar(self, z0=1.485, high=.075, kind=CLOTH, color=tone(1), grow=.016, open_=0, lean=.010, opt=0, at=1, limb=BODY):
        """A standing collar. open_ leaves degrees free at the front."""
        n, rows = 13, []
        for z, g in ((z0, grow + (.012 if high > .03 else 0)), (z0 + high * .4, grow), (z0 + high, grow + lean), (z0 + high, grow + lean - .009), (z0 + high * .5, grow - .010)):
            t = max(1.512, min(z, 1.54))
            r = []
            for j in range(n):
                a = math.radians(open_ / 2 + (360 - open_) * j / (n - 1))
                x, y = self.waist(t, a, g)
                r.append((x, y + .006, z - (.018 * high / .075 * max(0, math.cos(a)) if z > z0 else 0)))
            rows.append(r)
        self.grid(rows, kind, color, limb, opt=opt, closed=False, at=at, all_rows=True)

    # ---------------------------------------------------------- cloth that hangs

    def skirt(self, z0, z1, wide, kind=CLOTH, color=tone(1), folds=8, deep=.10, grow=.015, open_=0, n=24, rows=7, opt=0, at=0, dip=0.0, ease=1.3, sway=1.0):
        """Hangs from z1 down to z0. wide is what it gains until the hem, open_ leaves degrees free at the front."""
        # Close up a fold needs six corners, or its hem is a saw.
        n = max(n, folds * 6) if self.detail == 2 else n
        # All layers of one dress fold in the same places, or the lower one would poke through.
        self.fold = getattr(self, "fold", None) or self.rnd.random() * 6
        out, turn = [], self.fold
        m = n + 1 if open_ else n
        for i in range(rows):
            t = 1 - i / (rows - 1)
            r = []
            for j in range(m):
                a = math.radians(open_ / 2 + (360 - open_) * j / n) if open_ else j * TAU / n
                z = z1 + (z0 - z1) * t
                x, y = self.waist(max(z, .90) if z1 < 1.2 else max(z, .93), a, grow)
                hip = curve(self.table, .90)[0] * self.w + grow
                g = wide * t ** ease * (1 + 1.5 * deep * math.cos(a * folds + turn))
                f = max(0, .90 - z) * .04
                r.append((x + math.sin(a) * (g + f), y - math.cos(a) * (g * .92 + f), z - dip * t * math.cos(a)))
                del hip
            out.append(r)
        fold = lambda i, j: .80 + .20 * math.cos((math.radians(open_ / 2 + (360 - open_) * j / n) if open_ else j * TAU / n) * folds + turn)
        shaded = lambda i, j: tuple(c * (1 + (fold(i, j) - 1) * min(1, 1.6 * (1 - i / (rows - 1)))) for c in color)
        self.grid(out, kind, shaded, SKIRT, lambda i, j: .98 * sway * (1 - i / (rows - 1)), opt, closed=not open_, at=at, caps=(False, False), crease=80)

    def cape(self, z0=.16, z1=1.47, top=.19, foot=.36, kind=CLOTH, color=tone(1), folds=5, inside=None, back=.13, opt=0, n=13, rows=9):
        out = []
        for i in range(rows):
            t = 1 - i / (rows - 1)
            r = []
            for j in range(n):
                u = j / (n - 1) * 2 - 1                              # counted against the clock, seen from behind
                w = (top + (foot - top) * t ** .8) * self.w
                lift = .035 * (1 - abs(u) ** 2) * (1 - t) ** 3
                r.append((-w * u, back + .05 * t + .06 * t * t - .10 * abs(u) ** 2.5 * (1 - t * .75) + .024 * t ** .7 * math.cos(u * math.pi * folds), z1 + (z0 - z1) * t + lift))
            out.append(r)
        # It lies over whatever is worn beneath, and falls straight from there.
        under = [(q.x, q.y, q.z) for p, _, _, limb, _, o, _ in self.parts if limb in (BODY, SKIRT) and not o for q in p if q.y > 0]
        under = np.array(under) if under else np.zeros((1, 3))
        reach = [0.0] * n
        for r in out[::-1]:
            for j, (x, y, z) in enumerate(r):
                near = under[(np.abs(under[:, 2] - z) < .10) & (np.abs(under[:, 0] - x) < .075)]
                if z < z1 - .02:
                    reach[j] = max(reach[j], near[:, 1].max() + .014 if len(near) else 0)
            soft = [max(reach[max(0, j - 1):j + 2]) * .5 + reach[j] * .5 for j in range(n)]
            for j, (x, y, z) in enumerate(r):
                r[j] = (x, max(y, soft[j] + .012 * (1 + math.cos((j / (n - 1) * 2 - 1) * math.pi * folds)) * min(1, (z1 - z) * 2)), z)
        shaded = lambda i, j: tuple(c * (.80 + .20 * math.cos(((n - 1 - j) / (n - 1) * 2 - 1) * math.pi * folds) * (1 - i / (rows - 1)) ** .7) for c in color)
        self.grid([r[::-1] for r in out], kind, shaded, CAPE, lambda i, j: .98 * (1 - i / (rows - 1)), opt, closed=False, at=0, crease=80)

    # ---------------------------------------------------------- the head

    def skull(self, a, h, grow=0.0):
        """A point of the head: the direction from the middle, the height above the eyes."""
        f, b, w = curve(SKULL, h)
        x, y = oval(a, 2.0 if h > -.05 else 2.0 - .25 * min(1, (-.05 - h) / .06))
        lady = self.woman
        if lady:
            w *= .955 - .07 * bump(h, -.08, .035)
            f -= .003 * bump(h, -.10, .03)
        px, py = x * w, (f if y > 0 else b) * y
        if y > 0:
            q = abs(px)
            nose = curve([(-.050, 0), (-.041, .012), (-.033, .0225), (-.022, .0185), (-.004, .0095), (.010, .004), (.024, 0)], h)[0]
            py += nose * (.86 if lady else 1.06) * bump(q, 0, .0125 if h > -.03 else .0145)
            py -= .0105 * bump(q, .031, .0145) * bump(h, 0, .0115)
            py += (.0015 if lady else .0040) * bump(h, .019, .008) * bump(q, .026, .020)
            py += .0045 * bump(h, -.026, .018) * bump(q, .046, .016)
            py += .0050 * bump(h, -.060, .0095) * bump(q, 0, .020) - .0030 * bump(h, -.076, .006) * bump(q, 0, .018)
            py += .0030 * bump(h, -.096, .010) * bump(q, 0, .018)
        l = math.hypot(px, py) or 1
        s = self.head_size
        return px * (s + grow / l), -py * (s + grow / l) - .012, EYES - .10 * (1 - s) * 0 + (EYES - 1.585) * (s - 1) + h * s

    def face(self, ears=True, kind=FACE):
        """The head with its face. Eyes, brows and mouth are painted by the shader, their hollows are here."""
        cols = [0, 7.5, 15, 24, 35, 49, 67, 92, 122, 152, 180]
        cols = cols + [360 - c for c in cols[-2:0:-1]]
        hs = [-.120, -.110, -.094, -.076, -.060, -.046, -.034, -.020, -.006, .008, .022, .044, .072, .094, .108, .112]
        if self.detail == 1:
            cols, hs = [0, 14, 42, 85, 135, 180, 225, 275, 318, 346], [-.120, -.095, -.060, -.034, 0, .022, .070, .104]
        elif self.detail == 0:
            cols, hs = [45, 135, 225, 315], [-.115, .02, .108]
        rows = [[self.skull(math.radians(c), h) for c in cols] for h in hs]
        s, up = self.head_size, EYES + (EYES - 1.585) * (self.head_size - 1)
        eye = (self.color + .5) / 16
        self.grid(rows, kind, self.skin, HEAD, eye, uv=lambda i, j: (rows[i][j][0] / s if abs(rows[i][j][1] + .012) > .0 and rows[i][j][1] < .0 else .2, (rows[i][j][2] - up) / s), at=0, shrink=False, crease=70)
        if ears:
            for q in (1, -1):
                x, y, z = self.skull(math.radians(92 * q), -.012)
                self.ball((x + q * .004, y + .004, z), (.010 * s, .017 * s, .029 * s), SKIN, tuple(c * .92 for c in self.skin), HEAD, 6, 5, eye, at=2)

    def shell(self, low, thick=.012, kind=HAIR, color=None, n=24, rows=7, opt=0, at=0, top=0.0, rough=0.0, edge=True, limb=HEAD, a0=0.0):
        """Something that covers the head like hair or a cap. low(direction in degrees, 0 to 180 from the front) is where it ends, thick may depend on it too."""
        c = color or self.hair
        rnd, out = random.Random(self.name + str(opt)), []
        eye = (self.color + .5) / 16
        n = n if self.detail == 2 else 16
        ang = [i * 360 / n + a0 for i in range(n)]
        side = lambda a: min(a % 360, 360 - a % 360)
        wob = [rnd.uniform(-1, 1) for _ in ang]
        t_ = thick if callable(thick) else lambda a: thick
        s = self.head_size
        rows = rows if self.detail == 2 else 4 if self.detail == 1 else 2
        for i in range(rows):
            t = i / (rows - 1)
            r = []
            for a, q in zip(ang, wob):
                b = low(side(a))
                h = b + (.112 - b) * math.sin(t * math.pi / 2) ** 1.0
                g = t_(side(a)) * min(1, .55 + t * 1.6) * (1 + rough * q * (1 - t * .5))
                x, y, z = self.skull(math.radians(a), h, g)
                r.append((x, y, z + (top + t_(side(a)) * .9) * t ** 2 + (rough * q * .012 if i == 0 else 0)))
            out.append(r)
        if edge and self.detail == 2:
            out.insert(0, [self.skull(math.radians(a), low(side(a)) + .008, -.003) for a in ang])
        self.grid(out, kind, c if callable(c) else (lambda i, j: tuple(v * (.72 + .28 * (i / rows)) for v in c)) if kind == HAIR else c, limb, eye, opt, at=at, caps=(False, True), crease=75, all_rows=self.detail < 2,
                  uv=(lambda i, j: (.35 * math.radians(side(ang[j])), out[i][j][2])) if kind == HAIR else None)

    def strands(self, path, kind=HAIR, color=None, opt=0, n=6, at=1, knots=0, limb=HEAD):
        """A tail or a braid: points (x, y, z, half width, half depth) from the top down. knots makes it swell like a braid."""
        c, eye = color or self.hair, (self.color + .5) / 16
        if knots and self.detail == 2:
            out, l = [], len(path) - 1
            for i in range(knots * 2 + 1):
                t = i / (knots * 2) * l
                k = min(int(t), l - 1)
                p = [a + (b - a) * (t - k) for a, b in zip(path[k], path[k + 1])]
                g = 1.12 if i % 2 else .78
                out.append((*p[:3], p[3] * g, p[4] * g))
            path = out
        elif self.detail == 2:
            # Loose hair falls in a smooth line, swells a little on its way, and ends in a point.
            l, n = len(path) - 1, max(n, 10)
            table = [(i, *p) for i, p in enumerate(path)]
            path = [curve(table, i / 3) for i in range(l * 3 + 1)]
            x, y, z, a, b = path[-1]
            path += [(x, y - .004, z - .018, a * .55, b * .55), (x, y - .010, z - .034, .001, .001)]
        s = self.head_size
        up = EYES
        q = [(x * s, y * s, up + (up - 1.585) * (s - 1) + (z - up) * s, a, b) for x, y, z, a, b in path]
        shade = [.74 + .26 * self.rnd.random() for _ in range(n)]
        self.tube(q[::-1], kind, lambda i, j: tuple(v * shade[j % n] for v in c), limb, n, eye, opt, at, uv=lambda i, j: (max(.1, 3.2 * path[0][3]) * abs(2 * j / n - 1) + path[0][0], q[len(q) - 1 - i][2]))

    # ---------------------------------------------------------- out

    def count(self):
        return sum(len(f) - 2 for p in self.seen() for f in p[1])

    def seen(self):
        """The parts without the faces that lie under others and never come to light. An arm moves on its own, so it hides nothing of the rest and the rest hides nothing of it: a bracer beside the hip had a hole that was seen as soon as the arm went up."""
        if self.shown is not None:
            return self.shown
        own = lambda limb: limb if limb in (ARM_L, ARM_R) else BODY
        lies = {}
        for p, faces, _, limb, _, opt, _ in self.parts:
            if opt == 0 and limb not in (CAPE, RIFLE, ITEM, SKIRT):
                tp, tq = lies.setdefault(own(limb), ([], []))
                tq += [[i + len(tp) for i in f] for f in faces]
                tp += p
        trees = {k: BVHTree.FromPolygons(*v) for k, v in lies.items()}
        rays = [Vector((math.sqrt(1 - z * z) * math.cos(i * 2.39996), math.sqrt(1 - z * z) * math.sin(i * 2.39996), z)) for i in range(40) for z in [(i + .5) / 20 - 1]]
        self.shown = []
        for p, faces, kinds, limb, info, opt, bend in self.parts:
            tree, keep = trees.get(own(limb)), []
            for k, f in enumerate(faces):
                q = [p[i] for i in f]
                mid = sum(q, Vector((0, 0, 0))) / len(q)
                m = Vector((0, 0, 0))
                for i in range(1, len(q) - 1):
                    m += (q[i] - q[0]).cross(q[i + 1] - q[0])
                if m.length < 1e-10:
                    continue
                m.normalize()
                if tree is None or limb in (CAPE, RIFLE, ITEM, SKIRT) or any(tree.ray_cast(s + m * .003, r)[0] is None for s in [mid] + [mid.lerp(c, .85) for c in q] for r in rays if r.dot(m) > .05):
                    keep.append(k)
            if keep:
                self.shown.append((p, [faces[k] for k in keep], [kinds[k] for k in keep], limb, info, opt, bend))
        return self.shown

    def build(self):
        """Makes the Blender object, with the shade of corners worked out by rays."""
        k = self.k
        pts, polys, C, U, V, crease = [], [], [], [], [], []
        base = 0
        tree = None
        if self.detail:
            tp, tq = [], []
            for p, faces, kinds, limb, _, opt, _ in self.parts:
                if opt or limb in (CAPE, RIFLE, ITEM, ARM_L, ARM_R):
                    continue
                tq += [[i + len(tp) for i in f] for f in faces]
                tp += p
            tree = BVHTree.FromPolygons(tp, tq)
        rays = [Vector((math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u))) for u, a in (((i + .5) / 24, i * 2.39996) for i in range(24))]
        for p, faces, kinds, limb, info, opt, bend in self.seen():
            nor = [Vector((0, 0, 0)) for _ in p]
            for f in faces:
                m = Vector((0, 0, 0))
                for i in range(1, len(f) - 1):
                    m += (p[f[i]] - p[f[0]]).cross(p[f[i + 1]] - p[f[0]])
                for i in f:
                    nor[i] += m
            shade = []
            for q, m in zip(p, nor):
                if tree is None or m.length < 1e-12:
                    shade.append(1.0)
                    continue
                m = m.normalized()
                t = m.cross(Vector((0, 0, 1)) if abs(m.z) < .9 else Vector((1, 0, 0))).normalized()
                b, lost = m.cross(t), 0.0
                for r in rays:
                    hit = tree.ray_cast(q + m * .006, t * r.x + b * r.y + m * r.z, .22)
                    if hit[0] is not None:
                        lost += 1 - hit[3] / .22
                shade.append(max(.30, 1 - lost / len(rays) * 1.25) if limb != CAPE else max(.55, 1 - lost / len(rays)))
            for f, kind in zip(faces, kinds):
                polys.append([base + i for i in f])
                crease.append(bend)
                for i in f:
                    color, frac, uv = info[i]
                    # the farther versions have no hollows, so they stay a little darker as a whole
                    sh = shade[i] if self.detail else .86
                    C.append((*(min(1, max(0, v * sh)) ** .5 for v in color), (kind + .5) / 16))
                    U.append((uv[0], 1 - uv[1]))                       # the export turns v around
                    V.append((limb + min(.99, max(0, frac)), 1 - (k + 2 * (opt if self.detail else 0))))
            pts += [q * k for q in p]
            base += len(p)
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(p) for p in pts], [], polys)
        me.materials.append(bpy.data.materials.get("figure") or bpy.data.materials.new("figure"))
        a, b = me.uv_layers.new(name="UVMap"), me.uv_layers.new(name="UV2")
        col = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        a.data.foreach_set("uv", np.array(U, dtype=np.float32).ravel())
        b.data.foreach_set("uv", np.array(V, dtype=np.float32).ravel())
        col.data.foreach_set("color", np.array(C, dtype=np.float32).ravel())
        me.polygons.foreach_set("use_smooth", [True] * len(polys))
        bm = bmesh.new()
        bm.from_mesh(me)
        bm.faces.ensure_lookup_table()
        for e in bm.edges:
            if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(crease[e.link_faces[0].index]):
                e.smooth = False
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0002)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
        bm.to_mesh(me)
        bm.free()
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob
