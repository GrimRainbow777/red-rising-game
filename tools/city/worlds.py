"""What single worlds need: ice, sea, fire, orbit, stations and farms."""
import math
import random

from kit import TAU, cut, far, grow, ngon, rect


def water(m, pts, z):
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(x, y, z) for x, y in pts], [(x / 10, y / 10) for x, y in pts])


@far
def ice_dome(m):
    """A glass dome over a small quarter with gardens. 70 m across."""
    m.lathe([(37, 0), (37, 3), (35, 5), (33.6, 5), (33.6, 3.4)], 40, "steel", smooth=False)
    m.face([(x, y, 3.4) for x, y in ngon(33.6, 40)], None, "paving")
    with m.on(own=1):
        m.lathe([(37.1, 1), (37.1, 2.4)], 40, "paint")
    m.glass_dome(34, 24, 5, 40, 8, frame="steel", ribs=20, hoops=3)
    r = random.Random(1)
    for i in range(9):
        a, d = i * TAU / 9 * 1.0 + .3, (10, 21)[i % 2] + r.uniform(-1, 1)
        with m.at(d * math.cos(a), d * math.sin(a), 3.4, math.degrees(a) + 90):
            h = (11.25, 7.5)[i % 2] + 3.75 * (i % 3 == 0)
            m.box(8, 7, h, 0, 0, 0, ("grid", "strip", "curtain")[i % 3], "roof", fit=True)
            m.clutter(8, 7, h, 2, seed=i)
    if not m.far:
        for i in range(26):
            a, d = r.uniform(0, TAU), r.choice((15.5, 28.5, 30))
            m.lathe([(1, 3.4), (1.6, 4.6), (1, 6.4), (0, 7.4)], 6, "leaf", d * math.cos(a), d * math.sin(a), a)
    for k in range(4):
        with m.at(0, 0, 0, 45 + k * 90):
            m.box(8, 10, 6, 0, -37, 0, "armor", "steel", bevel=.8)
            m.box(4, .3, 3.6, 0, -42.1, 0, "lampcool")


def crag(m, w, d, h, seed, flat=0.0, layer="rock", n=12, k=6):
    """A rock with steep sides and a level top."""
    r = random.Random(seed)
    if m.far:
        n, k = 8, 3
    rings = []
    for j in range(k + 1):
        t = j / k
        s = 1 - (1 - flat) * t ** 1.3
        rings.append([(w / 2 * s * math.cos(i * TAU / n) * (1 + r.uniform(-.10, .10) * (j < k)), d / 2 * s * math.sin(i * TAU / n) * (1 + r.uniform(-.10, .10) * (j < k)), t * h - (0 if j else 2)) for i in range(n)])
    with m.on(smooth=False):
        for a, b in zip(rings, rings[1:]):
            for i in range(n):
                q = (i + 1) % n
                m.face([a[i], a[q], b[q]], None, layer)
                m.face([a[i], b[q], b[i]], None, layer)
        m.face(rings[-1], None, layer)


@far
def cliff_house(m):
    """Houses stacked against a cliff. The rock is behind, the drop in front."""
    with m.at(0, 12, 0):
        crag(m, 56, 34, 44, 7, .55)
    for i, (x, y, z, w, d, h) in enumerate(((-12, -6, 0, 13, 9, 11.2), (3, -8, 0, 12, 8, 7.5), (14, -5, 0, 9, 9, 15), (-5, -3, 11.2, 14, 9, 11.2), (9, -2, 15, 13, 9, 11.2), (-10, 1, 22.4, 11, 8, 7.5), (4, 1, 26.2, 14, 10, 11.2), (-3, 8, 37, 12, 10, 11.2))):
        m.box(w, d, h, x, y, z, ("palace", "grid")[i % 2], "paving", fit=True)
        m.ledge(rect(w, d, x, y), z + h - .4, .6, .7)
        if i % 3 == 0:
            m.hip(w, d, 2.4, x, y, z + h + .3, "tiles", .5)
        elif not m.far:
            m.parapet(rect(w, d, x, y), z + h + .2, .9, .3, "marble")
            m.lathe([(.8, z + h), (1.2, z + h + 1), (0, z + h + 2.4)], 6, "leaf", x - w * .3, y - d * .25)
    m.lathe([(4, 48.2), (4, 52)], 14, "marble", -3, 8)
    m.dome(4.3, 3.6, 52, 16, 5, "gold", -3, 8, 8)
    with m.on(own=1):
        m.box(3, .2, 9, 4, -4.1, 27, "paint")


