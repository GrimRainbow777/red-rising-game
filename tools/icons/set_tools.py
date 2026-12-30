"""The interface itself, and the signs of the minor Houses. The first group has to be understood by somebody who opens the game for the first time."""
from motifs import *

K = 1 / math.sqrt(3)          # how far a slope of 60 degrees moves sideways for each step down


# ---------------------------------------------------------------- the interface

def help():
    """An open book of the Society, and the pyramid that floats over its pages as a hologram."""
    page = poly((6, 20), (45.5, 20 + 39.5 * K), (45.5, 90), (6, 90 - 39.5 * K))
    for y in (36, 49): page = page - poly((14, y), (36, y + 22 * K), (36, y + 22 * K + 6), (14, y + 6))
    return join(page, tri(48, 29, 23)), flip(poly((6, 20), (45.5, 20 + 39.5 * K), (45.5, 90), (6, 90 - 39.5 * K)))
def menu():
    """Half a wing from the sign of the Society: three bars, each shorter than the one above."""
    lit, shade = NONE, NONE
    for y, x in ((10, 90), (40, 72), (70, 54)):
        b = poly((6, y), (x, y), (x - 16 * K, y + 16), (6, y + 16)); tip = half(x - 15, y, -120, right=False); lit |= b - fat(b & tip, GAP); shade |= b & tip
    return lit, shade
def check():
    """Done: one strip of metal, bent once."""
    s = line([(4, 55), (37, 74), (82, -4)], 19) & rect(6, 6, 90, 90); core = line([(1, 52), (35, 71.6), (79, -5)], 12) & s; return core, s - core
def close():
    """A cross of two bars with a lit and a shaded side."""
    a, b = bar(12, 12, 84, 84, 18), bar(12, 84, 84, 12, 18); lit = join(a & half(50.5, 45.5, -45, right=True), b & half(45.5, 45.5, 45)); return lit, (a | b) - lit
def warning():
    """The pyramid with a bolt struck through it."""
    p = tri(48, 84.5, 72.7); bolt = poly((50, 30), (62, 30), (54, 48), (65, 48), (38, 80), (44, 58), (33, 58)); return split(p - bolt, 48, 11.8, -72)
def good():
    """The sun comes up over the edge of a world."""
    sun = sector(48, 62, 21, 0, 180); rays = [arc(48, 62, 50 if a == 90 else 47, a - 7, a + 7, 20) for a in (30, 60, 90, 120, 150)]
    return join(sun, rect(6, 67, 90, 75), rays[0], rays[2], rays[4]), join(rays[1], rays[3], rect(24, 80, 72, 88))
def bad():
    """A laurel that has snapped. One leaf is already on the ground."""
    stem = line([(34, 90), (34, 20), (72, 42)], 7); up = both(laurel(31, 84, 28, 15, 118), laurel(31, 56, 28, 15, 118)); down = both(laurel(50, 33, 30, 16, -96), laurel(70, 40, 32, 17, -84)); ground = leaf(54, 86, 32, 15, 0)
    l, r = both(up, down); return join(stem, l), join(r, ground)
def play():
    """A triangle that points right, with a slice cut from its lower edge."""
    p = turn(tri(48, 84, 72), -90, 48, 48); h = half(13, 76, 30); return p & move(h, 0, -7), p - move(h, 0, 0)
def undo():
    """An arrow that turns back. The end of its way lies in the shade."""
    head = poly((18, 24), (48, 6.7), (48, 41.3)); body = arc(48, 54, 36, -95, 90, 13); tail = arc(48, 54, 36, 180, 257, 13); return join(head, body, rect(46, 18, 49, 31)), tail
def back():
    """An arrow head and a level bar."""
    head = poly((6, 48), (56, 48 - 50 * K), (56, 48 + 50 * K)); b = rect(55, 39, 90, 57); cutoff = poly((78, 39), (90, 39), (90, 57), (78 - 18 * K, 57)); return join(head, b - fat(cutoff)), cutoff
def cube(x, y, e):
    """A holoCube on its corner: the top, the left and the right face. (x, y) is its middle."""
    w = e * H; return poly((x, y - e), (x + w, y - e / 2), (x, y), (x - w, y - e / 2)), poly((x - w, y - e / 2), (x, y), (x, y + e), (x - w, y + e / 2)), poly((x + w, y - e / 2), (x, y), (x, y + e), (x + w, y + e / 2))
