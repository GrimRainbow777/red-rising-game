"""The workshop for every sound of the game: noise, filters, rooms, tape, loudness and files. Only numpy and scipy, and Blender's own audio library to write the files.

A sound is a float32 array of shape (n, 2), left and right, at 48000 samples a second. One voice alone may be (n,). Times are in seconds, levels in dB, pitches in Hz.
Everything that is random takes a generator from rng("name"), so that the same program always makes the same file.
"""
import functools, pathlib, zlib
import numpy as np
from scipy import ndimage, signal

SR = 48000
HERE = pathlib.Path(__file__).resolve().parent; GAME = HERE.parent.parent

def rng(*key): return np.random.default_rng(zlib.crc32("/".join(map(str, key)).encode()))
def n(seconds): return int(round(seconds * SR))
def time(seconds): return np.arange(n(seconds)) / SR
def db(x): return 10 ** (np.asarray(x, float) / 20)
def todb(x): return 20 * np.log10(np.maximum(np.abs(x), 1e-9))
def hz(midi): return 440 * 2 ** ((np.asarray(midi, float) - 69) / 12)

# ---------------------------------------------------------------- shapes over time

def curve(points, seconds, bend="line"):
    """A line through (time, value) points. bend: line, smooth (no corners) or exp (values above 0, for pitch and for level)."""
    t = time(seconds) if np.isscalar(seconds) else seconds; x, y = np.array(points, float).T
    if bend == "exp": return np.exp(np.interp(t, x, np.log(np.maximum(y, 1e-6))))
    if bend == "smooth":
        i = np.clip(np.searchsorted(x, t, "right") - 1, 0, len(x) - 2); u = np.clip((t - x[i]) / np.maximum(x[i + 1] - x[i], 1e-9), 0, 1); u = u * u * (3 - 2 * u); return y[i] + (y[i + 1] - y[i]) * u
    return np.interp(t, x, y)
def decay(seconds, t60, attack=.001):
    """Falls by 60 dB in t60 seconds, after a short rise without a corner."""
    t = time(seconds); return np.where(t < attack, .5 - .5 * np.cos(np.pi * t / max(attack, 1e-6)), 1) * 10 ** (-3 * np.maximum(t - attack, 0) / t60)
def drift(seconds, rate, r, low=-1, high=1):
    """A slow random line between low and high that changes about rate times a second. For everything that must not sound like a machine."""
    m = max(4, int(seconds * rate) + 4); knots = r.uniform(low, high, m); x = np.linspace(0, m - 4, n(seconds)) + 1; i = x.astype(int); u = x - i; a, b, c, d = knots[i - 1], knots[i], knots[i + 1], knots[np.minimum(i + 2, m - 1)]
    return np.clip(b + .5 * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))), min(low, high), max(low, high))

# ---------------------------------------------------------------- sources

def noise(seconds, r, tilt=0, stereo=True):
    """Noise that falls by tilt dB per octave: 0 white, -3 pink, -6 brown."""
    m = n(seconds) if not isinstance(seconds, int) else seconds; m = max(m, 2); size = signal.next_fast_len(m, real=True) if hasattr(signal, "next_fast_len") else m; ch = 2 if stereo else 1
    f = np.fft.rfftfreq(size, 1 / SR); shape = np.maximum(f, 15) ** (tilt / 6.0206); shape[0] = 0; shape /= np.sqrt(np.mean(shape ** 2)); x = np.fft.irfft(np.fft.rfft(r.standard_normal((size, ch)), axis=0) * shape[:, None], size, axis=0)[:m]
    return (x if stereo else x[:, 0]).astype(np.float32) * .25
def phase(freq, start=0): return 2 * np.pi * (np.cumsum(np.asarray(freq, float)) / SR + start)
def sine(freq, seconds=None, start=0): return np.sin(phase(freq if seconds is None else np.full(n(seconds), float(freq)), start)).astype(np.float32)
@functools.lru_cache(1)
def _saws():
    """One turn of a saw with 1, 1.26, 1.59 .. times as many overtones, so that no tone ever goes past what 48000 samples can hold."""
    counts = sorted({int(round(1.26 ** k)) for k in range(0, 33)}); x = np.arange(4097) / 4096; out = np.zeros((len(counts), 4097))
    for i, c in enumerate(counts): s = np.zeros(2049, complex); k = np.arange(1, min(c, 2000) + 1); s[k] = 1j / k; out[i, :4096] = np.fft.irfft(s, 4096) * 4096 / np.pi
    out[:, 4096] = out[:, 0]; return np.array(counts), out.astype(np.float32)
