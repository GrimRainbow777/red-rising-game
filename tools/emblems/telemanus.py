"""House Telemanus: the head of a fox from the front, red copper and pale gold on dark enamel, in a rim that is plaited like a beard.

Everything is drawn around x = 0, `half` and `mid` put it in the middle of the badge. From the back to the front: outer ruff, ears, ruff, head, crown, cheeks, chest."""
from relief import *

Z = .90                                         # the face is drawn a little larger than it sits in the fur
@contextlib.contextmanager
def half(r, z=1.0):
    """Both halves of the head: x counts from the middle to the side."""
    with r.both(), r.at(512, 380, z, pivot=(0, 380)): yield r
def mid(r, z=1.0): return r.at(512, 380, z, pivot=(0, 380))
def ring(x, y, q, n=36): o = np.linspace(0, math.tau, n, endpoint=False); return np.stack([x + q * np.cos(o), y + q * np.sin(o)], 1)

# ------------------------------------------------ fur
def sway(p, q, a=-.10, b=.24):
    """The line of a lock from its root p to its tip q. a and b push its first and last third to the side (positive: clockwise)."""
    p, q = np.array(p, float), np.array(q, float); d = q - p; n = np.array([-d[1], d[0]]); return bezier(p, p + d * .34 + n * a, p + d * .70 + n * b, q, n=48)

def lock(r, line, wide, base, strands=4, high=.95, belly=.27, ink=3, depth=.15, ridge=.22, groove=7, root=.46, dive=26, **more):
    """A sleek lock: few hairs, a clear back, a long tip. Its root dives below the skin."""
    f = flame(belly, root, 1.08); base = list(np.atleast_1d(base)); base = [base[0] - dive] + (base[1:] or base); r.stroke(line, lambda t: wide * f(t), lambda t: wide * high * (.2 + .8 * f(t)), base, strands=strands, depth=depth, ridge=ridge, groove=groove, reach=4, fade=True, ink=ink, **more)

def tuft(r, p, q, wide, base, a=-.10, b=.24, split=1, low=8, **more):
    """A lock with a thinner one that parts from it below (split 1), above (-1) or on both sides (2)."""
    p, q = np.array(p, float), np.array(q, float); d = q - p; n = np.array([-d[1], d[0]]) / np.hypot(*d); under = [v - low for v in np.atleast_1d(base)]
    for e in () if getattr(r, "gap", None) else {2: (-1, 1), 0: ()}.get(split, (split,)): lock(r, sway(p + n * e * wide * .45, p + d * .80 + n * e * wide * 1.05, a, b + .03), wide * .62, under, strands=3, **more)
    lock(r, sway(p, q, a, b), wide, base, **more)

def tier(r, locks, base, a=-.10, b=.24, split=1, z=1.0, **more):
    """One tier of fur: root, tip, width. Every second lock lies on top of its neighbors."""
    for i, (x, y, u, v, w) in sorted(enumerate(locks), key=lambda e: (e[0] % 2, e[0])):
        with half(r, z): tuft(r, (x, y), (u, v), w, base, a, b, split, **more)
def coat(r, locks, base, a=-.08, b=.20, split=1, **more):
    """A tier that lies like shingles: written from the ear down to the chin, laid from the chin up."""
    for x, y, u, v, w in locks[::-1]:
        with half(r): tuft(r, (x, y), (u, v), w, base, a, b, split, **more)

def back(r):
    """The outer ruff, dark: its tips make the outline. Long and short tips take turns."""
    r.stuff = "back"; coat(r, [(120, 350, 282, 342, 17), (118, 376, 248, 380, 16), (116, 402, 248, 410, 18), (112, 428, 216, 442, 17), (108, 454, 212, 478, 18), (102, 480, 180, 514, 17), (98, 506, 172, 552, 18), (92, 534, 138, 590, 17), (86, 562, 134, 624, 17), (78, 588, 100, 660, 16), (66, 612, 92, 698, 16), (52, 636, 60, 732, 15), (36, 656, 48, 768, 14), (20, 672, 24, 808, 13)], (30, 42, 42, 14))

def ruff(r):
    r.stuff = "ruff"; coat(r, [(112, 346, 252, 322, 16), (112, 370, 240, 360, 17), (110, 394, 222, 396, 17), (108, 416, 214, 432, 17), (104, 440, 190, 468, 17), (100, 464, 176, 504, 17), (96, 490, 152, 546, 17), (90, 516, 134, 586, 16), (84, 544, 110, 628, 16), (76, 570, 92, 668, 15), (64, 596, 72, 706, 15), (48, 620, 53, 742, 14), (32, 640, 35, 778, 13)], (52, 70, 70, 40))

