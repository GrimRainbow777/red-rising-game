#!/usr/bin/env python3
"""Puts the fourteen Sigils on one sheet for the backs of the hands: assets/city/sigils.png, 4 x 4 fields in the order of body.COLORS.

Takes assets/sigils/NAME.svg where it exists. Otherwise a simple mark of our own stands in for it.
"""
import io
import os
import subprocess

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "..")
NAMES = ["gold", "silver", "white", "copper", "blue", "yellow", "green", "violet", "orange", "gray", "brown", "obsidian", "pink", "red"]
S, BIG = 256, 1024
# Strokes and fields in a square from -1 to 1: "l" line, "p" polygon, "o" ring (x, y, r)
MARKS = dict(gold=[("p", 0, -.8, .28, 0, 0, .8, -.28, 0), ("l", -.8, -.3, -.4, .5), ("l", .8, -.3, .4, .5)], silver=[("o", 0, 0, .62), ("l", 0, -.8, 0, .8)], white=[("l", 0, -.8, 0, .8), ("l", -.6, -.3, .6, -.3), ("l", -.35, .5, .35, .5)],
             copper=[("l", -.6, -.6, .6, -.6, .6, .6, -.6, .6, -.6, -.6), ("l", -.6, 0, .6, 0)], blue=[("p", 0, -.8, .6, .7, 0, .35, -.6, .7)], yellow=[("o", 0, -.3, .4), ("l", 0, .1, 0, .8), ("l", -.4, .45, .4, .45)], green=[("l", -.7, -.5, 0, .1, .7, -.5), ("l", 0, .1, 0, .8)],
             violet=[("l", -.7, .6, -.3, -.6, .1, .6, .5, -.6, .7, 0)], orange=[("o", 0, 0, .35), ("l", 0, -.85, 0, -.4), ("l", 0, .4, 0, .85), ("l", -.85, 0, -.4, 0), ("l", .4, 0, .85, 0)], gray=[("l", -.7, -.4, 0, .1, .7, -.4), ("l", -.7, .2, 0, .7, .7, .2)],
             brown=[("l", -.7, .5, .7, .5), ("l", -.5, .5, -.5, -.3, .5, -.3, .5, .5)], obsidian=[("p", -.7, -.6, .7, -.6, 0, .8)], pink=[("o", -.3, -.2, .32), ("o", .3, -.2, .32), ("l", 0, .1, 0, .8)], red=[("l", -.6, .7, .3, -.2), ("l", -.3, -.6, .4, -.5, .7, .2)])


def mark(name):
    svg = next((f for f in (os.path.join(d, name + ".svg") for d in ("/root/v4_shared/sigils", os.path.join(ROOT, "assets", "sigils"))) if os.path.exists(f)), "")
    if svg:
        im = Image.open(io.BytesIO(subprocess.run(["rsvg-convert", "-w", str(BIG), "-h", str(BIG), svg], capture_output=True, check=True).stdout)).convert("RGBA").split()[3]
    else:
        im = Image.new("L", (BIG, BIG))
        d, at = ImageDraw.Draw(im), lambda v: BIG / 2 + v * BIG * .46
        for kind, *v in MARKS[name]:
            p = [(at(a), at(b)) for a, b in zip(v[::2], v[1::2])]
            if kind == "p":
                d.polygon(p, fill=255)
            elif kind == "o":
                r = v[2] * BIG * .46
                d.ellipse([p[0][0] - r, p[0][1] - r, p[0][0] + r, p[0][1] + r], outline=255, width=110)
            else:
                d.line(p, fill=255, width=120, joint="curve")
    box = im.getbbox()
    im = im.crop(box)
    k = S * .82 / max(im.size)
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


sheet = Image.new("L", (S * 4, S * 4))
for i, n in enumerate(NAMES):
    m = mark(n)
    sheet.paste(m, (i % 4 * S + (S - m.width) // 2, i // 4 * S + (S - m.height) // 2))
out = Image.new("RGBA", sheet.size, (255, 255, 255, 0))
out.putalpha(sheet)
out.resize((512, 512), Image.LANCZOS).save(os.path.join(ROOT, "assets", "city", "sigils.png"))