def saw(freq, start=0):
    """A saw without false tones. freq is an array, one value for each sample."""
    f = np.asarray(freq, float); counts, tables = _saws(); p = ((np.cumsum(f) / SR + start) % 1) * 4096; i = p.astype(int) % 4096; u = (p - p.astype(int)).astype(np.float32); row = np.clip(np.searchsorted(counts, 21000 / np.maximum(f, 1), "right") - 1, 0, len(counts) - 1); return tables[row, i] * (1 - u) + tables[row, i + 1] * u
def pulse(freq, width=.5, start=0): return (saw(freq, start) - saw(freq, (start + width) % 1)) * .5
def partials(freq, amps, seconds, r=None, wander=0.0):
    """A sum of overtones. amps is a list of levels, or a list of (ratio, level)."""
    f = np.full(n(seconds), float(freq)) if np.isscalar(freq) else np.asarray(freq, float); out = np.zeros(len(f)); p = np.cumsum(f) / SR
    for k, a in enumerate(amps):
        ratio, level = a if isinstance(a, tuple) else (k + 1, a);
        if level == 0: continue
        safe = np.clip((SR * .46 - f * ratio) / (SR * .06), 0, 1); w = 1 if r is None or wander == 0 else 1 + wander * drift(len(f) / SR, 3, r)[:len(f)]
        out += level * safe * w * np.sin(2 * np.pi * (p * ratio + (r.random() if r is not None else 0)))
    return out.astype(np.float32)
def struck(modes, seconds, r=None, hit=.0006, spread=0.0):
    """A thing that has been struck: modes are (pitch, seconds until it is silent, level). Every mode is a tone that dies away by itself, which is what metal, glass, wood and skin do. spread puts the modes left and right."""
    t = time(seconds); out = np.zeros((len(t), 2)); rise = 1 - np.exp(-t / max(hit, 1e-5))
    for f, t60, a in modes:
        if f > SR * .45 or a == 0: continue
        m = min(len(t), n(t60 * 1.35)); start = r.random() if r is not None else 0; side = r.uniform(-spread, spread) if r is not None else 0; x = a * np.sin(2 * np.pi * (f * t[:m] + start)) * 10 ** (-3 * t[:m] / t60) * rise[:m]
        out[:m, 0] += x * np.sqrt((1 - side) / 2) * 1.414; out[:m, 1] += x * np.sqrt((1 + side) / 2) * 1.414
    return out.astype(np.float32)

# ---------------------------------------------------------------- filters

def _along(x, sos, both=False): return (signal.sosfiltfilt(sos, x, axis=0) if both else signal.sosfilt(sos, x, axis=0)).astype(np.float32)
def low(x, f, order=2, both=False): return _along(x, signal.butter(order, min(f, SR * .49), "low", fs=SR, output="sos"), both)
def high(x, f, order=2, both=False): return _along(x, signal.butter(order, f, "high", fs=SR, output="sos"), both)
def band(x, a, b, order=2): return _along(x, signal.butter(order, [a, min(b, SR * .49)], "band", fs=SR, output="sos"))
def _biquad(b, a): return np.array([[b[0] / a[0], b[1] / a[0], b[2] / a[0], 1, a[1] / a[0], a[2] / a[0]]])
def bell(x, f, gain, q=1.0):
    """Lifts or lowers the tones around f."""
    a, w = 10 ** (gain / 40), 2 * np.pi * f / SR; al, c = np.sin(w) / (2 * q), np.cos(w); return _along(x, _biquad((1 + al * a, -2 * c, 1 - al * a), (1 + al / a, -2 * c, 1 - al / a)))
def shelf(x, f, gain, top=True):
    a, w = 10 ** (gain / 40), 2 * np.pi * f / SR; c, s = np.cos(w), np.sin(w); al = s / 2 * np.sqrt(2); q = 2 * np.sqrt(a) * al; k = 1 if top else -1
    b = (a * ((a + 1) + k * (a - 1) * c + q), -2 * k * a * ((a - 1) + k * (a + 1) * c), a * ((a + 1) + k * (a - 1) * c - q)); d = ((a + 1) - k * (a - 1) * c + q, 2 * k * ((a - 1) - k * (a + 1) * c), (a + 1) - k * (a - 1) * c - q); return _along(x, _biquad(b, d))
