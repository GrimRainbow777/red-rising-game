"""The middle city: towers, blocks, markets and the ways between them."""
import math

from kit import TAU, cross, cut, far, grow, ngon, rect


def band(m, o, z, h, out=.12, cap="paint"):
    """A painted belt in the color of the owner."""
    with m.on(own=1):
        m.loft([(grow(o, out), z), (grow(o, out), z + h)], "paint", cap=cap)


@far
def tower_a(m):
    """Stone tower that steps back twice."""
    m.box(28, 28, 4.6, 0, 0, 0, "shops", "roof", fit=True)
    m.ledge(rect(28, 28), 4.6, .8, .6, "concrete")
    z = 5.2
    for w, h in ((26, 45), (21, 30), (15, 18.75)):
        o = cut(w, w, 1.6)
        m.prism(o, z, z + h, "grid", True, "roof")
        m.ledge(o, z + h - .6, .7, 1.0, "concrete")
        m.parapet(o, z + h, 1.2, .4)
        z += h
        if w > 15:
            m.clutter(3, 3, z, 3, w * .40, w * .40, w, high=False)
    band(m, cut(15, 15, 1.6), z - 4.6, 2.6)
    m.box(7, 7, 4, 0, 0, z, "vent", "roof")
    m.clutter(12, 12, z, 5)
    m.beam((0, 0, z + 4), (0, 0, z + 18), .4, "steel")
    m.lights([(0, 0, z + 18)], .4, "lampred")
    m.canopy(9, 0, -14)
    m.spill(rect(28, 28))
    for k in range(4 if not m.far else 0):
        with m.at(0, 0, 0, k * 90):
            for x in (-9.75, -3.25, 3.25, 9.75):                     # stone piers up to the first step
                m.box(.9, .7, 45, x, -13.2, 5.2, "ashlar")
            for x in (-5.2, 5.2):
                m.box(.8, .6, 30, x, -10.7, 50.2, "ashlar")
            m.green(14, 1.8, 0, -11.7, 50.3, 5)
    m.loft([(rect(7.3, 7.3), z + 3.2), (rect(7.3, 7.3), z + 3.7)], "lamp")


@far
def tower_b(m):
    """Slab with long window bands and rounded ends."""
    o = [(x, y) for x, y in ([(14 + 7 * math.cos(a), 7 * math.sin(a)) for a in [(-.5 + i / 6) * math.pi for i in range(7)]]
                             + [(-14 + 7 * math.cos(a), 7 * math.sin(a)) for a in [(.5 + i / 6) * math.pi for i in range(7)]])]
    m.prism(grow(o, 1), 0, 4.6, "shops", True, "roof")
    m.ledge(grow(o, 1), 4.6, .6, .5, "steel")
    m.prism(o, 5, 80, "strip", True, "roof")
    m.parapet(o, 80, 1.4, .4, "steel")
    m.box(5, 17, 92, -4, 0, 0, "concrete", "roof", bevel=.5)
    band(m, rect(5, 17, -4), 84, 5)
    m.clutter(26, 8, 80, 7)
    for z in (30, 55):
        m.ledge(o, z, .5, .8, "steel")
    m.canopy(10, 6, -8.2)
    m.spill(grow(o, 1))
    m.decks(0, 13, -7, 8.75, 19, share=.9)
    with m.at(0, 0, 0, 180):
        m.decks(-13, 13, -7, 8.75, 19, every=2)
    m.green(12, 6, 10, 0, 80.1, 8)
    m.loft([(rect(5.3, 17.3, -4), 90.2), (rect(5.3, 17.3, -4), 90.9)], "lamp")


