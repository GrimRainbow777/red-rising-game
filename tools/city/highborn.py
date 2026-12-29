"""The heights: spires, palaces, villas, domes and the citadel, in marble, gold and glass."""
import math

from kit import TAU, cross, cut, far, grow, ngon, rect, scaled


def podium(m, o, h, steps=3, layer="marble", trim="ashlar"):
    """A stepped base."""
    for i in range(steps):
        q = grow(o, (steps - i) * 1.2)
        m.prism(q, i * h / steps, (i + 1) * h / steps, trim if i == 0 else layer, cap="paving", bevel=.15)


def crown(m, r, h, z, n=8, turn=0.0):
    """A ring of upright gold blades around the top of a tower."""
    for i in range(n):
        with m.at(0, 0, 0, turn + i * 360 / n):
            m.loft([(rect(r * .07, r * .30, r * .96, 0), z), (rect(r * .06, r * .22, r * 1.02, 0), z + h * .5), (rect(r * .02, r * .05, r * .86, 0), z + h)], "gold", cap="gold")


def needle(m, z, h, r=1.2):
    m.lathe([(r, z), (r * .6, z + h * .12), (r * .9, z + h * .16), (r * .35, z + h * .24), (r * .2, z + h * .8), (0, z + h)], 8, "gold")
    m.lights([(0, 0, z + h)], .5, "lampred")


@far
def spire_a(m):
    """Fluted tower in five tiers that narrow to a gold needle."""
    podium(m, ngon(19, 8, math.pi / 8), 5)
    z, r = 5, 17.5
    for i, h in enumerate((34, 34, 34, 22, 14)):
        o = ngon(r, 8, math.pi / 8)
        m.prism(o, z, z + h, "palace" if i in (0, 3) else "curtain", True, "marble")
        if not m.far:
            for k in range(8):                       # pillars on the corners
                a = math.pi / 8 + k * TAU / 8
                with m.at(r * math.cos(a), r * math.sin(a), 0, math.degrees(a)):
                    m.loft([(cut(2.0, 2.4, .5), z), (cut(1.8, 2.2, .5), z + h + 2.2), (cut(.4, .5, .1), z + h + 5)], "marble", cap="gold")
        with m.on(own=1.0 if i == 2 else 0):
            m.ledge(o, z + h - 1, .9, 1.2, "paint" if i == 2 else "marble")
        m.ledge(o, z + h + .2, 1.2, .5, "gold")
        z, r = z + h, r * .82
    m.dome(r, r * .9, z, 16, 5, "gold", ribs=8)
    needle(m, z + r * .85, 26)
    m.spill(ngon(19, 8, math.pi / 8), 8, 5.1, .8)


@far
def spire_b(m):
    """Two glass blades that lean on a marble spine."""
    podium(m, cut(44, 30, 5), 4)
    m.prism(cut(11, 17, 2), 4, 158, "palace", True, "marble", .8)
    for s in (-1, 1):
        sec = []
        for i in range(9 if not m.far else 4):
            t = i / (8 if not m.far else 3)
            w, d = 15 * (1 - t * .75), 24 * (1 - .55 * t ** 1.6)
            x = s * (5.2 + w / 2 + 2.2 * math.sin(t * math.pi))
            sec.append((cut(w, d, w * .28, x), 4 + t * 144))
        for a, b in zip(sec, sec[1:]):
            m.ring([(x, y, a[1]) for x, y in a[0]], [(x, y, b[1]) for x, y in b[0]], "curtain", True)
        m.face([(x, y, sec[-1][1]) for x, y in sec[-1][0]], None, "gold")
        for z in (42, 78, 112):
            t = (z - 4) / 144
            w = 15 * (1 - t * .75)
            m.ledge(cut(w + .4, 24 * (1 - .55 * t ** 1.6) + .4, w * .28, s * (5.2 + w / 2 + 2.2 * math.sin(t * math.pi))), z, .8, 1.6, "gold")
    with m.on(own=1):
        m.box(4.5, .5, 60, 0, -8.7, 84, "paint", bevel=.2)
        m.box(4.5, .5, 60, 0, 8.7, 84, "paint", bevel=.2)
    m.prism(cut(8, 12, 2), 158, 166, "gold", cap="gold", bevel=1)
    needle(m, 166, 30, 1.4)
    m.spill(cut(42, 28, 5), 5, 4.1, .8)