def bib(r):
    """The pale fur below the jaw. It closes to a point. The jaw lies on its roots."""
    r.stuff = "pale"
    coat(r, [(90, 494, 168, 522, 15), (92, 520, 146, 566, 15), (86, 546, 124, 616, 15), (76, 574, 101, 662, 15), (63, 600, 77, 704, 15), (47, 620, 52, 744, 14), (30, 634, 30, 778, 13), (14, 642, 17, 802, 13)], (68, 94, 92, 58))
    with mid(r): lock(r, sway((0, 640), (0, 836), 0, 0), 15, (84, 106, 100, 50))

def cheeks(r):
    """Three wings of pale fur that rise from the cheek, the last one follows the lower lid."""
    r.stuff = "pale"; coat(r, [(62, 452, 218, 398, 16), (66, 470, 204, 436, 16), (66, 488, 186, 474, 15)], (112, 132, 122, 78), root=.12, belly=.40, dive=34)
    with half(r): lock(r, sway((42, 440), (220, 354), .13, .17), 15, (126, 140, 132, 96), root=.14, belly=.40, dive=34)

# ------------------------------------------------ ears
EAR = "58,296! 82,246 134,190 202,140 280,106! 293,150 294,214 282,280 256,336 212,388! 150,372 96,330"
def ears(r):
    """Huge and upright. The shell opens to the front, the pale hair inside grows from its inner edge and sweeps to the tip."""
    r.stuff = "ruff"
    with half(r):
        with r.layer(groove=9, reach=5, ink=5):
            r.plate(EAR, 58, soft=24, base=44, groove=0)
            r.press("104,300 128,248 176,200 226,164 262,146! 268,196 262,256 242,306 206,350 150,350", 0, soft=20, floor=26, stuff="hollow")
            r.tint("214,130! 226,166! 262,146 268,196! 299,196 298,96 260,90", "tip")
        # Hair inside the ear: long locks from the inner edge, the lower ones on top.
        r.stuff = "tuft"
        for p, q, w in (((92, 256), (206, 158), 10), ((92, 280), (241, 149), 14), ((96, 306), (252, 172), 11), ((104, 330), (267, 184), 16), ((120, 350), (262, 230), 12), ((138, 366), (269, 250), 16), ((160, 382), (256, 296), 12), ((182, 394), (250, 320), 14)): tuft(r, p, q, w, (54, 80, 80, 46), -.13, .18, 2, 6)
        # The edges: locks that climb to the dark tip.
        r.stuff = "ruff"
        for p, q, w in (((146, 194), (232, 136), 10), ((104, 236), (182, 164), 12), ((66, 284), (142, 204), 13), ((286, 270), (293, 168), 10), ((270, 316), (293, 214), 12), ((246, 360), (283, 262), 13), ((216, 386), (260, 300), 13)): lock(r, sway(p, q, .06, .10 if q[0] < 240 else -.14), w, (86, 96, 96, 84), strands=4)
        r.stuff = "tip"
        for p, q, w in (((292, 214), (281, 104), 12), ((204, 156), (280, 102), 13), ((246, 158), (281, 104), 11)): lock(r, sway(p, q, .04, 0), w, (88, 100, 104, 96), strands=4)

