"""Models for four famous places: the cavern of Lykos, Agea in its canyon, the Citadel of Luna, and the High City above Lost City."""
import math

import bpy
import numpy as np

from kit import TAU, cut, far, grow, ngon, rect


# ================================================================ Lykos

def cave_home(m, kind):
    """The front of a home cut into rock, six meters wide: metal door, a lit window, pipes, and a stone stoop. It stands with its back in the wall."""
    w, h = 6.2, 5.6
    with m.on(dirt=.8, layer="rock"):
        x0 = (-1.6, 1.5, -.2)[kind]                                 # the door
        m.box(w, 2.4, .5, 0, 1.2, h - .5, "rock", base=True)
        m.box(w * .96, 2.0, h, 0, 1.4, 0, "patch" if kind == 2 else "ashlar")
        m.box(1.5, .3, 2.5, x0, .28, .3, "rust", bevel=.05)
        for s in (-1, 1):
            m.box(.28, .5, 2.9, x0 + s * .9, .2, 0, "rust")
        m.box(2.3, .7, .3, x0, .1, 2.9, "rust", base=True)
        for x, z, a, b in (((1.4, 1.2, 1.5, 1.2), (.9, 3.7, 1.1, .9), (-1.5, 3.7, .9, .9)), ((-1.5, 1.2, 1.7, 1.2), (1.6, 3.8, 1, .8)), ((1.9, 1.3, 1.1, 1.3), (-2, 1.3, 1.1, 1.3), (0, 3.7, 1.8, .8)))[kind]:
            with m.on(glow=.5, dirt=0):
                m.box(a, .3, b, x, .3, z, "gold")
            if not m.far:
                m.box(a + .3, .4, .16, x, .25, z - .16, "rust", base=True)
                m.box(.09, .36, b, x, .22, z, "rust")
        if not m.far:
            m.box(2.4, 1.0, .3, x0, -.2, 0, "rock")
            m.tube([(w * .42, .1, 0), (w * .42, .1, 3.2), (w * .2, .1, 3.5), (w * .2, .3, 5.4)], .13, 5, "rust")
            if kind != 1:
                with m.on(own=0, layer="cloth"):                    # washing on a line
                    for i in range(4):
                        a = -2.4 + i * 1.1
                        m.quad((a, -.75, 1.9 - i % 2 * .3), (a + .8, -.75, 1.9 - i % 2 * .3), (a + .8, -.75, 3.1), (a, -.75, 3.1))
                        m.quad((a + .8, -.75, 1.9 - i % 2 * .3), (a, -.75, 1.9 - i % 2 * .3), (a, -.75, 3.1), (a + .8, -.75, 3.1))
                m.beam((-2.9, -.75, 3.12), (2.6, -.75, 3.12), .04, "rust")
            m.lights([(x0, -.15, 3.3)], .2)
    m.pool(3.4, x0, -1.2, .08, .7)


@far
def cave_home_a(m): cave_home(m, 0)


@far
def cave_home_b(m): cave_home(m, 1)


@far
def cave_home_c(m): cave_home(m, 2)


def rope_ladder(m):
    """A rope for a stair: seven and a half meters from one ledge to the next."""
    with m.on(dirt=.4):
        for s in (-1, 1):
            m.tube([(s * .35, -.35, 0), (s * .34, -.2, 3.6), (s * .35, .25, 7.6)], .045, 4, "cloth")
        for i in range(17):
            z = .35 + i * .43
            m.beam((-.4, -.33 + z * .07, z), (.4, -.33 + z * .07, z), .07, "rust")


@far
def tavern(m):
    """An open front at the foot of the wall: doors that never close, benches, smoke and light."""
    with m.on(dirt=.6):
        m.box(16, 5, 7, 0, 2.6, 0, "rock", "rock")
        for x in (-5.2, 0, 5.2):
            with m.on(glow=.42, dirt=0):
                m.box(3.6, .2, 4, x, .05, .2, "gold")
            m.box(.5, 1, 5, x - 2.2, -.2, 0, "rust")
            m.box(.5, 1, 5, x + 2.2, -.2, 0, "rust")
            if not m.far:
                m.box(1.1, .5, 2.6, x - .9, -.2, .2, "rust")
                m.box(3.4, .6, 1.1, x + .3, -.1, .2, "patch", "rust")
        m.box(16.6, 2.6, .4, 0, -.8, 5, "corrugated", base=True)
        m.sign(3, 1.6, -4.8, -1.4, 5.5)
        m.sign(2.2, 1.6, 4.6, -1.4, 5.5)
        for x in (-7, -2.4, 2.8, 7) if not m.far else ():
            m.lights([(x, -1.7, 4.5)], .22)
            m.beam((x, -1.7, 4.7), (x, -1.7, 5), .05, "rust")
    m.pool(9, 0, -3)


def long_table(m):
    """A table with two benches, cups and a lamp."""
    with m.on(dirt=.6):
        m.box(5.4, 1.1, .12, 0, 0, .82, "rust", base=True)
        for s in (-1, 1):
            m.box(.12, .9, .82, s * 2.3, 0, 0, "rust")
            m.box(5.2, .4, .08, 0, s * 1.05, .46, "rust", base=True)
            for x in (-2.2, 2.2):
                m.box(.1, .34, .46, x, s * 1.05, 0, "rust")
        for i in range(7):
            m.box(.12, .12, .18, -2.4 + i * .8, (-1) ** i * .3, .94, "steel")
        m.lights([(.2, 0, 1.12)], .12)


@far
def gallows(m):
    """The scaffold in the middle of the common: rusty stairs, a platform for two dozen, posts and beams. It is empty."""
    with m.on(dirt=.9, layer="rust"):
        m.box(15, 8, .35, 0, 0, 4.4, "rust", base=True)
        for x in (-7, -2.4, 2.4, 7):
            for y in (-3.6, 3.6):
                m.beam((x, y, 0), (x, y, 4.4), .34)
            if not m.far:
                m.beam((x, -3.6, .3), (x, 3.6, 4.2), .16)
                m.beam((x, 3.6, .3), (x, -3.6, 4.2), .16)
        for x in (-4.7, 0, 4.7) if not m.far else ():
            m.beam((x - 2.2, -3.6, .3), (x + 2.2, -3.6, 4.2), .14)
            m.beam((x - 2.2, 3.6, 4.2), (x + 2.2, 3.6, .3), .14)
        for s in (-1, 1):                                           # the frame above
            m.box(.6, .6, 9.4, s * 6, 0, 4.7, "rust")
            m.beam((s * 6, 0, 11.6), (s * 3.6, 0, 13.9), .34)
            m.beam((s * 6, 0, 7), (s * 6, 3, 4.8), .24)
            m.beam((s * 6, 0, 7), (s * 6, -3, 4.8), .24)
        m.box(14, .7, .7, 0, 0, 13.9, "rust", base=True)
        m.box(2.2, 2.2, .1, 0, 0, 4.76, "steel")                    # the trapdoor
        m.stairs(2.6, 4.75, 7.4, 16, 0, -11.4, 0, "rust")
        for s in (-1, 1):
            m.beam((s * 1.35, -11.4, 1.1), (s * 1.35, -4, 5.8), .1)
            for k in range(5) if not m.far else ():
                m.beam((s * 1.35, -11.2 + k * 1.75, k * 1.1 + .1), (s * 1.35, -11.2 + k * 1.75, k * 1.1 + 1.25), .08)
            m.beam((s * 7.4, -3.9, 5.8), (s * 7.4, 3.9, 5.8), .09)
            m.beam((-7.4, 3.9, 5.8), (7.4, 3.9, 5.8), .09)
        m.lights([(s * 7.2, y, 6.1) for s in (-1, 1) for y in (-3.8, 3.8)], .2, "lampcool")
    m.pool(9, 0, 0, .1, .6, "lampcool")


@far
def pot(m):
    """The station of the guards: a metal dome sunk upside down into the roof, with windows that look down. Its rim is at the height of the origin."""
    n = 28
    with m.on(dirt=.35):
        m.lathe([(8.4, -17.6), (15.4, -15.4)], n, "armor")
        with m.on(glow=.5):
            m.lathe([(15.4, -15.4), (20.8, -11.8)], n, "lampcool", smooth=False)
        m.lathe([(20.8, -11.8), (23.8, -8.6)], n, "armor")
        m.lathe([(23.8, -8.6), (24.6, -8.6), (24.6, -7.2), (23.8, -7.2)], n, "rust", smooth=False)
        with m.on(glow=.35):
            m.lathe([(23.8, -7.2), (25.6, -3.6)], n, "lampcool", smooth=False)
        m.lathe([(25.6, -3.6), (27, -3.6), (28.6, 3), (26, 3.5)], n, "armor", smooth=False)
        with m.on(layer="armor"):                                    # the ribs over the panes
            for k in range(14):
                with m.at(0, 0, 0, k * 360 / 14):
                    m.beam((8.4, 0, -17.9), (15.6, 0, -15.7), .7)
                    m.beam((15.4, 0, -15.7), (21, 0, -12), .7)
                    m.beam((21, 0, -12), (25.9, 0, -3.4), .7)
        m.face([(8.4 * math.cos(-i * TAU / n), 8.4 * math.sin(-i * TAU / n), -17.6) for i in range(n)], None, "steel")   # the hatch of the lift
        m.lathe([(7.4, -17.9), (8, -18.5), (8.6, -17.9)], n, "lampred", smooth=False)
        for k in range(4) if not m.far else ():                      # searchlights
            with m.at(0, 0, 0, 45 + k * 90):
                m.box(1.6, 2, 1.6, 0, -23, -11.6, "armor", base=True)
                m.lights([(0, -24, -11.4)], .7, "lampcool")
                m.tube([(4, -22, -10), (9, -20, -2)], .4, 6, "steel")


@far
def tunnel_arch(m):
    """The mouth of a tunnel to another township: a steel frame around a hole, with lamps and a metal sign. The opening is 13 m wide and 11 m high."""
    with m.on(dirt=.7):
        for y in (0, 14, 28) if not m.far else (0,):
            w = 6.6
            pts = [(-w - .8, 0), (-w - .8, 6.4), (-w * .62, 11), (w * .62, 11), (w + .8, 6.4), (w + .8, 0)]
            for (x0, z0), (x1, z1) in zip(pts, pts[1:]):
                m.beam((x0, y, z0), (x1, y, z1), 1.3 if y == 0 else .8, "rust", 1.3 if y == 0 else .8)
            m.lights([(-w + .4, y + 1, 6), (w - .4, y + 1, 6)], .32)
        m.sign(4.4, 2.2, 0, -.9, 11.4)
        m.tube([(-7.6, -.4, 0), (-7.6, -.4, 7), (-4.6, -.4, 11.8), (-4.6, 3, 11.8)], .4, 6, "rust")
        for x in (-1.1, 1.1):
            m.box(.2, 46, .24, x, 18, 0, "steel")                    # rails for the ore carts
    m.pool(11, 0, -2)


