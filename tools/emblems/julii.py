"""House Julii: a sun that weeps, pierced by a spear, fiery orange and gold on black enamel."""
from relief import *
import badge as _b

SUN = np.array([512., 414.])                    # the middle of all rays

# ------------------------------------------------ helpers
def mirrored(half): p = curve(half, fine=14); return np.concatenate([p, [(1024 - x, y) for x, y in p[::-1][1:-1]]])

def ride(r, line, wide, high, sink=0.0, **more):
    """A stroke that lies on the surface that is there, whatever its form: tears, brows, cracks."""
    p = line if isinstance(line, np.ndarray) else curve(line)
    if r.H.size == 1: return r.stroke(p, wide, high, **more)
    old = r.frames
    for m, z in old:
        q = r._map(m, p) * r.k; h = r.H[np.clip(q[:, 1].astype(int), 0, r.n - 1), np.clip(q[:, 0].astype(int), 0, r.n - 1)] / z; h = np.where(h < 0, 0, h).astype(F); l = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))]); l /= l[-1]
        h = cv2.GaussianBlur(np.interp(np.linspace(0, 1, 60), l, h).astype(F).reshape(1, -1), (0, 0), 2).ravel(); r.frames = [(m, z)]
        r.stroke(p, wide, high, (lambda t, h=h: np.interp(t, np.linspace(0, 1, 60), h).astype(F) - sink), **more)
    r.frames = old

def polar(a, d): a = math.radians(a); return SUN + d * np.array([math.sin(a), -math.cos(a)])
_edge = _b.outline()
def reach(a, gap=0.0):
    """How far it is from the middle of the sun to the inner edge of the rim (less a gap), a in degrees from the top."""
    d = np.arange(40, 640, 2.0); p = np.array([polar(a, x) for x in d]); q = np.vstack([_edge, _edge[:1]]); best = np.full(len(d), 1e9)
    for u, v in zip(q[:-1], q[1:]): e = v - u; t = np.clip(((p - u) @ e) / (e @ e), 0, 1); best = np.minimum(best, np.hypot(*(p - u - t[:, None] * e).T))
    out = np.nonzero(best < _b.RIM + 2 + gap)[0]; return d[out[0]]

def flicker(p, q, s, hook=1.0):
    """The line of a tongue of fire from p to q: it bows out, swings back and curls at its tip. s: how much, its sign the side."""
    p, q = np.array(p, float), np.array(q, float); d = q - p; n = np.array([-d[1], d[0]]); return bezier(p, p + d * .26 - n * .20 * s, p + d * .55 + n * .05 * s, p + d * .72 + n * .62 * s * hook, p + d * 1.10 + n * .30 * s * hook, q, n=64)

def tongue(r, line, wide, base, strands=5, high=.8, belly=.26, licks=(), root=.55, sharp=1.15, **more):
    """A tongue of fire. base: its height from root to tip. licks: smaller flames (place on the line, side, length) that part from it."""
    f = flame(belly, root, sharp); base = np.atleast_1d(base).astype(float); l = np.hypot(*np.diff(line, axis=0).T).sum(); n = len(line)
    for at, side, long in () if getattr(r, "gap", None) else licks:
        i = int(at * n); d = line[i] - line[i - 3]; d /= np.hypot(*d); m = np.array([-d[1], d[0]]) * side; p = line[max(0, i - 8)]; q = p + d * long * l * .92 + m * (wide * .75 + long * l * .42); g = flame(.3, .7, 1.1)
        r.stroke(bezier(p, p + d * long * l * .5 + m * wide * .55, p + d * long * l * .62 + m * long * l * .52, q, n=40), lambda t: wide * .56 * g(t), lambda t: wide * .56 * high * (.25 + .75 * g(t)), float(key(base, np.array([at], F))[0]) - 5, strands=3, depth=.2, groove=5, reach=3, fade=True, ink=3)
    r.stroke(line, lambda t: wide * f(t), lambda t: wide * high * (.2 + .8 * f(t)), base, strands=strands, depth=.2, groove=7, reach=4, fade=True, ink=3, **more)

