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
            r.stroke("557,528 560,566 552,606", (13, 11.5, 1.2), (15, 14, 2), (124, 126, 118), groove=5, ink=2.5)
            for x, y, w, l in ((518, 664, 5.4, 14), (529, 662, 5.4, 15)): r.stroke([(x, y + 8), (x, y - l * .5), (x, y - l)], (w, w, w * .6), (8, 8, 5), 104, groove=3, reach=2, ink=2)
            r.stroke("548,668 551,634 546,600", (11.5, 10, 1.2), (14, 13, 2), (108, 114, 108), groove=5, ink=2.5)
            r.stroke("576,560 578,574 575,588", (7, 6, 1), (9, 8, 2), 92, groove=3); r.stroke("572,648 575,634 572,622", (7, 6, 1), (9, 8, 2), 86, groove=3)
        r.stuff = "gold"
        with r.both():
            # The rim of the lips, drawn back over the teeth.
            r.stroke("512,519 536,528 566,532 592,548 607,582", (7, 9, 10, 9, 6), (8, 10, 11, 10, 6), (140, 140, 128, 112, 92), k=5, how="join", steep=1.6)
            r.stroke("608,580 606,616 582,656 546,672 512,674", (6, 8, 9, 9, 8), (7, 9, 10, 10, 9), (88, 90, 98, 112, 118), k=5, how="join", steep=1.6)
            # Eye: hollow, ball, lids.
            r.press("540,372 556,346 586,334 614,336 606,362 578,378", 26, soft=16)
            r.stuff = "eye"; r.blob(580, 357, 23, 18, 132, 22, turn=-14, how="lay", groove=3); r.stuff = "gold"
            r.stroke("538,376 556,350 584,338 618,340", (4, 8, 8, 4), (6, 10, 10, 5), (128, 132, 128, 116), groove=5, ink=3)
            r.stroke("540,378 562,378 588,373 616,346", (3, 6, 6, 3), (4, 8, 7, 4), (124, 122, 118, 112), groove=4)
            r.carve("540,378 530,396 527,412", (4, 3.4, 1), (9, 6, 1))
            r.carve((580 + 8 * np.cos(np.linspace(0, 6.3, 24)))[:, None] * [1, 0] + (356 + 8 * np.sin(np.linspace(0, 6.3, 24)))[:, None] * [0, 1], 1.4, 2.2); r.blob(580, 356, 1, 1, 100, 1); r.press([(580 + 4.6 * math.cos(a / 3), 356 + 4.6 * math.sin(a / 3)) for a in range(19)], 14, soft=3)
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


def side(y):
    """Half the inner width of the badge at a height."""
    return max(0.0, 395 * (1 - (y - 165) / 690))

def lock(r, x, y, turn, long, curl, wide, base, strands=6, high=None, ink=3, **more):
    """One lock of the mane: root, direction in degrees (0 right, 90 down), length, curl (positive clockwise), half width."""
    d = lambda a: np.array([math.cos(math.radians(a)), math.sin(math.radians(a))]); p = np.array([x, y], float)
    a, b, c = p + d(turn - curl * .55) * long * .36, p + d(turn - curl * .35) * long * .74, p + d(turn + curl * .25) * long
    f = flame(.34, .62, 1.25); r.stroke(bezier(p, a, b, c, n=64), lambda t: wide * f(t), (lambda t: (high or wide * .8) * (.25 + .75 * f(t))), base, strands=strands, depth=.2, groove=6, reach=4, ink=ink, **more)

def reach(x, y, turn, over):
    """How far it is from a point to the edge of the field in a direction."""
    u, v = math.cos(math.radians(turn)), math.sin(math.radians(turn)); l = 0
    while l < 500 and y + v * l > 165 and x - 512 + u * l < side(y + v * l): l += 4
    return l + over

def ring(r, a, b, count, start, end, part, over, wide, base, curl, sweep, seed):
    """One tier of the mane around the face, as pairs left and right."""
    g = np.random.default_rng(seed)
    for i in sorted(range(count), key=lambda i: -i % 3):
        t = (i + g.uniform(-.18, .18)) / (count - 1); w = start + (end - start) * t; x, y = 512 + a * math.cos(math.radians(w)), 392 + b * math.sin(math.radians(w)); turn = w + sweep(t); s = 1 if i % 4 != 2 else -.55
        l = reach(x, y, turn, over) * part * g.uniform(.86, 1.06)
        with r.both(): lock(r, x, y, turn, l, curl(t) * s, wide * g.uniform(.86, 1.12) * (1 - .22 * t), base)

def mane(r):
    r.stuff = "gold"
    ring(r, 150, 160, 12, -84, 64, 1.0, 16, 31, (34, 50, 12), lambda t: 62 - 20 * t, lambda t: -4 + 20 * t, 3)
    ring(r, 140, 150, 11, -78, 66, .74, 10, 29, (62, 78, 34), lambda t: 66 - 20 * t, lambda t: -2 + 22 * t, 7)

def ruff(r):
    r.stuff = "gold"
    ring(r, 122, 146, 12, -70, 62, .5, 6, 23, (92, 104, 62), lambda t: 60, lambda t: 4 + 24 * t, 11)

def beard(r):
    r.stuff = "gold"
    with r.both():
        for x, y, turn, l, c, w, b in ((560, 640, 96, 150, 50, 24, (50, 60, 16)), (548, 664, 100, 160, -46, 24, (66, 76, 20)), (530, 676, 92, 178, 40, 24, (82, 92, 26))): lock(r, x, y, turn, l, c, w, b)
    lock(r, 512, 690, 90, 176, 0, 22, (104, 108, 34), strands=6)

def draw(r): mane(r); ruff(r); beard(r); face(r)
