"""Models for the places that readers of the books know, and for cities that need a silhouette of their own.

Phobos, Io, Europa and the docks first, then what the other provinces are known for, from launch towers to grain silos.
"""
import math
import random

from kit import TAU, cross, cut, far, grow, ngon, rect, scaled


def ringed(m, r, z, h=2.0, out=2.0, n=24, layer="steel"):
    """A thick collar around a round tower."""
    m.lathe([(r, z), (r + out, z + h * .25), (r + out, z + h * .75), (r, z + h)], n, layer, smooth=False)


# ---------------------------------------------------------------- Phobos

@far
def needle_a(m):
    """A spire of glass for the rich of Phobos, 420 m high. The foot is a cone that sits in the rock."""
    m.loft([(ngon(34, 8), -30), (ngon(30, 8), 6), (ngon(24, 8), 14)], "armor", cap="steel")
    for z0, z1, r0, r1, l in ((14, 90, 22, 20, "panel"), (96, 210, 18, 14.5, "curtain"), (216, 320, 13, 8, "curtain")):
        m.loft([(ngon(r0, 8, .39), z0), (ngon(r1, 8, .39), z1)], l, True, "steel")
        m.lathe([(r1 + 1, z1), (r1 + 3, z1 + 1.5), (r1 + 3, z1 + 3.5), (r1 - 2, z1 + 6)], 8, "gold", turn=.39, smooth=False)
        m.lathe([(r1 + 3.05, z1 + 2), (r1 + 3.05, z1 + 3)], 8, "lamp", turn=.39, smooth=False)
    m.loft([(ngon(7, 8, .39), 326), (ngon(3.4, 8, .39), 372), (ngon(.3, 8, .39), 420)], "gold", cap="gold")
    for k in range(4):
        with m.at(0, 0, 0, k * 90 + 45):
            m.loft([(rect(1.6, 7, 0, -22), 14), (rect(1.4, 4, 0, -19), 150), (rect(.6, 1, 0, -13), 262)], "marble", cap="marble")
            with m.on(own=1):
                m.box(1.7, .4, 60, 0, -25.4, 20, "paint")
    m.lights([(0, 0, 421)], 1.6, "lampred")


@far
def needle_b(m):
    """The tallest tower of the moon: two spirals of glass and steel wound around each other, joined by lit floors, under a silver crescent. 620 m."""
    m.loft([(ngon(46, 12), -30), (ngon(40, 12), 8), (ngon(30, 12), 20)], "armor", cap="steel")
    n, turns, top = (72 if not m.far else 22), 2.4, 540
    for s in (0, math.pi):
        ring = []
        for i in range(n + 1):
            t = i / n
            a, d, w = s + t * turns * TAU, 17 * (1 - .52 * t), 9.5 * (1 - .5 * t)
            x, y, c, e = d * math.cos(a), d * math.sin(a), math.cos(a), math.sin(a)
            ring.append([(x + c * w * u - e * w * v, y + e * w * u + c * w * v, 20 + t * (top - 20)) for u, v in ((-.8, -1), (.8, -.8), (.8, .8), (-.8, 1))])
        for a, b in zip(ring, ring[1:]):
            m.ring(a, b, "curtain", True)
        m.face(ring[-1], None, "steel")
    for i in range(26 if not m.far else 9):
        t = (i + .5) / (26 if not m.far else 9)
        z, r = 20 + t * (top - 20), 13 * (1 - .5 * t)
        m.lathe([(r, z), (r, z + 5), (0, z + 5)], 10, "strip", smooth=False)
        if i % 3 == 0:
            m.lathe([(r + 5, z + 1.6), (r + 6.4, z + 2.4), (r + 5, z + 3.2)], 14, "lampcool", smooth=False)
    m.lathe([(3, 20), (2.4, top + 14)], 10, "steel")
    m.lathe([(15, top + 4), (19, top + 9), (19, top + 12), (6, top + 16)], 24, "steel", smooth=False)
    k = 20 if not m.far else 8                                     # the crescent, open to the top
    pts = [(-2.35 + 4.7 * i / k) for i in range(k + 1)]
    for y in (-1, 1):
        for a, b in zip(pts, pts[1:]):
            f = lambda t, q: (28 * math.sin(t) * q, y * 3 * (1 - (abs(t) / 2.5) ** 2), top + 46 - 28 * math.cos(t) * q)
            inner = lambda t: 1 - .34 * max(0, 1 - (abs(t) / 2.36) ** 2)
            p = [f(a, 1), f(b, 1), f(b, inner(b)), f(a, inner(a))]
            m.quad(*(p if y < 0 else p[::-1]), None, "steel")
    for a, b in zip(pts, pts[1:]):
        w = lambda t: 3 * (1 - (abs(t) / 2.5) ** 2)
        g = lambda t, y, q=1: (28 * math.sin(t) * q, y * w(t), top + 46 - 28 * math.cos(t) * q)
        inner = lambda t: 1 - .34 * max(0, 1 - (abs(t) / 2.36) ** 2)
        m.quad(g(a, 1), g(b, 1), g(b, -1), g(a, -1), None, "steel")
        m.quad(g(a, -1, inner(a)), g(b, -1, inner(b)), g(b, 1, inner(b)), g(a, 1, inner(a)), None, "lampcool")


@far
def needle_c(m):
    """A slim tower of apartments with rings where trams and taxis land, 330 m."""
    m.loft([(ngon(24, 6), -24), (ngon(19, 6), 10)], "armor", cap="steel")
    z = 10
    for i, (h, r, l) in enumerate(((70, 12, "strip"), (64, 11, "grid"), (64, 10, "strip"), (52, 8.6, "curtain"))):
        m.loft([(ngon(r, 6, i * .5), z), (ngon(r * .97, 6, i * .5), z + h)], l, True, "steel")
        z += h
        ringed(m, r, z, 5, 9 - i, 18)
        m.lathe([(r + 9.05 - i, z + 1.8), (r + 9.05 - i, z + 3)], 18, ("lamp", "lampcool")[i % 2], smooth=False)
        z += 5
    m.loft([(ngon(6, 6), z), (ngon(.4, 6), z + 46)], "steel", cap="steel")
    if not m.far:
        for i in range(8):
            m.sign(5, 11, 0, -12.6, 24 + i * 24, 0, i) if i % 3 == 0 else None
    m.lights([(0, 0, z + 47)], 1.2, "lampred")


@far
def needle_d(m):
    """Workers' towers: raw blocks around a mast, bristling with pipes and tanks, 210 m."""
    with m.on(dirt=.5):
        m.loft([(rect(34, 34), -24), (rect(30, 30), 8)], "armor", cap="rust")
        r = random.Random(7)
        m.box(9, 9, 196, 0, 0, 8, "rust", "steel")
        for i in range(17 if not m.far else 9):
            a, z = i * 90 + r.choice((0, 0, 45)), 10 + i * (11 if not m.far else 21)
            w, d, h = r.uniform(13, 20), r.uniform(11, 17), r.choice((11.25, 15, 18.75))
            with m.at(0, 0, 0, a):
                m.box(w, d, h, r.uniform(-3, 3), -4.5 - d / 2 + 3, z, r.choice(("slum", "patch", "grid", "slum")), "rust", fit=True, base=True)
                m.clutter(w, d, z + h, 3, 0, -9, i, True)
        m.truss((0, 0, 200), (0, 0, 232), 4, 7, .4, "rust")
        m.lights([(0, 0, 233), (4, 0, 204)], 1, "lampred")


@far
def needle_guard(m):
    """The military spire: strong and ugly as a crab, with weapon bays and docks on all sides. 260 m."""
    m.loft([(ngon(48, 6), -30), (ngon(44, 6), 20), (ngon(26, 6), 40)], "armor", cap="armor")
    m.loft([(ngon(22, 6), 40), (ngon(19, 6), 120), (ngon(34, 6), 138), (ngon(34, 6), 170), (ngon(16, 6), 190), (ngon(12, 6), 236), (ngon(3, 6), 262)], "armor", cap="steel")
    m.loft([(ngon(34.2, 6), 148), (ngon(34.2, 6), 160)], "panel", True)
    for k in range(6):
        with m.at(0, 0, 0, k * 60 + 30):
            m.loft([(rect(16, 40, 0, -44), 66), (rect(16, 40, 0, -44), 82), (rect(8, 30, 0, -40), 90)], "armor", cap="steel", base=True)
            m.box(11, .4, 8, 0, -64.2, 70, "lampcool", base=True)
            for x in (-5, 5):
                m.beam((x, -34, 154), (x, -62, 160), 2.2, "steel")
                m.beam((x, -22, 66), (x, -40, 30), 2.6, "steel")
            m.lights([(0, -64, 92)], 1, "lampred")
            with m.on(own=1):
                m.box(16.2, .5, 3, 0, -64.1, 82, "paint")