@far
def claw_drill(m):
    """The clawDrill: a hand of metal, ninety meters from the seat at its elbow down to ten glowing fingers. The origin is where it hangs from its bridge."""
    with m.on(dirt=.55):
        for s in (-1, 1):                                           # the bridge over the shaft
            m.truss((-52, s * 6, 2), (52, s * 6, 2), 5, 14, .5, "steel")
        m.box(22, 20, 7, 0, 0, 1, "armor", "steel", bevel=1, base=True)
        m.box(9, 9, 6, 0, 0, 8, "panel", "steel", fit=True)
        with m.on(own=1):
            m.box(22.3, 20.3, 1.4, 0, 0, 5, "paint", base=True)
        m.lathe([(4.2, -26), (4.6, -24), (4.6, -3), (6.4, 1)], 14, "steel")
        for k in range(3):
            with m.at(0, 0, 0, k * 120 + 30):
                m.tube([(6, 0, 0), (6.6, 0, -14), (5, 0, -26)], .7, 6, "rust")
        # the elbow with the seat of the Helldiver, in a ring of yellow light
        m.lathe([(0, -39), (6, -37), (9, -32), (8, -27), (3.6, -25)], 16, "armor")
        with m.on(glow=.8):
            m.lathe([(9, -32.8), (9.7, -32), (9, -31.2)], 20, "lamp", smooth=False)
        m.lathe([(0, -30), (1.6, -29.6), (2, -28), (0, -26.4)], 10, "lampcool", 0, -8.6)
        m.box(3, 3, .5, 0, -9.4, -31.4, "steel", base=True)
        # the forearm and the palm
        m.lathe([(3.4, -62), (5.2, -52), (4.4, -38)], 14, "steel")
        for k in range(5):
            with m.at(0, 0, 0, k * 72):
                m.tube([(6, 0, -36), (7.6, 0, -48), (6, 0, -62)], .9, 6, "rust")
        m.lathe([(5, -73), (10.5, -70), (11.5, -66), (8, -61), (3, -60)], 16, "armor")
        with m.on(own=1):
            m.lathe([(11.6, -67.4), (11.9, -66.4), (11.6, -65.4)], 16, "paint", smooth=False)
        for k in range(10):                                         # ten fingers
            r = 9.6 if k % 2 else 6.4
            with m.at(0, 0, 0, k * 36):
                a, b, c = (r, 0, -69), (r + 8.4, 0, -79 - k % 2 * 2), (r + 2.6, 0, -94 - k % 3 * 3)
                m.lathe([(0, -72), (2, -70.6), (2, -67.8), (0, -66.4)], 8, "rust", r, 0)
                m.tube([a, b], 1.25, 7, "armor", 1.0)
                m.lathe([(0, b[2] - 1.7), (1.7, b[2]), (0, b[2] + 1.7)], 7, "steel", b[0], 0)
                m.tube([b, ((b[0] + c[0]) / 2, 0, (b[2] + c[2]) / 2)], .95, 7, "steel", .8)
                with m.on(glow=1):
                    m.tube([((b[0] + c[0]) / 2, 0, (b[2] + c[2]) / 2), c], .8, 6, "lampred", .15)
        m.lights([(s * 10.5, t * 9.5, .4) for s in (-1, 1) for t in (-1, 1)], .8)


@far
def spiderworm(m):
    """An animal made by carvers: a thick furry body of two meters, long thin legs."""
    r = [(0, 0), (.16, .08), (.24, .35), (.2, .62), (.3, .9), (.42, 1.3), (.36, 1.72), (.14, 1.98), (0, 2.02)]
    with m.on(dirt=.35, layer="cloth"), m.at(0, 1, .62, tilt=90):
        m.lathe(r, 9 if not m.far else 6, "cloth")
    for s in (-1, 1):
        for k in range(4):
            y = -.55 + k * .3
            a = (.2 * s, y, .62)
            b = ((.85 + .1 * (k % 2)) * s, y + (k - 1.5) * .28, 1.25)
            c = ((1.45 - .1 * (k % 2)) * s, y + (k - 1.5) * .75, 0)
            if m.far:
                m.beam(b, c, .06, "rust")
            else:
                m.tube([a, b, c], .045, 4, "rust", .02)
    m.lights([(s * .08, -1.03, .68) for s in (-1, 1)], .035, "lampred")


@far
def grav_lift(m):
    """An open platform with a rail, held up by gravity alone."""
    with m.on(dirt=.3):
        m.prism(cut(11, 11, 2.4), -.9, 0, "armor", cap="steel", base=True)
        with m.on(glow=.7):
            m.lathe([(3.8, -1.1), (4.2, -.9), (3.4, -.9)], 16, "lampcool", smooth=False)
        o = cut(10.4, 10.4, 2.2)
        for i, (x, y) in enumerate(o):
            q = o[(i + 1) % 8]
            m.beam((x, y, 0), (x, y, 1.15), .12, "steel")
            if i != 0:
                m.beam((x, y, 1.15), (q[0], q[1], 1.15), .1, "steel")
                m.beam((x, y, .3), (q[0], q[1], .3), .1, "steel")
        m.lights([(x, y, 1.25) for x, y in o[::2]], .16, "lampcool")


def silk_pole(m):
    """Long silver poles with silk wound around them, leaning in a rack."""
    m.box(6, .5, .5, 0, .6, 3.4, "rust", base=True)
    for s in (-1, 1):
        m.beam((s * 2.9, .6, 0), (s * 2.9, .6, 3.6), .24, "rust")
    for i in range(8):
        x = -2.5 + i * .7
        a, b = (x, -.5, 0), (x + .1, .9, 5.6)
        m.beam(a, b, .07, "steel")
        k = m.rnd.uniform(.3, .55)
        with m.on(layer="cloth", smooth=True):
            m.tube([(x + .1 * t, -.5 + 1.4 * t, 5.6 * t) for t in (k - .22, k - .15, k + .15, k + .22)], .16, 6, "cloth")


@far
def pit_head(m):
    """What the surface shows of a mine: a dull blister of metal in the frost, a deck black from engines, a mast, and a small garden under glass."""
    with m.on(dirt=.5):
        m.lathe([(46, -4), (44, 5), (36, 12.5), (22, 17), (9, 19), (0, 19.4)], 28, "armor")
        for k in range(12) if not m.far else range(6):
            with m.at(0, 0, 0, k * (30 if not m.far else 60)):
                m.strip([(46.3, 0, -3), (44.4, 0, 5), (36.3, 0, 12.7), (22, 0, 17.3), (9, 0, 19.3)], 1.2, .7, "rust")
        for k in range(16) if not m.far else ():
            a = math.radians(k * 22.5 + 11)
            if k not in (11, 12):
                with m.on(glow=.6), m.at(44.6 * math.cos(a), 44.6 * math.sin(a), 4.2, math.degrees(a) + 90):
                    m.box(3.4, .8, 1, 0, 0, 0, "lamp", base=True)
        m.box(20, 26, 11, 0, -44, -2, "armor", "steel", bevel=1)      # the gate
        m.box(12, .6, 7, 0, -57.2, -1, "vent")
        m.sign(6, 2, 0, -57.5, 7)
        m.prism(cut(74, 50, 12), -3, 2.2, "concrete", cap="pad")      # the landing deck
        for (x, y) in ((-34, -20), (34, -20), (-34, 20), (34, 20)):
            m.lights([(x, y - 0, 2.8)], .5)
        m.truss((24, 30, 8), (24, 30, 58), 2.4, 9, .3)
        m.lights([(24, 30, 59), (24, 30, 36)], .7, "lampred")
        m.lathe([(0, 21), (7, 24), (9, 28), (8.6, 28)], 16, "steel", -8, 6)
        for x, y in ((-26, 30), (-18, 38)):
            m.lathe([(2.6, 6), (2.6, 26), (3.2, 27)], 10, "rust", x, y)
    with m.at(58, 18, 0):                                             # the garden
        m.lathe([(11, -3), (11, 1.6)], 20, "concrete")
        m.glass_dome(10.6, 8, 1.6, 20, 5, frame="steel", ribs=8, hoops=2)
        with m.on(glow=.25):
            m.green(9, 9, 0, 0, .8, 9)
    m.pool(24, 0, -66)


@far
def deck_black(m):
    """A landing deck, black from the engines of shuttles."""
    with m.on(dirt=1):
        m.prism(cut(64, 48, 12), -4, 1.6, "concrete", cap="steel")
        m.box(20, 1.2, 9, 0, 24, 0, "armor", "steel")
    m.lights([(x, y, 2.2) for x in (-29, 0, 29) for y in (-21, 21)], .5)
    m.lathe([(9, 1.75), (10, 1.75)], 24, "lampred", smooth=False)


@far
def pine(m):
    """A tall dark conifer of the cold forests."""
    h = 21
    with m.on(layer="rust"):
        m.lathe([(.42, 0), (.3, h * .5), (.05, h * .96)], 5, "rust")
    n = 8 if not m.far else 5
    with m.on(layer="leaf", dirt=.2):
        for i in range(n):
            t = i / n
            r, z = 3.9 * (1 - t) ** .8 + .35, h * (.12 + .84 * t)
            step = h * .84 / n * 1.75
            k = 11 if not m.far else 6
            for j in range(k):
                a, b = (j + i * .37) * TAU / k, (j + 1 + i * .37) * TAU / k
                o = r * (1 + .18 * (-1) ** j)
                q = r * (1 + .18 * (-1) ** (j + 1))
                m.face([(o * math.cos(a), o * math.sin(a), z - .5 * (j % 2)), (q * math.cos(b), q * math.sin(b), z - .5 * ((j + 1) % 2)), (0, 0, z + step)])


# ================================================================ Agea

_sculpted = {}


def sculpt(m, name, field, lo, hi, cell, tris, layer="marble"):
    """A statue in one piece. field(x, y, z) is the distance to its surface, worked out on a grid and made simple again to so many triangles."""
    key = (name, tris if not m.far else tris // 5)
    if key not in _sculpted:
        ax = [np.arange(lo[k], hi[k] + cell, cell) for k in range(3)]
        d = field(*np.meshgrid(*ax, indexing="ij"))
        s = d < 0
        n = [len(a) for a in ax]
        corners = sum(s[i:n[0] - 1 + i, j:n[1] - 1 + j, k:n[2] - 1 + k].astype(int) for i in (0, 1) for j in (0, 1) for k in (0, 1))
        mixed = (corners > 0) & (corners < 8)
        total, count = np.zeros((*mixed.shape, 3)), np.zeros(mixed.shape)
        cube = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
        cut_ = lambda c: d[c[0]:n[0] - 1 + c[0], c[1]:n[1] - 1 + c[1], c[2]:n[2] - 1 + c[2]]
        for a in cube:                                               # the middle of the places where the surface cuts the edges of a cell
            for b in cube:
                if sum(b) - sum(a) == 1 and sum(abs(p - q) for p, q in zip(a, b)) == 1:
                    da, db = cut_(a), cut_(b)
                    hit = (da < 0) != (db < 0)
                    f = np.where(hit, da / np.where(hit, da - db, 1), 0)
                    for q in range(3):
                        total[..., q] += np.where(hit, a[q] + (b[q] - a[q]) * f, 0)
                    count += hit
        ids = -np.ones(mixed.shape, int)
        ids[mixed] = np.arange(mixed.sum())
        at = np.argwhere(mixed)
        v = (at + total[mixed] / count[mixed][:, None]) * cell + np.array(lo)
        faces = []
        for q in range(3):
            u, w = (q + 1) % 3, (q + 2) % 3
            for c in np.argwhere(np.diff(s.astype(int), axis=q) != 0):
                if c[u] == 0 or c[w] == 0 or c[u] >= n[u] - 1 or c[w] >= n[w] - 1:
                    continue
                e = [tuple(c - np.eye(3, dtype=int)[u] * i - np.eye(3, dtype=int)[w] * j) for i, j in ((0, 0), (1, 0), (1, 1), (0, 1))]
                r = [int(ids[g]) for g in e]
                faces.append(r if s[tuple(c)] else r[::-1])
        me = bpy.data.meshes.new(name)
        me.from_pydata([tuple(p) for p in v], [], faces)
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        mod = ob.modifiers.new("less", "DECIMATE")
        mod.ratio = min(1, key[1] / (len(faces) * 2))
        done = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        _sculpted[key] = [[tuple(done.vertices[i].co) for i in p.vertices] for p in done.polygons]
        bpy.data.objects.remove(ob)
    with m.on(smooth=True):
        for f in _sculpted[key]:                                     # a small piece of one slab, so that no joints run over it
            m.face(f, [(.03 + (p[0] + p[1]) * .009 % .15, .03 + p[2] * .012 % .15) for p in f], layer)


def _ball(x, y, z, cx, cy, cz, a, b, c):
    x, y, z = x - cx, y - cy, z - cz
    k0 = np.sqrt((x / a) ** 2 + (y / b) ** 2 + (z / c) ** 2)
    k1 = np.sqrt((x / a ** 2) ** 2 + (y / b ** 2) ** 2 + (z / c ** 2) ** 2)
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def _rod(x, y, z, a, b, r0, r1):
    a, b = np.array(a, float), np.array(b, float)
    d = b - a
    t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1] + (z - a[2]) * d[2]) / (d @ d), 0, 1)
    return np.sqrt((x - a[0] - d[0] * t) ** 2 + (y - a[1] - d[1] * t) ** 2 + (z - a[2] - d[2] * t) ** 2) - (r0 + (r1 - r0) * t)


