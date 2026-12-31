"""The interface itself, and the signs of the minor Houses. The first group has to be understood by somebody who opens the game for the first time."""
from motifs import *

K = 1 / math.sqrt(3)          # how far a slope of 60 degrees moves sideways for each step down


# ---------------------------------------------------------------- the interface

def help():
    """An open book of the Society, and the pyramid floats over its pages as a hologram."""
    def edge(y, a=0, b=1): p = curve([(45.5, y + 17), (37, y + 5), (20, y), (6, y)]); n = len(p) - 1; return p[int(a * n):int(b * n) + 1]
    def band(y, h, a=0, b=1): e = edge(y, a, b); return poly(*e, *[(x, v + h) for x, v in reversed(e)])
    page = band(27, 41) - band(38, 5, .22, .82) - band(50, 5, .22, .82); cover = band(73, 9) | poly((44, 89), (48, 90), (48, 90), (48, 98), (44, 98)); cover = cover & rect(0, 0, 48, 90); return join(page, flip(page), tri(48, 31, 25)), join(cover, flip(cover))
def menu():
    """Half a wing from the sign of the Society: three bars, each shorter than the one above."""
    lit, shade = NONE, NONE
    for y, x in ((10, 90), (40, 72), (70, 54)):
        b = poly((6, y), (x, y), (x - 16 * K, y + 16), (6, y + 16)); tip = half(x - 15, y, -120, right=False); lit |= b - fat(b & tip, GAP); shade |= b & tip
    return lit, shade
def check():
    """Done: one strip of metal, bent once."""
    s = line([(0, 50.5), (36, 71.3), (82, -8.4)], 23) & rect(6, 6, 90, 90); core = line([(-1.2, 48.4), (33.2, 68.3), (77.4, -8.4)], 15) & s; return core, s - core
def close():
    """A cross of two bars with a lit and a shaded side."""
    a, b = bar(12.4, 12.4, 83.6, 83.6, 18), bar(12.4, 83.6, 83.6, 12.4, 18); lit = join(a & half(50, 46, -45, right=True), b & half(46, 46, 45)); return lit, (a | b) - lit
def warning():
    """The pyramid with a bolt struck through it."""
    bolt = poly((46, 35), (58, 35), (51, 51), (61, 51), (35, 81), (41, 61), (31, 61)); return split(tri(48, 84.5, 72.7) - bolt, 48, 11.8, -67.6)[::-1]
def good():
    """The sun comes up over the edge of a world."""
    sun = sector(48, 60, 21, 0, 180); rays = [arc(48, 60, 50 if a == 90 else 45.5, a - 7, a + 7, 19) for a in (30, 60, 90, 120, 150)]
    return join(sun, rect(6, 65, 90, 73), rays[0], rays[2], rays[4]), join(rays[1], rays[3], rect(24, 78, 72, 86))
def bad():
    """A storm. No starShells may fall from it, they mean the Iron Rain."""
    cloud = join(disc(25, 38, 18.5), disc(47, 27.5, 21.5), disc(72, 38, 18), rect(25, 40, 72, 57)) & rect(6, 6, 90, 56); belly = cloud - join(disc(23, 27, 20), disc(47, 21, 24), disc(69, 26, 20), rect(0, 0, 96, 32)); k = 1 / math.sqrt(3); drop = lambda x, y0, y1: poly((x - y0 * k, y0), (x + 10 - y0 * k, y0), (x + 10 - y1 * k, y1), (x - y1 * k, y1))
    return join(cloud - belly, drop(64, 62, 90), drop(108, 62, 90)), join(belly, drop(86, 62, 82))
def play():
    """A triangle that points right, with one face in the shade."""
    p = turn(tri(48, 85, 73), -90, 48, 48); h = half(11, 78, 30); return p & h, p - h
def undo():
    """An arrow that turns back. The end of its way lies in the shade."""
    head = poly((15, 24.5), (47, 6), (47, 43)); body = arc(49, 53, 37, -95, 90, 14); tail = arc(49, 53, 37, 178, 256, 14); return join(head, body, rect(46, 16, 50, 30)), tail
def back():
    """An arrow head and a level bar."""
    head = poly((6, 48), (60, 48 - 54 * K), (60, 48 + 54 * K)); b = rect(59, 38, 90, 58); cutoff = poly((84, 38), (90, 38), (90, 58), (84 - 20 * K, 58)); return join(head, b - fat(cutoff)), cutoff
