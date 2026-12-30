"""Set 4: people, the Colors and what a House does to them."""
from motifs import *


def heart(x, y, h):
    """A heart whose point has 60 degrees, so that the sign of a House lies in it with parallel sides. (x, y) is the point, h the height."""
    r = h / 4.65; a = .95 * r; cy = y - 2 * r - math.sqrt(3) * a; t = a + r * H
    return join(disc(x - a, cy, r), disc(x + a, cy, r), poly((x, y), (x + t, cy + r / 2), (x + a, cy), (x - a, cy), (x - t, cy + r / 2)))
def goblet():
    """The cup of a feast, standing on (0, 0), 84 high."""
    bowl = join(rect(-29, -84, 29, -62), disc(0, -62, 29) & rect(-40, -62, 40, 0)); foot = join(rect(-4.5, -36, 4.5, -8), poly((-10, -8), (10, -8), (24, 0), (-24, 0)), poly((-10, -27), (10, -27), (10, -21), (-10, -21)))
    return bowl, foot


def loyalty():
    """A heart that carries the sign of a House."""
    return sides(heart(48, 90, 84) - tri(48, 28, 30, True))
def fear():
    """A skull with a jaw of straight cuts."""
    top = join(disc(48, 41, 35) & rect(0, 0, 96, 56), poly((13.6, 48), (82.4, 48), (76, 66), (66, 66), (66, 73), (30, 73), (30, 66), (20, 66)))
    eye = poly((21, 41), (41, 47), (41, 56), (35, 60), (25, 60), (21, 54)); jaw = poly((30, 78), (66, 78), (61, 90), (35, 90))
    s = join(top, jaw) - eye - flip(eye) - tri(48, 66, 9)
    for x in (39, 48, 57): s = s - rect(x - 2, 69, x + 2, 96)
    return split(s, 63, 0, 90)
def favor():
    """An open hand that offers its heart."""
    hand = poly((70, 60), (70, 88), (38, 88), (6, 69.5), (9.5, 63.4), (34, 77.5), (50, 77.5), (50, 72), (32, 72), (26, 61.6), (30, 60)); h = heart(42, 55, 49)
    l, r = sides(h, 42); return join(hand, l), join(r, rect(75, 56, 90, 90))
def intimidate():
    """A thumper held up. Its head crackles."""
    rod = join(rect(-9, 0, 9, 7), rect(-9, 12, 9, 34), rect(-5, 7, 5, 88)); fist = poly((-13, 52), (9, 52), (14, 57), (14, 78), (-13, 78)); arm = rect(19, 54, 50, 76)
    for y in (58.7, 65, 71.3): fist = fist - rect(-14, y - 1.8, 4, y + 1.8)
    lit = join(cut(rod, fist), fist); s = tuple(af.translate(af.rotate(g, 30, origin=(0, 0)), 68, 8) for g in (lit, arm))
    z = line([(20, 50), (30, 36), (24, 28), (38, 10)], 7); z2 = line([(74, 58), (84, 46), (76, 38), (89, 22)], 7); return s[0], join(s[1], z, z2) & rect(6, 6, 90, 90)
def crackdown():
    """The gauntlet of a Gray comes down."""
    cuff = poly((24, 6), (72, 6), (65, 23), (31, 23)); back = poly((30, 28), (66, 28), (76, 44), (20, 44)); fingers = join(*[poly((x, 49), (x + 10.25, 49), (x + 10.25, 64), (x + 7, 69), (x + 3.2, 69), (x, 64)) for x in (20, 35.25, 50.5, 65.75)])
    l, r = sides(join(cuff, back, fingers)); lines = join(rect(44, 74, 52, 90), bar(30, 75, 21.4, 90, 8), bar(66, 75, 74.6, 90, 8)); return l, join(r, lines)
def relief():
    """A crate of the Laurel with an ear of wheat growing out of it."""
    box = rect(12, 55, 84, 90) - tri(36, 84, 21); lid = rect(6, 47, 90, 55); ear = [leaf(48, 25, 19, 11, 90)]
    for y in (32, 44): ear += [leaf(46, y + 3, 21, 10, 130), leaf(50, y + 3, 21, 10, 50)]
    l, r = split(join(box, lid), 60, 0, 90); return join(l, cut(join(*ear), lid, gap=0)), r
