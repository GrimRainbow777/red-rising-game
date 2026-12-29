"""Models for the inner worlds: what makes the provinces of Earth, Venus and Mercury unlike each other.

Earth first (launch fields, towers on a river, farms, silo islands, old capitals), then Venus and Mercury.
"""
import math
import random

from kit import TAU, cut, far, grow, ngon, rect


def ringed(m, r, z, h=2.0, out=2.0, n=24, layer="steel", x=0, y=0):
    """A thick collar around something round."""
    m.lathe([(r, z), (r + out, z + h * .25), (r + out, z + h * .75), (r, z + h)], n, layer, x, y, smooth=False)


def cloth(m, p):
    """A piece of cloth that is seen from both sides."""
    m.face(p, None, "cloth")
    m.face(p[::-1], None, "cloth")


# ---------------------------------------------------------------- Africa: the last great launch fields

@far
def freighter(m):
    """A heavy lifter, 178 m high: a blunt old hull on seven engines, scorched at the foot. It stands on its engines at 0."""
    with m.on(dirt=.3):
        m.lathe([(17, 12), (22, 20), (23, 44), (23, 128), (20, 150), (12, 168), (4, 176), (0, 177)], 24, "armor")
    with m.on(dirt=.75):
        m.lathe([(23.2, 20), (23.4, 44)], 24, "rust")
    for z in (46, 74, 102, 128):
        ringed(m, 23, z, 2.4, 1.1, 24)
    for z0, z1, l in ((50, 72, "marble"), (78, 100, "marble"), (106, 110, "strip")):
        m.lathe([(23.25, z0), (23.25, z1)], 24, l, smooth=False)
    with m.on(own=1):
        m.lathe([(23.4, 114), (23.4, 125)], 24, "paint", smooth=False)
        for k in range(4):
            with m.at(0, 0, 0, k * 90 + 45):
                m.box(.5, .4, 26, 0, -23.7, 76, "paint")
    for k in range(4):                                              # fins that are legs as well
        with m.at(0, 0, 0, k * 90):
            m.loft([(rect(3, 10, 0, -27), 0), (rect(2.6, 16, 0, -26), 26), (rect(1.4, 3, 0, -23), 66)], "armor", cap="steel")
    for i in range(7):
        a, d = i * TAU / 6, 0 if i == 6 else 12.5
        m.lathe([(6, 2), (4.4, 8), (2.6, 13)], 12, "steel", d * math.cos(a), d * math.sin(a))
    m.lathe([(20.2, 143.5), (18.4, 153)], 24, "curtain", smooth=False)
    m.lights([(0, 0, 178)], 1.6, "lampred")


@far
def gantry(m):
    """The gantry of a heavy lifter: two towers of red steel, 196 m high, with bridges to the ship between them. It is 150 m wide and open to the front."""
    m.prism(cut(170, 150, 34), -2, 7, "concrete", cap="paving")
    m.box(34, 152, 7.4, 0, 0, 0, "concrete", "rust")
    with m.on(dirt=.3):
        for s in (-1, 1):
            m.truss((s * 58, 8, 7), (s * 58, 8, 186), 20, 16, 1.1, "paint")
            m.box(9, 9, 180, s * 58, 8, 7, "corrugated", "steel")
            for i, z in enumerate((44, 78, 112, 146)):
                m.box(34, 7, 5, s * 40, 5, z, "rust", "steel", base=True)
                m.box(8, 14, 9, s * 27.5, 4, z - 2, "strip", "steel", fit=True, base=True)
                m.box(26, 26, 1.2, s * 58, 8, z - 1.2, "steel", base=True)
            m.truss((s * 58, 8, 186), (s * 20, 8, 192), 6, 6, .5, "paint")
            m.beam((s * 58, 8, 200), (s * 20, 8, 194), .5, "steel")
            m.beam((s * 58, 8, 200), (s * 78, 8, 187), .5, "steel")
            m.box(12, 12, 7, s * 78, 8, 181, "concrete", base=True)
            m.beam((s * 58, 8, 190), (s * 78, 8, 187), 3, "paint")
            for y in (-52, 60):                                     # masts against lightning
                m.truss((s * 74, y, 7), (s * 74, y, 150), 4, 14, .4, "steel")
                m.lights([(s * 74, y, 152)], 1.2, "lampred")
            m.lathe([(9, 7), (9, 22), (6, 27), (0, 29)], 16, "marble", s * 76, 34)
            m.lights([(s * 58, 8, 202), (s * 58, -4, 100)], 1.3, "lampred")
            with m.on(own=1):
                m.box(12, .5, 26, s * 58, -5.4, 152, "paint", base=True)
    m.box(16, 5, 9, -50, -66, 7, "concrete", "roof")
    m.pool(58, 0, -6, 7.3, 1.5, "lampcool", 24)


@far
def acacia(m):
    """A flat tree of the dry grass, 9 m high and 15 m wide."""
    q = random.Random(4)
    m.tube([(0, 0, -.3), (.4, 0, 2.6), (.1, .2, 4)], .34, 6, "rock", r1=.24)
    cards = []
    for i in range(7):
        a, d = i * TAU / 6, 0 if i == 6 else 4.4
        x, y = d * math.cos(a), d * math.sin(a)
        m.tube([(.1, .2, 3.6), (x * .5, y * .5, 5.8), (x, y, 7.4)], .16, 4, "rock", r1=.07)
        for k in range(2):
            cards.append(((x, y, 7.9 + q.uniform(-.2, .3)), 6.4, 6.4, q.uniform(0, 180), 84 + k * 8, i % 2))
        cards.append(((x, y, 7.9), 6, 1.9, q.uniform(0, 180), 0, i % 2))
    m.leaves(cards)


def compound(seed):
    @far
    def make(m):
        """Homes of the launch crews: round houses of red earth under cones of straw, inside one wall. 34 m wide."""
        r = random.Random(seed)
        with m.on(dirt=.35):
            m.lathe([(16.6, 0), (16.6, 2.2), (16, 2.2), (16, 0)], 22, "concrete", sweep=.86)
            for i in range(5):
                a, d = i * TAU / 5 + seed, 9.6
                x, y, w, h = d * math.cos(a), d * math.sin(a), r.uniform(3.6, 4.8), r.uniform(3.2, 4.4)
                m.lathe([(w, 0), (w * .97, h)], 14, "concrete", x, y)
                m.lathe([(w + 1.3, h - .7), (w * .5, h + 2.4), (.3, h + 4.4), (0, h + 4.5)], 14, "tiles", x, y)
                m.lathe([(w + 1.3, h - .7), (w - .2, h - .5)][::-1], 14, "rust", x, y)
                with m.at(x, y, 0, math.degrees(math.atan2(-y, -x)) + 90):
                    m.box(1.2, .3, 2.2, 0, -w, 0, "lamp")
            m.tube([(0, 0, 0), (0, 0, 7)], .16, 5, "rust")
            m.box(3.6, .2, 1.8, 0, 0, 6.4, "steel")
        m.pool(7, 0, 0, .15, .8)
    make.__name__ = f"compound{seed}"
    return make


