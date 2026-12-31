"""The people of the pilot, and what is drawn on their skin."""
import numpy as np
from head import Person
from skin import RUNES

# ------------------------------------------------------------ ink

def star_lines(s, p):
    """Blues: the lines that join them to their ship. Bands of light run from the temples over the skull, and over one brow stands the chart of a system with its orbits."""
    r = np.random.default_rng(p.seed); side = -1 if r.random() < .6 else 1
    for on, w, v in (("a", 1.25, 1.), ("glow", .75, 1.)):
        big = 1.45 if on == "a" else .8
        for f in (1, -1):
            s.globe([(40, 7), (43, 20), (44, 36), (50, 54), (72, 71), (120, 80)], w * 1.5, on, f, v)
            for k in (1, 2, 3): s.globe([(40 + 5.2 * k, 7 + 2.2 * k), (44 + 7 * k, 21), (47 + 9.5 * k, 37), (56 + 13 * k, 54), (80 + 14 * k, 69)], w * (.95, .7, .5)[k - 1], on, f, v)
            s.globe([(43.5, 27), (34, 35), (29, 46), (31, 60), (44, 73)], w * .8, on, f, v); s.globe([(29, 46), (17, 53), (10, 64), (9, 76)], w * .55, on, f, v); s.star(43.5, 27, 1.5 * big, on, f, v); s.star(29, 46, 1.15 * big, on, f, v); s.star(61, 21, 1.1 * big, on, f, v)
            for k in range(6): s.star(66 + 4.5 * k, 10 + 2 * k, .55 * big, on, f, v)
        # the chart: a sun over the brow, three tilted orbits, one world on each
        c = np.array([14 * side, 31.]); ca, sa = np.cos(np.radians(24 * side)), np.sin(np.radians(24 * side)); at = lambda R, q: (c[0] + (R * np.cos(q) * ca - R * .42 * np.sin(q) * sa) * 1.12, c[1] + R * np.cos(q) * sa + R * .42 * np.sin(q) * ca)
        for k, R in enumerate((5.5, 10, 15.5)): s.globe([at(R, q) for q in np.linspace(0, 2 * np.pi, 25)], w * (.8, .65, .55)[k], on, 1, v); s.star(*at(R, (2.6, .5, 4.2)[k] + r.uniform(-.4, .4)), (.9, 1.2, .9)[k] * big, on, 1, v)
        s.star(*c, 1.5 * big, on, 1, v)

def runes(s, p, kind=None):
    """Obsidians: the signs of the mother, the father and the dead, pricked with needle and soot. Some wear the claw: black strokes over eye and cheek, black lips."""
    r = np.random.default_rng(p.seed + 3); order = list(r.permutation(len(RUNES))) * 2; pick = lambda: RUNES[order.pop()]; kind = r.integers(0, 3) if kind is None else kind; kind = 2 if kind == 1 and not p.male else kind; import cv2
    if kind != 1:
        for x in np.linspace(-33, 33, 5): s.glyph(pick(), x, 782 + 3.5 * np.cos(x / 25) + r.normal(0, .5), 15, 1.9, tilt=r.normal(0, 3) - x * .25)
        s.line([(-44, 770), (-20, 771.5), (0, 769), (20, 771.5), (44, 770)], 1.6); s.line([(-40, 796), (-20, 797.5), (0, 796), (20, 797.5), (40, 796)], 1.1)
    if kind == 0:
        for f in (1, -1): s.line([(30, 714), (30.5, 700), (32, 684), (31.5, 668)], 3.2, flip=f); s.line([(37, 713), (37.5, 700), (39, 686)], 1.6, flip=f)
        for k, z in enumerate((703, 686)): [s.glyph(pick(), 48.5 - 1.2 * k, z, 13, 1.6, f, 8) for f in (1, -1)]
    if kind == 1:
        s.glyph(pick(), 0, 783, 21, 2.2); [s.glyph(pick(), 20 * f, 786, 15, 1.7, tilt=-4 * f) for f in (1, -1)]
    if kind == 2: s.line([(24, 769), (27, 756), (29, 742)], 3.4, flip=-1); s.line([(30, 716), (31, 700), (31, 684), (29, 668), (26, 648), (22, 632)], 3.4, flip=-1); s.line([(38, 714), (39, 700), (38, 686)], 1.6, flip=-1); [s.glyph(pick(), 47, z, 12, 1.6, 1, 8) for z in (704, 688)]
    if kind == 1:
        for f in (1, -1):                                                                                      # claws over eye and cheek, a black band from ear to mouth, lips as black as soot
            for x, a, b in ((24, 716, 690), (32, 713, 676), (40, 714, 688)): s.line([(x, a), (x + .8, (a + b) / 2), (x - .4, b)], 3.0 if x == 32 else 2.2, flip=f)
            s.line([(32, 757), (32.5, 770)], 2.6, flip=f); s.line([(27, 662), (40, 667), (52, 676), (62, 690)], 3.0, flip=f)
        s.area([(-27, 661), (-14, 670), (0, 668.5), (14, 670), (27, 661), (14, 652), (0, 650), (-14, 652)], 1.2, 1.)
        for x in (-8, 0, 8): s.line([(x, 646), (x * 1.05, 627)], 2.6 if x == 0 else 1.9)
    else:
        for x in (-9, -3, 3, 9): s.line([(x, 641), (x * 1.05, 625)], 2.4 if abs(x) < 5 else 1.7)
    a = np.random.default_rng(8).normal(size=(256, 512)).astype("f"); a = cv2.resize(cv2.GaussianBlur(a, (0, 0), 1.2), (s.W, s.H)); s.a = s.a * np.clip(.93 + .10 * a / a.std(), .6, 1)      # old ink fades unevenly