@far
def dock_arm(m):
    """An arm of the docks, 130 m long along x from its foot, with berths and freight on both sides. Black metal with red lamps."""
    m.box(9, 26, 26, 4, 0, -13, "armor", "steel", base=True)
    for s in (-1, 1):
        for z in (-4, 4):
            m.beam((8, s * 5, z), (130, s * 5, z), 1.4, "armor")
    for i in range(13 if not m.far else 5):
        x = 8 + i * (122 / (12 if not m.far else 4))
        m.box(1, 12, 10, x, 0, -5, "steel", base=True)
        if not m.far and i < 12:
            for s in (-1, 1):
                m.beam((x, s * 5, -4), (x + 10, s * 5, 4), .7, "steel")
    m.box(120, 6, 2.2, 69, 0, -1, "corrugated", "steel", base=True)
    r = random.Random(4)
    for i in range(6):
        for s in (-1, 1):
            m.box(3, 12, 3, 22 + i * 19, s * 11, -1, "armor", base=True)
            m.lights([(22 + i * 19, s * 17.5, 1)], .9, "lampred")
            if r.random() < .7:
                m.box(12, 6, 6, 30 + i * 18, s * 9, r.choice((-7, 3)), r.choice(("corrugated", "rust", "paint")), base=True)
    m.box(12, 12, 9, 126, 0, 4, "strip", "steel", fit=True, base=True)
    m.box(110, .3, .5, 69, -6, 4.6, "lampcool", base=True)
    with m.on(own=1):
        m.box(12.2, 12.2, 1.6, 126, 0, 13, "paint")


def cage(m, x, y, z, r, w=4.4, h=3.4):
    """One home in the Hollows: a floor, bars, a blanket for a wall, a lamp, and what somebody owns."""
    t = .13
    with m.at(x, y, z):
        m.box(w, w, .14, 0, 0, 0, "rust", base=True)
        for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            m.beam((a * w / 2, b * w / 2, 0), (a * w / 2, b * w / 2, h), t * 1.4, "rust")
        for k in range(4):
            with m.at(0, 0, 0, k * 90):
                m.beam((-w / 2, -w / 2, h * .5), (w / 2, -w / 2, h * .5), t, "rust")
                m.beam((-w / 2, -w / 2, h), (w / 2, -w / 2, h), t * 1.2, "rust")
                q = r.random()
                if q < .34:
                    c = r.choice(("cloth", "cloth", "corrugated", "patch"))
                    a, b = r.uniform(-.5, -.2) * w, r.uniform(.1, .5) * w
                    with m.on(own=0, dirt=r.uniform(.2, .8)):
                        p = [(a, -w / 2 + .05, r.uniform(.2, 1)), (b, -w / 2 + .05, r.uniform(.2, 1)), (b, -w / 2 + .05, h - .1), (a, -w / 2 + .05, h - .1)]
                        m.quad(*p, None, c)
                        m.quad(*p[::-1], None, c)
                else:
                    for i in range(1, 5):
                        m.beam((-w / 2 + i * w / 5, -w / 2, 0), (-w / 2 + i * w / 5, -w / 2, h), t * .55, "rust")
        m.box(1.9, .9, .35, r.uniform(-1, 1), r.uniform(-1, 1), .15, "cloth")
        m.box(.8, .6, r.uniform(.6, 1.4), r.uniform(-1.5, 1.5), r.uniform(-1.5, 1.5), .15, r.choice(("corrugated", "rust", "steel")))
        k = r.random()
        if k < .75:
            m.lights([(r.uniform(-1, 1), r.uniform(-1, 1), h - .7)], .2, "lamp" if k < .5 else "lampcool" if k < .66 else "lampred")


def cages(seed):
    @far
    def make(m):
        """Homes in the Hollows: a cluster of cages, 14 m to each side, linked by ropes and pipes."""
        r = random.Random(seed)
        if m.far:
            for x in (-4.7, 0, 4.7):
                for y in (-4.7, 0, 4.7):
                    for z in (-7, -3.4, .2, 3.8):
                        if r.random() < .62:
                            m.box(4.3, 4.3, 3.2, x, y, z, r.choice(("slum", "patch", "rust", "corrugated")), "rust", base=True)
            m.lights([(3, -7, 2), (-4, 7, -3)], .7)
            return
        for x in (-4.7, 0, 4.7):
            for y in (-4.7, 0, 4.7):
                for z in (-7, -3.4, .2, 3.8):
                    if abs(x) + abs(y) > 1 and r.random() < .56:
                        cage(m, x, y, z, r)
        for i in range(5):
            x, y = r.uniform(-7, 7), r.choice((-7.4, 7.4))
            m.tube([(x, y, -7.4), (x, y, 7.4)], .18, 5, "rust")
        for i in range(3):
            y, z = r.uniform(-6, 6), r.uniform(-6, 6)
            m.beam((-9, y, z), (9, y, z + r.uniform(-1, 1)), .07, "cloth")
            for k in range(4):                                     # washing that floats on its line
                x = -6 + k * 3.4
                p = [(x, y, z), (x + 1.1, y + .2, z), (x + 1.2, y + .5, z + 1.2), (x + .1, y + .4, z + 1.3)]
                with m.on(own=0):
                    m.quad(*p, None, "cloth")
                    m.quad(*p[::-1], None, "cloth")
    make.__name__ = f"cages{seed}"
    return make


@far
def hang_market(m):
    """A market without a floor: stalls on a frame of pipes, with awnings to all sides. 22 m."""
    r = random.Random(9)
    m.tube([(-11, 0, 0), (11, 0, 0)], .5, 7, "rust")
    m.tube([(0, 0, -9), (0, 0, 9)], .5, 7, "rust")
    for i in range(14):
        a, z = i * 47, -8 + i * 1.2
        with m.at(0, 0, z, a):
            m.box(4.6, 2.6, .2, 0, -5, 0, "corrugated", base=True)
            m.beam((0, 0, .1), (0, -4, .1), .2, "rust")
            for x in (-2.2, 2.2):
                m.beam((x, -6.2, 0), (x, -6.2, 2.4), .12, "rust")
            with m.on(own=1 if i % 3 == 0 else 0):
                p = [(-2.6, -7, 2.1), (2.6, -7, 2.1), (2.6, -3.6, 2.9), (-2.6, -3.6, 2.9)]
                m.quad(*p, None, "cloth" if i % 2 else "paint")
                m.quad(*p[::-1], None, "cloth" if i % 2 else "paint")
            m.lights([(0, -5, 2)], .26, ("lamp", "lampcool", "lamp")[i % 3])
            for k in range(3):
                m.box(.8, .7, r.uniform(.3, .9), -1.5 + k * 1.4, -5, .2, r.choice(("corrugated", "cloth", "leaf", "paint")))
            if i % 4 == 0 and not m.far:
                m.sign(3.2, 1.6, 0, -7.1, 2.9)


# ---------------------------------------------------------------- docks of steel

@far
def lattice(m):
    """A beam of the docks: 60 m of open truss along x, 9 m thick, with a walkway and lamps."""
    for a in (-4, 4):
        for b in (-4, 4):
            m.beam((-30, a, b), (30, a, b), .9, "steel")
    n = 6
    for i in range(n if not m.far else 3):
        k = 60 / (n if not m.far else 3)
        x0, x1 = -30 + i * k, -30 + (i + 1) * k
        for s in (-4, 4):
            m.beam((x0, s, -4), (x1, s, 4), .5, "armor")
            m.beam((x0, -4, s), (x1, 4, s), .5, "armor")
            if not m.far:
                m.beam((x0, s, 4), (x1, s, -4), .5, "armor")
                m.beam((x0, s, -4), (x0, s, 4), .6, "steel")
                m.beam((x0, -4, s), (x0, 4, s), .6, "steel")
    m.box(60, 2, .25, 0, 0, 4.2, "corrugated", base=True)
    for x in (-24, -8, 8, 24):
        m.box(3, .4, .3, x, -4.6, 4, "lampcool", base=True)
        m.box(.5, .5, .5, x + 8, 4.6, -4.4, "lampred", base=True)


@far
def dock_pod(m):
    """The cabin of a dock master, hung from the steel: 26 m, with windows to all sides."""
    m.loft([(cut(14, 14, 4), -10), (cut(22, 22, 6), -4), (cut(22, 22, 6), 4), (cut(16, 16, 5), 9)], "armor", cap="steel", base=True)
    m.loft([(cut(22.3, 22.3, 6), -2.6), (cut(22.3, 22.3, 6), 1.2)], "strip", True)
    with m.on(own=1):
        m.loft([(cut(22.4, 22.4, 6), 2), (cut(22.4, 22.4, 6), 3.4)], "paint")
    m.beam((0, 0, 9), (0, 0, 26), 1.2, "steel")
    m.beam((-6, 0, 18), (6, 0, 18), .5, "steel")
    m.lights([(0, 0, 26.5), (-6, 0, 18), (6, 0, 18)], .8, "lampred")
    m.box(12, 12, .4, 0, 0, -10.6, "lampcool", base=True)


