"""Draws the icon of the game: the pyramid of the fourteen Colors in silver, with the Reds as its only colored layer. It is the picture of the title page.

usage: python make_app_icon.py path/to/project     (needs rsvg-convert and Pillow)
It writes icon.svg for Godot and assets/icon.ico for Windows. Small sizes get a simpler drawing: a tip, a layer, and the red base.
"""
import io, pathlib, subprocess, sys
from PIL import Image

K = 3 ** -.5
def poly(points, fill): return '<path d="M' + " L".join(f"{x:.2f} {y:.2f}" for x, y in points) + f' Z" fill="{fill}"/>'

def inset(points, by):
    """Moves every side of a convex shape inward, so that an even gap runs between neighbors."""
    n = len(points); area = sum(points[i][0] * points[(i + 1) % n][1] - points[(i + 1) % n][0] * points[i][1] for i in range(n)); s = 1 if area > 0 else -1; lines = []
    for i in range(n):
        (x0, y0), (x1, y1) = points[i], points[(i + 1) % n]; dx, dy = x1 - x0, y1 - y0; l = (dx * dx + dy * dy) ** .5; nx, ny = -dy / l * s * by, dx / l * s * by; lines.append((x0 + nx, y0 + ny, dx, dy))
    out = []
    for i in range(n):
        (px, py, pdx, pdy), (qx, qy, qdx, qdy) = lines[i - 1], lines[i]; t = ((qx - px) * qdy - (qy - py) * qdx) / (pdx * qdy - pdy * qdx); out.append((px + pdx * t, py + pdy * t))
    return out

def band(cx, top, h, a, b): return [(cx - a * h * K, top + a * h), (cx + a * h * K, top + a * h), (cx + b * h * K, top + b * h), (cx - b * h * K, top + b * h)] if a > 0 else [(cx, top), (cx + b * h * K, top + b * h), (cx - b * h * K, top + b * h)]

def icon(size):
    small = size <= 32; cx = 128; high, top, gap = (212, 18, 9 if size > 16 else 10) if small else (196, 29, 3.2); h = high / 6; body = []
    def add(points, fill): body.append(poly(inset(points, gap / 2), fill))
    if small:
        add(band(cx, top, h, 0, 2.55), "#f4f4f1"); add(band(cx, top, h, 2.55, 4.25), "#c9cbce"); add(band(cx, top, h, 4.25, 6), "#ee3a24")
    else:
        up = lambda i, r: [(cx + i * h * K, top + r * h), (cx + (i + 1) * h * K, top + (r + 1) * h), (cx + (i - 1) * h * K, top + (r + 1) * h)]
        down = lambda i, r: [(cx + (i - 1) * h * K, top + r * h), (cx + (i + 1) * h * K, top + r * h), (cx + i * h * K, top + (r + 1) * h)]
        add(up(0, 0), "#fbfbf8")
        for i, tone in zip((-1, 0, 1), ("#e2e3e5", "#f4f4f1", "#cfd1d4")): add((up if i else down)(i, 1), tone)
        for i, tone in zip((-2, -1, 0, 1, 2), ("#d6d7da", "#e6e7e8", "#cccED2", "#dcdddf", "#bcbec3")): add((down if i % 2 else up)(i, 2), tone)
        add(band(cx, top, h, 3, 4), "#c6c8cc"); w = 4 * h * K / 3; y0, y1 = top + 4 * h, top + 5 * h
        add([(cx - 4 * h * K, y0), (cx - w, y0), (cx - w, y1), (cx - 5 * h * K, y1)], "#b9bbc0"); add([(cx - w, y0), (cx + w, y0), (cx + w, y1), (cx - w, y1)], "#c9cbce"); add([(cx + w, y0), (cx + 4 * h * K, y0), (cx + 5 * h * K, y1), (cx + w, y1)], "#a9abb1")
        add(band(cx, top, h, 5, 6), "url(#red)")
    frame = "" if small else '<rect x="1.5" y="1.5" width="253" height="253" fill="none" stroke="#5a5c62" stroke-width="3"/>'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">
  <defs><linearGradient id="red" x1="0" x2="1" y1="0" y2="0"><stop offset="0" stop-color="#ff5038"/><stop offset=".55" stop-color="#e4331f"/><stop offset="1" stop-color="#a81c10"/></linearGradient></defs>
  <rect width="256" height="256" fill="#050608"/>{frame}
  ''' + "\n  ".join(body) + "\n</svg>\n"

if __name__ == "__main__":
    root = pathlib.Path(sys.argv[1]); (root / "icon.svg").write_text(icon(256))
    def draw(size): return Image.open(io.BytesIO(subprocess.run(["rsvg-convert", "-w", str(size), "-h", str(size)], input=icon(size).encode(), stdout=subprocess.PIPE, check=True).stdout)).convert("RGBA")
    sizes = [256, 128, 64, 48, 32, 24, 20, 16]; pictures = [draw(s) for s in sizes]
    pictures[0].save(root / "assets" / "icon.ico", sizes=[(s, s) for s in sizes], append_images=pictures[1:])
