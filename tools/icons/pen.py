"""The drawing tools for the icons of the interface: flat shapes on a grid of 96 x 96, joined and cut like paper.

Every icon is two planes: the lit one, solid white, and the shaded one, white at SHADE. The game tints both with one color.
Read docs/ICONS.md before you draw. Angles are in degrees, 0 to the right and 90 up. y grows downward, as in SVG.
"""
import math
from shapely import affinity as af
from shapely.geometry import LineString, MultiPolygon, Point, Polygon, box
from shapely.ops import unary_union

GRID, EDGE = 96, 6            # the live area runs from EDGE to GRID - EDGE
GAP, LINE = 5, 6              # the smallest cut between two parts, and the thinnest line
SHADE = .45                   # the opacity of the shaded plane, and THICK the thinnest line that may lie in it
THICK = 8
H = math.sqrt(3) / 2          # height of a triangle with equal sides, for a side of 1
FINE = 48                     # steps in a quarter of a circle
NONE = Polygon()


# ---------------------------------------------------------------- shapes

def poly(*pts): return Polygon(pts).buffer(0)
def rect(x0, y0, x1, y1): return box(min(x0, x1), min(y0, y1), max(x0, x1), max(y0, y1))
def disc(x, y, r): return Point(x, y).buffer(r, FINE)
def oval(x, y, rx, ry): return af.scale(disc(x, y, 1), rx, ry, origin=(x, y))
def ring(x, y, r, w=LINE):
    """r is the outer radius, and w goes inward."""
    return disc(x, y, r) - disc(x, y, r - w)
def polar(x, y, r, deg): return x + r * math.cos(math.radians(deg)), y - r * math.sin(math.radians(deg))
def sector(x, y, r, a, b):
    """A slice of a disc from angle a counterclockwise to angle b."""
    n = max(2, int(abs(b - a) / 1.5)); return poly((x, y), *[polar(x, y, r, a + (b - a) * i / n) for i in range(n + 1)])
def arc(x, y, r, a, b, w=LINE):
    """A piece of a ring with straight cuts toward the center. r is the outer radius."""
    return sector(x, y, r, a, b) - disc(x, y, r - w)
def tri(x, y, h, down=False):
    """A triangle with equal sides. (x, y) is the middle of its base when it stands, and of its flat top when down is set. h is the height."""
    s = h / H / 2; return poly((x - s, y), (x + s, y), (x, y + h if down else y - h))
def bar(x0, y0, x1, y1, w=LINE):
    """A straight line with square ends."""
    return LineString([(x0, y0), (x1, y1)]).buffer(w / 2, cap_style="flat")
def line(pts, w=LINE, sharp=True):
    """A bent line with square ends and sharp corners."""
    return LineString(pts).buffer(w / 2, FINE, cap_style="flat", join_style="mitre" if sharp else "round", mitre_limit=6)
def curve(p, n=60):
    """The points of a chain of cubic Bezier curves: start, then two handles and an end for each."""
    out = [p[0]]
    for k in range(0, len(p) - 1, 3):
        a, b, c, d = p[k:k + 4]
        for i in range(1, n + 1):
            t = i / n; u = 1 - t; out.append(tuple(u ** 3 * a[j] + 3 * u * u * t * b[j] + 3 * u * t * t * c[j] + t ** 3 * d[j] for j in (0, 1)))
    return out
def ribbon(pts, width):
    """A line whose width changes along its way. width is a function from 0 at the start to 1 at the end."""
    total = LineString(pts).length; run = 0; left, right = [], []
    for i, (x, y) in enumerate(pts):
        a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]; dx, dy = b[0] - a[0], b[1] - a[1]; n = math.hypot(dx, dy) or 1
        if i: run += math.dist(pts[i - 1], pts[i])
        w = width(min(1, run / total)) / 2; left.append((x - dy / n * w, y + dx / n * w)); right.append((x + dy / n * w, y - dx / n * w))
    return unary_union([Polygon([left[i], left[i + 1], right[i + 1], right[i]]).buffer(.01) for i in range(len(pts) - 1)]).buffer(-.01)
def leaf(x, y, length, width, deg):
    """A laurel leaf: two arcs that meet in two points. It begins at (x, y) and points along deg."""
    c, s = length / 2, width / 2; r = (c * c + s * s) / (2 * s); body = disc(c, r - s, r) & disc(c, s - r, r); return af.translate(af.rotate(body, -deg, origin=(0, 0)), x, y)
def half(x, y, deg, right=False):
    """Everything to the left of a line through (x, y) that runs along deg, or to its right."""
    u = polar(0, 0, 1, deg); f = -400 if right else 400; v = u[1] * f, -u[0] * f; u = u[0] * 400, u[1] * 400
    return poly((x - u[0], y - u[1]), (x + u[0], y + u[1]), (x + u[0] + v[0], y + u[1] + v[1]), (x - u[0] + v[0], y - u[1] + v[1]))


# ---------------------------------------------------------------- moving and cutting

def move(s, dx, dy): return af.translate(s, dx, dy)
def turn(s, deg, x=48, y=48): return af.rotate(s, -deg, origin=(x, y))
def grow(s, k, x=48, y=48): return af.scale(s, k, k, origin=(x, y))
def flip(s, x=48): return af.scale(s, -1, 1, origin=(x, 0))
def fat(s, d=GAP): return s.buffer(d, FINE, join_style="mitre", mitre_limit=3)
def cut(s, *others, gap=GAP):
    """s without the others, and with a clean gap around them. This is how a part in front is set off from one behind."""
    for o in others: s = s - fat(o, gap)
    return s
def slit(s, x0, y0, x1, y1, w=GAP): return s - bar(x0, y0, x1, y1, w)
def join(*s): return unary_union(s)

# An icon is a pair of planes, (lit, shaded). These work with pairs.
def split(s, x, y, deg):
    """A part with two faces: what lies left of the line is lit, and the rest is in the shade."""
    h = half(x, y, deg); return s & h, s - h
def sides(s, x=48):
    """The same with an upright line. The light comes from the left."""
    return split(s, x, 0, 90)
def both(*pairs): return join(*[p[0] for p in pairs]), join(*[p[1] for p in pairs])
def mirror(pair): return tuple(join(s, flip(s)) for s in pair)


# ---------------------------------------------------------------- output

def parts(s):
    if s.is_empty: return []
    return [g for g in (s.geoms if hasattr(s, "geoms") else [s]) if g.geom_type == "Polygon" and g.area > .4]
def path(s):
    def loop(c):
        pts = list(c.coords)[:-1]; return "M" + "L".join(f"{x:.2f} {y:.2f}".replace(".00", "") for x, y in pts) + "Z"
    return "".join(loop(c) for g in parts(s.simplify(.012)) for c in (g.exterior, *g.interiors))
def svg(lit, shade=NONE):
    shade = shade - lit; body = ""
    if not shade.is_empty: body += f'<path fill-opacity="{SHADE}" d="{path(shade)}"/>'
    if not lit.is_empty: body += f'<path d="{path(lit)}"/>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 96 96"><g fill="#fff" fill-rule="evenodd">{body}</g></svg>\n'
