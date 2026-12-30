"""The Sigils that the fourteen Colors wear on the backs of their hands. The chart of the Colors in the books shows what belongs to each of them; how it is cut is ours. Written to assets/sigils."""
from pen import *

BONE = 9                       # the width of a line: a Sigil is a piece of metal or bone on a hand, and it must hold at 14 pixels
def head(x, y, deg, h=19, wide=1.0):
    """The point of an arrow, with its tip at (x, y)."""
    s = h / H / 2 * wide; return move(turn(poly((0, 0), (-h, -s), (-h, s)), deg, 0, 0), x, y)
def arrow(x0, y0, x1, y1, h=19, w=BONE, wide=1.0):
    d = math.degrees(math.atan2(y0 - y1, x1 - x0)); ex, ey = polar(x1, y1, h * .8, d + 180); return join(bar(x0, y0, ex, ey, w), head(x1, y1, d, h, wide))

def fit(lit, shade, up=0):
    """Fills the live area, whatever the angles made of it."""
    x0, y0, x1, y1 = join(lit, shade).bounds; k = (90 - 6) / max(x1 - x0, y1 - y0); return tuple(move(grow(s, k, (x0 + x1) / 2, (y0 + y1) / 2), 48 - (x0 + x1) / 2, 48 - (y0 + y1) / 2 - up) for s in (lit, shade))


def gold():
    """A disc with the pyramid in it, and on each side three feathers bent like scythes. The lowest pair lies in the shade, and so does the tail."""
    def feather(y, x1, y1, w): return ribbon(curve([(56, y), (74, y + 3), (x1 - 1, y1 + 26), (x1, y1)]), lambda t: w * (1 - t ** 2.6) + .3)
    a, b, c = feather(55, 90, 9, 14), feather(67.5, 90, 34, 13), feather(79.5, 84.5, 56, 12); core = disc(48, 60, 19.5); b = cut(b, a, gap=4.5); c = cut(c, a, b, gap=4.5); wings = cut(join(a, b), core); low = cut(c, core)
    tail = cut(poly((42, 74), (54, 74), (60, 90), (36, 90)), core, c, flip(c), gap=4.5); return fit(join(core - tri(48, 68.5, 20), wings, flip(wings)), join(tail, low, flip(low)))
def silver():
    """Three arrows that rise out of a coin, and the open hand of the market below."""
    coin = disc(48, 69, 15) & rect(0, 0, 96, 69); up = cut(join(arrow(48, 60, 48, 6, 22), arrow(48, 69, 10, 21, 21), arrow(48, 69, 86, 21, 21)), coin, gap=4.5) - disc(48, 69, 20); return join(up, coin), cut(line([(12, 61.5), (48, 84), (84, 61.5)], 11), up, coin)
def white():
    """The staff of justice, an arrow through three hoops. The front of each hoop is lit, its back lies in the shade."""
    lit = back = NONE; staff = arrow(48, 90, 48, 6, 25, 8.5)
    for y, w, h in ((41, 42, 15), (62, 31, 12), (79.5, 20, 9)):
        hoop = oval(48, y, w, h) - oval(48, y - 1.5, w - 9, h - 7.2); lit = join(lit, hoop & rect(0, y, 96, 96)); back = join(back, hoop & rect(0, 0, 96, y))
    return join(cut(staff, lit, gap=4) , lit), cut(back, staff, lit, gap=0)
def copper():
    """An hourglass on crossed lines, held by two brackets: somebody counts, and somebody checks it."""
    x = join(bar(13, 6, 83, 90, 9), bar(83, 6, 13, 90, 9)); glass = join(poly((27, 21), (69, 21), (48, 48)), poly((27, 75), (69, 75), (48, 48))); lit = join(x, glass) & rect(0, 6, 96, 90) - rect(30, 27.5, 66, 32.5)
    return lit, cut(join(arc(48, 48, 42, 132, 228, 12), arc(48, 48, 42, -48, 48, 12)), join(x, glass))
