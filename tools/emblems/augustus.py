"""House Augustus: the head of a roaring lion, gold on red enamel."""
from relief import *

def face(r):
    """The face from the front, mouth wide open. Half of it is drawn, both() makes the other half."""
    r.stuff = "gold"
    with r.layer(groove=10, reach=6):
        # The masses first: skull, brow, cheeks, muzzle, jaw.
        r.blob(512, 335, 132, 140, 122, 110, k=20)
        r.blob(512, 262, 92, 58, 140, 60, k=30)
        with r.both():
            r.blob(622, 400, 50, 74, 138, 84, turn=14, k=26)                            # cheek bone
            r.stroke("634,430 628,520 606,600 566,676", (34, 30, 26, 24), (30, 28, 26, 24), (84, 80, 76, 84), how="join", k=22)   # the skin of the open jaw
        r.blob(512, 680, 64, 36, 142, 70, k=22)                                         # chin
        r.stroke("512,296 512,360 512,446", (26, 27, 39), (26, 30, 34), (128, 146, 160), how="join", k=16, ridge=.0)
        with r.both():
            r.blob(566, 322, 60, 25, 170, 52, turn=-22, k=18, power=2.3)                 # brow, low at the nose
            r.blob(560, 492, 58, 46, 196, 92, turn=16, k=14)                             # upper lip
        r.blob(512, 484, 26, 34, 186, 60, k=16)
        # The mouth is cut into it.
        r.press("512,526! 548,540 584,556 602,582 596,622 574,652 540,664 512,666 484,664 450,652 428,622 422,582 440,556 476,540", 0, soft=11, floor=26, stuff="mouth", ink=True)
        r.stuff = "tongue"; r.stroke("512,578 512,618 512,654", (20, 30, 24), (20, 22, 18), (34, 50, 66), how="lay", groove=0); r.carve("512,590 512,650", 3, 5)
        r.stuff = "teeth"
        with r.both():
            for x, y, w, l in ((519, 532, 6.6, 17), (533, 536, 7, 19)): r.stroke([(x, y - 8), (x, y + l * .5), (x + .5, y + l)], (w, w, w * .62), (9, 9, 6), 118, groove=3, reach=2, ink=2)
            r.stroke("558,524 562,556 559,584 551,610", lambda t: 14.5 * (1 - t) ** .62 + .6, lambda t: 15 * (1 - t) ** .5 + 1, (124, 128, 118), groove=5, ink=2.5, ridge=.25, lean=-.2)
            for x, y, w, l in ((518, 664, 5.4, 14), (529, 662, 5.4, 15)): r.stroke([(x, y + 8), (x, y - l * .5), (x, y - l)], (w, w, w * .6), (8, 8, 5), 104, groove=3, reach=2, ink=2)
            r.stroke("546,672 550,642 550,620 544,598", lambda t: 12.5 * (1 - t) ** .62 + .6, lambda t: 14 * (1 - t) ** .5 + 1, (108, 116, 110), groove=5, ink=2.5, ridge=.25, lean=-.2)
            r.stroke("576,560 578,574 575,588", (7, 6, 1), (9, 8, 2), 92, groove=3); r.stroke("572,648 575,634 572,622", (7, 6, 1), (9, 8, 2), 86, groove=3)
        r.stuff = "gold"
        with r.both():
            # The rim of the lips, drawn back over the teeth.
            r.stroke("512,519 536,528 566,532 592,548 607,582", (7, 9, 10, 9, 6), (8, 10, 11, 10, 6), (140, 140, 128, 112, 92), k=5, how="join", steep=1.6)
            r.stroke("608,580 606,616 582,656 546,672 512,674", (6, 8, 9, 9, 8), (7, 9, 10, 10, 9), (88, 90, 98, 112, 118), k=5, how="join", steep=1.6)
            # Eye: hollow, ball, lids.
            r.press("536,376 552,344 586,326 622,328 614,362 580,384", 28, soft=18)
            r.stuff = "eye"; r.blob(582, 356, 28, 22, 136, 24, turn=-14, how="lay", groove=3); o = np.linspace(0, 6.3, 32); ring = lambda q, x=583, y=354: np.stack([x + q * np.cos(o), y + q * np.sin(o)], 1); r.carve(ring(12.5), 1.6, 3.0); r.stuff = "pupil"; r.tint(ring(6.6), "pupil"); r.press(ring(6.6), 9, soft=4); r.stuff = "gold"
            r.stroke("533,381 553,347 585,332 626,333", (4, 9, 9.5, 4), (6, 12, 12, 5), (130, 138, 134, 118), groove=6, ink=3, steep=3.4)
            r.stroke("535,383 560,385 592,378 624,339", (3, 6.5, 6.5, 3), (4, 9, 8, 4), (126, 124, 120, 114), groove=5)
            r.carve("534,384 526,402 524,418", (4, 3.4, 1), (9, 6, 1)); r.carve("552,394 582,392 612,374", (2, 3.4, 2), (1, 6, 1))
        # Nose leather.
        with r.both():
            r.plate("512,436 540,432 560,440 558,456 540,470 524,486 512,490", 16, soft=12, base=188, how="lay", groove=5, k=5, ink=2.5)
            r.carve("553,452 540,462 526,461 522,452", (3, 6, 5.5, 2), (6, 19, 18, 4))
            r.raise_("566,444 562,462 546,474", (5, 7, 4), (3, 9, 3))
        r.carve("512,452 512,524", (2, 4), (4, 12))
        with r.both():
            # Snarl: folds beside the nose and between the brows.
            for i, (a, b) in enumerate(((0, 0), (1, 0), (2, 0), (3, 0))):
                y = 420 - i * 17; r.raise_([(536 - i, y + 4), (556, y - 6), (580 - i * 3, y - 2), (594 - i * 5, y + 10)], (3, 5.5, 6, 3), (3, 11 - i, 9 - i, 1)); r.carve([(537 - i, y - 5), (557, y - 15), (578 - i * 3, y - 11), (590 - i * 5, y)], (2, 3, 3, 2), (2, 9 - i, 7 - i, 0))
            r.carve("520,338 526,316 522,288", (3, 5, 3), (3, 11, 2)); r.carve("534,332 542,308 540,282", (2, 4, 3), (1, 8, 1))
            r.carve("598,520 612,480 610,440 596,416", (3, 5, 5, 2), (4, 11, 9, 1))      # from the wing of the nose around the lip
            r.carve("634,560 640,500 652,440", (3, 5, 3), (2, 9, 2))
            for j in range(3):
                for i in range(4 - (j == 2)): x = 540 + i * 15 + j * 4; r.carve([(x, 488 + j * 13 + i * 2.5 - 1), (x + .1, 488 + j * 13 + i * 2.5 + 1)], 3, 7)