def save():
    """A holoCube with an arrow down into it."""
    top, l, r = cube(48, 51, 39); arrow = join(rect(40, 6, 56, 20), poly((28, 18), (68, 18), (48, 18 + 20 / K)))
    return join(arrow, cut(l, arrow)), cut(r, arrow)
def trash():
    """A holoCube cut in two."""
    top, l, r = cube(48, 48, 36); l = cut(l, top) ; r = cut(r, top); h = half(48, 48, 60); lit, shade = join(top, l), r
    a = tuple(move(s & h, -5, 3) for s in (lit, shade)); b = tuple(move(s - h, 5, -3) for s in (lit, shade)); return both(a, b)
def exit():
    """An airlock that stands open, and the way out."""
    frame = poly((18, 6), (60, 6), (60, 26), (50, 26), (50, 16), (22, 16), (16, 22), (16, 74), (22, 80), (50, 80), (50, 70), (60, 70), (60, 90), (18, 90), (6, 78), (6, 18)); arrow = join(rect(32, 41, 66, 55), poly((64, 27.2), (90, 48), (64, 68.8)))
    leaf_ = poly((21, 24), (45, 24), (45, 72), (21, 72)); return join(frame, arrow), cut(leaf_, arrow)
def dice():
    """Two dice in the air."""
    def die(x, y, a, pips, s=24): return turn(rect(x - s, y - s, x + s, y + s) - join(*[disc(x + px * 13, y + py * 13, 5.4) for px, py in pips]), a, x, y)
    front = die(36, 60, 15, [(-1, -1), (0, 0), (1, 1)]); return front, cut(die(66, 30, -30, [(-.8, 0), (.8, 0)], 20), front)
def fullscreen():
    """The pyramid grows until it fills the frame."""
    c = poly((6, 6), (32, 6), (32, 15), (15, 15), (15, 32), (6, 32)); c = join(c, flip(c)); c = join(c, turn(c, 180)); l, r = sides(tri(48, 67, 42)); return join(c, l), r
def graphics():
    """A prism takes one light apart."""
    p = tri(46, 76, 58); ray = cut(bar(0, 66, 34, 50, 7) & rect(6, 0, 90, 96), p); out = [cut(bar(52, 44, 100, y, 8) & rect(0, 0, 90, 96), p) for y in (24, 44, 64)]; l, r = split(p, 46, 18, -72); return join(l, ray, out[0], out[2]), join(r, out[1])
def time():
    """A sundial: the dial, its hand cut like the pyramid, and the hours that have gone by."""
    dial = ring(48, 48, 42, 9)
    for a in (0, 60, 120, 180, 240, 300): dial = dial - bar(48, 48, *polar(48, 48, 50, a + 30), GAP)
    hand = poly((48, 18), (56, 55), (40, 55)); return join(dial, hand), cut(sector(48, 48, 28, -90, 90), hand)
def click():
    """Point here and press."""
    tip = 31, 31; p = poly(tip, *[polar(*tip, 60, a) for a in (-30,)], polar(*tip, 41, -60), polar(*tip, 60, -90)); tail = bar(*polar(*tip, 36, -60), *polar(*tip, 66, -60), 12); l, r = split(join(p, tail), *tip, -60)
    return join(r, *[bar(*polar(*tip, 11, a), *polar(*tip, 27, a), 7) for a in (60, 120, 180)]), l
def lesson():
    """The iron ring of the Institute with the wolf of House Mars."""
    head = poly((26, 16), (40, 32), (56, 32), (70, 16), (74, 46), (66, 54), (68, 60), (56, 66), (48, 82), (40, 66), (28, 60), (30, 54), (22, 46)); eye = poly((31, 44), (43, 51), (37, 53), (31, 49)); l, r = sides(head - eye - flip(eye)); return join(cut(ring(48, 48, 42, 8), head), l), r


# ---------------------------------------------------------------- the minor Houses, bare signs that also stand on the marker of the map