def cube(x, y, e):
    """A holoCube on its corner: the top, the left and the right face. (x, y) is its middle."""
    w = e * H; return poly((x, y - e), (x + w, y - e / 2), (x, y), (x - w, y - e / 2)), poly((x - w, y - e / 2), (x, y), (x, y + e), (x - w, y + e / 2)), poly((x + w, y - e / 2), (x, y), (x, y + e), (x + w, y + e / 2))
def save():
    """A holoCube with an arrow down into it."""
    top, l, r = cube(48, 51, 39); arrow = join(rect(40, 6, 56, 20), poly((28, 18), (68, 18), (48, 18 + 20 / K)))
    return join(arrow, cut(l, arrow)), cut(r, arrow)
def sound():
    """A horn, and two rings of sound that leave it. The nearer one lies in the shade."""
    horn = join(rect(6, 34, 20, 62), poly((25, 34), (50, 12), (50, 84), (25, 62))); return join(horn, arc(46, 48, 44, -52, 52, 9)), arc(46, 48, 27, -48, 48, 9)
def trash():
    """A holoCube cut in two."""
    top, l, r = cube(48, 48, 38); l = cut(l, top); r = cut(r, top); h = half(48, 48, 60); lit, shade = join(top, l), r
    a = tuple(move(s & h, -8.5, 2) for s in (lit, shade)); b = tuple(move(s - h, 8.5, -2) for s in (lit, shade)); return both(a, b)
def exit():
    """An airlock that stands open, and the way out."""
    frame = poly((18, 6), (58, 6), (58, 15), (21.6, 15), (15, 21.6), (15, 74.4), (21.6, 81), (58, 81), (58, 90), (18, 90), (6, 78), (6, 18)); arrow = join(rect(30, 40, 66, 56), poly((64, 48 - 26 * .9), (90, 48), (64, 48 + 26 * .9)))
    return join(frame, arrow), cut(poly((21.6, 15), (58, 15), (58, 81), (21.6, 81), (15, 74.4), (15, 21.6)), arrow, gap=6)
def dice():
    """Two dice in the air."""
    def die(x, y, a, pips, s): return turn(rect(x - s, y - s, x + s, y + s) - join(*[disc(x + px * s * .54, y + py * s * .54, 5.4) for px, py in pips]), a, x, y)
    front = die(35.3, 60.3, 15, [(-1, -1), (0, 0), (1, 1)], 24); return front, cut(die(65.6, 30.6, -30, [(-1, -1), (1, 1)], 17.8), front) - rect(0, 0, 51, 96)
def fullscreen():
    """The pyramid grows until it fills the frame."""
    c = poly((6, 6), (32, 6), (32, 15), (15, 15), (15, 32), (6, 32)); c = join(c, flip(c)); c = join(c, turn(c, 180)); l, r = sides(tri(48, 67, 42)); return join(c, l), r
def graphics():
    """A prism takes one light apart."""
    p = tri(42, 76, 50); band = [cut(poly((46, 48), (90, a), (90, a + 18)), p) for a in (16, 39, 62)]; band = [b - bar(46, 48, 90, y, 5) for b, y in zip(band, (36.5, 0, 59.5))]; band[1] = band[1] - bar(46, 48, 90, 36.5, 3); ray = cut(bar(0, 66, 40, 48, 8) & rect(6, 0, 90, 96), p); l, r = split(p, 42, 26, -71)
    return join(r, ray, band[0], band[2]), join(l, band[1])
def time():
    """The hours of a match. What has gone by lies in the shade."""
    dial = ring(48, 48, 42, 9)
    for a in (0, 90, 180, 270): dial = dial - bar(48, 48, *polar(48, 48, 50, a), GAP)
    hands = join(poly((43.5, 27), (48, 19), (52.5, 27), (52.5, 48), (43.5, 48)), poly((43.5, 43.5), (64, 43.5), (72, 48), (64, 52.5), (43.5, 52.5))); return join(dial, hands), cut(sector(48, 48, 28, 0, 90), hands)