def shape(x, gain, frame=2048):
    """A filter that moves: gain(f, t) returns levels for the frequencies f (as a column) and the times t (as a row). Use it for whooshes, wind, voices and everything that opens and closes."""
    x = np.asarray(x, np.float32); one = x.ndim == 1; y = x[:, None] if one else x; hop = frame // 4; w = np.hanning(frame + 1)[:-1]; pad = np.pad(y, ((frame, frame), (0, 0))); count = 1 + (len(pad) - frame) // hop; f = np.fft.rfftfreq(frame, 1 / SR)[:, None]; t = ((np.arange(count) * hop - frame / 2) / SR)[None]
    g = np.broadcast_to(gain(f, np.clip(t, 0, len(x) / SR)), (len(f), count)); out = np.zeros_like(pad)
    for c in range(y.shape[1]):
        idx = np.arange(frame)[:, None] + hop * np.arange(count)[None]; s = np.fft.irfft(np.fft.rfft(pad[idx, c] * w[:, None], axis=0) * g, frame, axis=0) * w[:, None] / 1.5
        np.add.at(out[:, c], idx, s) if count < 8 else _overlap(out[:, c], s, hop)
    out = out[frame:frame + len(x)]; return (out[:, 0] if one else out).astype(np.float32)
def _overlap(out, s, hop):
    k = s.shape[0] // hop
    for i in range(k):
        part = s[:, i::k]; m = part.shape[1]; start = i * hop; flat = part.T.reshape(-1); end = min(len(out), start + len(flat)); out[start:end] += flat[:end - start]
def peak(f, center, width):
    """How much of f lies near center, on the scale of the ear. width is in octaves. For use in shape()."""
    return np.exp(-.5 * (np.log2(np.maximum(f, 20) / np.maximum(center, 20)) / width) ** 2)

# ---------------------------------------------------------------- level and tone

def drive(x, amount=1.0, even=0.0):
    """Tape and tubes: rounds off the peaks and adds overtones. amount 1 is gentle, 6 is a broken speaker."""
    y = signal.resample_poly(np.asarray(x, np.float32) * amount, 2, 1, axis=0); y = np.tanh(y + even) - np.tanh(even); return (signal.resample_poly(y, 1, 2, axis=0)[:len(x)] / np.tanh(max(amount, 1e-3)) * min(1, amount)).astype(np.float32)
def norm(x, level=-1.0): return (x * (db(level) / max(1e-9, float(np.max(np.abs(x)))))).astype(np.float32)
def squeeze(x, over=-20.0, ratio=3.0, attack=.008, release=.12, lift=0.0):
    """A compressor: what is louder than over (dB) grows only a ratio-th as fast."""
    e = np.abs(x).max(1) if x.ndim == 2 else np.abs(x); e = np.sqrt(np.maximum(ndimage.uniform_filter1d(e ** 2, n(attack)), 1e-12)); g = np.minimum(0, (over - todb(e)) * (1 - 1 / ratio)); g = -ndimage.maximum_filter1d(-g, n(attack)); a = np.exp(-1 / (release * SR)); g = signal.lfilter([1 - a], [1, -a], g, zi=[a * g[0]])[0]
    k = db(g + lift); return (x * (k[:, None] if x.ndim == 2 else k)).astype(np.float32)
