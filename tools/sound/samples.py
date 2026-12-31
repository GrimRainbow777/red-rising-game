"""Prepares the recordings that fetch.py has brought: each one is cut, measured and tuned once, and kept in FOLDER/ready, from where sampler.py plays it.

    python -I samples.py FOLDER         takes about a minute. It ends with a table: one line for each instrument, its lowest and highest tone, and how far the recordings were out of tune
"""
import sys, pathlib; sys.path.insert(0, str(pathlib.Path(__file__).parent))
import concurrent.futures as cf, collections, json, math, os, re, warnings
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 48000; STEPS = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
# short name: the folder, and what its files are: held (a tone that goes on), struck (a tone that rings), hit (no tone)
GROUPS = dict(
    violins=("VSCO-2-CE/Strings/Violin Section/susVib", "held"), violins_trem=("VSCO-2-CE/Strings/Violin Section/Trem", "held"), violins_short=("VSCO-2-CE/Strings/Violin Section/Spic", "struck"), violins_pizz=("VSCO-2-CE/Strings/Violin Section/Pizz", "struck"),
    violas=("VSCO-2-CE/Strings/Viola Section/susvib", "held"), violas_trem=("VSCO-2-CE/Strings/Viola Section/trem", "held"), violas_short=("VSCO-2-CE/Strings/Viola Section/spic", "struck"),
    cellos=("VSCO-2-CE/Strings/Cello Section/susvib", "held"), cellos_trem=("VSCO-2-CE/Strings/Cello Section/trem", "held"), cellos_short=("VSCO-2-CE/Strings/Cello Section/spic", "struck"), cellos_pizz=("VSCO-2-CE/Strings/Cello Section/pizzT", "struck"),
    bass=("VSCO-2-CE/Strings/Solo Contrabass/SusVib", "held"), bass_still=("VSCO-2-CE/Strings/Solo Contrabass/SusNV", "held"), bass_short=("VSCO-2-CE/Strings/Solo Contrabass/Spic", "struck"), bass_pizz=("VSCO-2-CE/Strings/Solo Contrabass/Pizz", "struck"),
    violin=("VSCO-2-CE/Strings/Solo Violin/Arco Vib", "held"), harp=("VSCO-2-CE/Strings/Harp", "struck"),
    horn=("VSCO-2-CE/Brass/F Horn/sus", "held"), horn_short=("VSCO-2-CE/Brass/F Horn/stac", "struck"), trombone=("VSCO-2-CE/Brass/Tenor Trombone/sus", "held"), trombone_short=("VSCO-2-CE/Brass/Tenor Trombone/stac", "struck"),
    trumpet=("VSCO-2-CE/Brass/Trumpet/sus", "held"), trumpet_short=("VSCO-2-CE/Brass/Trumpet/stac", "struck"), tuba=("VSCO-2-CE/Brass/Tuba/sus", "held"), tuba_short=("VSCO-2-CE/Brass/Tuba/stac", "struck"),
    flute=("VSCO-2-CE/Woodwinds/Flute/susvib", "held"), oboe=("VSCO-2-CE/Woodwinds/Oboe/Vib", "held"), clarinet=("VSCO-2-CE/Woodwinds/Clarinet/susLong", "held"), bassoon=("VSCO-2-CE/Woodwinds/Bassoon/sus", "held"),
    organ=("VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Loud", "held"), organ_pedal=("VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Loud Pedal", "held"), organ_soft=("VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet", "held"), organ_soft_pedal=("VCSL/Aerophones/Edge-blown Aerophones/Pipe Organ/Quiet Pedal", "held"),
    piano=("VCSL/Chordophones/Zithers/Upright Piano, Yamaha/Sustains", "struck"), glockenspiel=("VCSL/Idiophones/Struck Idiophones/Glockenspiel", "struck"), bells=("VCSL/Idiophones/Struck Idiophones/Tubular Bells 1", "struck"), vibes=("VCSL/Idiophones/Struck Idiophones/Vibraphone/Bowed", "struck"),
    wineglass=("VCSL/Idiophones/Friction Idiophones/Wine Glasses/Sustains/Slow", "held"), timpani=("VCSL/Membranophones/Struck Membranophones/Timpani 1/Hit", "struck"), timpani_roll=("VCSL/Membranophones/Struck Membranophones/Timpani 1/Roll", "held"),
    giant_hand=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/giant/hand", "hit"), giant_mallet=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/giant/mallet", "hit"), giant_sticks=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/giant/sticks", "hit"), giant_rim=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/giant", "hit"),
    conga=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/congo/open", "hit"), conga_muted=("VSCO-2-CE/VSCO 1 Percussion/drums/other/ethnic/congo/muted", "hit"),
    anvil=("VCSL/Idiophones/Struck Idiophones/Anvil", "hit"), brake=("VCSL/Idiophones/Struck Idiophones/Brake Drum", "hit"), clash=("VCSL/Idiophones/Struck Idiophones/Clash Cymbals 1", "hit"), cymbal=("VCSL/Idiophones/Struck Idiophones/Suspended Cymbal 1", "hit"), gong=("VCSL/Idiophones/Struck Idiophones/Gong 1", "hit"),
    bassdrum=("VCSL/Membranophones/Struck Membranophones/Bass Drum 2", "hit"), frame=("VCSL/Membranophones/Struck Membranophones/Frame Drum", "hit"), snare=("VCSL/Membranophones/Struck Membranophones/Snare Drum, Rope Tension/Low", "hit"), tom_high=("VCSL/Membranophones/Struck Membranophones/Tom 1/Mallet", "hit"), tom_low=("VCSL/Membranophones/Struck Membranophones/Tom 2/Mallet", "hit"))

