"""The sorted street: gates between districts, with an opening for every ribbon of the pavement. The ribbons are in src/CityPlan.Lanes.cs."""
import math

from kit import TAU, cut, far, ngon, rect


def pyramid(m, x, y, z, s):
    """The sign of the Society: a golden pyramid in a ring."""
    with m.at(x, y, z):
        m.face([(-.5 * s, -.12 * s, 0), (.5 * s, -.12 * s, 0), (0, 0, .85 * s)], layer="gold")
        m.face([(.5 * s, .12 * s, 0), (-.5 * s, .12 * s, 0), (0, 0, .85 * s)], layer="gold")
        m.face([(.5 * s, -.12 * s, 0), (.5 * s, .12 * s, 0), (0, 0, .85 * s)], layer="gold")
        m.face([(-.5 * s, .12 * s, 0), (-.5 * s, -.12 * s, 0), (0, 0, .85 * s)], layer="gold")
        n = 10 if m.far else 28
        for i in range(n):
            a, b = i * TAU / n, (i + 1) * TAU / n
            m.beam((.78 * s * math.cos(a), 0, .36 * s + .78 * s * math.sin(a)), (.78 * s * math.cos(b), 0, .36 * s + .78 * s * math.sin(b)), .09 * s, "gold")


def bollard(m, x, tall=1.15, lamp="lampcool"):
    """Two low posts with a scanner between them: whoever walks here passes between two of these."""
    if m.far:
        return
    m.prism(cut(.16, 1.9, .05, x, 0), 0, tall, "steel", bevel=.04, cap="steel")
    m.box(.18, 1.5, .05, x, 0, tall, lamp, base=True)
    m.box(.05, .5, .3, x, -.96, tall - .42, lamp, base=True)


@far
def gate_avenue(m):
    """The gate of a great avenue, 34 m wide. A high golden arch stands over the lane in the middle, and a lintel with a watch room over the ribbons at both sides."""
    for e in (-1, 1):
        x = e * 16.15
        m.prism(rect(1.7, 4.2, x), 0, 1.0, "ashlar", bevel=.12, cap="ashlar")
        m.loft([(rect(1.45, 3.6, x), 1.0), (rect(1.3, 3.0, x), 11.2)], "marble", base=True)
        m.prism(rect(1.7, 3.6, x), 11.2, 11.8, "gold", bevel=.1, cap="gold")
        m.prism(rect(1.2, 2.6, x), 11.8, 13.4, "marble", bevel=.2, cap="marble")
        # The pylons of the arch and the slim posts between the ribbons of high, middle and low Colors.
        x = e * 4.05
        m.prism(cut(.5, 3.2, .12, x), 0, .9, "ashlar", cap="ashlar")
        m.prism(cut(.42, 2.6, .1, x), .9, 11.0, "marble", cap="marble")
        m.prism(cut(.7, 3.0, .14, x), 11.0, 11.5, "gold", cap="gold", base=True)
        for px in (8.7, 11.9):
            m.prism(cut(.26, 1.9, .07, e * px), 0, 6.4, "steel", cap="steel")
            m.box(.3, .06, 3.6, e * px, -.97, 1.3, "lampcool", base=True)
        for px in (6.2, 7.2, 9.5, 10.3, 11.1, 12.6, 13.4, 14.0, 14.6):
            bollard(m, e * px, lamp="lampred" if px > 12 else "lampcool")
        # The lintel with a watch room in it.
        c, w = e * 9.85, 11.4
        m.prism(rect(w, 2.5, c), 6.4, 7.0, "marble", cap="marble", base=True)
        m.box(w - .5, 2.1, .06, c, 0, 6.33, "lamp", base=True)
        m.prism(rect(w - .3, 2.1, c), 7.0, 9.2, "strip", fit=True, cap="steel")
        m.prism(rect(w, 2.7, c), 9.2, 9.8, "marble", bevel=.12, cap="marble", base=True)
        m.box(w - .4, .1, .16, c, -1.36, 9.42, "gold", base=True)
        for i in range(5 if not m.far else 0):
            m.prism(rect(.3, 2.5, c - w / 2 + 1 + i * (w - 2) / 4), 7.0, 9.2, "marble", cap="marble")
        for i in range(4 if not m.far else 2):
            m.box(1.2, 1.2, .5, c - 3.6 + i * 2.4 * (1 if not m.far else 3), 0, 9.8, "concrete", "vent")
        m.flag(2.0, 6.0, e * 16.15, -1.95, 10.6)
    # The golden arch.
    n, r = (20 if not m.far else 8), 3.85
    p = [(r * math.cos(math.pi * i / n), r * math.sin(math.pi * i / n)) for i in range(n + 1)]
    for (x0, z0), (x1, z1) in zip(p, p[1:]):
        o0, o1 = (x0 * 1.17, z0 * 1.17), (x1 * 1.17, z1 * 1.17)
        for y, s in ((-1.3, 1), (1.3, -1)):
            f = [(x0, y, 11.5 + z0), (o0[0], y, 11.5 + o0[1]), (o1[0], y, 11.5 + o1[1]), (x1, y, 11.5 + z1)]
            m.face(f if s > 0 else f[::-1], layer="gold")
        m.face([(x0, -1.3, 11.5 + z0), (x1, -1.3, 11.5 + z1), (x1, 1.3, 11.5 + z1), (x0, 1.3, 11.5 + z0)], layer="marble")
        m.face([(o1[0], -1.3, 11.5 + o1[1]), (o0[0], -1.3, 11.5 + o0[1]), (o0[0], 1.3, 11.5 + o0[1]), (o1[0], 1.3, 11.5 + o1[1])], layer="gold")
    pyramid(m, 0, 0, 16.4, 2.4)
    m.spill(rect(33, 3), 5, power=.8)


@far
def gate_street(m):
    """A gate over an ordinary street, 22 m wide: one opening for the cars, and one over each pavement where the ribbons run through scanners."""
    for e in (-1, 1):
        x = e * 7.75
        m.prism(rect(1.1, 2.8, x), 0, .8, "ashlar", bevel=.1, cap="ashlar")
        m.prism(cut(.85, 2.2, .14, x), .8, 8.6, "marble", cap="marble")
        m.prism(rect(1.1, 2.5, x), 8.6, 9.1, "gold", bevel=.08, cap="gold")
        m.prism(rect(.5, 1.8, e * 10.95), 0, 4.6, "marble", cap="marble")
        m.prism(rect(3.4, 1.8, e * 9.6), 4.6, 5.3, "marble", bevel=.1, cap="marble", base=True)
        m.box(2.9, 1.4, .06, e * 9.55, 0, 4.54, "lamp", base=True)
        for px in (8.85, 9.72, 10.15):
            bollard(m, e * px, 1.05, "lampred" if px < 9.5 else "lampcool")
        m.box(.1, .06, 3.2, x, -1.13, 2.2, "lampcool", base=True)
    m.prism(rect(15.4, 2.0), 7.1, 7.6, "steel", cap="steel", base=True)
    m.prism(rect(15.0, 1.6), 7.6, 8.4, "marble", bevel=.1, cap="marble")
    m.box(13.6, 1.2, .06, 0, 0, 7.04, "lamp", base=True)
    pyramid(m, 0, 0, 8.7, 1.5)


MODELS = {"gate_avenue": gate_avenue, "gate_street": gate_street}