@far
def tower_c(m):
    """Cross-shaped tower with metal fins."""
    m.prism(cross(32, 32, 7), 0, 4.6, "shops", True, "roof")
    m.prism(cross(30, 30, 9), 4.6, 97.1, "panel", True, "roof")
    m.prism(rect(14, 14), 97.1, 104.6, "panel", True, "roof")
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            for s in (-1, 1):
                m.loft([(rect(.6, 2.2, s * 6.2, -15.6), 4), (rect(.6, 2.2, s * 6.2, -15.6), 100), (rect(.4, .6, s * 6.2, -15), 104)], "steel", cap="steel")
            with m.on(own=1):
                m.box(4, .3, 22, 0, -15.1, 70, "paint")
    m.parapet(cross(30, 30, 9), 97.1, 1.2)
    m.clutter(12, 12, 104.6, 5)
    m.beam((3, 3, 104), (3, 3, 124), .35, "steel")
    m.lights([(3, 3, 124)], .4, "lampred")
    m.canopy(8, 0, -16)
    m.spill(cross(32, 32, 7))
    for k in range(4 if not m.far else 0):
        with m.at(0, 0, 0, k * 90):
            m.decks(-10.4, -6.6, -6, 8.4, 0)
            for z in (28, 52, 76):
                m.box(12.6, .9, 1.1, 0, -15.3, z, "steel", base=True)
            m.box(1.2, .25, 88, 0, -15.12, 8, "steel")
    m.loft([(rect(14.3, 14.3), 103.4), (rect(14.3, 14.3), 104.0)], "lampcool")


