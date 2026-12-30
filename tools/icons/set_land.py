"""Land, worlds and power."""
from motifs import *


def land():
    """The marker of a province on the map, with the battlement on its upper edge, and the next province behind it."""
    def mark(x, y, s):
        w = s / 7; return join(poly((x - s / 2, y), (x + s / 2, y), (x, y + s * H)), *[rect(x - s / 2 + i * w, y - 9, x - s / 2 + (i + 1) * w, y + .1) for i in (0, 2, 4, 6)])
    front, back = mark(33, 43, 54), mark(60, 15, 60); return slit(front, 0, 53, 96, 53, 4.5), cut(back, front)
def map():
    """A sheet folded into three panels, with a lane that leads to a province."""
    f = lambda a, b, u, v: poly((a, u), (b, v), (b, v + 36), (a, u + 36)); one, two, three = f(6, 34, 54, 46), f(34, 62, 46, 54), f(62, 90, 54, 46)
    mark = tri(62, 6, 43, True); lane = join(*[bar(x, y, x + 10, y - 5, 7) for x, y in ((11, 80), (27, 72))]); return cut(join(one, three), mark, gap=6) - lane | mark, cut(two, mark, gap=6) - lane
def globe():
    """A world with its axis, to be turned by hand."""
    b = disc(48, 48, 34); mer = oval(48, 48, 19, 43) - oval(48, 48, 14.5, 41); l, r = sides(b - mer - rect(0, 45.75, 96, 50.25))
    pole = rect(43.5, 2.5, 52.5, 9); return tuple(turn(s, -30) for s in (join(l, pole, turn(pole, 180)), r))
def solar():
    """The edge of the Sun, and two worlds on their orbits. The farther one has a ring."""
    c = (-6, 48); f = rect(6, 6, 90, 90); sun = disc(*c, 45); a, b = disc(*polar(*c, 65, 26), 10.5), disc(*polar(*c, 82, -14), 14)
    x, y = polar(*c, 82, -14); band = turn(oval(x, y, 24, 8.5) - oval(x, y, 18, 3.5), -30, x, y); up = turn(rect(x - 40, y - 40, x + 40, y), -30, x, y); band = band - (disc(x, y, 15) & up)
    return join(sun, a, cut(b, band - up, gap=3.5), band) & f, cut(join(arc(*c, 69, -90, 90, 8), arc(*c, 86, -90, 90, 8)), a, b, band) & f
def world():
    """A world with the flag of one House on it."""
    ball = disc(48, 99, 43) & rect(0, 0, 96, 90); holes = join(disc(25, 81, 4.8), disc(47, 71, 4)); pole = rect(29, 6, 36, 60); flag = poly((41, 8), (89, 8), (78, 25), (89, 42), (41, 42)) - tri(58, 15.5, 18, True)
    l, r = split(ball - holes, 55, 0, 90); return join(flag, pole, cut(l, pole)), r
def city():
    """The spires of Agea, and the bridges between them."""
    mid = poly((35, 90), (35, 47), (40.5, 37.5), (40.5, 22), (48, 6), (55.5, 22), (55.5, 37.5), (61, 47), (61, 90)); left = poly((6, 90), (6, 62), (27, 49.9), (27, 90)); right = poly((69, 90), (69, 24), (90, 36.1), (90, 90))
    br = join(rect(27, 67, 35, 75), rect(61, 52, 69, 60)); win = join(*[rect(10.5, y, 16.5, y + 4.8) for y in (66, 75)]); a, b, c = split(mid, 48, 0, 90), split(left - win, 20, 0, 90), split(right, 77, 0, 90); lit, sh = both(a, b, c); return join(lit, br), sh