@far
def welder(m):
    """An arm with a cabin that reaches over a hull, 40 m, a welder's flame at its end. The foot is at the origin."""
    m.box(6, 6, 4, 0, 0, -2, "armor", "steel", base=True)
    m.truss((0, 0, 2), (0, -18, 14), 2, 6, .3, "paint")
    m.truss((0, -18, 14), (0, -36, 2), 1.6, 6, .26, "paint")
    m.box(4, 4, 4, 2.6, -2, 2, "curtain", "steel", fit=True, base=True)
    m.box(1.4, 1.4, 3, 0, -36, -1, "steel", base=True)
    m.lights([(0, -36, -2)], .8, "lampcool")


@far
def hull_ribs(m):
    """A warship on the stocks, 260 m along x: keel, ribs and decks, with plates over the stern and scaffolds around the rest."""
    n, L = (30 if not m.far else 12), 260
    def w(t): return 19 * math.sin(math.pi * (.16 + t * .72)) ** .5
    def P(t, k, q=1.0):
        a = k * TAU / 10 + TAU / 20
        return ((t - .5) * L, math.cos(a) * w(t) * q, math.sin(a) * w(t) * .82 * q)
    for i in range(n + 1):
        t = i / n
        for k in range(10):
            m.beam(P(t, k), P(t, k + 1), 1.2, "steel")
            if i < n and (k % 2 == 0 or not m.far):
                m.beam(P(t, k), P((i + 1) / n, k), .7, "rust" if k % 2 else "steel")
            if i < n and (t > .56 or (i * 7 + k * 3) % 5 == 0 and t > .2) and (i * 5 + k * 7) % 13:
                p = [P(t, k), P(t, k + 1), P((i + 1) / n, k + 1), P((i + 1) / n, k)]
                m.quad(*p, None, "armor")
                m.quad(*[tuple(c * .985 for c in v) for v in p[::-1]], None, "rust")
    for z in (-7, 0, 7):
        m.box(170, 20, .5, -20, 0, z, "rust", "steel", base=True)
    if not m.far:
        for i in range(12):
            m.lights([(-100 + i * 18, (-1) ** i * 7, -5 + 7 * (i % 3))], .9, "lamp" if i % 3 else "lampcool")
    m.box(224, 3, 3, 0, 0, -18.4, "armor", base=True)
    for s in (-1, 1):                                              # engines
        for z in (-6, 6):
            with m.at(L / 2 - 2, s * 7, z, 90, tilt=90):
                m.lathe([(4, 0), (5.4, 4), (4.6, 12), (0, 12)], 14, "steel")
                m.lathe([(3.2, 12.2), (0, 12.3)], 12, "lampcool", smooth=False)


@far
def yacht(m):
    """A yacht for the rich, 70 m, white and slim, shaped like a bird in flight."""
    with m.at(0, 0, 0, -90):
        st = [(35, .3, .3), (20, 3.2, 2.2), (4, 5.6, 3.4), (-14, 5, 3.4), (-30, 2.4, 2)]
        rings = [[(x, math.cos(a) * w, math.sin(a) * h) for a in [i * TAU / 10 for i in range(10)]] for x, w, h in st]
        with m.on(smooth=True):
            for a, b in zip(rings, rings[1:]):
                for i in range(10):
                    j = (i + 1) % 10
                    m.quad(a[i], a[j], b[j], b[i], None, "marble")
        m.face(rings[-1], None, "lampcool")
        for s in (-1, 1):
            p = [(8, s * 4.6, .4), (-6, s * 30, 5), (-13, s * 31, 5.4), (-12, s * 4.4, .4)]
            m.quad(*(p if s > 0 else p[::-1]), None, "steel")
            m.quad(*(p[::-1] if s > 0 else p), None, "marble")
        m.box(16, 6, 1.6, 0, 0, 2.6, "curtain", "marble", fit=True)
        with m.on(own=1):
            m.box(12, 3, .5, -20, 0, 3, "paint")


# ---------------------------------------------------------------- Io

def citrus(m, x, y, z=0, s=1.0):
    if m.far:
        m.lathe([(.3, z), (1.7 * s, z + 1.6 * s), (1.5 * s, z + 2.8 * s), (0, z + 3.6 * s)], 5, "leaf", x, y)
        return
    m.tube([(x, y, z), (x, y, z + 1.4 * s)], .16, 5, "rust")
    m.lathe([(.4 * s, z + 1.1 * s), (1.6 * s, z + 1.9 * s), (1.7 * s, z + 2.7 * s), (1.0 * s, z + 3.5 * s), (0, z + 3.8 * s)], 8, "leaf", x, y, x)
    for i in range(5):
        a = i * 2.4 + x
        m.lights([(x + math.cos(a) * 1.6 * s, y + math.sin(a) * 1.6 * s, z + (1.7 + .3 * (i % 4)) * s)], .13, "gold")


@far
def raa_home(m):
    """The home of the first House of the Rim: low white plaster walls without a roof, courts and nooks that open into each other,
    vines, citrus trees, a small fountain, a white path and an iron gate. 96 by 72 m."""
    r = random.Random(3)
    m.prism(cut(98, 74, 6), 0, .5, "paving", cap="paving")
    H, T = 4.6, 1.1

    def wall(x0, y0, x1, y1, h=H):
        with m.on(smooth=False):
            m.box(abs(x1 - x0) + T, abs(y1 - y0) + T, h, (x0 + x1) / 2, (y0 + y1) / 2, .5, "marble", "marble", bevel=.25)
        if r.random() < .8 and not m.far:                          # vines
            for i in range(3):
                t = r.random()
                x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
                k = r.uniform(1.2, 2.6)
                m.box(k if x1 != x0 else T + .5, k if y1 != y0 else T + .5, r.uniform(1.4, 3.6), x, y, .5 + h - 3 + r.uniform(-.4, .3), "leaf")

    for x0, y0, x1, y1 in ((-46, -34, -5, -34), (5, -34, 46, -34), (46, -34, 46, 34), (46, 34, -46, 34), (-46, 34, -46, -34),
                           (-46, -10, -24, -10), (-16, -34, -16, -18), (-16, -10, -16, 12), (-34, 12, -16, 12), (-34, 12, -34, 34), (16, -34, 16, -16), (16, -6, 16, 14),
                           (16, -6, 34, -6), (34, -20, 34, -6), (16, 14, 46, 14), (-8, 20, 8, 20), (8, 20, 8, 34), (-22, 22, -22, 34), (28, 14, 28, 26)):
        wall(x0, y0, x1, y1)
    for s in (-1, 1):                                              # the gate
        m.box(2.6, 2.6, 6.2, s * 6.2, -34, .5, "marble", "marble", bevel=.3)
    for i in range(9 if not m.far else 3):
        x = -4 + i * (1 if not m.far else 4)
        m.beam((x, -34, .5), (x, -34, 4.6), .14, "armor")
    m.beam((-5, -34, 4), (5, -34, 4), .2, "armor")
    m.box(5, 40, .16, 0, -16, .5, "marble")
    for x, y, w, d in ((-31, -22, 26, 20), (-30, 1, 24, 18), (-9, 28, 20, 9), (25, -24, 14, 16), (31, 4, 24, 15), (36, 24, 14, 16), (-40, 23, 9, 18), (0, 7, 26, 20), (18, 24, 15, 14)):
        m.box(w * .62, d * .6, .5, x, y, .5, "marble", "leaf")
        for i in range(3):
            citrus(m, x + r.uniform(-.26, .26) * w, y + r.uniform(-.24, .24) * d, 1, r.uniform(.8, 1.25))
    m.lathe([(3.6, .5), (3.6, 1.3), (3.2, 1.3), (3.2, .9)], 20, "marble", 0, -4)
    m.face([(3.2 * math.cos(i * TAU / 20), -4 + 3.2 * math.sin(i * TAU / 20), 1.1) for i in range(20)], None, "tiles")
    m.lathe([(.5, .9), (.35, 2.2), (1.2, 2.5), (0, 2.6)], 10, "marble", 0, -4)
    for x, y, w, d in ((-40, 28, 9, 9), (40, -28, 9, 9), (-9, 27, 10, 9), (40, 8, 9, 9)):  # the few rooms with cloth above them
        p = [(x - w / 2, y - d / 2, 5.4), (x + w / 2, y - d / 2, 5.2), (x + w / 2, y + d / 2, 5.6), (x - w / 2, y + d / 2, 5.3)]
        m.quad(*p, None, "marble")
        m.quad(*p[::-1], None, "marble")
    for x, y in ((-20, -30), (20, -30), (0, 14), (-30, 16), (30, 18), (40, -10), (-42, -6)):
        m.beam((x, y, .5), (x, y, 3), .14, "armor")
        m.lights([(x, y, 3.2)], .3)
        m.pool(7, x, y, .62)