@far
def shade_market(m):
    """Stalls under wide wheels of cloth on one post each, 40 m long."""
    for i, (x, y, r, h) in enumerate(((-13, -3, 8, 6), (2, 4, 9.5, 7.6), (15, -4, 7, 5.6))):
        m.tube([(x, y, 0), (x, y, h + 2)], .3, 6, "rust")
        with m.on(own=1 if i == 1 else .25):
            n = 12
            for k in range(n):
                a, b = k * TAU / n, (k + 1) * TAU / n
                cloth(m, [(x + r * math.cos(a), y + r * math.sin(a), h - 1.4), (x + r * math.cos(b), y + r * math.sin(b), h - 1.4), (x, y, h + 1.4)])
        if not m.far:
            for k in range(5):
                a = k * TAU / 5
                with m.at(x + r * .6 * math.cos(a), y + r * .6 * math.sin(a), 0, math.degrees(a)):
                    m.box(2.6, 1.2, 1, 0, 0, 0, "rust", "cloth")
                    m.box(.8, .7, .5, .5, 0, 1, "corrugated")
        m.lights([(x + 1, y, h - 1)], .3)


# ---------------------------------------------------------------- Asia: towers without end on a brown river

def hive(seed, w, d, floors, holes):
    @far
    def make(m):
        """A slab where forty thousand people live, with whole gardens left open between its floors."""
        r = random.Random(seed)
        h = floors * 3.75
        m.box(w + 6, d + 8, 9.2, 0, 0, 0, "shops", "roof", fit=True)
        n = 5
        s = w / n
        for i in range(n):
            x, z, top = -w / 2 + (i + .5) * s, 9.2, 9.2 + h * r.uniform(.84, 1.04)
            cuts = sorted(9.2 + h * v for v in r.sample([.2, .32, .45, .58, .7, .82], holes))
            for c in cuts + [top]:
                m.box(s - (.0 if i % 2 else 1.2), d - (0 if i % 2 else 3), c - z, x, 0, z, ("grid", "patch", "strip")[(seed + i) % 3], "roof", fit=True)
                if c < top:
                    for e in (-1, 1):
                        m.box(1.6, d * .8, 7.5, x + e * (s / 2 - 1.4), 0, c, "concrete")
                    m.box(s - 4, d - 1, .6, x, 0, c, "leaf", "leaf")
                    z = c + 7.5
            m.clutter(s - 2, d - 3, top, 3, x, 0, i, poor=True)
            if not m.far and i % 2 == 0:
                m.sign(5, 17, x, -d / 2 - .4, 14 + r.uniform(0, h * .4), 0)
        for e in (-1, 1):                                          # stairs that hang on both ends
            m.truss((e * (w / 2 + 2.4), 0, 9), (e * (w / 2 + 2.4), 0, 9 + h * .84), 4, 16, .4, "rust")
        m.lights([(-w / 2 + s / 2, 0, 9 + h * 1.12), (w / 2 - s / 2, 0, 9 + h * 1.12)], 1, "lampred")
        m.spill(rect(w + 6, d + 8), 9, power=1.4)
    make.__name__ = f"hive{seed}"
    return make


def hull(m, l, w, h, z=-1.2, layer="rust", deck="paving", bow=.32):
    """A boat of l by w meters with its bow to the front."""
    lo = [(-w * .38, l / 2), (-w * .4, -l * (.5 - bow)), (0, -l * .47), (w * .4, -l * (.5 - bow)), (w * .38, l / 2)]
    hi = [(-w * .5, l / 2 + .6), (-w * .5, -l * (.48 - bow)), (0, -l * .5), (w * .5, -l * (.48 - bow)), (w * .5, l / 2 + .6)]
    m.loft([(lo, z), (hi, z + h)], layer, cap=deck)


@far
def junk(m):
    """A trader on the river with three ribbed sails, 34 m long. The water is at 0."""
    with m.on(dirt=.3):
        hull(m, 34, 9, 4.4)
        m.box(8, 9, 4, 0, 12, 3, "patch", "tiles", fit=True)
        m.box(9.4, 10.4, .4, 0, 12, 7, "tiles")
    for x, y, h, w in ((0, -11, 15, 7), (0, -1, 22, 10), (0, 9.6, 14, 6)):
        m.tube([(x, y, 3), (x, y, h + 4)], .28, 5, "rust")
        n = 6 if not m.far else 2
        with m.on(own=.0 if y != -1 else .8):
            for i in range(n):
                a, b = i / n, (i + 1) / n
                f = lambda t: (w * (.92 + .3 * math.sin(t * 2.6)) * (1 - .45 * t * t))
                cloth(m, [(x + .4 - f(a) * .3, y + .3, 5 + a * h), (x + .4 + f(a) * .7, y + 1.4, 5 + a * h), (x + .4 + f(b) * .7, y + 1.4, 5 + b * h), (x + .4 - f(b) * .3, y + .3, 5 + b * h)])
                m.beam((x + .4 - f(b) * .3, y + .2, 5 + b * h), (x + .4 + f(b) * .7, y + 1.3, 5 + b * h), .2, "rust") if not m.far else None
    m.lights([(0, 16, 8), (0, -15, 5)], .4)


@far
def river_barge(m):
    """A long barge with freight and the home of its crew, 78 m. The water is at 0."""
    r = random.Random(2)
    with m.on(dirt=.5):
        hull(m, 78, 14, 3.6, bow=.12)
        for i in range(7):
            for x in (-3.2, 3.2):
                for k in range(r.randint(1, 3)):
                    with m.on(own=1 if r.random() < .15 else 0):
                        m.box(5.8, 7.4, 2.7, x, -26 + i * 8, 2.4 + k * 2.75, r.choice(("corrugated", "rust", "paint", "corrugated")))
        m.box(10, 9, 8, 0, 32, 2.4, "slum", "roof", fit=True)
        m.box(7, 6, 3.4, 0, 31, 10.4, "strip", "roof", fit=True)
        m.beam((-4, 26, 9), (4, 26, 9), .1, "rust")
        m.tube([(3, 35, 10), (3, 35, 17)], .7, 7, "paint")
    m.lights([(0, -37, 4), (0, 31, 15)], .5)


@far
def river_bridge(m):
    """A bridge on two gate towers with decks for trams above and markets below, 260 m long."""
    for s in (-1, 1):
        for y in (-9, 9):
            m.loft([(rect(7, 6, s * 62, y), -12), (rect(5, 4.4, s * 62, y * .9), 66)], "concrete", cap="roof")
        for z, w in ((20, 24), (46, 23), (64, 30)):
            m.box(6, w, 3, s * 62, 0, z, "concrete", "roof", base=True)
        m.box(12, 34, 1.2, s * 62, 0, 67, "tiles", base=True)
        m.hip(10, 32, 4, s * 62, 0, 68.2)
        n = 9 if not m.far else 4
        for y in (-9.6, 9.6):
            for i in range(1, n + 1):
                for e in (-1, 1):
                    m.beam((s * 62, y, 64), (s * 62 + e * i * 62 / n, y, 17), .5, "steel")
        m.lights([(s * 62, 0, 74)], 1.2, "lampred")
    m.box(262, 19, 2.6, 0, 0, 14, "steel", "paving", base=True)
    m.box(262, 12, 1.6, 0, 0, 5.4, "rust", "paving", base=True)
    for i in range(27 if not m.far else 7):
        k = 10 if not m.far else 40
        for y in (-6, 6):
            m.beam((-130 + i * k, y, 6), (-130 + (i + .5) * k, y, 14), .5, "rust")
            m.beam((-130 + (i + .5) * k, y, 14), (-130 + (i + 1) * k, y, 6), .5, "rust") if i < 26 else None
        if i % 2 == 0:
            m.lights([(-130 + i * k, -10, 17.6), (-130 + i * k, 10, 17.6)], .5)


# ---------------------------------------------------------------- the Americas: grain to the horizon