def said(name):
    """The tone in the name of a file, as if C3 was the middle C. Which octave it really is gets measured."""
    m = re.findall(r"(?:^|_)([A-G])(#?)(\d)(?=_|$)", name); return STEPS[m[0][0]] + len(m[0][1]) + 12 * (int(m[0][2]) + 2) if m else None

def tone(x, near):
    """The pitch that is really there, as a number of half tones with cents behind the point: of all octaves the one whose overtones fit best, then tuned by its strongest overtones."""
    m = min(len(x), 2 * SR); q = x[:m] - x[:m].mean(); size = 1 << 18; f = np.abs(np.fft.rfft(q * np.hanning(m), size)); step = SR / size; best = None
    def at(h, wide): a, b = int(h * 2 ** (-wide / 12) / step), int(h * 2 ** (wide / 12) / step) + 2; return (0, h) if b >= len(f) else ((v := f[a:b]).max(), (a + v.argmax()) * step)
    for octave in (-24, -12, 0, 12, 24):
        h = 440 * 2 ** ((near + octave - 69) / 12)
        if not 24 < h < 6000: continue
        tops = [at(h * k, .7)[0] for k in range(1, 13)]; between = [at(h * (k + .5), .7)[0] for k in range(0, 12)]; odd = sum(tops[0::2]); fit = (sum(tops) - 1.0 * sum(between)) * (odd / (sum(tops) + 1e-9)) ** .6
        if best is None or fit > best[0]: best = (fit, near + octave)
    h = 440 * 2 ** ((best[1] - 69) / 12); c, w = [], []
    for k in range(1, 9):
        a, g = at(h * k, .9); c.append(12 * math.log2(g / (h * k))); w.append(a)
    c, w = np.array(c), np.array(w); keep = w > .1 * w.max(); order = np.argsort(c[keep]); cum = np.cumsum(w[keep][order]); return best[1] + float(c[keep][order][np.searchsorted(cum, cum[-1] / 2)])