def plain_house(seed, w, d):
    @far
    def make(m):
        """A low house of white plaster with rounded corners and an open court."""
        r = random.Random(seed)
        m.prism(cut(w, d, 1.4), 0, 4.2, "marble", cap="concrete", bevel=.4)
        m.parapet(cut(w, d, 1.4), 4.2, .7, .5, "marble")
        m.prism(cut(w * .45, d * .7, 1.2, w * .2, 0), 4.2, 7.2, "marble", cap="concrete", bevel=.3)
        for i in range(int(w / 4)):
            x = -w / 2 + 2.6 + i * 4
            m.box(1.5, .2, 1.9, x, -d / 2 - .02, 1.1, "lamp" if r.random() < .5 else "curtain", base=True)
        m.box(1.7, .3, 2.7, 1, -d / 2 - .06, 0, "rust")
        with m.on(own=1):
            p = [(-w * .3, -d / 2 - 3.4, 2.7), (w * .1, -d / 2 - 3.4, 2.7), (w * .1, -d / 2, 3.4), (-w * .3, -d / 2, 3.4)]
            m.quad(*p, None, "cloth")
            m.quad(*p[::-1], None, "cloth")
        citrus(m, -w * .32, -d / 2 - 3, 0, .9)
        m.spill(rect(w, d), 5)
    make.__name__ = f"plain{seed}"
    return make


# ---------------------------------------------------------------- Europa

@far
def sea_castle(m):
    """A fortress of pale stone on a rock in the sea, with hard corners of glass and steel, and a wood in its court. 240 by 190 m, walls 60 m high over the rock at 0."""
    o = [(-118, -60), (-70, -92), (40, -96), (108, -58), (120, 20), (70, 88), (-40, 94), (-112, 44)]
    m.loft([(grow(o, 9), -46), (grow(o, 3), 10), (o, 34)], "ashlar")
    i = grow(o, -13)
    m.face([(x, y, 34) for x, y in o], None, "paving") if m.far else m.loft([(o, 34), (i, 34), (i, 16)], "ashlar", cap="leaf")
    if not m.far:
        m.parapet(o, 34, 2.6, 1.6, "ashlar")
        for a, b in zip(o, o[1:] + o[:1]):
            n = int(math.dist(a, b) / 9)
            for k in range(n):
                t = (k + .5) / n
                m.box(3, 3, 3, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, 35.8, "ashlar")
    for (x, y), h in zip(o, (66, 92, 74, 96, 70, 84, 72, 88)):     # towers at the corners
        m.loft([(ngon(13, 8, .39, x, y), -30), (ngon(11, 8, .39, x, y), h - 10), (ngon(13.6, 8, .39, x, y), h - 4), (ngon(13.6, 8, .39, x, y), h)], "ashlar", cap="concrete")
        m.loft([(ngon(11.2, 8, .39, x, y), h - 26), (ngon(11.2, 8, .39, x, y), h - 14)], "strip", True)
        m.loft([(ngon(9, 8, .39, x, y), h), (ngon(9, 8, .39, x, y), h + 9)], "curtain", True, "steel")
        m.loft([(ngon(11, 8, .39, x, y), h + 9), (ngon(10, 8, .39, x, y), h + 11)], "steel", cap="steel", base=True)
        m.beam((x, y, h + 11), (x, y, h + 26), .6, "steel")
        m.lights([(x, y, h + 26.5)], 1, "lampred")
    # The keep: white stone with a prow of glass that looks at the sea.
    for q, z0, z1, l in (([(-44, 30), (-16, -6), (34, -2), (52, 34), (30, 60), (-30, 62)], 16, 82, "palace"), ([(-26, 34), (-8, 8), (24, 10), (36, 34), (22, 50), (-18, 52)], 82, 128, "curtain"), ([(-8, 34), (4, 20), (16, 22), (20, 36), (8, 44)], 128, 164, "curtain")):
        m.loft([(q, z0), (scaled(q, .97) if z0 > 80 else q, z1)], l, True, "steel")
        m.ledge(q, z1 - 2, 2, 3, "ashlar")
    m.quad((-16, -6.3, 16), (34, -2.3, 16), (30, -2, 80), (-12, -6, 80), None, "curtain")
    m.loft([(ngon(3.4, 6, 0, 6, 32), 164), (ngon(.4, 6, 0, 6, 32), 204)], "steel", cap="steel")
    m.lights([(6, 32, 205)], 1.4, "lampred")
    r = random.Random(2)
    for k in range(70 if not m.far else 14):                       # pines
        x, y = r.uniform(-90, 90), r.uniform(-66, 66)
        if -52 < x < 58 and -12 < y < 66 or abs(x) / 100 + abs(y) / 84 > 1.02:
            continue
        s = r.uniform(.8, 1.5) * (1 if not m.far else 1.8)
        m.lathe([(.4, 16), (3.2 * s, 18.5), (1.9 * s, 23 * 1), (2.3 * s, 23.4), (0, 23 + 8 * s)], 6, "leaf", x, y, k)
    for a, b, t in ((o[1], o[2], .3), (o[1], o[2], .7), (o[0], o[1], .5), (o[2], o[3], .5)):
        x, y = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        turn = math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
        with m.at(x, y, 0, turn):
            m.flag(9, 24, 0, -1.4, 32)
            for k in (-1, 1):
                m.box(2, .4, 5, k * 9, -2.2, 14, "lamp", base=True)
    m.box(26, 20, 6, -14, -104, -40, "concrete", "paving")          # the landing at the water


# ---------------------------------------------------------------- fields, silos, launch towers

@far
def silo_a(m):
    """Eight grain silos in two rows with a lift tower and a conveyor on top. 56 m high."""
    with m.on(dirt=.35):
        for i in range(4):
            for s in (-1, 1):
                x, y = -24 + i * 16, s * 8
                m.lathe([(7.6, 0), (7.6, 40), (6, 43), (1.4, 46), (0, 46)], 18, "concrete", x, y)
                if not m.far:
                    for z in (12, 26):
                        m.lathe([(7.7, z), (7.9, z + .4), (7.7, z + .8)], 18, "rust", x, y, smooth=False)
        m.box(62, 6, 6, -3, 0, 46, "corrugated", "roof", base=True)
        m.box(11, 13, 56, 32, 0, 0, "corrugated", "roof")
        m.box(11.2, 5, 5, 32, -4.2, 49, "strip", base=True, fit=True)
        m.beam((36, -8, 0), (46, -20, 16), 2, "rust")
        m.box(26, 14, 9, 44, 0, 0, "corrugated", "roof")
        with m.on(own=1):
            m.box(7, .3, 12, 32, -6.7, 32, "paint")
    m.lights([(32, 0, 57)], .6, "lampred")
    m.pool(12, 32, -12)


@far
def silo_b(m):
    """Two great storage domes and a round tower between them, 40 m wide each."""
    with m.on(dirt=.3):
        for x in (-23, 23):
            m.lathe([(19, 0), (19, 9), (18, 14), (14, 21), (8, 26), (2, 28), (0, 28)], 24, "concrete", x, 0)
            m.lathe([(19.1, 5), (19.4, 6), (19.1, 7)], 24, "paint" if x > 0 else "rust", x, 0, smooth=False)
        m.lathe([(5, 0), (5, 44), (6.4, 46), (6.4, 50), (3, 53), (0, 54)], 14, "concrete")
        m.beam((0, 0, 40), (-23, 0, 28), 2.4, "corrugated")
        m.beam((0, 0, 40), (23, 0, 28), 2.4, "corrugated")
    m.lights([(0, 0, 55)], .6, "lampred")


@far
def pivot_field(m):
    """A round field, 120 m across, watered by an arm that turns around its middle."""
    r = random.Random(5)
    for a, b, k in ((0, 38, 0), (38, 40, 1), (40, 60, 0)):
        for i in range(36 if not m.far else 14):
            n = 36 if not m.far else 14
            p, q = i * TAU / n, (i + 1) * TAU / n
            c = [(a * math.cos(p), a * math.sin(p), .5), (b * math.cos(p), b * math.sin(p), .5), (b * math.cos(q), b * math.sin(q), .5), (a * math.cos(q), a * math.sin(q), .5)]
            m.face(c[1:] if a == 0 else c, None, "crops" if not k else "concrete") if a else m.face([c[0], c[1], c[2]], None, "crops")
    m.lathe([(60, .5), (61, -1)], 36 if not m.far else 28, "concrete")
    m.lathe([(1.4, .5), (1.2, 5), (0, 6)], 8, "steel")
    for i in range(4):
        x = 14 + i * 14
        if not m.far:
            m.beam((x, 0, .5), (x, 0, 4.6), .3, "steel")
            m.box(2.4, 1.2, 1, x, 0, .5, "rust")
    m.beam((0, 0, 5), (59, 0, 4.6), .6, "steel")


