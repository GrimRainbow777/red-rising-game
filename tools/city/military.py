"""Walls, gates, guns and shields."""
import math

from kit import TAU, cut, far, grow, ngon, rect


@far
def fort_wall(m):
    """24 m of wall, 18 m high. Ends meet the next one. Outside is the front."""
    s = [(rect(24, 10), 0), (rect(24, 8), 4), (rect(24, 6.4), 15)]
    for (a, z0), (b, z1) in zip(s, s[1:]):
        for i in (0, 2):
            j = i + 1
            m.quad((*a[i], z0), (*a[j], z0), (*b[j], z1), (*b[i], z1), None, "concrete" if z0 == 0 else "armor")
    for y, o in ((-3.8, 1), (3.8, -1)):
        m.box(24, 1.4, 3, 0, y, 14, "concrete", base=True)
    m.quad((-12, -3.2, 15.6), (12, -3.2, 15.6), (12, 3.2, 15.6), (-12, 3.2, 15.6), None, "paving")
    for i in range(6):
        m.box(2.2, 1.4, 1.6, -10 + i * 4, -3.8, 17, "concrete", bevel=.25)
    for x in (-8, 0, 8):
        m.loft([(rect(2.4, 2.6, x, -4.4), 0), (rect(1.8, 1.6, x, -3.8), 14)], "concrete")
        m.box(1.2, .3, .35, x + 4, -4.6, 12.6, "lamp")
    with m.on(own=1):
        m.box(24, .15, 1.1, 0, -4.56, 14.8, "paint")
    for s in (-1, 1):        # closes the ends
        p = [(s * 12, -5, 0), (s * 12, 5, 0), (s * 12, 3.2, 15.6), (s * 12, -3.2, 15.6)]
        m.quad(*(p if s > 0 else p[::-1]), None, "concrete")
    for x in (-4, 4):
        m.pool(8, x, -9)


@far
def fort_gate(m):
    """A gate of 36 m between two towers."""
    for s in (-1, 1):
        o = cut(12, 16, 2.5, s * 13)
        m.loft([(grow(o, 1), 0), (o, 5), (grow(o, -.8), 26)], "armor", cap="paving")
        m.ledge(grow(o, -.8), 25, 1.2, 2.4, "concrete")
        m.parapet(grow(o, .3), 27.2, 1.6, .7)
        m.box(4, 5, 4, s * 13, 0, 26.5, "panel", "steel", fit=True)
        m.lights([(s * 13, 0, 31.5)], .5, "lampred")
        m.flag(4, 12, s * 13, -7.9, 22)
        m.box(1, .4, 12, s * 7.6, -7.4, 2, "lamp")
    m.arcade(14.5, 22, 1, 9, .22, 0, -4.5, 0, "concrete", 10, spring=.45, key="")
    m.box(12, 1, 15, 0, 0, 0, "armor")
    m.box(.3, 1.3, 13, 0, 0, 0, "lampred")
    m.box(15, 10, 2, 0, 0, 22, "concrete", "paving", bevel=.3)
    with m.on(own=1):
        m.box(10, .2, 2.4, 0, -4.7, 18.8, "paint")
    m.spill(rect(40, 18), 8)


def gun(m, s=1.0, own=1.0):
    """A turret with two barrels that point to the front and up."""
    with m.at(0, 0, 0, 0, s):
        m.lathe([(3, 0), (3, .8), (2.4, 1.2)], 14, "steel", smooth=False, cap="steel")
        m.loft([(cut(4.6, 5.4, 1.2), 1.2), (cut(4.2, 5, 1.2), 2.8), (cut(2.4, 3, .7), 4)], "armor", cap="armor")
        with m.on(own=own):
            m.box(3, .2, .7, 0, -2.62, 1.6, "paint")
        for x in (-.9, .9):
            m.tube([(x, -1, 2.8), (x, -4.6, 3.9)], .42, 8, "steel")
            m.tube([(x, -4.6, 3.9), (x, -9, 5.25)], .24, 8, "steel", caps=True)
            m.tube([(x, -8.4, 5.06), (x, -9.1, 5.28)], .36, 8, "steel", caps=True)


@far
def fort_tower(m):
    """A corner tower with a gun."""
    o = ngon(8, 8, math.pi / 8)
    m.loft([(grow(o, 1.6), 0), (o, 6), (grow(o, -1), 27)], "armor")
    m.ledge(grow(o, -1), 25.6, 1.8, 2.6, "concrete")
    m.prism(grow(o, .6), 28, 28.4, "concrete", cap="paving")
    m.parapet(grow(o, .7), 28.2, 1.6, .7)
    with m.on(own=1):
        m.loft([(grow(o, -.55), 20.6), (grow(o, -.7), 23)], "paint")
    m.loft([(grow(o, -.5), 16), (grow(o, -.55), 16.5)], "lamp")
    with m.at(0, 0, 28.4):
        gun(m, .9)
    m.beam((3.4, 3.4, 28), (3.4, 3.4, 41), .25, "steel")
    m.lights([(3.4, 3.4, 41)], .4, "lampred")