def sway(p, q, a=-.12, b=.28):
    """The line of a lock from its root p to its tip q. a and b push its first and last third to the side (positive: clockwise), so it sways like a flame."""
    p, q = np.array(p, float), np.array(q, float); d = q - p; n = np.array([-d[1], d[0]]); return bezier(p, p + d * .34 + n * a, p + d * .70 + n * b, q, n=72)

def lock(r, line, wide, base, strands=6, high=.85, belly=.36, ink=3, **more):
    f = flame(belly, .6, 1.25); r.stroke(line, lambda t: wide * f(t), lambda t: wide * high * (.2 + .8 * f(t)), base, strands=strands, depth=.2, groove=7, reach=4, fade=True, ink=ink, **more)

def tuft(r, p, q, wide, base, a=-.12, b=.28, seed=0):
    """A lock that parts into three: two thin ones that turn away below, the thick one on top."""
    g = np.random.default_rng(seed); p, q = np.array(p, float), np.array(q, float); d = q - p; n = np.array([-d[1], d[0]]) / np.hypot(*d); low = [v - 9 for v in np.atleast_1d(base)]
    for e in (1, -1): at = p + d * g.uniform(.70, .86) + n * e * wide * g.uniform(.95, 1.3); lock(r, sway(p + n * e * wide * .35, at, a + g.uniform(-.05, .05), b + g.uniform(-.02, .12)), wide * .62, low, strands=4)
    lock(r, sway(p, q, a, b), wide, base)

def tier(r, locks, base, a, b, seed):
    """One tier of the mane: root, tip, width. Every second lock lies on top of its neighbors."""
    for i, (x, y, u, v, w) in sorted(enumerate(locks), key=lambda e: (e[0] % 2, e[0])):
        with r.both(): tuft(r, (512 + x, y), (512 + u, v), w, base, a, b, seed + i)

