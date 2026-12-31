"""The HC, trade, and what happens in the mines."""
from motifs import *


def hc_society():
    """The sign of the Society: the pyramid, a bar along each of its three faces, and a circle around all of it."""
    core = tri(48, 68.5, 61.5); bars = join(*[turn(rect(-9, 68.5, 105, 76.5), a) for a in (0, 120, 240)]) & disc(48, 48, 35.5); return join(ring(48, 48, 42, 7), tri(48, 63.5, 46.5)), bars - core
def hc_legions():
    """The eagle that the legions carry in front of them, its wings raised, and the sign of a House below."""
    def wing(y, x1, y1, x2, y2, w): return line([(48, y), (x1, y1), (x2, y2)], w)
    staff = join(rect(44, 28, 52, 74), poly((48, 6), (56, 19), (48, 33), (40, 19))); feathers = [wing(43, 70, 34, 87, 6, 9), wing(56, 66, 49, 80, 27, 8.5), wing(69, 62, 64, 72, 48, 8)]; r = join(*feathers) & rect(48, 6, 90, 90)
    foot = tri(48, 77, 13, True); return join(cut(join(staff, flip(r), feathers[0] & rect(48, 6, 90, 90)), foot, gap=0), foot), r
def hc_circuit():
    """The white circle of the Bleeding Place, and two razors that lie over it, dark on the white."""
    a = join(*place(razor(118, 11.5, 23, 31), 90, 6, 45)); b = join(a, flip(a)) & rect(6, 6, 90, 90); floor = disc(48, 48, 30); return join(floor - fat(b, 1.2), b - disc(48, 48, 34)), NONE
def hc_net():
    """The sign of the Society as the holoNet wears it: cut to pieces, and crossed out."""
    sign = hc_society()[0]; bands = join(*[move(sign & rect(-10, y, 106, y + h), d, 0) for y, h, d in ((6, 30, 5), (36, 25, -5), (61, 29, 4))]); slash = bar(8, 86, 88, 10, 9); return cut(bands & rect(6, 6, 90, 90), slash) | (slash & rect(6, 6, 90, 90)), NONE
def live():
    """Live pictures: they go out to both sides."""
    near, far = [join(arc(48, 48, r, -58, 58, w), arc(48, 48, r, 122, 238, w)) for r, w in ((30, 7.5), (42, 8))]; return join(turn(tri(48, 57.6, 29.5), 270), near), far
def archive():
    """Pictures of earlier turns, one behind the other, and the way back."""
    front = rect(6, 38, 90, 90) - rect(14, 46, 82, 82); return join(front, turn(tri(48, 74, 29), 90, 48, 64)), join(rect(16, 22, 80, 33), rect(26, 6, 70, 17))
def screens():
    """Two screens above a street, and the people who have to look at them."""
    l = poly((8, 10), (44, 6), (44, 58), (8, 54)) - tri(26, 43, 23); crowd = [join(disc(x, 71, 8.5), poly((x - 12, 90), (x - 7.5, 82), (x + 7.5, 82), (x + 12, 90))) for x in (20, 48, 76)]; return join(l, *crowd), flip(l)
def screens_buy():
    """The holoCan, and the coin that it costs."""
    lit, shade = holocan(6, 6, 76, 76, 8); c = disc(66, 66, 24); return cut(lit, c) | coin(66, 66, 24), cut(shade, c)
def screens_bend():
    """The holoCan and a silver stylus that writes tonight's story."""
    lit, shade = holocan(6, 6, 82, 90, 8); pen = place((poly((0, 0), (10, 20), (10, 26), (-10, 26), (-10, 20)) - rect(-2.25, 11, 2.25, 40), rect(-10, 31, 10, 66)), 48, 84, 240); b = pen[0] | pen[1]
    return cut(lit, b) | b, cut(shade, b) & rect(0, 0, 77, 96)
def screens_black():
    """The holoCan, struck out."""
    lit, shade = holocan(10, 6, 86, 90, 8); s = bar(0, 82, 96, 14, 9) & rect(6, 0, 90, 96); return cut(lit, s) | s, cut(shade, s)