def minor_falthe():
    """Falthe: the raven, as on their black and silver."""
    body = poly((6, 33), (20, 21), (27, 11), (39, 8), (50, 14), (58, 30), (66, 46), (90, 82), (70, 76), (50, 74), (34, 66), (26, 52), (24, 38), (19, 36)) - disc(33, 22, 3.6); wing = poly((44, 34), (54, 38), (80, 76), (62, 70), (46, 56)); legs = join(line([(42, 68), (42, 88), (28, 88)], 6), line([(56, 72), (56, 88), (44, 88)], 6))
    return join(cut(body, wing), legs & rect(0, 70, 96, 91)), wing
def minor_arcos():
    """Arcos: the griffin of Europa. The ear tells it from an eagle."""
    head = poly((7, 56), (8, 42), (18, 30), (32, 26), (40, 6), (50, 28), (60, 40), (54, 44), (64, 56), (57, 60), (66, 74), (60, 90), (22, 90), (22, 74), (32, 62), (26, 54), (16, 48), (13, 56)) - poly((28, 36), (42, 39), (34, 44)); w = join(*[poly((64 + i * 4, 40 + i * 16), (90, 14 + i * 21), (90, 27 + i * 21), (72, 52 + i * 14)) for i in range(3)]); return head, cut(w, head)
def minor_thorne():
    """Thorne: the rose, and it has its thorns."""
    petals = [cut(disc(*polar(48, 50, 25, 90 + 72 * i), 17.5), disc(48, 50, 11)) for i in range(5)]
    for i in range(5): petals = [p - bar(48, 50, *polar(48, 50, 60, 126 + 72 * j), GAP) for p in petals for j in ([i] if True else [])]
    t = [poly(polar(48, 50, 44, 126 + 72 * i), polar(48, 50, 24, 126 + 72 * i + 20), polar(48, 50, 24, 126 + 72 * i - 20)) for i in range(5)]; rose = join(*petals); return join(rose, disc(48, 50, 9)), cut(join(*t), rose)
def minor_velocitor():
    """Velocitor: the dragonfly."""
    body = join(disc(48, 15, 9), poly((40, 26), (56, 26), (54, 44), (42, 44)), poly((43.5, 48), (52.5, 48), (51, 90), (45, 90))); up = leaf(42, 33, 38, 15, 168); low = leaf(42, 42, 36, 15, 205); return join(body, cut(join(up, flip(up)), body)), cut(join(low, flip(low)), body, up, flip(up))
def minor_volox():
    """Volox: the swift, which sleeps in the air."""
    wing = poly(*curve([(48, 20), (34, 22), (16, 30), (6, 62), (20, 46), (32, 44), (42, 48)])); body = poly((48, 6), (56, 18), (56, 50), (64, 90), (48, 66), (32, 90), (40, 50), (40, 18)); return sides(join(wing, flip(wing), body))
def minor_trachus():
    """Trachus: the tortoise, slow and hard as the law of the south."""
    s = poly(*[polar(48, 52, 32, 30 + 60 * i) for i in range(6)]); s = af.scale(s, 1, 1.06, origin=(48, 52)); core = poly(*[polar(48, 52, 15, 30 + 60 * i) for i in range(6)]); rim = cut(s, core)
    for i in range(6): rim = rim - bar(48, 52, *polar(48, 52, 50, 30 + 60 * i), 4.5)
    leg = poly((8, 26), (18, 14), (30, 28), (22, 40)); legs = join(leg, flip(leg)); legs = join(legs, af.scale(legs, 1, -1, origin=(0, 52))); head = poly((38, 20), (40, 8), (48, 4), (56, 8), (58, 20)); l, r = sides(rim); return join(l, core, cut(head, s)), join(r, cut(legs, s))
def minor_corialus():
    """Corialus: a horn of stone from the bed of a sea that Mars once had."""
    pts, r0 = [], 42
    def at(t): r = 4 + 32 * (t / 2.2) ** 1.25; return polar(46, 50, r, 360 * t + 10)
    pts = [at(i / 100) for i in range(20, 221)]; horn = ribbon(pts, lambda t: 4 + 17 * t ** 1.4); return horn, NONE
