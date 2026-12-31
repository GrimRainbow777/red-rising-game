"""What a player really hears: measures a film of the game that was recorded with its sound, second by second, and draws it with the name of every sound where it begins.

    godot --path . --resolution 480x270 --write-movie FOLDER/f.png --fixed-fps 20 -- SCRIPT > LOG      (SCRIPT for src/Dev.cs, with "sounds on" as its first line)
    python heard.py FOLDER/f.wav LOG PICTURE.png [pictures a second=20]

Each line: the second, the loudness (LUFS), the peak (dB) and what began. Quiet scenes lie about -30, films about -20, and a peak near -1 means that the limiter works.
"""
import re, struct, sys, pathlib
import cv2, numpy as np
from scipy import signal
import dsp

def main(wav, log, picture, fps=20):
    b = pathlib.Path(wav).read_bytes(); i = b.find(b"fmt "); ch, rate, _, _, bits = struct.unpack("<HIIHH", b[i + 10:i + 24]); j = b.find(b"data") + 8; one = ch * bits // 8
    x = np.frombuffer(b[j:j + (len(b) - j) // one * one], {16: "<i2", 32: "<i4"}[bits]).reshape(-1, ch)[:, :2] / 2.0 ** (bits - 1); long = len(x) / rate; peak = lambda q: 20 * np.log10(np.abs(q).max() + 1e-9)
    marks = [(int(f) / float(fps), n) for n, f in re.findall(r"sound [\d.]+ (\S+) \(frame (\d+)\)", pathlib.Path(log).read_text("utf8", "replace"))]; y = signal.resample_poly(x, dsp.SR, rate, axis=0) if rate != dsp.SR else x
    print(f"{long:.1f} s, {dsp.lufs(y):.1f} LUFS in all, peak {peak(x):.1f} dB")
    for s in range(int(long)): q = dsp.lufs(y[s * dsp.SR:(s + 1) * dsp.SR]); print(f"{s:4d} {q:6.1f} {peak(x[s * rate:(s + 1) * rate]):6.1f}  {'#' * max(0, int(q + 60)):45s} " + " ".join(n for t, n in marks if s <= t < s + 1))
    f, _, S = signal.spectrogram(x.mean(1), rate, nperseg=4096, noverlap=2048); rows = np.searchsorted(f, np.geomspace(30, 16000, 500)).clip(0, len(f) - 1); im = np.clip((10 * np.log10(S[rows][::-1] + 1e-14) + 120) / 90, 0, 1)
    im = cv2.applyColorMap((cv2.resize(im, (1700, 700)) * 255).astype(np.uint8), cv2.COLORMAP_INFERNO)
    for n, (at, name) in enumerate(marks): c = int(at / long * 1700); cv2.line(im, (c, 0), (c, 700), (90, 90, 90), 1); cv2.putText(im, name, (c + 2, 14 + 13 * (n % 14)), 0, .38, (255, 255, 255), 1)
    cv2.imwrite(picture, im)

if __name__ == "__main__": main(*sys.argv[1:]) if len(sys.argv) > 3 else print(__doc__)