@far
def tower_d(m):
    """Glass tower that turns as it rises."""
    m.lathe([(17, 0), (17, 5), (15, 5.4), (14, 5.4)], 20, "shops", smooth=False)
    k = 14 if not m.far else 5
    sec = [(ngon(14.5 - 4.5 * i / k, 8, math.radians(i * 60 / k)), 5.4 + i * 112 / k) for i in range(k + 1)]
    m.loft(sec, "curtain", True, "roof")
    for i in (k // 3, 2 * k // 3):
        m.ledge(sec[i][0], sec[i][1], .5, .9, "steel")
    band(m, sec[-1][0], 113, 5.5, .4)
    m.lathe([(6, 118.5), (5, 121), (1, 122), (.3, 123), (.2, 136), (0, 138)], 8, "steel")
    m.spill(ngon(17, 20))
    m.canopy(8, 0, -16.6)
    m.lathe([(10.6, 112.4), (10.75, 112.7), (10.6, 113)], 8, "lamp", turn=math.radians(60), smooth=False)
    for i in range(1, k, 1 if not m.far else 99):                       # a thin edge on every turn
        m.ledge(sec[i][0], sec[i][1] - .15, .22, .3, "steel")


@far
def tower_e(m):
    """Two towers joined by bridges."""
    m.box(44, 22, 9.2, 0, 0, 0, "shops", "roof", fit=True)
    m.ledge(rect(44, 22), 9.2, .8, .7, "concrete")
    for s, h, l in ((-1, 90, "strip"), (1, 71.25, "strip")):
        o = cut(15, 17, 2.5, s * 13)
        m.prism(o, 9.5, 9.5 + h, l, True, "roof", 0)
        m.parapet(o, 9.5 + h, 1.4, .5, "steel")
        m.clutter(12, 13, 9.5 + h, 5, s * 13, 0, s)
        band(m, o, 9.5 + h - 5.5, 3)
    for z in (38, 62):
        m.box(12, 6, 4.4, 0, 0, z, "curtain", "roof", fit=True, base=True)
        m.beam((-6, 0, z - 4), (6, 0, z), .5, "steel")
        m.beam((6, 0, z - 4), (-6, 0, z), .5, "steel")
    m.canopy(12, 0, -11)
    m.spill(rect(44, 22))
    m.green(9, 14, 0, 0, 9.3, 9)
    for s, f in ((-1, 22), (1, 17)):
        with m.at(s * 13, 0):
            m.decks(-4, 4, -8.5, 13.25, f, every=1)
            for x in (-4.6, 4.6):
                m.box(.5, 1.9, f * 3.75 + 1, x, -9.2, 11, "steel") if not m.far else None
    m.loft([(cut(15.2, 17.2, 2.5, -13), 100.2), (cut(15.2, 17.2, 2.5, -13), 100.7)], "lamp")


@far
def tower_f(m):
    """Tower with sky gardens cut out of its corners."""
    m.box(24, 24, 4.6, 0, 0, 0, "shops", "roof", fit=True)
    z = 4.6
    for i in range(5):
        o = rect(22, 22)
        m.prism(o, z, z + 18.75, "grid" if i % 2 else "strip", True, "roof")
        z += 18.75
        if i < 4:
            m.prism(rect(17, 17, 2 * (-1) ** i, 2 * (-1) ** (i // 2)), z, z + 4.2, "curtain", True, "roof")
            for x, y in ((-9, -9), (9, -9), (9, 9), (-9, 9)):
                m.box(1.2, 1.2, 4.2, x, y, z, "concrete")
                if not m.far:
                    m.lathe([(1.2, z), (1.5, z + 1), (.8, z + 2.2), (0, z + 2.6)], 6, "leaf", x * .85, y * .55)
            z += 4.2
    m.parapet(rect(22, 22), z, 1.3)
    with m.on(own=1):
        for s in (-1, 1):
            m.box(3, .3, 40, s * 6, -11.1, z - 42, "paint")
    m.clutter(20, 20, z, 8)
    m.canopy(8, 0, -12)
    m.spill(rect(24, 24))
    m.loft([(rect(22.2, 22.2), z + .5), (rect(22.2, 22.2), z + .9)], "lamp")
    for i in range(5 if not m.far else 0):                              # frames around the garden floors
        for k in range(4):
            with m.at(0, 0, 4.6 + i * 22.95, k * 90):
                m.box(.7, .5, 18.75, -10.9, -11.1, 0, "steel")
                m.box(.7, .5, 18.75, 0, -11.1, 0, "steel")


def block(m, w, d, floors, layer, roofs, cornice="concrete", shops=True, seed=0):
    z = 4.6 if shops else 0
    if shops:
        m.box(w, d, 4.6, 0, 0, 0, "shops", "roof", fit=True)
        m.ledge(rect(w, d), 4.4, .5, .5, cornice)
    h = floors * 3.75
    m.box(w - .4, d - .4, h, 0, 0, z, layer, "roof", fit=True)
    m.ledge(rect(w - .4, d - .4), z + h - .5, .7, .9, cornice)
    m.parapet(rect(w - .4, d - .4), z + h + .3, 1.1, .4, cornice)
    m.clutter(w, d, z + h, roofs, seed=seed)
    return z + h


@far
def block_a(m):
    """Corner block with an inner court."""
    z = 4.6
    m.box(36, 36, 4.6, 0, 0, 0, "shops", "roof", fit=True)
    m.ledge(rect(36, 36), 4.4, .6, .6, "concrete")
    out, inn = rect(35, 35), rect(15, 15)
    m.loft([(out, z), (out, z + 22.5)], "grid", True)
    m.loft([(inn[::-1], z), (inn[::-1], z + 22.5)], "grid", True)
    for i in range(4):
        j = (i + 1) % 4
        m.quad((*out[i], z + 22.5), (*out[j], z + 22.5), (*inn[j], z + 22.5), (*inn[i], z + 22.5), None, "roof")
    m.ledge(out, z + 22, .7, .9, "concrete")
    m.parapet(out, z + 22.8, 1.1)
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.clutter(30, 8, z + 22.5, 3, 0, -12.5, k)
    band(m, rect(35, 35), z + 18.9, .7, .2, None)          # no lid over the court
    m.spill(rect(36, 36))
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.awnings(-17, 17, -18.05, 4.3, 5, .3)
            m.decks(-16, -9, -17.5, 8.35, 6)
            m.decks(9, 16, -17.5, 8.35, 6)
    m.green(12, 12, 0, 0, 0, 8)
    m.sign(5, 2.2, 0, -18.2, 5.2, 0, 14)


@far
def block_b(m):
    z = block(m, 32, 20, 6, "strip", 7, "steel")
    m.box(8, 8, 5, -8, 2, z, "strip", "roof", fit=True)
    band(m, rect(8, 8, -8, 2), z + 3.6, 1.2)
    if not m.far:
        for i in range(5):
            m.box(4.4, 1.6, .25, -12 + i * 6, -10.6, 3.4, "cloth")
    m.spill(rect(32, 20))
    m.decks(-15, 15, -9.8, 8.35, 5, every=1, share=.8)
    m.green(10, 12, 8, 0, 27.1, 8)
    m.sign(2, 9, -15.4, -11.4, 9, 0, 5)


@far
def block_c(m):
    """A stepped block of terraces."""
    m.box(30, 28, 4.6, 0, 0, 0, "shops", "roof", fit=True)
    z = 4.6
    for i, d in enumerate((27, 21, 15, 9)):
        y = (27 - d) / 2
        m.box(29, d, 7.5, 0, y, z, "grid", "roof", fit=True)
        m.parapet(rect(29, d, 0, y), z + 7.5, 1.0, .3)
        z += 7.5
        if i < 3 and not m.far:
            for k in range(5):
                m.lathe([(.9, z), (1.1, z + .8), (0, z + 2)], 6, "leaf", -11 + k * 5.5, y - d / 2 + 2)
    band(m, rect(29, 9, 0, 9), z - 3, 1.6)
    m.clutter(24, 7, z, 4, 0, 9)
    m.spill(rect(30, 28))
    m.awnings(-14, 14, -14.05, 4.3, 5, .3)
    m.canopy(5, 0, -14)


@far
def block_d(m):
    z = block(m, 24, 24, 9, "panel", 7, "steel")
    with m.on(own=1):
        m.box(.4, 8, 16, 12.1, 0, z - 18, "paint")
        m.box(.4, 8, 16, -12.1, 0, z - 18, "paint")
    m.box(9, .5, 9, 0, -12.2, z - 12, "signs", "steel")
    m.spill(rect(24, 24))
    m.canopy(7, 0, -12)
    for x in (-8, 8):
        m.decks(x - 3, x + 3, -11.8, 8.35, 8)


@far
def block_e(m):
    """A row of narrow houses with pitched roofs."""
    h = (15, 18.75, 15, 22.5)
    for i in range(4):
        x = -13.5 + i * 9
        m.box(8.9, 14, 4.6, x, 0, 0, "shops", fit=True)
        m.box(8.7, 13.6, h[i], x, 0, 4.6, "grid", fit=True)
        m.ledge(rect(8.7, 13.6, x, 0), 4.6 + h[i] - .4, .4, .7, "concrete")
        with m.at(x, 0, 0, 90):
            m.gable(13.6, 8.7, 4.2, 0, 0, 4.9 + h[i], "tiles", "concrete", .4) if i % 2 else m.gable(13.6, 8.7, 3.4, 0, 0, 4.9 + h[i], "corrugated", "concrete", .4)
        m.box(1.2, 1.2, 4, x + 2.6, 3, 5 + h[i], "concrete")
        with m.on(own=1 if i == 2 else 0):
            m.box(7, 1.8, .2, x, -7.6, 3.6, "cloth")
    m.spill(rect(36, 14))
    for i in range(4):
        x = -13.5 + i * 9
        m.decks(x - 2.4, x + 2.4, -6.8, 8.35, int(h[i] // 3.75) - 1, deep=1.1, share=.8)


@far
def block_f(m):
    """Offices over an open arcade, with a glass hall on the roof."""
    m.arcade(34, 7, 7, 2.4, .26, 0, -11, 0, "concrete", back="shops")
    m.box(34, 19.6, 7, 0, 1.2, 0, "shops", fit=True)
    m.box(34, 22, 18.75, 0, 0, 7, "strip", "roof", fit=True)
    m.ledge(rect(34, 22), 7, .7, .8, "concrete")
    m.ledge(rect(34, 22), 25.2, .7, .8, "steel")
    m.box(20, 10, 4, 0, 0, 25.75, "curtain", fit=True)
    with m.at(0, 0, 0, 90):
        m.gable(10, 20, 2.6, 0, 0, 29.75, "curtain", "steel", .3)
    band(m, rect(34, 22), 22.6, .9)
    m.clutter(5, 18, 25.75, 3, 13.5, 0)
    m.clutter(5, 18, 25.75, 3, -13.5, 0, 1)
    m.spill(rect(34, 22), 6)
    m.sign(8, 2.4, 0, -11.3, 26, 0, 11)


@far
def market_hall(m):
    """A long hall under a glass vault."""
    m.box(52, 26, .6, 0, 0, 0, "concrete", "paving")
    for k in (0, 180):
        with m.at(0, 0, 0, k):
            m.arcade(48, 10, 9, 1.4, .22, 0, -12, .6, "ashlar", back="shops")
            m.ledge(rect(48, 1.4, 0, -11.3), 10.4, .5, .6, "marble")
        with m.at(0, 0, 0, k + 90):
            m.arcade(23, 10, 3, 1.4, .2, 0, -24, .6, "ashlar")
            m.face([(-12 + 0, -24, 10.6), (12, -24, 10.6)] + [(12 * math.cos(a), -24, 10.6 + 8 * math.sin(a)) for a in [i * math.pi / 10 for i in range(1, 10)]], None, "curtain")
            with m.on(own=1):
                m.box(12, .25, 2.4, 0, -24.2, 11.2, "paint")
    n = 12 if not m.far else 5
    p = [(12.2 * math.cos(i * math.pi / n), 10.8 + 8.2 * math.sin(i * math.pi / n)) for i in range(n + 1)]
    with m.on(smooth=True):
        for i in range(n):
            a, b = p[i], p[i + 1]
            m.quad((-24, -a[0], a[1]), (24, -a[0], a[1]), (24, -b[0], b[1]), (-24, -b[0], b[1]), [(0, i / 4), (4, i / 4), (4, (i + 1) / 4), (0, (i + 1) / 4)], "curtain")
    for i in range(9 if not m.far else 0):
        with m.at(-24 + i * 6, 0, 0, 90):
            m.strip([(x, 0, z) for x, z in p], .5, .4, "steel")
    m.box(48, 2.4, 1.6, 0, 0, 18.6, "vent", "steel")
    m.spill(rect(52, 26), 7)
    m.lights([(x, 0, 11) for x in range(-20, 21, 8)], .5)


def arcade(m):
    """A covered street of 24 m with shops on both sides. Ends meet the next one."""
    for k in (0, 180):
        with m.at(0, 0, 0, k):
            m.box(24, 5, 4.6, 0, 8.5, 0, "shops", "roof", fit=True)
            m.box(24, 5, 3.75, 0, 8.5, 4.6, "grid", "roof", fit=True)
            m.ledge(rect(24, 5, 0, 8.5), 8.2, .4, .5, "concrete")
            for i in range(5):
                m.box(.5, .5, 7.6, -11.6 + i * 5.8, 5.6, 0, "steel")
            for i in range(4):
                with m.on(own=1 if i % 2 else 0):
                    m.quad((-11.2 + i * 6, 4.6, 3.4), (-6.6 + i * 6, 4.6, 3.4), (-6.6 + i * 6, 6, 4.2), (-11.2 + i * 6, 6, 4.2), None, "cloth")
    n = 8
    p = [(6 * math.cos(i * math.pi / n), 8.2 + 3.4 * math.sin(i * math.pi / n)) for i in range(n + 1)]
    with m.on(mat="glass", layer="steel", smooth=True):
        for a, b in zip(p, p[1:]):
            m.quad((-12, -a[0], a[1]), (12, -a[0], a[1]), (12, -b[0], b[1]), (-12, -b[0], b[1]))
    for i in range(5):
        with m.at(-12 + i * 6, 0, 0, 90):
            m.strip([(x, 0, z) for x, z in p], .35, .3, "steel")
    m.quad((-12, -6, .05), (12, -6, .05), (12, 6, .05), (-12, 6, .05), None, "paving")
    m.lights([(x, 0, 7) for x in (-9, -3, 3, 9)], .4)


@far
def bridge(m):
    """A road bridge of 60 m on three arches, the deck 14 m up. Ends meet the next one."""
    for y in (-5.2, 4.0):
        m.arcade(60, 13, 3, 1.2, .16, 0, y, 0, "concrete", 12, spring=.35, key="")
    for i in range(4):
        x = -30 + i * 20
        m.box(3.4 if 0 < i < 3 else 1.8, 11.4, 13, x if 0 < i < 3 else x * .97, 0, 0, "concrete")
    m.box(60, 12, 1, 0, 0, 13, "concrete", "roof", base=True)
    for s in (-1, 1):
        m.box(60, .4, 1.2, 0, s * 5.8, 14, "steel")
        with m.on(own=1):
            m.box(60, .1, .5, 0, s * 6.05, 13.25, "paint")
        for i in range(6):
            m.beam((-25 + i * 10, s * 5.6, 14), (-25 + i * 10, s * 5.6, 20), .22, "steel")
            m.beam((-25 + i * 10, s * 5.7, 20), (-25 + i * 10, s * 3.6, 20.3), .18, "steel")
            m.box(.4, 1.5, .15, -25 + i * 10, s * 4.0, 20.1, "lamp", base=True)
    m.quad((-30, -.18, 14.03), (30, -.18, 14.03), (30, .18, 14.03), (-30, .18, 14.03), None, "lamp")


def plaza(m):
    """A square of 48 m with a fountain, benches and trees in boxes."""
    m.box(48, 48, .3, 0, 0, 0, "ashlar", "mosaic", bevel=.05)
    m.lathe([(8.2, .3), (8.2, .9), (7.5, .9), (7.5, .4)], 28, "marble", smooth=False)
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(x, y, .75) for x, y in ngon(7.5, 28)], [(x / 15 + .5, y / 15 + .5) for x, y in ngon(7.5, 28)])
    m.lathe([(1.4, .3), (1.1, 2.4), (3.4, 3), (3.4, 3.4), (.6, 3.2), (.5, 5), (1.6, 5.4), (1.6, 5.7), (.3, 5.6), (.25, 7), (0, 7.6)], 16, "marble")
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            for x in (-17, 17):
                m.box(4.5, 4.5, .9, x, -17, .3, "marble", "leaf", bevel=.1)
            for x in (-7, 7):
                m.box(4, .9, .5, x, -14, .3, "marble", bevel=.05)
            m.lathe([(.5, .3), (.3, .8), (.14, 1), (.12, 5.4), (.4, 5.6)], 8, "steel", -11, -21)
            m.lathe([(0, 5.5), (.5, 5.9), (0, 6.4)], 8, "lamp", -11, -21)
            m.pool(9, -11, -21, .36)
            with m.on(own=1):
                m.box(6, .15, 1, 0, -23.8, .0, "paint")


@far
def elevated_track(m):
    """24 m of track for the tram, 10 m up. Ends meet the next one."""
    m.loft([(cut(2.6, 2.2, .4), 0), (cut(1.8, 1.6, .3), 7.2), (cut(4.2, 2.2, .3), 8.8)], "concrete", cap="concrete")
    m.box(24, 4.2, 1.0, 0, 0, 8.8, "concrete", base=True)
    for s in (-1, 1):
        m.box(24, .3, .5, 0, s * 1.0, 9.8, "steel")
        m.box(24, .15, .7, 0, s * 2.1, 9.6, "steel")
        with m.on(own=1):
            m.box(24, .06, .3, 0, s * 2.16, 9.2, "paint")
    m.quad((-12, -.12, 9.86), (12, -.12, 9.86), (12, .12, 9.86), (-12, .12, 9.86), None, "lampcool")


def landing_pad(m):
    """A round pad on a stem, 22 m across, the deck 8 m up."""
    n = 24
    m.lathe([(3.6, 0), (3, 1), (2.6, 5), (6, 6.6), (11, 7.2), (11, 8)], n, "steel")
    m.face([(x, y, 8) for x, y in ngon(11, n)], [(x / 22 + .5, y / 22 + .5) for x, y in ngon(11, n)], "pad")
    with m.on(own=1):
        m.lathe([(11.05, 7.3), (11.05, 7.8)], n, "paint")
    m.box(4, 5, 3.4, 9, 9.6, 8 - 3.4, "vent", "steel")
    m.box(5, 3, .4, 0, 12, 7.5, "steel", base=True)
    m.box(4, 4, 11, 0, 15, 0, "panel", "roof", fit=True)
    for i in range(8):
        a = (i + .5) * TAU / 8
        m.beam((2.5 * math.cos(a), 2.5 * math.sin(a), 2.6), (9 * math.cos(a), 9 * math.sin(a), 7.1), .4, "steel")


MODELS = dict(tower_a=tower_a, tower_b=tower_b, tower_c=tower_c, tower_d=tower_d, tower_e=tower_e, tower_f=tower_f, block_a=block_a, block_b=block_b, block_c=block_c,
              block_d=block_d, block_e=block_e, block_f=block_f, market_hall=market_hall, arcade=arcade, bridge=bridge, plaza=plaza, elevated_track=elevated_track, landing_pad=landing_pad)