def click():
    """Point here and press."""
    tip = 34, 29; p = poly(tip, polar(*tip, 64, -30), polar(*tip, 46, -60), polar(*tip, 61, -90)); tail = bar(*polar(*tip, 40, -60), *polar(*tip, 64, -60), 15); q = move(half(*tip, -60), 9, 0); s = join(p, tail)
    return join(s - q, *[bar(*polar(*tip, 11, a), *polar(*tip, n, a), 8) for a, n in ((60, 24), (120, 24), (180, 28))]), s & q
def lesson():
    """The iron ring of the Institute with the wolf of House Mars."""
    head = poly((26, 16), (40, 32), (56, 32), (70, 16), (74, 46), (66, 54), (68, 60), (56, 66), (48, 82), (40, 66), (28, 60), (30, 54), (22, 46)); eye = poly((31, 44), (43, 51), (37, 53), (31, 49)); l, r = sides(head - eye - flip(eye)); return join(cut(ring(48, 48, 42, 8), head), l), r


# ---------------------------------------------------------------- the minor Houses, bare signs that also stand on the marker of the map

def minor_falthe():
    """Falthe: the raven, as on their black and silver."""
    body = poly((6, 25), (18, 13), (32, 7), (45, 9), (57, 20), (74, 41), (90, 62), (82, 78), (64, 70), (56, 77), (42, 74), (32, 63), (33, 55), (22, 54), (28, 46), (18, 43), (25, 36), (9, 38), (24, 28)) - poly((29, 16), (40, 19), (34, 23.5)); wing = poly((42, 33), (51, 33), (70, 57), (59, 55), (61, 62), (50, 57), (50, 63), (42, 51)); legs = join(rect(43, 70, 49, 86), rect(55, 70, 61, 86), rect(18, 84, 78, 90))
    return join(cut(body, wing), legs), wing
def minor_arcos():
    """Arcos: the griffin of Europa. The ear tells it from an eagle."""
    head = poly((8, 60), (6, 46), (12, 34), (24, 25), (38, 22), (46, 6), (55, 28), (60, 38), (55, 44), (64, 54), (57, 60), (66, 72), (58, 90), (20, 90), (22, 74), (32, 63), (27, 54), (18, 49), (13, 52)) - poly((24, 34), (40, 39), (30, 43)); w = join(*[poly((60, y), (90, y - 33), (90, y - 17), (60, y + 16)) for y in (44, 66, 88)]) & rect(0, 6, 90, 90); return head, cut(w, head)
def minor_thorne():
    """Thorne: the rose, and it has its thorns."""
    x, y = 48, 47.5; petals = join(*[disc(*polar(x, y, 25, 90 + 72 * i), 14.5) - disc(*polar(x, y, 41.5, 90 + 72 * i), 5) for i in range(5)]) | disc(x, y, 20)
    for i in range(5): petals = petals - bar(x, y, *polar(x, y, 60, 126 + 72 * i), GAP)
    heart = disc(x, y, 8.5); t = join(*[poly(polar(x, y, 45, 126 + 72 * i), polar(x, y, 22, 126 + 72 * i + 36), polar(x, y, 22, 126 + 72 * i - 36)) for i in range(5)]) & rect(6, 6, 90, 90); petals = cut(petals, heart); return join(petals, heart), cut(t, petals, heart)
def minor_velocitor():
    """Velocitor: the dragonfly."""
    body = join(disc(48, 15.5, 9.5), poly((39, 28), (57, 28), (54, 47), (42, 47)), poly((43, 51), (53, 51), (51.5, 90), (44.5, 90))); up = leaf(42, 33, 37, 18, 165); low = leaf(43, 41, 37, 18, 207); up = join(up, flip(up)); return join(body, cut(up, body)), cut(join(low, flip(low)), body, up)
def minor_volox():
    """Volox: the swift, which sleeps in the air."""
    wing = poly(*curve([(48, 16), (30, 19), (12, 30), (6, 66), (18, 50), (32, 47), (42, 54)])); body = poly((48, 6), (57, 18), (58, 50), (68, 90), (48, 68), (28, 90), (38, 50), (39, 18)); return sides(join(wing, flip(wing), body))