@far
def launch_tower(m):
    """A heavy lifter on its pad, 118 m high, held by a red gantry."""
    m.prism(cut(64, 64, 14), 0, 5, "concrete", cap="paving")
    m.box(20, 70, 5.4, 0, 0, 0, "concrete", "rust")
    for x, y in ((0, 0), (-8.6, 0), (8.6, 0)):
        q = (5, 96) if x == 0 else (3.6, 58)
        m.lathe([(q[0] * .7, 8), (q[0], 13), (q[0], q[1] - 16), (q[0] * .7, q[1] - 6), (0, q[1] + 4)], 18, "marble", x, y)
        m.lathe([(q[0] * .9, 5.6), (q[0] * .55, 9)], 14, "steel", x, y)
        with m.on(own=1):
            m.lathe([(q[0] + .05, q[1] - 26), (q[0] + .05, q[1] - 20)], 18, "paint", x, y)
        m.lathe([(q[0] + .06, 30), (q[0] + .06, 31.4)], 18, "armor", x, y)
    with m.on(dirt=.3):
        m.truss((0, 17, 5), (0, 17, 112), 9, 18, .55, "rust")
        for z in (30, 54, 78, 92):
            m.box(5, 11, 2, 0, 8.6, z, "rust", "steel", base=True)
        m.truss((0, 17, 112), (0, 2, 116), 3, 4, .3, "rust")
    for x in (-24, 24):
        m.truss((x, -24, 5), (x, -24, 70), 2.4, 12, .24, "steel")
        m.box(5, .6, 3, x, -24.8, 69, "lampcool", base=True)
    m.lights([(0, 17, 119), (4, 17, 60), (-4, 17, 86)], .8, "lampred")
    m.pool(30, 0, -8, 5.2, 1.3, "lampcool")


@far
def heliostat(m):
    """A mirror on a post, 15 by 11 m, tipped back to the sun."""
    m.tube([(0, 0, 0), (0, 0, 7)], .5, 6, "steel")
    with m.at(0, 0, 7.4, tilt=-38):
        m.box(15, .5, 11, 0, 0, -5.5, "steel", base=True)
        for i in range(4 if not m.far else 1):
            w = 15 / (4 if not m.far else 1)
            m.quad((-7.5 + i * w + .1, -.3, -5.4), (-7.5 + (i + 1) * w - .1, -.3, -5.4), (-7.5 + (i + 1) * w - .1, -.3, 5.4), (-7.5 + i * w + .1, -.3, 5.4), None, "steel")


@far
def sun_tower(m):
    """A tower that gathers the light of a field of mirrors, 190 m, its head white with heat."""
    m.lathe([(16, 0), (11, 30), (8.4, 90), (8, 156), (12, 164), (12, 168)], 20, "concrete")
    m.lathe([(11, 168), (11, 184)], 20, "lamp")
    with m.on(glow=1.6):
        m.lathe([(11.1, 169), (11.1, 183)], 20, "lamp")
    m.lathe([(12, 184), (13, 187), (7, 190), (0, 190)], 20, "steel")
    for k in range(3):
        with m.at(0, 0, 0, k * 120):
            m.box(24, 16, 15, 0, -20, 0, "strip", "roof", fit=True)
            m.clutter(24, 16, 15, 4, 0, -20, k)
    m.spill(ngon(16, 20), 14)


# ---------------------------------------------------------------- foundries and shipyards

@far
def furnace(m):
    """A blast furnace with its stoves, stacks and a mouth of fire, 84 m high."""
    with m.on(dirt=.6):
        m.box(70, 44, 6, 0, 0, 0, "concrete", "rust")
        m.lathe([(12, 6), (13, 22), (15, 28), (9.4, 54), (9.4, 62), (5, 68), (5, 76), (0, 76)], 20, "rust", -10, 0)
        for z in (22, 40, 56):
            m.lathe([(15.4 if z < 50 else 11, z), (17.4 if z < 50 else 13, z + .6), (15 if z < 50 else 11, z + 1)], 20, "steel", -10, 0, smooth=False)
        for i in range(3):
            m.lathe([(5, 6), (5, 42), (3.4, 47), (0, 49)], 14, "rust", 14 + i * 12, 9)
        for i, (x, h) in enumerate(((10, 84), (24, 76), (-30, 80))):
            m.lathe([(3.8, 6), (2.6, h)], 12, "concrete", x, 17)
            m.lathe([(2.7, h - 9), (2.8, h - 5)], 12, "paint", x, 17)
            m.lights([(x + 3, 17, h - 1)], .7, "lampred")
        m.tube([(-10, 0, 74), (-10, 6, 78), (4, 9, 74), (14, 9, 50)], 2.2, 8, "rust")
        m.beam((-46, -14, 2), (-14, -4, 66), 3.4, "corrugated")
        m.box(38, 24, 20, 14, -10, 6, "corrugated", "roof", fit=True)
        for i in range(4):
            m.box(5.4, .5, 9, 0 + i * 9, -22.2, 6, "lampred", base=True)
        m.truss((-34, 14, 6), (-34, 14, 44), 3, 8, .3)
    with m.on(glow=1.2):
        m.lathe([(12.2, 8), (12.7, 12)], 20, "lampred", -10, 0)
        m.box(9, 3, 5, -10, -13, 6, "lampred")
        m.box(5, 24, .5, -10, -26, 5.8, "lampred")
    m.pool(34, -8, -30, .2, 1.6, "lampred")


@far
def goliath(m):
    """The great gantry of a shipyard, 120 m wide and 86 m high, that a ship fits under."""
    with m.on(dirt=.25):
        for s in (-1, 1):
            for y in (-13, 13):
                m.beam((s * 58, y, 0), (s * 54, y * .35, 70), 3, "paint", 3)
                m.box(5, 9, 3, s * 58, y, 0, "rust")
            m.beam((s * 57, -10, 22), (s * 57, 10, 22), 2, "paint")
        for y in (-5, 5):
            m.box(124, 3.2, 9, 0, y, 69, "armor", "steel", base=True)
        with m.on(own=1):
            for y in (-6.7, 6.7):
                m.box(60, .3, 6, 0, y, 70.6, "paint", base=True)
        m.box(12, 14, 6, 18, 0, 78, "strip", "steel", fit=True, base=True)
        m.box(9, 12, 5, -22, 0, 78, "rust", "steel", base=True)
        for x in (-24, -20):
            for y in (-3, 3):
                m.beam((x, y, 70), (x, y, 42), .24, "steel")
        m.box(16, 9, 5, -22, 0, 37, "armor", base=True)
        m.lights([(-61, 0, 80), (61, 0, 80), (18, 0, 86)], .8, "lampred")
        for i in range(8):
            m.box(3, .6, .6, -52 + i * 15, -7, 68.3, "lampcool", base=True)


@far
def sphere_tank(m):
    """A round pressure tank on legs with its stairs and pipes, 34 m."""
    with m.on(dirt=.35):
        m.lathe([(15 * math.sin(i / 10 * math.pi), 18 - 15 * math.cos(i / 10 * math.pi)) for i in range(11)], 22, "concrete")
        for k in range(8):
            a = k * TAU / 8
            m.beam((14 * math.cos(a), 14 * math.sin(a), 0), (14 * math.cos(a), 14 * math.sin(a), 17), 1, "steel")
        m.lathe([(15.1, 16.6), (16.8, 17.2), (15.1, 17.8)], 22, "steel", smooth=False)
        with m.on(own=1):
            m.lathe([(14.6, 21.6), (13.6, 24.4)], 22, "paint")
        m.tube([(0, 0, 33), (0, 0, 36), (18, 0, 36), (18, 0, 0)], .7, 7, "steel")
    m.lights([(0, 0, 37)], .5, "lampred")


# ---------------------------------------------------------------- old Europe

@far
def old_block(m):
    """A block of an old capital: five floors of stone around a court, with a slate roof and dormers. 46 by 46 m."""
    o, i = rect(46, 46), rect(22, 22)
    m.loft([(o, 0), (o, 4.6)], "shops", True)
    m.loft([(o, 4.6), (o, 21)], "palace", True)
    m.loft([(i[::-1], 0), (i[::-1], 21)], "grid", True)
    m.ledge(o, 4.2, .6, .7, "ashlar")
    m.ledge(o, 20, 1.3, 1.5, "ashlar")
    p, q = grow(o, -3.2), grow(i, 3.2)
    m.loft([(grow(o, .2), 21.4), (p, 27.4), (grow(o, -10), 28.6)], "roof")
    m.loft([(grow(i, 1.2)[::-1], 28.6), (i[::-1], 21)], "roof")
    if not m.far:
        for k in range(4):
            with m.at(0, 0, 0, k * 90):
                for x in range(6):
                    m.box(2.2, 3, 2.8, -17.5 + x * 7, -20.6, 22.4, "curtain", "roof", fit=True)
                m.box(2.4, 1.6, 4, -12, -13, 28, "concrete")
                m.box(2.4, 1.6, 4, 9, -13, 28, "concrete")
    m.spill(o, 5)


