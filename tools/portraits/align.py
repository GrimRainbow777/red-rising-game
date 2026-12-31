"""Measures where the eyes of every painted person lie and how large the head is, and writes src/PortraitEyes.cs, so that in the game all eyes lie on one line
and all heads have one size. Run it again whenever pictures in assets/people change: python3 tools/portraits/align.py [PROCESSES=6]

It does not search in the pictures (a dark face in violet light led that astray by half a head), it asks the camera of the painter: every person is built and dressed as
for the painting, because the camera makes room for high hair, but nothing is rendered. What is measured is kept in RR_EYES, by the programs that could change it."""
import glob, hashlib, json, os, subprocess, sys, numpy as np
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, "..", ".."); KEPT = os.environ.get("RR_EYES", "/tmp/v6_heads/eyes")
files = [f for f in sorted(glob.glob(os.path.join(ROOT, "assets/people/*.webp"))) if "speaker_" not in f]; people_ = {}
for f in files: n, m = os.path.basename(f)[:-5].rsplit("_", 1); people_.setdefault(n, []).append(m)
stamp = hashlib.md5(b"".join(open(f"{HERE}/{f}", "rb").read() for f in sorted(os.listdir(HERE)) if f.endswith((".py", ".c")) and f.startswith(("cast", "people", "head", "hair", "base", "dress", "studio", "eyes")))).hexdigest()[:10]

def measure(n, moods):
    """In a process of its own: Blender does not give memory back. Places are parts of the picture."""
    sys.path.insert(0, HERE); import head, make, people, studio; found = {}; real, now = studio.picture, []
    class Enough(Exception): pass
    def shoot(e, samples, w, h, scale=1., **o):
        H = now[-1]; at = lambda *k: [float(x) for x in studio.project(head.bend(np.atleast_2d(np.mean([np.array(H.marks[i]) + ([0, -.014, 0] if "eyeball" in i else 0) for i in k], 0)), H.move))[0] / [w, h]]
        found[H.mood] = dict(eyes=at("eyeball_l", "eyeball_r"), chin=at("chin"), top=at("skull_top"), left=at("ear_out_l"), right=at("ear_out_r"), mouth=at("mouth"), aspect=w / h); raise Enough
    def picture(h, *a, **o):
        now.append(h)
        try: return real(h, *a, **o)
        except Enough: return None
    studio.shoot, studio.picture, studio.valet, make.follow = shoot, picture, lambda *a: None, lambda h: lambda q: q
    p = people.get(n); p.name = n + "~"; make.person(p, moods, None, .5, 1); return found      # with ~ in the name the clothes are not kept in the wardrobe

def one(n):
    f = f"{KEPT}/{n}_{stamp}.json"
    if not os.path.exists(f):
        r = subprocess.run([sys.executable, os.path.abspath(__file__), "ONE", n, f, *people_[n]], capture_output=True, text=True)
        if not os.path.exists(f): raise SystemExit(f"{n}: {r.stdout[-600:]}{r.stderr[-1200:]}")
    return json.load(open(f))

if sys.argv[1:2] == ["ONE"]:
    n, f, *moods = sys.argv[2:]; r = measure(n, moods); json.dump(r, open(f + ".tmp", "w")); os.replace(f + ".tmp", f); sys.exit()
os.makedirs(KEPT, exist_ok=True)
with ThreadPoolExecutor(int((sys.argv[1:] or [6])[0])) as pool: M = dict(zip(people_, pool.map(one, people_)))
def size(v):
    """How large the head looks: height from chin to skull and width from ear to ear, on the calmest picture there is, so that a mood never changes it."""
    v = next(v[m] for m in ("loyal", "doubtful", "hostile") if m in v); return ((v["chin"][1] - v["top"][1]) * abs(v["left"][0] - v["right"][0]) * v["aspect"]) ** .5
S = {n: size(v) for n, v in M.items()}; mid = float(np.median(list(S.values())))
rows = [f"{n}_{m} {(M[n][m]['eyes'][0] - .5) * 1000:.0f} {(M[n][m]['eyes'][1] - .325) * 1000:.0f} {mid / S[n] * 1000:.0f}" for n, ms in people_.items() for m in ms]
with open(os.path.join(ROOT, "src/PortraitEyes.cs"), "w") as o:
    o.write('namespace RedRising;\n\n/// <summary>Written by tools/portraits/align.py. How far the eyes of every painted person lie to the right and below the common place, in thousandths of the picture,\n/// and by how much the head has to grow to be as large as the others.</summary>\npublic static class PortraitEyes\n{\n    static Dictionary<string, (float Right, float Down, float Grow)>? all;\n')
    o.write('    public static (float Right, float Down, float Grow) Of(string picture) => (all ??= Table.Split(\'\\n\', StringSplitOptions.RemoveEmptyEntries).SelectMany(l => l.Split(", ")).Select(x => x.Split(\' \')).ToDictionary(x => x[0], x => (int.Parse(x[1]) / 1000f, int.Parse(x[2]) / 1000f, int.Parse(x[3]) / 1000f))).GetValueOrDefault(picture, (0, 0, 1));\n    const string Table = """\n')
    for i in range(0, len(rows), 6): o.write("        " + ", ".join(rows[i:i + 6]) + "\n")
    o.write('        """;\n}\n')
print(len(rows), "faces")