def _melt(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def _lion(x, y, z):
    s = np.abs(x)                                                    # both sides are the same
    d = _melt(_ball(x, y, z, 0, 1.4, 2.7, 1.9, 5.0, 2.0), _ball(x, y, z, 0, -2.4, 3.7, 1.95, 2.3, 2.9), .9)
    d = _melt(d, _ball(s, y, z, 1.5, 4.3, 2.35, 1.2, 2.3, 2.25), .5)
    d = _melt(d, _rod(s, y, z, (1.95, 4.6, .8), (2.0, .7, .55), .85, .52), .35)
    d = _melt(d, _ball(s, y, z, 1.35, -2.7, 2.7, .95, 1.35, 2.2), .5)
    d = _melt(d, _rod(s, y, z, (1.35, -2.6, .95), (1.3, -7.2, .62), .92, .60), .4)
    d = _melt(d, _ball(s, y, z, 1.3, -7.7, .55, .85, 1.0, .62), .25)
    for k in (-.42, 0, .42):                                         # toes
        d = np.maximum(d, -_rod(s, y, z, (1.3 + k * 1.1, -9.2, .1), (1.3 + k * .8, -8.0, 1.25), .10, .07)) if k else d
    # the mane: thick locks that fall from the brow to the chest
    a = np.arctan2(z - 6.3, x)
    q = _melt(_ball(x, y, z, 0, -3.5, 6.5, 2.55, 1.75, 2.55), _ball(x, y, z, 0, -3.6, 4.4, 1.9, 1.7, 2.6), .8)
    lock = np.abs(np.sin(a * 8 + (y + 3.5) * 1.1 + np.sin(z * 1.4) * .7)) * .34 + np.abs(np.sin(a * 13 - y * 1.7 + z * .8)) * .13
    d = _melt(d, q + .30 - lock, .25)
    # the face
    f = _ball(x, y, z, 0, -5.0, 6.9, 1.35, 1.35, 1.55)
    f = _melt(f, _rod(x, y, z, (0, -5.6, 6.55), (0, -6.75, 6.35), .86, .66), .35)
    f = _melt(f, _ball(s, y, z, .42, -6.95, 6.12, .5, .42, .42), .15)
    f = _melt(f, _ball(x, y, z, 0, -6.4, 5.55, .52, .62, .34), .15)
    f = _melt(f, _rod(x, y, z, (0, -6.0, 7.75), (0, -7.05, 6.95), .42, .34), .25)
    f = _melt(f, _rod(s, y, z, (.32, -6.25, 7.55), (1.0, -5.75, 7.75), .26, .2), .15)
    f = np.maximum(f, -_ball(s, y, z, .62, -6.38, 7.15, .26, .3, .19))
    f = np.maximum(f, -_ball(x, y, z, 0, -7.1, 5.82, .62, .7, .07))
    d = _melt(d, f, .22)
    d = _melt(d, np.maximum(_ball(s, y, z, 1.35, -4.5, 8.35, .5, .34, .55), -_ball(s, y, z, 1.4, -4.85, 8.35, .3, .25, .34)), .12)
    # the tail lies around the flank
    p = [(0, 6.4, 1.6), (1.6, 7.2, .7), (3.0, 6.4, .45), (3.35, 4.4, .42), (3.1, 2.9, .45)]
    for u, w in zip(p, p[1:]):
        d = _melt(d, _rod(x, y, z, u, w, .3, .28), .12)
    return np.maximum(_melt(d, _ball(x, y, z, 3.05, 2.3, .55, .5, .85, .5), .2), -z)


def lion(m, x=0.0, y=0.0, z=0.0, s=1.0, turn=0.0, tris=3000):
    """A lion of white stone that lies with its head up, 16 m long and 9 m high without its plinth."""
    with m.at(x, y, z, turn, s):
        sculpt(m, "lion", _lion, (-3.9, -9.4, -.4), (3.9, 8.2, 9.8), .16, tris)


def stone_lion(m):
    """The lion on its plinth, as it lies at gates and stairs."""
    m.prism(rect(7.4, 18), 0, 1, "ashlar", cap="marble", bevel=.15)
    m.prism(rect(6.8, 17), 1, 4.4, "ashlar", cap="marble", bevel=.2)
    with m.on(own=1):
        m.box(6.6, 17.2, .7, 0, 0, 3.3, "paint")
    lion(m, 0, .6, 4.4)


def star(r, n, k, turn=0.0, x=0, y=0):
    """An outline with n points, drawn in between them to the share k."""
    return [(x + r * (1 if i % 2 == 0 else k) * math.cos(turn + i * math.pi / n), y + r * (1 if i % 2 == 0 else k) * math.sin(turn + i * math.pi / n)) for i in range(n * 2)]


def white_spire(m, r, h, x=0, y=0, z=0, n=4, turn=0.0, k=.74, lace=2, steps=9):
    """A blade of white marble that narrows to a point, laced with thin red lines that glow by night."""
    steps = max(4, steps // 2) if m.far else steps
    f = lambda t: r * (.10 + .90 * (1 - t) ** 1.35) * (1 + .16 * math.exp(-t * 26)) * (1 if t < 1 else 0)
    ts = [i / steps for i in range(steps + 1)]
    for a, b in zip(ts, ts[1:]):
        lo, hi = star(max(.02, f(a)), n, k, turn, x, y), star(max(.02, f(b) if b < 1 else 0), n, k, turn, x, y)
        m.ring([(*p, z + a * h) for p in lo], [(*p, z + b * h) for p in hi], "palace" if (a < .3 or .42 < a < .56) and f(a) > 7 else "marble", True)
    wide = max(.35, r * .045)
    for i in range(n):                                               # red lines in the grooves
        a = turn + (i * 2 + 1) * math.pi / n
        c, s = math.cos(a), math.sin(a)
        for t, u in zip(ts, ts[1:]):
            p, q = f(t) * k + wide * .9, f(min(u, .995)) * k + wide * .5
            w, v = wide * (1 - t * .7), wide * (1 - u * .7)
            m.quad((x + p * c + w * s, y + p * s - w * c, z + t * h), (x + p * c - w * s, y + p * s + w * c, z + t * h), (x + q * c - v * s, y + q * s + v * c, z + u * h), (x + q * c + v * s, y + q * s - v * c, z + u * h), None, "lampred")
    if not m.far:                                                    # and two that wind around it
        for e in range(lace):
            way = 1 if e % 2 else -1
            path = []
            for i in range(steps * 3 + 1):
                t = .02 + .9 * i / (steps * 3)
                a = turn + e * 2.2 + way * t * 7.5
                q = (a - turn) / (math.pi / n) % 2
                g = f(t) * (1 - (1 - k) * (1 - abs(q - 1) if q > 0 else 0)) * 1.03 + .2
                path.append((x + g * math.cos(a), y + g * math.sin(a), z + t * h))
            m.tube(path, wide * .33, 4, "lampred", wide * .16)
    if r > 9:
        for t in (.2, .42, .62) if not m.far else (.42,):
            o = star(f(t) * 1.05, n, k * 1.03, turn, x, y)
            m.ledge(o, z + t * h, r * .05, r * .10, "marble")
            m.prism(grow(o, r * .03), z + t * h, z + t * h + r * .07, "gold", cap="marble")
    m.lights([(x, y, z + h)], max(.5, r * .035), "lampred")


@far
def agea_spire_a(m):
    m.prism(ngon(25, 16), 0, 7, "ashlar", cap="paving", bevel=.4)
    m.ledge(ngon(25, 16), 6, .8, 1.2)
    white_spire(m, 21, 330, z=7)
    m.spill(ngon(25, 16), 9, .12, .8)


@far
def agea_spire_b(m):
    """Two spires of different height that grow from one hall."""
    m.prism(cut(58, 36, 8), 0, 24, "palace", True, "marble")
    m.ledge(cut(58, 36, 8), 22, 1.4, 1.8)
    white_spire(m, 16, 250, -13, 0, 24, 4, .3)
    white_spire(m, 12, 170, 14, 2, 24, 4, .8)
    m.beam((-8, 0, 118), (12, 2, 118), 3.4, "marble", 2.2)
    m.spill(cut(58, 36, 8), 9, .12, .8)


@far
def agea_spire_c(m):
    """A slim one with a round hall of glass at its foot."""
    m.prism(ngon(24, 20), 0, 5, "ashlar", cap="paving")
    m.lathe([(20, 5), (20, 16), (21.4, 17), (21.4, 19)], 24, "palace")
    m.glass_dome(20, 11, 19, 24, 6, frame="gold", ribs=12, hoops=2)
    white_spire(m, 11, 225, z=5, n=3)
    m.spill(ngon(24, 20), 8, .12, .8)


@far
def agea_citadel(m):
    """The seat of the ArchGovernor: a net of white spires laced with red on a terrace, a giant white staircase, and lions beside it. 340 m wide, 800 m high."""
    a, b = ngon(170, 20, math.pi / 20), ngon(150, 20, math.pi / 20)
    m.prism(a, 0, 11, "ashlar", cap="paving", bevel=.6)              # the wall of ten meters, more for beauty than for war
    m.ledge(a, 9.4, 1.6, 1.8, "marble")
    m.parapet(a, 11, 1.6, .8, "marble")
    m.prism(b, 11, 26, "palace", True, "paving")
    m.ledge(b, 24, 1.8, 2.2, "marble")
    m.parapet(b, 26, 1.6, .8, "marble")
    m.stairs(76, 26, 64, 44, 0, -200, 0, "marble")
    m.box(76, 60, 26, 0, -112, 0, "marble", "paving")
    for e in (-1, 1):
        m.box(13, 70, 8, e * 45, -168, 0, "ashlar", "marble", bevel=.5)
        lion(m, e * 45, -186, 8, 1.65)
        m.box(9, 60, 27, e * 43, -118, 0, "marble", bevel=.5)
        m.loft([(rect(5, 5, e * 43, -146), 27), (rect(3.6, 3.6, e * 43, -146), 58), (rect(.3, .3, e * 43, -146), 64)], "marble", cap="gold")
    # the hall of the throne, with a roof all of glass
    m.box(64, 84, 46, 0, -62, 26, "palace", "marble", fit=True)
    m.ledge(rect(64, 84, 0, -62), 70, 2, 2.6)
    for i in range(8 if not m.far else 4):
        x = -26 + i * (52 / (7 if not m.far else 3))
        m.column(40, 2.5, x, -108.5, 26, 12)
    m.box(66, 9, 5, 0, -108, 66, "marble", bevel=.4)
    m.gable(66, 10, 12, 0, -108, 71, "marble", "marble", .4)
    with m.on(mat="glass", layer="steel"):
        m.loft([(rect(56, 74, 0, -60), 72), (rect(34, 66, 0, -60), 84), (rect(4, 58, 0, -60), 91)], "steel")
    for i in range(9 if not m.far else 3):
        y = -96 + i * (72 / (8 if not m.far else 2))
        for e in (-1, 1):
            m.beam((e * 28, y, 72), (e * 17, y, 84.2), .8, "gold")
            m.beam((e * 17, y, 84.2), (0, y, 91.4), .8, "gold")
    for e in (-1, 1):
        m.flag(8, 26, e * 38, -104.4, 62)
    # the spires
    white_spire(m, 38, 780, 0, 22, 26, 4, math.pi / 4, .72, 3, 14)
    ring = [(-84, 8, 22, 500, .2), (84, 8, 22, 540, .5), (-52, 88, 18, 430, .7), (52, 88, 18, 400, .1), (-112, -58, 14, 300, .4), (112, -58, 14, 320, .9), (0, 122, 15, 350, 0), (-124, 48, 11, 230, .3), (124, 48, 11, 215, .6)]
    for x, y, r, h, t in ring:
        m.prism(ngon(r * 1.45, 12, x=x, y=y), 26, 44, "palace", True, "marble")
        m.ledge(ngon(r * 1.45, 12, x=x, y=y), 42.4, 1, 1.5)
        white_spire(m, r, h, x, y, 44, 4 if r > 12 else 3, t)
    for (x0, y0, r0, _, _), (x1, y1, r1, _, _), z in ((ring[0], ring[2], 128), (ring[1], ring[3], 140), (ring[0], ring[4], 96), (ring[1], ring[5], 96), (ring[2], ring[6], 110), (ring[3], ring[6], 110)):   # bridges from tower to tower
        n = 10 if not m.far else 3
        p = [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n, z + 9 * math.sin(math.pi * i / n)) for i in range(n + 1)]
        for q, w in zip(p, p[1:]):
            m.beam(q, w, 4.6, "marble", 2)
    for x, y, z in ((-84, 8, 150), (84, 8, 164)):
        n = 12 if not m.far else 4
        p = [(x * (1 - i / n) * .96, y + 14 * i / n, z + 16 * math.sin(math.pi * i / n)) for i in range(n + 1)]
        for q, w in zip(p, p[1:]):
            m.beam(q, w, 6, "marble", 2.6)
    if not m.far:                                                    # rose gardens on the terrace
        for i in range(20):
            t = math.radians(i * 18 + 9)
            if abs(math.cos(t)) > .32 or math.sin(t) > 0:
                with m.at(160 * math.cos(t), 160 * math.sin(t), 0, math.degrees(t) + 90):
                    m.green(26, 7, 0, 0, 11, 7, "marble")
    m.spill(a, 26, .15, 1.2)
    m.spill(b, 9, 11.2, 1)


@far
def kilotower_a(m):
    """Two blades of dark glass that lean on each other, a kilometer high."""
    m.prism(cut(96, 78, 14), 0, 22, "palace", True, "paving")
    m.ledge(cut(96, 78, 14), 20, 1.6, 2)
    n = 12 if not m.far else 5
    for e, top, layer in ((-1, 940, "curtain"), (1, 800, "strip")):
        sec = []
        for i in range(n + 1):
            t = i / n
            w, d = 36 * (1 - .72 * t ** 1.5), 58 * (1 - .60 * t ** 1.7)
            sec.append((cut(w, d, w * .24, e * (19 * (1 - t * .55)), e * 3 * t), 22 + t * (top - 22)))
        m.loft(sec, layer, True, "gold")
        for t in (.25, .5, .75) if not m.far else (.5,):
            w, d = 36 * (1 - .72 * t ** 1.5), 58 * (1 - .60 * t ** 1.7)
            m.prism(grow(cut(w, d, w * .24, e * (19 * (1 - t * .55)), e * 3 * t), 1), 22 + t * (top - 22), 22 + t * (top - 22) + 5, "marble", cap="leaf")
        m.beam((e * 8.5, 0, top - 4), (e * 8.5, 0, top + 46), 2, "steel")
        m.lights([(e * 8.5, 0, top + 47)], 2, "lampred")
    m.loft([(cut(9, 34, 2), 22), (cut(6, 20, 2), 780)], "marble", cap="marble")
    with m.on(glow=.7):
        for e in (-1, 1):
            m.loft([(rect(1.2, .6, 0, e * 17.4), 22), (rect(1, .6, 0, e * 10.4), 780)], "lamp")
    m.spill(cut(96, 78, 14), 16, .12, 1)


@far
def kilotower_b(m):
    """Three round towers with gardens hung between them."""
    m.prism(ngon(46, 12), 0, 18, "palace", True, "paving")
    m.ledge(ngon(46, 12), 16, 1.4, 2)
    for k, (h, layer) in enumerate(((860, "panel"), (700, "curtain"), (560, "strip"))):
        a = math.radians(90 + k * 120)
        x, y = 20 * math.cos(a), 20 * math.sin(a)
        r, z = 19, 18
        n = 10
        for i in range(4):
            q = 18 + (h - 18) * (.42, .72, .9, 1)[i]
            m.loft([(ngon(r, n, x=x, y=y), z), (ngon(r * .95, n, x=x, y=y), q)], layer, True, "marble")
            m.ledge(ngon(r * .95, n, x=x, y=y), q - 3, 1.4, 3, "gold" if i == 3 else "marble")
            r, z = r * .84, q
        m.dome(r, r * 1.4, z, 14, 5, "gold", x, y)
        m.beam((x, y, z + r), (x, y, z + r + 38), 1.1, "steel")
        m.lights([(x, y, z + r + 39)], 1.8, "lampred")
    for z in (150, 290, 430) if not m.far else (290,):               # sky gardens
        o = ngon(34, 12)
        m.prism(o, z, z + 4, "marble", cap="leaf", base=True)
        m.parapet(o, z + 4, 1.4, .5, "marble")
        with m.on(glow=.6):
            m.prism(grow(o, .3), z + 1, z + 2, "lamp")
    m.spill(ngon(46, 12), 16, .12, 1)


@far
def kilotower_c(m):
    """An obelisk of pale stone and glass, open at the top around a ring of light."""
    m.prism(rect(76, 76), 0, 26, "palace", True, "paving")
    m.ledge(rect(76, 76), 24, 1.6, 2.2)
    z, w = 26, 52
    for i, h in enumerate((250, 210, 170, 130)):
        o = cut(w, w, w * .16)
        m.loft([(o, z), (cut(w * .9, w * .9, w * .145), z + h)], "grid" if i % 2 else "curtain", True, "marble")
        for e in range(4):
            with m.at(0, 0, 0, e * 90):
                m.loft([(rect(w * .11, 1.6, 0, -w / 2 - .5), z), (rect(w * .1, 1.6, 0, -w * .45 - .5), z + h + 7)], "marble", cap="gold")
        m.ledge(cut(w * .9, w * .9, w * .145), z + h - 3, 1.5, 3, "gold")
        z, w = z + h, w * .8
    for e in range(4):
        with m.at(0, 0, 0, e * 90 + 45):
            m.tube([(w * .5, 0, z), (w * .72, 0, z + 34), (w * .42, 0, z + 78), (0, 0, z + 104)], 1.6, 6, "marble", .5)
    with m.on(glow=1):
        m.lathe([(w * .55, z + 44), (w * .62, z + 47), (w * .55, z + 50), (w * .48, z + 47), (w * .55, z + 44)], 24, "lamp")
    m.lights([(0, 0, z + 105)], 2, "lampred")
    m.spill(rect(76, 76), 16, .12, 1)


@far
def obelisk(m):
    """A marble obelisk with the names of the fallen."""
    for i in range(3):
        m.box(9 - i * 1.6, 9 - i * 1.6, .7, 0, 0, i * .7, "ashlar", "marble")
    m.box(5, 5, 4, 0, 0, 2.1, "marble", bevel=.2)
    m.loft([(rect(3.6, 3.6), 6.1), (rect(2.4, 2.4), 33), (rect(.1, .1), 37)], "marble", cap="gold")
    with m.on(own=1):
        m.box(5.1, 5.1, .6, 0, 0, 3.6, "paint")
    m.pool(7, 0, 0)


@far
def steel_wall(m):
    """The wall of Agea: a curtain of gray steel, 240 m of it, almost 200 m high, with doors for sorties halfway up."""
    w, h = 240, 190
    m.loft([(rect(w, 46), 0), (rect(w, 38), 40), (rect(w, 30), h)], "steel", cap="armor")
    for i in range(9 if not m.far else 3):
        x = -w / 2 + (i + .5) * w / (9 if not m.far else 3)
        m.loft([(rect(5, 6, x, -23), 0), (rect(5, 6, x, -19), 40), (rect(4, 6, x, -15), h + 5)], "steel", cap="steel")
        if not m.far:
            m.loft([(rect(5, 6, x, 23), 0), (rect(5, 6, x, 19), 40), (rect(4, 6, x, 15), h + 5)], "steel", cap="steel")
    for z in (52, 124):
        m.box(w, 3, 3.4, 0, -19.6 if z < 100 else -17.6, z, "steel", base=True)
        with m.on(glow=.9):
            m.box(w, .4, .9, 0, -21.3 if z < 100 else -19.3, z + 1.2, "lampcool", base=True)
    for x in (-80, 0, 80):                                           # doors for sorties
        m.box(26, 5, 20, x, -17.6, 92, "armor", "steel", base=True)
        m.box(20, .5, 14, x, -20.3, 95, "vent", base=True)
        with m.on(glow=.4):
            m.box(24, .6, .9, x, -20.6, 110, "lamp", base=True)
        m.box(28, 12, 2, x, -20, 90, "steel", base=True)
        if not m.far:
            for k in range(5):
                m.box(.7, .8, 14, x - 8 + k * 4, -20.7, 95, "steel")
    m.box(w, 3, 6, 0, -14, h, "armor", "steel")
    m.box(w, 3, 6, 0, 14, h, "armor", "steel")
    for x in (-60, 60):                                              # turrets
        m.lathe([(13, h), (13, h + 10), (10, h + 15), (0, h + 17)], 12, "armor", x, 0, smooth=False)
        for e in (-1, 1):
            m.beam((x + e * 3, -8, h + 10), (x + e * 3, -36, h + 15), 2, "steel")
        m.lights([(x, 0, h + 18)], 1.4, "lampred")
    with m.on(own=1):
        m.box(w, .5, 8, 0, -16.5, h - 26, "paint", base=True)


@far
def steel_gate(m):
    """One of the twelve gates in the wall, with the banners of the House above the road."""
    h = 190
    for e in (-1, 1):
        m.loft([(rect(86, 60, e * 77, 0), 0), (rect(86, 48, e * 77, 0), h + 22)], "armor", cap="steel")
        for x in (40, 114):
            m.loft([(rect(8, 9, e * x, -31), 0), (rect(6, 9, e * x, -25), h + 30)], "steel", cap="steel")
        m.flag(30, 92, e * 77, -33, 160)
        m.lathe([(16, h + 22), (16, h + 34), (12, h + 40), (0, h + 42)], 12, "armor", e * 77, 0, smooth=False)
        m.lights([(e * 77, 0, h + 43)], 2, "lampred")
    m.box(68, 44, h - 74, 0, 0, 84, "armor", "steel", base=True)
    m.box(68, 6, 9, 0, -24, 80, "steel", base=True)
    for e in (-1, 1):                                                # the leaves of the gate stand open
        with m.at(e * 34, -22, 0, e * 62):
            m.box(3, 33, 80, 0, -16, 0, "armor", "steel")
            for k in range(4) if not m.far else ():
                m.box(4.4, 30, 3, 0, -16, 10 + k * 19, "steel", base=True)
    with m.on(glow=.7):
        m.box(60, 36, .5, 0, 0, 83, "lamp", base=True)
    with m.on(own=1):
        m.box(68.5, .6, 14, 0, -22.4, 150, "paint", base=True)
    m.pool(60, 0, -40)


def hollow(m, w, h, deep, x, z, layer="steel"):
    """The inside of a hall cut into rock, seen from its mouth at y 0."""
    a, b = x - w / 2, x + w / 2
    m.quad((a, 0, z), (b, 0, z), (b, deep, z), (a, deep, z), None, "steel")
    with m.on(glow=.16):
        m.quad((a, deep - .5, z), (b, deep - .5, z), (b, deep - .5, z + h), (a, deep - .5, z + h), None, "concrete")
    m.quad((a, deep, z + h), (b, deep, z + h), (b, 0, z + h), (a, 0, z + h), None, "rust")
    m.quad((a, 0, z), (a, deep, z), (a, deep, z + h), (a, 0, z + h), None, layer)
    m.quad((b, deep, z), (b, 0, z), (b, 0, z + h), (b, deep, z + h), None, layer)
    m.quad((a, deep, z), (b, deep, z), (b, deep, z + h), (a, deep, z + h), None, layer)


def rock_face(m, w, h, holes, ragged=5.0):
    """A dressed face of rock with openings (x, z, width, height), like a wall with doors."""
    xs = sorted({-w / 2, w / 2, *(x - a / 2 for x, z, a, b in holes), *(x + a / 2 for x, z, a, b in holes)})
    zs = sorted({-20.0, float(h), *(z for x, z, a, b in holes), *(z + b for x, z, a, b in holes)})
    for x0, x1 in zip(xs, xs[1:]):
        for z0, z1 in zip(zs, zs[1:]):
            cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
            if not any(abs(cx - x) < a / 2 and z < cz < z + b for x, z, a, b in holes):
                m.quad((x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1), None, "rock")


@far
def rock_dock(m):
    """A dock for warships cut into the wall of the canyon: two great mouths full of light, with aprons that stand out over the valley. 220 m wide."""
    holes = [(-52, 18, 92, 52), (52, 18, 92, 52), (0, 92, 150, 26)]
    rock_face(m, 220, 140, holes)
    for x, z, w, h in holes:
        hollow(m, w, h, 78, x, z)
        with m.on(glow=.8):
            for k in range(4 if not m.far else 2):
                m.box(w * .8, 1.6, .8, x, 8 + k * 18, z + h - 1.4, "lampcool", base=True)
        for e in (-1, 1):                                            # the frame
            m.box(4, 7, h + 8, x + e * (w / 2 + 2), -1, z - 4, "armor", "steel", base=True)
        m.box(w + 12, 8, 6, x, -1.5, z + h, "armor", "steel", base=True)
        m.box(w + 6, 46 if z < 50 else 20, 5, x, -20 if z < 50 else -8, z - 5, "armor", "steel", base=True)
        for e in (-1, 1) if z < 50 else ():                          # braces below the apron
            m.beam((x + e * w * .36, -38, z - 5), (x + e * w * .36, 1, z - 34), 4, "steel")
        m.lights([(x + (i / 5 - .5) * w, -42 if z < 50 else -17, z + .8) for i in range(6)], .9, "lampred")
        with m.on(own=1):
            m.box(w, .8, 2.6, x, -5.6, z + h + 1.6, "paint", base=True)
    for i in range(6 if not m.far else 2):                           # what waits inside
        m.box(10, 14, 7, -88 + i * 33, 40 + i % 2 * 14, 18, "corrugated", "roof")
    m.beam((-98, 30, 62), (98, 30, 62), 3, "rust")
    for e in (-1, 1):
        m.flag(12, 40, e * 101, -3, 88)


@far
def rock_barracks(m):
    """Barracks cut into the wall of the canyon: six floors of lit galleries over a gate. 160 m wide."""
    rows = [(0, 40 + i * 15, 132, 9.5) for i in range(5)]
    rock_face(m, 160, 124, rows + [(0, 0, 44, 30)])
    for x, z, w, h in rows:
        m.quad((-w / 2, 7, z), (w / 2, 7, z), (w / 2, 7, z + h), (-w / 2, 7, z + h), [(0, 0), (3, 0), (3, .5), (0, .5)], "strip")
        m.quad((-w / 2, 0, z), (w / 2, 0, z), (w / 2, 7, z), (-w / 2, 7, z), None, "concrete")
        m.quad((-w / 2, 7, z + h), (w / 2, 7, z + h), (w / 2, 0, z + h), (-w / 2, 0, z + h), None, "concrete")
        m.box(w + 2, 1.2, 1.4, 0, -.4, z - .4, "steel", base=True)
        for i in range(12 if not m.far else 0):
            m.box(1.6, 1.6, h, -w / 2 + (i + .5) * w / 12, .8, z, "rock")
    hollow(m, 44, 30, 40, 0, 0)
    with m.on(glow=.6):
        m.box(30, 1.2, .8, 0, 14, 29, "lamp", base=True)
        m.box(30, 1.2, .8, 0, 30, 29, "lamp", base=True)
    for e in (-1, 1):
        m.box(5, 8, 36, e * 25, -2, 0, "armor", "steel")
        m.flag(9, 30, e * 38, -1.2, 34)
    m.box(58, 9, 6, 0, -2.5, 30, "armor", "steel", base=True)
    m.pool(30, 0, -16)


# ================================================================ the Citadel of Luna

def _blade(z):
    """Width and depth of the sword at a height: a little narrower toward the point, which is in the ground."""
    t = min(1, max(0, z / 1600))
    return 92 + 50 * t ** .8, 34 + 18 * t ** .8


@far
def sword_tower(m):
    """The tower of the Citadel: two kilometers of stone and glass, like a sword that a giant has left in the garden. The guard carries a landscape, the pommel a landing pad."""
    m.prism(ngon(104, 32), 0, 2.4, "marble", cap="paving", bevel=.4)
    m.prism(ngon(92, 32), 2.4, 5, "marble", cap="mosaic", bevel=.4)
    z0, z1, n = 4, 1604, 12 if not m.far else 5
    zs = [z0 + (z1 - z0) * i / n for i in range(n + 1)]

    def outline(z):
        w, d = _blade(z)
        return [(-w / 2, 0), (-w * .47, -d * .13), (-w * .13, -d / 2), (-w * .085, -d * .36), (w * .085, -d * .36), (w * .13, -d / 2), (w * .47, -d * .13), (w / 2, 0)]
    layers = ["marble", "curtain", "marble", "strip", "marble", "curtain", "marble"]
    for e in (0, 180):
        with m.at(turn=e):
            for a, b in zip(zs, zs[1:]):
                p, q = outline(a), outline(b)
                for i, layer in enumerate(layers):
                    m.ring([(*p[i], a), (*p[i + 1], a)], [(*q[i], b), (*q[i + 1], b)], layer, layer != "marble", open_=True)
            # the groove: plates of marble run up it on rails, six of them, open to the wind
            for x in (-.05, .05):
                m.loft([(rect(1.3, 1.2, _blade(z)[0] * x, -_blade(z)[1] * .36 - .5), z) for z in (z0, z1)], "gold", cap="gold")
            for k, z in enumerate((9, 330, 610, 905, 1180, 1430)):
                w, d = _blade(z)
                m.box(w * .15, 7, 1.1, 0, -d * .36 - 4, z, "marble", bevel=.3)
                m.box(w * .15 + .4, 7.4, .3, 0, -d * .36 - 4, z - .3, "gold")
                m.lights([(0, -d * .36 - 7.4, z - .5)], 1.2)
    for z in (160, 420, 760, 1120, 1420) if not m.far else (760,):   # floors where the state works
        o = outline(z)
        m.prism(grow(o + [(-x, -y) for x, y in o[1:-1]], 1.1), z, z + 7, "palace", cap="marble", base=True)
    # the great doors, front and back
    for e in (0, 180):
        with m.at(turn=e):
            m.box(26, 12, 40, 0, -19, 4, "marble", bevel=.6)
            m.gable(26, 12, 9, 0, -19, 44, "marble", "marble", .8)
            m.box(13, .6, 30, 0, -25.2, 5, "gold", bevel=.3)
            m.stairs(34, 5, 13, 9, 0, -38, 0, "marble")
    # the guard: a bar that opens like a hilt
    sec = [(150, 60, 1596), (176, 74, 1622), (290, 112, 1648), (392, 150, 1666), (408, 158, 1684), (408, 158, 1700)]
    o = [(cut(w, d, d * .30), z) for w, d, z in sec]
    m.loft(o[:3], "marble", base=False)
    m.loft(o[2:4], "palace", True)
    m.loft(o[3:], "marble", cap=None)
    m.ledge(o[4][0], 1684, 1.6, 3, "gold")
    m.parapet(o[5][0], 1700, 2.4, 1.6, "marble")
    for e in (-1, 1):                                                # the ends of the bar, with gold knots
        m.lathe([(0, 1640), (12, 1650), (17, 1668), (12, 1688), (0, 1700)], 12 if not m.far else 6, "gold", e * 196, 0)
    with m.on(glow=.7):
        m.prism(grow(o[3][0], .5), 1667, 1669, "lamp")
    # the grip, wound with gold, and the pommel
    g = [(cut(50 + 8 * math.sin(math.pi * t), 34 + 6 * math.sin(math.pi * t), 9), 1698 + 214 * t) for t in [i / 6 for i in range(7)]]
    for a, b in zip(g, g[1:]):
        m.loft([a, b], "curtain", True)
        m.ledge(b[0], b[1] - 4, 1.4, 4, "gold")
    m.lathe([(26, 1908), (34, 1920), (56, 1934), (66, 1944), (66, 1952), (62, 1953)], 32 if not m.far else 12, "marble")
    m.lathe([(62, 1953), (0, 1953.2)], 32 if not m.far else 12, "paving")
    m.lathe([(67, 1944), (68.4, 1946), (67, 1948)], 32 if not m.far else 12, "gold")
    for i in range(12 if not m.far else 4):
        a = i * TAU / (12 if not m.far else 4)
        m.lights([(64 * math.cos(a), 64 * math.sin(a), 1954)], 1.4)
    for e in (-1, 1):
        m.loft([(rect(5, 5, e * 50, 0), 1953), (rect(.5, .5, e * 50, 0), 2004)], "marble", cap="gold")
    m.lights([(-50, 0, 2005), (50, 0, 2005)], 2, "lampred")
    m.spill(ngon(92, 32), 30, .12, 1)


@far
def sword_vines(m):
    """What has climbed the foot of the sword in seven hundred years. Stands inside sword_tower, in several colors."""
    r = m.rnd

    def on(a, h, out):
        w, d = _blade(h)
        a = max(-w * .47, min(w * .47, a))
        k = abs(a) / w
        return (a, -(d * .36 if k < .085 else d * (.36 + .14 * (k - .085) / .045) if k < .13 else d * (.5 - .37 * (k - .13) / .34)) - out, h)
    for i in range(64 if not m.far else 20):
        x0 = r.uniform(-1, 1) * 43
        top = r.uniform(14, 120) * r.uniform(.5, 1.15) * (1 - .3 * abs(x0) / 43) * (.3 if abs(x0) < 15 else 1)
        wide, steps, bend, turn = r.uniform(2.2, 6.5), (9 if not m.far else 3), r.uniform(2, 9), r.uniform(0, 6)
        p = []
        for k in range(steps + 1):
            t = k / steps
            p.append((x0 + bend * math.sin(t * 3.4 + turn), 4 + t * top, wide * (1 - t ** 2.4) * r.uniform(.5, 1.35) + .3))
        with m.at(turn=r.choice((0, 180))), m.on(layer="leaf", dirt=.1):
            for (x, z, w), (u, v, q) in zip(p, p[1:]):
                o = r.uniform(.8, 1.8)
                m.quad(on(x - w, z, .3), on(x, z, o), on(u, v, o), on(u - q, v, .3))
                m.quad(on(x, z, o), on(x + w, z, .3), on(u + q, v, .3), on(u, v, o))
    if not m.far:
        cards = []
        for i in range(150):
            x, z, e = r.uniform(-44, 44), 4 + 70 * r.random() ** 2.6, r.choice((0, 180))
            c = on(x, z, 1.2)
            k = 1 if e == 0 else -1
            cards.append(((c[0] * k, c[1] * k, z + 1.5), r.uniform(5, 9), r.uniform(4, 8), e + r.uniform(-24, 24), r.uniform(-14, 14), i % 4))
        m.leaves(cards)


@far
def senate(m):
    """The Senate: a funnel of white marble. Ten rings of benches go down to the floor where one person speaks. 220 m wide."""
    k = 48 if not m.far else 20
    m.prism(ngon(116, k), 0, 3, "marble", cap="paving", bevel=.4)
    # outside the funnel opens like a flower, on ribs
    m.lathe([(38, 3), (41, 10), (52, 24), (72, 42), (94, 56), (104, 66), (106, 74), (103, 76), (100, 76)], k, "marble", smooth=True)
    for i in range(24 if not m.far else 12):
        a = i * TAU / (24 if not m.far else 12)
        with m.at(turn=math.degrees(a)):
            p = [(106, 3), (104, 40), (105.5, 66), (108, 78)]
            m.loft([(rect(3.2, 3.6, x, 0), z) for x, z in p], "marble", cap="gold")
            if not m.far:
                m.beam((104, 0, 38), (74, 0, 42), 1.6, "marble")
                m.beam((104, 0, 20), (50, 0, 21), 1.3, "marble")
    m.lathe([(107, 70), (109, 72), (107, 74)], k, "gold", smooth=False)
    # inside: rings of benches
    z, r = 4.0, 15.0
    m.lathe([(0, z), (r, z)][::-1], k, "mosaic", smooth=False)
    prof = []
    for i in range(10):
        a, b = r + i * 8.4, z + i * 6.6
        prof += [(a, b), (a, b + 6.6)]
    prof.append((100, z + 66 + 2))
    prof.append((100, 76))
    with m.on(glow=.07):                                             # lamps under every rail light the marble by night
        for (a, b), (c, d) in zip(prof, prof[1:]):
            m.lathe([(c, d), (a, b)], k, "marble", smooth=False)
    for i in range(10):
        a, b = r + i * 8.4, z + (i + 1) * 6.6
        m.lathe([(a + 4.6, b), (a + 4.6, b + .9), (a + 2.6, b + .9), (a + 2.6, b)][::-1], k, "cloth", smooth=False)
        if not m.far:
            m.lathe([(a + 5.1, b), (a + 5.1, b + 1.9), (a + 4.6, b + 1.9), (a + 4.6, b)][::-1], k, "marble", smooth=False)
            m.lathe([(a + .7, b), (a + .7, b + 1.0), (a + .3, b + 1.0), (a + .3, b)][::-1], k, "gold", smooth=False)
        with m.on(glow=1):
            m.lathe([(a - .12, b - .35), (a - .12, b - .75)], k, "lamp", smooth=False)
    for i in range(8 if not m.far else 4):                           # stairs between the benches
        with m.at(turn=i * 360 / (8 if not m.far else 4) + 22.5), m.on(glow=.07):
            for j in range(10):
                a, b = r + j * 8.4, z + j * 6.6
                m.loft([([(a - 6.0 if j else a - 7, -2.4), (a + 5.6, -2.4), (a + 5.6, 2.4), (a - 6.0 if j else a - 7, 2.4)], b), ([(a - .4, -2.4), (a + 5.6, -2.4), (a + 5.6, 2.4), (a - .4, 2.4)], b + 6.7)], "ashlar", cap="marble")
    m.lathe([(5, z), (5, z + 1.2), (0, z + 1.2)], 20, "marble", smooth=False)
    m.box(2.6, .8, 1.3, 0, -2.6, z + 1.2, "gold", bevel=.15)
    # the doors of ivory
    m.box(44, 26, 46, 0, -106, 3, "marble", bevel=.8)
    m.gable(46, 28, 13, 0, -106, 49, "marble", "marble", 1)
    for x in (-17, -11.5, 11.5, 17):
        m.column(41, 1.9, x, -122, 3, 12)
    m.box(17, .8, 34, 0, -119.4, 3, "gold")
    for e in (-1, 1):
        m.box(7.6, .9, 32, e * 4.0, -119.9, 3, "ashlar", bevel=.3)
    m.box(46, 8, 4, 0, -121, 45, "marble", bevel=.4)
    m.stairs(60, 3, 9, 6, 0, -133, 0, "marble")
    with m.at(0, -134.2 + 13, 66):                                   # the crescent over the door
        n = 14 if not m.far else 6
        a = [(6 * math.cos(math.radians(-140 + 280 * i / n) + math.pi / 2 + math.pi), 0, 6 * math.sin(math.radians(-140 + 280 * i / n) + math.pi / 2 + math.pi)) for i in range(n + 1)]
        m.tube(a, .9, 6, "gold", .3)
    m.spill(ngon(116, k), 12, .12, .9)


@far
def black_hall(m):
    """A department of the state: a hall of black marble with golden giants along its front. 150 by 66 m. Give it a tint that is nearly black."""
    m.prism(rect(158, 74), 0, 4.5, "marble", cap="marble", bevel=.5)
    m.stairs(110, 4.5, 14, 9, 0, -51, 0, "marble")
    m.box(136, 48, 36, 0, 5, 4.5, "palace", "marble", fit=True)
    n = 14 if not m.far else 8
    for e in (-1, 1):
        for i in range(n):
            m.column(36, 2.3, -68 + i * 136 / (n - 1), e * 31 + 0, 4.5, 12)
    m.box(146, 72, 7, 0, 0, 40.5, "marble", bevel=.5)
    m.ledge(rect(146, 72), 44, 1.4, 1.2, "gold")
    m.box(112, 44, 9, 0, 0, 47.5, "marble", bevel=.5)
    m.ledge(rect(112, 44), 54, 1, 1, "gold")
    with m.on(glow=.6):
        m.box(100, 30, 5, 0, 0, 56.5, "strip", "marble", fit=True)
    m.box(12, .8, 24, 0, -20, 4.5, "gold", bevel=.3)
    for i in range(4):                                               # giants with a spear, a pair of scales, a torch
        x = (-57, -26, 26, 57)[i]
        with m.at(x, -44, 0):
            m.box(9, 9, 7, 0, 0, 0, "marble", bevel=.4)
            giant(m, 7, 26, i)
    m.spill(rect(158, 74), 10, .12, .8)


def _giant(k):
    def f(x, y, z):
        d = _rod(x, y, z, (-.09, 0, .02), (-.075, 0, .50), .055, .085)
        d = np.minimum(d, _rod(x, y, z, (.10, -.02, .02), (.075, 0, .50), .055, .085))
        d = _melt(d, _rod(x, y, z, (0, 0, .50), (0, 0, .76), .115, .15), .05)
        d = _melt(d, _rod(x, y, z, (-.13, 0, .80), (.13, 0, .80), .07, .07), .04)
        d = _melt(d, _rod(x, y, z, (0, 0, .82), (0, -.005, .88), .05, .045), .03)
        d = np.minimum(d, _ball(x, y, z, 0, -.01, .935, .055, .062, .072))
        d = _melt(d, _rod(x, y, z, (0, .07, .80), (0, .10, .08), .10, .17), .05)         # the cloak
        up = (.27, -.05, 1.02) if k % 2 else (.25, -.14, .62)
        d = np.minimum(d, _rod(x, y, z, (.18, 0, .80), (.25, -.02, .66 if k % 2 == 0 else .88), .055, .042))
        d = np.minimum(d, _rod(x, y, z, (.25, -.02, .66 if k % 2 == 0 else .88), up, .042, .036))
        d = np.minimum(d, _rod(x, y, z, (-.18, 0, .80), (-.24, -.02, .62), .055, .044))
        d = np.minimum(d, _rod(x, y, z, (-.24, -.02, .62), (-.20, -.13, .50), .042, .036))
        return d
    return f


def giant(m, z, h, kind):
    """A statue of gold, h meters high."""
    with m.at(0, 0, z, s=h):
        sculpt(m, f"giant{kind % 2}", _giant(kind), (-.36, -.26, 0), (.36, .30, 1.08), .022, 1500 if not m.far else 260, "gold")
        if kind % 2 == 0:
            m.beam((.25, -.16, 0), (.25, -.16, 1.16), .02, "gold")
        else:
            m.lathe([(0, 1.0), (.045, 1.06), (.03, 1.12), (0, 1.2)], 8, "lamp", .27, -.05)


@far
def moon_spire(m):
    """A slim spire of dark glass with thorns, from the western side of the Citadel. 380 m high."""
    m.prism(ngon(24, 8), 0, 12, "palace", True, "marble")
    m.ledge(ngon(24, 8), 10, 1, 1.4)
    n = 9 if not m.far else 4
    f = lambda t: 15 * (1 - t) ** 1.2 + .3
    for i in range(n):
        a, b = i / n, (i + 1) / n
        o = lambda t: star(f(t), 4, .72, t * 1.2)
        m.ring([(*p, 12 + a * 368) for p in o(a)], [(*p, 12 + b * 368) for p in o(b)], "curtain" if i < n * .6 else "steel", i < n * .6)
    for t in (.16, .30, .44, .57) if not m.far else (.30, .57):
        r, z = f(t), 12 + t * 368
        m.ledge(star(r * 1.02, 4, .74, t * 1.2), z, 1, 2, "gold")
        for i in range(4):
            a = t * 1.2 + i * math.pi / 2
            c, s = math.cos(a), math.sin(a)
            m.beam((r * .9 * c, r * .9 * s, z), ((r + 11) * c, (r + 11) * s, z + 34), r * .22, "marble", .15)
    m.lights([(0, 0, 381)], 1, "lampcool")
    m.spill(ngon(24, 8), 9, .12, .7)


def villa_wall(m, w, d, front=18):
    """The high wall around a villa, with towers at its corners and a gate."""
    for x, y, a, b in ((0, d / 2, w, 1.6), (-w / 2, 0, 1.6, d), (w / 2, 0, 1.6, d), (-w / 4 - front / 4, -d / 2, w / 2 - front / 2, 1.6), (w / 4 + front / 4, -d / 2, w / 2 - front / 2, 1.6)):
        m.box(a, b, 7, x, y, -1, "ashlar", "marble", base=True)
        m.box(a + .8 if a > b else b + .6, b + .6 if a > b else b + .6, .7, x, y, 6, "tiles") if a > b else m.box(a + .6, b + .8, .7, x, y, 6, "tiles")
    for x, y in ((-w / 2, -d / 2), (w / 2, -d / 2), (-w / 2, d / 2), (w / 2, d / 2), (-front / 2, -d / 2), (front / 2, -d / 2)):
        m.box(4.6, 4.6, 10, x, y, -1, "ashlar", bevel=.2)
        m.hip(4.6, 4.6, 2.2, x, y, 9)
    m.box(front, 1.2, 1.4, 0, -d / 2, 7.4, "marble")


def bath(m, w, d, x, y, z):
    """A pool with a rim of marble."""
    m.box(w + 2.4, d + 2.4, .6, x, y, z - .1, "marble", bevel=.15)
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(x - w / 2, y - d / 2, z + .56), (x + w / 2, y - d / 2, z + .56), (x + w / 2, y + d / 2, z + .56), (x - w / 2, y + d / 2, z + .56)])


