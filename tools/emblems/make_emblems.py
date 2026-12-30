"""Makes the emblems of the game: sculpted reliefs in metal and enamel, their marks in one color and their small signs.

HOWTO
  python make_emblems.py NAME            everything for one emblem at full size, into assets/crests (about 10 minutes, needs the module bpy)
  python make_emblems.py NAME quick      a look without Blender in 10 seconds: $EMBLEMS/NAME_quick.png (EMBLEMS is a scratch folder, /tmp/emblems if unset)
  python make_emblems.py NAME draft      Blender with little detail, 2 to 4 minutes: $EMBLEMS/NAME.png
  python make_emblems.py NAME badge      only NAME.png,  NAME charge: only NAME_charge.png
  python make_emblems.py NAME signs      only NAME_mark.png and NAME_small.png
  python make_emblems.py shield          the empty triangle
  python sheet.py ../../assets/crests OUT.png NAME NAME      a sheet to judge them by

The files: relief.py is the sculptor's kit (read its head first), badge.py has what all badges share (triangle, rim, ornaments, patina), studio.py the light, forge.py
the render, stencil.py the one color signs. Every emblem is one file, NAME.py, with
  draw(r)      the animal, from the back to the front, every shape with its height. The field is at height 0, the rim reaches 44, a face about 190.
  badge(r, d)  the enamel and the rim around it. d is the distance to the edge.   under(r)  the engraving below the enamel.
  mark(r)      the same animal in one color. Shapes of draw may be used again: on a stencil only their outlines count.   small(r)  a bold sign for 16 to 40 pixels.
  STUFFS       material -> (color in linear light, metal 0..1, roughness, clear coat, how much patina it takes).
  glow(r)      if it is there: light of its own (linear, n x n x 3) that is added to the render, for embers and molten metal.

How to make a new one. 1. Copy augustus.py (hair, fur, a face from the front) or raa.py (scales, plates, wings, heads from the side). 2. Set the big masses with blob and
stroke(how="join") inside `with r.layer():`, look, and get the silhouette right. The triangle is wide above and narrow below: inner width 780 at y 150, 400 at y 480, 0 at y 855. Tips may
step over the rim. 3. Lay hair, scales and feathers on top one by one with stroke (a flame() or leaf() as width). Hide the root of a lock by a first height that lies under the skin.
4. Leave 25 to 40 units of enamel between the animal and the rim, it keeps the emblem readable at 28 pixels. 5. Eyes: dark ball, bright iris, an upper lid that cuts the iris.
6. Only then render. Look at 700 pixels and at 28.
"""
import importlib, os, pathlib, subprocess, sys, time
import cv2, numpy as np
HERE = pathlib.Path(__file__).parent; sys.path.insert(0, str(HERE))
from relief import *; from studio import develop, look; from stencil import Stencil; import badge

OUT = HERE.parent.parent / "assets" / "crests"; TMP = pathlib.Path(os.environ.get("EMBLEMS", "/tmp/emblems")); TMP.mkdir(exist_ok=True, parents=True)