@far
def spire_c(m):
    """A round tower with hanging gardens on its rings."""
    m.lathe([(24, 0), (24, 2), (21, 2), (21, 4.5), (18, 4.5)], 32, "marble", smooth=False)
    z = 4.5
    for i, (r, h) in enumerate(((15, 30), (13.4, 30), (11.6, 30), (9.6, 24))):
        n = 24 if not m.far else 10
        m.prism(ngon(r, n), z, z + h, "palace" if i % 2 == 0 else "curtain", True, "marble")
        m.lathe([(r, z + h - 2.5), (r + 3.6, z + h - .6), (r + 3.6, z + h + .6), (r + 3.1, z + h + .6), (r + 3.1, z + h + .1), (r - 1, z + h + .1)], n, "marble", smooth=False)
        m.lathe([(r + 3.65, z + h - .5), (r + 3.75, z + h - .2), (r + 3.65, z + h + .1)], n, "gold")
        if not m.far:
            for k in range(18):
                a = k * TAU / 18 + i
                m.lathe([(1.3, z + h + .1), (1.5, z + h + 1), (.8, z + h + 2.0), (0, z + h + 2.3)], 6, "leaf", (r + 1.7) * math.cos(a), (r + 1.7) * math.sin(a), k)
        z += h
    with m.on(own=1):
        m.lathe([(8.9, z - 6), (10.2, z - 5.6), (10.2, z - 2.6), (8.9, z - 2.2)], 24, "paint")
    m.lathe([(8.2, z), (8.2, z + 7)], 24, "curtain", smooth=False)
    m.dome(9.0, 8, z + 7, 24, 6, "gold", ribs=12)
    needle(m, z + 14.6, 22)
    m.spill(ngon(18, 24), 6, 4.6, .8)


@far
def spire_d(m):
    """A slender obelisk of a tower with a bright slot from top to bottom."""
    podium(m, rect(26, 26), 6, 3)
    lo, hi = 20, 11
    for z0, z1 in ((6, 60), (60, 110), (110, 150)):
        f = lambda z: lo + (hi - lo) * (z - 6) / 144
        a, b = cut(f(z0), f(z0), 3), cut(f(z1), f(z1), 2.4)
        m.loft([(a, z0), (b, z1)], "palace" if z0 < 100 else "curtain", True)
        m.ledge(grow(b, .1), z1 - 1, 1.1, 1.6, "gold")
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.quad((-1.2, -10.3, 9), (1.2, -10.3, 9), (.9, -5.7, 148), (-.9, -5.7, 148), None, "gold")
            m.quad((-.32, -10.36, 9), (.32, -10.36, 9), (.24, -5.76, 148), (-.24, -5.76, 148), None, "lamp")
            for s in (-1, 1):
                m.beam((s * 1.7, -10.4, 6), (s * 1.3, -5.7, 150), .9, "marble")
    with m.on(own=1):
        m.loft([(cut(11.6, 11.6, 2.4), 150), (cut(11.6, 11.6, 2.4), 154)], "paint", cap="marble")
    m.loft([(cut(11, 11, 2.4), 154), (cut(8, 8, 1.8), 162), (cut(.6, .6, .1), 184)], "gold", cap="gold")
    crown(m, 7.0, 14, 153, 8, 22.5)
    m.spill(rect(22, 22), 5, 6.1, .8)


def portico(m, w, h, n, d, x=0, y=0, z=0, gable=5.0, roof="tiles", pediment="marble"):
    """Columns under a pediment. The columns stand at y - d."""
    m.box(w + 2, d + 1, .5, x, y - d / 2, z, "marble")
    for i in range(n):
        cx = x - w / 2 + 1.2 + i * (w - 2.4) / (n - 1)
        m.column(h, h * .055, cx, y - d + 1.2, z + .5)
    m.box(w, d, 1.6, x, y - d / 2, z + h + .5, "marble")
    with m.on(own=1):
        m.box(w - 2, .12, .9, x, y - d - .05, z + h + .85, "paint")
    m.ledge(rect(w, d, x, y - d / 2), z + h + 2.1, .7, .7)
    m.gable(w, d, gable, x, y - d / 2, z + h + 2.8, roof, pediment, .7)
    if not m.far:
        m.lathe([(0, z + h + 2.8 + gable * .18), (gable * .22, z + h + 2.8 + gable * .4), (0, z + h + 2.8 + gable * .62)], 8, "gold", x, y - d - .7, smooth=False)