@far
def wheat_round(m):
    """A round field, 200 m across, with the tracks of the arm that waters it. Its color comes with the tint."""
    n = 40 if not m.far else 20
    m.lathe([(100, -1), (99, .9), (56, 1.0), (7, 1.08), (0, 1.1)], n, "concrete", smooth=False)
    if not m.far:
        for r in range(16, 100, 14):
            m.lathe([(r + .9, 1.12), (r, 1.12)], n, "rust", smooth=False)
    m.quad((0, -1.2, 1.16), (100, -1.2, 1.0), (100, 1.2, 1.0), (0, 1.2, 1.16), None, "rust")
    m.lathe([(1.6, 1), (1.2, 6), (0, 7)], 6, "steel")
    for i in range(6 if not m.far else 2):
        x = 16 + i * (14 if not m.far else 60)
        for y in (-1.6, 1.6):
            m.beam((x, y, 1), (x, 0, 5), .3, "steel")
    m.beam((0, 0, 5.4), (96, 0, 5), .8, "steel")


@far
def wheat_square(m):
    """A square field of 200 m in long strips, cut a little deeper where the harvester has been."""
    n = 10 if not m.far else 5
    w = 200 / n
    for i in range(n):
        m.box(w - (2 if not m.far else 0), 200, .9 if i % 5 != 2 else .35, -100 + (i + .5) * w, 0, 0, "concrete" if i % 5 != 2 or m.far else "corrugated")


@far
def harvester(m):
    """A harvester as wide as eight wagons, 30 m, with its driver high above the reel."""
    with m.on(dirt=.25):
        m.box(11, 13, 6, 0, 4, 2.4, "paint", "steel")
        m.box(8, 8, 3, 0, 7, 8.4, "corrugated", "steel")
        m.box(4.4, 3.4, 3, 0, -4.2, 6.6, "curtain", "roof", fit=True)
        m.box(30, 3, 1.4, 0, -8.5, .7, "steel")
        for x in (-15, 15):
            m.box(.5, 6, 3, x, -9.5, .4, "steel")
        m.beam((0, -2, 3.6), (0, -8, 1.8), 4, "steel")
        for i in range(6 if not m.far else 3):                      # the reel
            a = i * TAU / (6 if not m.far else 3)
            m.beam((-14.7, -11 + 1.8 * math.cos(a), 2.6 + 1.8 * math.sin(a)), (14.7, -11 + 1.8 * math.cos(a), 2.6 + 1.8 * math.sin(a)), .3, "paint")
        for x in (-6.4, 6.4):
            for y, r in ((0, 2.7), (9, 2)):
                m.tube([(x - 1.1, y, r), (x + 1.1, y, r)], r, 12, "rust", caps=True)
        m.tube([(5, 8, 10), (13, 4, 12.4)], .7, 7, "paint")
    with m.on(own=1):
        m.box(.3, 9, 2.6, 5.7, 4, 4, "paint")
    m.lights([(-2, -6, 6.4), (2, -6, 6.4)], .35, "lampcool")


@far
def mess_hall(m):
    """A long hall with a roof of tin where hundreds of field hands eat, open to the sides. 46 by 16 m."""
    with m.on(dirt=.4):
        m.box(46, 15, .5, 0, 0, 0, "concrete", "paving")
        with m.at(0, 0, 0, 90):
            m.gable(17, 47, 4, 0, 0, 5, "corrugated", "corrugated", 1)
        for i in range(8):
            for y in (-7.4, 7.4):
                m.beam((-22.4 + i * 6.4, y, .4), (-22.4 + i * 6.4, y, 5.2), .35, "rust")
        m.box(9, 15, 4.6, 18.4, 0, .4, "patch", fit=True)
        m.tube([(20, 3, 5), (20, 3, 13)], .5, 6, "rust")
        if not m.far:
            for i in range(5):
                for y in (-4, 0, 4):
                    m.box(5.4, .9, .1, -19 + i * 6.8, y, 1.2, "rust")
                    m.box(5.4, .4, .06, -19 + i * 6.8, y - .9, .9, "rust")
                    m.box(5.4, .4, .06, -19 + i * 6.8, y + .9, .9, "rust")
        for i in range(4):
            m.box(2.4, .5, .15, -19 + i * 9, 0, 4.8, "lamp", base=True)
    m.pool(13, -8, 0, .55, .8)


@far
def wind_pump(m):
    """A pump on a mast that the wind turns, 19 m."""
    m.truss((0, 0, 0), (0, 0, 15.6), 2.4, 6, .18, "rust")
    with m.on(dirt=.2):
        n = 14 if not m.far else 7
        for i in range(n):
            a, b = i * TAU / n, (i + .62) * TAU / n
            p = [(.6 * math.cos(a), -1.2, 16 + .6 * math.sin(a)), (3.6 * math.cos(a), -1, 16 + 3.6 * math.sin(a)), (3.6 * math.cos(b), -1.6, 16 + 3.6 * math.sin(b))]
            m.face(p, None, "steel")
            m.face(p[::-1], None, "steel")
        m.beam((0, -1.2, 16), (0, 5, 16), .2, "rust")
        m.box(.12, 2.4, 2, 0, 5, 15, "paint", base=True)
        m.lathe([(4, 0), (4, 2.4), (3.7, 2.4), (3.7, 1.8), (0, 1.8)], 14, "corrugated", 6, 0)


@far
def town_tank(m):
    """The water tank of a small town: a white ball with a cone below on six legs, 42 m."""
    m.lathe([(1.6, 0), (1.3, 25)], 10, "steel")
    m.lathe([(1.4, 24), (8.4, 30), (9, 34), (7, 39), (0, 42)], 20, "marble")
    ringed(m, 8.9, 32, 1, 1.2, 20)
    for i in range(6):
        a = i * TAU / 6
        m.beam((10.5 * math.cos(a), 10.5 * math.sin(a), 0), (8.2 * math.cos(a), 8.2 * math.sin(a), 31), .6, "steel")
        b = a + TAU / 6
        m.beam((9.6 * math.cos(a), 9.6 * math.sin(a), 14), (9.6 * math.cos(b), 9.6 * math.sin(b), 14), .3, "steel")
    with m.on(own=1):
        m.lathe([(9.06, 33.2), (8.8, 35.2)], 20, "paint", smooth=False)
    m.lights([(0, 0, 43)], .6, "lampred")


@far
def barn(m):
    """A red barn with a broken roof, a loft door and a small silo, 36 by 40 m."""
    a, d = 11, 38
    with m.on(dirt=.3):
        p = [(-a, 0), (a, 0), (a, 8), (a * .62, 14), (0, 17), (-a * .62, 14), (-a, 8)]
        m.face([(x, -d / 2, z) for x, z in p], None, "paint")
        m.face([(x, d / 2, z) for x, z in p][::-1], None, "paint")
        for i, (u, v) in enumerate(zip(p[1:], p[2:] + p[:1])):
            if i < 5:
                o = 1.0 if 0 < i < 4 else 0
                m.quad((u[0], -d / 2 - o, u[1]), (u[0], d / 2 + o, u[1]), (v[0], d / 2 + o, v[1]), (v[0], -d / 2 - o, v[1]), None, "corrugated" if o else "paint")
        m.box(6, .4, 7, 0, -d / 2 - .1, 0, "rust")
        for x in (-3.2, 0, 3.2):
            m.box(.35, .3, 7.2, x, -d / 2 - .3, 0, "marble")
        m.box(2.6, .4, 2.6, 0, -d / 2 - .1, 9.4, "lamp")
        m.lathe([(4, 0), (4, 17), (3, 19.4), (0, 21)], 16, "concrete", 16, -8)
        m.box(12, 8, 4, -16, 8, 0, "corrugated")