def minor_trachus():
    """Trachus: the tortoise, slow and hard as the law of the south."""
    s = af.scale(poly(*[polar(48, 53, 31, 30 + 60 * i) for i in range(6)]), 1.08, 1.06, origin=(48, 53)); core = poly(*[polar(48, 53, 15, 30 + 60 * i) for i in range(6)]); rim = cut(s, core)
    for i in range(6): rim = rim - bar(48, 53, *polar(48, 53, 50, 30 + 60 * i), 4.5)
    leg = poly((6, 28), (17, 15), (30, 28), (22, 42)); legs = join(leg, flip(leg)); legs = join(legs, af.scale(legs, 1, -1, origin=(0, 53))) & rect(0, 0, 96, 90); head = poly((37, 22), (39, 10), (45, 6), (51, 6), (57, 10), (59, 22)); l, r = sides(rim); return join(l, core, cut(head, s)), join(r, cut(legs, s))
def minor_corialus():
    """Corialus: a horn of stone from the bed of a sea that Mars once had."""
    def at(t): return polar(48, 51, 4 + 34.2 * (t / 2.2) ** 1.25, 360 * t + 20)
    horn = ribbon([at(i / 100) for i in range(24, 221)], lambda t: 5 + 16.4 * t ** 1.4)
    for a in range(-85, 65, 30): horn = horn - bar(*polar(48, 51, 28, a), *polar(48, 51, 60, a), 4.5)
    return fit((horn, NONE))
def minor_valii():
    """Valii: the spider."""
    leg = join(line([(42, 38), (25.5, 28), (25.5, 6)], 6.5), line([(42, 42), (17.5, 40), (9.5, 20)], 6.5), line([(42, 46), (16.5, 54), (10, 75)], 6.5), line([(42, 48), (22, 64), (25.5, 89)], 6.5)); b = leaf(48, 44, 44, 32, -90); legs = cut(join(leg, flip(leg)), b); l, r = sides(b - tri(48, 73, 13)); return join(cut(disc(48, 36, 11), b), legs, l), r
def minor_ran():
    """Ran: the tail of a leviathan that dives under the ice."""
    t = poly(*curve([(48, 26), (40, 14), (24, 8), (6, 10), (12, 30), (28, 38), (36, 46), (40, 54), (38, 60), (34, 68)]), (48, 68)); l, r = sides(join(t, flip(t))); return join(l, line([(2, 72), (20, 83), (34, 74), (48, 83), (62, 74), (76, 83), (94, 72)], 8) & rect(6, 0, 90, 96)), r
def minor_sarna():
    """Sarna: the bee."""
    tail = leaf(48, 44, 46, 34, -90) - rect(0, 57, 96, 62) - rect(0, 71, 96, 76); chest = disc(48, 34, 12); head = cut(disc(48, 17, 8.5), chest, gap=0); up = leaf(42, 36, 38, 24, 155); low = leaf(42, 42, 30, 16, 200); w = join(up, flip(up)); feel = line([(44, 12), (38, 6)], 5); return join(cut(tail, chest), chest, head), cut(join(w, cut(join(low, flip(low)), w)), tail, chest, head)
def minor_rath():
    """Rath: the scorpion."""
    claw = leaf(20, 34, 28, 22, 90) - poly((17, 0), (25, 0), (21, 20)); arms = join(claw, line([(20, 31), (24, 38), (40, 38)], 7)); body = poly((38, 30), (58, 30), (62, 43), (56, 58), (40, 58), (34, 43)) - rect(0, 44, 96, 48.5)
    tail = join(rect(43, 56, 53, 73), arc(61.5, 71.5, 18.5, 180, 360, 10), poly((80, 72), (69.5, 72), (60, 58))); leg = line([(36, 48), (17, 48), (10, 60)], 8); return join(arms, flip(arms), body, tail), cut(join(leg, flip(leg), line([(38, 55), (21, 61), (12, 77)], 8)), body, tail)
def minor_tanus():
    """Tanus: the bull."""
    horn = poly(*curve([(48, 34), (22, 40), (4, 30), (9, 6), (14, 18), (26, 20), (48, 20)])); horns = join(horn, flip(horn)); head = poly((30, 38), (66, 38), (60, 62), (60, 78), (54, 90), (42, 90), (36, 78), (36, 62)); ear = poly((26, 44), (9, 47), (14, 58), (30, 56)); eye = poly((37, 47), (45, 52), (40, 56)); l, r = sides(cut(head, horns, gap=0) - eye - flip(eye)); return join(l, horns, ear), join(r, flip(ear))