@far
def sea_platform(m):
    """A town on legs in the sea. The water is at 0, the deck at 12 m."""
    for x in (-18, 0, 18):
        for y in (-14, 14):
            m.lathe([(2.6, -10), (2.6, 1), (2, 2), (2, 10), (3.6, 12)], 12, "concrete", x, y)
    for y in (-14, 14):
        m.beam((-18, y, 3), (18, y, 3), 1, "rust")
    m.prism(cut(50, 40, 6), 10.6, 12.6, "steel", cap="paving", base=True)
    with m.on(own=1):
        m.prism(cut(50.3, 40.3, 6), 11.2, 12, "paint")
    for i, (x, y, w, d, h, l) in enumerate(((-13, 6, 14, 14, 22.5, "strip"), (4, 9, 12, 12, 30, "panel"), (15, 2, 10, 14, 15, "strip"), (-14, -10, 12, 9, 7.5, "grid"), (2, -8, 12, 9, 11.25, "panel"))):
        m.box(w, d, h, x, y, 12.6, l, "roof", fit=True)
        m.parapet(rect(w, d, x, y), 12.6 + h, 1, .3, "steel")
        m.clutter(w, d, 12.6 + h, 3, x, y, i)
    with m.at(16, -12, 12.6):
        m.lathe([(5, 0), (5, .7)], 18, "steel", smooth=False)
        m.face([(x, y, .7) for x, y in ngon(5, 18)], [(x / 10 + .5, y / 10 + .5) for x, y in ngon(5, 18)], "pad")
    m.beam((22, 16, 12), (22, 16, 36), .5, "steel")
    m.lights([(22, 16, 36)], .5, "lampred")
    m.stairs(3, 11, 14, 22, -22, -34, 1, "steel")


def pier(m):
    """30 m of pier with posts, 6 m wide, the deck 2 m over the water. Goes out to the front."""
    m.box(6, 30, .7, 0, 0, 1.3, "ashlar", "paving", base=True)
    for i in range(5):
        for s in (-1, 1):
            m.lathe([(.45, -4), (.45, 3)], 7, "rust", s * 3.1, -13 + i * 6.5, cap="steel")
        if i % 2 == 0:
            for s in (-1, 1):
                m.lathe([(.12, 2), (.1, 5.6)], 5, "steel", s * 2.6, -13 + i * 6.5)
                m.lights([(s * 2.6, -13 + i * 6.5, 5.8)], .3)
    with m.on(own=1):
        for s in (-1, 1):
            m.box(.1, 30, .3, s * 3.05, 0, 1.5, "paint")
    for x, y in ((1.6, 5), (-1.7, -4), (1.8, -8)):
        m.box(1.4, 1.2, 1.1, x, y, 2, "corrugated")
    for y in (-13, 0, 13):
        m.pool(5, 0, y, 2.06)


def hull(m, l, w, h, layer, z=0, n=8):
    """A ship's hull, bow to the front."""
    st = [(-1, .02), (-.86, .5), (-.55, .92), (0, 1), (.6, .95), (1, .75)]
    for s in (-1, 1):
        for (a, p), (b, q) in zip(st, st[1:]):
            P = [(s * w / 2 * p, a * l / 2, z + h), (s * w / 2 * q, b * l / 2, z + h), (s * w / 2 * q * .7, b * l / 2 * .96, z - h * .3), (s * w / 2 * p * .5, a * l / 2 * .9, z - h * .3)]
            m.quad(*(P if s < 0 else P[::-1]), None, layer)
    o = [(w / 2 * p, a * l / 2) for a, p in st] + [(-w / 2 * p, a * l / 2) for a, p in st[::-1]]
    m.face([(x, y, z + h * .92) for x, y in o], None, "paving")
    x = w / 2 * st[-1][1]
    m.quad((x, l / 2, z + h), (-x, l / 2, z + h), (-x * .7, l / 2 * .96, z - h * .3), (x * .7, l / 2 * .96, z - h * .3), None, layer)


