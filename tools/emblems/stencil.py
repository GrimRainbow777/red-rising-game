"""One color signs: the same drawing without heights. White shapes, each cut free from what lies below it by a gap, and lines that are cut out."""
from relief import *

class Stencil(Relief):
    """Takes the drawing of a relief. gap: width of the cut around a shape. Shapes without ink do not show."""
    def __init__(self, scale=1.0, gap=None, **k): super().__init__(scale, **k); self.gap = gap; self.H = np.zeros((1, 1), F); self.S = np.zeros((1, 1), np.uint8)
    @contextlib.contextmanager
    def layer(self, **k): yield self
    def _put(self, w, z, how, k, groove, reach, solid, ink, ease=1):
        self.count += 1
        if ink is not None: self._ink(w, solid, self.gap if self.gap is not None else ink)
    def carve(self, line, wide, deep=0, ink=None, **k): pass
    def press(self, outline, deep=0, ink=False, **k): return self.hole(outline) if ink else None
    def tint(self, *a): pass
    def shape(self, outline, gap=6):
        """A white area."""
        self.plate(outline, 1, ink=gap)
    def hole(self, outline):
        """An area that is cut out."""
        p = curve(outline, True) if isinstance(outline, str) else np.asarray(outline, float)
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, 3)
            if got: w, X, Y = got; self.mark[w] *= np.clip(.5 - self._inside(X, Y, q) * self.k, 0, 1)
    def cut(self, line, wide):
        """A line that is cut out. wide: half its width along it, as for a stroke."""
        p = line if isinstance(line, np.ndarray) else curve(line)
        for m, z in self.frames:
            q = self._map(m, p); got = self._window(q, 40 * z)
            if got: w, X, Y = got; d, _, t, _ = self._near(X, Y, q); self.mark[w] *= np.clip((d - key(wide, t) * z) * self.k + .5, 0, 1)
    def line(self, line, wide, gap=5): self.stroke(line, wide, ink=gap)
    def fitted(self, size, margin=.02):
        """The sign, moved to the middle and as large as it fits, as white with alpha."""
        a = self.mark; y, x = np.nonzero(a > .02); x0, x1, y0, y1 = x.min(), x.max() + 1, y.min(), y.max() + 1; n = max(x1 - x0, y1 - y0) / (1 - 2 * margin); s = size / n
        M = np.array([[s, 0, size / 2 - s * (x0 + x1) / 2], [0, s, size / 2 - s * (y0 + y1) / 2]], F); a = cv2.GaussianBlur(a, (0, 0), max(.01, .42 / s)) if s < 1 else a
        out = np.clip(cv2.warpAffine(a, M, (size, size), flags=cv2.INTER_CUBIC), 0, 1); return np.dstack([np.full((size, size, 3), 255, np.uint8), (out * 255 + .5).astype(np.uint8)])
