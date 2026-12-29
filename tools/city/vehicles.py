"""Traffic. Every vehicle drives to the front; hovering ones have their underside at 0."""
import math

from layers import INDEX
from kit import TAU, cut, far, grow, ngon, rect


def body(m, sections, layer, n=8, own=0.0):
    """A smooth hull along y through sections (y, width, z low, z high)."""
    def ring(y, w, a, b):
        c, h = (a + b) / 2, (b - a) / 2
        return [(w / 2 * math.copysign(abs(math.cos(t)) ** .6, math.cos(t)), y, c + h * math.copysign(abs(math.sin(t)) ** .6, math.sin(t))) for t in [(i + .5) * TAU / n for i in range(n)]]
    r = [ring(*s) for s in sections]
    with m.on(own=own, smooth=True):
        for a, b in zip(r, r[1:]):
            m.ring(a[::-1], b[::-1], layer) if sections[0][0] < sections[-1][0] else m.ring(a, b, layer)
        m.face(r[0] if sections[0][0] < sections[-1][0] else r[0][::-1], None, layer)
        m.face(r[-1][::-1] if sections[0][0] < sections[-1][0] else r[-1], None, layer)


@far
def hover_car(m):
    n = 10 if not m.far else 6
    body(m, [(-2.5, 1.2, .3, .7), (-2.1, 1.9, .2, .95), (-.9, 2.1, .15, 1.1), (1.2, 2.1, .15, 1.15), (2.2, 1.9, .25, 1.05), (2.5, 1.5, .4, .9)], "paint", n, 1.0)
    body(m, [(-1.0, 1.4, .9, 1.08), (-.2, 1.6, .9, 1.62), (.9, 1.55, .9, 1.66), (1.7, 1.3, .9, 1.15)], "curtain", n)
    for s in (-1, 1):
        m.box(.45, .1, .14, s * .62, -2.42, .55, "lamp")
        m.box(.5, .1, .12, s * .62, 2.5, .66, "lampred")
        m.box(.3, 3.2, .12, s * .8, 0, .06, "lampcool", base=True)


@far
def open_car(m):
    """A car without a roof: whoever sits in it can be seen. The seats are .10 m in front of the middle."""
    n = 10 if not m.far else 6
    body(m, [(-2.5, 1.2, .25, .6), (-2.1, 1.9, .15, .80), (-.9, 2.1, .12, .86), (1.2, 2.1, .12, .86), (2.2, 1.9, .2, .90), (2.5, 1.5, .35, .8)], "paint", n, 1.0)
    with m.on(own=0):
        m.box(1.55, 2.0, .08, 0, .15, .80, "rust")
        for s in (-1, 1):
            m.box(.10, 2.3, .22, s * .88, .15, .78, "paint", bevel=.03)
            m.box(.62, .60, .10, s * .42, .12, .84, "cloth")
            m.box(.62, .14, .62, s * .42, .52, .84, "cloth", bevel=.03)
        m.box(1.7, .30, .30, 0, -.92, .78, "steel", bevel=.05)
    m.quad((-.85, -1.05, .95), (.85, -1.05, .95), (.72, -.80, 1.38), (-.72, -.80, 1.38), None, "curtain")
    m.quad((-.72, -.80, 1.38), (.72, -.80, 1.38), (.85, -1.05, .95), (-.85, -1.05, .95), None, "curtain")
    for s in (-1, 1):
        m.box(.45, .1, .14, s * .62, -2.42, .45, "lamp")
        m.box(.5, .1, .12, s * .62, 2.5, .56, "lampred")
        m.box(.3, 3.2, .12, s * .8, 0, .06, "lampcool", base=True)


@far
def hauler(m):
    """A freight truck on repulsors, 14 m."""
    m.box(2.8, 13.4, .5, 0, 0, .5, "rust", base=True)
    for i in range(3):
        m.box(3, 3.1, 2.8, 0, -1.4 + i * 3.3, 1.0, ("corrugated", "corrugated", "rust")[i], bevel=.08)
    with m.on(own=1):
        m.loft([(rect(2.8, 2.6, 0, -5), .8), (rect(2.8, 2.6, 0, -5), 1.9), (rect(2.5, 1.8, 0, -4.7), 3.3)], "paint", cap="paint")
    m.quad((-1.15, -6.22, 2.0), (1.15, -6.22, 2.0), (1.05, -5.72, 3.1), (-1.05, -5.72, 3.1), None, "curtain")
    for s in (-1, 1):
        m.box(.5, .12, .25, s * .95, -6.35, 1.1, "lamp")
        m.box(.5, .12, .2, s * 1.0, 6.75, .7, "lampred")
        for y in (-4.4, 0, 4.4):
            m.box(.7, 2, .5, s * 1.5, y, .1, "vent", base=True)