def blade(r, a, d0, d1, wide, base, high=1.0):
    """A straight ray: a long blade with an edge in the middle and two engraved lines."""
    p, q = polar(a, d0), polar(a, d1); w = lambda t: wide * np.maximum(0, 1 - np.clip(t, 0, 1) ** 1.5) ** 1.05
    r.stroke(np.array([p, q]), w, lambda t: high * (w(t) + 2), base, groove=7, reach=4, ridge=1.0, ink=3); d = q - p; n = np.array([-d[1], d[0]]) / np.hypot(*d) * wide
    for e in (1, -1): r.carve(np.array([p + d * .25 + n * e * .56, p + d * .55 + n * e * .40, p + d * .86 + n * e * .10]), (1.5, 1.3, .6), (2.4, 2.2, .5))

# ------------------------------------------------ the crown of rays
def crown(r):
    """The two outer layers: straight blades and long curling tongues between them. The longest ones fill the upper corners."""
    r.stuff = "outer"
    with r.both():
        for a, b, gap, w, s in ((24, 24, 14, 19, .36), (43, 43, 30, 23, .32), (66, 65, 40, 24, -.30), (84, 85, 26, 21, .36), (102, 103, 22, 19, .38), (121, 122, 20, 18, .38), (140, 141, 24, 16, .38), (157, 157, 34, 12, .34)):
            tongue(r, flicker(polar(a, 104), polar(b, reach(b, gap)), s), w, (30, 46, 40, 18), licks=((.36, 1, .30), (.50, -1, .28)), sharp=.95)
    r.stuff = "blade"
    with r.both():
        for a, gap, w in ((14, -2, 19), (33, -4, 25), (54.4, 10, 35), (75, 7, 29), (93, 6, 26), (112, 6, 24), (131, 8, 21), (149, 13, 17)): blade(r, a, 110, reach(a, gap), w, (52, 44, 20))

def halo(r):
    """The inner layer behind the jaw: short flames that frame the lower face."""
    r.stuff = "inner"
    with r.both():
        for a, b, d, w, s in ((112, 112, 180, 15, .36), (126, 126, 176, 14, .36), (140, 139, 178, 13, .36), (153, 151, 190, 12, .34), (165, 162, 206, 10, .3)):
            tongue(r, flicker(polar(a, 68), polar(b, d), s), w, (62, 84, 72, 44), belly=.44, root=.30, licks=((.50, 1, .30),))

LOCKS = [("516,246 528,218 548,198 566,176 562,156", 12, "inner"), ("517,254 540,230 576,214 610,206 634,186 634,164", 15, "inner"), ("518,262 548,242 592,236 636,240 674,226 694,196", 17, "light"), ("518,271 552,256 598,262 642,282 692,280 732,252", 18, "inner"),
         ("630,424 642,454 654,480 680,496 706,486", 12, "inner"), ("626,372 644,406 656,436 686,452 720,438", 14, "light"), ("604,322 628,350 652,374 686,390 728,370", 15, "inner"), ("518,281 556,274 598,294 632,326 676,338 724,312", 17, "light")]
def hair(r):
    """Hair of fire, parted where the spear goes in. It sweeps along the brow and flares out at the temples."""
    with r.both():
        for i, (line, w, stuff) in enumerate(LOCKS): r.stuff = stuff; tongue(r, curve(line, fine=14), w, [h + (0, 0, 0, 0, -14, -8, -8, 6)[i] for h in (134, 140, 122, 96, 66)], strands=6, belly=.42, root=.18, high=.75, licks=((.50, -1, .26), (.66, 1, .20)) if i < 4 else ((.70, 1, .22),))