@far
def farm_house(m):
    """A house of boards with a porch and a brick chimney, 13 by 12 m."""
    m.box(11, 8, 6.6, 0, 1, .4, "patch", fit=True)
    m.box(13, 12, .4, 0, 0, 0, "concrete", "paving")
    with m.at(0, 1, 0, 90):
        m.gable(8, 11, 3.4, 0, 0, 7, "corrugated", "patch", .7)
    m.box(12, 3.2, .3, 0, -4.4, 3.4, "corrugated", base=True)
    for x in (-5.4, -1.8, 1.8, 5.4):
        m.beam((x, -5.7, .4), (x, -5.7, 3.4), .2, "marble")
    m.box(1.4, 1.4, 5, 4, 3, 6.4, "ashlar")
    m.pool(5, 0, -6, .15, .6)


@far
def grain_ship(m):
    """A hauler for grain on six legs, 128 m long, with open hatches and a flat nose. It stands at 0."""
    with m.on(dirt=.35):
        s = [(cut(34, 118, 9), 9), (cut(42, 128, 10), 15), (cut(42, 128, 10), 27), (cut(36, 120, 9), 32)]
        m.loft([(s[0][0], 8.6)] + s, "armor", cap="steel")
        m.face([(x, y, 8.6) for x, y in s[0][0]][::-1], None, "rust")
        for x in (-15, 15):
            for y in (-46, 0, 46):
                m.beam((x, y, 10), (x * 1.3, y, 1), 1.8, "steel")
                m.box(6, 8, 1, x * 1.3, y, 0, "rust")
        for i in range(5):
            m.box(20, 13, 2, 0, -34 + i * 17, 32, "rust", "crops" if i in (1, 2, 3) else "corrugated")
        m.box(24, 12, 9, 0, 52, 32, "strip", "steel", fit=True)
        m.box(28, 1, 5, 0, -63.8, 19, "curtain", fit=True, base=True)
        for x in (-13, 0, 13):
            m.tube([(x, 62, 19), (x, 71, 19)], 5, 12, "steel", r1=6, caps=True)
        with m.on(own=1):
            for x in (-21.2, 21.2):
                m.box(.4, 46, 8, x, -8, 17, "paint", base=True)
    m.lights([(-21, -60, 21), (21, -60, 21), (0, 58, 42)], .9, "lampred")


# ---------------------------------------------------------------- South Pacifica: silos and sea farms

def gray_row(seed):
    @far
    def make(m):
        """Small houses for the families of soldiers, wall to wall, each with its step, its chimney and a flag for a son or a daughter. 38 m long."""
        r = random.Random(seed)
        for i in range(5):
            x, h = -15.2 + i * 7.6, 5.2 + r.choice((0, 0, .8))
            with m.on(dirt=r.uniform(.2, .6)):
                m.box(7.5, 8.4, h, x, 1, 0, ("concrete", "patch", "corrugated", "concrete", "slum")[(i + seed) % 5], fit=True)
                m.gable(7.5, 8.4, 2.6, x, 1, h, "corrugated", "concrete", .3)
                m.box(1.3, .3, 2.3, x - 1.8, -3.3, .3, "paint")
                m.box(1.6, .3, 1.4, x + 1.4, -3.3, 1.4, "lamp")
                m.box(2.4, 1.6, .3, x - 1.8, -4, 0, "concrete")
                m.box(.9, .9, 2.4, x + 2.4, 3, h + .8, "ashlar")
            if (i + seed) % 2 == 0:
                m.tube([(x + 3.4, -3.6, 3), (x + 3.4, -5.6, 5)], .06, 4, "steel")
                with m.on(own=1):
                    cloth(m, [(x + 3.4, -5.5, 4.9), (x + 3.4, -4.2, 3.6), (x + 3.4, -4.2, 2), (x + 3.4, -5.5, 3.2)])
        if not m.far:
            for i in range(6):
                m.beam((-18 + i * 7.2, 9, 0), (-18 + i * 7.2, 9, 1.9), .12, "rust")
            m.beam((-18, 9, 1.8), (18, 9, 1.8), .05, "steel")
    make.__name__ = f"gray_row{seed}"
    return make


@far
def fish_ring(m):
    """Two rings of floats with nets and a path for the crew, 52 m wide each. The water is at 0."""
    with m.on(dirt=.3):
        for x in (-27, 27):
            n = 28 if not m.far else 14
            m.lathe([(24, -.6), (25, .5), (26, .5), (26, -.6)], n, "rust", x, 0, smooth=False)
            m.lathe([(24.2, .5), (22.6, .6), (22.6, -1)], n, "corrugated", x, 0, smooth=False)
            for i in range(0, n, 2):
                a = i * TAU / n
                m.beam((x + 25 * math.cos(a), 25 * math.sin(a), 0), (x + 24.6 * math.cos(a), 24.6 * math.sin(a), 2.4), .16, "steel")
                b = (i + 2) * TAU / n
                m.beam((x + 24.6 * math.cos(a), 24.6 * math.sin(a), 2.3), (x + 24.6 * math.cos(b), 24.6 * math.sin(b), 2.3), .08, "steel")
        m.box(9, 8, 1, 0, 0, 0, "rust", "corrugated")
        m.box(5, 5, 3.4, 0, 0, 1, "patch", "corrugated", fit=True)
        m.beam((2, 2, 1), (2, 2, 9), .25, "rust")
        m.beam((2, 2, 8.6), (13, 2, 7), .25, "rust")
    m.lights([(2, 2, 9.4)], .45)


@far
def kelp_lines(m):
    """A field of weed at sea: twelve lines of floats, 120 by 66 m."""
    r = random.Random(1)
    for i in range(12):
        y = -33 + i * 6
        m.beam((-60, y, .05), (60, y, .05), 1.5 if m.far else .9, "leaf")
        for k in range(16 if not m.far else 5):
            x = -58 + k * (7.7 if not m.far else 28)
            m.lathe([(0, -.4), (.8, .1), (0, .9)], 6, "paint" if (k + i) % 5 == 0 else "marble", x + r.uniform(-1, 1), y, smooth=False)


@far
def sea_stack(m):
    """A tall rock in the sea with a cap of grass and bent trees, 62 m."""
    r = random.Random(3)
    n = 11
    f = [r.uniform(.78, 1.2) for _ in range(n)]
    ring = lambda q, z, e=0: ([(q * f[i] * (1 + e * math.sin(i * 2.1 + z)) * math.cos(i * TAU / n), q * .8 * f[i] * math.sin(i * TAU / n)) for i in range(n)], z)
    m.loft([ring(23, -8), ring(17, 4, .1), ring(15, 18, .16), ring(14.6, 34, .1), ring(12.4, 47, .12), ring(10, 52)], "rock", cap="leaf")
    m.loft([ring(5.6, 50), ring(4, 56), ring(1.4, 60)], "rock", cap="leaf")
    cards = []
    for i in range(5):
        a = i * 1.5
        x, y = 7 * math.cos(a), 5 * math.sin(a)
        m.tube([(x, y, 51), (x + .8, y, 57)], .2, 4, "rock")
        cards += [((x + 1, y, 57 + k), 5 - k, 3.4, i * 40 + k * 70, 10, 2) for k in range(3)]
    m.leaves(cards)