def palace_a(m):
    """A long palace with a portico and a dome."""
    podium(m, rect(84, 44), 4, 4)
    m.stairs(26, 4, 9, 16, 0, -31, 0)
    m.box(70, 30, 18, 0, 2, 4, "palace", "roof", fit=True)
    m.ledge(rect(70, 30, 0, 2), 21.5, 1.0, 1.2)
    m.parapet(rect(70, 30, 0, 2), 22.7, 1.4, .5, "marble")
    for s in (-1, 1):
        o = rect(18, 38, s * 34, 0)
        m.prism(o, 4, 28, "palace", True, "marble")
        m.ledge(o, 27.5, 1.0, 1.2)
        m.ledge(o, 14.6, .5, .6, "gold")
        m.hip(18, 38, 6, s * 34, 0, 28.7, "tiles", 1.0)
        for y in (-19, 19):
            m.lights([(s * 34 + k * 8.2, y, 29.8) for k in (-1, 1)], .5)
    portico(m, 30, 15, 8, 9, 0, -13, 4, 6)
    m.lathe([(12.5, 22.5), (12.5, 25), (11.2, 25)], 24, "marble", 0, 3, smooth=False)
    for i in range(16):
        a = (i + .5) * TAU / 16
        m.column(7, .42, 11.6 * math.cos(a), 3 + 11.6 * math.sin(a), 25, 8)
    m.prism(ngon(10.2, 16, 0, 0, 3), 25, 32, "palace", True, "marble")
    m.lathe([(12.6, 32), (12.6, 33.2), (11.2, 33.2)], 24, "marble", 0, 3, smooth=False)
    m.dome(11, 10.5, 33.2, 28, 8, "gold", 0, 3, 14, top=2)
    m.lathe([(1.8, 43), (1.8, 46.5), (2.2, 46.6), (0, 49.5)], 10, "marble", 0, 3)
    for s in (-1, 1):
        m.flag(3, 9, s * 13, -13.4 - 9.4, 20, 0)
    m.spill(rect(74, 34, 0, 1), 6, 4.1)


def palace_b(m):
    """Four wings around a court with a pool."""
    podium(m, rect(66, 66), 3, 2)
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.box(60, 12, 13, 0, -24, 3, "palace", "roof", fit=True)
            m.ledge(rect(60, 12, 0, -24), 15.5, .9, 1.1)
            m.arcade(34, 9, 7, 3, .24, 0, -17.6, 3)
            m.parapet(rect(60, 12, 0, -24), 16.6, 1.1, .4, "marble")
            with m.at(-25, -25):
                m.prism(cut(16, 16, 2), 3, 24, "palace", True, "marble")
                m.ledge(cut(16, 16, 2), 23.5, .9, 1.1)
                m.lathe([(6.6, 24.6), (6.6, 27.6)], 16, "marble", smooth=False)
                m.dome(7, 6, 27.6, 20, 6, "gold", ribs=8)
                m.lathe([(.8, 33.4), (.9, 35), (.15, 36), (0, 40)], 8, "gold")
    m.stairs(12, 3, 6, 10, 0, -40, 0)
    with m.on(own=1):
        m.box(13.6, .4, 8, 0, -30.2, 17, "paint", bevel=.1)
    m.box(16, 3.5, 24, 0, -31, 3, "marble", bevel=.4)
    m.arcade(10, 14, 1, 1.0, .3, 0, -33.4, 3, back="gold")
    m.box(22, 22, .7, 0, 0, 3, "marble")
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(-10, -10, 3.75), (10, -10, 3.75), (10, 10, 3.75), (-10, 10, 3.75)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    m.lathe([(2, 3.7), (2, 5), (3.4, 5.4), (3.4, 5.8), (.7, 5.6), (.5, 8), (1.6, 8.3), (0, 9.4)], 14, "marble")
    m.spill(rect(62, 62), 5, 3.1)
    m.pool(14, 0, 0, 3.9)