@far
def opera(m):
    """The stage of an old capital: a front of columns, a great green dome over the hall, and horses of bronze on the roof. 80 by 100 m, 62 m high."""
    m.box(84, 104, 3, 0, 2, 0, "ashlar", "paving")
    m.stairs(50, 3, 7, 6, 0, -57, 0)
    m.box(74, 70, 25, 0, 14, 3, "palace", "roof", fit=True)
    m.ledge(rect(74, 70, 0, 14), 26, 1.8, 2.2)
    m.box(56, 34, 36, 0, 30, 3, "ashlar", "roof")
    m.ledge(rect(56, 34, 0, 30), 37, 1.6, 2)
    m.arcade(56, 11, 7, 6, .3, 0, -34, 3, back="lamp")
    for i in range(8):
        m.column(14, 1.3, -26 + i * 7.43, -33, 14)
    m.box(58, 8, 3, 0, -31, 28, "marble")
    m.gable(58, 8, 8, 0, -31, 31, "tiles", "marble")
    m.lathe([(17, 28), (17, 38), (18, 39), (18, 40.4)], 28, "palace", 0, 2)
    m.dome(17, 15, 40.4, 28, 7, "tiles", 0, 2, 12, "gold")
    m.lathe([(3, 55), (3, 59), (3.6, 59.4), (0, 63)], 10, "gold", 0, 2)
    for s in (-1, 1):
        for k in range(2):
            with m.at(s * 24, -30 + k * 4, 31.6):
                m.box(2, 5, 3, 0, 0, 0, "marble")
                m.lathe([(0, 3), (1.4, 4), (1.2, 6), (0, 8)], 7, "gold")
    m.spill(rect(84, 104, 0, 2), 9)


@far
def old_tower(m):
    """A church of a forgotten faith, kept as a monument: two pointed towers of stone in front of a long nave. 34 by 76 m, 92 m high."""
    m.box(20, 58, 24, 0, 8, 0, "ashlar", "roof")
    m.gable(20, 58, 13, 0, 8, 24, "tiles", "ashlar")
    for s in (-1, 1):
        m.box(11, 11, 46, s * 10, -26, 0, "ashlar")
        m.loft([(ngon(5.6, 8, .39, s * 10, -26), 46), (ngon(5, 8, .39, s * 10, -26), 58), (ngon(.2, 8, .39, s * 10, -26), 92)], "tiles", cap="gold")
        for z in (14, 32):
            m.box(3, .3, 9, s * 10, -31.6, z, "curtain", base=True)
        if not m.far:
            for y in range(7):
                m.beam((s * 10, -12 + y * 8, 20), (s * 17, -12 + y * 8, 0), 1.2, "ashlar")
                m.box(2.4, 3, 18, s * 17, -12 + y * 8, 0, "ashlar")
                m.box(.3, 3, 12, s * 10.05, -8 + y * 8, 7, "lamp", base=True)
    m.box(9, 6, 26, 0, -25, 0, "ashlar", "roof")
    with m.at(0, -28.2, 18, tilt=90):
        m.lathe([(3.6, 0), (3.6, .4), (0, .4)], 16, "lampcool", smooth=False)


@far
def ruin(m):
    """A piece of a great broken wall of arches, three rows high, with fallen stones at its foot. 60 m long."""
    r = random.Random(8)
    m.box(66, 26, 1, 0, 0, 0, "ashlar", "paving")
    for row, (h, n) in enumerate(((12, 7), (11, 5), (10, 3))):
        z = 1 + sum((12, 11, 10)[:row])
        w = 8.4 * n
        x = -29.4 + w / 2
        m.arcade(w, h, n, 5, .3, x, -4, z, "ashlar", 6)
        with m.at(x, 1, 0, 180):
            m.arcade(w, h, n, .4, .3, 0, 0, z, "ashlar", 6)
        m.box(w, 5.4, .8, x, -1.4, z + h, "ashlar")
    for i in range(16 if not m.far else 5):
        s = r.uniform(1.4, 3.4)
        with m.at(r.uniform(-24, 30), r.uniform(-10, -3), .8, r.uniform(0, 90), tilt=r.uniform(-16, 16)):
            m.box(s * 1.5, s, s * .8, 0, 0, 0, "ashlar")


# ---------------------------------------------------------------- white hills, islands and beaches

def hill_house(seed):
    @far
    def make(m):
        """White cubes stacked up a slope, with terraces, blue domes and stairs. About 30 m wide."""
        r = random.Random(seed)
        for i in range(8 if not m.far else 5):
            w, d, h = r.uniform(8, 13), r.uniform(7, 11), r.choice((6, 7.5, 9))
            x, y = r.uniform(-10, 10), -9 + i * 2.4
            z = i * 2.5
            m.box(w, d, h + z + 3, x, y, -3, "marble", "paving", bevel=.3)
            m.parapet(rect(w, d, x, y), h + z, .9, .35, "marble")
            for k in range(max(1, int(w / 3.6))):
                if not m.far:
                    m.box(1.1, .16, 1.9, x - w / 2 + 2 + k * 3.4, y - d / 2 - .04, z + h - 3.4, r.choice(("curtain", "lamp", "tiles")), base=True)
            if r.random() < .34:
                m.lathe([(3.4, h + z), (3.4, h + z + 1.4)], 14, "marble", x, y)
                with m.on(own=1):
                    m.dome(3.5, 3.2, h + z + 1.4, 14, 5, "paint", x, y)
            elif r.random() < .5:
                citrus(m, x + 1, y, h + z, .7)
        m.stairs(2.4, 16, 20, 20, 14, -14, 0, "marble")
        m.spill(rect(24, 22), 6)
    make.__name__ = f"hill{seed}"
    return make


@far
def aqueduct(m):
    """48 m of a water bridge on tall arches, 34 m high, along x."""
    m.arcade(48, 22, 3, 5, .26, 0, -2.5, 0, "ashlar", 8, spring=.7)
    with m.at(0, 2.5, 0, 180):
        m.arcade(48, 22, 3, .3, .26, 0, 0, 0, "ashlar", 8, spring=.7)
    m.arcade(48, 9, 6, 4, .26, 0, -2, 22, "ashlar", 6)
    with m.at(0, 2, 0, 180):
        m.arcade(48, 9, 6, .3, .26, 0, 0, 22, "ashlar", 6)
    m.box(48, 5, 2.6, 0, 0, 31, "ashlar", "tiles")
    m.box(48, 6, .5, 0, 0, 30.8, "marble", base=True)


@far
def stilt_villa(m):
    """A villa over the water on slim posts, with a wide roof and a deck. The water is at 0, the deck at 4 m."""
    for x in (-9, 0, 9):
        for y in (-7, 7):
            m.tube([(x, y, -6), (x, y, 4)], .3, 6, "rust")
    m.box(24, 20, .5, 0, 0, 3.6, "paving", base=True)
    m.box(13, 11, 4.2, 2, 2, 4.1, "curtain", "marble", fit=True)
    for x in (-5, 9):
        m.box(1, 11, 4.4, x, 2, 4.1, "marble")
    m.hip(15, 13, 6.5, 2, 2, 8.3, "tiles", 2.6)
    with m.on(own=1):
        p = [(-11, -9, 7), (-5, -9, 7), (-5, -3, 7.8), (-11, -3, 7.8)]
        m.quad(*p, None, "cloth")
        m.quad(*p[::-1], None, "cloth")
    m.box(5, 3, .12, -8, 6, 4.1, "lampcool")
    m.lights([(-11, -9, 5.4), (11, -9, 5.4)], .3)
    m.stairs(3, 4, 5, 6, 8, -15, .1, "paving")


@far
def stilt_shack(m):
    """Homes of sea farmers: patched boxes on posts, with nets and a boat ramp. The water is at 0."""
    r = random.Random(6)
    with m.on(dirt=.6):
        for x in (-10, -3, 4, 11):
            for y in (-6, 6):
                m.tube([(x, y, -5), (x, y, 4)], .28, 5, "rust")
        m.box(28, 17, .4, 0, 0, 3.4, "rust", "corrugated", base=True)
        for i, (x, y, w, d, h) in enumerate(((-7, 2, 10, 9, 4), (4, 3, 9, 8, 7.5), (11, -1, 6, 9, 4))):
            m.box(w, d, h, x, y, 3.8, ("patch", "slum", "corrugated")[i], "corrugated", fit=True)
            m.box(w + 1, d + 1, .25, x, y, 3.8 + h, "corrugated", base=True)
        for i in range(4):
            m.beam((-13 + i * 3, -8, 3.8), (-13 + i * 3, -8, 7.5), .16, "rust")
        m.beam((-13, -8, 7.2), (-4, -8, 7.2), .12, "rust")
        for i in range(3):
            p = [(-12.8 + i * 3, -8, 4.4), (-10.4 + i * 3, -8, 4.4), (-10.4 + i * 3, -8, 7.1), (-12.8 + i * 3, -8, 7.1)]
            m.quad(*p, None, "cloth")
            m.quad(*p[::-1], None, "cloth")
    m.lights([(-13, -8, 7.8), (8, -7, 6)], .25)