# ------------------------------------------------ the face
FACE = "512,250 560,254 602,280 626,322 633,372 628,422 614,470 592,516 564,556 538,576 512,581"
def face(r):
    """A cold, beautiful face from the front, the eyes half closed. The masses are swellings of one smooth oval, so that nothing shows a seam."""
    r.stuff = "skin"; up = r.raise_
    with r.layer(groove=12, reach=7, ink=6):
        r.plate(mirrored(FACE), 98, soft=104, base=42, blur=10)
        up("478,306 546,306", 42, 7); r.carve("512,368 512,330 512,300", (10, 14, 10), (3, 2, 0))
        with r.both():
            up("532,374 552,356 590,350 622,366", (8, 12, 13, 10), (6, 9, 9, 4)); up("566,452 590,438 612,420", (18, 22, 18), (6, 13, 9))      # brow, cheek bone
            r.carve("626,452 604,488 578,528", (10, 22, 14), (1, 8, 2)); up("596,520 566,556", (8, 12), (2, 5))                                  # hollow of the cheek, jaw
        up("494,508 530,508", 28, 9); up("504,561 520,561", 17, 14)                                                                               # mouth, chin
        # Eyes: socket, ball, iris, then the heavy upper lid that hangs over half of it.
        with r.both():
            r.press("531,394 542,374 574,361 610,364 628,384 612,410 576,424 544,414", 22, soft=26); r.carve("532,372 528,396 534,430", (4, 9, 6), (3, 9, 1))
            r.stuff = "eye"; r.blob(576, 401, 40, 22, 136, 20, how="lay", groove=2)
            o = np.linspace(0, 6.3, 32); ring = lambda q, x=574, y=400: np.stack([x + q * np.cos(o), y + q * np.sin(o)], 1); r.tint(ring(14), "iris"); r.carve(ring(14), 1.8, 4); r.tint(ring(6), "pupil"); r.stuff = "skin"
            r.plate("533,403 543,385 562,372 588,367 610,374 622,388! 606,394 588,396 568,398 548,402", 17, soft=18, base=130, how="lay", groove=6, reach=4)
            r.stroke("536,408 554,417 578,421 602,414 620,394", (2, 4.5, 5.4, 4.4, 2), (3, 6, 8, 7, 3), (128, 130, 132, 130, 128), groove=3, k=5, how="join")
            r.carve("538,382 558,367 588,361 614,369 628,384", (1, 2.6, 3, 2.6, 1), (1, 6, 7, 6, 1))
        # Nose: a straight ridge that grows out of the brows.
        up("512,338 512,374 512,410 512,440 512,456", (18, 11, 9, 10, 12), (0, 17, 29, 35, 38), sharp=.22); up("511,460 513,460", 12, 10)
        with r.both():
            up("527,466 529,468", 8, 19); r.carve("518,476 526,475 534,478", (2, 4.6, 2), (2, 15, 3)); r.carve("538,454 543,465 540,477", (1, 2.8, 1.6), (1, 7, 4)); r.carve("544,482 557,496 564,510", (2, 6, 3), (1, 5, 1))
        r.carve("512,480 512,492", (4, 7), (5, 3))
        # Mouth: full, closed, the corners a little down.
        r.stuff = "lips"
        r.plate(mirrored("512,499 521,493.5 531,496 546,503 561,513 540,513 524,511 512,514"), 9, soft=8, base=152, how="lay", groove=3)
        r.plate(mirrored("512,515 524,512 540,514 555,514 544,526 528,533 512,535"), 13, soft=12, base=149, how="lay", groove=3)
        r.stuff = "skin"; r.carve(np.array([(1024 - x, y) for x, y in curve("512,514 524,511 540,512 558,513 567,517")][::-1] + list(curve("512,514 524,511 540,512 558,513 567,517")[1:])), (2, 2.4, 2.6, 2.4, 2), (8, 11, 12, 11, 8)); r.carve("490,542 512,544 534,542", (4, 8, 4), (1, 6, 1))
        # Brows and lashes in darker metal.
        with r.both():
            r.stuff = "lash"; ride(r, "531,405 548,402 568,399 588,397 606,394 622,387 634,376", (1.4, 2.8, 3.2, 3.2, 3.2, 2.6, .6), (3, 5, 5, 5, 5, 4, 2), sink=2, groove=2, reach=2)
            r.stuff = "brow"; ride(r, "527,381 540,363 568,349 600,345 626,356 642,376", (3, 7.5, 8, 7, 4.5, .8), (5, 9, 10, 9, 6, 2), sink=2, strands=4, depth=.25, groove=5)