def villa_a(m):
    """A house around an open court, with a tiled roof."""
    m.box(28, 24, .8, 0, 0, 0, "ashlar", "paving")
    for k, (w, d, x, y) in enumerate(((24, 7, 0, 6.5), (6.5, 13, -8.75, -3.5), (6.5, 13, 8.75, -3.5))):
        m.box(w, d, 6, x, y, .8, "marble", cap="roof")
        m.hip(w, d, 2.4, x, y, 6.8, "tiles", .8)
    m.arcade(11, 4.6, 4, .8, .2, 0, 2.2, .8, back="palace")
    m.box(9, 7, 4.8, 0, 6.6, 6.8, "palace", "roof", fit=True)
    m.hip(9, 7, 2.4, 0, 6.6, 11.6, "tiles", .8)
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(-3.6, -7, 1.1), (3.6, -7, 1.1), (3.6, -1, 1.1), (-3.6, -1, 1.1)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    for s in (-1, 1):
        m.quad((s * 8.75 - 2, -10.06, 2), (s * 8.75 + 2, -10.06, 2), (s * 8.75 + 2, -10.06, 5.2), (s * 8.75 - 2, -10.06, 5.2), [(.5, .5), (1, .5), (1, 1), (.5, 1)], "palace")
        with m.on(own=1):
            m.box(5, .3, .8, s * 8.75, -10.1, 6.0, "paint")
        m.column(4, .22, s * 4.4, -9.6, .8, 8)
    m.box(10, .8, .7, 0, -9.6, 4.8, "marble")
    m.pool(9, 0, -4, 1.2, .8)


def villa_b(m):
    """A modern villa: white terraces, glass, a roof garden."""
    m.box(30, 22, 1, 0, 0, 0, "ashlar", "paving")
    m.box(20, 14, 4.6, 2, 2, 1, "curtain", "marble", fit=True)
    m.box(25, 18, .7, 0, 1, 5.6, "marble", bevel=.1)
    m.box(13, 11, 4.2, -3, 3, 6.3, "curtain", "marble", fit=True)
    m.box(17, 14, .7, -4, 2.4, 10.5, "marble", bevel=.1)
    m.lathe([(2.2, 6.3), (2.2, 8), (2.6, 8.2), (1.2, 9.4), (0, 9.8)], 10, "leaf", 8.5, 1)
    m.box(4, 12, .8, 9.6, 2, 6.3, "marble", "leaf")
    for x in (-11.4, 11.4):
        m.box(.9, .9, 4.6, x, -7, 1, "gold")
    with m.on(own=1):
        m.box(.6, 9, 9.5, -12.4, 4, 1, "paint", bevel=.15)
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(-9, -10, 1.15), (4, -10, 1.15), (4, -6, 1.15), (-9, -6, 1.15)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    m.pool(12, 0, -4, 1.2, .8)


def villa_c(m):
    """A round pavilion house with a gold dome and two wings."""
    m.lathe([(17, 0), (17, 1), (15, 1), (15, 1.8), (9, 1.8)], 28, "marble", smooth=False)
    m.prism(ngon(8, 16), 1.8, 8.8, "palace", True, "marble")
    for i in range(12):
        a = (i + .5) * TAU / 12
        m.column(6, .4, 10.4 * math.cos(a), 10.4 * math.sin(a), 1.8, 8)
    m.lathe([(11.2, 7.8), (11.4, 8.4), (11.4, 9.1), (7.6, 9.6)], 28, "marble", smooth=False)
    with m.on(own=1):
        m.lathe([(7.7, 9.5), (7.7, 11)], 24, "paint")
    m.dome(7.8, 6.4, 11, 24, 7, "gold", ribs=12)
    for s in (-1, 1):
        m.box(12, 8, 5, s * 16, 3, 0, "palace", "marble", fit=True)
        m.ledge(rect(12, 8, s * 16, 3), 4.8, .6, .7)
        m.hip(12, 8, 2.2, s * 16, 3, 5.5, "tiles", .3)
    m.spill(ngon(8, 16), 6, 1.95)