def minor_valii():
    """Valii: the spider."""
    leg = join(line([(42, 38), (24, 26), (24, 6)], 6), line([(42, 42), (16, 38), (6, 18)], 6), line([(42, 46), (16, 54), (8, 76)], 6), line([(42, 50), (26, 64), (28, 90)], 6)); body = join(disc(48, 38, 11), leaf(48, 44, 40, 30, -90)); legs = cut(join(leg, flip(leg)), leaf(48, 44, 40, 30, -90)); return join(body, legs) - tri(48, 66, 9) , NONE
def minor_ran():
    """Ran: the tail of a leviathan that dives under the ice."""
    t = poly(*curve([(48, 32), (40, 20), (24, 14), (6, 16), (12, 32), (28, 40), (38, 46), (42, 54), (40, 64), (36, 70)]), (48, 70)); w = [arc(x, 66, 17, 200, 340, 8) for x in (20, 48, 76)]; l, r = sides(join(t, flip(t))); return l, r
def minor_sarna():
    """Sarna: a tree, as deep as it is high."""
    crown = disc(48, 33, 27); trunk = poly((43, 30), (53, 30), (54, 66), (42, 66)); y = join(bar(48, 50, 30, 30, 5), bar(48, 44, 64, 26, 5), bar(48, 60, 48, 20, 5)); roots = join(line([(46, 64), (28, 72), (14, 90)], 8), line([(48, 64), (48, 90)], 8), line([(50, 64), (68, 72), (82, 90)], 8)); l, r = split(crown - y, 48, 0, 90); return join(l, trunk - rect(0, 0, 96, 58)), join(r, cut(roots, trunk))
def minor_rath():
    """Rath: the scorpion."""
    body = poly((38, 34), (58, 34), (62, 50), (54, 66), (42, 66), (34, 50)); tail = ribbon(curve([(48, 64), (48, 84), (60, 90), (70, 84), (84, 76), (84, 58), (72, 54)]), lambda t: 11 - 4 * t); return join(body, tail), NONE
def minor_tanus():
    """Tanus: the bull."""
    horn = poly(*curve([(34, 36), (20, 38), (6, 28), (10, 6), (16, 20), (26, 24), (38, 22)])); head = poly((36, 22), (60, 22), (66, 40), (60, 62), (60, 78), (54, 90), (42, 90), (36, 78), (36, 62), (30, 40)); ear = poly((27, 42), (10, 46), (14, 56), (31, 54)); eye = poly((37, 46), (45, 50), (40, 53)); l, r = sides(head - eye - flip(eye)); return join(l, horn, flip(horn), ear), join(r, flip(ear))
def minor_caan():
    """Caan: the key to Phobos."""
    bow = disc(48, 30, 24) - tri(48, 19, 25, True); shaft = rect(43, 52, 53, 90); bit = join(rect(26, 66, 45, 74), rect(20, 80, 45, 90)); return join(bow, shaft, bit), NONE
def minor_fabii():
    """Fabii: a lyre, for a House of poets."""
    arm = ribbon(curve([(40, 74), (14, 66), (12, 44), (24, 30), (30, 22), (26, 12), (14, 10)]), lambda t: 13 - 5 * t); box = sector(48, 66, 24, 180, 360); yoke = rect(20, 20, 76, 27); return join(arm, box, yoke), join(flip(arm), *[rect(x - 2, 27, x + 2, 66) for x in (39, 48, 57)])
def minor_grimmus():
    """Grimmus: a fire that nobody lets go out."""
    bowl = sector(48, 56, 32, 180, 360); foot = join(rect(43, 80, 53, 90), rect(28, 83, 68, 90)); f = poly(*curve([(50, 6), (52, 24), (76, 28), (68, 51)]), *curve([(28, 51), (18, 34), (32, 30), (32, 16), (40, 22), (40, 26), (41, 28), (46, 22), (48, 14), (50, 6)])); return join(bowl, foot), f
def minor_faran():
    """Faran: a light on the coast of the Sea of Serpents."""
    tower = poly((38, 38), (58, 38), (66, 90), (30, 90)); lamp = rect(41, 20, 55, 33); roof = tri(48, 15, 10); beam = poly((6, 6), (36, 22), (36, 31), (6, 47)); return join(tower - rect(0, 54, 96, 60) - rect(0, 72, 96, 78), lamp, roof), join(beam, flip(beam))
