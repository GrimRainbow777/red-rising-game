"""Draws the picture that stands on the black screen while the program starts: the sign of the Society as the interface shows it, a pyramid in a ring with stepped wings.

usage: python make_splash.py path/to/project     (needs rsvg-convert and Pillow)
It writes assets/splash.png. The title page begins with the same black sky, so the sign fades from the eye and the sun comes up behind the great pyramid.
"""
import io, pathlib, subprocess, sys
from PIL import Image

W, H, X, Y, R = 720, 240, 360, 120, 74
def bar(x, y, wide, high, tone): return f'<rect x="{x:.1f}" y="{y:.1f}" width="{wide:.1f}" height="{high:.1f}" fill="{tone}"/>'

body = f'<circle cx="{X}" cy="{Y}" r="{R}" fill="none" stroke="#f1f1ee" stroke-width="4"/><circle cx="{X}" cy="{Y}" r="{R - 9}" fill="none" stroke="#f1f1ee" stroke-opacity=".35" stroke-width="1"/>'
# The wings: three bars on each side that grow shorter toward the foot, each with a finer one below it.
for i, (far, y) in enumerate(((250, -34), (206, -10), (162, 14))):
    near = (max(0, R * R - y * y)) ** .5 + 16
    for s, x in ((-1, X - far), (1, X + near)): body += bar(x, Y + y, far - near, 5, "#f1f1ee") + bar(x + (16 if s < 0 else 0), Y + y + 9, far - near - 16, 1, "#8b8d92")
# The pyramid in its six layers. Only the lowest one has a color.
h, top, k = 84 / 6, Y - 50, 3 ** -.5
for i in range(6):
    a, b, tone = i * h, (i + 1) * h - 2.6, "#e4331f" if i == 5 else "#f1f1ee"
    body += f'<path d="M{X - a * k:.2f} {top + a:.2f} L{X + a * k:.2f} {top + a:.2f} L{X + b * k:.2f} {top + b:.2f} L{X - b * k:.2f} {top + b:.2f} Z" fill="{tone}"/>'
svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">{body}</svg>'
png = subprocess.run(["rsvg-convert", "-f", "png"], input=svg.encode(), stdout=subprocess.PIPE, check=True).stdout
Image.open(io.BytesIO(png)).save(pathlib.Path(sys.argv[1]) / "assets" / "splash.png", optimize=True)
