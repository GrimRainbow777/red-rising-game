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
    return sides(heart(48, 90, 84) - tri(48, 27, 26, True))
def fear():
    """A skull with a jaw of straight cuts."""
    top = join(disc(48, 41, 35) & rect(0, 0, 96, 56), poly((13.6, 48), (82.4, 48), (76, 66), (66, 66), (66, 73), (30, 73), (30, 66), (20, 66)))
    eye = poly((21, 41), (41, 47), (41, 56), (35, 60), (25, 60), (21, 54)); jaw = poly((30, 78), (66, 78), (61, 90), (35, 90))
    s = join(top, jaw) - eye - flip(eye) - tri(48, 66, 9)
    for x in (39, 48, 57): s = s - rect(x - 2, 69, x + 2, 96)
    return split(s, 63, 0, 90)
def favor():
    """An open hand that offers its heart."""
    hand = poly((72, 60), (72, 90), (38, 90), (6, 71.5), (10.5, 63.7), (34, 77.3), (52, 77.3), (52, 72.5), (32, 72.5), (24.8, 60)); h = heart(42, 55, 49)
    l, r = sides(h, 42); return join(hand, l), join(r, rect(77, 56, 90, 90))
def intimidate():
    """A thumper, the baton of the Grays. Its head crackles."""
    rod = join(rect(-12, 0, 12, 36), rect(-7.5, 41, 7.5, 98), rect(-13, 62, 13, 70)) - rect(-13, 8, 13, 12.5); l, r = split(rod, 3, 0, 90); l, r = (af.translate(af.rotate(g, 30, origin=(0, 0)), 70, 10) & rect(6, 6, 90, 90) for g in (l, r))
    z = poly((37, 6), (6, 41), (20, 45), (10, 74), (43, 36), (28, 32)); return l, join(r, cut(join(z, turn(z, 180, 48, 48)), l | r))
def crackdown():
    """A Gray behind his shield, with the thumper raised."""
    sh = poly((6, 45), (64, 45), (64, 75), (35, 90), (6, 75)) - tri(35, 77, 25); head = join(disc(35, 28, 22) & rect(0, 0, 96, 28), poly((13, 28), (57, 28), (57, 40), (13, 40))) - poly((18, 25), (52, 25), (52, 31), (46, 34), (38.5, 34), (38.5, 41), (31.5, 41), (31.5, 34), (24, 34), (18, 31))
    rod = join(rect(-10.5, 0, 10.5, 34), rect(-7, 39, 7, 78)); l, r = (af.translate(af.rotate(s, 12, origin=(0, 0)), 79.5, 8.5) & rect(0, 6, 90, 90) for s in split(rod, 1, 0, 90)); return join(sh, head, cut(l, sh, head)), cut(r, sh, head)
def relief():
    """A loaf of bread under an ear of wheat."""
    loaf = join(disc(22, 74, 16), disc(74, 74, 16), rect(22, 58, 74, 90), poly((6, 74), (90, 74), (90, 84), (84, 90), (12, 90), (6, 84)))
    for x in (30, 48, 66): loaf = slit(loaf, x - 6.5, 84, x + 6.5, 61.5, 5.5)
    l, r = split(loaf, 76, 0, 90); up = join(*[leaf(36 + 17 * i, 24, 22, 11.5, 142) for i in range(4)]); return join(l, up, leaf(27, 26.5, 21, 11, 180), rect(80, 23.5, 90, 29.5)), join(r, af.scale(up, 1, -1, origin=(0, 26.5)))
def informants():
    """An eye whose pupil is the pyramid."""
    k = 90 - 14; out = disc(48, k + 16.8, 58) & rect(0, 0, 96, k); inn = disc(48, k + 16.8, 49) & rect(0, 0, 96, k - 8); iris = disc(48, k - 18, 21) & rect(0, 0, 96, k)
    s = join(out - inn, iris) - tri(48, k - 10, 20); brow = (disc(48, k + 16.8, 74) - disc(48, k + 16.8, 64)) & sector(48, k + 16.8, 90, 56, 124); return s & rect(6, 0, 90, 96), brow
def cunning():
    """The horse of a bloodchess set."""
    head = poly((56, 6), (59, 18), (72, 26), (80, 44), (80, 72), (30, 72), (32, 62), (48, 48), (34, 52), (26, 62), (16, 58), (14, 48), (32, 24), (48, 16)); eye = poly((36, 31), (46, 28), (42, 36))
    l, r = split(head - eye, 60, 18, 108); base = rect(20, 78, 84, 90); bl, br = split(base, 65, 0, 90); return join(l, bl), join(r, br)
