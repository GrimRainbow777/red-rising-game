"""The first sixteen icons. They set the hand for all others."""
from motifs import *


def credits():
    """Two coins of the Society, with the pyramid struck through them."""
    front = disc(35, 57, 29); hole = tri(35, 67.5, 31); back = cut(disc(61, 38, 29), front) - ring(61, 38, 22, 4.5)
    return front - hole, back | (hole & half(35, 0, 90, right=True))
def helium():
    """A fuel cell with the core of helium-3 in it: three balls, two protons and a neutron."""
    r = 12; g = GAP; d = (2 * r + g) * H; y = 48 + d / 2; a, b, c = disc(48, y - d, r), disc(48 - r - g / 2, y, r), disc(48 + r + g / 2, y, r)
    cap = poly((23, 20), (31, 6), (65, 6), (73, 20)); wall = poly((15, 25), (26, 25), (18, 37), (18, 59), (26, 71), (15, 71), (7, 58), (7, 38))
    return join(cap, turn(cap, 180), a, b, c), join(wall, flip(wall))
def influence():
    """The signet ring of a House. The Institute gives its own out in iron."""
    band = disc(48, 60, 31) - disc(48, 63, 20); plate = poly((23, 8), (73, 8), (73, 20), (61, 35), (35, 35), (23, 20)); sign = tri(48, 13, 16, True); b = cut(band, plate); l, r = sides(b)
    return tuple(move(turn(grow(s, .95), -30), -1.5, 3) for s in (l | (plate - sign), r))
def standing():
    """The laurel."""
    leaves = []
    for a in (-59, -28, 3, 34, 63): x, y = polar(48, 49, 28, a); t = a + 90 - (26 if a < 60 else 12); leaves.append(split(leaf(x, y, 23, 13.5, t), x, y, t))
    lit, shade = both(*leaves); stem = line([(41, 89.5), polar(48, 49, 32, -62)], LINE); return mirror((join(lit, stem), shade))
def command():
    """The pyramid of the Society, cut into ranks. Orders go down."""
    k = 1 / math.sqrt(3); s = tri(48, 85, 75)
    for y in (38, 60): s = s - line([(-12, y + 60 * k), (48, y), (108, y + 60 * k)], GAP)
    return sides(s)
def legion():
    """The closed helmet of a Gray."""
    shell = join(disc(48, 40, 34) & rect(0, 0, 96, 40), rect(14, 40, 82, 60), poly((14, 60), (82, 60), (64.7, 90), (31.3, 90))); slot = poly((22, 42), (74, 42), (74, 48), (67, 52), (53, 52), (53, 96), (43, 96), (43, 52), (29, 52), (22, 48))
    ear = poly((0, 57), (24, 57), (27, 62.2), (0, 62.2)); return sides(shell - slot - ear - flip(ear))
def fort():
    """A keep under a pulseShield."""
    dome = join(arc(48, 50, 42, 0, 180, 7), rect(6, 50, 13, 77), rect(83, 50, 90, 77))
    for a in (60, 120): dome = dome - bar(48, 50, *polar(48, 50, 50, a), GAP)
    keep = join(poly((27, 42), (69, 42), (76, 77), (20, 77)), *[rect(x, 32, x + 8.5, 44) for x in (27, 43.75, 60.5)]) - tri(48, 78, 24); return join(keep, rect(6, 82, 90, 90)), dome
def mine():
    """The clawDrill: a metal hand that gnaws at the rock."""
    body = poly((32, 6), (64, 6), (72, 18), (72, 29), (24, 29), (24, 18)); cone = poly((33, 34), (63, 34), (48, 90)); drill = cone
    for y in (46, 59, 71): drill = slit(drill, 20, y + 8, 76, y - 8, 4.5)
    claw = cut(poly((19, 14), (19, 34), (17, 40), (17, 55), (34, 82), (13, 70), (6, 56), (6, 32)), cone); l, r = sides(drill); return join(body, claw, l), join(flip(claw), r)
def attack():
    """A razor through the land of a House."""
    blade = poly((39.5, 27), (56.5, 27), (56.5, 75), (48, 90), (39.5, 75)); hilt = join(rect(30, 16, 66, 22), rect(43, 6, 53, 17)); land = cut(tri(48, 19, 71, True), blade, hilt)
    l, r = both(sides(blade), sides(land)); return join(hilt, l), r
def rain():
    """StarShells on their way down."""
    return both(shell(27, 90, 1.45, 30), shell(15, 56, 1, 20), shell(65, 84, 1, 22))
def duel():
    """A razor that is stiff against a razor that is a whip."""
    lit, shade = place(razor(106, 13, 20, 27), 85, 9, 47); hilt = place((join(rect(-13, 0, 13, 6), rect(-4.5, 6, 4.5, 20)), NONE), 72.5, 73, 133)[0]
    whip = ribbon(curve([(71, 72), (60, 62), (50, 52), (40, 42), (30, 32), (24, 39), (15, 33), (4, 25), (8, 9), (24, 9), (40, 9), (44, 26), (30, 28)]), lambda t: max(.3, 11.5 * (1 - t) ** .75)); b = lit | shade
    return join(lit, cut(whip, b), cut(hilt, b)), shade
def circle():
    """Three people you rule through."""
    floor = rect(0, 0, 96, 90); a = person(48, 6, 1) & floor; l, r = person(25.5, 21, .82), person(70.5, 21, .82); return a, cut(join(l, r) & floor, a)
def rivals():
    """The standards of two Houses."""
    front, back = standard(30, 14), standard(66, 0); return front - tri(30, 48, 21, True), cut(back, front)
def reform():
    """A law of the Society on an open scroll."""
    sheet = rect(20, 21, 76, 75) - tri(43, 50, 24) - rect(29, 55, 57, 60) - rect(29, 65, 48, 70); return split(join(sheet, rect(10, 6, 86, 16), rect(10, 80, 86, 90)), 62, 0, 90)
def hc():
    """The holoCan that hangs over every common, with the pyramid in it."""
    o = poly((48, 15), (90, 25), (90, 73), (48, 90), (6, 73), (6, 25)); i = poly((48, 23.5), (82, 31.6), (82, 67.4), (48, 81), (14, 67.4), (14, 31.6)); return both(sides(o - i), sides(tri(48, 72, 40)), (rect(44.5, 6, 51.5, 16), NONE))
def endturn():
    """An hourglass of two pyramids, between the wings of the Society."""
    top = tri(48, 6, 39, True); level = rect(0, 0, 96, 19); wings = []
    for y, x in ((6, 6), (17, 12), (28, 18)): a = 20.5 + (y - 6) / math.sqrt(3); wings.append(poly((x, y), (a, y), (a + 6 / math.sqrt(3), y + 6), (x, y + 6)))
    w = join(*wings); return join(tri(48, 90, 39), top - level, w, flip(w)), top & level


ICONS = [credits, helium, influence, standing, command, legion, fort, mine, attack, rain, duel, circle, rivals, reform, hc, endturn]
