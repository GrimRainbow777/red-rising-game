"""Grades the footage of the HC: makes assets/footage/KEY.webp out of raw pictures of the game's own world.

usage: python make_footage.py RAW [KEY ..] [--out DIR] [--sheet FILE.jpg]
RAW holds KEY.png and, if the picture has depth, KEY_z.png (see src/Footage4Test.cs; the camera scripts are in tools/footage). Without keys it takes every picture in RAW that has a name of the library, so not those of tries (which begin with a number or with "t_"). A small copy for thumbnails goes to OUT/small.
Every picture gets the same look, that of an expensive broadcast: full but calm colors, warm lights over cool darks, a soft glow, air between near and far, a soft edge. grade.json only says what one picture needs besides:
  crop [x, y, w] (parts of the width and height, the frame stays 16:9) | air [meters, most] (haze in the color of the sky just above the land) | ev (stops brighter) | key (the middle gray to aim at) | haze [r, g, b, meters, most] | near [meters, meters] and far [meters, meters] (where the focus begins to go and is gone) | blur (how much)
  sun [x, y, strength] (shafts of light from there) | sat | warm | glow | edge | con (contrast) | flip | roll (degrees, to level the horizon) | paint [[x, y, r, strength, red, green, blue] ..] (soft lights) | quality
"""
import json, pathlib, sys
import cv2, numpy as np
from PIL import Image

HERE = pathlib.Path(__file__).resolve().parent; OUT = HERE.parent / "assets/footage"; W, H = 1280, 720
lin = lambda c: np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4).astype(np.float32)
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055).astype(np.float32)
luma = lambda c: c[..., 0] * .2126 + c[..., 1] * .7152 + c[..., 2] * .0722
soft = lambda c, s: cv2.GaussianBlur(c, (0, 0), s, borderType=cv2.BORDER_REPLICATE) if s > .3 else c
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))

def distance(path, size):
    """Meters to every point. The game writes the logarithm in red, in 255 steps, and the rest between two steps as a wave in green."""
    if not path.exists(): return None
    z = np.asarray(Image.open(path).convert("RGB"), np.float32) / 255; sky = z.max(2) < .012     # black in Blender, but for its dither: nothing is there, and that is far, not near
    # Some of the game's pictures hand over linear values and some do not, which depends on the renderer: the right reading is the one in which the wave fits the steps.
    fit = lambda q: float(np.mean(np.abs(np.abs(q[..., 0] * 16 % 1 * 2 - 1) - q[..., 1]))); z = min(z, srgb(z), key=fit)
    l, g = z[..., 0], z[..., 1]; n = np.floor(l * 16); up, down = (n + (g + 1) / 2) / 16, (n + (1 - g) / 2) / 16; best = l.copy(); err = np.full_like(l, 9)
    for k in (-1, 0, 1):
        for c in (up + k / 16, down + k / 16): e = abs(c - l); best = np.where(e < err, c, best); err = np.minimum(e, err)
    best = np.where(sky, 1, best)
    return cv2.resize(.5 * 120000 ** np.clip(best, 0, 1), size, interpolation=cv2.INTER_LINEAR).astype(np.float32)

