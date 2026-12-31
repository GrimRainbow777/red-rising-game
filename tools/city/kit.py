"""The workbench for the city models: shapes that already carry their surface, light mask and owner mask.

A Model collects faces in meters, x to the right, y to the back, z up; the front looks to -y, which becomes +Z in Godot.
Every face names a layer of layers.py. UV = place on the layer in tiles, UV2.x = number of the layer, UV2.y = free number.
Cloth carries its width over its height in place of the layer.
Color: R shade in corners (baked here), G dirt, B glow of its own, A part in the color of the owner.
"""
import math
import os
import random
from contextlib import contextmanager

import bpy  # first: it brings bmesh and mathutils
import bmesh
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

from layers import INDEX, LAYERS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "assets", "city")
TAU = math.pi * 2


# ---------------------------------------------------------------- outlines, counter-clockwise from above

def rect(w, d, x=0, y=0):
    return [(x - w / 2, y - d / 2), (x + w / 2, y - d / 2), (x + w / 2, y + d / 2), (x - w / 2, y + d / 2)]


def cut(w, d, c, x=0, y=0):
    """A rectangle with cut corners."""
    a, b = w / 2, d / 2
    p = [(-a + c, -b), (a - c, -b), (a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c), (-a, -b + c)]
    return [(x + i, y + j) for i, j in p]


def ngon(r, n, turn=0.0, x=0, y=0, ry=None):
    ry = r if ry is None else ry
    return [(x + r * math.cos(turn + i * TAU / n), y + ry * math.sin(turn + i * TAU / n)) for i in range(n)]


def cross(w, d, k):
    """A plus shape. k is the size of the corners that are cut out."""
    a, b = w / 2, d / 2
    return [(-a + k, -b), (a - k, -b), (a - k, -b + k), (a, -b + k), (a, b - k), (a - k, b - k), (a - k, b), (-a + k, b),
            (-a + k, b - k), (-a, b - k), (-a, -b + k), (-a + k, -b + k)]


def grow(o, by):
    """Moves every edge of an outline outward."""
    n, out = len(o), []
    for i in range(n):
        a, b, c = Vector(o[i - 1]), Vector(o[i]), Vector(o[(i + 1) % n])
        u, v = (b - a).normalized(), (c - b).normalized()
        nu, nv = Vector((u.y, -u.x)), Vector((v.y, -v.x))
        k = nu + nv
        k = k / max(k.length_squared / 2, .25) if k.length > 1e-6 else nu
        out.append((b.x + k.x * by, b.y + k.y * by))
    return out


def scaled(o, k, ky=None):
    return [(x * k, y * (k if ky is None else ky)) for x, y in o]


