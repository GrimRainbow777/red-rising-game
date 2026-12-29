"""Paints the four signs of the Rising that appear on the walls of a city, as if somebody had been in a hurry.

usage: python3 tools/make_marks.py path/to/project     (needs rsvg-convert, numpy, scipy and Pillow)
It writes assets/cityview/marks.png: one row of four signs, white with alpha. The shader of the walls gives them their color.
"""
import io, pathlib, subprocess, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

SIZE = 384
HELM = '<path d="M50 20 C70 20 77 36 76 54 L70 80 L58 88 V62 L68 54 V48 L52 53 V60 H48 V53 L32 48 V54 L42 62 V88 L30 80 L24 54 C23 36 30 20 50 20 Z"/><path d="M47 18 L50 4 L53 18 Z M33 22 L28 9 L40 18 Z M67 22 L72 9 L60 18 Z M23 33 L12 25 L28 28 Z M77 33 L88 25 L72 28 Z"/>'
BLADE = '<path d="M20 92 L27 96 L45 62 L38 58 Z M34 54 L51 63 L54 57 L37 48 Z M43 53 C38 30 58 8 88 14 C70 18 58 34 55 58 Z"/>'
SIGNS = [
    HELM,
    BLADE,
    f'<g transform="translate(16 2) scale(.68)">{HELM}</g><path d="M8 58 C16 84 42 98 66 92 C82 88 92 76 95 60 C84 76 70 82 54 81 C34 80 20 72 14 54 Z"/>',
    # The pyramid of the Society in its ring, struck through.
    '<path fill-rule="evenodd" d="M50 6 A44 44 0 1 1 49.9 6 Z M50 14 A36 36 0 1 0 50.1 14 Z"/><path d="M48 24 L51 68 H22 Z M53 25 L78 68 H57 Z"/><path d="M3 99 L-3 92 L93 4 L99 11 Z"/>',
]

def paint(shape, seed):
    rng = np.random.default_rng(seed); n = SIZE
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-8 -4 116 116" width="{n}" height="{n}" fill="#fff">{shape}</svg>'
    a = np.asarray(Image.open(io.BytesIO(subprocess.run(["rsvg-convert"], input=svg.encode(), capture_output=True, check=True).stdout)).convert("RGBA"))[..., 3] / 255
    def cloud(s): c = nd.gaussian_filter(rng.standard_normal((n, n)), s, mode="wrap"); return c / c.std()
    # A hand that shakes: every point moves a little.
    y, x = np.mgrid[0:n, 0:n].astype(float); a = nd.map_coordinates(a, [y + cloud(26) * 4 + cloud(5) * 1.2, x + cloud(26) * 4 + cloud(5) * 1.2], order=1)
    soft = nd.gaussian_filter(a, 2.5); a = np.clip((soft - .42) * 7, 0, 1)
    # The brush ran dry here and there, along its strokes.
    streaks = nd.gaussian_filter(rng.standard_normal((n, n)), (14, 1.1)); streaks /= streaks.std(); a *= np.clip(1.25 - np.clip(streaks + cloud(30) * .9 - 1.0, 0, 1) * 1.1, .12, 1)
    # Fine drops around it, and paint that runs down from its lower edges.
    a = np.maximum(a, np.clip(nd.gaussian_filter(a, 9) * 1.6, 0, 1) * (cloud(.9) > 2.1) * .8)
    edge = np.argwhere((a[:-4] > .8) & (a[4:] < .2)); rng.shuffle(edge)
    for r, c in edge[:9]:
        wide = rng.uniform(1.6, 3.2); long = int(rng.uniform(18, 74)); rows = np.arange(r - 4, min(n - 4, r + long)); cols = np.arange(n)
        end = rows - (r + long - 5); width = np.where(end > -5, 1.4 * wide * np.sqrt(np.clip(1 - (end / 5) ** 2, 0, 1)), wide * (1 - .35 * (rows - r) / long))[:, None]; a[rows] = np.maximum(a[rows], np.clip(width + .5 - abs(cols[None] - c), 0, 1) * .95)
    a[[0, 1, -2, -1]] = 0; a[:, [0, 1, -2, -1]] = 0; return a

if __name__ == "__main__":
    row = np.concatenate([paint(s, i + 3) for i, s in enumerate(SIGNS)], 1); out = np.full((*row.shape, 4), 255, np.uint8); out[..., 3] = np.round(row * 255)
    Image.fromarray(out).save(pathlib.Path(sys.argv[1]) / "assets/cityview/marks.png", optimize=True)