# ---------------------------------------------------------------- Asia, Ganymede, Titan, Mercury

def neon_tower(seed, w, floors):
    @far
    def make(m):
        """A tower of a megacity in tiers, each with a lit eave, and boards of light from top to bottom."""
        r = random.Random(seed)
        z, k = 0, w
        m.box(w + 10, w + 10, 9.2, 0, 0, 0, "shops", "roof", fit=True)
        z = 9.2
        t = 0
        while k > w * .42:
            h = floors * 3.75 * (1 - t * .13)
            m.prism(cut(k, k, k * .14), z, z + h, ("curtain", "strip", "panel")[(seed + t) % 3], True, "roof")
            z += h
            e = cut(k, k, k * .14)
            m.loft([(e, z), (grow(e, 4.4), z + .8), (grow(e, 4.8), z + 1.8), (grow(e, -1), z + 4.6)], "tiles", cap="roof")
            m.loft([(grow(e, 4.84), z + .9), (grow(e, 4.84), z + 1.7)], ("lampred", "lamp", "lampcool")[seed % 3])
            z += 4.6
            k *= .84
            t += 1
        m.loft([(ngon(3, 6), z), (ngon(.3, 6), z + 26)], "gold", cap="gold")
        for a in range(4):
            with m.at(0, 0, 0, a * 90):
                m.sign(w * .24, w * .9, r.uniform(-.2, .2) * w, -w / 2 - .5, 16, 0)
                if not m.far:
                    m.sign(w * .16, w * .16, r.uniform(-.3, .3) * w, -w / 2 - 5.2, 3, 0)
        m.spill(rect(w + 10, w + 10), 8, power=1.4)
    make.__name__ = f"neon{seed}"
    return make


@far
def hanging_palace(m):
    """A palace of marble that hangs on cables between two pylons, with carved columns above and gardens that trail below. 260 m wide, 190 m high."""
    for s in (-1, 1):
        m.loft([(rect(26, 40, s * 116), -20), (rect(20, 30, s * 112), 60), (rect(13, 18, s * 106), 168), (rect(16, 21, s * 106), 172), (rect(16, 21, s * 106), 180)], "ashlar", cap="marble")
        m.loft([(rect(8, 10, s * 106), 180), (rect(.5, .5, s * 106), 206)], "gold", cap="gold")
        for z in (40, 90, 130):
            m.box(1, .4, 14, s * 112, -19 + z * .07, z, "lampcool", base=True)
        for y in (-20, 20):
            for i in range(6 if not m.far else 3):
                x = s * (84 - i * (14 if not m.far else 28))
                m.beam((s * 104, y * .4, 172), (x, y, 92), .7, "steel")
    m.prism(cut(180, 56, 10), 62, 66, "marble", cap="paving", base=True)
    m.loft([(cut(120, 36, 8), 48), (cut(180, 56, 10), 62)], "ashlar", base=True)
    m.box(150, 30, 24, 0, 6, 66, "palace", "roof", fit=True)
    m.ledge(rect(150, 30, 0, 6), 88, 2, 3)
    for i in range(17 if not m.far else 9):
        k = 17 if not m.far else 9
        m.column(20, 1.5, -76 + i * 152 / (k - 1), -14, 66)
    m.box(160, 10, 3.4, 0, -13, 86, "marble", "roof", base=True)
    m.box(60, 26, 20, 0, 6, 93, "palace", "roof", fit=True)
    m.gable(60, 28, 12, 0, 6, 113, "tiles", "marble")
    for x in (-54, 54):
        m.dome(10, 11, 93, 20, 6, "gold", x, 6, 8)
    r = random.Random(1)
    for i in range(34 if not m.far else 12):                       # gardens that hang over the edge
        x = r.uniform(-86, 86)
        h = r.uniform(5, 22)
        m.lathe([(0, 63 - h), (1.4, 64 - h * .6), (2.6, 65), (1.6, 68), (0, 69)], 5, "leaf", x, -27 + r.uniform(-1, 1), i)
    for i in range(9):
        m.lights([(-80 + i * 20, -26, 69)], .6)
    m.flag(12, 26, 0, -18.4, 86) if not m.far else None


@far
def leaf_tower(m):
    """A blue-green tower with gardens on every floor, slim as a stem, 150 m."""
    n = 11 if not m.far else 5
    m.lathe([(8, 0), (7, 146)], 14, "curtain")
    for i in range(n):
        z = 8 + i * 138 / n
        t = i / n
        r = 11 + 7 * math.sin(math.pi * (.18 + .72 * t))
        with m.at(3 * math.cos(i * 2.4) * (1 - t), 3 * math.sin(i * 2.4) * (1 - t), z):
            m.lathe([(7, 0), (r, 1.4), (r + .4, 2.6), (r - .6, 2.7), (7, 2.4)], 20, "marble")
            m.lathe([(r - 3, 2.6), (r - 1.4, 3.8), (r - 3.6, 4.6), (r - 5, 2.7)], 14, "leaf", turn=i)
            m.lathe([(r + .45, 1.5), (r + .45, 2)], 20, "lampcool", smooth=False)
            if not m.far:
                for k in range(5):
                    a = k * TAU / 5 + i
                    m.lathe([(.4, 3), (1.8, 5), (1.3, 7.6), (0, 9)], 6, "leaf", (r - 3) * math.cos(a), (r - 3) * math.sin(a), k)
    m.lathe([(7, 146), (4, 156), (.4, 176)], 14, "steel")
    m.spill(ngon(9, 14), 8, layer="lampcool")


@far
def lantern_tower(m):
    """A tower of Titan: bulbs of amber glass on a dark stem, lit all day, 130 m."""
    z = 0
    m.lathe([(13, 0), (10, 8), (5, 12)], 16, "concrete")
    m.lathe([(3.4, 8), (2.4, 120)], 10, "rust")
    for i, r in enumerate((13, 11.4, 9.6, 7.4)):
        z = 14 + sum((30, 27, 23)[:i])
        h = r * 1.9
        m.lathe([(3, z), (r * .8, z + h * .14), (r, z + h * .42), (r * .86, z + h * .76), (3, z + h)], 16, ("grid", "strip")[i % 2])
        m.lathe([(r * 1.02, z + h * .36), (r * 1.05, z + h * .42), (r * 1.02, z + h * .48)], 16, "lamp", smooth=False)
        for k in range(8 if not m.far else 0):
            with m.at(0, 0, 0, k * 45):
                m.strip([(3.2, 0, z), (r * .83, 0, z + h * .14), (r * 1.04, 0, z + h * .42), (r * .9, 0, z + h * .76), (3.2, 0, z + h)], .6, .5, "rust")
    m.lights([(0, 0, 122)], 2.4)
    m.spill(ngon(13, 16), 12, power=1.6)


@far
def lamp_mast(m):
    """A mast with a crown of lamps for a world without daylight, 46 m."""
    m.lathe([(2, 0), (1.2, 3), (.7, 42)], 8, "rust")
    for k in range(6):
        with m.at(0, 0, 0, k * 60):
            m.beam((0, 0, 42), (5, 0, 44), .3, "rust")
            m.lights([(5.4, 0, 43)], 1.1)
    m.lights([(0, 0, 46)], 1.4)
    m.pool(26, 0, 0, .15, 1.5)


@far
def shade_tower(m):
    """A tower of Mercury: a blade of glass behind a tall golden sail that keeps the noon away. The sail is to the back. 170 m."""
    m.loft([(cut(30, 18, 4, 0, -3), 0), (cut(26, 15, 3.4, 0, -3), 150)], "curtain", True, "steel")
    m.ledge(cut(30, 18, 4, 0, -3), 5, 1, 1.4, "gold")
    n = 10 if not m.far else 4
    f = lambda t, u: (u * (21 - 9 * t) , 12 + 5 * math.sin(math.pi * t) - 7 * (u * u) * .8, t * 178)
    for i in range(n):
        for j in range(4):
            a, b, u, v = i / n, (i + 1) / n, -1 + j * .5, -1 + (j + 1) * .5
            p = [f(a, u), f(a, v), f(b, v), f(b, u)]
            m.quad(*p, None, "steel")
            m.quad(*p[::-1], None, "gold")
    for t in (.25, .5, .75, .95):
        m.beam((0, 4, t * 150), (0, 15, t * 160), .9, "steel")
    m.spill(rect(30, 18, 0, -3), 7)


# ---------------------------------------------------------------- hills of the eagle, camps, harbors

