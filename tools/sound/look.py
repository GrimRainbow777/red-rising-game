"""Shows sounds to somebody who cannot hear them: what they measure, and a picture of each.

usage: python look.py FILE.ogg .. [out=FOLDER]      one picture for each file: above the wave (left and right), below all tones over time, from 25 Hz to 20000, one line for each octave of A (55, 110, 220 ..).
       python look.py table [FOLDER]                 a line of numbers for every file, and what is suspicious about it
"""
import pathlib, sys
import cv2, numpy as np
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent)); from dsp import *

W, TOP, LOW = 1200, 150, 420
def tones(x, wide=W, rows=LOW, frame=4096):
    """Levels in dB: rows from 20000 Hz (top) down to 25 Hz, columns over time."""
    y = x.mean(1); hop = max(1, len(y) / wide); win = np.hanning(frame); y = np.pad(y, (frame // 2, frame)); at = (np.arange(wide) * hop).astype(int); s = np.abs(np.fft.rfft(y[at[:, None] + np.arange(frame)[None]] * win, axis=1)).T / (win.sum() / 2)
    f = np.fft.rfftfreq(frame, 1 / SR); want = 20000 * (25 / 20000) ** (np.arange(rows) / (rows - 1)); i = np.clip(want / (SR / frame), 1, len(f) - 2); a = i.astype(int); u = (i - a)[:, None]; return todb(s[a] * (1 - u) + s[a + 1] * u)
def picture(x, title=""):
    img = np.zeros((TOP + LOW + 26, W, 3), np.uint8); m = max(1, len(x) // W)
    for c in (0, 1):
        y = np.pad(x[:, c], (0, max(0, m * W - len(x))))[:m * W].reshape(W, m); mid = TOP * (1 + 2 * c) // 4; hi, lo = y.max(1), y.min(1)
        for i in range(W): cv2.line(img, (i, int(mid - hi[i] * TOP / 4)), (i, int(mid - lo[i] * TOP / 4)), (200, 200, 90) if c else (90, 200, 200), 1)
    z = np.clip((tones(x) + 100) / 90, 0, 1); img[TOP:TOP + LOW] = cv2.applyColorMap((z * 255).astype(np.uint8), cv2.COLORMAP_INFERNO)
    for k in range(9):
        f = 55 * 2 ** k; yy = TOP + int(np.log(20000 / f) / np.log(20000 / 25) * LOW); cv2.line(img, (0, yy), (W, yy), (90, 90, 90), 1); cv2.putText(img, str(f), (2, yy - 2), 0, .35, (220, 220, 220), 1)
    long = len(x) / SR; step = next(s for s in (.05, .1, .25, .5, 1, 2, 5, 10, 20, 30) if long / s <= 16)
    for k in range(int(long / step) + 1): xx = int(k * step / long * W); cv2.line(img, (xx, TOP + LOW), (xx, TOP + LOW + 5), (255, 255, 255), 1); cv2.putText(img, f"{k * step:g}", (xx + 2, TOP + LOW + 18), 0, .38, (230, 230, 230), 1)
    cv2.putText(img, title, (8, 14), 0, .45, (255, 255, 255), 1); return img
def measure(x):
    f = np.abs(np.fft.rfft(x.mean(1))) ** 2; h = np.fft.rfftfreq(len(x), 1 / SR); all = f[1:].sum() + 1e-20; part = lambda a, b: 100 * f[(h >= a) & (h < b)].sum() / all; l, r = x[:, 0], x[:, 1]; same = float(np.sum(l * r) / np.sqrt(np.sum(l * l) * np.sum(r * r) + 1e-20))
    return dict(seconds=len(x) / SR, lufs=lufs(x), loudest=loudest(x), peak=truepeak(x), sub=part(0, 60), bass=part(60, 250), mid=part(250, 2000), high=part(2000, 6000), air=part(6000, 24000), same=same)
def seam(x):
    """How much a loop jumps where its end meets its beginning, compared with its ordinary steps. Above 4 it clicks."""
    d = np.abs(np.diff(x, axis=0)).max(1); return float(np.abs(x[0] - x[-1]).max() / (np.sqrt(np.mean(np.concatenate([d[:2000], d[-2000:]]) ** 2)) * 1.0 + 1e-6))
def line(path, x, loop):
    m = measure(x); bad = []
    if loop and seam(x) > 5: bad.append(f"THE LOOP CLICKS ({seam(x):.1f})")
    if not loop and np.abs(x[:4]).max() > .05: bad.append("STARTS WITH A CLICK")
    if not loop and np.abs(x[-24:]).max() > .02: bad.append("IS CUT OFF")
    if m["same"] < -.15: bad.append("FADES IN MONO")
    if m["peak"] > -.5: bad.append("TOO HIGH A PEAK")
    if m["sub"] > 75: bad.append("ONLY SUB BASS, SMALL SPEAKERS PLAY NOTHING")
    if abs(float(x.mean())) > .004: bad.append("LIES OFF ZERO")
    return f"{path.stem:28s} {m['seconds']:7.2f}s  all {m['lufs']:6.1f}  loudest {m['loudest']:6.1f} LUFS  peak {m['peak']:5.1f}  sub {m['sub']:3.0f}% bass {m['bass']:3.0f}% mid {m['mid']:3.0f}% high {m['high']:3.0f}% air {m['air']:3.0f}%  mono {m['same']:5.2f}  {' '.join(bad)}"
def sheet(path, to, loop=False):
    x = read(path); to = pathlib.Path(to); to.parent.mkdir(parents=True, exist_ok=True); text = line(pathlib.Path(path), x, loop); cv2.imencode(".png", picture(x, text))[1].tofile(str(to)); return text

if __name__ == "__main__":
    import book
    loops = {pathlib.Path(f).stem for s in book.load().values() if s.loop for f in s.files()}; opts = dict(a.split("=", 1) for a in sys.argv[1:] if "=" in a); words = [a for a in sys.argv[1:] if "=" not in a]
    if words and words[0] == "table":
        bad = 0
        for p in sorted(pathlib.Path(words[1] if len(words) > 1 else GAME / "assets/sound").rglob("*.ogg")): t = line(p, read(p), p.stem in loops); print(t); bad += t[-1].isupper() or t.endswith(")")
        print(f"{bad} suspicious"); sys.exit(0)
    for w in words: p = pathlib.Path(w); to = pathlib.Path(opts.get("out", p.parent / "look")) / (p.stem + ".png"); print(sheet(p, to, p.stem in loops)); print("  ", to)