def lead():
    """The baton of an Imperator in a raised hand."""
    top = tri(48, 28, 22); rod = join(top, rect(43, 33, 53, 90)); wings = []
    for y, x in ((9, 6), (20.5, 12.6), (32, 19.2)): wings.append(poly((x, y), (38, y), (38, y + 7), (x + 4, y + 7)))
    fist = poly((32, 56), (62, 56), (67, 62), (67, 79), (60, 90), (35, 90), (32, 85))
    for y in (64, 73): fist = fist - rect(30, y - 2.25, 56, y + 2.25)
    w = cut(join(*wings), top); return join(cut(rod, fist), w, fist), flip(w)
def imperator():
    """The helmet of an Imperator, with a crest across it like a fan of five blades."""
    dome = join(disc(48, 50, 21) & rect(0, 0, 96, 50), poly((27, 50), (69, 50), (69, 72), (59, 90), (37, 90), (27, 72))) - poly((33, 54), (63, 54), (63, 61), (57, 64), (51.5, 64), (51.5, 96), (44.5, 96), (44.5, 64), (39, 64), (33, 61))
    fan = NONE
    for i in range(5): a = 36 * i; fan = fan | poly((48, 50), polar(48, 50, 41, a), polar(48, 50, 44, a + 18), polar(48, 50, 41, a + 36))
    for a in (36, 72, 108, 144): fan = slit(fan, 48, 50, *polar(48, 50, 60, a), 4.5)
    return sides(join(dome, fan - disc(48, 50, 26)))
def politico():
    """A head with two faces."""
    face = poly((45.5, 6), (30, 6), (20, 14), (16, 28), (17, 34), (6, 50), (15, 54), (13, 60), (18, 63), (15, 69), (22, 78), (32, 76), (32, 90), (45.5, 90)) - poly((21, 32), (36, 36), (30, 43), (21, 41)) - rect(10, 60.7, 25, 65.3); return face, flip(face)
def heir():
    """A circlet with a razor for its middle point."""
    band = rect(12, 72, 84, 90) - tri(48, 75, 12, True); side = poly((12, 67), (12, 30), (38, 58), (38, 67)); blade = poly((42, 67), (42, 18), (48, 6), (54, 18), (54, 67)); l, r = split(blade, 48, 0, 90); return join(band, side, flip(side), l), r
def lancer():
    """A young Gold with the lance and the pennon."""
    lance = join(poly((16, 6), (24, 23), (16, 36), (8, 23)), rect(12, 30, 20, 90)); pen = poly((29, 9), (90, 9), (79.5, 20), (90, 31), (29, 31)); p = person(59, 36, .755) & rect(0, 0, 96, 90); a, b = pen & rect(0, 0, 96, 20), pen & rect(0, 20, 96, 96); return join(lance, p, a), b
def appoint():
    """The laurel is laid on somebody's head."""
    p = join(disc(48, 45, 14), person(48, 32, 1.12) & rect(0, 60, 96, 90)); leaves = [laurel(*polar(48, 45, 25.5, a), 21, 14, a + 62) for a in (-22, 13, 48)]; l, r = mirror(both(*leaves)); return join(p, cut(l, p)), cut(r, p)
def reward():
    """The goblet of a feast with the sign of a House cut into it."""
    bowl, foot = (move(s, 48, 90) for s in goblet()); return split(join(bowl - tri(48, 14, 25, True), foot), 60, 0, 90)
def bribe():
    """Somebody whose head is a coin."""
    coin = disc(48, 28, 22); hole = tri(48, 37, 23); bust = join(disc(27, 77, 21), disc(69, 77, 21), rect(27, 56, 69, 90), rect(6, 77, 90, 90)) & rect(0, 0, 96, 90); l, r = split(cut(bust - poly((28, 46), (68, 46), (48, 80)), coin), 71, 0, 90); return join(coin - hole, l), join(r, hole & half(48, 0, 90, right=True))
def betray():
    """A dagger in the heart that stood for loyalty."""
    h = heart(40, 90, 84); d = join(poly((-7, 11), (0, 0), (7, 11), (7, 36), (-7, 36)), rect(-16, 36, 16, 43), rect(-5, 43, 5, 60)); dl, dr = place(split(d, 0, 0, 90), 36, 38, 150); d = dl | dr; l, r = split(h, 40, 0, 90); return join(cut(l, d), dl, dr & h & NONE), join(cut(r, d), dr)
