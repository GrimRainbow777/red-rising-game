"""Contact sheets of the icons on the grounds of the game, sampled the way the game does it, and a check of the drawing rules.

usage: python sheet.py out.png [name ...]          big ones above, then every size on black, graphite and silver
       python sheet.py --cards out.png [name ...]  192, 48, 24, 20 and 16 pixels side by side, one file for each ground
       python sheet.py --grid out.png [name ...]   a plain overview with names
       python sheet.py --family out.png            all icons, set by set, each with 72, 24, 20 and 16 pixels
       python sheet.py --tiny out.png [name ...]   24, 20, 16 and 13 pixels, magnified four times
       python sheet.py --check [name ...]          measures weight, gaps, lines and edges, and names icons that look alike
       python sheet.py --plan                      the names in PLAN.md that nobody has drawn yet
"""
import importlib, io, pathlib, re, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from pen import *
from draw import every

GROUNDS = [((0, 0, 0), (241, 241, 238)), ((17, 18, 21), (241, 241, 238)), ((203, 204, 206), (12, 13, 15))]


def alpha(name, lit, shade, size=GRID):
    png = subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size)], input=svg(lit, shade).encode(), capture_output=True, check=True).stdout
    return np.asarray(Image.open(io.BytesIO(png)).convert("RGBA"), float)[..., 3] / 255
def sampled(a, size):
    """What the game shows: a picture of 96 x 96 with mipmaps, mixed between the two nearest ones."""
    if size >= GRID: return a
    level, lod = [a], math.log2(GRID / size)
    while len(level) < lod + 2: b = level[-1]; level.append((b[0::2, 0::2] + b[1::2, 0::2] + b[0::2, 1::2] + b[1::2, 1::2]) / 4)
    def take(m):
        n = m.shape[0]; at = (np.arange(size) + .5) * n / size - .5; i = np.floor(at).astype(int); f = at - i; p = np.pad(m, 1, mode="edge"); i += 1
        row = p[i][:, :] * (1 - f)[:, None] + p[i + 1][:, :] * f[:, None]; return row[:, i] * (1 - f)[None] + row[:, i + 1] * f[None]
    k = int(lod); t = lod - k; return take(level[k]) * (1 - t) + take(level[k + 1]) * t
def stamp(img, a, x, y, ink):
    n = a.shape[0]; part = img[y:y + n, x:x + n]; part += (np.array(ink, float) - part) * a[..., None]


