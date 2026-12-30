"""Makes the emblems of the game as sculptures. (HOWTO follows)"""
import importlib, os, pathlib, subprocess, sys, tempfile, time
import cv2, numpy as np
HERE = pathlib.Path(__file__).parent; sys.path.insert(0, str(HERE))
from relief import *; from studio import develop, look; import badge

TMP = pathlib.Path(os.environ.get("EMBLEMS", "/tmp/emblems")); TMP.mkdir(exist_ok=True, parents=True)

def forge(r, color, shine, under, pixels, samples, mesh, name):
    a, b = TMP / f"{name}.npz", TMP / f"{name}.npy"; np.savez(a, H=np.maximum(r.H, -12), color=color, look=shine, under=under.astype(F)); subprocess.run([sys.executable, str(HERE / "forge.py"), str(a), str(b), str(pixels), str(samples), str(mesh)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    return np.load(b)

def whole(name, scale):
    m = importlib.import_module(name); r = Relief(scale); m.draw(r); d = badge.inside(r); m.badge(r, d); return m, r, d

def main(name, scale=1.0, pixels=1024, samples=48, mesh=1024, quick=False):
    t = time.time(); m, r, d = whole(name, scale); print(name, r.count, "shapes", "%.0f s" % (time.time() - t), flush=True); color, shine = badge.paint(r, m.STUFFS, **getattr(m, "AGE", {})); under = m.under(r) * r.where("field")
    if quick: pic = look(r.H + under * .4, r.k, color, .3); pixels = r.n
    else: light = forge(r, color, shine, under, pixels, samples, mesh, name); np.save(TMP / f"{name}_light.npy", light); pic = develop(light * getattr(m, "LIGHT", 1.3))
    a = np.clip(cv2.resize(d, (pixels, pixels), interpolation=cv2.INTER_AREA) * pixels / 1024 + .5, 0, 1); over = cv2.resize(((r.H > 14) & (r.S != r._id("rim"))).astype(F), (pixels, pixels), interpolation=cv2.INTER_AREA); a = np.maximum(a, np.clip(over * 1.0, 0, 1))
    cv2.imwrite(str(TMP / f"{name}{'_quick' if quick else ''}.png"), np.dstack([pic[..., ::-1], (a * 255 + .5).astype(np.uint8)])); print("%.0f s" % (time.time() - t))

def signs(name, scale=2.0):
    """The mark and the small sign."""
    from stencil import Stencil
    m = importlib.import_module(name); a = Stencil(scale, 5); m.mark(a); cv2.imwrite(str(TMP / f"{name}_mark.png"), a.fitted(512)); b = Stencil(1.0); m.small(b); cv2.imwrite(str(TMP / f"{name}_small.png"), b.fitted(256, .0))

if __name__ == "__main__":
    if "signs" in sys.argv: signs(sys.argv[1]); sys.exit()
    a = sys.argv[1:]; quick = "quick" in a; a = [x for x in a if x != "quick"]; main(a[0], *(float(a[1]) if len(a) > 1 else 1.0,), *(int(x) for x in a[2:]), quick=quick)