def cage(x=48):
    """A golden cage and what it hangs from. x is its middle."""
    dome = lambda rx, w: join((oval(x, 50, rx, 34) - oval(x, 50, rx - w, 34 - w)) & rect(0, 0, 96, 50), rect(x - rx, 50, x - rx + w, 83), rect(x + rx - w, 50, x + rx, 83))
    return join(dome(41, 7.5), dome(26, 6), rect(x - 42, 82, x + 42, 90), rect(x - 10, 6, x + 10, 12), rect(x - 3.5, 6, x + 3.5, 22))
def guest():
    """A guest in a golden cage."""
    p = person(48, 31, .57) & rect(0, 0, 96, 77); l, r = sides(cut(cage(), p)); return join(p, l), r
def guest_home():
    """The cage stands open and the guest goes home."""
    c = join(cage(47) & rect(6, 0, 52, 96), rect(37, 6, 57, 12)); p = person(67, 20, .875) & rect(0, 0, 90, 90); return p, cut(c, p)
def guest_dead():
    """The goblet of the feast, tipped over."""
    bowl, foot = goblet(); c = join(bowl, foot) - rect(-40, -76, 40, -71); c = af.translate(af.rotate(af.scale(c, .87, .86, origin=(0, 0)), -112, origin=(0, 0)), 82, 26)
    drops = join(*[join(disc(x, y, r), poly((x - r * .9, y - r * .43), (x + r * .9, y - r * .43), (x, y - 2.2 * r))) for x, y, r in ((16, 81, 7), (36, 84, 6))]); return c, cut(drops, c)
def oath():
    """Somebody kneels and swears on a razor."""
    head = disc(57, 18.5, 12.5); cape = poly((46, 36), (68, 36), (77, 46), (90, 90), (60, 90), (60, 60), (50, 54), (32, 43), (34, 34)); leg = poly((55, 62), (37, 62), (31, 68), (31, 90), (44, 90), (44, 76), (55, 76))
    l, r = place(razor(84, 11, 20, 24), 18, 90, 270); d = l | r; a, b = split(cape, 69, 36, 105); return join(head, cut(join(a, leg), d), l), join(b, r)
def cause():
    """The white glove, thrown."""
    hand, cuff = glove(); g = lambda s: af.translate(af.rotate(af.scale(s, .91, .91, origin=(0, 0)), -24, origin=(0, 0)), 43.5, 37.5); a, b = split(join(hand, cuff), 12.3, 0, 90); return g(a), g(b)
def grudge():
    """A tally, crossed by a razor: somebody keeps count."""
    bars = join(*[poly((x - 5.5, 12.35), (x + 5.5, 6), (x + 5.5, 83.65), (x - 5.5, 90)) for x in (17, 38, 59, 80)]); l, r = place(split(poly((-6, 12), (0, 0), (6, 12), (6, 110), (-6, 110)), 0, 0, 90), 90, 24, 30); l, r = l & rect(6, 6, 90, 90), r & rect(6, 6, 90, 90); return join(l, cut(bars, l | r)), r
def ear(n=3, k=1):
    """An ear of wheat that stands on (0, 0)."""
    s = [leaf(0, -13 - 15 * n, 21, 11, 90), rect(-3, -20 - 15 * (n - 1), 3, 6)]
    for i in range(n): s += [leaf(-1, -8 - 15 * i, 21, 10.5, 138), leaf(1, -8 - 15 * i, 21, 10.5, 42)]
    return af.scale(join(*s), k, k, origin=(0, 0))
def glove():
    """An empty glove that hangs down from its wrist at (0, 0): the hand, and the cuff."""
    f = [af.translate(af.rotate(poly((-5.25, -6), (5.25, -6), (5.25, n - 4), (2.25, n), (-2.25, n), (-5.25, n - 4)), -a, origin=(0, 0)), x, y) for x, y, a, n in ((-18.2, 27, -15, 27), (-6.2, 30, -5, 32), (6.2, 30, 5, 31), (18.2, 27, 15, 23))]
    palm = poly((-18, 0), (18, 0), (23.5, 28), (18, 31), (-18, 31), (-23.5, 28)); thumb = af.translate(af.rotate(poly((-5.5, -4), (5.5, -4), (5.5, 21), (2.5, 25), (-2.5, 25), (-5.5, 21)), 42, origin=(0, 0)), -22, 9)
    return join(palm, *f, thumb), poly((-17, -5), (17, -5), (28, -28), (-28, -28)) - rect(-40, -19.5, 40, -15)


ICONS = [loyalty, fear, favor, intimidate, crackdown, relief, informants, cunning, lead, imperator, politico, heir, lancer, appoint, reward, bribe, betray, guest, guest_home, guest_dead, oath, cause, grudge]