def limit(x, ceiling=-1.0, look=.004, release=.08):
    """No peak above ceiling, without clipping. It looks ahead, so nothing cracks."""
    c = db(ceiling); over = signal.resample_poly(x, 4, 1, axis=0) if len(x) < SR * 400 else x; e = np.abs(over).max(1) if x.ndim == 2 else np.abs(over); e = e[:len(e) // 4 * 4].reshape(-1, 4).max(1) if len(x) < SR * 400 else e; e = np.pad(e, (0, max(0, len(x) - len(e))))[:len(x)]
    g = np.minimum(1, c / np.maximum(e, 1e-9)); m = n(look); g = ndimage.minimum_filter1d(g, 2 * m + 1); a = np.exp(-1 / (release * SR)); slow = 1 - signal.lfilter([1 - a], [1, -a], 1 - g); g = np.minimum(g, slow); g = ndimage.uniform_filter1d(g, m)
    return (x * (g[:, None] if x.ndim == 2 else g)).astype(np.float32)

# ---------------------------------------------------------------- space

def stereo(x): return x if x.ndim == 2 else np.repeat(x[:, None], 2, 1)
def pan(x, where=0.0, late=True):
    """Puts one voice between left (-1) and right (1). where may move: an array with one value per sample. The far ear hears it a little later and darker, as in life."""
    x = x.mean(1) if x.ndim == 2 else x; p = np.clip(np.asarray(where, float), -1, 1); a = (p + 1) * np.pi / 4; left, right = x * np.cos(a), x * np.sin(a)
    if late and np.isscalar(where) and abs(where) > .05:
        d = int(abs(where) * .00045 * SR)
        if where > 0: left = low(np.pad(left, (d, 0))[:len(x)], 9000 - 5000 * where, 1)
        else: right = low(np.pad(right, (d, 0))[:len(x)], 9000 + 5000 * where, 1)
    return np.stack([left, right], 1).astype(np.float32) * 1.2
def width(x, k):
    """0 is mono, 1 as it was, 1.5 wider."""
    m, s = x.mean(1, keepdims=True), (x[:, :1] - x[:, 1:]) / 2 * k; return np.concatenate([m + s, m - s], 1).astype(np.float32)
@functools.lru_cache(32)
def room(t60=2.4, dark=.45, size=.5, before=.018, seed="hall", bass=1.15):
    """The echo of a space as a recording of one clap. t60: seconds until it is silent. dark: 0 marble, 1 cloth. size: how far apart the walls are (0 a closet, 1 a cathedral). before: seconds until the first echo."""
    r = rng("room", seed, t60, size); length = t60 * 1.15 + before; m = n(length); out = np.zeros((m, 2)); t = np.arange(m) / SR
    # The tail: noise in nine bands, each with its own time. High tones die first, as air and walls swallow them.
    edges = [40, 120, 250, 500, 1000, 2000, 4000, 7000, 11000, 18000]; white = r.standard_normal((m, 2))
    for a, b in zip(edges, edges[1:]):
        c = np.sqrt(a * b); long = t60 * (bass if c < 250 else 1) / (1 + dark * 2.2 * (c / 5000) ** 1.1); out += signal.sosfilt(signal.butter(2, [a, b], "band", fs=SR, output="sos"), white, axis=0) * (10 ** (-3 * t / long))[:, None] * (c / 1000) ** (-.18 - .25 * dark)
    grow = n(.01 + .09 * size); out[:grow] *= (np.linspace(0, 1, grow) ** 1.4)[:, None]; out /= np.sqrt(np.sum(out ** 2) / 2)
    # The first echoes, which tell the ear how large the room is.
    early = np.zeros((m, 2)); count = 14 + int(26 * size)
    for i in range(count): d = (.004 + .085 * size) * ((i + 1) / count) ** .8 * r.uniform(.8, 1.2) + .003; k = n(d); a = r.uniform(-1, 1); g = .75 ** (i * 14 / count) * r.choice([-1, 1]); early[min(k, m - 1), 0] += g * np.sqrt((1 - a) / 2); early[min(k, m - 1), 1] += g * np.sqrt((1 + a) / 2)
    early = signal.sosfilt(signal.butter(1, 9000 - 6000 * dark, "low", fs=SR, output="sos"), early, axis=0); early /= np.sqrt(np.sum(early ** 2) / 2); ir = out * .85 + early * .5; lead = n(before); ir = np.pad(ir, ((lead, 0), (0, 0)))[:m]; return high(ir.astype(np.float32), 30)
def echo(x, ir, wet=.3, dry=1.0, tail=True):
    """Puts a sound into a room. wet is how much of the room is heard."""
    x = stereo(x); y = signal.oaconvolve(x, ir, axes=0); out = y * wet; out[:len(x)] += x * dry; return (out if tail else out[:len(x)]).astype(np.float32)
def far(x, meters, air=1.0):
    """How something sounds from a distance: quieter, darker, and all of it room."""
    return low(x, max(250, 16000 / (1 + air * meters / 60)), 1) * float(1 / (1 + meters / 25))

# ---------------------------------------------------------------- putting together

def put(into, x, at=0.0, level=0.0):
    """Mixes a sound into a longer one, at a time in seconds."""
    x = stereo(x); a = n(at)
    if a < 0: x = x[-a:]; a = 0
    e = min(len(into), a + len(x))
    if e > a: into[a:e] += x[:e - a] * float(db(level))
    return into
def blank(seconds): return np.zeros((n(seconds), 2), np.float32)
def speed(x, k):
    """Plays faster (k above 1) and higher, like a tape. k may be an array with one value for each sample that comes out."""
    at = np.arange(int(len(x) / k)) * float(k) if np.isscalar(k) else np.cumsum(k); at = at[at < len(x) - 3]; i = at.astype(int); u = (at - i).astype(np.float32); u = u[:, None] if x.ndim == 2 else u; g = lambda d: x[np.clip(i + d, 0, len(x) - 1)]; a, b, c, d = g(-1), g(0), g(1), g(2)
    return (b + .5 * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a)))).astype(np.float32)