@far
def estate_a(m):
    """A villa on seven levels: terraces of white stone under roofs of clay, one behind the other."""
    villa_wall(m, 112, 96)
    for i, (w, d, y, h) in enumerate(((84, 26, -16, 7), (74, 24, -3, 13), (62, 22, 8, 19), (48, 20, 17, 25))):
        m.box(w, d, h, 0, y, 0, "palace", "paving", fit=True)
        m.ledge(rect(w, d, 0, y), h - .8, .8, 1)
        m.parapet(rect(w, d, 0, y), h, 1, .35, "marble")
        for e in (-1, 1):
            a = w * .23
            m.box(a, d * .72, 5.4, e * (w / 2 - a / 2 - 1.2), y, h, "palace", fit=True)
            m.hip(a, d * .72, 3.6, e * (w / 2 - a / 2 - 1.2), y, h + 5.4, "tiles", 1)
    m.box(26, 16, 9, 0, 18, 25, "palace", fit=True)
    m.hip(26, 16, 5.4, 0, 18, 34, "tiles", 1.4)
    m.box(8, 8, 46, 17, 24, 0, "palace", fit=True)
    m.hip(8, 8, 5, 17, 24, 46, "tiles", 1)
    m.arcade(40, 6.4, 9, 2.2, x=0, y=-31, z=0, back="palace")
    m.stairs(12, 7, 9, 12, 0, -38, 0, "marble") if not m.far else None
    bath(m, 30, 7, 0, -20, 7)
    bath(m, 16, 12, -34, -36, .1)
    m.pool(9, 0, -46, .12, .7)