@far
def dome(m):
    """A great temple dome on a drum with columns."""
    m.lathe([(32, 0), (32, 1.5), (30, 1.5), (30, 3), (28, 3), (28, 4.5), (22, 4.5)], 40, "marble", smooth=False)
    m.prism(ngon(20, 24), 4.5, 19, "palace", True, "marble")
    for i in range(24):
        a = (i + .5) * TAU / 24
        m.column(12, .85, 24.4 * math.cos(a), 24.4 * math.sin(a), 4.5, 10)
    m.lathe([(23, 16.5), (25.6, 16.5), (25.6, 18), (26.6, 18.6), (26.6, 19.4), (21, 20)], 40, "marble", smooth=False)
    with m.on(own=1):
        m.lathe([(21.4, 19.9), (21.4, 22.4)], 40, "paint")
    m.lathe([(21.4, 22.4), (22.2, 22.8), (22.2, 23.6), (20.6, 23.8)], 40, "gold", smooth=False)
    m.dome(20.6, 18, 23.8, 40, 10, "marble", ribs=20, top=4)
    m.lathe([(3.9, 41.4), (3.9, 42.2), (3.2, 42.2), (3.2, 47), (4.2, 47.2), (4.2, 48), (2.8, 49.6), (0, 51)], 14, "gold")
    m.lathe([(3.3, 42.6), (3.3, 46.4)], 14, "lamp")
    needle(m, 50.5, 9, .6)
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.stairs(12, 4.5, 7, 12, 0, -34, 0)
    m.spill(ngon(25, 24), 6, 4.6)


def colonnade(m):
    """A covered walk of 24 m. Ends meet the next one."""
    m.box(24, 7, .8, 0, 0, 0, "ashlar", "paving")
    for i in range(6):
        for y in (-2.6, 2.6):
            m.column(7, .42, -10 + i * 4, y, .8, 10)
    m.box(24, 6.6, .9, 0, 0, 7.8, "marble", base=True)
    with m.on(own=1):
        for y in (-3.33, 3.33):
            m.box(24, .08, .5, 0, y, 8.0, "paint")
    m.ledge(rect(24, 6.6), 8.7, .5, .5, cap="marble")
    m.hip(24, 6.6, 1.6, 0, 0, 9.2, "tiles", .3)


def statue(m):
    """A nameless guardian in gold: helmet, cloak, spear and round shield, on a marble block."""
    for i, (w, h) in enumerate(((9, 1), (7.4, 1), (5.6, 5))):
        m.box(w, w, h, 0, 0, (0, 1, 2)[i], "marble", bevel=.12)
    m.ledge(rect(5.6, 5.6), 6.6, .4, .6)
    with m.on(own=1):
        m.box(3.4, .1, 2, 0, -2.86, 3.6, "paint")
    with m.at(0, 0, 7.2), m.on(layer="gold"):
        for s in (-1, 1):
            m.tube([(s * .75, .1 - s * .5, 0), (s * .8, .0 - s * .4, 2.6), (s * .5, 0, 5)], .52, 8, r1=.8)
            m.box(.9, 1.7, .5, s * .75, -.2 - s * .5, 0)
        m.lathe([(1.0, 4.2), (1.35, 4.4), (1.05, 5.6), (1.15, 6.3), (1.55, 7.6), (1.3, 8.4), (.45, 8.8), (.42, 9.1)], 12)
        m.lathe([(1.75, 3.0), (1.3, 5.2)], 12)
        m.lathe([(0, 8.9), (.62, 9.2), (.72, 9.9), (.55, 10.5), (0, 10.8)], 10, y=-.05)
        m.strip([(-.95, 0, 9.4), (-.9, 0, 10.3), (-.4, 0, 11.1), (.3, 0, 11.3)], .22, .25, "gold")
        with m.at(0, 0, 0, 90):
            m.strip([(-1.0, 0, 9.2), (-.95, 0, 10.4), (-.3, 0, 11.2), (.5, 0, 11.2)][::-1], .25, .3, "gold")
        m.tube([(1.5, 0, 7.9), (2.4, -.3, 6.6), (2.7, -1.4, 7.2)], .42, 7, r1=.3)
        m.tube([(-1.5, 0, 7.9), (-2.2, -.2, 6.3), (-1.8, -1.2, 5.6)], .42, 7, r1=.3)
        m.tube([(2.7, -1.5, 0), (2.7, -1.5, 12)], .13, 6)
        m.lathe([(.0, 12), (.32, 12.4), (0, 14)], 4, x=2.7, y=-1.5, smooth=False)
        with m.at(-2.1, -1.5, 5.4, tilt=90):
            m.lathe([(1.9, 0), (1.9, .15), (1.2, .45), (0, .6)], 18)
        for i in range(6):
            a, b = math.radians(25 + i * 21.6), math.radians(25 + (i + 1) * 21.6)
            p = lambda t, r, z: (r * math.cos(t), r * math.sin(t) * .8, z)
            m.quad(p(b, 2.3, .3), p(a, 2.3, .3), p(a, 1.55, 8.2), p(b, 1.55, 8.2))
            m.quad(p(a, 2.2, .3), p(b, 2.2, .3), p(b, 1.45, 8.2), p(a, 1.45, 8.2))
    m.pool(8, 0, 0, .15)


