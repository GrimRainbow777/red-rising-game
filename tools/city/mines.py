"""The helium-3 mines: towers over the shafts, drills, refineries and heaps of spoil."""
import math

from kit import TAU, cut, far, grow, ngon, rect


@far
def headframe(m):
    """The tower over a shaft, with its wheels, a winding house and slanted legs."""
    with m.on(dirt=.6):
        for s in (-1, 1):
            m.truss((s * 4, -4, 0), (s * 2.6, -2.6, 38), 1.5, 10, .28)
            m.truss((s * 4, 4, 0), (s * 2.6, 2.6, 38), 1.5, 10, .28)
            m.truss((s * 3.2, 24, 0), (s * 2.4, 3, 36), 1.4, 9, .26)
        for z in (12, 24):
            m.box(9.5 - z * .06, 9.5 - z * .06, .6, 0, 0, z, "rust", base=True)
        m.box(9, 10, 1, 0, 0, 38, "rust", base=True)
        m.box(8, 8, 5, 0, 0, 0, "corrugated", "rust")
        m.box(7, 6, 5, 0, 1, 39, "corrugated", base=True)
        m.gable(7, 6, 2, 0, 1, 44, "corrugated", "corrugated", .5)
        for x in (-1.6, 1.6):                                      # wheels
            with m.at(x, -3.4, 42.4, 90, tilt=90):
                m.lathe([(2.7, -.25), (3.2, -.3), (3.2, .3), (2.7, .25), (2.7, -.25)], 18, "steel", smooth=False)
                for k in range(3):
                    a = k * TAU / 6
                    m.beam((-2.8 * math.cos(a), -2.8 * math.sin(a), 0), (2.8 * math.cos(a), 2.8 * math.sin(a), 0), .25, "steel")
            m.beam((x, -6.4, 42), (x, -20, 5), .14, "steel")
        m.box(14, 10, 8, 0, -24, 0, "rust", "roof", bevel=.4)
        m.gable(14, 10, 2.6, 0, -24, 8, "corrugated", "rust", .4)
        m.box(5, .3, 4, 0, -29.1, 0, "vent")
        with m.on(own=1):
            m.box(7.2, .2, 3, 0, -2.1, 40, "paint")
        m.lights([(s * 4.6, y, 39.6) for s in (-1, 1) for y in (-5, 5)], .4)
        m.lights([(0, 1, 47)], .5, "lampred")
    m.pool(16, 0, 0)
    m.pool(12, 0, -30)


@far
def drill_rig(m):
    """A great auger on four feet."""
    with m.on(dirt=.5):
        for k in range(4):
            with m.at(0, 0, 0, 45 + k * 90):
                m.box(4, 3, 1.2, 12, 0, 0, "armor", bevel=.3)
                m.truss((12, 0, 1), (3, 0, 15), 1.3, 5, .25)
                m.tube([(12, 0, 1), (12, 0, 5), (4.4, 0, 12)], .35, 6, "steel")
        m.prism(cut(12, 12, 3), 13, 18, "armor", cap="steel", bevel=.6, base=True)
        m.lathe([(0, 0), (.8, 1.5), (.8, 13)], 10, "steel")
        with m.on(smooth=True):                                   # the thread
            n = 60 if not m.far else 16
            for i in range(n):
                a, b, z0, z1 = i * 6 * TAU / n, (i + 1) * 6 * TAU / n, .8 + i * 12 / n, .8 + (i + 1) * 12 / n
                r0, r1 = min(2.6, .9 + i * .12), min(2.6, .9 + (i + 1) * .12)
                p = [(.7 * math.cos(a), .7 * math.sin(a), z0), (r0 * math.cos(a), r0 * math.sin(a), z0), (r1 * math.cos(b), r1 * math.sin(b), z1), (.7 * math.cos(b), .7 * math.sin(b), z1)]
                m.quad(*p, None, "rust")
                m.quad(*p[::-1], None, "rust")
        m.truss((0, 0, 18), (0, 0, 34), 3.2, 7, .28)
        m.box(5, 5, 3, 0, 0, 34, "armor", "steel", bevel=.4, base=True)
        m.box(4.5, 3.6, 3, 5, -5, 18, "panel", "steel", fit=True)
        for x, y in ((-4, -4), (-4, 0), (-4, 4)):
            m.lathe([(1.2, 18), (1.2, 21), (0, 21.6)], 10, "steel", x, y)
        with m.on(own=1):
            m.prism(cut(12.2, 12.2, 3), 15, 16.2, "paint")
        m.lights([(0, 0, 37.6)], .45, "lampred")
        m.lights([(5 * math.cos(a), 5 * math.sin(a), 12.8) for a in (.8, 2.4, 3.9, 5.5)], .4)
    m.pool(16)