# ------------------------------------------------ head
def face(r):
    r.stuff = "copper"
    with r.layer(groove=9, reach=6):
        with mid(r, Z):
            r.blob(0, 392, 148, 124, 126, 108, k=20); r.blob(0, 330, 92, 60, 140, 58, k=30)
        with half(r, Z):
            r.blob(90, 474, 62, 60, 136, 70, turn=20, k=30)                                              # cheek, pushed up by the grin
            r.stroke("108,496 98,560 72,624 34,668 0,676", (30, 28, 30, 32, 30), (34, 34, 34, 36, 36), (92, 90, 86, 86, 86), how="join", k=20)     # lower jaw
        with mid(r, Z):
            r.stroke("0,372 0,430 0,500 0,570 0,606", (40, 52, 74, 68, 48), (30, 40, 56, 58, 50), (112, 118, 122, 130, 134), how="join", k=30)     # muzzle
        with half(r, Z):
            r.stroke("50,430 74,470 88,520", (22, 34, 24), (24, 34, 22), (108, 112, 108), how="join", k=34)     # the muzzle grows out of the cheek
            r.stroke("30,628 60,596 82,556 104,520", (18, 24, 22, 12), (20, 24, 22, 12), (126, 116, 112, 108), how="join", k=18)     # the flesh of the lip
            r.blob(30, 606, 42, 42, 184, 76, turn=26, k=20)                                              # upper lip
            r.blob(86, 360, 64, 17, 158, 44, turn=-23, k=18, power=2.2)                                  # brow
        with mid(r, Z): r.stroke("0,300 0,380 0,440 0,510 0,576", (34, 26, 17, 17, 22), (8, 14, 16, 16, 12), (122, 142, 154, 168, 180), how="join", k=14, ridge=.35)     # bridge of the nose
        with half(r, Z):
            r.tint("0,590 24,582! 23,540 24,490 34,452 44,436! 74,446 116,426 176,384! 180,500 130,600 60,730 0,740", "pale")
            r.stuff = "line"; r.stroke("42,434 40,460 46,494 54,520", (4, 7, 5, .6), (3, 5, 4, 1), (134, 146, 150, 146), how="join", k=4); r.stuff = "copper"
        fur(r)
    eyes(r); nose(r); mouth(r)

def fur(r):
    """Short engraved hair that follows the bones of the face."""
    on = (r.H > 0).astype(F); way = r.flow([(512, 560, 0, -1), (512, 420, 0, -1), (512, 330, 0, -1), (560, 330, .4, -1), (620, 330, .9, -.8), (640, 380, 1, -.2), (560, 380, .5, -.9), (540, 500, .15, -1), (566, 480, .8, .5), (600, 470, 1, .1), (620, 520, 1, .6), (560, 560, .6, .9), (540, 610, .9, .3), (512, 672, 1, 0), (540, 668, 1, -.2), (572, 645, .9, -.6), (594, 600, .5, -1), (606, 550, .3, -1)])
    r.comb(way, .4, cv2.GaussianBlur(on, (0, 0), 2 * r.k) * on, length=44, grain=2.0)

def eyes(r):
    """Slanted, with a slit. The lower lid is pushed up by the cheek: he smiles, and he measures you."""
    with half(r, Z), r.at(92, 402, 1.16, turn=-24):
        r.stuff = "copper"; r.press("-56,8 -30,-20 6,-30 42,-22 62,-4 30,18 -16,22", 26, soft=16)
        r.stuff = "eye"; r.blob(1, -4, 50, 27, 140, 30, how="lay", groove=3)
        r.tint(ring(2, -4, 23), "iris"); r.carve(ring(2, -4, 23), 1.6, 3, closed=True); c, s = math.cos(math.radians(24)), math.sin(math.radians(24))
        for i in range(20): a = i * math.tau / 20; r.carve([(2 + q * math.cos(a), -4 + q * math.sin(a)) for q in (10, 20)], (1.6, .8), (1.6, .4))
        r.tint([(2 + x * c - y * s, x * s + y * c - 4) for x, y in ((0, -21), (5, -9), (6.2, 0), (5, 9), (0, 21), (-5, 9), (-6.2, 0), (-5, -9))], "pupil")
        r.stuff = "line"
        r.stroke("-64,22 -48,4 -28,-17 4,-25 34,-19 60,-8 82,-14", (2, 5, 8, 8.5, 7.5, 6, 1), (3, 9, 14, 15, 13, 9, 2), (132, 138, 138, 136, 130, 122, 114), groove=6, ink=3)
        r.stroke("-54,13 -26,19 4,16 32,8 60,-5", (3, 4.5, 5, 4.5, 2), (4, 8, 9, 7, 3), (134, 134, 130, 126, 118), groove=4)
        r.stuff = "copper"; r.stroke("-60,2 -34,-28 4,-37 40,-31 74,-20", (3, 7, 8, 7, 2), (3, 8, 9, 8, 2), (142, 146, 142, 134, 122), k=6, how="join")

def nose(r):
    r.stuff = "nose"
    with mid(r, Z): r.plate("0,568 20,564 34,572 34,588 21,604 0,614 -21,604 -34,588 -34,572 -20,564", 22, soft=14, base=186, groove=6, ink=3)
    with half(r, Z): r.carve("32,585 22,591 12,589 9,583", (3, 6, 5, 2), (5, 16, 14, 3))
    with mid(r, Z): r.carve("0,606 0,640", (2, 3), (3, 10))