def one(job):
    warnings.simplefilter("ignore", wavfile.WavFileWarning)   # some hold notes of whoever cut them, which nobody needs here
    group, kind, path, to = job; name = pathlib.Path(path).stem; rate, x = wavfile.read(path); x = x.astype(np.float32) / (2.0 ** 31 if x.dtype == np.int32 else 2.0 ** 15 if x.dtype == np.int16 else 1); x = x[:, None] if x.ndim == 1 else x; x = np.repeat(x, 2, 1) if x.shape[1] == 1 else x[:, :2]
    if rate != SR: g = math.gcd(rate, SR); x = signal.resample_poly(x, SR // g, rate // g, axis=0).astype(np.float32)
    x = signal.sosfiltfilt(signal.butter(2, 22, "high", fs=SR, output="sos"), x, axis=0).astype(np.float32); k = 240; e = np.sqrt((x[:len(x) // k * k].reshape(-1, k, 2) ** 2).mean((1, 2)) + 1e-14); top = e.max(); loud = np.nonzero(e > top * .02)[0]
    a = max(0, loud[0] * k - 480); quiet = np.nonzero(e > top * (.004 if kind != "held" else .03))[0]; b = min(len(x), quiet[-1] * k + 960); x = x[a:b]; x = x[:int((14 if kind == "held" else 12) * SR)]; e = np.sqrt((x[:len(x) // k * k].reshape(-1, k, 2) ** 2).mean((1, 2)) + 1e-14)
    body = np.median(e[len(e) // 4:max(len(e) // 4 + 1, len(e) * 3 // 4)]) if kind == "held" else e.max(); rise = int(np.nonzero(e > body * .7)[0][0]) * k; peak = float(np.abs(x).max()); f = pathlib.Path(to) / group / (name + ".npy"); f.parent.mkdir(parents=True, exist_ok=True); near = said(name)
    np.save(f, np.round(x / peak * 32767).astype(np.int16)); row = dict(group=group, name=name, file=f"{group}/{name}.npy", long=len(x), rise=rise, peak=peak, rms=float(body), end=int(np.nonzero(e > body * .5)[0][-1]) * k)
    if group.startswith("timpani"): s = np.abs(np.fft.rfft(x[rise:rise + SR].mean(1) * np.hanning(len(x[rise:rise + SR])), 1 << 18)); h = np.arange(len(s)) * SR / (1 << 18); s[(h < 62) | (h > 235)] = 0; row["pitch"] = 69 + 12 * math.log2(h[s.argmax()] / 440)   # the drums are tuned, but their files do not say how
    if near is not None and kind != "hit": s = x.mean(1); i = min(rise + int((.25 if kind == "held" else .06) * SR), len(s) // 3); row |= dict(said=near, pitch=tone(s[i:], near))
    return row

def main(folder):
    root = pathlib.Path(folder); to = root / "ready"; jobs = [(g, kind, str(p), str(to)) for g, (d, kind) in GROUPS.items() for p in sorted((root / d).glob("*.wav"))]
    with cf.ProcessPoolExecutor(min(14, os.cpu_count() or 4)) as pool: rows = list(pool.map(one, jobs, chunksize=6))
    by = collections.defaultdict(list)
    for r in rows: by[r["group"]].append(r)
    for g, v in by.items():
        t = [r for r in v if "said" in r]
        if t:
            up = collections.Counter(round((r["pitch"] - r["said"]) / 12) for r in t).most_common(1)[0][0]; odd = []   # a whole instrument is named by one rule, so the odd one out was heard wrongly
            for r in t:
                off = r["pitch"] - r["said"] - 12 * up
                if abs(off) > .8: odd.append(f"{r['name']} {off:+.1f}"); off = (off + 6) % 12 - 6; off = off if abs(off) < .8 else 0
                r["pitch"] = r["said"] + 12 * up + off
            c = [100 * (r["pitch"] - round(r["pitch"])) for r in t]; print(f"{g:17s}{len(v):4d}  octave {up:+d}  {min(r['pitch'] for r in t):5.1f} to {max(r['pitch'] for r in t):5.1f}  {len({round(r['pitch']) for r in t}):3d} tones  out of tune {min(c):+4.0f} to {max(c):+4.0f} cents  {np.median([r['long'] for r in v]) / SR:5.1f} s long, rises in {1000 * np.median([r['rise'] for r in v]) / SR:4.0f} ms  " + (f"heard wrongly: {', '.join(odd[:4])}" if odd else ""))
        else: print(f"{g:17s}{len(v):4d}  {np.median([r['long'] for r in v]) / SR:5.1f} s long  " + " ".join(r["name"] for r in v)[:150])
    (to / "list.json").write_text(json.dumps(rows), "utf8"); print(f"{len(rows)} recordings ready, {sum(r['long'] for r in rows) * 4 / 1e6:.0f} MB")

if __name__ == "__main__": main(sys.argv[1])