def informants():
    """An eye whose pupil is the pyramid."""
    def lens(d): r = 52 + d; return disc(48, 90, r) & rect(0, 0, 96, 74 + d)
    out = disc(48, 82, 50) & rect(0, 0, 96, 78); hole = disc(48, 82, 42) & rect(0, 0, 96, 71); iris = disc(48, 58, 17) - tri(48, 65, 18)
    brow = arc(48, 82, 66, 45, 135, 8); return join(out - hole, iris), brow
def cunning():
    """The horse of a bloodchess set."""
    head = poly((52, 6), (55, 18), (68, 26), (76, 44), (76, 72), (26, 72), (28, 62), (44, 48), (30, 52), (22, 62), (12, 58), (10, 48), (28, 24), (44, 16)); eye = poly((32, 31), (42, 28), (38, 36))
    l, r = split(head - eye, 56, 18, 108); base = rect(18, 78, 78, 90); bl, br = split(base, 60, 0, 90); return join(l, bl), join(r, br)
def lead():
    """The baton of an Imperator in a raised hand."""
    rod = join(tri(48, 24, 18), rect(43.5, 29, 52.5, 90)); wings = []
    for y, x in ((14, 6), (25, 12), (36, 18)): wings.append(poly((x, y), (38.5, y), (38.5, y + 6.5), (x + 4, y + 6.5)))
    fist = poly((33, 57), (63, 57), (66, 62), (66, 78), (60, 90), (36, 90), (33, 82)); 
    for y in (64.5, 72.5): fist = fist - rect(30, y - 2, 57, y + 2)
    w = join(*wings); return join(cut(rod, fist), w, fist), flip(w)
def imperator():
    """The helmet of an Imperator, with a crest across it like a fan of five blades."""
    dome = join(disc(48, 64, 20) & rect(0, 0, 96, 64), poly((28, 64), (68, 64), (68, 76), (60, 90), (36, 90), (28, 76))); slot = poly((32, 65), (45, 69), (45, 96), (51, 96), (51, 69), (64, 65), (64, 72), (56, 75), (56, 96), (40, 96), (40, 75), (32, 72))
    slot = join(poly((32, 65), (64, 65), (64, 71), (56, 74), (51, 74), (51, 96), (45, 96), (45, 74), (40, 74), (32, 71)))
    blades = [af.rotate(poly((48 - 4, 38), (48 - 9.5, 14), (48, 6), (48 + 9.5, 14), (48 + 4, 38)), a, origin=(48, 62)) for a in (-68, -34, 0, 34, 68)]
    return sides(join(dome - slot, *[cut(b, dome) for b in blades]))
def politico():
    """A puppet and the cross it hangs from."""
    p = person(48, 38, .65); arms = join(line([(40, 60), (22, 56), (16, 44)], 7), line([(56, 60), (74, 56), (80, 44)], 7)); strings = join(rect(13, 17, 18, 40), rect(78, 17, 83, 40), rect(45.5, 14, 50.5, 33))
    return join(rect(6, 6, 90, 14), p, arms), strings
def heir():
    """A circlet with a razor for its middle point."""
    band = rect(12, 72, 84, 90) - tri(48, 75, 12, True); side = poly((12, 67), (12, 30), (38, 58), (38, 67)); blade = poly((42, 67), (42, 18), (48, 6), (54, 18), (54, 67)); l, r = split(blade, 48, 0, 90); return join(band, side, flip(side), l), r
def lancer():
    """A young Gold with the lance and the pennon."""
    lance = join(leaf(18, 28, 22, 12, 90), rect(15, 26, 21, 90)); pen = poly((26, 14), (84, 14), (72, 24), (84, 34), (26, 34)); p = person(58, 38, .65); return join(lance, p), pen