@far
def eagle_gate(m):
    """Two eagles of pale stone with raised wings, 58 m high, on both sides of a road. Between them hangs the banner of the House."""
    for s in (-1, 1):
        with m.at(s * 26, 0, 0, s=(s, 1, 1)):
            m.loft([(rect(17, 19), 0), (rect(14, 16), 18), (rect(15.4, 17.4), 19), (rect(15.4, 17.4), 21)], "ashlar", cap="marble")
            m.lathe([(3, 21), (5, 26), (5.4, 32), (3.6, 38), (2.4, 41), (2.9, 44), (1.8, 47), (0, 47.6)], 12, "marble")
            m.loft([(rect(1.6, 1.2, 0, -2.4), 45.4), (rect(.3, .3, 0, -5.6), 43)], "gold", cap="gold")
            for w in (-1, 1):                                      # wings: feathers that fan out and up
                k = 9 if not m.far else 4
                for i in range(k):
                    a = math.radians(24 + i * 62 / (k - 1))
                    l = 26 - abs(i - k * .55) * 1.2
                    x0, z0 = w * 3.4, 37 - i * .9
                    d = (w * math.cos(a), math.sin(a))
                    e = (-d[1] * w, abs(d[0]))
                    p = [(x0 - e[0] * 1.4, 1 + i * .16, z0 - e[1] * 1.4), (x0 + d[0] * l * .9 - e[0] * 1.7, 1.6 + i * .16, z0 + d[1] * l * .9 - e[1] * 1.7), (x0 + d[0] * l, 1.6 + i * .16, z0 + d[1] * l), (x0 + e[0] * 1.4, 1 + i * .16, z0 + e[1] * 1.4)]
                    q = p if w > 0 else p[::-1]
                    m.quad(*q, None, "marble")
                    m.quad(*q[::-1], None, "marble")
            m.pool(12, 0, -12)
    m.beam((-19, 0, 20), (19, 0, 20), 1.6, "gold")
    m.flag(20, 15, 0, 0, 19.4)


@far
def long_hall(m):
    """A great hall under a steep roof with ribs of gold, its windows bright: the hearth of an old mountain House. 44 by 120 m, 52 m high."""
    m.box(56, 132, 4, 0, 0, 0, "ashlar", "paving")
    m.stairs(26, 4, 8, 8, 0, -74, 0, "marble")
    m.box(40, 116, 20, 0, 0, 4, "ashlar", "roof")
    m.gable(44, 122, 28, 0, 0, 23, "roof", "palace", 2)
    n = 9 if not m.far else 4
    for i in range(n):
        y = -54 + i * 108 / (n - 1)
        for s in (-1, 1):
            m.loft([(rect(6, 3, s * 23, y), 4), (rect(3, 2.4, s * 21.4, y), 25)], "marble", cap="marble")
            if i < n - 1:
                m.box(.4, 7, 13, s * 20.1, y + 54 / (n - 1), 8, "lamp", base=True)
            m.beam((s * 24.4, y, 21.6), (0, y, 52.4), .9, "gold")
    m.box(10, .6, 16, 0, -58.4, 4, "gold", base=True)
    for s in (-1, 1):
        m.column(18, 1.6, s * 9, -62, 4)
    m.box(26, 8, 3, 0, -62, 22, "marble")
    m.beam((0, -63, 52), (0, 63, 52), 1.2, "gold")
    with m.on(own=1):
        for s in (-1, 1):
            m.box(5, .3, 14, s * 15, -58.3, 7, "paint", base=True)
    m.spill(rect(56, 132), 9)


@far
def tents(m):
    """Two rows of long army tents with a lane between them. 40 by 34 m."""
    for x in (-13, 0, 13):
        for s in (-1, 1):
            with m.at(x, s * 9.4, 0):
                a = [(-4.6, 0), (-4.2, 2.4), (0, 4.6), (4.2, 2.4), (4.6, 0)]
                for (p, z), (q, w) in zip(a, a[1:]):
                    m.quad((p, 7, z), (p, -7, z), (q, -7, w), (q, 7, w), None, "cloth")
                for y in (-7, 7):
                    f = [(p, y, z) for p, z in a]
                    m.face(f[::-1] if y < 0 else f, None, "cloth")
                m.box(1.8, .2, 2.3, 0, -7.1 if s < 0 else 7.1, 0, "lamp", base=True)
                with m.on(own=1):
                    m.box(1.2, 14.1, .12, 0, 0, 4.5, "paint", base=True)
    for x in (-19, 19):
        m.beam((x, 0, 0), (x, 0, 7), .18, "steel")
        m.lights([(x, 0, 7.2)], .3)
        m.pool(9, x, 0)


@far
def watch_mast(m):
    """A watch tower on four legs with a searchlight, 34 m."""
    m.truss((0, 0, 0), (0, 0, 26), 5, 7, .4, "steel")
    m.prism(cut(9, 9, 2), 26, 31, "strip", True, "armor", base=True)
    m.box(10, 10, .8, 0, 0, 31, "armor", base=True)
    m.box(2, 1.4, 1.8, 0, -5.4, 32, "lampcool")
    m.box(1.2, 1.2, 3, 0, 0, 31.8, "steel")
    m.lights([(0, 0, 35)], .4, "lampred")


@far
def count_house(m):
    """A counting-house on a quay: five narrow fronts with gables and hoists, silver roofs, 44 m wide."""
    r = random.Random(12)
    for i in range(5):
        x, h = -17.6 + i * 8.8, r.choice((18.75, 22.5, 22.5, 26.25))
        m.box(8.6, 24, h, x, 0, 0, ("palace", "grid", "palace", "strip", "grid")[i], "steel", fit=True)
        if not m.far:
            p = [(-4.3, 0), (4.3, 0), (4.3, 2), (3, 2.2), (2.8, 5), (1.4, 5.4), (1.2, 7.4), (-1.2, 7.4), (-1.4, 5.4), (-2.8, 5), (-3, 2.2), (-4.3, 2)]
            m.face([(x + a, -12.05, h + b) for a, b in p], None, "marble")
            m.face([(x + a, -11.4, h + b) for a, b in p[::-1]], None, "marble")
            m.beam((x, -11, h + 5.6), (x, -14, h + 5.6), .26, "rust")
        m.gable(8.6, 23, 6.2, x, .4, h, "steel", "marble", .1)
        if i in (1, 3):
            with m.on(own=1):
                m.box(1.6, .2, 7, x, -12.2, h - 9, "paint", base=True)
    m.awnings(-22, 22, -12, 4, 4.4)
    m.spill(rect(44, 24), 6)


def containers(m):
    """Stacks of freight, 28 by 14 m."""
    r = random.Random(3)
    for i in range(4):
        for j in range(2):
            for k in range(r.randint(1, 4)):
                with m.on(own=1 if r.random() < .16 else 0, dirt=r.uniform(.1, .6)):
                    m.box(6.2, 5.8 / 2, 2.7, -10.5 + i * 7, -3.4 + j * 6.4, k * 2.75, r.choice(("corrugated", "corrugated", "rust", "paint")), base=False)
                    m.box(6.2, 5.8 / 2, 2.7, -10.5 + i * 7, -3.4 + j * 6.4 + 2.95, k * 2.75, r.choice(("corrugated", "rust")), base=False)


MODELS = {
    "needle_a": needle_a, "needle_b": needle_b, "needle_c": needle_c, "needle_d": needle_d, "needle_guard": needle_guard, "dock_arm": dock_arm,
    "cages_a": cages(1), "cages_b": cages(2), "cages_c": cages(3), "hang_market": hang_market,
    "lattice": lattice, "dock_pod": dock_pod, "welder": welder, "hull_ribs": hull_ribs, "yacht": yacht,
    "raa_home": raa_home, "plain_a": plain_house(1, 18, 12), "plain_b": plain_house(2, 26, 14), "sea_castle": sea_castle,
    "silo_a": silo_a, "silo_b": silo_b, "pivot_field": pivot_field, "launch_tower": launch_tower, "heliostat": heliostat, "sun_tower": sun_tower,
    "furnace": furnace, "goliath": goliath, "sphere_tank": sphere_tank, "old_block": old_block, "opera": opera, "old_tower": old_tower, "ruin": ruin,
    "hill_a": hill_house(1), "hill_b": hill_house(2), "hill_c": hill_house(4), "aqueduct": aqueduct, "stilt_villa": stilt_villa, "stilt_shack": stilt_shack,
    "neon_a": neon_tower(0, 34, 9), "neon_b": neon_tower(1, 28, 12), "neon_c": neon_tower(2, 40, 7), "hanging_palace": hanging_palace, "leaf_tower": leaf_tower,
    "lantern_tower": lantern_tower, "lamp_mast": lamp_mast, "shade_tower": shade_tower, "eagle_gate": eagle_gate, "long_hall": long_hall,
    "tents": tents, "watch_mast": watch_mast, "count_house": count_house, "containers": containers,
}