def bush(m, x, y, z, r, h=None):
    h = h or r * 1.6
    m.lathe([(r * .7, z), (r, z + h * .35), (r * .75, z + h * .75), (0, z + h)], 7, "leaf", x, y, x + y)


def garden_terrace(m):
    """Three terraces of hedges, water and stairs."""
    for i, (w, d, y) in enumerate(((48, 40, 0), (40, 26, 6), (28, 13, 11.5))):
        z = i * 3.2
        m.box(w, d, 3.2, 0, y, z, "ashlar", "paving", bevel=.12)
        o = rect(w, d, 0, y)
        m.ledge(o, z + 2.9, .4, .5)
        front = y - d / 2
        if i < 2:
            for s in (-1, 1):
                m.box(w * .28, 5.5, .5, s * w * .31, front + 4.2, z + 3.2, "marble", "leaf")
                for k in range(4):
                    bush(m, s * (w * .20 + k * w * .07), front + 4.2, z + 3.6, .9 + (k % 2) * .3)
        m.stairs(7, 3.2, 5.5, 10, 0, front - 5.5, z) if i else None
    m.stairs(9, 3.2, 5, 10, 0, -25, 0)
    with m.on(mat="glass", layer="marble", extra=2):
        for w, d, y, z in ((12, 5, 13.5, 9.85), (4, 3.2, -4.5, 6.6)):
            m.face([(-w / 2, y - d / 2, z), (w / 2, y - d / 2, z), (w / 2, y + d / 2, z), (-w / 2, y + d / 2, z)], [(0, 0), (1, 0), (1, 1), (0, 1)])
    m.box(13, 6, .35, 0, 13.5, 9.6, "marble")
    for i in range(5):
        m.column(5, .32, -8 + i * 4, 17, 9.6, 8)
    m.box(18, 1.4, .8, 0, 17, 14.6, "marble", bevel=.1)
    for s in (-1, 1):
        m.lathe([(1, 3.2), (1.2, 3.6), (.5, 4.2), (1.3, 5), (1.1, 5.1)], 10, "marble", s * 5.4, -17.8)
        bush(m, s * 5.4, -17.8, 5, 1.0)
        with m.on(own=1):
            m.box(1.6, .1, 1.8, s * 10, -20.06, .7, "paint")
    m.pool(8, 0, 13, 9.75, .8)
    m.pool(7, 0, -5, 6.5, .8)