@far
def beacon(m):
    """A lighthouse of white stone with a house at its foot, 37 m."""
    m.lathe([(4.6, 0), (3.2, 26)], 16, "marble")
    with m.on(own=1):
        m.lathe([(4.16, 9), (3.86, 15)], 16, "paint", smooth=False)
    ringed(m, 3.2, 26, 1, 1.4, 16)
    m.lathe([(2.2, 27), (2.2, 31)], 10, "lamp")
    m.lathe([(2.9, 31), (1.6, 33.4), (0, 34.4)], 12, "paint")
    m.box(13, 8, 4, 9, 0, 0, "concrete", fit=True)
    with m.at(9, 0, 0, 90):
        m.gable(8, 13, 2.8, 0, 0, 4, "corrugated", "concrete")


# ---------------------------------------------------------------- Europe: marble and music

@far
def stone_bridge(m):
    """An old bridge on five arches with lamps and statues, 128 m long and 17 m wide. The water is at 0, the road at 13 m."""
    for y, t in ((-8, 0), (8, 180)):
        with m.at(0, y, 0, t):
            m.arcade(120, 13, 5, 1, .22, 0, 0, -1.4, "ashlar", 9, spring=.36, key="ashlar")
    n = 9 if not m.far else 4                                       # the vaults between both faces
    w = 24
    r = w * .78 / 2
    for i in range(5):
        x = -48 + i * w
        a = [(x + r * math.cos(k * math.pi / n), 2.4 + r * .86 * math.sin(k * math.pi / n)) for k in range(n + 1)]
        for p, q in zip(a, a[1:]):
            m.quad((q[0], -7.4, q[1]), (q[0], 7.4, q[1]), (p[0], 7.4, p[1]), (p[0], -7.4, p[1]), None, "ashlar")
    for i in range(6):
        x = -60 + i * w
        m.prism([(x - 2.8, -8), (x, -12), (x + 2.8, -8), (x + 2.8, 8), (x, 12), (x - 2.8, 8)], -8, 7, "ashlar", cap="ashlar")
        for y in (-7.6, 7.6):
            m.box(2.2, 2.2, 3, x, y, 13, "ashlar", "marble")
            m.lathe([(.9, 16), (.7, 18), (1, 20), (.5, 21), (.55, 22), (0, 22.6)], 7, "tiles", x, y)
    m.box(128, 17.4, 1.7, 0, 0, 11.4, "ashlar", "paving")
    for y in (-8.4, 8.4):
        m.box(128, .5, 1.1, 0, y, 13, "marble")
    m.lights([(-60 + i * w + 12, y, 16.4) for i in range(5) for y in (-8, 8)], .45)
    for i in range(5):
        for y in (-8, 8):
            m.beam((-48 + i * w, y, 13), (-48 + i * w, y, 16.2), .16, "steel")


@far
def great_arch(m):
    """A gate of victory with three arches and a team of golden horses, 52 by 18 m, 46 m high."""
    for y, t in ((-8, 0), (8, 180)):
        with m.at(0, y, 0, t):
            m.arcade(18, 26, 1, 8, .24, 0, 0, 0, "marble", 12)
            for s in (-1, 1):
                m.arcade(16, 15, 1, 8, .34, s * 17, 0, 0, "marble", 10)
                m.box(16, 1.2, 9, s * 17, .6, 16.4, "marble")
            for x in (-24, -10, 10, 24):
                m.column(21, 1.2, x, -1.6, 1.6)
                m.box(3.4, 3.4, 1.8, x, -1.6, 0, "marble")
                m.box(2.6, 2.6, 3.4, x, -1.6, 22.8, "marble")
    m.box(52, 17, 2.4, 0, 0, 26, "marble")
    m.ledge(rect(52, 17), 27.4, 1.4, 1.4)
    m.box(48, 14, 8.6, 0, 0, 28.4, "ashlar", "marble")
    m.ledge(rect(48, 14), 36, 1, 1.2)
    with m.on(own=1):
        m.box(22, .3, 5, 0, -7.2, 30, "paint")
    for x in (-4.5, -1.5, 1.5, 4.5):
        with m.at(x, -2, 37):
            m.loft([(rect(1.3, 4), 1.8), (rect(1.5, 4.4), 3.4), (rect(.8, 1.4, 0, -2.4), 5.6)], "gold", cap="gold")
            for a in (-1.4, 1.4):
                m.box(.9, .4, 2, 0, a, 0, "gold")
    m.box(4, 3, 3, 0, 3.4, 37, "gold")
    m.lathe([(.8, 40), (1, 43), (.4, 44), (.5, 45.4), (0, 46)], 7, "gold", 0, 3.4)
    m.spill(rect(52, 18), 7)


@far
def victor(m):
    """A column with a golden figure, 48 m."""
    m.box(14, 14, 2, 0, 0, 0, "ashlar", "marble")
    m.box(9, 9, 7, 0, 0, 2, "marble")
    m.ledge(rect(9, 9), 8.4, .7, .8)
    m.column(28, 2.3, 0, 0, 9.4, 14)
    m.lathe([(1.4, 38), (1.1, 41), (1.5, 43), (.6, 44), (.8, 45.4), (0, 46.4)], 8, "gold")
    for s in (-1, 1):
        m.face([(0, .4, 43.4), (s * 4.4, .9, 46.8), (s * 3, .7, 41)][::s], None, "gold")
        m.face([(0, .4, 43.4), (s * 4.4, .9, 46.8), (s * 3, .7, 41)][::-s], None, "gold")


# ---------------------------------------------------------------- Venus: cool terraces, white beaches

@far
def terrace_palace(m):
    """A palace that steps back twice, with arcades, gardens on its roofs and a round temple on top. 104 by 52 m, 44 m high."""
    for w, d, y, z, h, n in ((104, 40, 6, 0, 13, 13), (68, 28, 10, 13, 11.2, 9)):
        m.box(w, d, h, 0, y, z, "palace", "paving", fit=True)
        m.arcade(w, h - 1, n, 3.4, .22, 0, y - d / 2 - 3.4, z, "marble", 8)
        m.box(w + 1, 4.6, 1, 0, y - d / 2 - 1.8, z + h - 1, "marble")
        for s in (-1, 1):
            m.green(w * .15, 4, s * w * .38, y - d / 2 + 4, z + h, 5, "marble")
            m.box(w * .1, 6, .3, s * w * .2, y - d / 2 + 4.6, z + h, "lampcool")
        m.parapet(rect(w + 1, 4.6, 0, y - d / 2 - 1.8), z + h, .9, .3, "marble")
    for i in range(10):
        a = i * TAU / 10
        m.column(9, .6, 10 * math.cos(a), 10 + 10 * math.sin(a), 24.4, 8)
    m.lathe([(12, 24.2), (12, 24.9), (0, 24.9)], 24, "marble", 0, 10, smooth=False)
    m.lathe([(11.4, 33.4), (11.8, 35), (10.4, 35.2)], 24, "marble", 0, 10, smooth=False)
    m.dome(10.4, 7.6, 35.2, 24, 6, "gold", 0, 10)
    m.lathe([(3.4, 24.9), (3.4, 30), (0, 31)], 10, "lamp", 0, 10)
    m.stairs(16, 3, 8, 8, 0, -26, -3)
    with m.on(own=1):
        for x in (-46, 46):
            m.box(3, .3, 9, x, -17.8, 3, "paint", base=True)
    m.spill(rect(104, 40, 0, 6), 7)