class Model:
    def __init__(self, name, far=False, ao=14.0, ground=True):
        self.name, self.far, self.ao, self.ground = name, far, ao, ground
        self.faces = []                     # (points, uvs, layer, extra, own, dirt, glow, smooth, mat)
        self.m = Matrix.Identity(4)
        self.layer, self.own, self.dirt, self.glow, self.smooth, self.mat, self.extra = "marble", 0.0, 0.0, 0.0, False, "wall", 0.0
        self.rnd = random.Random(name)

    # ---------------------------------------------------------- state

    @contextmanager
    def at(self, x=0, y=0, z=0, turn=0.0, s=1.0, tilt=0.0, roll=0.0):
        old = self.m
        k = s if isinstance(s, tuple) else (s, s, s)
        self.m = old @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.radians(tilt), 4, "X") \
            @ Matrix.Rotation(math.radians(roll), 4, "Y") @ Matrix.Diagonal((*k, 1))
        yield self
        self.m = old

    @contextmanager
    def on(self, layer=None, own=None, dirt=None, glow=None, smooth=None, mat=None, extra=None):
        old = (self.layer, self.own, self.dirt, self.glow, self.smooth, self.mat, self.extra)
        for k, v in dict(layer=layer, own=own, dirt=dirt, glow=glow, smooth=smooth, mat=mat, extra=extra).items():
            if v is not None:
                setattr(self, k, v)
        yield self
        self.layer, self.own, self.dirt, self.glow, self.smooth, self.mat, self.extra = old

    # ---------------------------------------------------------- faces

    def face(self, pts, uvs=None, layer=None):
        """Any flat polygon, counter-clockwise from outside. Without uvs the layer is laid on in meters."""
        layer = layer or self.layer
        p = [self.m @ Vector(q) for q in pts]
        if self.m.determinant() < 0:
            p.reverse()
            uvs = uvs and uvs[::-1]
        if uvs is None:
            n = Vector((0, 0, 0))
            for i in range(1, len(p) - 1):
                n += (p[i] - p[0]).cross(p[i + 1] - p[0])
            if n.length < 1e-9:
                return
            n.normalize()
            w, h = LAYERS[layer][:2]
            if abs(n.z) > .85:
                uvs = [(q.x / w, q.y / h) for q in p]
            else:
                t = Vector((-n.y, n.x, 0)).normalized()
                up = n.cross(t)
                uvs = [(q.dot(t) / w, q.dot(up) / h) for q in p]
        self.faces.append((p, uvs, INDEX[layer], self.extra, self.own, self.dirt, self.glow, self.smooth, self.mat))

    def quad(self, a, b, c, d, uvs=None, layer=None):
        self.face([a, b, c, d], uvs, layer)

    def ring(self, lo, hi, layer=None, fit=False, u0=0.0, v0=0.0, open_=False):
        """Walls between two outlines of (x, y, z) with the same number of points. fit puts whole windows on each side."""
        layer = layer or self.layer
        w, h, cols, rows, _ = LAYERS[layer]
        n, u = len(lo), u0
        for i in range(n - 1 if open_ else n):
            j = (i + 1) % n
            a, b, c, d = lo[i], lo[j], hi[j], hi[i]
            la, lb = math.dist(a, b), math.dist(d, c)
            wide, tall = max(la, lb), (math.dist(a, d) + math.dist(b, c)) / 2
            if wide < 1e-4 or tall < 1e-4:
                continue
            if fit and cols:
                k = max(1, round(wide / (w / cols))) / cols if wide > w / cols * .55 else 0
                t = max(1, round(tall / (h / rows))) / rows
            else:
                k, t = wide / w, tall / h
            if fit and cols and k == 0:       # too narrow for a window: the wall between two windows
                e = .02 / cols
                uv = [(u - e, v0), (u + e, v0), (u + e, v0 + t), (u - e, v0 + t)]
            else:
                s = (1 - lb / wide) / 2 * k if not (fit and cols) else 0
                s0 = (1 - la / wide) / 2 * k if not (fit and cols) else 0
                uv = [(u + s0, v0), (u + k - s0, v0), (u + k - s, v0 + t), (u + s, v0 + t)]
                u += k
            if la < 1e-4:
                self.face([a, c, d], [uv[0], uv[2], uv[3]], layer)
            elif lb < 1e-4:
                self.face([a, b, d], [uv[0], uv[1], uv[3]], layer)
            else:
                self.face([a, b, c, d], uv, layer)

    def loft(self, sections, layer=None, fit=False, cap=None, base=False):
        """Walls through several (outline, z), closed on top with the layer cap."""
        for (o0, z0), (o1, z1) in zip(sections, sections[1:]):
            self.ring([(x, y, z0) for x, y in o0], [(x, y, z1) for x, y in o1], layer, fit)
        if cap:
            o, z = sections[-1]
            self.face([(x, y, z) for x, y in o], None, cap)
        if base:
            o, z = sections[0]
            self.face([(x, y, z) for x, y in o[::-1]], None, cap or layer)

    def prism(self, o, z0, z1, layer=None, fit=False, cap="roof", bevel=0.0, base=False):
        """An upright block. bevel breaks the edge at the top so that it catches light."""
        if bevel and not self.far:
            self.loft([(o, z0), (o, z1 - bevel)], layer, fit, base=base)
            with self.on(extra=self.extra):
                self.loft([(o, z1 - bevel), (grow(o, -bevel), z1)], layer if not LAYERS[layer or self.layer][2] else "concrete", False, cap)
        else:
            self.loft([(o, z0), (o, z1)], layer, fit, cap, base)

    def box(self, w, d, h, x=0, y=0, z=0, layer=None, cap=None, bevel=0.0, fit=False, base=False):
        self.prism(rect(w, d, x, y), z, z + h, layer, fit, cap or layer or self.layer, bevel, base)

    def ledge(self, o, z, out=.5, h=.6, layer="marble", cap=None):
        """A cornice around a building: out, up, and back in."""
        if self.far:
            return
        p, q = grow(o, out * .55), grow(o, out)
        self.loft([(o, z), (p, z + h * .35), (q, z + h * .5), (q, z + h), (grow(o, -.02), z + h)], layer)
        if cap:
            self.face([(x, y, z + h) for x, y in o], None, cap)

    def parapet(self, o, z, h=1.0, t=.4, layer="concrete"):
        if self.far:
            return
        i = grow(o, -t)
        self.loft([(o, z), (o, z + h), (i, z + h), (i, z + .02)], layer)

    def lathe(self, profile, n=12, layer=None, x=0, y=0, turn=0.0, smooth=True, sweep=1.0, cap=None):
        """Turns a profile of (radius, z), from the bottom up, around an upright axis."""
        layer = layer or self.layer
        w, h = LAYERS[layer][:2]
        n = max(5, int(n * .5)) if self.far and sweep == 1.0 else n
        big = max(r for r, _ in profile)
        turns = max(1, round(TAU * big * sweep / w))
        v = 0.0
        with self.on(smooth=smooth):
            for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
                dv = math.hypot(r1 - r0, z1 - z0) / h
                for i in range(n):
                    a, b = turn + i * TAU * sweep / n, turn + (i + 1) * TAU * sweep / n
                    ca, sa, cb, sb = math.cos(a), math.sin(a), math.cos(b), math.sin(b)
                    u, t = i / n * turns, (i + 1) / n * turns
                    p = [(x + r0 * ca, y + r0 * sa, z0), (x + r0 * cb, y + r0 * sb, z0), (x + r1 * cb, y + r1 * sb, z1), (x + r1 * ca, y + r1 * sa, z1)]
                    q = [(u, v), (t, v), (t, v + dv), (u, v + dv)]
                    if r0 < 1e-4:
                        p, q = p[1:], q[1:]
                    elif r1 < 1e-4:
                        p, q = p[:3], q[:3]
                    self.face(p, q, layer)
                v += dv
            if cap:
                r, z = profile[-1]
                self.face([(x + r * math.cos(turn + i * TAU / n), y + r * math.sin(turn + i * TAU / n), z) for i in range(n)], None, cap)

    def dome(self, r, h, z=0, n=24, rings=6, layer="gold", x=0, y=0, ribs=0, rib="gold", top=0.0):
        """Part of an ellipsoid. top leaves a hole of that radius for a lantern."""
        rings = max(3, rings // 2) if self.far else rings
        end = math.acos(min(1, top / r)) if top else math.pi / 2
        self.lathe([(max(0, r * math.cos(i / rings * end)), z + h * math.sin(i / rings * end)) for i in range(rings + 1)], n, layer, x, y)
        if ribs and not self.far:
            for k in range(ribs):
                a = math.degrees(k * TAU / ribs)
                path = [(r * 1.012 * math.cos(i / rings * end), 0, z + h * 1.012 * math.sin(i / rings * end)) for i in range(rings + 1)]
                with self.at(x, y, 0, a):
                    self.strip(path, r * .028, r * .022, rib)

    def strip(self, path, wide, high, layer):
        """A flat bar along a path in the xz plane, raised to its outer side: ribs of domes and arches."""
        for (x0, _, z0), (x1, _, z1) in zip(path, path[1:]):
            t = Vector((x1 - x0, 0, z1 - z0)).normalized()
            o = Vector((t.z, 0, -t.x)) * high
            a, b = Vector((x0, 0, z0)), Vector((x1, 0, z1))
            s = Vector((0, wide / 2, 0))
            self.quad(a + o - s, a + o + s, b + o + s, b + o - s, None, layer)
            self.quad(a - s, a + o - s, b + o - s, b - s, None, layer)
            self.quad(a + o + s, a + s, b + s, b + o + s, None, layer)

    def tube(self, path, r, n=6, layer=None, r1=None, caps=False):
        """A pipe through points. r1 is the radius at the end."""
        layer = layer or self.layer
        w, h = LAYERS[layer][:2]
        n = 4 if self.far else n
        pts = [Vector(p) for p in path]
        r1 = r if r1 is None else r1
        rings, v, vs = [], 0.0, []
        up = Vector((0, 0, 1))
        for i, p in enumerate(pts):
            a = (p - pts[i - 1]).normalized() if i else None
            b = (pts[i + 1] - p).normalized() if i + 1 < len(pts) else None
            t = ((a or b) + (b or a)).normalized()
            side = t.cross(up if abs(t.z) < .95 else Vector((0, 1, 0))).normalized()
            o = side.cross(t)
            k = 1 / max(.5, t.dot(a or b))
            q = r + (r1 - r) * i / (len(pts) - 1)
            rings.append([p + (side * math.cos(j * TAU / n) * k + o * math.sin(j * TAU / n)) * q for j in range(n)])
            v += (p - pts[i - 1]).length / h if i else 0
            vs.append(v)
        nu = max(1, round(TAU * r / w * 2)) / 2
        with self.on(smooth=n > 4):
            for i in range(len(rings) - 1):
                for j in range(n):
                    k = (j + 1) % n
                    self.face([rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k]],
                              [((j + 1) / n * nu, vs[i]), (j / n * nu, vs[i]), (j / n * nu, vs[i + 1]), ((j + 1) / n * nu, vs[i + 1])], layer)
        if caps:
            self.face(rings[0], None, layer)
            self.face(rings[-1][::-1], None, layer)

    def beam(self, a, b, t=.3, layer=None, t2=None):
        """A square bar from a to b."""
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        s = d.cross(Vector((0, 0, 1)) if abs(d.z) < .95 else Vector((0, 1, 0))).normalized() * t / 2
        o = s.cross(d).normalized() * (t2 or t) / 2
        p = [a - s - o, a + s - o, a + s + o, a - s + o]
        q = [i + (b - a) for i in p]
        for i in range(4):
            j = (i + 1) % 4
            self.quad(p[j], p[i], q[i], q[j], None, layer)
        self.quad(*p, None, layer)
        self.quad(*q[::-1], None, layer)

    def truss(self, a, b, wide, n, t=.25, layer="rust"):
        """A square lattice mast from a to b with n fields."""
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        s = d.cross(Vector((0, 0, 1)) if abs(d.z) < .95 else Vector((0, 1, 0))).normalized() * wide / 2
        o = s.cross(d).normalized() * wide / 2
        c = [-s - o, s - o, s + o, -s + o]
        for k in c:
            self.beam(a + k, b + k, t * 1.3, layer)
        if self.far:
            return
        for i in range(n):
            p, q = a.lerp(b, i / n), a.lerp(b, (i + 1) / n)
            for j in range(4):
                k = (j + 1) % 4
                e, f = (j, k) if i % 2 else (k, j)
                self.beam(p + c[e], q + c[f], t * .8, layer)

    # ---------------------------------------------------------- architecture

    def column(self, h, r, x=0, y=0, z=0, n=10, layer="marble", trim="marble"):
        if self.far:
            self.lathe([(r, z), (r * .85, z + h)], 6, layer, x, y)
            return
        self.box(r * 2.7, r * 2.7, h * .03, x, y, z, trim)
        self.lathe([(r * 1.25, z + h * .03), (r * 1.25, z + h * .05), (r, z + h * .07), (r * .98, z + h * .35), (r * .84, z + h * .90),
                    (r * 1.0, z + h * .915), (r * 1.25, z + h * .965)], n, layer, x, y)
        self.box(r * 2.7, r * 2.7, h * .035, x, y, z + h * .965, trim)

    def stairs(self, w, rise, run, n, x=0, y=0, z=0, layer="marble"):
        """Goes up from y to y + run."""
        n = max(1, n // 4) if self.far else n
        a, b = rise / n, run / n
        for i in range(n):
            y0 = y + i * b
            self.quad((x - w / 2, y0, z + i * a), (x + w / 2, y0, z + i * a), (x + w / 2, y0, z + (i + 1) * a), (x - w / 2, y0, z + (i + 1) * a), None, layer)
            self.quad((x - w / 2, y0, z + (i + 1) * a), (x + w / 2, y0, z + (i + 1) * a), (x + w / 2, y0 + b, z + (i + 1) * a), (x - w / 2, y0 + b, z + (i + 1) * a), None, layer)
        for s in (-1, 1):
            p = [(x + s * w / 2, y, z), (x + s * w / 2, y + run, z), (x + s * w / 2, y + run, z + rise)]
            self.face(p if s > 0 else p[::-1], None, layer)

    def arcade(self, w, h, bays, depth=1.2, pier=.28, x=0, y=0, z=0, layer="marble", seg=8, back=None, spring=.62, key="gold"):
        """A wall with round arches, front at y. back closes the openings with that layer at the full depth."""
        seg = 4 if self.far else seg
        b = w / bays
        r = b * (1 - pier) / 2
        zs = min(h * spring, h - r - .05 * h)
        for i in range(bays):
            cx = x - w / 2 + (i + .5) * b
            x0, x1 = cx - b / 2, cx + b / 2
            for s, d in ((0, 1), (depth, -1)):
                if d < 0 and back:
                    continue
                f = lambda *p: self.face([(q[0], y + s, z + q[1]) for q in (p if d > 0 else p[::-1])], None, layer)
                f((x0, 0), (cx - r, 0), (cx - r, zs), (x0, zs))
                f((cx + r, 0), (x1, 0), (x1, zs), (cx + r, zs))
                f((x0, zs), (cx - r, zs), (cx - r, h), (x0, h))
                f((cx + r, zs), (x1, zs), (x1, h), (cx + r, h))
                for k in range(seg):
                    a0, a1 = math.pi - k * math.pi / seg, math.pi - (k + 1) * math.pi / seg
                    p0, p1 = (cx + r * math.cos(a0), zs + r * math.sin(a0)), (cx + r * math.cos(a1), zs + r * math.sin(a1))
                    f(p0, p1, (p1[0], h), (p0[0], h))
            self.quad((cx - r, y, z), (cx - r, y + depth, z), (cx - r, y + depth, z + zs), (cx - r, y, z + zs), None, layer)
            self.quad((cx + r, y + depth, z), (cx + r, y, z), (cx + r, y, z + zs), (cx + r, y + depth, z + zs), None, layer)
            with self.on(smooth=True):
                for k in range(seg):
                    a0, a1 = math.pi - k * math.pi / seg, math.pi - (k + 1) * math.pi / seg
                    p0, p1 = (cx + r * math.cos(a0), z + zs + r * math.sin(a0)), (cx + r * math.cos(a1), z + zs + r * math.sin(a1))
                    self.quad((p0[0], y, p0[1]), (p0[0], y + depth, p0[1]), (p1[0], y + depth, p1[1]), (p1[0], y, p1[1]), None, layer)
            if back:
                self.quad((cx - r, y + depth, z), (cx + r, y + depth, z), (cx + r, y + depth, z + zs + r), (cx - r, y + depth, z + zs + r),
                          [(0, 0), (.5, 0), (.5, .5), (0, .5)] if LAYERS[back][2] else None, back)
            if key and not self.far:
                self.box(r * .28, .18, r * .42, cx, y - .06, z + zs + r - .05, key)
        for s in (-1, 1):
            p = [(x + s * w / 2, y, z), (x + s * w / 2, y + depth, z), (x + s * w / 2, y + depth, z + h), (x + s * w / 2, y, z + h)]
            self.face(p if s > 0 else p[::-1], None, layer)
        self.quad((x - w / 2, y, z + h), (x + w / 2, y, z + h), (x + w / 2, y + depth, z + h), (x - w / 2, y + depth, z + h), None, layer)

    def gable(self, w, d, h, x=0, y=0, z=0, layer="tiles", front="marble", over=.5):
        """A pitched roof with its ridge along y and a pediment to the front."""
        a, b = w / 2 + over, d / 2 + over
        A, B, C, D = (x - a, y - b, z), (x + a, y - b, z), (x + a, y + b, z), (x - a, y + b, z)
        E, F = (x, y - b, z + h), (x, y + b, z + h)
        self.quad(B, C, F, E, None, layer)
        self.quad(D, A, E, F, None, layer)
        self.face([A, B, E], None, front)
        self.face([C, D, F], None, front)

    def hip(self, w, d, h, x=0, y=0, z=0, layer="tiles", over=.6):
        a, b = w / 2 + over, d / 2 + over
        r = max(0, b - a) if b > a else 0
        q = max(0, a - b) if a > b else 0
        A, B, C, D = (x - a, y - b, z), (x + a, y - b, z), (x + a, y + b, z), (x - a, y + b, z)
        E, F, G, H = (x - q, y - r, z + h), (x + q, y - r, z + h), (x + q, y + r, z + h), (x - q, y + r, z + h)
        for p in ([A, B, F, E], [B, C, G, F], [C, D, H, G], [D, A, E, H]):
            s = []
            for v in p:
                if not s or math.dist(s[-1], v) > 1e-4:
                    s.append(v)
            if math.dist(s[0], s[-1]) < 1e-4:
                s.pop()
            self.face(s, None, layer)

    def clutter(self, w, d, z, n, x=0, y=0, seed=0, poor=False, high=True):
        """Machines, ducts, tanks and masts on a flat roof."""
        r = random.Random(f"{self.name}{seed}")
        for i in range(max(1, n // 3) if self.far else n):
            k = r.random()
            px, py = x + r.uniform(-.38, .38) * w, y + r.uniform(-.38, .38) * d
            if k < .45:
                a, b, h = r.uniform(1.4, 3.2), r.uniform(1.4, 3.2), r.uniform(1, 2.2)
                self.box(a, b, h, px, py, z, "vent", "rust" if poor else "steel")
            elif k < .62:
                self.lathe([(1.1, z), (1.1, z + 2.0), (.2, z + 2.6), (0, z + 2.6)], 8, "corrugated" if poor else "steel", px, py)
            elif k < .82:
                self.tube([(px, py, z), (px, py, z + .8), (px + r.uniform(2, 5) * r.choice((-1, 1)), py, z + .8), (px, py + 2, z + .8)][:3], .28, 6, "rust" if poor else "steel")
            elif high and not self.far:
                h = r.uniform(4, 9)
                self.beam((px, py, z), (px, py, z + h), .14, "steel")
                self.beam((px - .9, py, z + h * .8), (px + .9, py, z + h * .8), .09, "steel")
                self.lights([(px, py, z + h)], .18, "lampred")

    def lights(self, pts, s=.4, layer="lamp"):
        for x, y, z in pts:
            self.lathe([(0, z - s), (s, z), (0, z + s)], 5, layer, x, y, smooth=False)

    # ---------------------------------------------------------- the life on a building

    def sign(self, w, h, x, y, z, turn=0.0, cell=None):
        """One glowing board, facing -y. cell picks one of 16 pictures."""
        c = self.rnd.randrange(16) if cell is None else cell
        with self.at(x, y, z, turn):
            self.box(w, .22, h, 0, .12, 0, "rust", base=True)
            u, v = (c % 4) / 4, (c // 4) / 4
            self.quad((-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, 0, h), (-w / 2, 0, h), [(u, v), (u + .25, v), (u + .25, v + .25), (u, v + .25)], "signs")

    def awnings(self, x0, x1, y, z, step, own=.4, out=1.7, layer="cloth"):
        """Cloth over the shop windows of a wall that faces -y."""
        n = max(1, int((x1 - x0) // step))
        for i in range(n if not self.far else 0):
            if self.rnd.random() < .72:
                a, b = x0 + (i + .12) * (x1 - x0) / n, x0 + (i + .88) * (x1 - x0) / n
                with self.on(own=1 if self.rnd.random() < own else 0):
                    p = [(a, y - out, z - .8), (b, y - out, z - .8), (b, y, z), (a, y, z)]
                    self.quad(*p, None, layer)
                    self.quad(*p[::-1], None, layer)

    def decks(self, x0, x1, y, z0, floors, step=3.75, deep=1.5, every=1, share=1.0, glass=True):
        """Neat balconies on a wall that faces -y: a slab with a rail on every floor."""
        for f in range(0, floors if not self.far else 0, every):
            if self.rnd.random() > share:
                continue
            z = z0 + f * step
            self.box(x1 - x0, deep, .28, (x0 + x1) / 2, y - deep / 2, z, "concrete", base=True)
            self.box(x1 - x0, .08, .95, (x0 + x1) / 2, y - deep + .05, z + .28, "steel" if glass else "concrete")

    def canopy(self, w, x, y, z=3.6, out=3.0):
        """A roof over the entrance, with light under it."""
        self.box(w, out, .35, x, y - out / 2, z, "steel", base=True)
        self.box(w - .5, out - .5, .06, x, y - out / 2, z - .06, "lamp", base=True)
        for s in (-1, 1) if not self.far else ():
            self.box(.25, .25, z, x + s * (w / 2 - .3), y - out + .3, 0, "steel")

    def green(self, w, d, x, y, z, n=6, edge="concrete"):
        """A bed of green on a roof or a terrace."""
        self.box(w, d, .55, x, y, z, edge, "leaf")
        for i in range(n if not self.far else 0):
            r = self.rnd.uniform(.7, 1.3)
            a, b = x + self.rnd.uniform(-.42, .42) * w, y + self.rnd.uniform(-.4, .4) * d
            self.lathe([(r * .6, z + .5), (r, z + .5 + r * .6), (r * .7, z + .5 + r * 1.3), (0, z + .5 + r * 1.7)], 6, "leaf", a, b, i)

    def spill(self, o, reach=5.0, z=.1, power=1.0, layer="lamp"):
        """Light that falls from a lit wall onto the street around it. It is only there by night."""
        with self.on(mat="glow", layer=layer, extra=power):
            q = grow(o, reach)
            for i in range(len(o)):
                j = (i + 1) % len(o)
                self.face([(*o[i], z), (*q[i], z), (*q[j], z), (*o[j], z)], [(0, 0), (0, 1), (1, 1), (1, 0)])

    def pool(self, r, x=0, y=0, z=.12, power=1.0, layer="lamp", n=14):
        """The round light of a lamp on the ground."""
        with self.on(mat="glow", layer=layer, extra=power):
            for i in range(n):
                a, b = i * TAU / n, (i + 1) * TAU / n
                self.face([(x, y, z), (x + r * math.cos(a), y + r * math.sin(a), z), (x + r * math.cos(b), y + r * math.sin(b), z)], [(0, 0), (0, 1), (1, 1)])

    def flag(self, w, h, x, y, z, turn=0.0, drop=True):
        """Cloth with the emblem. It hangs down from z (drop), or flies from a pole at x. Moves in the shader:
        COLOR.b is how far a point may swing. Its own material shows both sides."""
        nx, ny = ((2, 8) if drop else (10, 3)) if not self.far else (1, 3)
        old = (self.mat, self.layer, self.glow)
        with self.at(x, y, z, turn):
            for i in range(nx):
                for j in range(ny):
                    u0, u1, v0, v1 = i / nx, (i + 1) / nx, j / ny, (j + 1) / ny
                    for (a, b, c, d) in [(u0, u1, v0, v1)]:
                        self.mat, self.layer = "flag", "cloth"
                        P = lambda u, v: ((u - .5) * w, 0, -(1 - v) * h) if drop else (u * w, 0, (v - 1) * h)
                        self.glow = -1.0            # marks cloth: the swing comes from the uv when the model is written
                        self.extra = 1.0 if drop else 0.0
                        self.face([P(a, c), P(b, c), P(b, d), P(a, d)], [(a, c), (b, c), (b, d), (a, d)])
        self.mat, self.layer, self.glow = old
        self.extra = 0.0
        self.faces = [(f[0], f[1], w / h, *f[3:]) if f[8] == "flag" and f[2] == INDEX["cloth"] else f for f in self.faces]

    def leaves(self, cards):
        """Foliage cards: (center, width, height, turn, tilt, picture 0..3)."""
        with self.on(mat="leaf", layer="leaf"):
            for (x, y, z), w, h, turn, tilt, k in cards:
                with self.at(x, y, z, turn, tilt=tilt):
                    u, v = (k % 2) * .5, (k // 2) * .5
                    self.quad((-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2),
                              [(u, v), (u + .5, v), (u + .5, v + .5), (u, v + .5)])

    def tuft(self, at, normal, w, h, see, k, hang=False):
        """One spray of a full crown: a small card that town_leaf.gdshader turns to the eye, so nobody ever sees it from the side. The light falls on it as on the crown at its place (normal).
        see: how much of the sky it gets, more than 0 and at most 1. hang: a bough that points out and down. The slope travels in the color, the way from each corner to the middle in the normal and in UV2.x, see build."""
        n = Vector(normal).normalized()
        x, y, z = n.x, n.z, -n.y                                         # as Godot sees it
        s = abs(x) + abs(y) + abs(z)
        a, b = x / s, z / s
        if y < 0:
            a, b = (1 - abs(b)) * (1 if a >= 0 else -1), (1 - abs(a)) * (1 if b >= 0 else -1)
        v = Vector((-n.x * n.z, -n.y * n.z, 1 - n.z * n.z)) if abs(n.z) < .95 else Vector((0, 1, 0))
        v = v.normalized()
        u = v.cross(n).normalized()
        c, i, j, e = Vector(at), (k % 2) * .5, (k // 2) * .5, .003       # a hair inside its picture, so the shader knows which corner is which
        with self.on(mat="leaf", layer="leaf", dirt=a * .5 + .5, glow=b * .5 + .5, own=len(self.faces) * .61803 % 1, extra=max(.03, min(1, see)) + (1 if hang else 0)):
            self.quad(c - u * w / 2 - v * h / 2, c + u * w / 2 - v * h / 2, c + u * w / 2 + v * h / 2, c - u * w / 2 + v * h / 2, [(i + e, j + e), (i + .5 - e, j + e), (i + .5 - e, j + .5 - e), (i + e, j + .5 - e)])

    def crown(self, lobes, seed, each=46, size=1.35, color=0, z0=None):
        """A full, soft crown: clouds of leaves (center, radius, height) covered with sprays. Further away it gets by with fewer and larger ones."""
        q = random.Random(seed)
        each, size = (each, size) if not self.far else (max(9, round(each * .30)), size * 1.62) if self.far == "mid" else (max(5, round(each * .13)), size * 2.25)
        mid = sum((Vector(c) for c, _, _ in lobes), Vector((0, 0, 0))) / len(lobes)
        low = min(c[2] - h for c, _, h in lobes) if z0 is None else z0
        high = max(c[2] + h for c, _, h in lobes)
        for l, (c, r, h) in enumerate(lobes):
            c = Vector(c)
            for i in range(each):
                z = 1 - (i + .5) / each * 1.88
                a = i * 2.39996 + l
                n = Vector((math.sqrt(max(0, 1 - z * z)) * math.cos(a), math.sqrt(max(0, 1 - z * z)) * math.sin(a), z))
                p = c + Vector((n.x * r, n.y * r, n.z * h)) * q.uniform(.72, 1.0)
                if any(o != l and ((p.x - d[0]) / s) ** 2 + ((p.y - d[1]) / s) ** 2 + ((p.z - d[2]) / t) ** 2 < .42 for o, (d, s, t) in enumerate(lobes)):
                    continue
                see = (.26 + .74 * ((p.z - low) / (high - low)) ** .8) * (.60 + .40 * max(n.z, -.6))
                k = q.uniform(.80, 1.2) * size
                self.tuft(p, n * .75 + (p - mid).normalized() * .6 + Vector((0, 0, .15)), k, k, see, color + q.randrange(2))
            for i in range(5 if not self.far else 1 if self.far == "mid" else 0):     # the dark inside, so that nobody looks through
                n = Vector((q.uniform(-1, 1), q.uniform(-1, 1), q.uniform(-.7, .7)))
                self.tuft(c + Vector((n.x * r, n.y * r, n.z * h)) * .40, n + Vector((0, 0, .4)), size * 1.5, size * 1.5, q.uniform(.08, .16), color + q.randrange(2))

    def glass_dome(self, r, h, z=0, n=24, rings=6, x=0, y=0, frame="gold", ribs=12, hoops=2):
        """Clear glass on a frame."""
        with self.on(mat="glass", layer="steel"):
            self.dome(r, h, z, n, rings, "steel", x, y)
        if self.far:
            ribs, hoops = ribs // 2, 1
        for k in range(ribs):
            with self.at(x, y, 0, k * 360 / ribs):
                self.strip([(r * math.cos(i / 8 * math.pi / 2), 0, z + h * math.sin(i / 8 * math.pi / 2)) for i in range(9)], r * .03, r * .02, frame)
        for k in range(1, hoops + 1):
            a = k / (hoops + 1) * math.pi / 2
            q, zz = r * math.cos(a), z + h * math.sin(a)
            self.lathe([(q * 1.003, zz - r * .014), (q * 1.02, zz), (q * .99, zz + r * .014)], n, frame, x, y, smooth=False)

    # ---------------------------------------------------------- out

    def count(self):
        return sum(len(f[0]) - 2 for f in self.faces)

    def build(self):
        """Makes the Blender object, with the shade in the corners worked out by rays."""
        pts, polys, seen = [], [], set()
        for f in self.faces:
            polys.append(list(range(len(pts), len(pts) + len(f[0]))))
            # A cloth has a front and a back on the same corners, and of two such faces Blender keeps only one. So the back hangs three millimeters behind the front, which is more than remove_doubles below pulls together.
            corners = frozenset(tuple(round(c / .002) for c in q) for q in f[0])
            back = sum(((f[0][i] - f[0][0]).cross(f[0][i + 1] - f[0][0]) for i in range(1, len(f[0]) - 1)), Vector((0, 0, 0))).normalized() * .003 if corners in seen else None
            seen.add(corners)
            pts += [q + back for q in f[0]] if back else f[0]
        solid = [i for i, f in enumerate(self.faces) if f[8] in ("wall",)]
        tp, tq = [], []
        for i in solid:
            tq.append(list(range(len(tp), len(tp) + len(self.faces[i][0]))))
            tp += self.faces[i][0]
        if self.ground and tp:
            z = min(p.z for p in tp)
            k = len(tp)
            tp += [Vector((-900, -900, z)), Vector((900, -900, z)), Vector((900, 900, z)), Vector((-900, 900, z))]
            tq.append([k, k + 1, k + 2, k + 3])
        tree = BVHTree.FromPolygons(tp, tq) if tp and self.ao else None
        rays = [Vector((math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u)))
                for u, a in (((i + .5) / 20, i * 2.39996) for i in range(20))]
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(p) for p in pts], [], polys)
        mats = []
        for f in self.faces:
            if f[8] not in mats:
                mats.append(f[8])
        mats.sort(key=["wall", "glass", "leaf", "flag", "figure", "glow"].index)
        for name in mats:
            me.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
        uv, uv2 = me.uv_layers.new(name="UVMap"), me.uv_layers.new(name="UV2")
        col = me.color_attributes.new("Col", "FLOAT_COLOR", "CORNER")
        way = me.attributes.new("way", "FLOAT_VECTOR", "CORNER") if any(f[8] == "leaf" and f[3] > 0 for f in self.faces) else None
        W = np.zeros((len(pts), 3))
        n = len(pts)
        U, V, C, S, I = np.zeros((n, 2)), np.zeros((n, 2)), np.ones((n, 4)), [], []
        k = 0
        for f in self.faces:
            p, uvs, layer, extra, own, dirt, glow, smooth, mat = f
            nor = Vector((0, 0, 0))
            for i in range(1, len(p) - 1):
                nor += (p[i] - p[0]).cross(p[i + 1] - p[0])
            nor.normalize()
            mid = sum(p, Vector((0, 0, 0))) / len(p)
            t = nor.cross(Vector((0, 0, 1)) if abs(nor.z) < .9 else Vector((1, 0, 0))).normalized()
            b = nor.cross(t)
            for i, q in enumerate(p):
                a = 1.0
                if tree and mat == "wall":
                    away = mid - q
                    s = q + away * min(.18, 1.2 / max(away.length, 1e-3)) + nor * .06
                    lost = 0.0
                    for r in rays:
                        hit = tree.ray_cast(s, t * r.x + b * r.y + nor * r.z, self.ao)
                        if hit[0] is not None:
                            lost += 1 - (hit[3] / self.ao) ** .6
                    a = max(.12, 1 - lost / len(rays) * 1.15)
                U[k], V[k] = uvs[i], (layer, 1 - extra)          # the export turns v around, also here
                g = glow
                if mat == "flag":
                    a, g = 1.0, (1 - uvs[i][1]) if extra else uvs[i][0]
                C[k] = (a, dirt, g, own) if mat != "figure" else (1, 1, 1, 1)
                if mat == "leaf" and extra > 0:                  # a spray: every corner knows the way to its middle
                    W[k], V[k] = mid - q, ((mid - q).length, 1 - extra)
                k += 1
            S.append(smooth)
            I.append(mats.index(mat))
        uv.data.foreach_set("uv", U.ravel())
        uv2.data.foreach_set("uv", V.ravel())
        col.data.foreach_set("color", C.ravel())
        if way:
            way.data.foreach_set("vector", W.ravel())
        me.polygons.foreach_set("material_index", I)
        me.polygons.foreach_set("use_smooth", S)
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.002)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0005)
        for e in bm.edges:
            if len(e.link_faces) != 2 or not (e.link_faces[0].smooth and e.link_faces[1].smooth) or e.calc_face_angle(3) > math.radians(48):
                e.smooth = False
        bm.to_mesh(me)
        bm.free()
        if way:
            W, nor = np.empty(len(me.loops) * 3), np.empty(len(me.loops) * 3)
            me.attributes["way"].data.foreach_get("vector", W)
            me.corner_normals.foreach_get("vector", nor)
            W, nor = W.reshape(-1, 3), nor.reshape(-1, 3)
            long_ = np.linalg.norm(W, axis=1)[:, None]
            me.attributes.remove(me.attributes["way"])
            me.normals_split_custom_set(np.where(long_ > 0, W / np.maximum(long_, 1e-9), nor).tolist())
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


def save(group, makers, only=None):
    """Builds every model of a group, near and far, and writes assets/city/GROUP.glb.
    makers: {name: function(model)}; a function with the attribute far=True is also built as name_far, one with mid=True as name_mid, too: there m.far is "mid"."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    rows = []
    for name, make in makers.items():
        for far in (False, *(("mid",) if getattr(make, "mid", False) else ()), *((True,) if getattr(make, "far", False) else ())):
            m = Model(name, far, getattr(make, "ao", 14.0), getattr(make, "ground", True))
            make(m)
            m.name = name + ("_mid" if far == "mid" else "_far" if far else "")
            ob = m.build()
            ob.name = m.name
            p = [v for f in m.faces for v in f[0]]
            lo, hi = [min(v[i] for v in p) for i in range(3)], [max(v[i] for v in p) for i in range(3)]
            own = any(f[4] > 0 and f[8] != "leaf" for f in m.faces) or any(f[8] == "flag" for f in m.faces)
            rows.append(dict(name=m.name, size=[round(hi[0] - lo[0], 1), round(hi[2] - lo[2], 1), round(hi[1] - lo[1], 1)],
                             tris=m.count(), mats=[k.name for k in ob.data.materials], owner=own))
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, group + ".glb")
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_yup=True, export_apply=False, export_normals=True, export_tangents=False,
                              export_texcoords=True, export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_materials="EXPORT",
                              export_animations=False, export_skins=False, export_morph=False, export_lights=False, export_cameras=False)
    print(f"{group}: {len(rows)} meshes, {sum(r['tris'] for r in rows)} triangles, {os.path.getsize(path) / 1e6:.1f} MB")
    return rows


def far(f):
    f.far = True
    return f


def mid(f):
    """With a form between near and far as well."""
    f.far = f.mid = True
    return f
