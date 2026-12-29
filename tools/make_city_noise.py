"""Makes assets/cityview/noise.png: four seamless noises in one picture for the ground, clouds, water and smoke of the city view.
R soft clouds, G ridges, B cells, A fine grain. Run: python3 tools/make_city_noise.py"""
import numpy as np
from PIL import Image
from pathlib import Path

N = 512
rng = np.random.default_rng(11)
fy, fx = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N, indexing="ij")
f = np.hypot(fx, fy); f[0, 0] = 1

def spectral(power, low=1, high=N):
    """Noise from random waves, which repeats without a seam."""
    s = np.fft.fft2(rng.standard_normal((N, N))) * f ** -power * (f >= low) * (f <= high)
    n = np.fft.ifft2(s).real
    return (n - n.mean()) / n.std()

def even(n):
    """Spreads the values evenly from 0 to 1."""
    r = np.empty(N * N); r[np.argsort(n, axis=None)] = np.linspace(0, 1, N * N)
    return r.reshape(N, N)

soft = even(spectral(1.75, 2))
ridge = np.zeros((N, N))
for low, amount in ((3, 1), (6, .55), (13, .3), (27, .16), (55, .09)):
    ridge += amount * (1 - np.abs(spectral(.6, low, low * 2.2)) * .9).clip(0) ** 2
ridge = even(ridge)
pts = rng.random((90, 2)) * N
y, x = np.mgrid[0:N, 0:N]
near = np.full((N, N), 1e9); second = near.copy()
for px, py in pts:
    dx = np.abs(x - px); dy = np.abs(y - py); d = np.hypot(np.minimum(dx, N - dx), np.minimum(dy, N - dy))
    second = np.minimum(second, np.maximum(near, d)); near = np.minimum(near, d)
cells = ((second - near) / 40).clip(0, 1)
grain = even(spectral(.7, 20))
out = Path(__file__).parent.parent / "assets/cityview/noise.png"
Image.fromarray((np.dstack([soft, ridge, cells, grain]) * 255).astype(np.uint8)).save(out, optimize=True)
print(out, out.stat().st_size)
