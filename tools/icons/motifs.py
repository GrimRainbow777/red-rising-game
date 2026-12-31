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
def slingblade(k=1, r=23, w=18):
    """The slingBlade of the mines, a question mark of a sword with a belly like a half moon. It stands on its pommel at (0, 0) and points up, with its hook to the left. Move it with place."""
    pts = [(0, -26)] + [polar(-r, -34, r, a) for a in range(0, 194, 4)]
    blade = ribbon(pts, lambda t: 9 + (w - 9) * math.sin(math.pi / 2 * min(1, t / .42)) if t < .42 else w * max(0, 1 - max(0, (t - .42) / .58) ** 1.6)); s = join(rect(-4, -20, 4, 0), rect(-9, -26, 9, -20), blade)
    return af.scale(s, k, k, origin=(0, 0)), NONE
def warship(fire=22):
    """A torchShip from above, 68 long, with its bow at (0, 0). It points up. Its fire is as long as you ask for. Move it with place."""
    hull = poly((0, 0), (13, 30), (13, 35), (19, 38), (19, 49), (25, 52), (25, 68), (7, 68), (7, 62), (-7, 62), (-7, 68), (-25, 68), (-25, 52), (-19, 49), (-19, 38), (-13, 35), (-13, 30))
    for k in (-1, 1): hull = hull - bar(8 * k, 33, 13.3 * k, 58, 4.5)
    l, r = split(hull, 0, 0, 90); return l, join(r, *[poly((x - 7.5, 73), (x + 7.5, 73), (x, 73 + fire)) for x in (-16, 16)], poly((-5, 66), (5, 66), (0, 66 + fire * .8))) if fire else r
def fit(pair):
    """Moves and scales a pair of planes until it fills the live area."""
    x0, y0, x1, y1 = join(*pair).bounds; k = (GRID - 2 * EDGE) / max(x1 - x0, y1 - y0); return tuple(af.translate(af.scale(s, k, k, origin=((x0 + x1) / 2, (y0 + y1) / 2)), 48 - (x0 + x1) / 2, 48 - (y0 + y1) / 2) for s in pair)
def holocan(x0, y0, x1, y1, w=7, rod=8):
    """The holoCan on its rod, seen on the corner, without a picture: the frame of its left face, and its solid right side. y0 is the top of the rod."""
    m, k = (x0 + x1) / 2, (x1 - x0) / 84; top, a, b = y0 + rod, 7 * k, 9 * k; face = poly((m, top), (x0, top + a), (x0, y1 - b), (m, y1)); hole = poly((m, top + w), (x0 + w, top + a + w - 1), (x0 + w, y1 - b - w + 1), (m, y1 - w - .5))
    return join(face - hole, rect(m - 3.5, y0, m + 3.5, top + 2)), flip(face, m)
def coin(x, y, r):
    """A coin of the Society with the pyramid struck through it, as in credits."""
    return disc(x, y, r) - tri(x, y + r * .36, r * 1.07)
def triad(x, y, r, g=GAP):
    """The core of helium-3 on its own: three balls. (x, y) is the middle of the upper one."""
    d = 2 * r + g; return join(disc(x, y, r), disc(x - d / 2, y + d * H, r), disc(x + d / 2, y + d * H, r))
def trade(k=26):
    """The arrow of the two icons of trade, from the thing that goes, above on the left, to the one that comes, below on the right."""
    return join(arc(55, 32, k, 12, 90, 9), poly((64, 26), (89, 26), (76.5, 38.5)))
def halves(pts, width, at=0):
    """A ribbon with two faces, divided along its way: what lies on its left as it runs, and what lies on its right."""
    n = len(pts); out = []
    for s in (1, -1):
        def off(i):
            a, b = pts[max(0, i - 1)], pts[min(n - 1, i + 1)]; dx, dy = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dy) or 1; w = width(i / (n - 1)) / 2; return [(pts[i][0] + dy / l * w * k, pts[i][1] - dx / l * w * k) for k in (at, s)]
        out.append(unary_union([poly(*off(i), *off(i + 1)[::-1]).buffer(.02) for i in range(n - 1)]))
    return out
