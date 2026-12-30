"""The people of the pilot, and what is drawn on their skin."""
import numpy as np
from head import Person
from skin import RUNES

# ------------------------------------------------------------ ink

def star_lines(s, p):
    """Blues: the lines that join them to their ship, from the temples over the skull, and the chart of a course on the brow."""
    r = np.random.default_rng(p.seed)
    for on, w, v in (("a", 1.35, 1.), ("glow", .8, 1.)):
        for f in (1, -1):
            for k in range(3): s.globe([(34 + 4 * k, 9 + 1.5 * k), (41 + 6 * k, 24), (47 + 9 * k, 42), (60 + 14 * k, 60), (90 + 12 * k, 76)], w * (1, .7, .55)[k], on, f, v)
            s.globe([(41, 24), (30, 30), (22, 39), (19, 55), (24, 70)], w * .7, on, f, v); s.globe([(74, 12), (69, 26), (75, 41), (96, 52)], w * .7, on, f, v); s.globe([(62, 3), (66, 14), (74, 12), (84, 22)], w * .55, on, f, v); s.globe([(66, 14), (60, 24), (53, 24)], w * .5, on, f, v)
            for lo, la, m in ((41, 24, 1.7), (22, 39, 1.3), (74, 12, 1.5), (69, 26, 1.), (34, 9, 1.1)): s.star(lo, la, m * (1 if on == "a" else .6), on, f, v)
            for _ in range(7): lo, la = r.uniform(12, 70), r.uniform(28, 66); s.star(lo, la, .45, on, f, v)
        s.globe([(0, 17), (0, 48)], w * .55, on); s.globe([(-9, 30), (0, 33.5), (9, 30)], w * .55, on); s.star(0, 33.5, 2.6, on, hollow=2 if on == "a" else 1); s.star(0, 17, .9, on)
        for f in (1, -1): s.globe([(0, 48), (9, 57), (19, 55)], w * .5, on, f)

def runes(s, p):
    """Obsidians: the signs of the mother, the father and the dead, pricked with needle and soot."""
    r = np.random.default_rng(p.seed + 3); pick = lambda: RUNES[r.integers(len(RUNES))]
    for x in np.linspace(-34, 34, 7): s.glyph(pick(), x, 783 + 3.5 * np.cos(x / 25) + r.normal(0, .5), 11, 1.25, tilt=r.normal(0, 4) - x * .25)
    s.line([(-43, 774), (-20, 775.5), (0, 773.5), (20, 775.5), (43, 774)], .9); s.line([(-42, 793), (-20, 795), (0, 793.5), (20, 795), (42, 793)], .9)
    for f in (1, -1):
        s.line([(31, 716), (31.5, 700), (33, 684), (33, 668)], 2.2, flip=f); s.line([(36.5, 716), (37, 702), (38, 690)], 1.1, flip=f)
        for k, z in enumerate((706, 693, 680)): s.glyph(pick(), 47 - 1.2 * k, z, 9.5, 1.1, f, 8)
    for x in (-9, -3, 3, 9): s.line([(x, 640), (x * 1.05, 625)], 1.7 if abs(x) < 5 else 1.2)
    a = np.random.default_rng(8).normal(size=(256, 512)).astype("f"); import cv2; a = cv2.resize(cv2.GaussianBlur(a, (0, 0), 1.2), (s.W, s.H)); s.a *= np.clip(.86 + .5 * a / a.std() * .35, .45, 1)      # old ink fades unevenly

# ------------------------------------------------------------ the six

C = {"caucasian": 1.}
PILOT = {
    "augustus": Person("augustus", "gold", "augustus", True, 50, 11, C, .75, .26, .7, .85, .62, dict([("cheek-volume", -.55), ("eye-height2", -.35)]), skin="#d2a07a", hair="#b98f4c", scar=True, stubble=.04, flush=.5, arch=.7, brow_wide=.85, pose=(-24, 9, 1.5, 0)),
    "bellona": Person("bellona", "gold", "bellona", False, 25, 5, C, .6, .45, .65, .95, .42, dict([("eye-height2", -.3), ("eye-height1", -.2), ("mouth-scale-horiz", .1)]), skin="#e6b592", hair="#e0b458", iris=("#7cc0ee", "#3f86c8", "#b5811c"), lips="#c0685c", scar=True, brow=.75, brow_wide=.68, arch=.8, pose=(24, -10, 0, 2)),
    "copper": Person("copper", "copper", "", True, 73, 23, C, .35, .40, .35, .25, .35, dict([("nose-scale-vert", .5), ("nose-point", -.4), ("ear-scale", .5)]), skin="#d9a98a", hair="#b87a50", iris=("#d58a4c", "#9a5426", "#3a1a0a"), flush=.9, tired=.6, brow_long=1.35, brow_lift=1.7, brow_hex="#a9764e", pose=(-18, 6, -1, 2)),
    "red": Person("red", "red", "", True, 38, 31, C, .7, .22, .2, .3, .5, dict([("cheek-volume", -.6), ("nose-hump", .5)]), dict(nose=.3, under=.3, brow=.3, crow=.4), skin="#bd7f5d", hair="#9c3f1c", iris=("#c8643a", "#8a3416", "#2c0c05"), flush=1., weather=1., tired=.7, stubble=.75, dry=.04, cuts=([(22, 752), (27, 744), (30, 741)],), brow=1.1, pose=(20, -8, -1, -2)),
    "blue": Person("blue", "blue", "", False, 30, 42, {"caucasian": .65, "asian": .35}, .3, .28, .55, .75, .15, dict([("eye-scale", .25), ("neck-scale-vert", .5), ("neck-scale-horiz", -.5)]), skin="#dcc0b4", hair="#8fa3b8", iris=("#6fd0ff", "#1f7fd6", "#0a2550"), lips="#b98484", flush=.35, pale=1., tired=.35, lash=.55, brow=0, ink=star_lines, ink_color="#1c6fc4", ink_glow="#3fa8ff", ink_alpha=.85, glow=.22, pose=(-16, 10, 2, -2)),
    "obsidian": Person("obsidian", "obsidian", "", True, 36, 57, {"caucasian": .8, "asian": .2}, 1., .62, 1., .45, 1., dict([("nose-hump", .4), ("nose-width2", .5), ("chin-width", .4)]), dict(glabella=.4, nose=.2), skin="#dcc7ba", hair="#e9e4d8", iris=("#15131a", "#0a090d", "#020203"), flush=.55, pale=.8, weather=.6, glow=0., cuts=([(-22, 762), (-27, 745), (-31, 742)], [(12, 676), (16, 664), (15, 652)], [(46, 712), (52, 700), (50, 688)]), ink=runes, ink_color="#1b2a3c", ink_alpha=.78, brow=1.1, brow_wide=1.15, brow_hex="#cfc8ba", pose=(14, -6, -2, 0)),
}