def appoint():
    """Somebody is raised to an office."""
    steps = join(rect(6, 80, 90, 90), rect(18, 69, 78, 76), rect(30, 58, 66, 65)); l, r = split(steps, 62, 0, 90); p = person(48, 6, .59); return join(l, p), r
def reward():
    """The goblet of a feast with the sign of a House cut into it."""
    bowl, foot = (move(s, 48, 90) for s in goblet()); return split(join(bowl - tri(48, 14, 25, True), foot), 60, 0, 90)
def bribe():
    """Somebody whose head is a coin."""
    coin = disc(48, 30, 24); hole = tri(48, 40, 25); body = cut(move(grow(person(48, 0, 1.15), 1), 0, -2) & rect(0, 25, 96, 90), coin); return join(coin - hole, body), hole & half(48, 0, 90, right=True)
def betray():
    """A dagger between the shoulders."""
    body = join(disc(0, 47, 21) & rect(-30, 20, 30, 47), poly((-21, 47), (21, 47), (26, 80), (-26, 80))); p = join(disc(42, 18, 12), af.translate(af.scale(body, 1.1, 1.05, origin=(0, 0)), 42, 6))
    l, r = place(razor(58, 12, 17, 26), 38, 66, 210); d = l | r; return join(cut(p, d), l), r
def cage(x=48, k=1):
    dome = lambda rx, w: join((oval(x, 50, rx, 36) - oval(x, 50, rx - w, 36 - w)) & rect(0, 0, 96, 50), rect(x - rx, 50, x - rx + w, 82), rect(x + rx - w, 50, x + rx, 82))
    return join(dome(40, 7), dome(21, 6), rect(x - 42, 82, x + 42, 90), ring(x, 11, 7, 5) if 0 else rect(x - 4, 6, x + 4, 16))
def guest():
    """A guest in a golden cage."""
    p = person(48, 30, .6); return p, cut(cage(), p)
def guest_home():
    """The cage is open and the guest goes home."""
    c = cage() - rect(52, 20, 96, 81); p = person(68, 26, .7); return p, cut(c, p)
def guest_dead():
    """The same goblet, tipped over."""
    bowl, foot = goblet(); c = join(bowl - tri(0, -76, 25, True), foot); l, r = c & half(0, 0, 90), c - half(0, 0, 90)
    return tuple(af.translate(af.rotate(s, -115, origin=(0, -42)), 40, 82) for s in (l, r))
def oath():
    """Somebody kneels and swears on a razor."""
    head = disc(60, 18, 12); torso = poly((50, 34), (68, 34), (78, 44), (76, 72), (50, 72)); leg = poly((76, 60), (42, 60), (34, 68), (34, 90), (46, 90), (46, 74), (76, 74)); back = poly((52, 79), (76, 79), (90, 90), (52, 90)); arm = line([(60, 45), (24, 38)], 9)
    l, r = place(razor(84, 11, 20, 26), 19, 90, 270); d = l | r; return join(head, cut(join(torso, leg, arm), d), l), join(cut(back, leg, gap=0), r)
def cause():
    """The white glove, thrown."""
    cuff = poly((24, 2), (72, 2), (66, 22), (30, 22)); palm = poly((30, 27), (66, 27), (70, 58), (28, 58)); f = join(*[poly((x, 58), (x + 7.5, 58), (x + 7.5, y - 4), (x, y)) for x, y in ((28, 84), (39.5, 92), (51, 92), (62.5, 82))]); thumb = poly((25, 32), (25, 48), (14, 66), (6, 60), (16, 36))
    l, r = split(turn(join(palm, f, thumb), 24), 62, 0, 90); return join(l, turn(cuff, 24)), r
def grudge():
    """A tally cut with a razor: somebody keeps count."""
    bars = join(*[rect(x - 4.5, 12, x + 4.5, 84) for x in (18, 38, 58, 78)]); l, r = place(razor(104, 13, 20, 27), 88, 12, 40); return join(l, cut(bars, l | r)), r


ICONS = [loyalty, fear, favor, intimidate, crackdown, relief, informants, cunning, lead, imperator, politico, heir, lancer, appoint, reward, bribe, betray, guest, guest_home, guest_dead, oath, cause, grudge]