@far
def belvedere(m):
    """A round temple with a view and a pool in its floor, 26 m wide."""
    m.lathe([(13.4, -4), (13, .12)], 28, "marble")
    m.lathe([(13, .12), (0, .12)], 28, "paving", smooth=False)
    m.lathe([(5.4, .6), (0, .6)], 20, "lampcool", smooth=False)
    m.lathe([(6.2, .1), (6.2, .8), (5.4, .8), (5.4, .5)], 20, "marble", smooth=False)
    for i in range(12):
        a = i * TAU / 12
        m.column(10.3, .55, 11 * math.cos(a), 11 * math.sin(a), .1, 8)
    m.lathe([(10.2, 10.4), (12.2, 10.4), (12.4, 12), (9.6, 12.2), (9.6, 10.4), (10.2, 10.4)], 28, "marble", smooth=False)
    for i in range(12):                                             # an open crown of ribs
        a = i * TAU / 12
        m.beam((9.8 * math.cos(a), 9.8 * math.sin(a), 12), (1.6 * math.cos(a), 1.6 * math.sin(a), 18), .4, "gold")
    m.lathe([(2, 17.6), (2, 18.4), (0, 19.8)], 10, "gold")


@far
def shell_hall(m):
    """The hall of pleasures: a flower of white shells in three rings, with lit glass between them. 116 m wide, 60 m high."""
    m.lathe([(50, -5), (50, 2.4), (54, 2.4), (54, 3), (0, 3)], 32, "marble", smooth=False)
    k, rows = (8, 8) if not m.far else (4, 4)
    for ring, (n, r0, r1, r2, high) in enumerate(((9, 30, 47, 57, 21), (8, 24, 36, 38, 40), (6, 16, 24, 9, 60))):
        for s in range(n):
            a0, wide = (s + ring * .5) * TAU / n, TAU / n * .56

            def at(u, v, off=0):
                w = math.sin(math.pi * (.16 + .84 * v)) ** .7 if v < .999 else 0
                a = a0 + (u * 2 - 1) * wide * w
                d = (1 - v) ** 2 * r0 + 2 * v * (1 - v) * r1 * 1.14 + v * v * r2
                d *= 1 + .10 * (1 - (2 * u - 1) ** 2)
                return ((d + off) * math.cos(a), (d + off) * math.sin(a), 3 + high * v)
            with m.on(smooth=True):
                for j in range(rows):
                    for i in range(k):
                        u, u1, v, v1 = i / k, (i + 1) / k, j / rows, (j + 1) / rows
                        out, back = [at(u, v), at(u1, v), at(u1, v1), at(u, v1)], [at(u, v, -.8), at(u, v1, -.8), at(u1, v1, -.8), at(u1, v, -.8)]
                        if v1 > .999:
                            out, back = out[:3], back[:2] + back[3:]
                        m.face(out, None, "marble")
                        m.face(back, None, "marble")
    m.lathe([(28, 3), (27, 14), (20, 26), (8, 36), (0, 38)], 24, "curtain")
    m.lathe([(33, 3), (33, 5)], 24, "lamp", smooth=False)
    m.spill(ngon(50, 24), 16, power=1.5)


@far
def pleasure_barge(m):
    """A floating garden of three decks with pools, cloth and lanterns, 96 m long. The water is at 0."""
    hull(m, 96, 26, 6, -1.6, "marble", "paving", .26)
    with m.on(own=1):
        for s in (-1, 1):
            m.box(.3, 52, 1.2, s * 12.9, 20, 2.4, "paint")
    m.box(20, 48, 4.4, 0, 18, 4.4, "curtain", "paving", fit=True)
    m.box(24, 54, .5, 0, 17, 8.8, "marble", "paving", base=True)
    m.box(14, 30, 4.2, 0, 22, 9.3, "curtain", "paving", fit=True)
    m.box(18, 36, .5, 0, 21, 13.5, "marble", "paving", base=True)
    m.box(8, 16, .4, 0, -14, 4.4, "marble", "lampcool")
    m.box(9, 6, .4, 0, -2.6, 9.3, "marble", "lampcool")
    m.lathe([(5, 14), (5, 18)], 14, "curtain", 0, 24)
    m.dome(5.6, 3.4, 18, 16, 4, "gold", 0, 24)
    for i in range(6):
        for s in (-1, 1):
            y = -8 + i * 9
            m.beam((s * 11, y, 9), (s * 11, y, 13), .16, "gold")
            if i % 2 == 0:
                with m.on(own=.0 if s < 0 else .9):
                    cloth(m, [(s * 11.6, y, 12.6), (s * 11.6, y + 9, 12.6), (s * 7, y + 9, 13.6), (s * 7, y, 13.6)][::s])
    m.tube([(0, -26, 4), (0, -26, 24)], .3, 6, "gold")
    n = 9 if not m.far else 4
    m.lights([(0, -26 + i * 50 / n, 24 - 9 * math.sin(i / n * math.pi) * (1 if i < n else 0) - 3 * i / n) for i in range(n)], .55)
    m.lights([(s * 12.6, -4 + i * 8, 6.4) for i in range(7) for s in (-1, 1)], .4)


@far
def parasols(m):
    """A piece of beach with parasols, couches and a bar, 40 m long."""
    r = random.Random(5)
    for i in range(12):
        x, y = -18 + i % 6 * 7.2 + r.uniform(-1, 1), -4 + i // 6 * 7 + r.uniform(-1, 1)
        m.tube([(x, y, 0), (x, y, 2.9)], .06, 4, "gold")
        with m.on(own=1 if i % 3 == 0 else 0):
            for k in range(8 if not m.far else 4):
                a, b = k * TAU / (8 if not m.far else 4), (k + 1) * TAU / (8 if not m.far else 4)
                m.face([(x + 1.9 * math.cos(a), y + 1.9 * math.sin(a), 2.4), (x + 1.9 * math.cos(b), y + 1.9 * math.sin(b), 2.4), (x, y, 3.1)], None, "cloth")
        if not m.far:
            for s in (-1, 1):
                m.box(.7, 2, .35, x + s * 1, y - .4, 0, "marble")
    m.box(9, 3, 1.1, 0, 10, 0, "marble")
    m.lathe([(6.4, 3.4), (3, 5), (0, 5.8)], 10, "rust", 0, 10)
    m.tube([(0, 10, 0), (0, 10, 4)], .3, 5, "rust")
    m.lights([(3, 9, 3), (-3, 9, 3)], .3)


@far
def pump_house(m):
    """Pumps that keep the sea out of a shaft: three drums with pipes as thick as a man is tall. 40 by 24 m."""
    with m.on(dirt=.6):
        m.box(40, 24, 1.4, 0, 0, 0, "concrete", "paving")
        for i in range(3):
            x = -13 + i * 13
            m.tube([(x, 7, 5), (x, -3, 5)], 4, 14, "rust", caps=True)
            m.box(7, 9, 2.4, x, 2, 1.4, "concrete")
            m.tube([(x, -3, 5), (x, -8, 5), (x, -11, 1), (x, -18, -6)], 1.3, 9, "corrugated")
            ringed(m, 1.4, 8.6, .8, .5, 10, "steel", x, 2)
        m.box(38, 5, 9, 0, 9, 1.4, "corrugated", "roof", fit=True)
        m.truss((17, -6, 1), (17, -6, 26), 2.4, 8, .26)
    m.lights([(17, -6, 27), (-17, 6, 11)], .6, "lampred")


@far
def deep_crane(m):
    """A crane on the rim of a shaft, with a cage on its cable over the hole, 66 m high. It reaches 46 m to the front."""
    with m.on(dirt=.45):
        m.box(16, 16, 5, 0, 0, 0, "concrete", "steel")
        m.truss((0, 0, 5), (0, 0, 52), 7, 9, .6, "paint")
        m.box(10, 12, 6, 0, 1, 50, "strip", "steel", fit=True)
        m.truss((0, 0, 55), (0, -46, 60), 4.4, 10, .4, "paint")
        m.truss((0, 0, 55), (0, 20, 57), 4.4, 4, .4, "paint")
        m.box(8, 7, 6, 0, 20, 51, "concrete", base=True)
        for y in (-44, 19):
            m.beam((0, 0, 68), (0, y, 61), .4, "steel")
        m.beam((0, 0, 58), (0, 0, 68), 1, "paint")
        for x in (-1.4, 1.4):
            m.beam((x, -44, 60), (x, -44, -30), .22, "steel")
        m.box(7, 7, 8, 0, -44, -38, "rust", "steel", base=True)
        m.box(7.2, 7.2, 1, 0, -44, -34, "lamp", base=True)
    m.lights([(0, 0, 70), (0, -46, 63)], .8, "lampred")