def minor_caan():
    """Caan: the key to Phobos."""
    shaft = join(rect(41, 53, 51, 90), rect(36, 57, 56, 64)); bit = join(rect(50, 70, 66, 77), rect(50, 82, 74, 90)); return join(ring(46, 31, 25, 9), shaft, bit), tri(46, 22, 20, True)
def minor_fabii():
    """Fabii: a lyre, for a House of poets."""
    arm = ribbon(curve([(42, 78), (12, 70), (11, 46), (24, 30), (31, 21), (27, 12), (12, 10.5)]), lambda t: 14 - 5 * t); box = poly((22, 67), (74, 67), (64, 90), (32, 90)); yoke = rect(16, 23, 80, 30); return join(cut(arm, box, gap=0), box, yoke, *[rect(x - 2.5, 27, x + 2.5, 67) for x in (38, 48, 58)]), flip(arm)
def minor_grimmus():
    """Grimmus: a fire that nobody lets go out."""
    bowl = (sector(48, 53, 38, 180, 360) - rect(0, 58, 96, 62.5)) & rect(0, 0, 96, 82); foot = poly((38, 82), (58, 82), (68, 90), (28, 90)); f = poly(*curve([(52, 6), (54, 22), (80, 24), (71, 48)]), *curve([(25, 48), (14, 32), (28, 28), (29, 13), (36, 18), (38, 22), (40, 28), (46, 22), (50, 15), (52, 6)])); core = poly((48, 27), (59, 48), (37, 48)); return join(bowl, foot, core), cut(f, core)
def minor_faran():
    """Faran: a light on the coast of the Sea of Serpents."""
    tower = poly((38, 39), (58, 39), (66, 90), (30, 90)); lamp = rect(41, 21, 55, 34); roof = tri(48, 16, 10); beam = poly((6, 6), (36, 23), (36, 32), (6, 49)); return join(tower - rect(0, 54, 96, 60) - rect(0, 72, 96, 78), lamp, roof), join(beam, flip(beam))
def minor_barca():
    """Barca: the elephant."""
    ear = poly((34, 14), (14, 8), (6, 20), (8, 48), (22, 60), (34, 52)); head = poly((37, 8), (59, 8), (68, 24), (65, 46), (56, 58), (54, 90), (42, 90), (40, 58), (31, 46), (28, 24)); tusk = poly((30, 58), (38, 62), (35, 74), (16, 84), (27, 70)); eye = poly((34, 35), (43, 40), (37, 43)); trunk = join(rect(36, 65, 60, 69.5), rect(36, 77, 60, 81.5)); l, r = sides(head - eye - flip(eye) - trunk); return join(l, cut(join(tusk, flip(tusk)), head)), join(r, cut(join(ear, flip(ear)), head, tusk, flip(tusk)))
def minor_rein():
    """Rein: the stag."""
    head = poly((38, 42), (58, 42), (63, 56), (56, 82), (48, 90), (40, 82), (33, 56)); ear = poly((30, 50), (11, 45), (18, 59), (32, 61)); horn = join(line([(43, 44), (35, 32), (18, 26), (12, 7)], 7), line([(35, 34), (32, 7)], 7), line([(20, 26.5), (7, 31.5)], 7)); l, r = sides(head); return join(l, cut(horn, head, gap=0), flip(horn), ear), join(r - flip(horn), flip(ear))
def minor_severus():
    """Severus: the huge iron sword. Nobody has pulled it from the rock yet."""
    sword = join(poly((48, 6), (56, 13), (48, 20), (40, 13)), rect(43, 14, 53, 32), poly((20, 30), (76, 30), (76, 43), (68, 38), (28, 38), (20, 43))); blade = poly((36, 43), (60, 43), (60, 70), (48, 83), (36, 70)); blade = blade - rect(45.7, 49, 50.3, 71)
    rock = cut(poly((6, 90), (13, 72), (23, 65), (28, 54), (66, 54), (74, 67), (84, 71), (90, 90)), blade); return join(sword, blade), rock
def minor_drusilla():
    """Drusilla: the swan."""
    neck = ribbon(curve([(20, 23), (24, 7), (43, 9), (42, 27), (41, 42), (20, 46), (22, 66)]), lambda t: 11 + 4 * t); beak = poly((15, 17), (26, 25), (6, 35)); body = poly(*curve([(14.5, 62), (16, 86), (50, 94), (70, 86), (84, 80), (90, 66), (90, 54), (74, 66), (50, 61), (29, 61)])); wing = poly((50, 54), (56, 25), (88, 11), (78, 29), (86, 29), (74, 41), (82, 42), (68, 55)); return join(neck, beak, body), cut(wing, body, neck)
