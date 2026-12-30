"""A sheet to judge emblems by: every badge at 700, 256, 96, 48 and 28 pixels on black and on the graphite plate, next to its mark and its small sign.
usage: python sheet.py FOLDER OUT.png NAME [NAME ...]"""
import pathlib, sys
from PIL import Image, ImageDraw

def fit(path, size, tint=None):
    i = Image.open(path).convert("RGBA").resize((size, size), Image.LANCZOS)
    if tint: c = Image.new("RGBA", i.size, tint); c.putalpha(i.getchannel("A")); i = c
    return i
def sheet(folder, out, names):
    row = 760; s = Image.new("RGB", (1720, row * len(names)), (0, 0, 0)); d = ImageDraw.Draw(s)
    for k, n in enumerate(names):
        y = k * row; d.rectangle((1040, y, 1720, y + row), fill=(17, 18, 21)); f = pathlib.Path(folder); s.paste(fit(f / f"{n}.png", 700), (10, y + 30), fit(f / f"{n}.png", 700))
        for x, tone in ((730, None), (1060, None)):
            top = y + 30
            for size in (256, 96, 48, 28): i = fit(f / f"{n}.png", size); s.paste(i, (x, top), i); top += size + 18
            for j, (kind, size) in enumerate((("mark", 128), ("mark", 48), ("small", 48), ("small", 28), ("small", 16))):
                p = f / f"{n}_{kind}.png"
                if p.exists(): i = fit(p, size, (236, 236, 232)); s.paste(i, (x + 110 + (0, 134, 0, 60, 100)[j], y + 304 + (0, 0, 140, 140, 140)[j]), i)
        p = f / f"{n}_charge.png"
        if p.exists(): i = fit(p, 340); s.paste(i, (1350, y + 20), i)
        p = f / f"{n}_mark.png"
        if p.exists(): i = fit(p, 340, (236, 236, 232)); s.paste(i, (1350, y + 390), i)
    s.save(out)
if __name__ == "__main__": sheet(sys.argv[1], sys.argv[2], sys.argv[3:])
