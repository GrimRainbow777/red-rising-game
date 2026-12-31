"""Makes assets/footage/near/KEY.webp: how near everything in a picture of the HC is, white is close by. hc_film.gdshader slides near things further than far ones, so that a still picture gets depth.

usage: python make_near.py RAW [KEY ..]     (RAW as for make_footage.py: it needs KEY_z.png)
"""
import json, pathlib, sys
import cv2, numpy as np
from PIL import Image
from make_footage import HERE, OUT, distance

WIDE, HIGH = .045, .012     # how fast the map may fall, per point of 320 x 180, for a picture that slides by .018 of its width at most (Move in HcFilm.cs)

def near(raw, key, o):
    name = o.get("raw", key); w, h = Image.open(raw / f"{name}.png").size; z = distance(raw / f"{name}_z.png", (w, h))
    if z is None: return None
    # The same way through flip, roll and crop as the picture itself.
    if o.get("flip"): z = z[:, ::-1].copy()
    if r := o.get("roll"): m = cv2.getRotationMatrix2D((w / 2, h / 2), r, 1 + abs(r) * .031); z = cv2.warpAffine(z, m, (w, h), flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    x, y, k = o.get("crop", [0, 0, 1]); cw = int(w * k); ch = min(h, int(cw * 9 / 16)); x, y = int(x * w), int(y * h); z = z[y:min(h, y + ch), x:x + cw]
    # What matters is one over the distance, measured against the picture's own nearest things. Near things grow a little over their edges, or they would drag a border of the background along.
    n = 1 / np.maximum(z, .5); lo, hi = np.percentile(n, 4), np.percentile(n, 97); n = np.clip((n - lo) / max(hi - lo, 1e-6), 0, 1); n = cv2.resize(n.astype(np.float32), (320, 180), interpolation=cv2.INTER_AREA)
    # A spark or a flake is no body: what is small leaves the map, or each of them would pull a dent into the picture.
    flat = cv2.morphologyEx(n, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)); hat = n - flat > .05; _, label, stats, _ = cv2.connectedComponentsWithStats(hat.astype(np.uint8)); n = np.where(hat & (stats[label, cv2.CC_STAT_AREA] < 30), flat, n)
    # Around whatever is near the map falls off as gently as a tent. The shader pulls the picture by this map, and where it falls faster than the picture is pulled a straight line behind a head becomes a loop.
    # The camera slides sideways: what changes from left to right only makes a wall wider or narrower, but what changes from top to bottom bends every tower. So the tent is steep to the sides and long upwards.
    n = cv2.dilate(n, np.ones((3, 3), np.uint8)); side, up = np.ones((1, 3), np.uint8), np.ones((3, 1), np.uint8)
    for _ in range(int(1 / HIGH) + 1): n = np.maximum(n, cv2.dilate(n, side) - WIDE); n = np.maximum(n, cv2.dilate(n, up) - HIGH)
    return (cv2.GaussianBlur(n, (0, 0), sigmaX=1.8, sigmaY=4) * 255).astype(np.uint8)

if __name__ == "__main__":
    raw = pathlib.Path(sys.argv[1]); out = OUT / "near"; out.mkdir(parents=True, exist_ok=True); book = json.loads((HERE / "footage/grade.json").read_text())
    for key in sys.argv[2:] or sorted(f.stem for f in OUT.glob("*.webp")):
        try: g = near(raw, key, book.get(key, {}))
        except FileNotFoundError: g = None
        if g is None: print(key, "has no depth"); continue
        Image.fromarray(g).save(out / f"{key}.webp", quality=88, method=6)