def minor_barca():
    """Barca: the elephant."""
    ear = poly((30, 18), (12, 14), (6, 30), (10, 52), (24, 62), (32, 50)); head = poly((36, 10), (60, 10), (66, 24), (64, 48), (56, 56), (54, 90), (42, 90), (40, 56), (32, 48), (30, 24)); tusk = poly((32, 56), (39, 60), (36, 74), (22, 80), (30, 70)); eye = rect(37, 34, 42, 39); return join(head - eye - flip(eye), cut(join(tusk, flip(tusk)), head)), cut(join(ear, flip(ear)), head, tusk, flip(tusk))
def minor_rein():
    """Rein: the stag."""
    head = poly((40, 44), (56, 44), (60, 58), (54, 84), (48, 90), (42, 84), (36, 58)); ear = poly((33, 50), (16, 46), (22, 58), (34, 60)); horn = join(line([(43, 44), (34, 34), (18, 28), (10, 6)], 6), line([(34, 34), (32, 8)], 6), line([(20, 29), (6, 32)], 6)); l, r = sides(head); return join(l, horn, flip(horn), ear), join(r, flip(ear))
def minor_severus():
    """Severus: the huge iron sword."""
    blade = poly((48, 6), (62, 20), (62, 62), (34, 62), (34, 20)); guard = poly((14, 64), (82, 64), (82, 78), (72, 72), (24, 72), (14, 78)); l, r = sides(blade); return join(l, guard, rect(43, 72, 53, 84), disc(48, 84, 8)), r
def minor_drusilla():
    """Drusilla: the swan."""
    neck = ribbon(curve([(14, 26), (20, 8), (40, 8), (40, 24), (40, 40), (22, 46), (24, 66)]), lambda t: 9 + 4 * t); body = poly(*curve([(18, 62), (20, 86), (50, 90), (70, 82), (82, 76), (88, 64), (90, 54), (70, 64), (50, 60), (30, 58)])); wing = poly((44, 54), (56, 22), (88, 18), (84, 44), (66, 56)); return join(neck, body), cut(wing, body, neck)
def minor_carthii():
    """Carthii: the shell out of which Venus stepped."""
    fan = join(*[sector(48, 84, 76, a - 11, a + 11) & join(disc(*polar(48, 84, 58, a), 14.5), disc(48, 84, 60)) for a in (30, 60, 90, 120, 150)]); return fan, NONE
def minor_cordovan():
    """Cordovan: the wine that Ganymede pours."""
    body = poly(*curve([(40, 24), (40, 34), (20, 36), (22, 52), (24, 68), (40, 76), (42, 90)]), *reversed([(96 - x, y) for x, y in curve([(40, 24), (40, 34), (20, 36), (22, 52), (24, 68), (40, 76), (42, 90)])])); lip = rect(34, 8, 62, 16); neck = rect(41, 14, 55, 26); arm = line([(38, 14), (18, 14), (18, 40)], 6); l, r = sides(join(body, neck) - rect(0, 48, 96, 53)); return join(l, lip, arm), join(r, flip(arm))
def minor_norvo():
    """Norvo: the fist of ice."""
    f = [poly((20 + i * 15, 14 + (i % 3 == 0) * 4), (32 + i * 15, 14 + (i % 3 == 0) * 4), (32 + i * 15, 40), (20 + i * 15, 40)) for i in range(4)]; return join(*f), NONE
def minor_adriatus():
    """Adriatus: the anchor, for a House that owns harbors and a mountain."""
    eye = ring(48, 17, 11, 6); stock = rect(26, 31, 70, 39); shank = rect(43.5, 26, 52.5, 82); arms = arc(48, 46, 42, 200, 340, 10); fl = poly((6, 48), (26, 60), (8, 70)); return join(eye, stock, shank, arms, fl, flip(fl)), NONE


ICONS = [help, menu, check, close, warning, good, bad, play, undo, back, save, trash, exit, dice, fullscreen, graphics, time, click, lesson,
         minor_falthe, minor_arcos, minor_thorne, minor_velocitor, minor_volox, minor_trachus, minor_corialus, minor_valii, minor_ran, minor_sarna, minor_rath, minor_tanus, minor_caan,
         minor_fabii, minor_grimmus, minor_faran, minor_barca, minor_rein, minor_severus, minor_drusilla, minor_carthii, minor_cordovan, minor_norvo, minor_adriatus]