@far
def refinery(m):
    """Columns, tanks and pipes where helium-3 is made ready."""
    with m.on(dirt=.5):
        m.box(46, 34, .8, 0, 0, 0, "concrete", "concrete")
        for x, y, r, h in ((-16, 8, 2.4, 34), (-10, 10, 1.8, 42), (-5, 8, 2.1, 30)):
            m.lathe([(r * 1.3, .8), (r * 1.3, 2), (r, 3), (r, h * .6), (r * .8, h * .64), (r * .8, h), (r * .4, h + 1.4), (0, h + 1.6)], 14, "steel", x, y)
            if not m.far:
                for i in range(1, 5):
                    m.lathe([(r, h * i / 6), (r + 1.1, h * i / 6), (r + 1.1, h * i / 6 + .9), (r + 1.05, h * i / 6 + .1), (r, h * i / 6 + .1)], 12, "rust", x, y, smooth=False)
            m.lights([(x, y, h + 2)], .35, "lampred")
        for x, y in ((8, 9), (17, 9), (12.5, -1)):
            m.lathe([(4, .8), (4, 7.6), (3.4, 8.6), (0, 9.2)], 18, "steel", x, y)
            with m.on(own=1):
                m.lathe([(4.05, 5), (4.05, 6.4)], 18, "paint", x, y)
        m.box(18, 10, 9, -12, -9, .8, "rust", "roof", bevel=.3)
        m.box(12, 8, 4, -12, -9, 9.8, "panel", "roof", fit=True)
        m.clutter(16, 9, 9.8, 4, -12, -9, poor=True)
        for i in range(4):
            m.tube([(-16 + i * 3, 4, 3 + i * 1.6), (-16 + i * 3, 1, 3 + i * 1.6), (5, 1 + i * .1, 3 + i * 1.6), (5 + i, 6, 3 + i * 1.6)], .45, 7, ("rust", "steel")[i % 2])
        for i in range(5):
            m.beam((-9 + i * 4, 1, .8), (-9 + i * 4, 1, 9), .3, "rust")
        m.truss((20, -12, .8), (20, -12, 40), 1.6, 12, .22)
        m.tube([(20, -12, .8), (20, -12, 42)], .5, 6, "steel")
        m.lathe([(.5, 42), (1.0, 43), (1.0, 43.6)], 8, "rust", 20, -12)
        m.lathe([(.7, 43.6), (1.4, 46), (.6, 49), (0, 51)], 7, "lampred", 20, -12)
        m.lights([(x, -14.2, 7) for x in (-19, -12, -5)], .4)
    m.spill(rect(46, 34), 8)
    m.pool(12, 20, -12, .95, 1.2, "lampred")


@far
def helium_tank(m):
    """A cold sphere in a cradle."""
    n = 24
    for k in range(8):
        a = k * TAU / 8
        m.beam((8.6 * math.cos(a), 8.6 * math.sin(a), 0), (7.7 * math.cos(a), 7.7 * math.sin(a), 10), .55, "steel")
        b = a + TAU / 8
        m.beam((8.5 * math.cos(a), 8.5 * math.sin(a), .5), (7.8 * math.cos(b), 7.8 * math.sin(b), 8.5), .2, "steel")
    r = 8
    s = 12 if not m.far else 6
    m.lathe([(r * math.sin(i * math.pi / s), 10.5 - r * math.cos(i * math.pi / s)) for i in range(s + 1)], n, "paint")
    with m.on(own=1):
        m.lathe([(8.06, 9.2), (8.12, 10.5), (8.06, 11.8)], n, "paint")
    m.lathe([(8.3, 8.2), (9.3, 8.2), (9.3, 8.4), (8.3, 8.4)], n, "steel", smooth=False)
    m.lathe([(1.4, 18), (1.4, 19.4), (0, 19.8)], 10, "steel")
    m.tube([(0, 0, 0), (0, 0, 3)], .8, 8, "steel")
    m.tube([(6, -6, 0), (6, -6, 17), (1, -1, 19)], .25, 6, "steel")
    m.lights([(0, 0, 20.2)], .35, "lampcool")
    m.pool(14, layer="lampcool")


