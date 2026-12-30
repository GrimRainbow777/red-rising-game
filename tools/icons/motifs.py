"""Things that appear in more than one icon, so that a razor is always the same razor."""
from pen import *


def place(pair, x, y, deg):
    """Moves a pair of planes that points up from (0, 0) so that its point lies at (x, y) and it looks along deg."""
    return tuple(af.translate(af.rotate(s, 90 - deg, origin=(0, 0)), x, y) for s in pair)
def razor(length=84, w=12, grip=20, guard=24):
    """A razor, stiff, with its point at (0, 0) and its grip below. Move it with place."""
    blade = poly((-w / 2, w * 1.4), (0, 0), (w / 2, w * 1.4), (w / 2, length - grip - 4), (-w / 2, length - grip - 4)); hilt = join(rect(-guard / 2, length - grip, guard / 2, length - grip + LINE), rect(-w / 2 + 2, length - grip, w / 2 - 2, length))
    l, r = split(blade, 0, 0, 90); return l | hilt, r
def shell(x, y, k, tail, deg=240):
    """A starShell that falls along deg, with its nose at (x, y), and its fire in two tongues behind it."""
    body = leaf(0, 50, 50, 21, 90) & rect(-20, 0, 20, 29); fire = poly((-10.4, 34), (10.4, 34), (0, 34 + tail)) - poly((-4, 34), (4, 34), (0, 34 + tail / 2))
    return place(tuple(af.scale(s, k, k, origin=(0, 0)) for s in (body, fire)), x, y, deg)
def person(x, y, k=1):
    """Somebody in a cape with an open collar. (x, y) is the top of the head, and the hem lies 80 lower."""
    body = join(disc(0, 47, 21) & rect(-30, 20, 30, 47), poly((-21, 47), (21, 47), (26, 84), (-26, 84))) - poly((-9, 25), (9, 25), (0, 43)); return af.translate(af.scale(join(disc(0, 11, 11), body), k, k, origin=(0, 0)), x, y)
def standard(x, y):
    """The standard of a House: a cloth with a point on a crossbar. x is its middle and y its top."""
    return join(rect(x - 3.5, y + 6, x + 3.5, y + 14), rect(x - 24, y + 14, x + 24, y + 20), poly((x - 19, y + 25), (x + 19, y + 25), (x + 19, y + 65), (x, y + 65 + 19 / math.sqrt(3)), (x - 19, y + 65)))
def laurel(x, y, length, w, deg):
    """One leaf of a laurel, with its midrib a little off its middle, so that the lit side is the larger one."""
    u = polar(0, 0, 1, deg - 90); r, l = split(leaf(x, y, length, w, deg), x - u[0] * w * .12, y - u[1] * w * .12, deg); return l, r
def holocan(x0, y0, x1, y1, w=7, rod=8):
    """The holoCan on its rod, seen on the corner, without a picture: the frame of its left face, and its solid right side. y0 is the top of the rod."""
    m, k = (x0 + x1) / 2, (x1 - x0) / 84; top, a, b = y0 + rod, 7 * k, 9 * k; face = poly((m, top), (x0, top + a), (x0, y1 - b), (m, y1)); hole = poly((m, top + w), (x0 + w, top + a + w - 1), (x0 + w, y1 - b - w + 1), (m, y1 - w - .5))
    return join(face - hole, rect(m - 3.5, y0, m + 3.5, top + 2)), flip(face, m)
def coin(x, y, r):
    """A coin of the Society with the pyramid struck through it, as in credits."""
    return disc(x, y, r) - tri(x, y + r * .36, r * 1.07)
def cell(x, y, k):
    """The fuel cell of helium with a clean gap at every size. (x, y) is its middle."""
    r = 12.5 * k; g = max(4.2, GAP * k); d = (2 * r + g) * H; low = y + d / 2; balls = [disc(x, low - d, r), disc(x - r - g / 2, low, r), disc(x + r + g / 2, low, r)]
    def at(*p): return poly(*[(x + px * k, y + py * k) for px, py in p])
    cap = at((-25, -28), (-17, -42), (17, -42), (25, -28)); wall = at((-33, -23), (-22, -23), (-30, -11), (-30, 11), (-22, 23), (-33, 23), (-41, 10), (-41, -10)); return join(cap, turn(cap, 180, x, y), *balls), cut(join(wall, flip(wall, x)), *balls, gap=g)