@far
def tram(m):
    """Two cars, 22 m, for the elevated track: put it at the height of the rail."""
    for y in (-5.6, 5.6):
        with m.on(own=0):
            m.loft([(cut(2.7, 10.6, .3, 0, y), .3), (cut(3, 10.8, .5, 0, y), 1.3), (cut(3, 10.8, .5, 0, y), 3.1), (cut(2.2, 10.2, .4, 0, y), 3.7)], "paint", cap="steel", base=True)
        o = cut(3.06, 10.86, .5, 0, y)
        m.ring([(a, b, 1.7) for a, b in o], [(a, b, 2.9) for a, b in o], "curtain")
        with m.on(own=1):
            m.loft([(cut(3.05, 10.85, .5, 0, y), 1.05), (cut(3.05, 10.85, .5, 0, y), 1.55)], "paint")
        m.box(1.4, 4, .4, 0, y, 3.6, "vent", "steel")
    m.box(2.2, 1, 2.4, 0, 0, .7, "vent")
    m.box(1.6, .1, .3, 0, -11.05, .9, "lamp")
    m.box(1.6, .1, .3, 0, 11.05, .9, "lampred")


@far
def shuttle(m):
    """A passenger shuttle with folded wings, 24 m."""
    n = 12 if not m.far else 7
    body(m, [(-12, .8, 2.0, 2.6), (-10.4, 2.8, 1.4, 3.4), (-7, 4.2, 1.1, 4.4), (0, 4.6, 1, 4.8), (7, 4.4, 1.1, 4.8), (11, 3.4, 1.6, 4.6)], "paint", n)
    body(m, [(-10.2, 1.4, 3.0, 3.3), (-8.6, 2.6, 3.1, 4.4), (-6.6, 2.6, 3.4, 4.5)], "curtain", n)
    for s in (-1, 1):
        for a, b in ((0, 1),):
            t = [(s * 2, -3, 2.2), (s * 8.4, 4.6, 1.5), (s * 8.4, 8, 1.5), (s * 2, 8, 2.2)]
            u = [(x, y, z + .35) for x, y, z in t]
            with m.on(own=1):
                m.quad(*(u if s > 0 else u[::-1]), None, "paint")
            m.quad(*(t[::-1] if s > 0 else t), None, "steel")
            for i in range(4):
                j = (i + 1) % 4
                q = [t[i], t[j], u[j], u[i]]
                m.quad(*(q if s > 0 else q[::-1]), None, "steel")
        with m.at(s * 3.1, 7.6, 3.2, 0, tilt=-90):
            m.lathe([(.9, -4), (1.3, -2.4), (1.25, 2), (.95, 3.6)], n, "steel")
            m.lathe([(.9, 3.5), (0, 3.4)], n, "lampcool")
            m.lathe([(0, -3.2), (.9, -4)], n, "vent")
        with m.on(own=1):
            q = [(s * 2, 7, 4.4), (s * 2, 11.4, 4.4), (s * 2.8, 12, 7.6), (s * 2.8, 10, 7.6)]
            m.quad(*q, None, "paint")
            m.quad(*q[::-1], None, "paint")
        m.box(.1, 6, .5, s * 2.27, -1, 3.3, "lamp")
        m.lights([(s * 8.4, 6, 1.7)], .2, "lampred")
    for x, y in ((0, -8), (-2, 5), (2, 5)):
        m.beam((x, y, 0), (x, y, 1.6), .3, "steel")


@far
def patrol_craft(m):
    """A small armed flyer for the Grays, 11 m."""
    n = 10 if not m.far else 6
    body(m, [(-5.4, .7, .9, 1.3), (-3.6, 2.0, .5, 1.7), (-.5, 2.8, .3, 2.1), (3, 2.4, .4, 2.0), (4.8, 1.6, .7, 1.7)], "armor", n)
    body(m, [(-3.8, .9, 1.5, 1.7), (-2.2, 1.4, 1.5, 2.45), (-.4, 1.3, 1.6, 2.3)], "curtain", n)
    for s in (-1, 1):
        with m.on(own=1):
            m.box(1.6, 2.2, .25, s * 2.0, .6, 1.2, "paint", base=True, bevel=.05)
        with m.at(s * 3.5, .6, .4):
            m.lathe([(1.0, 0), (1.25, .5), (1.2, 1.4), (.95, 1.7)], n, "steel")
            m.lathe([(.95, .02), (0, .1)][::-1], n, "lampcool")
            m.lathe([(.95, 1.65), (0, 1.4)], n, "vent")
        m.tube([(s * .9, -2, .5), (s * .9, -5.6, .6)], .13, 6, "steel", caps=True)
        with m.at(s * .9, 4.2, 1.9, 0, roll=s * 20):
            m.box(.15, 1.8, 1.6, 0, 0, 0, "armor")
        m.box(.5, .1, .3, s * .4, 4.8, 1.0, "lampcool")
    m.lights([(-3.5, .6, 2.3)], .16, "lampred")
    m.lights([(3.5, .6, 2.3)], .16, "lampcool")


def panes(make):
    """Windows of vehicles are clear: every point takes the middle of one pane, without the bars between them."""
    def build(m):
        make(m)
        i = INDEX["curtain"]
        m.faces = [(f[0], [(.0625 + .02 * (u % 1 - .5), .15 + .03 * (v % 1)) for u, v in f[1]], *f[2:]) if f[2] == i else f for f in m.faces]
    return far(build)


MODELS = dict(hover_car=hover_car, open_car=open_car, hauler=hauler, tram=tram, shuttle=shuttle, patrol_craft=patrol_craft)
MODELS = {name: panes(make) for name, make in MODELS.items()}