# ------------------------------------------------------------ the six

C = {"caucasian": 1.}
PILOT = {
    "augustus": Person("augustus", "gold", "augustus", True, 50, 11, C, .75, .26, .7, .85, .62, dict([("cheek-volume", -.55), ("eye-height2", .15), ("eye-height1", .1)]), skin="#d2a07a", hair="#b98f4c", scar=True, folds=dict(brow=.28, crow=.3, nose=.2, under=.2, cheek=.2, root=.2), stubble=.10, flush=.6, arch=.45, brow_wide=1.1, pose=(-24, 9, 1.5, 0)),
    "bellona": Person("bellona", "gold", "bellona", False, 25, 5, C, .6, .45, .65, .95, .42, dict([("eye-height2", -.1), ("mouth-scale-horiz", .1)]), skin="#e6b592", hair="#e0b458", iris=("#7cc0ee", "#3f86c8", "#5a3c10", "#e6a81e"), lips="#c0685c", scar=True, brow=.75, brow_wide=.68, arch=.8, pose=(24, -10, 0, 2)),
    "copper": Person("copper", "copper", "", True, 73, 23, C, .35, .40, .35, .25, .35, dict([("nose-scale-vert", .5), ("nose-point", -.4), ("ear-scale", .5)]), skin="#d9a98a", hair="#b87a50", iris=("#d58a4c", "#9a5426", "#3a1a0a"), flush=.9, tired=.6, brow_long=1.35, brow_lift=1.7, brow_hex="#a9764e", pose=(-18, 6, -1, 2)),
    "red": Person("red", "red", "", True, 38, 31, C, .7, .22, .2, .3, .5, dict([("cheek-volume", -.9), ("cheek-inner", -.5), ("nose-hump", .5), ("nose-width2", .3), ("eye-height2", -.35), ("ear-wing", .5), ("chin-width", -.2), ("mouth-upperlip-volume", -.3)]), dict(nose=.3, under=.3, brow=.3, crow=.4), skin="#bd8767", hair="#9c3f1c", iris=("#c8643a", "#8a3416", "#2c0c05"), flush=1., weather=1., tired=.7, stubble=.75, dry=.04, cuts=([(22, 752), (27, 744), (30, 741)],), brow=1.1, pose=(20, -8, -1, -2)),
    "blue": Person("blue", "blue", "", False, 30, 42, {"caucasian": .65, "asian": .35}, .3, .28, .55, .75, .15, dict([("eye-scale", .2), ("neck-scale-vert", .10), ("neck-scale-horiz", -.18), ("head-scale-vert", -.22), ("head-scale-horiz", .14), ("chin-width", .1)]), skin="#dcc0b4", hair="#8fa3b8", iris=("#6fd0ff", "#1f7fd6", "#0a2550"), lips="#b98484", flush=.35, pale=1., tired=.35, lash=.55, brow=0, ink=star_lines, ink_color="#0f5cb8", ink_glow="#2f9dff", ink_alpha=.95, glow=.025, pose=(-16, 10, 2, -2)),
    "obsidian": Person("obsidian", "obsidian", "", True, 36, 57, {"caucasian": .8, "asian": .2}, 1., .62, 1., .45, 1., dict([("nose-hump", .4), ("nose-width1", .5), ("nose-width2", .7), ("nose-width3", .6), ("nose-volume", .4), ("chin-width", .75), ("chin-bones", .7), ("chin-jaw-drop", .4), ("head-square", .55), ("cheek-bones", .6), ("eyebrows-trans-forward", .7), ("eyebrows-trans", -.6), ("eye-scale", -.35), ("eye-height2", -.45), ("mouth-scale-horiz", .5), ("mouth-upperlip-volume", -.5), ("mouth-lowerlip-volume", -.3), ("neck-scale-horiz", .7), ("neck-scale-depth", .5), ("cheek-volume", -.3)]), dict(glabella=.5, nose=.45, mouth=.3, brow=.3), skin="#dcc7ba", hair="#e9e4d8", iris=("#15131a", "#0a090d", "#020203"), flush=.55, pale=.8, weather=.6, glow=0., cuts=([(-22, 762), (-27, 745), (-31, 742)], [(12, 676), (16, 664), (15, 652)], [(46, 712), (52, 700), (50, 688)]), ink=runes, ink_color="#1b2a3c", ink_alpha=.78, brow=1.1, brow_wide=1.15, brow_hex="#cfc8ba", pose=(14, -6, -2, 0)),
}

# ------------------------------------------------------------ more ink

