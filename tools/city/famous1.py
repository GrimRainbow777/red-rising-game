"""Models for four famous places: the cavern of Lykos, Agea in its canyon, the Citadel of Luna, and the High City above Lost City."""
import math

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
            with m.on(glow=.9):
                m.box(a, .3, b, x, .3, z, "lamp")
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
            with m.on(glow=.55):
                m.box(3.6, .2, 4, x, .05, .2, "lamp")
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
    with m.on(dirt=1, layer="cloth"), m.at(0, 1, .62, tilt=90):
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
        for f in m.faces[-1:]:
            pass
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
    n = 7 if not m.far else 3
    with m.on(layer="leaf", dirt=.2):
        for i in range(n):
            t = i / n
            r, z = 3.9 * (1 - t) ** .8 + .35, h * (.12 + .84 * t)
            step = h * .84 / n * 1.75
            k = 9 if not m.far else 5
            for j in range(k):
                a, b = (j + i * .37) * TAU / k, (j + 1 + i * .37) * TAU / k
                o = r * (1 + .18 * (-1) ** j)
                q = r * (1 + .18 * (-1) ** (j + 1))
                m.face([(o * math.cos(a), o * math.sin(a), z - .5 * (j % 2)), (q * math.cos(b), q * math.sin(b), z - .5 * ((j + 1) % 2)), (0, 0, z + step)])


MODELS = dict(cave_home_a=cave_home_a, cave_home_b=cave_home_b, cave_home_c=cave_home_c, rope_ladder=rope_ladder, tavern=tavern, long_table=long_table, gallows=gallows, pot=pot,
              tunnel_arch=tunnel_arch, claw_drill=claw_drill, spiderworm=spiderworm, grav_lift=grav_lift, silk_pole=silk_pole, pit_head=pit_head, deck_black=deck_black, pine=pine)
claw_drill.ao = 20.0
claw_drill.far = True
for f in (pot, claw_drill, spiderworm, grav_lift):
    f.ground = False