def mouth(r):
    """The lip runs from below the nose along the muzzle up into the cheek: a grin. One corner is open and shows a tooth."""
    r.stuff = "pale"
    with mid(r, Z):
        r.stroke("-6,664 -36,670 -64,650 -86,612 -102,568 -112,526", (5, 9, 10, 10, 8, 2), (6, 11, 12, 12, 10, 2), (98, 98, 96, 94, 98, 106), k=8, how="join", steep=1.6)     # lips that touch
        r.carve("0,644 -24,656 -50,647 -73,616 -90,576 -106,532 -120,520", (3, 4, 4.5, 4.5, 4, 4, 2), (12, 16, 18, 18, 16, 12, 2)); r.raise_("-8,636 -40,637 -62,608 -78,570 -93,532", (4, 6, 6, 5, 2), (2, 7, 8, 7, 1))
        r.press("4,644! 28,655 52,642 70,612 86,572 110,524! 110,570 94,620 68,660 38,684 14,680", 0, soft=6, floor=70, stuff="mouth", ink=True)
        r.stuff = "teeth"
        for x, y, l in ((86, 572, 26), (73, 602, 32)): r.stroke([(x - 4, y - 8), (x + 8, y + l * .4), (x + 8, y + l + 3)], lambda t: 9 * (1 - t) ** .7 + .4, lambda t: 10 * (1 - t) ** .5 + 1, 106, groove=3, ink=2, fade=True)
        r.stroke("23,684 22,672 26,655", lambda t: 7 * (1 - t) ** .7 + .4, lambda t: 8 * (1 - t) ** .5 + 1, 94, groove=0, ink=2)
        r.stroke("42,634 51,664 46,702", lambda t: 12 * (1 - t) ** .6 + .5, lambda t: 15 * (1 - t) ** .5 + 1, (124, 142, 134), groove=5, ink=2.5, ridge=.25, fade=True)
        r.stuff = "pale"; r.stroke("0,640 28,648 51,633 69,603 84,565 110,520", (5, 8, 9, 8, 7, 2), (6, 11, 11, 10, 8, 2), (152, 150, 142, 134, 124, 112), k=5, how="join", steep=1.6)
        r.stroke("10,682 38,690 70,665 98,622 113,572 114,524", (3, 6, 7, 7, 6, 2), (4, 8, 9, 9, 8, 2), (96, 96, 96, 96, 98, 106), k=5, how="join", steep=1.6)
    with half(r, Z):
        for row in (((30, 598), (43, 590)), ((25, 614), (38, 609), (50, 594))):
            for x, y in row: r.carve([(x, y - 1), (x + .1, y + 1)], 2.4, 5)

def crown(r):
    """Hair that runs from the brows back over the skull and sweeps out to the ears. The brow lies on the roots."""
    more = dict(root=.14, belly=.34, dive=36)
    r.stuff = "ruff"; tier(r, [(18, 332, 34, 196, 13), (42, 328, 78, 194, 13), (64, 328, 116, 212, 13), (86, 334, 154, 236, 13), (108, 342, 186, 268, 12)], (98, 118, 108, 60), .10, -.26, 2, Z, **more)
    r.stuff = "copper"; tier(r, [(8, 392, 17, 226, 12), (24, 388, 50, 222, 13), (42, 380, 88, 232, 13), (60, 372, 126, 246, 13), (80, 366, 162, 266, 13), (102, 360, 196, 286, 13), (126, 354, 222, 312, 12)], (116, 140, 132, 80), .10, -.26, 1, Z, **more)
    with mid(r, Z): lock(r, sway((0, 424), (0, 250), 0, 0), 12, (140, 152, 142, 104), **more)
    with half(r, Z): r.stroke("20,444 29,412 50,382 84,357 128,343 172,338 208,322", (1, 6, 12, 14.5, 12, 7, .5), (1, 7, 14, 17, 14, 8, 1), (152, 150, 142, 136, 128, 120, 110), strands=5, depth=.16, ridge=.2, groove=7, reach=4, ink=3)

def draw(r):
    back(r); ears(r); ruff(r); bib(r); face(r); crown(r); cheeks(r)