def big(icons, out):
    names = list(icons); cols = min(8, len(names)); rows = -(-len(names) // cols); cell = 216; sizes = [48, 24, 20, 16]; strip = 60; tall = 24 + strip * rows * 1
    width = max(cols * cell + 24, 24 + len(names) * 60) if len(names) <= 8 else cols * cell + 24
    img = np.zeros((rows * cell + 24 + 3 * (len(sizes) * 56 + 16) * 1, width, 3), float); img[:] = GROUNDS[1][0]
    small = {n: alpha(n, *icons[n]) for n in names}
    for i, n in enumerate(names): stamp(img, alpha(n, *icons[n], 192), 12 + i % cols * cell + 12, 12 + i // cols * cell + 12, GROUNDS[1][1])
    y = rows * cell + 24
    for ground, ink in GROUNDS:
        img[y:y + len(sizes) * 56 + 16] = ground; step = (width - 24) // max(len(names), 12)
        for r, s in enumerate(sizes):
            for i, n in enumerate(names): stamp(img, sampled(small[n], s), 12 + i * step + (step - s) // 2, y + 8 + r * 56 + (56 - s) // 2, ink)
        y += len(sizes) * 56 + 16
    Image.fromarray(img.clip(0, 255).astype("uint8")).save(out)
def cards(icons, out, cols=4):
    names = list(icons); w, h = 292, 236; font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 12); at = pathlib.Path(out)
    for word, (ground, ink) in zip(("black", "graphite", "silver"), GROUNDS):
        img = np.zeros((-(-len(names) // cols) * h + 20, cols * w + 20, 3), float); img[:] = ground
        for i, n in enumerate(names):
            x, y = 20 + i % cols * w, 14 + i // cols * h; stamp(img, alpha(n, *icons[n], 192), x, y, ink); a = alpha(n, *icons[n]); down = y + 14
            for s in (48, 24, 20, 16): stamp(img, sampled(a, s), x + 232 - s // 2, down, ink); down += s + 16
        p = Image.fromarray(img.clip(0, 255).astype("uint8")); d = ImageDraw.Draw(p)
        for i, n in enumerate(names): d.text((20 + i % cols * w + 96, 14 + i // cols * h + 200), n, tuple((g + k) // 2 for g, k in zip(ground, ink)), font, anchor="ma")
        p.save(at.with_stem(f"{at.stem}-{word}"))
def grid(icons, out, size=96, cols=12):
    names = list(icons); rows = -(-len(names) // cols); w, h = size + 40, size + 44; img = np.zeros((rows * h + 20, cols * w + 20, 3), float); img[:] = GROUNDS[1][0]
    for i, n in enumerate(names): stamp(img, alpha(n, *icons[n], size), 10 + i % cols * w + 20, 10 + i // cols * h + 10, GROUNDS[1][1])
    p = Image.fromarray(img.clip(0, 255).astype("uint8")); d = ImageDraw.Draw(p); font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 12)
    for i, n in enumerate(names): d.text((10 + i % cols * w + w / 2, 10 + i // cols * h + size + 18), n, (169, 171, 176), font, anchor="ma")
    p.save(out)


def family(icons, out, cols=13):
    """Everything on one page, so that somebody can judge whether it is one hand."""
    text = lambda n: ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", n); w, h, head = 126, 112, 46; sets = []
    for f in sorted(pathlib.Path(__file__).parent.glob("set_*.py")):
        names = [d.__name__ for d in importlib.import_module(f.stem).ICONS if d.__name__ in icons]
        if names: sets.append((f.stem[4:], names))
    img = np.zeros((sum(head - (-len(n) // cols) * h for _, n in sets) + 20, cols * w + 24, 3), float); img[:] = GROUNDS[1][0]; words = []; y = 10
    for title, names in sets:
        words.append((12, y + 14, f"{title}, {len(names)}", 15, (241, 241, 238))); y += head
        for i, n in enumerate(names):
            a = alpha(n, *icons[n]); x, v = 12 + i % cols * w, y + i // cols * h; stamp(img, alpha(n, *icons[n], 72), x, v, GROUNDS[1][1]); at = v
            for s in (24, 20, 16): stamp(img, sampled(a, s), x + 92 - s // 2, at, GROUNDS[1][1]); at += s + 6
            words.append((x, v + 78, n, 11, (140, 142, 148)))
        y -= -len(names) // cols * h
    p = Image.fromarray(img.clip(0, 255).astype("uint8")); d = ImageDraw.Draw(p)
    for x, v, s, n, c in words: d.text((x, v), s, c, text(n))
    p.save(out)


def tiny(icons, out, zoom=4):
    rows = []
    for s in (24, 20, 16, 13):
        img = np.zeros((s + 8, len(icons) * 32 + 8, 3), float); img[:] = GROUNDS[1][0]
        for i, n in enumerate(icons): stamp(img, sampled(alpha(n, *icons[n]), s), 8 + i * 32 + (24 - s) // 2, 4, (215, 215, 212))
        rows.append(img)
    a = np.concatenate(rows).clip(0, 255).astype("uint8"); Image.fromarray(a).resize((a.shape[1] * zoom, a.shape[0] * zoom), Image.NEAREST).save(out)


def thin(s, d):
    """The parts of a shape that a pen of width d cannot draw."""
    rest = s - s.buffer(-d / 2 + .05, 8).buffer(d / 2 + .25, 8); return [g for g in parts(rest) if g.area > d and max(math.dist(*k) for k in zip(g.minimum_rotated_rectangle.exterior.coords, g.minimum_rotated_rectangle.exterior.coords[1:])) > 2.4 * d]
def check(icons, all_icons):
    print(f"{'name':14}{'weight':>7}{'reach':>22}  remarks"); look = {}
    for n, (lit, shade) in all_icons.items(): a = sampled(alpha(n, lit, shade), 24); a = a - a.mean(); look[n] = a / (np.linalg.norm(a) or 1)
    for n, (lit, shade) in icons.items():
        both = lit | shade; w = (lit.area + SHADE * shade.area) / GRID ** 2 * 100; x0, y0, x1, y1 = both.bounds; say = []
        if min(x0, y0) < EDGE - .3 or max(x1, y1) > GRID - EDGE + .3: say.append("leaves the live area")
        if max(x1 - x0, y1 - y0) < GRID - 2 * EDGE - 4: say.append("too small")
        if abs((x0 + x1) / 2 - 48) > 3 or abs((y0 + y1) / 2 - 48) > 3: say.append("off center")
        if not 20 <= w <= 38: say.append("too light" if w < 20 else "too heavy")
        if t := [g for g in thin(shade, THICK - 1.2) if g.minimum_rotated_rectangle.area > 90]: say.append(f"{len(t)} shaded lines that will not show at 20 pixels, near {', '.join(f'{g.centroid.x:.0f},{g.centroid.y:.0f}' for g in t[:3])}")
        if t := thin(both, LINE - 1): say.append(f"{len(t)} thin spots near {', '.join(f'{g.centroid.x:.0f},{g.centroid.y:.0f}' for g in t[:3])}")
        if t := thin(box(-20, -20, 116, 116) - both, GAP - 1): say.append(f"{len(t)} narrow gaps near {', '.join(f'{g.centroid.x:.0f},{g.centroid.y:.0f}' for g in t[:3])}")
        near = sorted(((float((look[n] * o).sum()), m) for m, o in look.items() if m != n), reverse=True)[:2]; say += [f"looks like {m} ({v:.2f})" for v, m in near if v > .74]
        print(f"{n:14}{w:6.1f}%{f'{x0:.0f} to {x1:.0f}, {y0:.0f} to {y1:.0f}':>22}  {'. '.join(say)}")


def plan(icons):
    text = (pathlib.Path(__file__).parent / "PLAN.md").read_text(); part = ""
    for line in text.splitlines():
        if line.startswith("## Set"): part = line[3:].split(",")[0]
        if (m := re.match(r"\| `(\w+)`", line)) and m[1] not in icons: print(f"{part}: {line.strip('| ')}")


if __name__ == "__main__":
    a = sys.argv[1:]; mode = a.pop(0) if a and a[0].startswith("--") else ""; out = a.pop(0) if mode in ("", "--cards", "--grid", "--family", "--tiny") else ""; known = every(); chosen = {n: known[n] for n in a} if a else known
    if mode == "--check": check(chosen, known)
    elif mode == "--plan": plan(known)
    elif mode == "--cards": cards(chosen, out)
    elif mode == "--grid": grid(chosen, out)
    elif mode == "--family": family(chosen, out)
    elif mode == "--tiny": tiny(chosen, out)
    else: big(chosen, out)