def sail_barge(m):
    """A pleasure boat with two stiff sails, 26 m long. The water is at 0."""
    with m.on(smooth=True):
        hull(m, 26, 7, 2.2, "paint", .1)
    m.box(4.4, 9, 2.4, 0, 5, 2.1, "curtain", "marble", fit=True)
    m.box(5.2, 10, .3, 0, 5, 4.5, "marble")
    for y, h, own in ((-4, 19, 1), (4.5, 15, 0)):
        m.tube([(0, y, 2), (0, y, h + 2)], .16, 6, "gold")
        n = 6
        with m.on(own=own, smooth=True):
            for i in range(n):
                a, b = i / n, (i + 1) / n
                f = lambda t: (math.sin(t * math.pi * .5 + .25) * 1.1 * (1 - t), y + .3 + 6.4 * (1 - t) ** .8, 4.8 + (h - 3.6) * t)
                g = lambda t: (0, y, 4.8 + (h - 3.6) * t)
                p = [g(a), f(a), f(b), g(b)]
                m.quad(*p, None, "cloth" if not own else "paint")
                m.quad(*p[::-1], None, "cloth" if not own else "paint")
    m.lights([(0, 12.6, 3.6), (0, -4, 21.3)], .25)


def ferry(m):
    """A flat ferry, 34 m long. The water is at 0."""
    with m.on(smooth=True):
        hull(m, 34, 10, 2.6, "steel", .1)
    m.box(8, 20, 3.75, 0, 3, 2.4, "strip", "steel", fit=True)
    m.box(7, 12, 3.75, 0, 5, 6.15, "strip", "steel", fit=True)
    m.box(5, 4, 2.6, 0, 0, 9.9, "curtain", "steel", fit=True)
    with m.on(own=1):
        m.box(8.2, 20.2, .6, 0, 3, 5.7, "paint")
        m.box(2.6, 2.6, 3, 0, 8, 9.9, "paint", bevel=.3)
    m.lights([(0, 0, 13.2), (0, -14, 3.6)], .3)


@far
def volcano_hold(m):
    """A dark keep on a basalt spur, with heat in its vents."""
    crag(m, 64, 58, 22, 11, .62)
    o = cut(26, 24, 5)
    m.loft([(grow(o, 2), 21), (o, 27), (grow(o, -1), 44)], "armor", cap="concrete")
    m.ledge(grow(o, -1), 42.6, 1.4, 2, "concrete")
    m.parapet(grow(o, .1), 44.4, 1.6, .7)
    m.prism(cut(16, 14, 3), 44, 59, "panel", True, "steel")
    m.ledge(cut(16, 14, 3), 58, 1, 1.4, "concrete")
    m.loft([(cut(12, 10, 2), 59.4), (cut(3, 3, .6), 72)], "armor", cap="steel")
    for k in range(4):
        a = math.radians(45 + 90 * k)
        with m.at(17 * math.cos(a), 15.5 * math.sin(a), 0, 45 + 90 * k):
            m.loft([(ngon(5.4, 8, .39), 16), (ngon(4.2, 8, .39), 48), (ngon(5, 8, .39), 50), (ngon(5, 8, .39), 52)], "armor", cap="concrete")
            m.loft([(ngon(3.4, 8, .39), 52), (ngon(.3, 8, .39), 60)], "steel", cap="steel")
            m.lights([(0, 0, 60.6)], .4, "lampred")
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            for x in (-5, 0, 5):
                m.quad((x - 1, -13.55, 23.6), (x + 1, -13.55, 23.6), (x + 1, -12.55, 26), (x - 1, -12.55, 26), None, "lampred")
            with m.on(own=1):
                m.box(5, .3, 9, 0, -11.9, 32, "paint")
    m.stairs(7, 22, 20, 30, 0, -34, 0, "concrete")
    m.pool(15, 0, -26, 22.2, 1.3, "lampred")