def tears(r):
    """Molten gold: it runs from the eyes over the cheeks and gathers in drops. The two sides are not alike."""
    r.stuff = "tear"
    run = lambda line, w, d: ride(r, line, w, d, sink=3, groove=6, reach=3, ink=3)
    run("582,418 588,444 593,470 591,502 580,528 564,546", (3.5, 5, 5.5, 5, 5, 9), (7, 8, 8, 8, 8, 13)); run("552,415 548,438 551,462 561,484", (2, 3.4, 3.6, 7), (4, 6, 6, 10))
    run("442,418 437,444 433,468 438,496 449,522", (3.5, 5, 5, 5, 9.5), (7, 8, 8, 8, 13)); run("414,408 407,430 405,454", (2, 3.4, 7), (4, 6, 10))

# ------------------------------------------------ the spear
def shaft(r):
    """The shaft comes from above over the crown and goes in where the hair parts. The brow is cracked, and it glows in the cracks."""
    r.stuff = "crack"
    for line, w in (("512,280! 507,298! 515,312! 509,327! 512,342", 2.6), ("505,282! 494,293! 492,305! 479,314! 474,328", 2.1), ("519,282! 531,292! 533,303! 548,311! 552,322", 2.1), ("493,304! 496,315! 491,324", 1.2), ("533,302! 530,313! 536,322", 1.2), ("514,311! 521,318! 520,327", 1.2), ("480,313! 470,312! 464,317", 1.1)):
        p = curve(line); d = np.gradient(p, axis=0); d /= np.hypot(*d.T)[:, None] + 1e-6; n = np.stack([-d[:, 1], d[:, 0]], 1) * (w * (1 - np.linspace(0, 1, len(p))) ** .6 + .3)[:, None]
        r.carve(p, (w * 1.7, w * 1.3, .7), (9, 7, 2), sharp=.5); r.tint(np.concatenate([p + n, (p - n)[::-1]]), "crack")
    r.stuff = "skin"
    for a, l in ((100, 15), (135, 17), (170, 13), (205, 14), (240, 17), (275, 15)):                 # torn metal around the hole
        c, q = math.cos(math.radians(a - 5)), math.sin(math.radians(a - 5)); r.stroke([(512 + c * 5, 276 + q * 5), (512 + c * l, 276 + q * l)], (6, 5, .6), (9, 9, 2), (150, 146), ridge=.7, groove=3, reach=2, ink=2)
    r.stuff = "spear"; r.stroke("512,84 512,176 512,276", 8.5, 12, (66, 130, 150), groove=9, reach=5, ink=5)
    for y in range(119, 266, 9): r.carve([(504, y + 5), (520, y - 4)], 1.5, 2.6)
    r.stuff = "trim"
    for y, w, z in ((94, 12, 78), (107, 11, 86), (186, 12, 136), (196, 10, 138)): r.stroke([(512 - w + 5, y), (512 + w - 5, y)], 5, 10, z, groove=4, reach=2, ink=3)
    r.stuff = "spear"; r.plate("512,54! 521,70 518,88 506,88 503,70", 20, soft=10, base=52, sharp=True, how="lay")

def point(r):
    """The head of the spear comes out below the chin and points into the tip of the triangle."""
    r.stuff = "spear"; r.stroke("512,560 512,656", (10, 9), 14, (70, 62), groove=8, reach=4, ink=5)
    with r.both(): r.plate("514,650 534,646 552,634 563,612! 570,641 555,664 534,674 514,673", 15, soft=10, base=52, sharp=True, how="lay", ink=4)
    r.plate(mirrored("512,650 524,656 537,678 547,708 545,742 534,790 523,842 512,889!"), 34, soft=32, base=40, sharp=True, tilt=(0, .11), how="lay", groove=8, reach=5, ink=5)
    with r.both(): r.carve("520,674 532,708 530,748 516,828", (1, 2.2, 2.2, .6), (1, 4, 4, 1))
    r.stuff = "trim"
    for y, w, z in ((614, 13, 74), (626, 11, 72), (658, 12, 72)): r.stroke([(512 - w + 5, y), (512 + w - 5, y)], 5, 10, z, groove=4, reach=2, ink=3)
    r.stuff = "tear"; ride(r, "503,664 498,700 502,742 499,772", (3, 4.4, 3.4, 8), (5, 7, 6, 11), sink=2, ink=3); ride(r, "520,664 525,692 523,716", (2.6, 3.4, 6.6), (5, 6, 9), sink=2, ink=3)