@far
def estate_b(m):
    """A villa around a court with a hot spring, and one tower to watch the lake from."""
    villa_wall(m, 104, 96)
    for x, y, w, d, h in ((0, 28, 74, 15, 15), (-30, 4, 14, 40, 11), (30, 4, 14, 40, 11), (-22, -20, 24, 11, 8), (22, -20, 24, 11, 8)):
        m.box(w, d, h, x, y, 0, "palace", fit=True)
        m.ledge(rect(w, d, x, y), h - .7, .9, .9)
        m.hip(w, d, 4.4, x, y, h, "tiles", 1.5)
    m.box(28, 18, 25, 0, 28, 0, "palace", fit=True)
    m.hip(28, 18, 6, 0, 28, 25, "tiles", 1.6)
    m.prism(ngon(6.5, 10, x=-30, y=30), 0, 38, "palace", True, "marble")
    m.ledge(ngon(6.5, 10, x=-30, y=30), 30, .9, 1)
    m.lathe([(8, 38), (4.4, 42), (0, 48)], 10, "tiles", -30, 30, smooth=False)
    m.arcade(44, 6, 10, 2, x=0, y=18.5, z=0, back="palace")
    with m.on(mat="glass", layer="marble", extra=2):
        m.face([(x, y, .7) for x, y in ngon(13, 18, x=0, y=1)])
    m.lathe([(13, .8), (14.6, .8), (14.6, 0)][::-1], 18, "marble", 0, 1, smooth=False)
    if not m.far:
        for i in range(9):
            a = i * TAU / 9
            m.lathe([(1.3, 0), (1.1, 1.0), (0, 1.3)], 6, "rock", 14.8 * math.cos(a), 1 + 14.8 * math.sin(a))
    m.pool(9, 0, -46, .12, .7)
    m.pool(16, 0, 1, .9, .5)