def citadel():
    """The palace of the Sovereign on its terraces, and over it the tower like a sword."""
    sword = poly((39, 47), (39, 20), (48, 5.8), (57, 20), (57, 47)); hill = poly((27, 52), (69, 52), (90, 90), (6, 90)); gate = join(disc(48, 75, 8), rect(40, 75, 56, 90)); hill = hill - gate - (rect(0, 65, 37, 70) | rect(59, 65, 96, 70))
    side = join(poly((23, 47), (23, 35), (28, 27), (33, 35), (33, 47))); side = join(side, flip(side)); return both(sides(join(sword, hill)), sides(side) if False else (NONE, side))
def claim():
    """The Morning Throne: its back is the rising sun."""
    c = (48, 48); back = join(disc(48, 35, 16) & rect(0, 0, 96, 35), rect(32, 35, 64, 55)) - tri(48, 49, 20); rays = join(*[sector(*c, 42, a - 8, a + 8) for a in (90, 121, 152, 59, 28)]) - disc(*c, 31)
    arm = join(rect(16, 50, 27, 80), rect(10, 45, 27, 54)); body = join(arm, flip(arm), rect(26, 60, 70, 70)); base = rect(6, 84, 90, 90); return join(back, body, base), cut(rays, back, body)
def market():
    """An awning in stripes over a coin."""
    lit, sh = [], []
    for i in range(5):
        a, b = 20 + 11.2 * i, 20 + 11.2 * (i + 1); c, d = 6 + 16.8 * i, 6 + 16.8 * (i + 1); (sh if i % 2 else lit).append(poly((a, 6), (b, 6), (d, 34), ((c + d) / 2, 43), (c, 34)))
    coin = disc(48, 69, 21) - tri(48, 77, 22); posts = join(rect(10, 46, 18, 90), rect(78, 46, 86, 90)); return join(*lit, coin), join(*sh, posts)
def gantry():
    """The gate of a dock. Its left leg is lit."""
    a = join(poly((14, 6), (49, 6), (49, 18), (6, 18), (6, 12)), rect(9, 18, 19, 82), rect(6, 81, 23, 90)); return sides(join(a, flip(a)))
def dock():
    """The gate of the docks of Phobos, and a ship on its way out."""
    s = poly((48, 24), (57, 46), (57, 57), (68, 68), (68, 83), (58, 83), (55, 90), (41, 90), (38, 83), (28, 83), (28, 68), (39, 57), (39, 46)); return both(sides(s), gantry())
def dock_toll():
    """The same dock, and the coin it costs."""
    return both((disc(48, 57, 20.5) - tri(48, 65, 22), NONE), gantry())
def dock_closed():
    """The same dock with a striped barrier in front of it. The ship behind it has to wait."""
    s = poly((48, 24), (57, 46), (57, 57), (68, 68), (68, 83), (58, 83), (55, 90), (41, 90), (38, 83), (28, 83), (28, 68), (39, 57), (39, 46)); beam = rect(6, 48, 90, 66)
    stripes = beam
    for x in (18, 42, 66): stripes = stripes - poly((x, 66), (x + 8, 66), (x + 8 + 18 / math.sqrt(3), 48), (x + 18 / math.sqrt(3), 48))
    l, r = gantry(); return join(cut(l, beam), stripes), cut(join(r, s), beam)
def port():
    """A shuttle that leaves the pad of a city."""
    hull = poly((48, 6), (62, 28), (62, 57), (34, 57), (34, 28)); wing = poly((29, 36), (29, 57), (6, 68), (6, 58)); l, r = sides(hull - rect(40, 25, 56, 31)); fire = join(poly((34, 62), (46, 62), (40, 78)), poly((50, 62), (62, 62), (56, 78))); return join(l, wing, rect(12, 82, 84, 90)), join(r, flip(wing), fire)
def station():
    """A station in space, tilted, between its two pairs of panels."""
    hull = poly((-12, -30), (12, -30), (15, -18), (15, 24), (-15, 24), (-15, -18)) - rect(-20, -14, 20, -8.5); mast = join(rect(-3.5, -46, 3.5, -30), poly((-18, 29), (18, 29), (9, 42), (-9, 42))); pane = lambda x: join(rect(x, -21, x + 13, 23), rect(x + 18, -21, x + 31, 23), rect(x + 12, -3, x + 19, 5))
    l, r = split(hull, 0, 0, 90); a, b = join(pane(-55), rect(-25, -3, -15, 5)), join(pane(24), rect(15, -3, 25, 5)); return fit(place((join(l, mast, a), join(r, b)), 48, 48, 60))