@far
def space_elevator_base(m):
    """The anchor of a cable to orbit. The cable ends at 400 m: the city lets it go on."""
    m.lathe([(46, 0), (46, 4), (42, 6), (42, 9), (36, 9)], 36, "concrete", smooth=False)
    m.face([(x, y, 9) for x, y in ngon(36, 36)], None, "paving")
    m.prism(ngon(24, 24), 9, 28, "panel", True, "roof")
    m.ledge(ngon(24, 24), 27, 1.4, 1.8, "steel")
    with m.on(own=1):
        m.lathe([(24.3, 23.4), (24.3, 25.6)], 32, "paint")
    for k in range(6):
        with m.at(0, 0, 0, k * 60 + 30):
            m.loft([(rect(5, 4, 34), 6), (rect(4, 3, 22), 44), (rect(3, 2.4, 9), 84), (rect(2, 2, 5), 110)], "armor", cap="steel")
            m.lights([(34, 0, 13)], .5) if False else None
            m.box(1, .6, 10, 36.9, 0, 8, "lamp")
    m.lathe([(10, 28), (8, 34), (7, 78), (9, 84), (9, 92), (5, 96), (4, 112), (2, 114)], 20, "steel")
    m.lathe([(9.05, 86), (9.05, 90)], 20, "lamp")
    for k in range(3):
        a = k * TAU / 3
        m.tube([(1.6 * math.cos(a), 1.6 * math.sin(a), 110), (1.6 * math.cos(a), 1.6 * math.sin(a), 400)], .5, 6, "steel")
    m.prism(cut(8, 8, 2), 150, 164, "strip", True, "steel", base=True)
    m.box(9, 9, 1, 0, 0, 163, "steel", base=True)
    m.box(9, 9, 1, 0, 0, 149, "steel", base=True)
    for z in (200, 260, 320, 380):
        m.lathe([(0, z - 1), (2.4, z), (0, z + 1)], 6, "lampred", smooth=False)
    for k in range(3):
        with m.at(0, 0, 0, k * 120):
            m.box(14, 14, 15, 0, -34, 5, "strip", "roof", fit=True)
            m.clutter(13, 13, 20, 4, 0, -34, k)
    m.spill(ngon(24, 24), 12, 9.15, 1.2)
    m.spill(ngon(46, 36), 12, .15)


@far
def greenhouse(m):
    """A glass vault of 30 m over beds of green."""
    m.box(30, 12, .8, 0, 0, 0, "concrete", "crops")
    n = 8 if not m.far else 4
    p = [(5.8 * math.cos(i * math.pi / n), .8 + 5.2 * math.sin(i * math.pi / n)) for i in range(n + 1)]
    with m.on(mat="glass", layer="steel", smooth=True):
        for a, b in zip(p, p[1:]):
            m.quad((-15, -a[0], a[1]), (15, -a[0], a[1]), (15, -b[0], b[1]), (-15, -b[0], b[1]))
        for s in (-1, 1):
            q = [(s * 15, y, z) for y, z in p]
            m.face(q if s > 0 else q[::-1])
    for i in range(7):
        with m.at(-15 + i * 5, 0, 0, 90):
            m.strip([(x, 0, z) for x, z in p], .3, .15, "steel")
    m.box(30, .3, .3, 0, 0, 5.9, "steel")
    m.box(26, .12, .1, 0, 0, 5.2, "lampcool", base=True)
    if not m.far:
        for y in (-3.4, 0, 3.4):
            for i in range(9):
                m.lathe([(.5, .8), (.9, 1.6), (0, 2.6 + (i % 3) * .3)], 6, "leaf", -13 + i * 3.2, y, i)
    with m.on(own=1):
        m.box(30.1, 12.1, .3, 0, 0, .4, "paint")
    m.spill(rect(30, 12), 5, layer="lampcool")


@far
def dock_crane(m):
    """A crane on four legs, 38 m high, for ships and freight. The arm reaches to the front."""
    with m.on(dirt=.3):
        for x in (-6, 6):
            for y in (-6, 6):
                m.beam((x, y, 0), (x * .8, y * .7, 26), 1.2, "armor")
                m.box(2.4, 3, 1.2, x, y, 0, "rust")
            m.beam((x * .9, -5, 13), (x * .9, 5, 13), .8, "armor")
            m.beam((x, -6, 1), (x * .85, 4.6, 24), .5, "steel")
        m.box(13, 11, 1.4, 0, 0, 25.6, "steel", base=True)
        with m.on(own=1):
            m.box(8, 9, 6, 0, 3, 27, "paint", "steel", bevel=.4)
        m.box(3, 3, 3, 3, -4, 27, "curtain", "steel", fit=True)
        for x in (-1.6, 1.6):
            m.truss((x, 14, 34), (x, -34, 34), 1.4, 16, .22, "steel")
        m.beam((0, 3, 33), (0, 3, 44), .8, "armor")
        m.beam((0, 3, 44), (0, -30, 35), .2, "steel")
        m.beam((0, 3, 44), (0, 13, 35), .2, "steel")
        m.box(5, 4, 3, 0, 13, 31, "concrete", base=True)
        m.box(4, 3, 1, 0, -22, 32.4, "rust", base=True)
        for s in (-1, 1):
            m.beam((s, -22, 32), (s, -22, 14), .12, "steel")
        m.box(3, 8, 3, 0, -22, 11, "corrugated", base=True)
        m.lights([(0, 3, 44.4), (0, -34, 35)], .4, "lampred")
    m.pool(18, 0, -6)


