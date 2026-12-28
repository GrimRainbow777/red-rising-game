"""Draws the icon of the game: a red planet in the curve of a golden slingblade.

usage: python make_app_icon.py path/to/project     (needs rsvg-convert and Pillow)
It writes icon.svg for Godot and assets/icon.ico for Windows. Small sizes get a simpler drawing with thicker shapes.
"""
import io, math, pathlib, subprocess, sys
from PIL import Image

def blade(cx, cy, r, wide, start, end, steps=64):
    """A curve that begins as wide as a handle, swells, and ends in a point. Angles run clockwise from the right, in degrees."""
    outer, inner = [], []
    for i in range(steps + 1):
        t = i / steps; a = math.radians(start + (end - start) * t)
        w = wide * (.42 + 1.25 * t) * (1 - t ** 3.2) if t < 1 else 0
        reach = r - 5 * t                                                   # the point leans in towards the planet
        outer.append((cx + math.cos(a) * (reach + w * .5), cy + math.sin(a) * (reach + w * .5)))
        inner.append((cx + math.cos(a) * (reach - w * .5), cy + math.sin(a) * (reach - w * .5)))
    return "M" + " L".join(f"{x:.1f} {y:.1f}" for x, y in outer + inner[::-1]) + " Z"

def icon(small):
    r, reach, wide = (70, 106, 40) if small else (64, 98, 30)
    cx, cy = 132, 118; start = 178
    a = math.radians(start); hx, hy = cx + math.cos(a) * reach, cy + math.sin(a) * reach; thick = wide * .42 + (6 if small else 3)
    high = 54 if small else 62
    land = "" if small else f'''
  <g clip-path="url(#disc)" fill="#6d1020" fill-opacity=".55">
    <path d="M60 104 Q92 88 122 100 T186 92 L204 100 Q170 116 140 112 T84 124 Q66 122 60 118 Z"/>
    <path d="M82 146 Q112 134 138 144 T190 138 Q172 162 140 160 T82 146 Z"/>
    <circle cx="112" cy="76" r="9"/>
  </g>'''
    stars = "" if small else '''
  <g fill="#cfe0ff"><circle cx="206" cy="40" r="2.4"/><circle cx="72" cy="38" r="1.6"/><circle cx="226" cy="214" r="1.8"/><circle cx="34" cy="206" r="2.2"/><circle cx="160" cy="26" r="1.4"/></g>'''
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
  <defs>
    <radialGradient id="planet" cx="104" cy="88" r="{r * 1.75:.0f}" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#ff7a52"/><stop offset=".45" stop-color="#d8342f"/><stop offset="1" stop-color="#4a0b1c"/></radialGradient>
    <linearGradient id="gold" x1="40" y1="60" x2="220" y2="230" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#c98a22"/><stop offset=".55" stop-color="#f6c650"/><stop offset="1" stop-color="#ffe9a6"/></linearGradient>
    <clipPath id="disc"><circle cx="{cx}" cy="{cy}" r="{r}"/></clipPath>
  </defs>
  <rect x="4" y="4" width="248" height="248" rx="46" fill="#0a1120" stroke="#2b3a59" stroke-width="{0 if small else 4}"/>{stars}
  <circle cx="{cx}" cy="{cy}" r="{r}" fill="url(#planet)"/>{land}
  <path d="{blade(cx, cy, reach, wide, start, -48)}" fill="url(#gold)"/>
  <rect x="{hx - thick / 2:.1f}" y="{hy - high:.1f}" width="{thick:.1f}" height="{high + 4}" rx="{thick * .3:.1f}" fill="#f6c650"/>
  <rect x="{hx - thick / 2 - 6:.1f}" y="{hy - 3:.1f}" width="{thick + 12:.1f}" height="{12 if small else 9}" rx="4" fill="#ffe9a6"/>
</svg>
'''

root = pathlib.Path(sys.argv[1])
(root / "icon.svg").write_text(icon(False))
def draw(size): return Image.open(io.BytesIO(subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size)], input=icon(size <= 32).encode(), stdout=subprocess.PIPE, check=True).stdout)).convert("RGBA")
sizes = [256, 128, 64, 48, 32, 24, 20, 16]; pictures = [draw(s) for s in sizes]
pictures[0].save(root / "assets" / "icon.ico", sizes=[(s, s) for s in sizes], append_images=pictures[1:])