def signal():
    """The mast of somebody who has no right to send. Its waves are jagged."""
    legs = join(line([(24, 90), (48, 42), (72, 90)], 9) & rect(0, 0, 96, 90), rect(32, 69, 64, 76)); ball = disc(48, 28, 9.5); near, far = line([(61, 12), (72, 28), (61, 44)], 7), line([(74, 7), (86.5, 28), (74, 49)], 8)
    return join(cut(legs, ball), ball, near, flip(near)), join(far, flip(far)) & rect(6, 6, 90, 96)
def letter():
    """A letter with the seal of a House on two ribbons."""
    seal = disc(48, 50, 15.5); flap = poly((6, 10), (90, 10), (48, 52)); tail = poly((40, 60), (51, 60), (45, 86), (39, 79), (31, 82)); tails = join(tail, flip(tail)); tails = cut(tails, seal, gap=4); low = cut(rect(6, 10, 90, 72), flap, seal, tails); return join(cut(flap, seal), seal - tri(48, 44, 15, True), tails), low
def sell():
    """Helium-3 goes, a coin comes. In both icons of trade the thing that you get lies in front and is twice as large."""
    c = disc(61, 61, 29); arrow = join(arc(50, 38, 32, 18, 88, 9)); return coin(61, 61, 29) | cut(trade(), c, gap=4), cut(triad(24.4, 14.6, 8.5, 3), c)
def buy():
    """A coin goes, helium-3 comes."""
    t = triad(55, 43.5, 15.6, 4); return t | cut(trade(), t, gap=4), cut(coin(22, 25, 16), t)
def quota():
    """A drill beside a rule: so deep, and not a foot less."""
    rule = rect(6, 6, 30, 90)
    for i, y in enumerate(range(16, 84, 12)): rule = rule - rect(23 if i % 2 else 17, y, 40, y + 5)
    cone = poly((37, 6), (90, 6), (63.5, 90)); lit, shade = sides(cone, 63.5)
    for y in (22, 41, 60): lit, shade = slit(lit, 20, y + 14, 107, y - 14), slit(shade, 20, y + 14, 107, y - 14)
    return join(rule, lit), shade
def cruelty():
    """A back with the marks of the lash."""
    body = join(disc(27, 60, 21), disc(69, 60, 21), rect(27, 39, 69, 60), rect(6, 60, 90, 90)); head = disc(48, 25, 19); body = cut(body, head)
    for y in (57, 70, 83): body = body - turn(leaf(17, y, 62, 7.5, 0), 20, 48, y)
    return sides(join(head, body))
def plague():
    """A germ that carries the mark of the Society."""
    body = disc(48, 48, 25) - tri(48, 57, 27); spikes = join(*[turn(join(rect(70, 44, 86, 52), rect(83, 37, 90, 59)), a) for a in range(0, 360, 60)]); return sides(join(body, spikes))
def vipers():
    """A pitviper that rears up, with its fangs out."""
    top = join(poly((60, 9), (44, 6), (26, 7), (9, 18), (6, 28), (46, 28), (60, 26)), poly((9, 26), (18, 26), (11, 43)), poly((22, 26), (31, 26), (25, 40))); jaw = poly((50, 24), (54, 33), (40, 50), (32, 45), (44, 28)); eye = poly((26, 16), (37, 12), (37, 19))
    way = curve([(57, 17), (72, 17), (80, 27), (80, 38), (80, 60), (16, 52), (16, 70), (16, 88), (56, 82), (90, 84)]); back, belly = halves(way, lambda t: 17 if t < .55 else 17 - 15.5 * (t - .55) / .45, -.15); return join(top - eye, jaw, back), belly
def gas():
    """What comes out of the pipe in the wall of a shaft."""
    pipe = join(rect(6, 27, 20, 59), rect(25, 19, 35, 67)); cloud = join(disc(50, 43, 10), disc(64, 29, 16), disc(76, 46, 14), disc(60, 58, 15), disc(77, 71, 12), disc(57, 78, 11.5), rect(50, 34, 75, 74)) & rect(0, 6, 90, 90); belly = cloud - join(disc(48, 37, 13), disc(60, 24, 18), disc(70, 38, 15), disc(54, 50, 17), disc(70, 61, 13), disc(52, 71, 11), rect(50, 30, 64, 60))
    return join(cut(cloud - belly, pipe), pipe), cut(belly, pipe)


ICONS = [hc_society, hc_legions, hc_circuit, hc_net, live, archive, screens, screens_buy, screens_bend, screens_black, signal, letter, sell, buy, quota, cruelty, plague, vipers, gas]