@far
def barracks(m):
    """Two long halls and a watch room."""
    for s in (-1, 1):
        m.box(32, 9, 7.5, 0, s * 8, 0, "panel", "roof", fit=True)
        m.loft([(rect(32.6, 9.6, 0, s * 8), 7.5), (rect(31, 5, 0, s * 8), 9.6)], "armor", cap="steel")
        m.clutter(28, 4, 9.6, 4, 0, s * 8, s)
        with m.on(own=1):
            m.box(32.2, 9.2, .6, 0, s * 8, 6.6, "paint")
        for x in (-10, 0, 10):
            m.box(2, .4, 2.8, x, s * 8 - 4.7, 0, "steel")
            m.box(1.4, .5, .25, x, s * 8 - 4.8, 3.2, "lamp")
    m.box(8, 8, 11.25, 0, 0, 0, "panel", "steel", fit=True)
    m.box(9, 9, .6, 0, 0, 11.25, "steel")
    m.beam((0, 0, 11), (0, 0, 21), .3, "steel")
    m.lights([(0, 0, 21)], .35, "lampred")
    m.flag(5, 3, .15, 0, 20, drop=False)
    m.spill(rect(32, 26), 5)


@far
def shield_generator(m):
    """Three claws around a bright core."""
    m.lathe([(14, 0), (14, 1.6), (11, 3), (8, 3), (7, 5), (4, 6)], 24, "armor", smooth=False, cap="steel")
    n = 8 if not m.far else 4
    for k in range(3):
        with m.at(0, 0, 0, k * 120 + 90):
            p = [(12.4 * math.cos(t) ** .8 if t < 1.5 else 1.8, 0, 2 + 26 * math.sin(t)) for t in [i / n * 1.35 for i in range(n + 1)]]
            for i in range(n):
                a, b = p[i], p[i + 1]
                w0, w1 = 3.4 * (1 - i / n * .7), 3.4 * (1 - (i + 1) / n * .7)
                m.ring([(a[0] + 1.6, -w0 / 2, a[2]), (a[0] + 1.6, w0 / 2, a[2]), (a[0] - 1, w0 / 2, a[2]), (a[0] - 1, -w0 / 2, a[2])],
                       [(b[0] + 1.6, -w1 / 2, b[2]), (b[0] + 1.6, w1 / 2, b[2]), (b[0] - 1, w1 / 2, b[2]), (b[0] - 1, -w1 / 2, b[2])], "armor")
            with m.on(own=1):
                m.box(1.2, 2.2, 4, 13.6, 0, 1.6, "paint", bevel=.2)
    m.lathe([(2.2, 6), (1.6, 8), (1.0, 12)], 12, "steel")
    m.lathe([(0, 12), (2.2, 13), (3, 15.4), (2.2, 17.8), (0, 18.8)], 14, "lampcool")
    for z in (13.4, 17.4):
        m.lathe([(3.8, z - .3), (4.3, z), (3.8, z + .3), (3.4, z), (3.8, z - .3)], 18, "gold")
    m.lathe([(1.2, 19.6), (.5, 24), (0, 31)], 8, "steel")
    m.lights([(0, 0, 31)], .4, "lampcool")
    m.pool(24, 0, 0, .15, 1.2, "lampcool")


def parade_ground(m):
    """A field of 60 by 40 m with a stand for the review and flags."""
    m.box(60, 40, .3, 0, 0, 0, "concrete", "paving")
    for y in (-10, -3, 4):
        m.quad((-26, y - .15, .32), (26, y - .15, .32), (26, y + .15, .32), (-26, y + .15, .32), None, "paint")
    m.box(22, 7, 1.6, 0, 15, .3, "marble", "marble", bevel=.1)
    m.box(14, 5, 1.6, 0, 16, 1.9, "marble", bevel=.1)
    m.stairs(5, 1.6, 2.4, 5, 0, 9.1, .3)
    m.box(16, .8, 9, 0, 18.6, .3, "marble", bevel=.2)
    with m.on(own=1):
        m.box(8, .2, 6, 0, 18.1, 2.8, "paint")
    for i in range(5):
        for s in (-1, 1):
            x, y = s * 28.6, -16 + i * 7
            m.beam((x, y, .3), (x, y, 11), .16, "steel")
            m.flag(3.4, 2.2, x + .1, y, 10.8, drop=False)
            m.lathe([(0, 10.9), (.25, 11.2), (0, 11.6)], 6, "gold", x, y)
    m.spill(rect(16, 1, 0, 18.6), 9, .36)


@far
def gun_tower(m):
    """A heavy gun on a squat tower, against ships."""
    o = cut(18, 18, 4)
    m.loft([(grow(o, 2), 0), (o, 5), (grow(o, -2), 14)], "armor", cap="concrete")
    m.ledge(grow(o, -2), 13, 1.2, 1.6, "concrete")
    with m.on(own=1):
        m.loft([(grow(o, -1.3), 11.2), (grow(o, -1.62), 12.6)], "paint")
    with m.at(0, 0, 14):
        gun(m, 2.1)
    for k in range(4):
        with m.at(0, 0, 0, k * 90):
            m.box(4, .5, 4, 0, -9.7, 0, "vent")
            m.lights([(7, -7, 15.4)], .4, "lampred")


MODELS = dict(fort_wall=fort_wall, fort_gate=fort_gate, fort_tower=fort_tower, barracks=barracks, shield_generator=shield_generator, parade_ground=parade_ground, gun_tower=gun_tower)