def fade(x, start=0.0, end=0.0):
    x = x.copy(); a, b = min(n(start), len(x)), min(n(end), len(x)); k = lambda m: (.5 - .5 * np.cos(np.pi * np.arange(m) / max(m, 1))).astype(np.float32); s = (lambda v: v[:, None]) if x.ndim == 2 else (lambda v: v)
    if a: x[:a] *= s(k(a))
    if b: x[-b:] *= s(k(b)[::-1])
    return x
def ring(x, seconds, over=2.0):
    """Makes a loop without a seam: what comes after its end is laid over its beginning. x has to be at least seconds + over long."""
    m, k = n(seconds), n(over); assert len(x) >= m + k, f"too short for a loop: {len(x) / SR:.2f} s, {seconds + over:.2f} wanted"; y = x[:m].copy(); u = np.linspace(0, 1, k, endpoint=False)[:, None]; y[:k] = x[:k] * np.sin(u * np.pi / 2) + x[m:m + k] * np.cos(u * np.pi / 2); return y.astype(np.float32)
def wrap(x, seconds):
    """Makes a loop of music that was written to repeat: whatever rings on after its end sounds into its beginning."""
    m = n(seconds); y = np.zeros((m, 2), np.float32)
    for a in range(0, len(x), m): part = x[a:a + m]; y[:len(part)] += part
    return y
def trim(x, floor=-66.0, end=.03):
    """Cuts off the silence at the end, and fades out over the last moment."""
    e = np.abs(x).max(1) if x.ndim == 2 else np.abs(x); loud = np.nonzero(e > db(floor) * max(1e-9, e.max()))[0]; k = min(len(x), (loud[-1] if len(loud) else 0) + n(end)); return fade(x[:k], 0, end)

# ---------------------------------------------------------------- loudness, as broadcasters measure it (ITU-R BS.1770-4)

def _weighted(x):
    a = signal.sosfilt(np.array([[1.53512485958697, -2.69169618940638, 1.19839281085285, 1, -1.69065929318241, .73248077421585]]), stereo(x).astype(float), axis=0); return signal.sosfilt(np.array([[1, -2, 1, 1, -1.99004745483398, .99007225036621]]), a, axis=0)
def _blocks(x, seconds, step):
    y = _weighted(np.pad(stereo(x), ((0, max(0, n(seconds) - len(x))), (0, 0)))) ** 2; c = np.concatenate([[0], np.cumsum(y.sum(1))]); m, s = n(seconds), n(step); i = np.arange(0, len(y) - m + 1, s); return np.maximum((c[i + m] - c[i]) / m, 1e-12)
def lufs(x):
    """The loudness of a longer piece."""
    p = _blocks(x, .4, .1); q = p[-.691 + 10 * np.log10(p) > -70]
    if len(q) == 0: return -99.0
    q = q[-.691 + 10 * np.log10(q) > -.691 + 10 * np.log10(q.mean()) - 10]; return float(-.691 + 10 * np.log10(q.mean()))
def loudest(x, seconds=.4): """The loudest moment, for short sounds."""; return float(-.691 + 10 * np.log10(_blocks(x, seconds, .02).max()))
def truepeak(x): return float(todb(np.max(np.abs(signal.resample_poly(stereo(x), 4, 1, axis=0)))))
def level(x, target, ceiling=-1.0, long=False):
    """Brings a sound to its loudness, and holds its peaks below the ceiling."""
    for _ in range(3):
        x = x * float(db(target - (lufs(x) if long else loudest(x))))
        if np.max(np.abs(x)) <= db(ceiling): break
        x = limit(x, ceiling)
    return limit(x, ceiling) if truepeak(x) > ceiling + .05 else x.astype(np.float32)