# ---------------------------------------------------------------- Mercury: glass, shade and iron

def sail_tower(seed, h, w):
    @far
    def make(m):
        """A tower of golden glass, curved like a sail and open at the top, with gardens behind the glass."""
        n = 14 if not m.far else 5
        o = lambda k, t: [(-w * k, 3 * k + t), (-w * .5 * k, -w * .28 * k + t), (0, -w * .4 * k + t), (w * .5 * k, -w * .28 * k + t), (w * k, 3 * k + t), (w * .45 * k, w * .26 * k + t), (-w * .45 * k, w * .26 * k + t)]
        s = []
        for i in range(n + 1):
            t = i / n
            s.append((o(.62 + .42 * math.sin(math.pi * (.16 + t * .84)) ** .8 * (1 - .28 * t), -w * .34 * math.sin(t * math.pi)), 8 + t * (h - 8)))
        m.prism(ngon(w * .9, 12), 0, 8, "marble", cap="paving")
        for a, b in zip(s, s[1:]):
            m.ring([(x, y, a[1]) for x, y in a[0]], [(x, y, b[1]) for x, y in b[0]], ("curtain", "strip")[seed % 2], True)
        m.face([(x, y, s[-1][1]) for x, y in s[-1][0]], None, "leaf")
        for i in range(2, n, 3):
            q = grow(s[i][0], 1.1)
            m.loft([(q, s[i][1] - .7), (q, s[i][1] + .7)], "gold", cap="gold")
            m.loft([(grow(q, .1), s[i][1] - .2), (grow(q, .1), s[i][1] + .2)], "lamp")
        for e in (0, 4):                                            # two golden edges that rise above the roof
            p = [(x[0][e][0], x[0][e][1], x[1]) for x in s] + [(s[-1][0][e][0] * .9, s[-1][0][e][1], h * 1.11)]
            m.tube(p, 1.1, 5, "gold", r1=.3)
        m.lights([(s[-1][0][0][0] * .9, s[-1][0][0][1], h * 1.12)], 1, "lampred")
        m.spill(ngon(w * .9, 12), 10)
    make.__name__ = f"sail{seed}"
    return make


@far
def ring_house(m):
    """A house on a ring of the crater: four floors that step back to the hill, with vines and awnings, 34 by 26 m."""
    for i in range(4):
        d = 26 - i * 5.4
        m.box(34, d, 4.6, 0, 13 - d / 2, i * 4.6, ("shops", "curtain", "palace", "curtain")[i], "paving", fit=True)
        m.box(34.6, 5.8, .5, 0, 13 - d + 2.6, 4.4 + i * 4.6, "marble")
        if i < 3:
            m.green(12, 1.6, -8 + i * 5, 13 - d + 1.2, 4.9 + i * 4.6, 4, "marble")
    m.awnings(-16, 16, -13, 3.8, 4.4, .8, 2)
    m.dome(4, 3, 18.4, 12, 4, "gold", 9, 8)
    m.box(4, 3, .2, -8, 6, 18.5, "lampcool")
    m.spill(rect(34, 26), 5)


@far
def shade_wall(m):
    """A piece of the long walls that make shade: 120 m long and 38 m high, steel mirrors on the sunny side, lamps and ladders on the other. The front is in the shade."""
    m.quad((60, 16, 0), (-60, 16, 0), (-60, 1.2, 38), (60, 1.2, 38), None, "steel")
    m.quad((-60, 12, 0), (60, 12, 0), (60, -1.2, 38), (-60, -1.2, 38), None, "concrete")
    m.box(120, 2.6, 1, 0, 0, 38, "steel")
    for e in (-1, 1):
        m.face([(e * 60, 12, 0), (e * 60, 16, 0), (e * 60, 1.2, 38), (e * 60, -1.2, 38)][::e], None, "concrete")
    for i in range(7):
        x = -57 + i * 19
        with m.on(dirt=.3):
            m.face([(x - .8, -1, 34), (x - .8, 10, 0), (x - .8, -8, 0)], None, "concrete")
            m.face([(x + .8, -1, 34), (x + .8, -8, 0), (x + .8, 10, 0)], None, "concrete")
            m.quad((x - .8, -8, 0), (x + .8, -8, 0), (x + .8, -1, 34), (x - .8, -1, 34), None, "steel")
    for z in (11, 23):
        y = 12 - z * .347
        m.box(120, 3, .4, 0, y - 2.4, z, "rust", "steel", base=True)
        for i in range(12 if not m.far else 4):
            m.box(3, .4, .5, -55 + i * (10 if not m.far else 33), y - 1.6, z - .6, "lamp", base=True)
    with m.on(own=1):
        m.quad((-6, 6.4, 14.4), (6, 6.4, 14.4), (6, .6, 31), (-6, .6, 31), None, "paint")
    if not m.far:
        for i in range(6):
            m.pool(8, -50 + i * 20, 4, .2, .9)


@far
def low_hall(m):
    """A long hall under a round roof, half sunk into the plain, with one lit wall. 86 by 24 m, only 9 m high."""
    n = 8 if not m.far else 4
    a = [(12 * math.cos(math.pi - i * math.pi / n), 1.6 + 7.4 * math.sin(math.pi - i * math.pi / n)) for i in range(n + 1)]
    with m.on(dirt=.25):
        for (y0, z0), (y1, z1) in zip(a, a[1:]):
            m.quad((-43, y0, z0), (43, y0, z0), (43, y1, z1), (-43, y1, z1), None, "steel" if z0 > 5 else "concrete")
        for e in (-1, 1):
            m.face([(e * 43, y, z) for y, z in ([(-12, 0)] + a + [(12, 0)])][::-e], None, "concrete")
        m.box(86, .4, 1.6, 0, -12, 0, "concrete")
        m.box(86, .4, 1.6, 0, 12, 0, "concrete")
        for i in range(7):
            x = -39 + i * 13
            m.box(1.2, 25.6, 1.2, x, 0, 0, "concrete")
            m.box(7, 3.4, 4.6, x + 6.5, -11.2, 0, "strip", "roof", fit=True) if i < 6 else None
        for i in range(3):
            m.lathe([(1.4, 8), (1.4, 12), (2, 12.4), (0, 13)], 8, "vent", -28 + i * 28, 0)
        m.box(.5, 9, 5, 43, 0, 0, "lamp")
    with m.on(own=1):
        m.box(10, .4, 2, -30, -13.1, 2.4, "paint", base=True)
    m.pool(16, 0, -20, .15, .7)