# ------------------------------------------------ one color
def mark(r):
    """The fox in one color: fewer and larger locks than on the relief, the face in few shapes."""
    coat(r, [(110, 346, 284, 338, 25), (110, 392, 252, 408, 25), (106, 440, 218, 476, 25), (98, 494, 178, 550, 24), (86, 546, 140, 622, 23), (70, 596, 100, 696, 22), (42, 632, 58, 766, 21)], 0)
    coat(r, [(90, 510, 146, 536, 17), (84, 548, 118, 602, 17), (62, 600, 76, 690, 17), (25, 636, 32, 786, 20)], 0)
    with mid(r): lock(r, sway((0, 640), (0, 826), 0, 0), 23, 0)
    with half(r):
        r.shape(EAR, 5); r.hole("112,300 134,252 180,206 226,172 258,158! 264,198 256,254 238,300 206,344 150,346")
        for p, q, w in (((92, 284), (236, 168), 17), ((102, 324), (258, 208), 18), ((130, 356), (256, 262), 18)): lock(r, sway(p, q, -.12, .17), w, 0)
    skull = [(0, 296), (50, 286), (100, 296), (160, 318), (214, 336), (200, 372), (150, 400), (0, 400)]
    with mid(r, Z): r.shape(skull + [(-x, y) for x, y in skull[-2:0:-1]], 6)
    face = [(0, 372), (60, 350), (112, 336), (170, 334), (158, 392), (130, 440), (118, 480), (116, 524), (108, 576), (88, 630), (58, 674), (30, 694), (0, 700)]
    with mid(r, Z): r.shape(face + [(-x, y) for x, y in face[-2:0:-1]], 6)
    coat(r, [(78, 456, 214, 402, 18), (82, 486, 190, 468, 18)], 0)
    with half(r): lock(r, sway((50, 440), (222, 352), .13, .17), 18, 0)
    coat_ = [(20, 368, 26, 216, 17), (58, 352, 90, 228, 17), (96, 343, 162, 262, 17), (130, 344, 214, 312, 16)]
    for x, y, u, v, w in coat_[::-1]:
        with half(r, Z): lock(r, sway((x, y), (u, v), .06, -.18), w, 0)
    with mid(r, Z): lock(r, sway((0, 400), (0, 250), 0, 0), 14, 0)
    with half(r, Z):
        r.hole("36,440! 44,410 76,376 122,360 168,350! 146,394 112,422 74,437"); r.cut("28,424 40,378 78,344 124,332 172,328", (1, 5, 6, 6, 1))
        r.shape("64,420! 68,396 94,371 124,365 126,386 106,408 80,419", 0); r.cut("95,362 97,392 92,422", (1, 5.5, 1))
        r.cut("24,574 23,536 25,490 36,448", (3, 5, 5, 1)); r.cut("70,466 80,510 74,548 58,570", (1, 6, 5, 1))
        for x, y in ((42, 603), (57, 594), (36, 622), (53, 614)): r.hole(ring(x, y, 3.6, 12))
    with mid(r, Z):
        r.hole("0,566 20,561 38,570 38,590 23,608 0,620 -23,608 -38,590 -38,570 -20,561"); r.cut("0,612 0,648", 3.5)
        r.cut("0,644 -24,658 -52,648 -75,616 -92,576 -108,532 -126,512", (4, 6, 7, 7, 6, 5, 1))
        r.hole("-2,642! 28,655 52,642 70,612 86,572 114,514! 114,570 98,624 72,666 40,688 14,680")
        r.line("42,632 53,660 48,698", lambda t: 13 * (1 - t) ** .6 + .5, 5); r.line("76,584 88,610 87,626", lambda t: 9 * (1 - t) ** .7 + .4, 4)

def small(r):
    """For 16 to 40 pixels: two great ears, two slanted eyes, the mask and the nose."""
    def h(p): return [(x, y) for x, y in p] + [(1024 - x, y) for x, y in p[::-1]]
    q = [tuple(v) for v in curve("512,336 590,318 640,250 740,130 906,8! 948,150 930,300 902,400! 1000,452! 930,520 896,540! 948,610! 858,668 820,684! 846,762! 752,800 700,806! 690,880! 600,930 512,1016!")]; r.shape(h(q), 0)
    with r.both():
        r.hole("690,330! 760,224 862,132! 880,240 846,356! 770,372")
        r.hole("574,590! 604,510 690,452 806,436! 772,530 690,590")
        r.cut("574,612 566,700 582,776", (3, 12, 4))
        r.cut("836,560 760,640 690,680 640,760", (3, 13, 12, 3))
    r.hole("512,776 560,770 596,796 578,846 512,888 446,846 428,796 464,770")