@far
def citadel(m):
    """The seat of power: a mountain of terraces with a great hall, six towers and a central spire. 260 m wide, 330 m high."""
    for i, (r, h) in enumerate(((132, 9), (120, 9), (106, 10))):
        z = (0, 9, 18)[i]
        o = ngon(r, 16, math.pi / 16)
        m.prism(o, z, z + h, "ashlar", cap="paving")
        m.ledge(o, z + h - 1.4, 1.4, 1.6, "marble")
        if not m.far and i < 2:
            for k in range(48):
                a = (k + .5) * TAU / 48
                if min(k % 12, 11 - k % 12) > 0:
                    bush(m, (r - 6) * math.cos(a), (r - 6) * math.sin(a), z + h, 2.6, 5)
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.stairs(34, 28, 48, 40, 0, -146, 0)
            for s in (-1, 1):
                m.box(5, 46, 6, s * 20, -122, 0, "marble", bevel=.4)
                m.loft([(rect(6, 6, s * 20, -147), 0), (rect(5, 5, s * 20, -147), 22), (rect(.4, .4, s * 20, -147), 27)], "marble", cap="gold")
                m.lights([(s * 20, -147, 28)], 1.1)
    # the ring of halls
    n = 12 if not m.far else 8
    m.prism(ngon(80, 16, math.pi / 16), 28, 62, "palace", True, "paving")
    m.ledge(ngon(80, 16, math.pi / 16), 60, 2.4, 2.8)
    m.ledge(ngon(80, 16, math.pi / 16), 44.4, 1.2, 1.2, "gold")
    m.parapet(ngon(80, 16, math.pi / 16), 62.8, 2, .8, "marble")
    # four gates with porticos
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.box(46, 30, 44, 0, -76, 28, "palace", "marble", fit=True)
            portico(m, 48, 34, 8, 14, 0, -90, 28, 14)
            m.gable(46, 34, 13, 0, -74, 72, "tiles", "marble", 1)
            for s in (-1, 1):
                m.flag(7, 24, s * 9.6, -104.8, 64)
    # six towers
    for k in range(4):
        a = math.radians(45 + k * 90)
        with m.at(82 * math.cos(a), 82 * math.sin(a), 0, 45 + k * 90 + 90):
            m.prism(cut(30, 30, 6), 28, 112, "palace", True, "marble")
            m.ledge(cut(30, 30, 6), 109, 2.4, 3)
            m.ledge(cut(30, 30, 6), 78, 1.2, 1.4, "gold")
            m.prism(cut(24, 24, 5), 112, 136, "curtain", True, "marble")
            with m.on(own=1):
                m.prism(cut(25, 25, 5), 136, 142, "paint", cap="marble")
            m.dome(12.5, 13, 142, 24, 7, "gold", ribs=12)
            needle(m, 154, 22, 1.3)
    # the great dome and the spire behind it
    m.prism(ngon(56, 24), 62, 92, "palace", True, "marble")
    m.lathe([(56, 90), (59, 91), (59, 94), (52, 95)], 32, "marble", smooth=False)
    for i in range(24 if not m.far else 8):
        a = (i + .5) * TAU / 24
        with m.at(56 * math.cos(a), 56 * math.sin(a), 0, math.degrees(a)):
            m.loft([(rect(7, 2.6), 62), (rect(5, 2.4), 96), (rect(.6, .6), 104)], "marble", cap="gold")
    with m.on(own=1):
        m.lathe([(52, 95), (52, 101)], 40, "paint")
    m.dome(51, 46, 101, 48, 10, "marble", ribs=24, top=21)
    z, r = 138, 21
    for i, h in enumerate((44, 40, 34, 24)):
        o = ngon(r, 8, math.pi / 8)
        m.prism(o, z, z + h, "palace" if i % 2 == 0 else "curtain", True, "marble")
        m.ledge(o, z + h - 2, 1.8, 2.4, "gold")
        for k in range(8 if not m.far else 0):
            a = math.pi / 8 + k * TAU / 8
            with m.at(r * math.cos(a), r * math.sin(a), 0, math.degrees(a)):
                m.loft([(rect(4, 2.4), z), (rect(3, 2), z + h + 4), (rect(.4, .4), z + h + 12)], "marble", cap="gold")
        z, r = z + h, r * .78
    m.dome(r, r, z, 16, 5, "gold", ribs=8)
    needle(m, z + r * .9, 42, 2)
    m.spill(ngon(80, 16, math.pi / 16), 22, 28.2, 1.2)
    for i, r in enumerate((106, 120)):
        m.spill(ngon(r, 16, math.pi / 16), 10, (18, 9)[i] + .2, .8)
    for k in range(4):                                                   # fire bowls on the first terrace
        with m.at(0, 0, 28, 22.5 + k * 90):
            for x in (-14, 14):
                m.lathe([(1.6, 0), (1.2, .5), (.8, 5), (2.6, 6.4), (2.4, 6.6), (0, 6.2)], 12, "gold", x, -90)
                m.lathe([(1.8, 6.4), (1.4, 7.6), (0, 10)], 7, "lampred", x, -90)


MODELS = dict(spire_a=spire_a, spire_b=spire_b, spire_c=spire_c, spire_d=spire_d, palace_a=far(palace_a), palace_b=far(palace_b), villa_a=far(villa_a), villa_b=far(villa_b),
              villa_c=far(villa_c), dome=dome, colonnade=far(colonnade), statue=statue, garden_terrace=far(garden_terrace), citadel=citadel)
citadel.ao = 40.0