def minor_carthii():
    """Carthii: the shell out of which Venus stepped."""
    fan = join(*[join(Point(48, 86), disc(*polar(48, 86, d, a), r)).convex_hull for a, d, r in ((38, 40.5, 10), (64, 58, 13), (90, 65, 14.6), (116, 58, 13), (142, 40.5, 10))])
    for a in (51, 77, 103, 129): fan = fan - bar(48, 86, *polar(48, 86, 90, a), GAP)
    hinge = join(poly((31, 82), (65, 82), (60, 90), (36, 90)), sector(48, 82, 14, 0, 180)); fan = cut(fan, hinge); h = half(48, 86, 77); return join(fan & h, hinge), fan - h
def minor_cordovan():
    """Cordovan: the wine that Ganymede pours."""
    side = curve([(41, 28), (40, 36), (22, 38), (22, 52), (22, 66), (38, 74), (42, 84)]); body = poly(*side, *[(96 - x, y) for x, y in reversed(side)]); foot = rect(34, 83, 62, 90); lip = rect(32, 6, 64, 14); neck = rect(40, 13, 56, 30); arm = line([(42, 22), (20, 22), (12, 36), (24, 50)], 7); l, r = sides(join(body, neck) - rect(0, 48, 96, 53)); return join(l, lip, foot, arm), join(r, cut(flip(arm), r, gap=0))
def minor_norvo():
    """Norvo: the fist of ice, for the lords of Triton."""
    lit, shade = NONE, NONE
    for i, y in enumerate((18, 8, 6, 14)): x = 12 + i * 19.3; l, r = split(poly((x, y + 9), (x + 7, y), (x + 14, y + 7), (x + 14, 41), (x, 41)), x + 8, 0, 90); lit |= l; shade |= r
    thumb = poly((12, 46), (56, 46), (65, 54.5), (56, 63), (22, 63), (12, 53)); palm = cut(poly((60, 46), (84, 46), (84, 60), (71, 73), (71, 90), (25, 90), (25, 60)), thumb); l, r = split(palm, 50, 0, 90); return join(lit, thumb, l), join(shade, r)
def minor_adriatus():
    """Adriatus: the anchor, for a House that owns harbors and a mountain."""
    eye = ring(48, 18, 12, 6.5); stock = rect(26, 32, 70, 40); shank = rect(43, 27, 53, 82); arms = arc(48, 46, 42, 200, 340, 11); fl = poly((6, 46), (28, 60), (8, 72)); l, r = split(cut(join(arms, fl, flip(fl)), NONE), 53, 0, 90); return join(eye, stock, shank, l), r
def minor_corvo():
    """Corvo: a feather of the bird that Falthe carries whole."""
    vane = poly(*curve([(6, -48), (-10, -44), (-20, -26), (-19, 4)]), (-19, 32), (0, 21), (17, 31), *curve([(17, 31), (18, 10), (22, -30), (6, -48)]))
    for x, y in ((-24, 8), (-24, -12)): vane = vane - bar(x, y, x + 17, y + 17 * K, GAP)
    for x, y in ((26, 12), (26, -8)): vane = vane - bar(x, y, x - 17, y + 17 * K, GAP)
    l, r = split(vane, 1.5, 0, 90); s = join(l, poly((-3, 18), (3.5, 18), (3.5, 52), (-3, 52))), r; return fit(tuple(af.rotate(af.scale(g, 1.22, .96, origin=(0, 0)), 32, origin=(0, 0)) for g in s))


ICONS = [help, menu, check, close, warning, good, bad, play, undo, back, save, trash, exit, dice, fullscreen, graphics, time, click, lesson,
         minor_falthe, minor_arcos, minor_thorne, minor_velocitor, minor_volox, minor_corvo, minor_trachus, minor_corialus, minor_valii, minor_ran, minor_sarna, minor_rath, minor_tanus, minor_caan,
         minor_fabii, minor_grimmus, minor_faran, minor_barca, minor_rein, minor_severus, minor_drusilla, minor_carthii, minor_cordovan, minor_norvo, minor_adriatus]