def forge(name, H, color, shine, under, pixels, samples, mesh, span=1024):
    """Hands a relief to Blender in its own process, so that the memory is free again afterwards."""
    a, b = TMP / f"{name}.npz", TMP / f"{name}.npy"; np.savez(a, H=np.maximum(H, -12), color=color, look=shine, under=under.astype(F), span=span); subprocess.run([sys.executable, str(HERE / "forge.py"), str(a), str(b), str(pixels), str(samples), str(mesh)], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    light = np.load(b); a.unlink(); return light
def shrink(a, n): return cv2.resize(a.astype(F), (n, n), interpolation=cv2.INTER_AREA if a.shape[0] > n else cv2.INTER_LINEAR)
def save(path, rgb, alpha): cv2.imwrite(str(path), np.dstack([rgb[..., ::-1], (np.clip(alpha, 0, 1) * 255 + .5).astype(np.uint8)])); print("wrote", path, flush=True)

def glow(m, r, light, cut=lambda a: a):
    """Adds what shines by itself. An emblem says it with GLOW: material -> (color in linear light, strength of the halo around it), or with a function glow(r) that returns the light of the whole picture."""
    n = light.shape[0]
    if hasattr(m, "glow"): light = light + shrink(cut(m.glow(r)), n)
    for stuff, (color, halo) in getattr(m, "GLOW", {}).items(): a = shrink(cut(r.where(stuff).astype(F)), n); a = a + halo * sum(cv2.GaussianBlur(a, (0, 0), s * n / 1024) * w for s, w in ((5, .5), (16, .5), (46, .6))); light = light + a[..., None] * np.array(color, F)
    return light

def whole(name, scale=2.0, pixels=1024, samples=40, mesh=1536, quick=False, folder=TMP):
    """The badge."""
    t = time.time(); m = importlib.import_module(name); r = Relief(scale); m.draw(r); charge = r.H > 0; d = getattr(m, "inside", badge.inside)(r); m.badge(r, d); print(name, r.count, "shapes", "%.0f s" % (time.time() - t), flush=True)
    color, shine = badge.paint(r, m.STUFFS, **getattr(m, "AGE", {})); under = m.under(r) * r.where("field")
    if quick: pic = np.clip(glow(m, r, look(r.H + under * .4, r.k, color, .3) / 255.) * 255, 0, 255).astype(np.uint8); pixels = r.n
    else: pic = develop(glow(m, r, forge(name, r.H, color, shine, under, pixels, samples, mesh) * getattr(m, "LIGHT", 1.3)))
    save(folder / f"{name}{'_quick' if quick else ''}.png", pic, np.maximum(np.clip(shrink(d, pixels) * pixels / 1024 + .5, 0, 1), shrink(charge, pixels)))

def alone(name, scale=2.0, pixels=1024, samples=40, mesh=1536, folder=TMP):
    """The animal without its badge, as large as it fits."""
    m = importlib.import_module(name); r = Relief(scale); m.draw(r); on = r.H > 0; r.ground(0, stuff="void"); color, shine = badge.paint(r, {**m.STUFFS, "void": ((.004, .004, .005), 0, .9, 0, 0)}, **getattr(m, "AGE", {}))
    y, x = np.nonzero(on); n = int(max(np.ptp(x), np.ptp(y)) * 1.03) + 2; x0, y0 = (x.min() + x.max() - n) // 2, (y.min() + y.max() - n) // 2; p = max(0, -x0, -y0, x0 + n - r.n, y0 + n - r.n)
    cut = lambda a: np.pad(a, ((p, p), (p, p)) + ((0, 0),) * (a.ndim - 2), mode="edge")[y0 + p:y0 + p + n, x0 + p:x0 + p + n]
    save(folder / f"{name}_charge.png", develop(glow(m, r, forge(name + "_charge", cut(r.H), cut(color), cut(shine), np.zeros((64, 64), F), pixels, samples, mesh, n / scale) * getattr(m, "LIGHT", 1.3), cut)), shrink(cut(on), pixels))

def signs(name, folder=TMP):
    """The mark and the small sign."""
    m = importlib.import_module(name); a = Stencil(2.0, 5); m.mark(a); b = Stencil(1.4)
    with b.at(512, 512, .86, pivot=(512, 512)): m.small(b)
    cv2.imwrite(str(folder / f"{name}_mark.png"), a.fitted(512)); cv2.imwrite(str(folder / f"{name}_small.png"), b.fitted(256, .01))

def shield(folder=TMP):
    a = np.clip(badge.inside(Relief(2.0)) * 2 + .5, 0, 1); save(folder / "shield.png", np.full((512, 512, 3), 255, np.uint8), shrink(a, 512))

if __name__ == "__main__":
    name, how = sys.argv[1], (sys.argv[2:] or ["all"])[0]
    if name == "shield": shield(OUT)
    elif how == "quick": whole(name, 1.0, quick=True)
    elif how == "draft": whole(name, 1.5, samples=32, mesh=1152)
    elif how == "signs": signs(name)
    elif how == "badge": whole(name, folder=OUT)
    elif how == "charge": alone(name, folder=OUT)
    else: whole(name, folder=OUT); alone(name, folder=OUT); signs(name, OUT)