def mane(r):
    """Three tiers, the outer one first. Every tip is placed by hand: the outer ones step over the rim, the gaps between them let the enamel through."""
    r.stuff = "gold"
    tier(r, [(20, 250, 34, 122, 25), (60, 245, 118, 114, 26), (95, 262, 206, 114, 28), (122, 290, 296, 122, 30), (135, 310, 386, 146, 32), (140, 330, 360, 238, 31), (142, 352, 324, 312, 30), (140, 380, 290, 388, 28),
             (134, 410, 256, 460, 27), (126, 440, 222, 530, 25), (116, 474, 188, 598, 23), (104, 510, 154, 664, 21), (92, 556, 118, 726, 19)], (40, 58, 58, 16), -.12, .30, 0)
    tier(r, [(40, 262, 72, 158, 22), (78, 268, 158, 156, 24), (108, 285, 242, 168, 26), (128, 305, 312, 198, 27), (134, 330, 296, 268, 27), (134, 356, 266, 334, 26), (131, 384, 238, 406, 25), (124, 414, 208, 474, 23),
             (114, 446, 178, 540, 22), (104, 480, 148, 604, 20), (92, 520, 118, 664, 18)], (72, 88, 86, 44), -.12, .30, 40)

def ruff(r):
    """The short inner tier that frames the face and lies on the cheeks and the jaw."""
    r.stuff = "gold"
    tier(r, [(92, 262, 160, 212, 18), (106, 285, 206, 238, 20), (112, 312, 216, 296, 21), (110, 342, 200, 356, 20), (106, 374, 182, 416, 20), (100, 406, 164, 472, 19), (95, 440, 146, 528, 18), (92, 476, 128, 584, 17), (88, 514, 108, 638, 16)], (124, 136, 118, 74), -.10, .26, 80)

def beard(r):
    r.stuff = "gold"
    with r.both(): tuft(r, (590, 600), (600, 736), 17, (60, 78, 34), .10, -.24, 1); tuft(r, (574, 650), (572, 790), 20, (74, 90, 36), .16, -.26, 2); tuft(r, (550, 668), (540, 842), 22, (92, 106, 34), .16, -.22, 3)
    tuft(r, (512, 680), (512, 886), 23, (112, 118, 34), .0, .0, 4)

def forelock(r):
    """The hair that stands up over the brow and falls to both sides."""
    r.stuff = "gold"
    with r.both():
        for x0, y0, x1, y1, w, z in ((594, 300, 648, 224, 16, 122), (576, 296, 618, 192, 18, 130), (552, 294, 578, 162, 20, 138), (529, 292, 536, 140, 19, 144)): tuft(r, (x0, y0), (x1, y1), w, (z, z + 12, z + 2, z - 42), -.22, -.16, int(x0))

def fur(r):
    """Short engraved hair that follows the bones of the face."""
    skin = (r.on & (r.S == r._id("gold"))).astype(F)
    way = r.flow([(512, 420, 0, -1), (512, 340, 0, -1), (540, 290, .3, -1), (590, 300, .7, -.7), (560, 324, 1, -.5), (610, 322, 1, -.2), (606, 402, 1, .25), (628, 450, .5, .9), (556, 410, 1, -.35), (536, 490, .8, .5), (560, 490, 1, .25), (592, 506, .9, .6), (512, 690, 0, 1), (560, 684, .6, 1), (606, 620, .3, 1), (540, 440, 1, 0)])
    r.comb(way, 1.25, cv2.GaussianBlur(skin, (0, 0), 2 * r.k) * skin, length=30, grain=1.9)

def draw(r):
    with r.at(512, 370, .9, pivot=(512, 380)): mane(r); beard(r); face(r); fur(r); ruff(r); forelock(r)

import badge as _b
STUFFS = {"gold": ((.98, .60, .19), 1, .25, 0, 1), "rim": ((.93, .55, .17), 1, .22, 0, 1), "teeth": ((.78, .68, .50), 0, .25, 1, .6), "mouth": ((.10, .004, .006), .3, .35, .8, .6), "tongue": ((.42, .016, .018), .6, .32, 1, .6),
          "eye": ((1.0, .66, .16), 1, .16, 1, .2), "pupil": ((.012, .006, .004), .2, .2, 1, 0), "field": ((.36, .008, .014), 1, .30, 1, .35)}
def badge(r, d): r.ground(0, d > -1); _b.rim(r, d, _b.laurel, stud=_b.studs)
def under(r): return _b.rays(r, 512, 392) * 1.1