def shafts(c, z, sun):
    """Light that falls past the edges of things: the bright far parts smeared away from the sun."""
    h, w = c.shape[:2]; small = cv2.resize(c, (w // 3, h // 3), interpolation=cv2.INTER_AREA); l = luma(small); src = small * step(.35, 1.2, l)[..., None]
    if z is not None: src *= step(4000, 20000, cv2.resize(z, (w // 3, h // 3), interpolation=cv2.INTER_AREA))[..., None] * .8 + .2
    hh, ww = l.shape; yy, xx = np.mgrid[0:hh, 0:ww].astype(np.float32); sx, sy = sun[0] * ww, sun[1] * hh; src *= np.exp(-((xx - sx) ** 2 + (yy - sy) ** 2) / (.45 * ww) ** 2)[..., None]
    out = src; reach = .55
    for _ in range(5):
        acc = np.zeros_like(out)
        for i in range(6): k = 1 - reach * i / 6; acc += cv2.remap(out, sx + (xx - sx) * k, sy + (yy - sy) * k, cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE) * (1 - i / 9)
        out = acc / 3.9; reach *= .45
    return cv2.resize(soft(out, 1.5), (w, h), interpolation=cv2.INTER_CUBIC) * sun[2]

def grade(raw, key, o):
    c = np.asarray(Image.open(raw / f"{key}.png").convert("RGB"), np.float32) / 255; h, w = c.shape[:2]; z = distance(raw / f"{key}_z.png", (w, h)); c = lin(c)
    def both(f): nonlocal c, z; c = f(c); z = None if z is None else f(z)
    if o.get("flip"): both(lambda a: a[:, ::-1].copy())
    if r := o.get("roll"): m = cv2.getRotationMatrix2D((w / 2, h / 2), r, 1 + abs(r) * .031); both(lambda a: cv2.warpAffine(a, m, (w, h), flags=cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE))
    x, y, k = o.get("crop", [0, 0, 1]); cw = int(w * k); ch = min(h, int(cw * 9 / 16)); x, y = int(x * w), int(y * h); both(lambda a: a[y:min(h, y + ch), x:x + cw].copy()); h, w = c.shape[:2]; unit = w / 1280
    if z is not None and (ar := o.get("air")):
        # The color of the haze is that of the sky just above the land, on each side for itself. A planet in the sky keeps most of its own.
        sky = (z > .9 * z.max()).astype(np.float32); low = sky * np.exp(-((np.arange(h, dtype=np.float32)[:, None] - (h - 1 - np.argmax(sky[::-1] > 0, 0))[None]) / (.10 * h)) ** 2); col = np.stack([(c[..., k] * low).sum(0) for k in range(3)], -1); n = low.sum(0)[:, None]; g1 = lambda a: cv2.GaussianBlur(a.astype(np.float32), (1, 2 * (w // 4) + 1), w / 9, borderType=cv2.BORDER_REPLICATE); own = .03 * n.mean() + 1e-3; tint = ((g1(col) + col.sum(0) / (n.sum() + 1e-6) * own) / (g1(n) + own))[None]     # where a mountain hides the sky it borrows the color of the whole
        a = ((1 - np.exp(-(z / ar[0]) ** 1.2)) * ar[1] * (1 - .6 * step(20000, 40000, z)) * (1 - step(.82, .94, z / z.max()))).astype(np.float32); a = soft(a, 1.2 * unit)[..., None]; c = c * (1 - a) + tint * a
    if hz := o.get("haze"):
        if z is not None: a = (1 - np.exp(-(np.maximum(z - hz[3] * .04, 0) / hz[3]) ** 1.15)) * hz[4] * (1 - step(.82, .94, z / z.max()) * float(z.max() > 3000)); a = soft(a.astype(np.float32), 1.2 * unit)[..., None]; c = c * (1 - a) + lin(np.array(hz[:3], np.float32)) * a
    if z is not None and ("near" in o or "far" in o):
        out = np.zeros_like(z); d = np.log(z)
        if "far" in o: out = step(np.log(o["far"][0]), np.log(o["far"][1]), d)
        if "near" in o: out = np.maximum(out, 1 - step(np.log(o["near"][0]), np.log(o["near"][1]), d))
        out = np.maximum(out, soft(out, 2 * unit)); top = 7 * o.get("blur", 1) * unit; lay = [c] + [soft(c, top * s) for s in (.22, .5, 1)]; pos = out * 3; c = sum(l * np.clip(1 - abs(pos - i), 0, 1)[..., None] for i, l in enumerate(lay))
    if s := o.get("sun"): c = c + shafts(c, z, s)
    for q in o.get("paint", []): yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); c = c + (np.exp(-((xx / w - q[0]) ** 2 + ((yy / h - q[1]) * .5625) ** 2) / q[2] ** 2) * q[3])[..., None] * lin(np.array(q[4:7], np.float32))
    c = cv2.resize(np.clip(c, 0, None), (W, H), interpolation=cv2.INTER_AREA) if w > W else cv2.resize(np.clip(c, 0, None), (W, H), interpolation=cv2.INTER_CUBIC); c = np.clip(c, 0, None)
    # Exposure: a part of the way to the middle gray of the look, so that a night stays a night and still can be read as a thumbnail.
    l = luma(c); mid = float(np.exp(np.mean(np.log(l + .004)))) ; c *= 2 ** o.get("ev", 0) * (o["key"] / max(mid, .004) if "key" in o else min(np.clip((.14 / max(mid, .004)) ** .35, .75, 1.45), max(.8, .62 / max(float(np.percentile(l, 96)), .05))))
    b = c * step(.70, 1.7, luma(c))[..., None]; bloom = soft(b, 3) * .5 + soft(b, 11) * .32 + soft(b, 38) * .28; c = c + bloom * .55 * o.get("glow", 1) + soft(c, 24) * .05
    # A curve with a soft shoulder: it keeps the color of lamps and skies instead of burning them out.
    l = luma(c)[..., None]; con = 1.12 * o.get("con", 1); t = .18 * (np.maximum(l, 1e-6) / .18) ** con; t = np.where(t > .55, .55 + .45 * (1 - np.exp(-(t - .55) / .45)), t); c = c * (t / np.maximum(l, 1e-6)); over = np.max(c, 2, keepdims=True); c = np.where(over > 1, c + (over - 1) * .35, c) / np.maximum(over, 1) ** .55
    l = luma(c)[..., None]; s = 1.10 * o.get("sat", 1); chroma = np.max(c, 2, keepdims=True) - np.min(c, 2, keepdims=True); rel = chroma / (np.max(c, 2, keepdims=True) + 1e-4); c = l + (c - l) * (s - .12 * step(.6, 1, rel))     # what is loud already gets no louder
    w8 = o.get("warm", 0); g = srgb(np.clip(c, 0, 1)); l = luma(g)[..., None]; cool, gold = np.array([-.012, .002, .020], np.float32), np.array([.010 + .02 * w8, .003, -.010 - .03 * w8], np.float32); g = g + cool * (1 - l) ** 3 * step(0, .06, l) * (1 - w8 * .7) + gold * 4 * l * l * (1 - l * .6) * .8
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); r = np.sqrt(((xx / W - .5) * 1.0) ** 2 + ((yy / H - .5) * .82) ** 2) / .64; g = g * (1 - .34 * o.get("edge", 1) * step(.42, 1.15, r))[..., None]
    g = g + (g - soft(g, 1.1)) * .35 * o.get("sharp", 1); g = .012 + g * .985
    return (np.clip(g, 0, 1) * 255 + np.random.default_rng(1).random(g.shape, np.float32) * .9).astype(np.uint8)

def sheet(files, path, across=4, tile=480):
    """A sheet for judging, with the name under every picture."""
    from PIL import ImageDraw
    hh = tile * 9 // 16; s = Image.new("RGB", (across * (tile + 6), (hh + 22) * ((len(files) + across - 1) // across)), (18, 18, 20)); d = ImageDraw.Draw(s)
    for i, f in enumerate(files): x, y = i % across * (tile + 6), i // across * (hh + 22); s.paste(Image.open(f).convert("RGB").resize((tile, hh), Image.LANCZOS), (x, y)); d.text((x + 4, y + hh + 4), pathlib.Path(f).stem, (220, 220, 220))
    s.save(path, quality=88)

if __name__ == "__main__":
    a = sys.argv[1:]; opt = {}
    for k in ("--out", "--sheet"):
        if k in a: i = a.index(k); opt[k] = a[i + 1]; del a[i:i + 2]
    raw = pathlib.Path(a[0]); out = pathlib.Path(opt.get("--out", OUT)); out.mkdir(parents=True, exist_ok=True); (out / "small").mkdir(exist_ok=True); book = json.loads((HERE / "footage/grade.json").read_text()); made = []
    for key in a[1:] or sorted({f.stem for f in raw.glob("*.png") if not f.stem.endswith("_z") and not f.stem.startswith("t_") and not f.stem[0].isdigit()}):
        o = book.get(key, {}); g = grade(raw, o.get("raw", key), o); f = out / f"{key}.webp"; pic = Image.fromarray(g); pic.save(f, quality=o.get("quality", 87), method=6); pic.resize((480, 270), Image.LANCZOS).save(out / "small" / f.name, quality=80, method=6); made.append(f); print(key, f.stat().st_size // 1024, "KB")
    if "--sheet" in opt: sheet(made, opt["--sheet"])