def lane():
    """Two worlds, and the way from one to the other."""
    a, b = (24, 72), (77, 19); l, r = split(disc(*a, 18), 27, 0, 90); s = disc(*b, 13); u = polar(0, 0, 1, 45); arrows = []
    for d in (41, 58): x, y = a[0] + u[0] * d, a[1] + u[1] * d; arrows.append(place((poly((0, 0), (15, 14), (15, 24), (0, 10), (-15, 24), (-15, 14)), NONE), x, y, 45)[0])
    return join(l, *arrows), join(r, s)
def minor():
    """The villa of a minor House."""
    roof = poly((48, 6), (90, 30.2), (6, 30.2)) - tri(48, 14.5, 13, True); cols = both(*[split(rect(x, 41, x + 16, 75), x + 8, 0, 90) for x in (9, 71)]); door = join(disc(48, 58, 13) & rect(0, 0, 96, 58), rect(35, 58, 61, 75)); arch = door - join(disc(48, 58, 6.5), rect(41.5, 58, 54.5, 76))
    return both((join(roof, rect(9, 35, 87, 41), rect(6, 80, 90, 90), arch), NONE), cols)
def court():
    """The noble rose."""
    left = poly(*curve([(56, 62), (26, 64), (10, 42), (18, 16), (26, 20), (32, 40), (62, 48), (62, 54), (60, 59), (56, 62)])); right = poly(*curve([(50, 63), (78, 63), (90, 40), (79, 15), (68, 20), (60, 30), (50, 40)])); ball = disc(48, 26, 20)
    core = cut(ball - ribbon(curve([(35, 33), (37, 19), (55, 13), (58, 26), (59, 35), (47, 35), (47, 27)]), lambda t: 4.5), left); stem = rect(45, 60, 51, 90)
    return join(left, core, cut(stem, left, right), leaf(44, 87, 35, 15, 160)), join(cut(right, left.convex_hull, ball), leaf(52, 87, 35, 15, 20))
def praetorian():
    """The shield of the Praetorians between two lances, with the crescent of Luna on it. A serpent's head was tried first: at 20 pixels it was the skull of fear."""
    sh = poly((48, 6), (74, 15), (74, 62), (48, 90), (22, 62), (22, 15)); moon = turn(disc(48, 42, 18) - disc(48, 35, 14.5), 30, 48, 42); lance = join(poly((11.5, 10), (17, 26), (11.5, 36), (6, 26)), rect(8.5, 30, 14.5, 90))
    l, r = sides(sh - moon); return join(l, lance), join(r, flip(lance))
def scepter():
    """The Dawn Scepter: a rising sun with the sign of the Society, and in the sign the withered heart of a warlord."""
    d = 48; o = x, y = (62, 34); up = lambda s: move(turn(s, d - 90, 0, 0), *o); star = poly(*[polar(*o, 28 if i % 2 else 20, d + 180 + 18 * i) for i in range(20)]); heart = join(disc(x - 3, y - .6, 3.6), disc(x + 3, y - .6, 3.6), poly((x - 6.3, y + 1.1), (x + 6.3, y + 1.1), (x, y + 8.2)))
    rod = join(rect(-4.5, 24, 4.5, 66), poly((-12, 24), (12, 24), (4.5, 37), (-4.5, 37)), rect(-9.5, 47, 9.5, 53.5), disc(0, 65, 7.8)); return join(star - tri(x, y + 8.6, 26), cut(up(rod), star, gap=4.5)), heart


ICONS = [land, map, globe, solar, world, city, citadel, claim, market, dock, dock_toll, dock_closed, port, station, lane, minor, court, praetorian, scepter]