def legion(s, p):
    """Grays: number and mark of the legion on the side of the neck, plain black work of a barracks needle."""
    r = np.random.default_rng(p.seed + 5); f = -1 if r.random() < .7 else 1; y0, z0 = -56, 622
    n = r.integers(5, 40); rom = "".join(a * (n // b % c) for a, b, c in (("X", 10, 9), ("V", 5, 2))) + "I" * (n % 5); w = 5.4; x = -len(rom) * w / 2
    for ch in rom:
        L = {"X": [[(0, 0), (1, 1)], [(0, 1), (1, 0)]], "V": [[(0, 1), (.5, 0), (1, 1)]], "I": [[(.5, 0), (.5, 1)]]}[ch]
        for st in L: s.line([(y0 + x + q[0] * w * .72, z0 + q[1] * 9.5) for q in st], 1.25, side=True, flip=f)
        x += w * (1 if ch != "I" else .62)
    s.line([(y0 - 15, z0 - 3), (y0 + 14, z0 - 3)], 1.0, side=True, flip=f); s.line([(y0 - 15, z0 + 12.5), (y0 + 14, z0 + 12.5)], 1.0, side=True, flip=f)
    for k in range(2): s.line([(y0 - 12 + k * 1.2, z0 + 17 + 4 * k), (y0, z0 + 21 + 4 * k), (y0 + 12 - k * 1.2, z0 + 17 + 4 * k)], 1.5, side=True, flip=f)
    for k in range(r.integers(0, 4)): s.dot((47.5 + 1.2 * k, 716 - 5 * k), .85, flip=f)                        # one drop for each kill that counts

def circuits(s, p):
    """Greens: living tattoos in right angles that run over temple and scalp."""
    r = np.random.default_rng(p.seed + 6)
    for f in (1, -1) if r.random() < .5 else (r.choice([-1, 1]),):
        for k in range(8):
            lo, la = r.uniform(46, 62), r.uniform(-6, 34); pts = [(lo, la)]
            for _ in range(r.integers(3, 6)): a = r.choice([0, 45, 90, 45]); L = r.uniform(5, 15); lo += L * np.cos(np.radians(a)); la += L * np.sin(np.radians(a)) * (1 if la < 60 else 0); pts.append((lo, la))
            for on, w in (("a", 1.5), ("glow", .9)):
                for a, b in zip(pts, pts[1:]): s.globe([a, b], w, on, f, 1.)
                s.star(*pts[0], 1.7 if on == "a" else 1., on, f); s.star(*pts[-1], 1.2 if on == "a" else .7, on, f)

def gild(s, p):
    """Violets: a fine drawn line of paint from the corner of the eye."""
    for f in (1, -1): s.line([(46.5, 728), (53, 731), (61, 738), (66, 747)], .9, flip=f); s.line([(48, 725), (55, 726), (62, 730)], .6, flip=f); s.dot((50, 720), .8, flip=f); s.dot((54, 717.5), .6, flip=f)

# ------------------------------------------------------------ everybody else, from a number

SKINS = ["#f0c6b0", "#e6b69a", "#d5a284", "#bf8f70", "#a3785c", "#83604c", "#654a3d", "#4d392f"]
A, F, W = {"caucasian": 1.}, {"african": 1.}, {"asian": 1.}
def folk(p_skin): return [{"caucasian": .9, "asian": .1}, {"caucasian": .75, "asian": .25}, {"caucasian": .7, "african": .1, "asian": .2}, {"caucasian": .55, "african": .25, "asian": .2}, {"caucasian": .4, "african": .4, "asian": .2}, {"african": .75, "caucasian": .25}, {"african": .9, "caucasian": .1}, F][p_skin]

GOLD = [("#dcab4a", "#98651c", "#2e1b06"), ("#d49c3c", "#8a5716", "#281604"), ("#e2bd6c", "#a87a30", "#3a2408"), ("#c98c34", "#7c4c14", "#221203")]
COLORS = {
    # skins (indices), hair, iris, build (muscle, weight, height, noble, bone) with spread
    "gold": ([0, 1, 1, 2, 2, 3, 4, 5], ["#d9b05c", "#c4974a", "#e3c987", "#b07f3a", "#ecd9a6", "#9c6c32", "#cfa95c"], GOLD, (.7, .42, .75, .85, .55)),
    "silver": ([0, 1, 2, 3, 4], ["#b9bcc2", "#a5a9b0", "#d3d5d8"], [("#ccd6e2", "#8592a4", "#30363f")], (.4, .55, .5, .55, .4)),
    "white": ([0, 0, 1, 2, 5], ["#efece4", "#e3e0d8"], [("#e9eef0", "#a9b4ba", "#4a5358")], (.3, .3, .55, .6, .3)),
    "copper": ([0, 1, 1, 2, 3], ["#a5623a", "#8e4f2c", "#b9774e"], [("#d58a4c", "#9a5426", "#3a1a0a")], (.35, .55, .4, .35, .4)),
    "blue": ([0, 0, 1, 2, 4, 6], ["#8fa3b8"], [("#6fd0ff", "#1f7fd6", "#0a2550")], (.3, .28, .6, .6, .2)),
    "yellow": ([0, 1, 2, 3, 5], ["#b99a4a", "#9c7c34"], [("#f0dc4c", "#b09a18", "#4a3e05")], (.4, .45, .45, .45, .35)),
    "green": ([0, 0, 1, 2, 3], ["#2c2a26", "#24302a"], [("#5ff08c", "#1f9a4c", "#07301a")], (.3, .4, .25, .35, .3)),
    "violet": ([0, 1, 2, 3, 6], ["#6a4a8c", "#8a68ac", "#4e386c"], [("#c08cff", "#7a40c4", "#28104a")], (.35, .3, .6, .7, .25)),
    "orange": ([1, 2, 2, 3, 4], ["#a85a22", "#bd6a28", "#8a4a1e"], [("#ffa040", "#c05c10", "#401c04")], (.65, .5, .35, .3, .5)),
    "gray": ([1, 2, 3, 4, 5], ["#6c655e", "#55504a", "#857e76"], [("#aab6c2", "#647280", "#20272e")], (.75, .45, .5, .35, .6)),
    "brown": ([2, 3, 4, 4, 5], ["#4a3020", "#3a2618", "#5c4030"], [("#a8713c", "#6a3f1c", "#241206")], (.5, .62, .4, .3, .55)),
    "obsidian": ([0, 0, 0, 1], ["#ece8de", "#dcd8ce"], [("#15131a", "#0a090d", "#020203")], (1., .6, 1., .45, .95)),
    "pink": ([0, 0, 1, 2, 4], ["#e0a8b0", "#d8b8a0", "#c88c98"], [("#ff9cbc", "#d05880", "#4c1428")], (.45, .35, .5, 1., .25)),
    "red": ([1, 2, 2, 3], ["#9c3f1c", "#8a3a1e", "#b0522a", "#6e2c18"], [("#c8643a", "#8a3416", "#2c0c05")], (.65, .28, .2, .35, .45)),
}
HOUSES = {
    # The air of each family: skins, hair, iris, build, faces
    "augustus": dict(skins=[0, 1, 2], hair=["#b9975a", "#c6a15a", "#a88448"], build=(.7, .28, .7, .88, .6), shape={"nose-greek": .3, "cheek-volume": -.35, "eye-height2": -.25, "mouth-upperlip-volume": -.25}),
    "bellona": dict(skins=[1, 1, 2, 3], hair=["#e0b458", "#d6a548", "#c99840"], iris=[("#7cc0ee", "#3f86c8", "#5a3c10", "#e6a81e")], build=(.75, .48, .75, .92, .6), shape={"chin-cleft": .4, "mouth-scale-horiz": .25, "cheek-volume": .1}, flush=.85),
    "julii": dict(skins=[3, 4, 4, 5], hair=["#6e4c26", "#7d5a2c", "#5c3e20"], build=(.6, .42, .65, .92, .45), shape={"eye-height2": -.35, "eye-corner1": .45, "mouth-upperlip-volume": .35, "mouth-lowerlip-volume": .3}),
    "lune": dict(skins=[0, 0, 1], hair=["#e9dab0", "#dccb9c", "#efe6cc"], iris=[("#ead19a", "#b48f4c", "#4a3418")], build=(.5, .22, .7, .92, .3), shape={"head-scale-horiz": -.25, "nose-greek": .35, "neck-scale-vert": .05, "cheek-volume": -.25}, pale=.7),
    "telemanus": dict(skins=[1, 2, 2], hair=["#b8602c", "#c8743a", "#a8521f", "#d08a48"], build=(1., .68, 1., .6, 1.), shape={"nose-width2": .4, "chin-width": .4, "nose-volume": .4, "torso-scale-horiz": .5}, flush=1.1),
    "raa": dict(skins=[1, 2, 3, 3], hair=["#9c8456", "#b49c6c", "#7c6844"], build=(.65, .2, .65, .75, .5), shape={"cheek-volume": -.5, "cheek-bones": .35, "eye-height2": -.35, "eye-corner1": .3}, weather=.35),
}

def light(h, k): c = [int(h[i:i + 2], 16) for i in (1, 3, 5)]; k = min(k, 250 / max(c)); return "#%02x%02x%02x" % tuple(int(x * k) for x in c)      # all three stop together: a red that hits the ceiling alone turns skin into wax
def make(color="gold", seed=1, male=None, age=None, house="", peerless=None, tone=None):
    """Somebody of a Color, always the same for the same number. Handsome or full of character, never two alike."""
    r = np.random.default_rng((sum(map(ord, color + house)) * 1009 + seed * 37) % 2 ** 31); sk, hair, iris, b = COLORS[color]; h = HOUSES.get(house, {}); male = bool(r.random() < .5) if male is None else male; pick = lambda l: l[r.integers(len(l))]; k = pick(h.get("skins", sk)); k = k if tone is None else tone; b = h.get("build", b)
    if age is None: age = int(pick([24, 29, 34, 41, 48, 56, 66]) + r.integers(-2, 4)) if color != "pink" else int(r.integers(20, 27))
    mu, we, he, no, bo = (float(np.clip(x + r.normal(0, s), 0, 1)) for x, s in zip(b, (.08, .09, .07, .07, .10))); he = he if color in ("obsidian",) or house == "telemanus" else he
    u = r.normal(0, .025, 3); c = np.array([int(SKINS[k][i:i + 2], 16) for i in (1, 3, 5)]) * (1 + u[0]) * [1, 1 + np.clip(.5 * u[1], -.03, .006), 1 + np.clip(u[2], -.05, .03)]; tan = "#%02x%02x%02x" % tuple(int(np.clip(x, 0, 255)) for x in c); old = age > 57; hx = pick(h.get("hair", hair))
    if old: q = [int(hx[i:i + 2], 16) for i in (1, 3, 5)]; t = min((age - 55) / 22, 1) * .75; hx = "#%02x%02x%02x" % tuple(int(a * (1 - t) + g * t) for a, g in zip(q, (214, 206, 190)))
    side = r.choice([-1, 1]); pose = (float(side * r.uniform(12, 30)), float(-side * r.uniform(2, 14)), float(r.uniform(-1.5, 2)), float(r.uniform(-3, 3)))
    p = Person(f"{house or color}_{seed}", color, house, male, age, seed + sum(map(ord, color + house)), folk(k), mu, we if male else min(we + .04, .8), he, no, bo if male else bo * .75, dict(h.get("shape", {})), {}, skin=tan, hair=hx, iris=pick(h.get("iris", iris)), flush=h.get("flush", .75), weather=h.get("weather", 0.), pale=h.get("pale", .4), stubble=float(r.choice([.04, .12, .3])), tired=float(np.clip((age - 40) / 60, 0, .5)), arch=float(r.uniform(.1, 1.1)), brow=1. if male else .95, brow_wide=float(r.uniform(.7, 1.3)) if male else float(r.uniform(.62, .95)), pose=pose)
    q = np.random.default_rng(p.seed * 77 + 5); p.brow_long, p.brow_z = float(q.uniform(.85, 1.2)), float(q.uniform(-1.4, 1.2))
    if color == "gold": p.scar = bool(r.random() < .8) if peerless is None else peerless
    def add(**kw):
        for a, v in kw.items(): setattr(p, a, v)
    cut = lambda: [[(-20, 762), (-26, 747), (-31, 741)], [(12, 677), (16, 664), (15, 651)], [(46, 712), (52, 700), (50, 688)], [(-30, 640), (-22, 632), (-12, 629)], [(9, 706), (0, 709), (-10, 704)], [(30, 768), (38, 760), (43, 750)]][r.integers(6)]
    if color == "red": add(weather=float(r.uniform(.6, 1.1)), flush=1., tired=.6, stubble=float(r.uniform(.3, .9)), dry=.04, lips=""); p.shape.update({"cheek-volume": -.5, "ear-wing": .4}); p.cuts = (cut(),) if r.random() < .5 else ()
    if color == "blue": add(ink=star_lines, ink_color="#0f5cb8", ink_glow="#2f9dff", ink_alpha=.95, brow=0, lash=.55, pale=1., flush=.35, glow=.025, stubble=0.); p.shape.update({"eye-scale": .3, "head-scale-vert": -.12, "head-scale-depth": -.12, **({"chin-width": .15, "head-scale-horiz": .08} if male else {"cheek-bones": .35, "chin-width": -.15, "chin-bones": -.3, "head-invertedtriangular": .25, "nose-scale-vert": -.15})})
    if color == "obsidian":
        add(ink=runes, ink_color="#1b2a3c", ink_alpha=.78, weather=.6, pale=.8, glow=0., brow_hex="#cfc8ba", brow_wide=1.1, cuts=tuple(cut() for _ in range(r.integers(1, 4))))
        p.shape.update({"eyebrows-trans-forward": .6, "eye-scale": -.3, "cheek-bones": .5, "nose-width2": .5, "chin-width": .5} if male else {"cheek-bones": .5, "chin-width": .25, "eye-scale": -.2})
    if color == "gray": add(ink=legion, ink_color="#1c2126", ink_alpha=.82, stubble=float(r.uniform(.3, .8)), cuts=(cut(),) if r.random() < .6 else (), weather=.4, dry=.02)
    if color == "green": add(ink=circuits, ink_color="#1f8a4c", ink_glow="#46f08c", glow=.025, studs=tuple((float(r.uniform(58, 74)) * f, 14 + 9. * i, 1.6) for f in (1, -1) for i in range(3)))
    if color == "violet": add(ink=gild, ink_color="#5a2c90", ink_alpha=.8, stubble=0., glow=.03); p.shape.update({"nose-scale-vert": .2, "eye-corner1": .6, "ear-shape-pointed": .5, "neck-scale-vert": .1, "cheek-bones": .5})
    if color == "pink": add(flawless=True, scar=False, stubble=0., flush=.9, glow=.025, lips="#c4606c", tired=0., brow=.7, brow_wide=.65); p.shape.update({"mouth-upperlip-volume": .12, "mouth-lowerlip-volume": .15, "eye-scale": .3, "cheek-bones": .35, "nose-scale-vert": -.15}); p.skin = light(p.skin, 1.07)
    if color in ("pink", "violet", "blue", "green"): add(bright=1.35)                    # their eyes are what one sees first
    if color == "white": add(pale=1., flush=.3, lips="", tired=.3)
    if color == "copper": add(flush=.95)
    if color == "orange": add(weather=.5, dry=.02, stubble=.5)
    if not male and color in ("gold", "silver", "violet"): p.lips = {"gold": "#b8635a", "silver": "#a85c62", "violet": "#8c4a74"}[color] if k < 4 else "#94413d"
    for a, v in {"forehead-scale-vert": -.30, "mouth-philtrum-volume": .30, "mouth-cupidsbow": .25, "mouth-lowerlip-volume": .18}.items(): p.shape[a] = p.shape.get(a, 0) + v
    if male and color == "gold":                                        # bred for beauty: a clean jaw, no block, eyes deep under the brow
        for a, v in {"eyebrows-trans-forward": .40, "eyebrows-trans-up": -.20, "cheek-bones": .22, "cheek-inner": -.15, "nose-greek": .15, "chin-width": -.34, "cheek-volume": -.32, "head-invertedtriangular": .12, "chin-height": -.62, "chin-jaw-drop": .10, "mouth-scale-horiz": .18, "mouth-upperlip-volume": .18, "mouth-lowerlip-volume": .15}.items(): p.shape[a] = p.shape.get(a, 0) + v * (.4 if house == "telemanus" else 1)
    if not male:                                                        # a narrower jaw and neck, a smooth brow and a full mouth, so that no woman looks like her brother
        p.stubble = 0.; w = {"obsidian": .7, "telemanus": .8}.get(house or color, 1.)
        for a, v in WOMAN.items(): p.shape[a] = p.shape.get(a, 0) + v * w
    return p

WOMAN = {"chin-width": -.30, "chin-bones": -.35, "chin-jaw-drop": -.15, "chin-prominent": -.05, "head-scale-horiz": -.05, "neck-scale-horiz": -.40, "neck-scale-depth": -.15, "neck-scale-vert": -.15, "head-fat": -.10, "eyebrows-trans-forward": -.35, "forehead-nubian": .08, "cheek-bones": .12, "cheek-volume": -.05,
         "nose-width1": -.08, "nose-width2": -.05, "nose-width3": -.10, "nose-volume": -.08, "nose-scale-vert": -.12, "mouth-scale-horiz": .10, "eye-scale": .16, "mouth-lowerlip-height": .08, "ear-scale": -.15}

# ------------------------------------------------------------ no two alike

# What people know each other by. +1 on an axis puts all of its targets on, -1 their opposites.
AXES = [{"head-scale-vert": .42, "chin-height": .26, "forehead-scale-vert": .15}, {"head-scale-horiz": .42, "cheek-inner": .2}, {"nose-scale-vert": .25}, {"mouth-scale-horiz": .35}, {"cheek-bones": .55, "cheek-volume": -.45}, {"eye-trans-in": -.40}, {"eyebrows-trans-up": .32}, {"mouth-trans-up": .18, "chin-prominent": .30}, {"eye-scale": .18}]
# And the kinds of noses, mouths, jaws and eyes. Among six of a House and a sex every kind comes once.
KINDS = [
    dict(straight={"nose-greek": .45, "nose-scale-vert": -.1}, hooked={"nose-hump": .85, "nose-point": -.30, "nose-curve": .30, "nose-scale-vert": .15, "nose-scale-depth": .3}, broad={"nose-width1": .5, "nose-width2": .85, "nose-width3": .75, "nose-point-width": .6, "nose-scale-vert": -.35, "nose-volume": .3, "nose-flaring": .3}, snub={"nose-scale-vert": -.75, "nose-point": .65, "nose-curve": -.55, "nose-hump": -.5, "nose-width2": .1},
         broken={"nose-hump": .65, "nose-width1": .65, "nose-width2": .25, "nose-scale-vert": -.15, "nose-point-width": .3}, fine={"nose-scale-vert": .08, "nose-width1": -.45, "nose-width2": -.55, "nose-width3": -.45, "nose-point-width": -.4, "nose-point": .2}),
    dict(full={"mouth-scale-horiz": .55, "mouth-upperlip-volume": .55, "mouth-lowerlip-volume": .60, "mouth-upperlip-height": .50, "mouth-lowerlip-height": .45}, thin={"mouth-scale-horiz": .60, "mouth-upperlip-volume": -.55, "mouth-lowerlip-volume": -.40, "mouth-upperlip-height": -.45, "mouth-lowerlip-height": -.35, "mouth-cupidsbow": -.3}, small={"mouth-scale-horiz": -.25, "mouth-upperlip-volume": .45, "mouth-lowerlip-volume": .50, "mouth-upperlip-height": .45, "mouth-cupidsbow": .5},
         heavy={"mouth-scale-horiz": .30, "mouth-lowerlip-volume": .80, "mouth-lowerlip-height": .65, "mouth-upperlip-volume": -.2, "mouth-upperlip-height": -.15}, bow={"mouth-scale-horiz": .20, "mouth-cupidsbow": .55, "mouth-upperlip-height": .30, "mouth-philtrum-volume": .2, "mouth-lowerlip-volume": .2}, firm={"mouth-scale-horiz": .45, "mouth-upperlip-volume": -.1, "mouth-lowerlip-volume": .15, "mouth-angles": -.15}),
    dict(square={"chin-width": .65, "chin-bones": .50, "head-square": .35}, pointed={"chin-width": -.65, "chin-triangle": .25, "chin-prominent": .25, "chin-bones": -.2}, round={"head-round": .35, "cheek-volume": .40, "chin-bones": -.40, "chin-prominent": -.15}, heart={"cheek-bones": .70, "head-invertedtriangular": .40, "chin-width": -.45}, cleft={"chin-prominent": .60, "chin-cleft": .65, "chin-width": .30}, oval={"head-oval": .50, "cheek-volume": -.25}),
    dict(tilted={"eye-corner1": .65, "eye-corner2": -.2}, soft={"eye-corner1": -.50, "eye-height3": -.15}, hooded={"eye-eyefold": .60, "eye-eyefold-angle": .35, "eye-height2": -.10}, deep={"eyebrows-trans-forward": .45, "eye-eyefold": -.5}, open={"eye-height2": .06, "eye-eyefold": -.35, "eye-scale": .15}, narrow={"eye-height2": -.22, "eye-corner1": .25, "eye-eyefold-angle": .3})]
MUCH = .62, .52     # how much of the axes and kinds a face gets: people of the crowd, and Golds, Pinks and women. All of it at once made masks
def much(p): return MUCH[p.color in ("gold", "pink") or not p.male]
def deal(n, seed):
    """n people times one card from every axis, as far apart from each other as it goes: every axis is cut into n equal parts and everybody gets another part. (n, axes) in -1..1"""
    r = np.random.default_rng(seed); best = None; k = len(AXES)
    if n < 2: return r.uniform(-.8, .8, (1, k))
    for _ in range(1500):
        a = np.stack([(r.permutation(n) + .5) / n * 2 - 1 for _ in range(k)], 1); d = np.linalg.norm(a[:, None] - a[None], axis=2)[np.triu_indices(n, 1)].min()
        if best is None or d > best[0]: best = d, a
    return best[1]
def differ(p, card):
    for x, t in zip(card, AXES):
        for a, v in t.items(): p.shape[a] = p.shape.get(a, 0) + float(x) * v * much(p)

def kinds(p, j, seed):
    """The j-th of a group gets kinds of their own, and with every try (p.turn) the next ones, so that six tries show six noses, mouths, jaws and eyes. The young Golds and the Pinks were made by artists: the broad, the broken and the heavy are only hinted at in them."""
    r = np.random.default_rng(seed); art = p.color == "pink" or p.color == "gold" and p.age < 45 and p.house != "telemanus"; names = []
    for i, K in enumerate(KINDS):
        k = list(K)[r.permutation(len(K))[(j + p.turn * (1, 5, 1, 5)[i]) % len(K)]]; names.append(k); f = much(p) * (1.10 if p.color in ("obsidian", "red", "gray", "brown", "orange") or p.house == "telemanus" else 1) * ({"broad": .5, "broken": .4, "hooked": .75, "round": .6, "thin": .7, "square": .8 if p.male else .4, "soft": .7, "narrow": .6}.get(k, 1.) if art else 1) * (.6 if not p.male and k in ("snub", "hooked", "heavy", "thin", "small", "broad", "broken") else 1)
        for a, v in K[k].items(): p.shape[a] = p.shape.get(a, 0) + v * f
    return names

# Brows: (heights of the five points of eyes.BROW, width, number of hairs, how high the left one stands over the right one). Straight, low and heavy, soft, arched, rising, one raised, thick and close.
BROWS = dict(straight=((746.5, 747.6, 748.4, 747.9, 744.8), 1., 1., 0), low=((743.4, 745.2, 746.6, 746.4, 742.6), 1.2, 1.1, 0), soft=((745.6, 748.2, 749.9, 749.2, 744.6), .95, .8, 0), arch=((744.6, 747.6, 750.8, 751.4, 745.2), .8, .95, 0), rising=((743.6, 746.4, 749.6, 751.6, 749.4), .9, 1., 0), raised=((745.0, 747.2, 749.0, 748.6, 744.2), 1., 1., 1.8), heavy=((744.8, 747.0, 748.8, 748.4, 743.6), 1.32, 1.25, .5))
MANS, WOMANS = ("straight", "heavy", "low", "raised", "rising", "soft"), ("soft", "arch", "straight", "rising", "raised", "arch")
def brows(p, style):
    z, w, n, up = BROWS[style]; p.brow_form = z; p.brow_wide = w * (1.10 if p.male else .74); p.brow = n * (1.1 if p.male else .85); p.brow_up = up; p.brow_z = 0. if p.male else -2.1

# ------------------------------------------------------------ hair and clothes that belong to them

TONE = dict(ash_gold="#b0905f", honey="#bc8240", bronze="#8a5a30", white_gold="#dcc7a2", red_gold="#ae6428", rust="#83391d", white="#dedcda", silver="#abafb5", copper="#7f4d2c", violet="#6d4389", black_green="#1c2822", pink_blond="#cc8d95", dark_brown="#402a1c", ash="#736f6b", lilac="#bba4ca", gray_blond="#b3a996")
def clothe(p, office=""):
    """Chooses hair, beard and dress after the customs of a Color or House, always the same for the same person. office: heir, politico, imperator."""
    r = np.random.default_rng(p.seed * 31 + 7); pick = lambda *l: l[r.integers(len(l))]; old, m, dark = p.age > 57, p.male, p.skin and int(p.skin[1:3], 16) < 0x98; w = {}; o = {}; h = p.house or p.color
    def hair(men, women, tones, gray="gray_blond"): w["hair"] = pick(*(men if m else women)); w["tone"] = gray if old and r.random() < .8 else pick(*tones)
    def dress(name, **k): w["dress"] = name; w["dress_opt"] = {**o, **k}
    if h == "augustus": hair(("swept", "slick", "side_part", "swept"), ("chignon", "tight_bun", "braided_crown", "straight"), ("ash_gold", "ash_gold", "honey"))
    elif h == "bellona": hair(("curly",), ("long_curls", "long_curls", "braid"), ("honey", "honey", "ash_gold"))
    elif h == "julii": hair(("slick", "shoulder", "side_part"), ("long_waves", "undercut", "chignon", "long_waves"), ("bronze",))
    elif h == "lune": hair(("slick", "shoulder", "side_part"), ("straight", "braided_crown", "chignon"), ("white_gold",), "white"); w["ornament"] = "crescent" if not m or r.random() < .3 else None
    elif h == "telemanus": hair(("bald", "cropped", "crest", "bald"), ("braid", "braided_crown", "long_waves"), ("red_gold",), "red_gold"); w["beard"] = pick("full", "forked", "braided", "long_beard") if m else None; w["ornament"] = "rings" if not m and w["hair"] == "braid" else None
    elif h == "raa": hair(("shoulder", "tied", "undercut", "ice_braid"), ("undercut", "straight", "braid"), ("ash_gold", "bronze", "honey")); w["beard"] = pick(None, None, "short_full") if m else None
    elif h == "gold": hair(("swept", "slick", "curly", "spikes", "shoulder"), ("long_waves", "chignon", "braided_crown", "braid"), ("honey", "ash_gold", "bronze", "white_gold"))
    elif h == "silver": hair(("slick", "side_part", "thin"), ("chignon", "jaw", "tight_bun"), ("silver",), "silver"); w["beard"] = pick(None, "pointed", "moustache") if m else None; dress("brocade")
    elif h == "white": hair(("bald", "straight"), ("straight",), ("white",), "white"); w["beard"] = "long_beard" if m and old else None; up = r.random() < .7; w["hair"] = "bald" if up and m else "cropped" if up else w["hair"]; dress("hood", up=up)
    elif h == "copper": hair(("side_part", "thin", "slick"), ("tight_bun", "chignon"), ("copper",)); w["beard"] = pick(None, None, "moustache", "pointed") if m else None; dress("clerk")
    elif h == "blue": dress("pilot")
    elif h == "yellow": hair(("side_part", "cropped", "thin"), ("tight_bun", "chignon", "jaw"), ("ash_gold", "honey")); dress("medic")
    elif h == "green": hair(("cropped", "crest", "spikes", "bald"), ("undercut", "jaw"), ("black_green",), "black_green"); dress("tech")
    elif h == "violet": hair(("shoulder", "crest", "slick"), ("undercut", "long_waves", "braided_crown"), ("violet", "lilac"), "lilac"); dress("violet")
    elif h == "orange": hair(("cropped", "side_part", "thin"), ("jaw", "tight_bun"), ("rust", "copper")); w["beard"] = pick("short_full", "moustache", "stubble") if m else None; dress("overalls")
    elif h == "gray": hair(("cropped",), ("tight_bun", "undercut"), ("ash",), "ash"); w["beard"] = pick("stubble", None, "short_full") if m else None; dress("combat")
    elif h == "brown": hair(("side_part", "cropped"), ("chignon", "tight_bun"), ("dark_brown",)); dress("livery")
    elif h == "obsidian": hair(("ice_braid", "ice_braid", "bald", "crest"), ("braid", "undercut", "ice_braid"), ("white",), "white"); w["beard"] = pick(None, "braided", "long_beard", "full") if m else None; dress("obsidian")
    elif h == "pink": hair(("swept", "curly", "shoulder"), ("long_waves", "long_curls", "chignon"), ("pink_blond",), "pink_blond"); dress(pick("livery") if m else pick("livery", "gown"), **({"silk": True} if m else {}))
    elif h == "red": hair(("cropped", "swept", "curly"), ("braid", "jaw", "tied"), ("rust",)); w["beard"] = pick("full", "short_full", "stubble", "short_full") if m else None; dress(pick("rebel", "overalls"))
    if dark and w.get("hair") in ("curly", "swept", "cropped"): w["hair"] = pick("coils", "cropped")
    if p.color == "gold":
        office = office or pick("heir", "politico", "imperator")
        if h == "raa": dress("rimcoat") if office != "imperator" else dress("armor")
        elif office == "imperator": dress("mantle", under="armor") if h == "telemanus" else dress(pick("armor", "caped"), **({} if r.random() < .5 else {})) if h != "julii" else dress("armor")
        elif office == "politico": dress("toga") if (old or r.random() < .5) and h not in ("telemanus",) else dress("uniform", cut=pick("court", "guard"))
        else: dress("gown") if not m and h in ("julii", "lune", "gold") else dress("mantle") if h == "telemanus" else dress("caped") if r.random() < .5 else dress("uniform", cut={"bellona": "hussar", "lune": "court"}.get(h, "guard"))
        if h in ("augustus", "bellona", "gold") and office == "imperator" and w["hair"] in ("swept", "slick", "curly", "chignon", "braided_crown") and r.random() < .4: w["ornament"] = "laurel"
        if w.get("dress") == "caped" and office == "imperator": w["dress_opt"] = {"under": "armor"}
    if p.age > 42 and w.get("tone") not in ("white", "silver"): w["hair_opt"] = {"gray": round(min(.4, (p.age - 42) / 45), 2)}      # white hairs among the others
    p.wear = {k: v for k, v in w.items() if v is not None}
    if w.get("tone"): p.hair = TONE[w["tone"]]
    if w.get("beard") not in (None, "stubble"): p.stubble = .1
    return p

W = dict(augustus=dict(hair="swept", tone="ash_gold", dress="caped"), bellona=dict(hair="long_curls", tone="honey", dress="armor"), copper=dict(hair="wreath", tone="gray_blond", dress="clerk"), red=dict(hair="cropped", tone="rust", beard="short_full", dress="overalls"),
         blue=dict(dress="pilot"), obsidian=dict(hair="ice_braid", tone="white", beard="braided", dress="obsidian"))
for k, v in W.items(): PILOT[k].wear = v

def get(name):
    """"lune_f4" of the casting list, "augustus" of the pilot, "obsidian_12" or "lune_4f_60_politico" (House or Color, number, m or f, age, office)."""
    import cast as c, dataclasses
    name, _, turn = name.partition("~")                                 # name~3 is try 3 of the same person: other numbers for the shape of the face, everything else stays
    if name in c.P: return c.person(name, int(turn) if turn else None)
    if name in PILOT: return dataclasses.replace(PILOT[name], turn=int(turn or 0))
    a = name.split("_"); n = a[1].rstrip("mf") if len(a) > 1 else "1"; male = {"m": True, "f": False}.get(a[1][-1]) if len(a) > 1 else None; p = clothe(make("gold" if a[0] in HOUSES else a[0], int(n), male, int(a[2]) if len(a) > 2 and a[2].isdigit() else None, a[0] if a[0] in HOUSES else ""), a[-1] if a[-1] in ("heir", "politico", "imperator") else ""); p.turn = int(turn or 0); return p

def cast(faces=2, folk=4):
    """Names for a whole game: every House with men and women in each office, and some people of every other Color. Same name, same person, for ever."""
    return [f"{h}_{3 * i + k + 1 + 10 * (x == 'f')}{x}_{o}" for h in HOUSES for i in range(faces) for x in "mf" for k, o in enumerate(("heir", "politico", "imperator"))] + [f"{c}_{i + 1}{'mf'[i % 2]}" for c in COLORS if c != "gold" for i in range(folk)]