def cliff_homes(seed):
    @far
    def make(m):
        """A cluster of homes that hangs on a wall of rock. The rock is at y = 0, the lowest beam 14 m below the floor. 40 m wide."""
        r, q = random.Random(seed), random.Random(seed)            # q for what only the near form has
        with m.on(dirt=.45):
            for f in range(3):
                z, x = f * 9, -19
                while x < 18:
                    w, d, h = r.uniform(7, 11), r.uniform(8, 14) - f, r.choice((4.6, 7.5, 8.4))
                    if r.random() < .84:
                        m.box(w - .6, d, h, x + w / 2, -d / 2, z, r.choice(("slum", "patch", "corrugated", "concrete", "grid")), "corrugated", fit=True)
                        m.box(w + .4, 2.2, .3, x + w / 2, -d - 1, z, "rust", base=True)
                        if not m.far:
                            m.beam((x + 1, -d - 2, z), (x + 1, 0, z - 11), .4, "rust")
                            m.beam((x + 1, -d - 2, z), (x + 1, -d - 2, z + 1.1), .12, "rust")
                            m.beam((x + 1, -d - 2, z + 1.1), (x + w, -d - 2, z + 1.1), .1, "rust")
                            if q.random() < .3:
                                m.lights([(x + w / 2, -d - 1.6, z + 3)], .35)
                            if q.random() < .26:
                                with m.on(own=1 if q.random() < .5 else 0):
                                    cloth(m, [(x + 1, -d - 2.1, z + .9), (x + 3, -d - 2.1, z + .9), (x + 3, -d - 2.1, z - 2.6), (x + 1, -d - 2.1, z - 2.6)])
                    x += w
                m.box(40, 9, .5, 0, -4.5, z - .5, "rust", base=True)
            m.beam((-16, -10, 0), (-16, 0, -14), .8, "rust")
            m.beam((15, -10, 0), (15, 0, -14), .8, "rust")
            for i in range(3):
                m.tube([(-12 + i * 12, -.8, -14), (-12 + i * 12, -.8, 27)], .5, 5, "rust")
    make.__name__ = f"cliff_homes{seed}"
    return make


@far
def wheel_digger(m):
    """A digger with a wheel of buckets, 176 m long and 62 m high. The wheel is in front, the wagon of its belt behind."""
    with m.on(dirt=.5):
        for x in (-13, 13):
            for y in (-8, 10):
                m.box(7, 14, 5, x, y, 0, "rust", "steel")
        m.lathe([(13, 5), (13, 9)], 20, "steel", smooth=False)
        m.box(24, 26, 9, 0, 2, 9, "corrugated", "steel", fit=True)
        m.box(9, 7, 6, 8, -14, 14, "strip", "steel", fit=True)
        m.truss((0, 4, 18), (0, 10, 60), 9, 7, .8, "paint")
        m.truss((0, -6, 20), (0, -78, 16), 7, 12, .7, "paint")
        m.truss((0, 14, 24), (0, 88, 30), 7, 12, .6, "paint")
        m.box(4, 78, 1, 0, -42, 22, "rust", base=True)
        m.box(4, 72, 1, 0, 52, 32, "rust", base=True)
        for x in (-3, 3):
            for y, z in ((-74, 20), (-40, 22), (84, 33), (46, 31)):
                m.beam((x, 10, 60), (x, y, z), .5, "steel")
        m.box(16, 12, 10, 0, 34, 34, "concrete", "steel", base=True)
        n = 12 if not m.far else 8
        for x in (-2.4, 2.4):                                       # the wheel
            p = [(x, -86 + 14 * math.cos(i * TAU / n), 16 + 14 * math.sin(i * TAU / n)) for i in range(n)]
            for i in range(n):
                m.beam(p[i], p[(i + 1) % n], 1.2, "steel")
                if i % 2 == 0:
                    m.beam(p[i], (x, -86, 16), .8, "paint")
        for i in range(n):
            a = (i + .5) * TAU / n
            with m.at(0, -86, 16, tilt=math.degrees(a)):
                m.box(6.4, 4, 3.4, 0, 14.6, -1.7, "rust")
        m.box(8, 5, 5, 0, -84, 13.5, "steel")
        m.truss((0, 88, 28), (0, 90, 0), 5, 6, .5, "rust")
    with m.on(own=1):
        for x in (-12.2, 12.2):
            m.box(.3, 14, 5, x, 2, 11, "paint", base=True)
    m.lights([(0, 10, 62), (0, -100, 24), (0, 88, 36)], 1, "lampred")
    m.lights([(-4, -60, 15), (4, -60, 15)], .8, "lampcool")


@far
def gallery_mouth(m):
    """The mouth of a gallery in a wall of rock, 30 m wide, with rails, lamps and a rusted frame. The rock is at y = 0."""
    with m.on(dirt=.5):
        m.arcade(30, 20, 1, 7, .34, 0, -2, 0, "concrete", 10, back="armor")
        m.box(30, 3, 3, 0, -1, 20, "rust", base=True)
        for x in (-2.4, 2.4):
            m.box(.4, 16, .3, x, -8, 0, "steel")
        m.box(4.4, 7, 3.4, 0, -9, .5, "rust", "rock")
        for x in (-12, 12):
            m.beam((x, -3, 0), (x, -3, 20), 1.6, "rust")
        for i in range(5):
            m.box(1.6, .4, .8, -8 + i * 4, -2.6, 17.6 - abs(i - 2) * 1.4, "lamp", base=True)
    m.pool(13, 0, -9, .2, 1.2)


@far
def cliff_lift(m):
    """A piece of a lift on a cliff, 60 m high: two rails, crossbars and a cabin. The rock is at y = 0."""
    with m.on(dirt=.35):
        for x in (-4, 4):
            m.beam((x, -2.4, 0), (x, -2.4, 60), .8, "steel")
        for i in range(11 if not m.far else 4):
            z = i * (6 if not m.far else 20)
            m.beam((-4, -2.4, z), (4, -2.4, z), .4, "rust")
            m.beam((-4, -2.4, z), (-4, 0, z), .4, "rust")
            m.beam((4, -2.4, z), (4, 0, z), .4, "rust")
        m.box(9, 6, 5, 0, -6, 24, "strip", "steel", fit=True, base=True)
        m.box(9.6, 6.6, .4, 0, -6, 23.6, "lamp", base=True)
        m.beam((0, -5, 29), (0, -3, 60), .2, "steel")


MODELS = {
    "freighter": freighter, "gantry": gantry, "acacia": acacia, "compound_a": compound(1), "compound_b": compound(2), "shade_market": shade_market,
    "hive_a": hive(1, 96, 24, 46, 2), "hive_b": hive(2, 74, 22, 58, 3), "hive_c": hive(3, 112, 26, 34, 2), "junk": junk, "river_barge": river_barge, "river_bridge": river_bridge,
    "wheat_round": wheat_round, "wheat_square": wheat_square, "harvester": harvester, "mess_hall": mess_hall, "wind_pump": wind_pump, "town_tank": town_tank, "barn": barn, "farm_house": farm_house, "grain_ship": grain_ship,
    "gray_row_a": gray_row(1), "gray_row_b": gray_row(2), "fish_ring": fish_ring, "kelp_lines": kelp_lines, "sea_stack": sea_stack, "beacon": beacon,
    "stone_bridge": stone_bridge, "great_arch": great_arch, "victor": victor,
    "terrace_palace": terrace_palace, "belvedere": belvedere, "shell_hall": shell_hall, "pleasure_barge": pleasure_barge, "parasols": parasols, "pump_house": pump_house, "deep_crane": deep_crane,
    "sail_tower_a": sail_tower(1, 190, 21), "sail_tower_b": sail_tower(2, 132, 18), "ring_house": ring_house, "shade_wall": shade_wall, "low_hall": low_hall,
    "cliff_homes_a": cliff_homes(1), "cliff_homes_b": cliff_homes(2), "cliff_homes_c": cliff_homes(3), "wheel_digger": wheel_digger, "gallery_mouth": gallery_mouth, "cliff_lift": cliff_lift,
}
