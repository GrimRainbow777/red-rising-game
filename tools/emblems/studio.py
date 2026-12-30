"""The light of the photo studio, shared by the quick look and by Blender."""
import math
import cv2, numpy as np


def studio(w=1024):
    """The light of the studio as a picture of all directions: a big soft window upper left, a cool strip on the right, a low warm floor, dark walls so that metal has something to be black in."""
    h = w // 2; u = (np.arange(w) + .5) / w; v = (np.arange(h) + .5) / h; U, V = np.meshgrid(u, v)
    a = (0.5 - U) * math.tau; e = (V - .5) * math.pi; x, y, z = np.cos(e) * np.cos(a), np.cos(e) * np.sin(a), np.sin(e)       # z towards the camera, y up in the picture
    img = np.zeros((h, w, 3), np.float32)
    def step(a, b, t): t = np.clip((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
    def box(d, up, wide, high, soft, color):
        d = np.array(d, float); d /= np.linalg.norm(d); r = np.cross(up, d); r /= np.linalg.norm(r); t = np.cross(d, r); f = x * d[0] + y * d[1] + z * d[2]; ok = f > .05; f = np.maximum(f, .05)
        p, q = (x * r[0] + y * r[1] + z * r[2]) / f, (x * t[0] + y * t[1] + z * t[2]) / f; m = ok * step(wide + soft, wide - soft, np.abs(p)) * step(high + soft, high - soft, np.abs(q)); img[:] += (m[..., None] * np.array(color, np.float32))
    img += (.030 + .10 * step(-.2, 1, y) * step(-.1, .7, z))[..., None] * np.array([1, .97, .93], np.float32)                                    # the room
    box((-.52, .70, .62), (0, 0, 1), .50, .34, .10, (7.6, 7.2, 6.6))                                                                              # the window
    box((-.95, .05, .30), (0, 0, 1), .16, .50, .08, (1.9, 1.9, 2.0))
    box((.93, .28, .30), (0, 0, 1), .10, .60, .05, (3.2, 3.5, 4.0))                                                                               # the strip
    box((.25, -.92, .22), (0, 0, 1), .75, .16, .12, (1.15, .92, .70))                                                                             # the floor
    box((.10, .22, 1), (0, 1, 0), .50, .16, .14, (.42, .41, .40))                                                                                 # a faint sheet above the camera
    return img


_soft = {}
def _blurred(rough):
    if rough not in _soft: s = studio(256); p = np.concatenate([s, s, s], 1); _soft[rough] = cv2.GaussianBlur(p, (0, 0), 1 + rough * 46)[:, 256:512]
    return _soft[rough]

def look(H, k=1.0, color=(.95, .62, .22), rough=.24, exposure=1.3):
    """A quick picture of a relief without Blender: the studio mirrored in the slopes, darker in the depths. No light bounces between the parts."""
    H = np.maximum(H, -30).astype(np.float32); gy, gx = np.gradient(H * 1.0); gy *= k; gx *= k; nz = 1 / np.sqrt(1 + gx * gx + gy * gy); nx, ny = -gx * nz, gy * nz
    x, y, z = 2 * nz * nx, 2 * nz * ny, 2 * nz * nz - 1; h, w = 128, 256; u = (.5 - np.arctan2(y, x) / math.tau) % 1 * w; v = (np.arcsin(np.clip(z, -1, 1)) / math.pi + .5) * h
    lit = cv2.remap(_blurred(rough), u.astype(np.float32), v.astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE); dark = np.ones_like(H)
    for s, a in ((3, .4), (9, .4), (26, .4)): dark -= a * np.clip((cv2.GaussianBlur(H, (0, 0), s * k) - H) / (s * 1.6), 0, 1)
    c = np.asarray(color, np.float32); deep = np.clip(dark, .06, 1)[..., None]; rgb = lit * c * deep ** (1 + .5 * (1 - c))
    return develop(rgb * exposure)

def develop(light):
    """Linear light to 8 bit RGB: a soft shoulder for the highlights."""
    x = np.maximum(light, 0); x = x * (1 + x / 9) / (1 + x * .62); return (np.clip(np.where(x < .0031308, 12.92 * x, 1.055 * np.maximum(x, 1e-6) ** (1 / 2.4) - .055), 0, 1) * 255 + .5).astype(np.uint8)