BIG = dict(x=512, y=300, size=1.06, pivot=(512, 300))      # the head is a little larger than it was drawn
def draw(r):
    crown(r)
    with r.at(**BIG): halo(r)
    point(r)
    with r.at(**BIG): face(r); hair(r)
    shaft(r)
    with r.at(**BIG): tears(r)

def mark(r):
    """The sun in one color: rays, hair and spear from the relief, the face in few large shapes."""
    crown(r)
    with r.at(**BIG): halo(r)
    point(r)
    with r.at(**BIG): features(r); hair(r)
    shaft(r)
    with r.at(**BIG): r.cut("512,300! 507,312! 515,322! 511,338", (4, 3.4, 2.4, .8)); r.cut("498,296! 490,306! 476,318", (3.4, 2.6, .8)); r.cut("526,296! 534,306! 550,316", (3.4, 2.6, .8)); tears(r)

def features(r):
    """The face in one color."""
    r.shape(mirrored(FACE), 7)
    with r.both():
        r.cut("529,384 541,364 570,350 601,347 627,358 641,378", (3, 8, 9, 8, 6, 1))                                               # brow
        r.hole("531,407! 548,402 570,400 592,397 622,388! 610,408 584,420 554,417"); r.shape("560,402 588,399 586,410 574,415 563,411", 0)      # the open slit of the eye
        r.cut("541,389 562,374 590,369 616,378", (1, 2.6, 2.6, 1)); r.cut("531,392 529,424 527,444", (.6, 3, .6)); r.cut("542,453 547,466 540,479 527,481 517,476", (1, 3.4, 4, 4, 2))
        r.cut("626,460 606,494 580,526", (.6, 4, .6))
    r.hole(mirrored("512,499 521,493 531,495 546,502 564,513 540,511 524,509 512,511")); r.hole(mirrored("512,518 524,516 540,517 556,517 545,529 528,536 512,538")); r.cut("494,549 512,552 530,549", (.8, 3, .8))

def small(r):
    """For 16 to 40 pixels: a disk with two half closed eyes that weep, broad rays, the spear above and below."""
    o = np.linspace(0, 6.2832, 60, endpoint=False); C = np.array([512, 452.]); at = lambda a, d: C + d * np.array([math.sin(math.radians(a)), -math.cos(math.radians(a))])
    with r.both():
        for a, d, w in ((26, 470, 74), (54, 610, 84), (83, 500, 74), (111, 450, 66), (139, 420, 56)): r.stroke(np.array([at(a, 236), at(a, d)]), lambda t, w=w: w * (1 - t) + .5, ink=16)
    r.shape(np.stack([C[0] + 250 * np.cos(o), C[1] + 256 * np.sin(o)], 1), 13)
    r.shape("476,-30! 548,-30! 548,236! 476,236!", 24); r.shape("512,1050! 400,800 440,690! 584,690! 624,800", 26)
    with r.both(): r.hole("550,414! 594,436 640,444 690,434 738,404! 726,458 690,490 640,500 590,488"); r.hole("648,520! 664,570 682,610 678,646 648,664 618,646 614,610 632,570")
    r.hole("432,618! 478,596 512,606 546,596 592,618! 552,650 512,660 472,650")