@far
def estate_c(m):
    """A long villa with a great hall under a pitched roof, columns, and glass houses for orchids."""
    villa_wall(m, 120, 84)
    m.box(40, 30, 18, 0, 10, 2, "palace", fit=True)
    m.box(46, 48, 2, 0, 4, 0, "marble", "paving", bevel=.2)
    for i in range(8 if not m.far else 5):
        m.column(16, 1.2, -18 + i * (36 / (7 if not m.far else 4)), -14, 2, 10)
    m.box(42, 40, 2, 0, 5.5, 18.6, "marble", bevel=.3)
    m.gable(42, 40, 9, 0, 5.5, 20.6, "tiles", "marble", 1)
    for e in (-1, 1):
        m.box(30, 17, 9, e * 36, 12, 0, "palace", fit=True)
        m.hip(30, 17, 4.6, e * 36, 12, 9, "tiles", 1.5)
        with m.on(layer="marble"):
            m.box(12, 12, 2, e * 44, -18, 0, "marble")
        with m.at(e * 44, -18, 0):
            m.glass_dome(5.6, 5.5, 2, 14, 4, frame="gold", ribs=8, hoops=1)
    bath(m, 18, 26, 0, -26, .1) if m.far else bath(m, 14, 13, 0, -28, .1)
    m.stairs(20, 2, 5, 5, 0, -22, 0, "marble") if not m.far else None
    m.pool(9, 0, -40, .12, .7)