# ---------------------------------------------------------------- files

def write(path, x, rate=160, loop=False):
    """Writes an Ogg Vorbis file. rate: kilobits a second. The coder spoils the last samples of a file, because it hears silence behind them. A loop goes on with its own beginning there, and what is too much is taken off again."""
    if loop: m = len(x); x = stereo(x); write(path, np.concatenate([x, np.resize(x, (12000, 2))]), rate); shorten(path, m); return
    import bpy, aud   # Blender brings its audio library along
    path = pathlib.Path(path); path.parent.mkdir(parents=True, exist_ok=True); x = np.ascontiguousarray(np.clip(stereo(x), -1, 1), np.float32); aud.Sound.buffer(x, SR).write(str(path), SR, 2, aud.FORMAT_S16, aud.CONTAINER_OGG, aud.CODEC_VORBIS, rate * 1000)
def shorten(path, samples):
    """Ends an Ogg Vorbis file after so many samples, without coding it again: the packets behind that place go, and the last page says how much of the last packet counts."""
    b = pathlib.Path(path).read_bytes(); at, packets, part, serial = 0, [], b"", b[14:18]
    while at < len(b):
        k = b[at + 26]; sizes = b[at + 27:at + 27 + k]; at += 27 + k
        for s in sizes:
            part += b[at:at + s]; at += s
            if s < 255: packets.append(part); part = b""
    sizes = 1 << (packets[0][28] & 15), 1 << (packets[0][28] >> 4); have, last, ends = 0, 0, []
    for p in packets[3:]:   # behind the three heads: each packet is a short or a long block, and gives half of itself and half of the one before
        now = sizes[p[0] >> 1 & 1]; have += (last + now) // 4 if last else 0; last = now; ends.append(have)
        if have >= samples: break
    assert have >= samples, "nothing to take off"; out, number = [], 0
    def page(group, mark, kind):
        nonlocal number
        lace = b"".join(b"\xff" * (len(p) // 255) + bytes([len(p) % 255]) for p in group); h = b"OggS\0" + bytes([kind]) + mark.to_bytes(8, "little") + serial + number.to_bytes(4, "little"); body = bytes([len(lace)]) + lace + b"".join(group); number += 1; out.append(h + _crc(h + bytes(4) + body).to_bytes(4, "little") + body)
    page(packets[:1], 0, 2); page(packets[1:3], 0, 0) if sum(len(p) // 255 + 1 for p in packets[1:3]) < 256 else _no(); group = []
    for i, (p, end) in enumerate(zip(packets[3:], ends)):
        group.append(p); final = i == len(ends) - 1
        if final or sum(len(q) // 255 + 1 for q in group + packets[i + 4:i + 5]) > 200: page(group, samples if final else end, 4 if final else 0); group = []
    pathlib.Path(path).write_bytes(b"".join(out))
def _no(): raise ValueError("the heads of this file do not fit on one page")
_CRC = []
def _crc(b):
    if not _CRC:
        for i in range(256):
            c = i << 24
            for _ in range(8): c = (c << 1 ^ 0x04c11db7 if c & 1 << 31 else c << 1) & 0xffffffff
            _CRC.append(c)
    c = 0
    for v in b: c = (c << 8 & 0xffffffff) ^ _CRC[c >> 24 ^ v]
    return c
def length(path):
    """How many samples an Ogg file says it holds: the mark on its last page. (Blender's own reader is a block off with files of less than a second.)"""
    b = pathlib.Path(path).read_bytes(); return int.from_bytes(b[(i := b.rfind(b"OggS")) + 6:i + 14], "little")
def read(path):
    """Reads any sound file as (n, 2) at 48000."""
    import bpy, aud
    s = aud.Sound.file(str(path)); rate, _ = s.specs; x = np.array(s.data(), np.float32); x = x[:, :2] if x.shape[1] > 1 else np.repeat(x, 2, 1)
    return x if int(rate) == SR else signal.resample_poly(x, SR // 100, int(rate) // 100, axis=0).astype(np.float32) if int(rate) % 100 == 0 else signal.resample(x, int(len(x) * SR / rate)).astype(np.float32)