# ------------------------------------------------ metal and enamel
STUFFS = {"blade": ((1.0, .34, .050), 1, .24, 0, 1.0), "outer": ((.78, .13, .018), 1, .27, 0, 1.0), "inner": ((1.0, .27, .036), 1, .28, 0, 1.0), "light": ((1.0, .39, .075), 1, .28, 0, 1.0), "skin": ((1.0, .63, .26), 1, .34, 0, .8), "lips": ((.95, .36, .10), 1, .26, 0, .7), "lash": ((.16, .03, .01), 1, .3, 0, .5),
          "tear": ((1.0, .43, .050), 1, .14, 0, .1), "trim": ((1.0, .66, .20), 1, .20, 0, .9), "brow": ((.40, .060, .010), 1, .30, 0, .9), "crack": ((.5, .08, .01), 1, .4, 0, 0), "spear": ((.90, .88, .84), 1, .33, 0, 1.0), "eye": ((.02, .008, .005), .2, .3, .5, .2), "iris": ((1.0, .50, .05), .8, .25, .5, .1), "pupil": ((.01, .005, .004), .2, .2, 1, 0),
          "rim": ((.98, .40, .085), 1, .22, 0, 1), "field": ((.015, .006, .003), 1, .32, .16, .3), "channel": ((.010, .004, .002), .8, .3, .3, .3)}
AGE = {"patina": (.040, .006, .0015)}
LIGHT = 1.42

def waves(r):
    """The ornament of the rim: running waves, for the ships of the House."""
    keep = r.mark.copy()
    for leg in _b.run(24, step=21):
        for (x, y), a in zip(*leg):
            if not _b.free(x, y) or (x < 526 and y < 300): continue
            with r.both(), r.at(x, y, turn=a): r.stroke(curve("-15,6 -5,6 4,3 7,-2.5 3,-6.5 -2,-4 0,-.5"), (.9, 2.6, 3.2, 2.7, 2.2, 1.9, 1.5), (3, 7, 8, 7, 6, 5, 5), 25, groove=2, reach=1.5, ridge=.3, steep=3)
    r.mark = keep

def suns(r):
    """A small sun on each upper corner, a drop below."""
    r.blob(512, 906, 6, 7, 42, 14, how="lay", groove=4, reach=2)
    with r.both():
        r.blob(66, 120, 6, 5.5, 40, 14, how="lay", groove=4, reach=2); r.blob(92, 134, 17, 17, 46, 14, how="lay", groove=6, reach=3)
        for a in np.arange(0, 360, 30): c, q = math.cos(math.radians(a)), math.sin(math.radians(a)); r.stroke([(92 + c * 5, 134 + q * 5), (92 + c * 17, 134 + q * 17)], (4.4, 3.4, .5), (9, 8, 2), (46, 40), ridge=1, groove=2.5, reach=1.5)
        r.blob(92, 134, 7.5, 7.5, 62, 12, how="lay", groove=4, reach=2)

def badge(r, d): r.ground(0, d > -1); _b.rim(r, d, waves, stud=suns)
def under(r): return _b.rays(r, *SUN, 168, 16, .12) * .8
def glow(r):
    """Embers in the depths of the crown, more towards the face, and the heat of the molten gold."""
    X, Y = r.grid(); q = np.hypot(X - SUN[0], Y - SUN[1]); deep = _b.cavity(r.H, r.k)[0]; fire = sum(r.where(n) for n in ("outer", "blade", "inner", "light")).astype(F); soft = lambda a, s: cv2.GaussianBlur(a.astype(F), (0, 0), s * r.k)
    ember = np.clip(deep * 1.35 - .42, 0, 1) ** 1.5 * soft(fire, 2) * np.exp(-np.square(np.maximum(q - 100, 0) / 120)); hot = (r.where("tear") | r.where("crack")) & (r.H > 0)
    core = np.clip(soft(hot, 2.6) * 1.9 - .80, 0, 1) * soft(hot, .7); halo = soft(hot, 8) * (1 - soft(hot, .7)); add = lambda a, *c: a[..., None] * np.array(c, F)             # molten metal: red at the edge, yellow where it is thick
    return (add(ember, .34, .026, .001) + add(soft(hot, .7), .42, .050, .001) + add(core, 1.05, .56, .045) + add(halo, .12, .016, .001)).astype(F)