@far
def ivory_trunk(m):
    """The white trunk of the trees along the walks. Their crown is lilac_crown."""
    m.tube([(0, 0, -.4), (.25, .1, 2.4), (-.1, .2, 5.2)], .42, 6 if not m.far else 4, "marble", .24)
    for i in range(5 if not m.far else 2):
        a = i * 2.5
        m.tube([(-.1, .2, 4.4 + i * .2), (1.5 * math.cos(a), 1.5 * math.sin(a), 6.4 + i * .25), (2.6 * math.cos(a), 2.6 * math.sin(a), 8.2 + i * .3)], .17, 4, "marble", .05)


@far
def lilac_crown(m):
    r = m.rnd
    n = 11 if not m.far else 4
    m.leaves([((r.uniform(-1.7, 1.7), r.uniform(-1.7, 1.7), r.uniform(6.6, 10.4)), (5 if not m.far else 7.4), (4.1 if not m.far else 6), i * 180 / n * 1.7, r.uniform(-24, 24), i % 4) for i in range(n)])


@far
def white_bridge(m):
    """A bridge of white limestone, 180 m long, on seven arches that touch the water."""
    n = 28 if not m.far else 10
    rise = lambda x: 9 + 5 * (1 - (x / 90) ** 2)
    xs = [-90 + 180 * i / n for i in range(n + 1)]
    for a, b in zip(xs, xs[1:]):
        za, zb = rise(a), rise(b)
        m.quad((a, -7, za), (b, -7, zb), (b, 7, zb), (a, 7, za), None, "paving")
        for e in (-1, 1):
            p = [(a, e * 7, za - 2.4), (b, e * 7, zb - 2.4), (b, e * 7, zb + 1.2), (a, e * 7, za + 1.2)]
            q = [(a, e * 6.5, za), (b, e * 6.5, zb), (b, e * 6.5, zb + 1.2), (a, e * 6.5, za + 1.2)]
            m.face(p if e < 0 else p[::-1], None, "marble")
            m.face(q[::-1] if e < 0 else q, None, "marble")
            t = [(a, e * 7.15, za + 1.2), (b, e * 7.15, zb + 1.2), (b, e * 6.35, zb + 1.2), (a, e * 6.35, za + 1.2)]
            m.face(t if e < 0 else t[::-1], None, "marble")
    k = 10 if not m.far else 5
    for i in range(7):                                               # spandrels and vaults
        x0, x1 = -88 + i * 25.14, -88 + (i + 1) * 25.14
        mid, half = (x0 + x1) / 2, 10.6
        pts = [(mid - half * math.cos(math.pi * j / k), -2.5 + (rise(mid) - 1.6) * math.sin(math.pi * j / k)) for j in range(k + 1)]
        for (a, za), (b, zb) in zip(pts, pts[1:]):
            m.quad((a, 7, za), (b, 7, zb), (b, -7, zb), (a, -7, za), None, "marble")
            for e in (-1, 1):
                f = [(a, e * 6.9, za), (b, e * 6.9, zb), (b, e * 6.9, rise(b) - 2.2), (a, e * 6.9, rise(a) - 2.2)]
                m.face(f if e < 0 else f[::-1], None, "ashlar")
        for x in ((x0,) if i else ()):
            m.box(5.2, 15.6, rise(x) + 5.2, x, 0, -4, "ashlar", "marble", bevel=.4)
            for e in (-1, 1):
                m.lights([(x, e * 7.3, rise(x) + 3)], .5)


@far
def moon_gate(m):
    """A gate of white stone and gold with a crescent on it, at the ways into the park."""
    for e in (-1, 1):
        m.box(7, 7, 17, e * 11, 0, 0, "ashlar", "marble", bevel=.4)
        m.hip(7, 7, 3, e * 11, 0, 17, "gold", .6)
        m.lights([(e * 11, -3.8, 11)], .5)
    m.box(15.2, 2.4, 2.4, 0, 0, 13, "marble", bevel=.3)
    with m.at(0, 0, 19):
        a = [(3.4 * math.cos(math.radians(130 + 280 * i / 12)), 0, 3.4 * math.sin(math.radians(130 + 280 * i / 12))) for i in range(13)]
        m.tube(a, .55, 6, "gold", .2)
    if not m.far:
        for i in range(9):
            for e in (-1, 1):
                m.beam((e * (7.4 - i * .8), 0, 0), (e * (7.4 - i * .8), 0, 9.5 + i * .2), .16, "gold")


# ================================================================ the High City of Luna

def stack_tower(m, seed, h, w):
    """A tower that is a city from below to above: patched walls at its foot, offices over them, and marble, gardens and gold where the sun is. It starts above the smog."""
    r = m.rnd
    z, k = 0, w
    bands = [("slum", "patch"), ("grid", "panel"), ("panel", "strip"), ("strip", "curtain"), ("curtain", "palace")]
    tops = (.17, .38, .60, .82, 1)
    for i, (pair, top) in enumerate(zip(bands, tops)):
        a, b = z, h * top
        parts = 2 if i < 4 and not m.far else 1
        for j in range(parts):
            q0, q1 = a + (b - a) * j / parts, a + (b - a) * (j + 1) / parts
            d = k * (.86 if (i + seed) % 2 else 1)
            o = cut(k, d, k * (.05 if i < 2 else .16))
            m.prism(o, q0, q1, pair[j % 2] if parts > 1 else pair[1], True, "roof" if i < 2 else "paving")
            if i > 1:
                m.ledge(o, q1 - 2.5, 1.2, 2.5, "marble" if i > 2 else "steel")
            k *= .93
        # a district begins: a deck around the tower with its lights
        wide = k * (1.36 if i % 2 == seed % 2 else 1.2)
        if i < 4:
            o = cut(wide, wide, wide * .2)
            m.prism(o, b - 3, b, "steel" if i < 2 else "marble", cap="leaf" if i > 1 else "roof", base=True)
            m.parapet(o, b, 1.6, .5, "steel" if i < 2 else "marble")
            with m.on(glow=.7):
                m.prism(grow(o, .3), b - 2, b - 1.3, "lampcool" if i < 2 else "lamp")
        z = b
    if not m.far:
        for i in range(16):                                          # what was hung on it later
            t = r.uniform(.04, .72)
            y, e = h * t, r.randrange(4)
            wide = w * (.93 ** (t * 10)) * .5
            a, b, c = r.uniform(9, 20), r.uniform(5, 11), r.uniform(10, 34)
            with m.at(0, 0, 0, e * 90):
                x = r.uniform(-.5, .5) * w * .5
                m.box(a, b, c, x, -wide - b * .32, y, "patch" if t < .2 else "grid" if t < .45 else "panel", "roof", fit=True, base=True)
                if t < .5 and i % 2:
                    m.sign(a * .7, c * .7, x, -wide - b * .84, y + c * .5, 0, r.randrange(16))
        for e in range(4):
            with m.at(0, 0, 0, e * 90):
                m.tube([(w * .28, -w * .5 - .8, 0), (w * .28, -w * .5 - .8, h * .17), (w * .2, -w * .44, h * .175)], 1.1, 5, "rust")
    s = k * .5
    if seed == 0:
        m.dome(s * .95, s * 1.1, h, 16 if not m.far else 8, 5, "gold")
        m.beam((0, 0, h + s), (0, 0, h + s + 60), 1.4, "steel", .3)
        m.lights([(0, 0, h + s + 60)], 1.8, "lampred")
    elif seed == 1:
        o = cut(k * 1.7, k * 1.7, k * .4)
        m.prism(o, h - 5, h, "marble", cap="leaf", base=True)
        m.parapet(o, h, 1.8, .6, "marble")
        with m.on(glow=.7):
            m.prism(grow(o, .3), h - 3, h - 2, "lamp")
        for x, y in ((-.42, .3), (.4, .36), (.05, -.42)):
            m.box(k * .42, k * .3, 15, x * k, y * k, h, "palace", fit=True)
            m.hip(k * .42, k * .3, 6, x * k, y * k, h + 15, "gold", 1)
        m.lathe([(k * .16, h), (k * .14, h + 60), (.4, h + 92)], 10, "marble")
    else:
        for e in (-1, 1):
            m.loft([(cut(k * .42, k * .8, 3, e * k * .24), h), (cut(k * .1, k * .3, 1, e * k * .3), h + 130 - e * 34)], "curtain", True, "marble")
            m.lights([(e * k * .3, 0, h + 131 - e * 34)], 1.6, "lampred")
        m.ledge(cut(k, k, k * .16), h - 3, 2, 3.4, "gold")