# ------------------------------------------------ badge
import badge as _b
STUFFS = {"back": ((.44, .095, .040), 1, .34, 0, 1.1), "ruff": ((.78, .185, .065), 1, .33, 0, 1.05), "copper": ((.93, .29, .108), 1, .35, 0, 1), "pale": ((1.0, .71, .36), 1, .34, 0, 1), "tuft": ((1.0, .68, .33), 1, .32, 0, 1), "tip": ((.22, .085, .038), 1, .30, 0, .9), "hollow": ((.10, .018, .010), .8, .45, 0, .8),
          "line": ((.10, .030, .016), 1, .28, 0, .6), "nose": ((.105, .048, .034), .9, .30, .35, .5), "mouth": ((.05, .004, .004), .2, .6, .1, .6), "teeth": ((.86, .78, .62), 0, .25, 1, .5), "eye": ((.05, .018, .010), .2, .35, .5, .2), "iris": ((1.0, .44, .025), .15, .22, 1, 0), "pupil": ((.012, .006, .004), .2, .2, 1, 0),
          "rim": ((.50, .265, .115), 1, .27, 0, 1), "plait": ((.44, .135, .055), 1, .36, 0, 1.2), "clasp": ((1.0, .66, .27), 1, .22, 0, 1), "field": ((.050, .024, .008), 1, .30, .3, .5), "channel": ((.022, .012, .008), .8, .3, 1, .5)}
LIGHT = 1.4

def plait(r, long=54.0, swing=6.9):
    """Three strands of hair, plaited, all around in the channel. Rings hold them, as in a beard."""
    r.stuff = "plait"; keep = r.mark.copy()
    for leg in _b.run(24.5, step=2.0):
        p, a = leg; n = np.stack([-np.sin(np.radians(a)), np.cos(np.radians(a))], 1); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))]); turns = max(1, round(l[-1] / long)); w = l / l[-1] * turns * math.tau; one = len(p) / turns / 2
        for i in range(3):
            f = w + i * math.tau / 3; q = p + n * (swing * np.sin(f))[:, None]; z = 24 + 7 * np.sin(2 * f)
            for j in range(turns * 2):
                u, v = int(j * one), min(len(p), int((j + 1) * one) + 2)
                if v - u < 3 or not _b.free(*p[(u + v) // 2]): continue
                with r.both(): r.stroke(q[u:v], 5.5, 9.5, (lambda t, h=z[u:v]: np.interp(t, np.linspace(0, 1, len(h)), h).astype(F)), groove=0, ridge=.3, steep=2.2)
    r.stuff = "clasp"
    for leg, at in zip(_b.run(24.5, step=2.0), ((.36, .80), (.42, 1.0))):
        for t in at:
            i = min(len(leg[0]) - 1, int(t * len(leg[0]))); x, y = leg[0][i]
            with r.both(), r.at(x if t < 1 else 512, y, turn=leg[1][i]):
                for u, w, h in ((-9, 4, 50), (0, 6.5, 54), (9, 4, 50)): r.stroke([(u, -11.5), (u, 0), (u, 11.5)], w, 14, h - 14, groove=3, reach=2)
    r.mark = keep

def rim(r, d):
    k = [(0, 6), (2, 25), (4, 33), (6.5, 36), (9, 32), (11, 22), (12.5, 13), (36.5, 13), (37.5, 22), (39.5, 37), (42, 41), (44.5, 30), (_b.RIM, 12), (_b.RIM + 1.5, 0)]; x, y = zip(*k); at = np.linspace(-2, 50, 1041)
    fine = cv2.GaussianBlur(np.interp(at, x, y, left=6, right=0).astype(F).reshape(1, -1), (0, 0), 12).ravel(); on = d < _b.RIM + 1.2; new = np.where(on, np.interp(d, at, fine), LOW).astype(F); up = new > r.H
    r.H = np.maximum(r.H, new); r.S[up & on] = r._id("rim"); r.S[up & (d > 11.8) & (d < 37.2)] = r._id("channel"); plait(r); _b.bosses(r)

def badge(r, d): r.ground(0, d > -1); rim(r, d)
def under(r): return _b.rays(r, 512, 440, 90, 16, .5) * .6