@far
def station_deck(m):
    """120 by 40 m of deck for a city in orbit. It repeats to all sides, and its edge beams hide the joints. Top at 0."""
    m.box(120, 40, 1.2, 0, 0, -1.2, "steel", "steel", base=True)
    for i in range(6):
        m.box(1.6, 40, 3.4, -50 + i * 20, 0, -4.6, "armor", base=True)
    for y in (-19, 19):
        m.box(120, 1.4, .5, 0, y, 0, "armor", bevel=.15)
        with m.on(own=1):
            m.box(120, .5, .08, 0, y, .5, "paint")
    for i in range(12):
        m.box(1.2, .5, .12, -55 + i * 10, -17.6, 0, "lamp")
        m.box(1.2, .5, .12, -55 + i * 10, 17.6, 0, "lamp")
    for i in range(3):
        m.box(10, 6, .3, -40 + i * 40, 0, 0, "vent")
    for y in (-8, 8):
        m.tube([(-60, y, -3), (60, y, -3)], .9, 7, "steel")


@far
def station_module(m):
    """A pressure hull with windows, 46 m long, that lies on the deck."""
    n = 16
    with m.at(0, 0, 9, 90, tilt=90):
        for z0, z1, r, l in ((-20, -7, 8, "strip"), (-7, 7, 8.8, "strip"), (7, 20, 8, "strip")):
            m.ring([(x, y, z0) for x, y in ngon(r, n)], [(x, y, z1) for x, y in ngon(r, n)], l, True)
        for z in (-20, -7, 7, 20):
            m.lathe([(8.1, z - .8), (9.3, z - .5), (9.3, z + .5), (8.1, z + .8)], n, "armor", smooth=False)
        for s in (-1, 1):
            q = [(8, 20.4 * s), (6.4, 22 * s), (3, 23 * s), (0, 23 * s)]
            m.lathe(q if s > 0 else q[::-1], n, "steel")
        with m.on(own=1):
            m.lathe([(8.12, -13.8), (8.12, -11.8)], n, "paint")
            m.lathe([(8.12, 11.8), (8.12, 13.8)], n, "paint")
    for x in (-14, 0, 14):
        m.loft([(rect(3, 16, x), 0), (rect(2, 13, x), 5)], "armor", cap="armor")
    m.box(20, 3, 1.4, 0, 0, 17.4, "vent", "steel")
    m.beam((6, 0, 18), (6, 0, 27), .3, "steel")
    m.lights([(6, 0, 27)], .4, "lampred")
    m.box(5, 5, 5, 0, -9.4, 0, "armor", "steel", bevel=.5)
    m.box(2.6, .3, 3, 0, -12, .2, "lampcool")
    m.pool(9, 0, -13, .1, 1, "lampcool")


def farm_field(m):
    """60 by 40 m of rows, with a watering arm. Fields repeat."""
    m.box(60, 40, .25, 0, 0, 0, "crops", "crops")
    for x in (-24, -8, 8, 24):
        m.beam((x, 0, .2), (x, 0, 3.4), .2, "steel")
        for s in (-1, 1):
            m.lathe([(0, 0), (.7, .3), (0, .6)], 8, "steel", x, s * .4) if False else None
    m.beam((-28, 0, 3.4), (28, 0, 3.4), .25, "steel")
    m.box(.4, 40, .4, -29.8, 0, .1, "concrete")
    m.box(60, .4, .4, 0, -19.8, .1, "concrete")


def farm_barn(m):
    """A barn with two silos."""
    m.box(18, 11, 6, 0, 0, 0, "corrugated")
    m.gable(18, 11, 4, 0, 0, 6, "corrugated", "corrugated", .6)
    with m.on(own=1):
        m.box(6, .2, 4.6, 0, -5.6, 0, "paint")
    for x in (12, 17):
        m.lathe([(2.2, 0), (2.2, 10), (1.4, 11.6), (0, 12)], 12, "steel", x, 1)
    m.lights([(0, -5.9, 5.4)], .3)
    m.pool(8, 0, -8)


MODELS = dict(ice_dome=ice_dome, cliff_house=cliff_house, sea_platform=sea_platform, pier=pier, sail_barge=sail_barge, ferry=ferry, volcano_hold=volcano_hold, space_elevator_base=space_elevator_base,
              greenhouse=greenhouse, dock_crane=dock_crane, station_deck=station_deck, station_module=station_module, farm_field=farm_field, farm_barn=farm_barn)