@far
def stack_tower_a(m): stack_tower(m, 0, 980, 78)


@far
def stack_tower_b(m): stack_tower(m, 1, 1180, 88)


@far
def stack_tower_c(m): stack_tower(m, 2, 1400, 92)


@far
def sky_opera(m):
    """The opera of the High City: a hall of gold in a crown of white petals. 120 m wide."""
    k = 36 if not m.far else 16
    m.prism(ngon(60, k), 0, 5, "marble", cap="paving", bevel=.4)
    m.prism(ngon(52, k), 5, 9, "marble", cap="mosaic", bevel=.4)
    m.lathe([(34, 9), (34, 30), (36, 31), (36, 34)], k, "palace")
    m.dome(33, 30, 34, k, 7, "gold", ribs=18 if not m.far else 0, rib="marble")
    m.beam((0, 0, 62), (0, 0, 84), 1.2, "gold", .2)
    n = 6 if not m.far else 3
    for ring, (count, r0, top, lean, wide) in enumerate(((11, 45, 40, 15, 10.5), (11, 38, 66, 8, 9))):
        for i in range(count):
            with m.at(0, 0, 0, (i + ring * .5) * 360 / count):
                sec = []
                for j in range(n + 1):
                    t = j / n
                    x = r0 + lean * math.sin(t * 2.4) - 14 * t * t
                    sec.append((rect(1.8 * (1 - t) + .25, wide * 2 * math.sin(math.pi * (.32 + .67 * t)) + .1, x, 0), 9 + top * t))
                m.loft(sec, "marble", cap="marble")
                if not m.far:
                    m.beam((r0 + 1.4, 0, 9), (r0 + lean + .6, 0, 9 + top * .5), .7, "gold")
    m.box(20, 12, 20, 0, -48, 5, "marble", bevel=.4)
    m.box(11, .6, 14, 0, -54.2, 5, "gold")
    m.stairs(30, 5, 12, 8, 0, -66, 0, "marble")
    with m.on(glow=.8):
        m.lathe([(52.4, 7), (52.4, 8)], k, "lamp")
    m.spill(ngon(52, k), 14, .12, 1)


def slum_wall(m, seed, h):
    """One house of Lost City, 54 m wide: rooms on rooms for hundreds of meters, until the smog hides them. The street is at its front."""
    r = m.rnd
    with m.on(dirt=.8):
        m.box(54, 24, 5, 0, 0, 0, "shops", fit=True)
        xs = [-27, -27 + r.uniform(12, 16), -27 + r.uniform(25, 31), -27 + r.uniform(38, 43), 27]
        for i, (a, b) in enumerate(zip(xs, xs[1:])):
            z, y = 5, 0
            while z < h * (1 - .16 * (i % 2)):
                c = r.uniform(18, 52) if not m.far else r.uniform(50, 90)
                y = max(-3.5, min(3, y + r.uniform(-2.4, 2.4)))
                m.box(b - a + r.uniform(-.2, 1.4), 22, c, (a + b) / 2, y, z, r.choice(("slum", "slum", "patch", "corrugated" if c < 26 else "patch", "grid" if z > 120 else "slum")), "roof", fit=True, base=True)
                if not m.far and r.random() < .5:
                    m.box(b - a + 2, 23.6, .7, (a + b) / 2, y - .4, z + c - .4, "rust", base=True)
                z += c
        if m.far:
            return
        for i in range(34):                                          # balconies and boxes that hang over the street
            z = 6 + 150 * r.random() ** 1.7
            x = r.uniform(-24, 24)
            if r.random() < .5:
                m.box(3.2, 2.2, .2, x, -13.6, z, "rust", base=True)
                m.box(3.2, .1, 1, x, -14.6, z + .2, "corrugated")
            else:
                m.box(r.uniform(3, 6), 3.4, r.uniform(3, 6), x, -13, z, r.choice(("patch", "corrugated")), "corrugated", fit=True, base=True)
        for x in (-20.5, 9, 23.4):
            m.tube([(x, -15, 0), (x, -15, r.uniform(60, 150)), (x + 2, -12, r.uniform(150, 170))], r.uniform(.3, .7), 5, "rust")
    m.awnings(-26, 26, -12.05, 3.9, 5, out=2.6)
    # neon
    for i in range(9):
        z = 7 + 80 * r.random() ** 1.5
        x = r.uniform(-23, 23)
        if i % 3 == 0:
            m.sign(1.9, r.uniform(8, 15), x, -16.4, z + 5, 90 if i % 2 else 0, r.randrange(16))
        else:
            m.sign(r.uniform(4, 8), r.uniform(2.4, 4), x, -15.3, z, 0, r.randrange(16))
    m.sign(17, 17, r.uniform(-12, 12), -15.6, 52 + 22 * seed, 0, (5, 9, 2)[seed])
    with m.on(glow=1):
        for i in range(5):
            x, z = -26 + i * 13, r.uniform(9, 34)
            m.box(r.uniform(5, 10), .25, .35, x, -15.2, z, ("lampred", "lampcool", "lamp")[i % 3])
    m.spill(rect(54, 24), 9, .14, 1.1, ("lampred", "lampcool", "lamp")[seed])


@far
def slum_wall_a(m): slum_wall(m, 0, 380)


@far
def slum_wall_b(m): slum_wall(m, 1, 330)


@far
def slum_wall_c(m): slum_wall(m, 2, 430)


@far
def lost_tavern(m):
    """A tavern in Lost City: a shaft of fifteen open floors around one drinking hall, with a red sign that never works quite right."""
    r = m.rnd
    with m.on(dirt=.7):
        for e in (-1, 1):
            m.box(16, 26, 330, e * 19, 0, 0, "slum", "roof", fit=True)
            m.box(3, 30, 74, e * 11.4, -1, 0, "rust", "steel")
        m.box(24, 6, 74, 0, 11, 0, "patch", "roof", fit=True)
        m.box(22, 28, 250, 0, 0, 74, "patch", "roof", fit=True, base=True)
        for f in range(15):
            z = 5 + f * 4.5
            for e in (-1, 1):
                m.box(3.6, 20, .4, e * 8.2, 0, z, "steel", base=True)
                with m.on(glow=1):
                    m.box(.2, 20, .25, e * 6.3, 0, z - .1, "lampred" if f < 9 else "lampcool")
            m.box(14, 3, .4, 0, 6.8, z, "steel", base=True)
            with m.on(glow=1):
                m.box(12, .2, .3, 0, 5.2, z - .1, "lampred" if f % 3 else "lampcool")
        if not m.far:
            for i in range(16):
                m.beam((-9.6, -9 + 0 * i, 4 + i * 4.4), (-6.4, -9, 4 + i * 4.4), .22, "steel")
            for i in range(10):
                a = i * TAU / 10
                m.lathe([(1.1, .9), (1.1, 1.05), (0, 1.05)], 8, "rust", 4.6 * math.cos(a), -2 + 4.2 * math.sin(a))
    for e in (-1, 1):
        m.sign(4, 26, e * 15, -14.6, 34, 0, 3 if e < 0 else 11)
    with m.on(glow=1):
        m.box(26, .5, 1.1, 0, -15.6, 14, "lampred")
        m.box(26, .5, 1.1, 0, -15.6, 25, "lampred")
    m.sign(23, 9.4, 0, -15.6, 20, 0, 0)
    m.spill(rect(50, 26), 13, .14, 1.5, "lampred")


@far
def wash_line(m):
    """Washing on a line across the street, 34 m long. Hung at both ends."""
    r = m.rnd
    f = lambda x: 1.7 * ((x / 17) ** 2 - 1)
    p = [(x, 0, f(x)) for x in [-17 + 34 * i / (8 if not m.far else 4) for i in range(9 if not m.far else 5)]]
    for a, b in zip(p, p[1:]):
        m.beam(a, b, .07, "rust")
    if m.far:
        for x in (-10, -2, 7):
            m.quad((x - 2, 0, f(x) - 1.7), (x + 2, 0, f(x) - 1.7), (x + 2, 0, f(x)), (x - 2, 0, f(x)), None, "cloth")
            m.quad((x + 2, 0, f(x) - 1.7), (x - 2, 0, f(x) - 1.7), (x - 2, 0, f(x)), (x + 2, 0, f(x)), None, "cloth")
        return
    x = -15.5
    while x < 15:
        w, h = r.uniform(.7, 2.3), r.uniform(.8, 2.1)
        s = r.uniform(-.25, .25)
        for q in ((1, 0), (0, 1)):
            a, b = (x, x + w) if q[0] else (x + w, x)
            m.quad((a, s, f(x) - h), (b, s, f(x) - h), (b, 0, f(x)), (a, 0, f(x)), None, "cloth")
        x += w + r.uniform(.2, 1.5)


@far
def skyway(m):
    """A deck between two towers, 200 m long, with a garden on it and lamps below."""
    n = 10 if not m.far else 4
    for i in range(n):
        a, b = -100 + 200 * i / n, -100 + 200 * (i + 1) / n
        za, zb = -9 * (a / 100) ** 2, -9 * (b / 100) ** 2
        for lo, hi, y0, y1, layer in ((0, 0, -7, 7, "leaf"),):
            m.quad((a, y0, za), (b, y0, zb), (b, y1, zb), (a, y1, za), None, "paving")
        m.quad((a, 7, za - 3), (b, 7, zb - 3), (b, -7, zb - 3), (a, -7, za - 3), None, "steel")
        for e in (-1, 1):
            f = [(a, e * 7, za - 3), (b, e * 7, zb - 3), (b, e * 7, zb + 1.2), (a, e * 7, za + 1.2)]
            m.face(f if e < 0 else f[::-1], None, "marble")
            m.face(f[::-1] if e < 0 else f, None, "marble")
            with m.on(glow=.8):
                g = [(a, e * 7.06, za - 1.6), (b, e * 7.06, zb - 1.6), (b, e * 7.06, zb - 1.1), (a, e * 7.06, za - 1.1)]
                m.face(g if e < 0 else g[::-1], None, "lamp")
    m.tube([(-100, 0, -50), (-50, 0, -16), (0, 0, -6), (50, 0, -16), (100, 0, -50)], 1.6, 6 if not m.far else 4, "steel")


MODELS = dict(cave_home_a=cave_home_a, cave_home_b=cave_home_b, cave_home_c=cave_home_c, rope_ladder=rope_ladder, tavern=tavern, long_table=long_table, gallows=gallows, pot=pot,
              tunnel_arch=tunnel_arch, claw_drill=claw_drill, spiderworm=spiderworm, grav_lift=grav_lift, silk_pole=silk_pole, pit_head=pit_head, deck_black=deck_black, pine=pine,
              stone_lion=stone_lion, agea_spire_a=agea_spire_a, agea_spire_b=agea_spire_b, agea_spire_c=agea_spire_c, agea_citadel=agea_citadel, kilotower_a=kilotower_a, kilotower_b=kilotower_b, kilotower_c=kilotower_c,
              obelisk=obelisk, steel_wall=steel_wall, steel_gate=steel_gate, rock_dock=rock_dock, rock_barracks=rock_barracks,
              sword_tower=sword_tower, sword_vines=sword_vines, senate=senate, black_hall=black_hall, moon_spire=moon_spire, estate_a=estate_a, estate_b=estate_b, estate_c=estate_c, ivory_trunk=ivory_trunk, lilac_crown=lilac_crown,
              white_bridge=white_bridge, moon_gate=moon_gate,
              stack_tower_a=stack_tower_a, stack_tower_b=stack_tower_b, stack_tower_c=stack_tower_c, sky_opera=sky_opera, slum_wall_a=slum_wall_a, slum_wall_b=slum_wall_b, slum_wall_c=slum_wall_c, lost_tavern=lost_tavern,
              wash_line=wash_line, skyway=skyway)
claw_drill.ao = 20.0
claw_drill.far = True
senate.ao = 3.0
for f in (pot, claw_drill, spiderworm, grav_lift, wash_line, skyway):
    f.ground = False