def blue():
    """The trident, bent like the bow of a ship, on its shaft with two rungs."""
    fork = join(arc(48, 38, 35.5, 180, 360, 9.5), rect(12.5, 24, 22, 38.2), rect(74, 24, 83.5, 38.2), head(17.25, 9, 90, 20), head(78.75, 9, 90, 20)); shaft = arrow(48, 90, 48, 6, 22, 9.5)
    return join(fork, shaft), cut(rect(26, 78.5, 70, 88), shaft, fork, gap=4.5)
def yellow():
    """A vessel that stands on its point, filled up to the line."""
    level = tri(48, 24.5, 35.2, True); return join(tri(48, 12, 72.7, True) - tri(48, 20, 48.7, True), level & rect(0, 36.5, 96, 96)), level & rect(0, 0, 96, 32)
def green():
    """A mast with two rungs over a ring in a ring: somebody is on the air."""
    ground = rect(0, 0, 96, 90); mast = join(rect(43.5, 6, 52.5, 48), rect(35, 6, 61, 14), rect(27, 21, 69, 29)); near = arc(48, 71, 28, -60, 240, BONE); far = join(arc(48, 71, 42, -40, 38, 9.5), arc(48, 71, 42, 142, 220, 9.5)); return join(mast, near & ground, disc(48, 75, 12.5)), far & ground
def violet():
    """A ring that sends out three arms, turning: the only Sigil that never holds still."""
    arm = ribbon(curve([(48, 40), (43, 27), (50, 14), (66, 14)]), lambda t: 11.5 - 2.5 * t); one = join(arm, head(82, 17.5, -12, 21)); return fit(join(*[turn(one, a, 48, 50) for a in (0, 120, 240)], ring(48, 50, 19, 9.6)), disc(48, 50, 5.2))
def orange():
    """A wheel with eight teeth and the nut it runs on."""
    teeth = join(*[turn(poly((37.5, 18), (41, 6), (55, 6), (58.5, 18)), a) for a in range(0, 360, 45)]); return join(ring(48, 48, 33, 11), teeth) - disc(48, 48, 22), poly(*[polar(48, 48, 14, a) for a in range(0, 360, 60)]) - disc(48, 48, 5)
def gray():
    """Horns over a ring with raised shoulders, all cut from the block."""
    eight = lambda r: poly(*[polar(48, 61, r / math.cos(math.radians(22.5)), a + 22.5) for a in range(0, 360, 45)])
    horns = join(line([(10, 5), (27, 28), (69, 28), (86, 5)], 10) & rect(0, 6, 96, 96), rect(43, 28, 53, 46)); body = join(horns, eight(19.5) - eight(10)); return body, cut((eight(29) - eight(20)) & rect(0, 46, 96, 96), eight(19.5), gap=4.5)
def brown():
    """A round plate, cut across twice."""
    b = disc(48, 48, 29); q = join(slit(slit(b, 20, 20, 76, 76, 7), 20, 76, 76, 20, 7)); lit = join(*[p for p in parts(q) if p.centroid.x < 47 or p.centroid.y < 40]); return join(ring(48, 48, 42, 8), lit), q - lit
def obsidian():
    """The black bowl, and the ice beneath it."""
    bowl = (disc(48, 26, 42) & rect(0, 16, 96, 96)) - disc(48, 1.5, 43.5); under = arc(48, 26, 55.5, 216, 324, 9); return fit(bowl, under)
def pink():
    """A gable that stays open at the bottom, and a bud in the gap."""
    full = tri(48, 88, 72.7); inner = tri(48, 78.5, 45); gable = full - inner - rect(31.5, 70, 64.5, 96); return fit(join(gable, disc(48, 78, 11.5)), cut(leaf(48, 71, 40, 19, 90), disc(48, 78, 11.5)) & grow(inner, .8, 48, 66), 2)
def red():
    """A ring, an arrow that goes down into the rock like a drill, and two rough strokes across the shaft."""
    shaft = join(rect(43.5, 6, 52.5, 34), bar(27, 16, 69, 7.5, 8), bar(27, 31, 69, 22.5, 8)) & rect(0, 6, 96, 96); lit = join(shaft, ring(48, 49, 19, BONE), tri(48, 63, 27, True), rect(43.5, 62, 52.5, 68)); return lit, cut(rect(16, 70, 80, 90), lit)


ICONS = [gold, silver, white, copper, blue, yellow, green, violet, orange, gray, brown, obsidian, pink, red]
