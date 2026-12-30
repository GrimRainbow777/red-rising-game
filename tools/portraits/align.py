"""Finds how far every painted face is from the place where the face of an average person sits, and writes src/PortraitEyes.cs, so that in the game all eyes lie on one line
and all heads have one size. Run it again whenever pictures in assets/people change: python3 tools/portraits/align.py"""
import glob, os, cv2, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, "..", ".."); W, H, C = 320, 384, (160, 125)      # every picture at this size, and the place between the eyes
files = [f for f in sorted(glob.glob(os.path.join(ROOT, "assets/people/*.webp"))) if "speaker_" not in f]

def relief(f):
    """The face without its light and its color: only what is darker or brighter than its surroundings, as brows, eyes, nose and mouth are."""
    a = cv2.imread(f, cv2.IMREAD_UNCHANGED); g = cv2.resize(cv2.cvtColor(a[..., :3], cv2.COLOR_BGR2GRAY).astype(np.float32) * (a[..., 3] / 255.), (W, H), interpolation=cv2.INTER_AREA)
    m = cv2.GaussianBlur(g, (0, 0), 14); return ((g - m) / (np.sqrt(cv2.GaussianBlur((g - m) ** 2, (0, 0), 14)) + 6)).astype(np.float32)
def warp(g, dx, dy, k): return cv2.warpAffine(g, np.array([[k, 0, C[0] - k * C[0] - dx * k], [0, k, C[1] - k * C[1] - dy * k]], np.float32), (W, H))

G = [relief(f) for f in files]; T = np.zeros((len(files), 3)); T[:, 2] = 1; x0, x1, y0, y1, m = 100, 220, 70, 200, 26
for _ in range(5):
    mean = np.mean([warp(g, *t)[y0:y1, x0:x1] for g, t in zip(G, T)], 0).astype(np.float32)
    for i, g in enumerate(G):
        best = -9
        for k in np.arange(.86, 1.15, .02):
            _, v, _, p = cv2.minMaxLoc(cv2.matchTemplate(warp(g, 0, 0, k)[y0 - m:y1 + m, x0 - m:x1 + m], mean, cv2.TM_CCOEFF_NORMED)); v -= .6 * abs(k - 1)
            if v > best: best = v; T[i] = (p[0] - m) / k, (p[1] - m) / k, k
    T[:, :2] -= np.median(T[:, :2], 0); T[:, 2] /= np.median(T[:, 2])
rows = [f"{os.path.basename(f)[:-5]} {t[0] / W * 1000:.0f} {t[1] / H * 1000:.0f} {t[2] * 1000:.0f}" for f, t in zip(files, T)]
with open(os.path.join(ROOT, "src/PortraitEyes.cs"), "w") as o:
    o.write('namespace RedRising;\n\n/// <summary>Written by tools/portraits/align.py. How far the eyes of every painted person lie to the right and below the common place, in thousandths of the picture,\n/// and by how much the head has to grow to be as large as the others.</summary>\npublic static class PortraitEyes\n{\n    static Dictionary<string, (float Right, float Down, float Grow)>? all;\n')
    o.write('    public static (float Right, float Down, float Grow) Of(string picture) => (all ??= Table.Split(\'\\n\', StringSplitOptions.RemoveEmptyEntries).SelectMany(l => l.Split(", ")).Select(x => x.Split(\' \')).ToDictionary(x => x[0], x => (int.Parse(x[1]) / 1000f, int.Parse(x[2]) / 1000f, int.Parse(x[3]) / 1000f))).GetValueOrDefault(picture, (0, 0, 1));\n    const string Table = """\n')
    for i in range(0, len(rows), 6): o.write("        " + ", ".join(rows[i:i + 6]) + "\n")
    o.write('        """;\n}\n')
print(len(rows), "faces")