@far
def conveyor(m):
    """A covered belt, 30 m long, that climbs from 1 to 13 m towards the back."""
    with m.on(dirt=.7):
        m.truss((0, -15, 1), (0, 15, 13), 2.6, 12, .22)
        for a, b in (((-1.7, 2.5), (1.7, 2.5)),):
            m.quad((a[0], -15, a[1]), (b[0], -15, b[1]), (b[0], 15, 14.5), (a[0], 15, 14.5), None, "corrugated")
        for s in (-1, 1):
            p = [(s * 1.7, -15, .2), (s * 1.7, 15, 12.2), (s * 1.7, 15, 14.5), (s * 1.7, -15, 2.5)]
            m.quad(*(p if s > 0 else p[::-1]), None, "corrugated")
        for y, h in ((-5, 4.6), (5, 8.6), (14, 12.2)):
            for s in (-1, 1):
                m.beam((s * 2.4, y, 0), (s * 1.2, y, h), .35, "rust")
            m.beam((-2, y, h * .4), (2, y, h * .4), .22, "rust")
        m.box(5, 4, 4, 0, 16, 11.5, "rust", "roof", base=True, bevel=.2)
        m.box(5, 4, 3, 0, -16, 0, "rust", "rust", bevel=.2)
        with m.on(own=1):
            m.box(5.1, .1, 1, 0, -18.05, 1.6, "paint")
        m.lights([(0, -14, 4), (0, 15, 16.4)], .4)
    m.pool(8, 0, -17)


@far
def tunnel_mouth(m):
    """The way into the mountain: a great arch with doors, set in rock."""
    with m.on(dirt=.5):
        m.arcade(30, 20, 1, 5, .34, 0, -8, 0, "concrete", 14, back="rust", spring=.4, key="")
        m.box(4, 7, 23, -14, -7, 0, "concrete", bevel=.6)
        m.box(4, 7, 23, 14, -7, 0, "concrete", bevel=.6)
        m.box(33, 5, 3, 0, -6.4, 20, "concrete", bevel=.5)
        with m.on(own=1):
            m.box(12, .2, 2, 0, -9, 20.6, "paint")
        m.box(9, .4, 11, -5, -4.6, 0, "vent")
        m.box(9, .4, 11, 5, -4.6, 0, "vent")
        for x in (-1.4, 1.4, -5.4, -2.6 - 5.4):
            m.box(.25, 26, .2, x, -14, 0, "steel")
        m.lights([(-9.2, -9, 9), (9.2, -9, 9), (0, -9, 19)], .6)
        # rock behind
        import random
        r = random.Random(3)
        n, k = 11, 5
        h = lambda i, j: (max(0, 27 - abs(i - 5) ** 1.9 * 1.0 - (j - 1.2) ** 2 * 1.5) + r.uniform(-1.5, 1.5) if 0 < i < n - 1 and j < k else -1) if j else (24 if 2 < i < 8 else max(0, 20 - abs(i - 5) ** 2 * .7))
        g = [[(-32 + i * 6.4 + r.uniform(-1.4, 1.4), -4.2 + j * 6 + (r.uniform(-1, 1) if j else 0), max(-1, h(i, j))) for j in range(k + 1)] for i in range(n)]
        with m.on(smooth=False, layer="rock"):
            for i in range(n - 1):
                for j in range(k):
                    a, b, c, d = g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]
                    m.face([a, b, c])
                    m.face([a, c, d])
                a, b = g[i][0], g[i + 1][0]
                m.quad((a[0], a[1], -1), (b[0], b[1], -1), b, a)
    m.pool(22, 0, -12, power=1.3)


@far
def slag_heap(m):
    """A cone of spoil, 44 m across."""
    import random
    r = random.Random(5)
    rings, n = (6, 20) if not m.far else (3, 9)
    p = [[(22 * (1 - j / rings) ** 1.05 * (1 + r.uniform(-.09, .09)) * math.cos(i * TAU / n) + j * .5, 22 * (1 - j / rings) ** 1.05 * (1 + r.uniform(-.09, .09)) * math.sin(i * TAU / n),
           (13 * (j / rings) + r.uniform(-.4, .4)) if j else -.5) for i in range(n)] for j in range(rings)]
    with m.on(layer="rock", dirt=.8, smooth=False):
        for j in range(rings - 1):
            for i in range(n):
                k = (i + 1) % n
                m.face([p[j][i], p[j][k], p[j + 1][k]])
                m.face([p[j][i], p[j + 1][k], p[j + 1][i]])
        for i in range(n):
            m.face([p[-1][i], p[-1][(i + 1) % n], (rings * .5, 0, 13)])


MODELS = dict(headframe=headframe, drill_rig=drill_rig, refinery=refinery, helium_tank=helium_tank, conveyor=conveyor, tunnel_mouth=tunnel_mouth, slag_heap=slag_heap)
