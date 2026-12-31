"""Special places of single cities, single events in them, and the voices of the people in the street.

A place lies as one more layer over the air of its city (fx_city.py), so it says what is special here and leaves the rest open. Every loop is written OVER seconds longer than it lasts and laid over its own beginning.
Layers are weighed by their loudness, see mix(): (sound, LUFS). Only the differences count, the total is set by the book.
"""
from book import sound
from tones import *

OVER = 4.0
def loud(x, to):
    """Brings a layer to a loudness, so that layers can be weighed against each other."""
    return stereo(x) * float(db(to - max(lufs(x), -70)))
def mix(*layers):
    """Adds layers, each one a pair of sound and loudness."""
    out = np.zeros((max(len(x) for x, _ in layers), 2), np.float32)
    for x, v in layers: out[:len(x)] += loud(x, v)
    return out
def gather(x, wide=.62):
    """Draws a wide layer together, the low tones most, so that it still stands when it is heard from one loudspeaker, and takes away what only shakes the membrane."""
    x = shelf(high(x, 34), 135, -3.5, False); m, s = x.mean(1), (x[:, 0] - x[:, 1]) / 2 * wide; s = high(s, 170, 1); return np.stack([m + s, m - s], 1).astype(np.float32)
def until(x, seconds):
    """Lets the room go quiet by a certain moment, without a cut."""
    x = x[:n(seconds)]; k = int(len(x) * .55); x = x.copy(); x[k:] *= (np.cos(np.linspace(0, np.pi / 2, len(x) - k)) ** 1.5)[:, None].astype(np.float32); return x
def clear(x, ir, wet, dry=1.0, tail=True):
    """Puts something with a beat into a large room, but keeps its low tones out of the echo, so that every stroke stays a stroke."""
    y = echo(high(stereo(x), 190), ir, wet, 0, tail); y[:len(x)] += stereo(x) * dry; return y
def loop(seconds, *layers, ir=None, wet=.3, top=0):
    """Layers and their room, bent into a ring. Every filter comes before the bending, else the seam would click."""
    x = mix(*layers); x = x if ir is None else echo(x, ir, wet, tail=False); return ring(gather(low(x, top, 1) if top else x), seconds, OVER)
def sow(r, seconds, every, make, loud=(-16, 0), wide=.9, dark=.6, even=.4, kinds=9, bend=.07):
    """Lays small events into a stretch of time, on the average one in every seconds. even: 0 as chance will, 1 like a clock. What is quieter is also duller, because it is farther away."""
    kept = [stereo(make(r)).mean(1) for _ in range(max(1, min(kinds, int(seconds / every) + 1)))]; out = blank(seconds); t = every * r.uniform(0, .9); last = -1
    while t < seconds:
        i = int(r.integers(len(kept))); i = (i + 1) % len(kept) if i == last else i; last = i; v = r.uniform(*loud); x = speed(kept[i], r.uniform(1 - bend, 1 + bend)) if bend else kept[i]
        put(out, pan(low(x, max(300, 15000 * 10 ** (dark * v / 20)), 1) if dark else x, r.uniform(-wide, wide)), t, v); t += every * (even + (1 - even) * r.exponential())
    return out
def power(x, seconds): """How strong a voice is, moment by moment."""; return np.sqrt(np.maximum(ndimage.uniform_filter1d(x.astype(float) ** 2, n(seconds)), 0))
def swell(x, r, rate=.3, down=.35):
    """Lets a layer breathe."""
    return x * drift(len(x) / SR, rate, r, down, 1)[:len(x), None]

# ---------------------------------------------------------------- the throat

# Where the mouth stands: three resonances of a man, and how loud the voice is in it. Of a consonant also: how long it is closed, how long it breathes afterwards, and the noise at the teeth or lips (from, to, level).
OPEN = {"a": (740, 1220, 2500), "A": (640, 1050, 2450), "e": (520, 1800, 2520), "E": (610, 1680, 2480), "i": (300, 2250, 2950), "I": (400, 1950, 2600), "o": (480, 880, 2420), "O": (580, 900, 2450), "u": (330, 980, 2280), "@": (500, 1420, 2480), "M": (270, 1050, 2200)}
SHUT = {"b": (240, 850, 2250, .10, .055, 0, 300, 1700, .10), "d": (240, 1700, 2650, .10, .048, 0, 2800, 6500, .16), "g": (240, 2000, 2350, .10, .052, .008, 1500, 3200, .20), "p": (240, 850, 2250, 0, .062, .022, 400, 2200, .20), "t": (240, 1700, 2650, 0, .055, .032, 3000, 8000, .42), "k": (240, 1950, 2350, 0, .060, .036, 1400, 3600, .42),
    "m": (260, 1050, 2200, .50, .062, 0, 0, 0, 0), "n": (260, 1500, 2500, .50, .055, 0, 0, 0, 0), "l": (360, 1150, 2700, .65, .052, 0, 0, 0, 0), "r": (400, 1220, 1700, .62, .050, 0, 0, 0, 0), "w": (320, 720, 2200, .62, .055, 0, 0, 0, 0), "j": (290, 2100, 2900, .62, .050, 0, 0, 0, 0),
    "s": (300, 1700, 2600, 0, .080, .008, 4300, 9500, .34), "S": (300, 1800, 2500, 0, .085, .008, 2100, 5600, .36), "f": (300, 1000, 2300, 0, .070, .008, 1300, 9000, .10), "z": (280, 1700, 2600, .30, .062, 0, 4300, 9000, .16), "v": (280, 1000, 2300, .42, .052, 0, 1300, 7000, .05), "h": (0, 0, 0, .04, .045, .02, 0, 0, 0)}
STEP = 120   # samples between two positions of the mouth
def tract(x, forms, wide):
    """A sound goes through a throat whose resonances move: forms and wide hold one row of pitches and widths for every STEP samples."""
    q = np.exp(-np.pi * wide / SR); c = -q * q; b = 2 * q * np.cos(2 * np.pi * forms / SR); a = 1 - b - c; m = forms.shape[1]; sos = np.zeros((len(forms), m, 6)); sos[:, :, 0] = a; sos[:, :, 3] = 1; sos[:, :, 4] = -b; sos[:, :, 5] = -c; z = np.zeros((m, 2)); out = np.zeros(len(x), np.float32); x = np.ascontiguousarray(x, float)
    for i in range(len(forms)):
        k = x[i * STEP:(i + 1) * STEP]
        if len(k) == 0: break
        out[i * STEP:i * STEP + len(k)], z = signal.sosfilt(sos[i], k, zi=z)
    return out
def cords(r, pitch, breath=.1, rough=.1, press=.55, bright=2600):
    """What the vocal cords give: puffs of air that end suddenly, each a little different in length and strength, and breath that hisses while they are open. press: how long they are open (.4 a hard voice, .8 a whispering one). bright: Hz up to which the voice is full."""
    m = len(pitch); k = 4; f = np.interp(np.arange(m * k) / k, np.arange(m), pitch) / (SR * k); turn = np.cumsum(f).astype(int); lots = turn[-1] + 3; f = f * (1 + (.005 + .035 * rough) * r.standard_normal(lots)[turn] - .05 * max(0, rough - .3) * (turn % 2)); p = np.cumsum(f); i = np.minimum(p.astype(int), lots - 1); u = (p % 1) / press; puff = np.where(u < 1, 2 * u - 3 * u * u, 0) * (1 + (.03 + .3 * rough) * r.standard_normal(lots))[i]
    x = low(signal.resample_poly(puff, 1, k)[:m], bright * 1.6, 1); gate = np.where(u < 1, np.sin(np.pi * np.clip(u, 0, 1)), .15)[::k][:m]; return x + breath * 1.6 * high(noise(m, r, 0, False), 700, 1) * (gate + .25 * breath)
def speak(r, says, pitch, size=1.0, breath=.1, rough=.1, press=.55, bright=2600, nose=0.0, teeth=1.0):
    """One person says syllables. says: [(sound, seconds) ..] with the letters of OPEN and SHUT. pitch: Hz, one value per sample or a number. size: 1 a man, 1.17 a woman, 1.35 a child."""
    parts = []   # seconds, mouth, voice, breath, noise
    for i, (c, d) in enumerate(says):
        if c in OPEN: to = OPEN[str(r.choice(list("@IuEA")))]; parts += [(d * .55, OPEN[c], 1, 0, None), (d * .45, tuple(a + (b - a) * r.uniform(.05, .28) for a, b in zip(OPEN[c], to)) if c != "M" else OPEN[c], 1, 0, None)]   # no vowel stands still
        elif c == " ": parts.append((d, None, 0, 0, None))
        else:
            q = SHUT[c]; mouth = q[:3] if q[0] else None; stop = c in "bdgptk"; parts.append((q[4] * d, mouth, q[3], .9 if c == "h" else 0, None if stop or not q[8] else (q[6], q[7], q[8], 0)))
            if stop: parts.append((.014, mouth, q[3] * 2, .1, (q[6], q[7], q[8], 1)))
            if q[5]: parts.append((q[5] * d, None, .08, .8, None))
    for i in range(len(parts) - 1, -1, -1):   # where nothing is said about the mouth it already stands as for the next sound
        if parts[i][1] is None: parts[i] = (parts[i][0], next((q[1] for q in parts[i + 1:] if q[1]), None) or next((q[1] for q in reversed(parts[:i]) if q[1]), OPEN["@"])) + parts[i][2:]
    ends = np.cumsum([p[0] for p in parts]); m = n(ends[-1] + .06); count = m // STEP + 1; at = np.minimum(np.searchsorted(ends, np.arange(count) * STEP / SR, "right"), len(parts) - 1); soft = lambda v, s: ndimage.gaussian_filter1d(v, s * SR / STEP, axis=0, mode="nearest")
    forms = soft(np.array([p[1] for p in parts], float)[at], .017); over = np.arange(count) * STEP / SR > ends[-1]; voiced = np.array([p[2] for p in parts], float)[at]; voiced[over] = 0; airy = np.array([p[3] for p in parts], float)[at]; airy[over] = 0
    full = np.concatenate([forms * size, np.repeat(np.array([[3450, 4350, 5400, 6500, 7700]]) * size * r.uniform(.97, 1.03, 5), count, 0)], 1); full[:, :3] *= 1 + .025 * np.stack([drift(m / SR, 6, r)[np.minimum(np.arange(count) * STEP, m - 1)] for _ in range(3)], 1); f = np.broadcast_to(np.asarray(pitch, float), (m,)) if np.isscalar(pitch) or len(pitch) == 1 else np.pad(pitch, (0, max(0, m - len(pitch))), mode="edge")[:m]; f = f * (1 + .008 * drift(m / SR, 7, r)); full[:, 0] = np.maximum(full[:, 0], f[np.minimum(np.arange(count) * STEP, m - 1)] * 1.02); wide = np.array([[75, 95, 140, 210, 280, 360, 480, 650]]) * (1 + .5 * breath + 1.2 * nose * np.array([1, .5, .3, 0, 0, 0, 0, 0])); g = lambda v, s: np.interp(np.arange(m), np.arange(count) * STEP, soft(v, s))
    x = cords(r, f, breath, rough, press, bright) * g(voiced, .007) + noise(m, r, -1, False) * g(airy, .008) * .30; y = tract(x, full, np.repeat(wide, count, 0))
    if nose: y = y + nose * 1.3 * band(y, 850 * size, 1250 * size) - nose * .5 * band(y, 450 * size, 750 * size)
    y = high(y, 70) / (np.sqrt(np.mean(y ** 2)) + 1e-9) * .15; t = 0
    for p in parts:
        if p[4]:
            a, b, v, burst = p[4]; d = p[0] + (.012 if not burst else .006); s = band(noise(d + .002, r, 0, False), a * size ** .5, b); e = np.exp(-np.arange(len(s)) / SR / .008) if burst else np.hanning(len(s)) ** .6; i = n(t); e_ = min(m, i + len(s)); y[i:e_] += (s * e)[:e_ - i] * v * teeth
        t += p[0]
    return y
def phrase(r, seconds, pitch, pace=4.6, span=3.0, end=-4.0, clip=0.0, slur=1.0, hard=1.0, **throat):
    """A phrase in no language: syllables with weight on some of them, a melody that sinks, and a last syllable that is long. No vowel and no consonant comes twice in a row. span: how far the voice climbs on a heavy syllable, end: where it goes at the end, in half tones. clip: silence between the syllables. slur: length of the consonants."""
    heavy = int(r.integers(0, 2)); says, tune, force, t = [], [], [], 0.0; count = max(2, int(round(seconds * pace))); mouths, liquid, closed = [], "mnlrwjv", "bdgtksfpzhS" if hard > .5 else "bdgvztsh"
    for i in range(count):
        last = i == count - 1; strong = i % 2 == heavy and r.random() < .85 or last; d = (1 / pace) * (1.28 if strong else .80) * r.uniform(.87, 1.13) * (1.3 if last else 1); v = str(r.choice([c for c in ("aAeEoOiaE" if strong else "@@IuEAoe") if c not in mouths[-2:]])); mouths.append(v); before = says[-1][0] if says else ""
        c = str(r.choice([c for c in (closed if before in OPEN and r.random() < .35 + .35 * hard else liquid + "bd") if c != before])) if i or r.random() < .85 else ""; t0 = t
        if c: q = SHUT[c]; says.append((c, slur)); t += (q[4] + q[5]) * slur + (.014 if c in "bdgptk" else 0)
        tail = str(r.choice(list("nmlrst"))) if r.random() < (.30 if hard > .5 else .18) else ""; hold = max(.05, d - (t - t0) - (.045 if tail else 0)); says.append((v, hold)); step = -2.2 * t / max(seconds, .3) + (span * r.uniform(.6, 1.1) if strong else -span * .2 * r.random()); step *= .4 if last else 1; tune += [(t, step * .5), (t + hold * .45, step)] + ([(t + hold, end)] if last else [(t + hold * .95, step * .7)])
        force += [(t0 + .01, .30 if c in liquid else .22), (t + hold * .3, 1.0 if strong else .72), *(((t + hold * .6, .8), (t + hold * .96, .16)) if last and not tail else ((t + hold * .85, .75 if strong else .5),))]; t += hold
        if tail: q = SHUT[tail]; says.append((tail, slur * .8)); t += (q[4] + q[5]) * slur * .8 + (.014 if tail == "t" else 0)
        if clip and not last: says.append((" ", clip * r.uniform(.6, 1.4))); t += says[-1][1]
    f = pitch * 2 ** (curve([(0, tune[0][1])] + tune + [(t + 9, end)], t + .1, "smooth") / 12); x = speak(r, says, f, **throat); e = power(x, .09) + .03; x = x / e ** .55   # an open mouth is not that much louder than a closed one
    return norm(fade(x * curve([(0, .6)] + force + [(t + .03, 0), (t + 9, 0)], len(x) / SR, "smooth")[:len(x)], .004, .03), -3)

def sing(r, tune, size=1.17, vibrato=.45, glide=.05, bright=3600, breath=.05, legato=.75, **throat):
    """One voice sings vowels. tune: [(note, seconds, vowel) ..], a note of 0 is a rest."""
    t = np.cumsum([0] + [d for _, d, _ in tune]); m = n(t[-1] + .3); at = np.minimum(np.searchsorted(t, np.arange(m) / SR, "right") - 1, len(tune) - 1); notes = [a for a, _, _ in tune]
    for i in range(len(notes)):
        if not notes[i]: notes[i] = next((q for q in notes[i + 1:] if q), next((q for q in reversed(notes[:i]) if q), 60))
    f = ndimage.gaussian_filter1d(np.array(notes, float)[at], glide * .4 * SR, mode="nearest"); since = np.arange(m) / SR - t[at]; f = hz(f + vibrato * np.clip((since - .12) / .45, 0, 1) * np.sin(phase(5.5 + .5 * drift(m / SR, 1, r))) + .12 * drift(m / SR, 2, r)); x = speak(r, [(v if a else " ", d) for a, d, v in tune], f, size, breath, .01, .52, bright, **throat)
    e = []
    for i, (a, d, _) in enumerate(tune): e += [(t[i], legato if a else 0), (t[i] + min(.12, d * .4), 1 if a else 0), (t[i] + d * .8, .92 if a else 0)]
    x = x / (power(x, .12) + .03) ** .5; return norm(x * ndimage.gaussian_filter1d(curve(e + [(t[-1], 0), (t[-1] + 9, 0)], len(x) / SR)[:len(x)], .02 * SR), -4)
def laugh(r, lady=False, k=6):
    """Somebody laughs: short puffs of voice that fall and tire."""
    f0 = r.uniform(250, 340) if lady else r.uniform(150, 215); says, t, tune, force = [], 0, [], []; v = str(r.choice(list("aAE@")))
    for i in range(k): d = r.uniform(.075, .11) * (1 + .04 * i); says += [("h", r.uniform(1.0, 1.5)), (v, d)]; force += [(t, .06), (t + .09, .95 ** i), (t + .08 + d, .3)]; tune += [(t + .08, f0 * .93 ** i * r.uniform(1.04, 1.14)), (t + .1 + d, f0 * .93 ** i * .88)]; t += .075 + d
    x = speak(r, says, curve([(0, f0)] + tune + [(t + 9, f0 * .6)], t + .2, "smooth"), 1.16 if lady else 1, .35, .2, .62, 3400); return norm(fade(x * curve([(0, 0)] + force[1:] + [(t + .04, 0), (t + 9, 0)], len(x) / SR, "smooth")[:len(x)], .005, .04), -4)
def shout(r, seconds=.5, lady=False, pitch=None):
    """A call or a command: one to three syllables with all the breath there is."""
    return phrase(r, seconds, pitch or r.uniform(175, 235) * (1.6 if lady else 1), r.uniform(3.4, 4.6), 4.5, -5, breath=.12, rough=.45, press=.42, bright=5200, size=r.uniform(.96, 1.04) * (1.16 if lady else 1), nose=.2)
def anybody(r, seconds=None, lady=None, low_=False):
    """A phrase of somebody in a crowd: no two people are alike."""
    lady = r.random() < .5 if lady is None else lady; return shelf(phrase(r, seconds or r.uniform(.5, 1.9), r.uniform(92, 150) * (1.72 if lady else 1) * (.92 if low_ else 1), r.uniform(3.9, 6.2), r.uniform(1.5, 5), r.uniform(-5, 2), breath=r.uniform(.08, .35), rough=r.uniform(.02, .35), press=r.uniform(.45, .68), bright=r.uniform(1700, 4000), size=r.uniform(.94, 1.06) * (1.16 if lady else 1)), 1500, 6.5)
def folk(r, seconds, people=60, talkers=13, near=.5, wide=.95, low_=False, gaps=(.1, .7), who=anybody):
    """A crowd that talks: some voices written one by one, then heard many times over from other places, at another pace and through more air, until nobody can be told from the next. near: how much the nearest stand out."""
    long = 8.2; m = n(long); pool = []
    for i in range(talkers):
        v = np.zeros(m, np.float32); t = r.uniform(-.5, .5)
        while t < long: x = who(r) if who is not anybody else anybody(r, None, bool(i % 2), low_); at = (np.arange(len(x)) + n(t % long)) % m; np.add.at(v, at, x * float(db(r.uniform(-5, 0)))); t += len(x) / SR + r.uniform(*gaps)
        pool.append(v)
    out = blank(seconds); groups = 9
    for g in range(groups):
        far_ = g / (groups - 1); v = sum(np.roll(pool[int(i)], int(r.integers(m))) * float(db(r.uniform(-7, 0))) for i in r.integers(0, talkers, max(1, int(people / groups * (.25 + 1.5 * far_))))); v = speed(np.concatenate([v] * (int(seconds * 1.15 / long) + 2)), r.uniform(.92, 1.09))[:n(seconds)]
        put(out, low(pan(v / (np.std(v) + 1e-9) * .1, wide * (1 - .55 * far_) * (1 if g % 2 else -1) * r.uniform(.5, 1)), 7500 / (1 + 5 * far_), 1), 0, (-14 + 10 * near) * (1 - far_) - 3 * far_)
    return norm(out, -4)

# ---------------------------------------------------------------- things

def jerks(r, seconds, rate, body, rough=.3):
    """A body that is moved in tiny jerks, as wood, rope, ice and steel do under load. rate: jerks a second, as points over the time from 0 to 1. body: the sound of one jerk."""
    f = curve([(a * seconds, b) for a, b in rate], seconds, "exp") * 2 ** (rough * drift(seconds, 30, r) + rough * .6 * drift(seconds, 6, r)); k = np.nonzero(np.diff(np.floor(np.cumsum(f) / SR)) > 0)[0]; x = np.zeros((n(seconds), 1), np.float32); x[k, 0] = r.uniform(.35, 1, len(k)); return signal.oaconvolve(x, stereo(body), axes=0)[:n(seconds)].astype(np.float32)
def creak(r, seconds=.9, pitch=420, rate=((0, 45), (.4, 95), (1, 30)), ring_=.035, bright=.4):
    """Wood or rope that gives way a little."""
    body = struck([(pitch * q * r.uniform(.96, 1.04), ring_ * r.uniform(.6, 1.4), a) for q, a in ((.52, .5), (1, 1), (1.62, .7), (2.41, .5), (3.7, .35 * bright * 2), (5.3, .3 * bright))], ring_ * 1.8, r, .0002, .2); return norm(jerks(r, seconds, rate, body) * (np.hanning(n(seconds)) ** .6 * (.6 + .4 * drift(seconds, 9, r)))[:, None], -3)
def groan(r, seconds=3.0, pitch=85, low_=900):
    """A hull or a beam under load: steel that sings below its breath, slides, and stops."""
    a = pitch * r.uniform(.9, 1.1); x = jerks(r, seconds, [(0, a * .8), (.3, a), (.65, a * r.uniform(1.05, 1.35)), (1, a * .7)], struck([(a * q * r.uniform(.98, 1.02), .22 * r.uniform(.5, 1.5), v) for q, v in ((1.9, 1), (3.1, .8), (4.7, .7), (6.3, .5), (8.9, .4), (12.7, .25))], .35, r, .0008, .3), .10); return norm(low(x, low_, 1) * (np.hanning(n(seconds)) ** 1.2 * (.55 + .45 * drift(seconds, 5, r)))[:, None], -3)
def drop(r, tone=None):
    """A drop falls into water: the tick of its landing, and the bubble that closes behind it."""
    f = tone or r.uniform(500, 1500); d = r.uniform(.009, .026) * (900 / f) ** .5; t = time(d * 5 + .013); u = np.maximum(t - .012, 0); x = np.sin(2 * np.pi * (f * u + f * r.uniform(.5, 2.4) * u * u)) * np.exp(-u / d) * (t > .012) * np.minimum(1, u / .002); return pan(x + .5 * np.pad(high(noise(.004, r, 0, False), 1500) * decay(.004, .003, .0002) * 4, (0, len(x) - n(.004))))
def steam(r, seconds=1.2, a=1800, b=8500, sudden=.02):
    """Pressure that is let go: it opens at once, tears a little, and thins out."""
    x = shape(noise(seconds, r, -1), lambda f, t: 1 / (1 + (a * (.35 + .65 * np.exp(-t / seconds * 2)) / np.maximum(f, 20)) ** 3) / (1 + (f / (b * (.45 + .55 * np.exp(-t / seconds * 3)))) ** 3), 1024); return norm(x * (np.minimum(1, time(seconds) / sudden) * np.exp(-time(seconds) / seconds * 3.2) * (1 + .3 * drift(seconds, 45, r)))[:, None], -3)
def boot(r, hard=.5, grit=.5):
    """One step of a boot: the heel, and the sole a moment later."""
    x = blank(.28); k = r.uniform(.055, .095)
    for at, v, f in ((0, 1, 1), (k, .55, 1.35)): put(x, struck([(92 * f, .06, .55), (178 * f, .045, .7), (410 * f, .025, .35 * hard), (930 * f, .015, .25 * hard)], .1, r, .001), at, todb(v)); d = r.uniform(.02, .05); put(x, band(noise(d * 2, r, -2), 500, 2200 + 5200 * hard) * (np.hanning(n(d * 2)) ** .5)[:, None], at, todb(v * grit) + 3)
    return x
def ranks(r, seconds, beat=.52, men=40, spread=.018, hard=.5, start=0.0):
    """A squad in step: every step is many boots that do not quite agree."""
    single = [boot(r, hard, r.uniform(.3, .8)).mean(1) for _ in range(10)]; steps = []
    for _ in range(6):
        x = blank(.45)
        for _ in range(men): put(x, pan(single[int(r.integers(10))], r.uniform(-.5, .5)), max(0, .06 + r.normal(0, spread)), r.uniform(-12, 0))
        steps.append(x)
    out = blank(seconds); t = start; i = 0
    while t < seconds: put(out, steps[int(r.integers(6))], t + r.normal(0, .006), -1.5 * (i % 2) + r.uniform(-1.5, 0)); t += beat; i += 1
    return norm(out, -4)
def motor(r, seconds, rate=17, tone=78, rattle=.4, load=None):
    """A heavy piston engine: each stroke is a blow of its own, none quite like the last. load: how hard it works over time, around 1."""
    w = 1 + .05 * drift(seconds, .5, r) if load is None else load[:n(seconds)]; f = rate * w * (1 + .02 * drift(seconds, 7, r)); p = np.cumsum(f) / SR; k = np.nonzero(np.diff(np.floor(p)) > 0)[0]; x = np.zeros((n(seconds), 1), np.float32); x[k, 0] = r.uniform(.7, 1, len(k)) * np.tile(r.uniform(.6, 1, 6), len(k) // 6 + 1)[:len(k)]
    body = struck([(tone, .16, 1), (tone * 1.9, .10, .8), (tone * 3.3, .07, .55), (tone * 5.8, .05, .35), (tone * 9.7, .03, .2)], .2, r, .003, .1) + band(noise(.2, r, -3), 150, 1800) * decay(.2, .07, .002)[:, None] * 2.2; clack = struck([(1130, .03, 1), (1720, .02, .7), (2870, .015, .5)], .05, r, .0004, .4); y = signal.oaconvolve(x, body, axes=0)[:n(seconds)]; y = norm(y, -3) + rattle * .3 * norm(signal.oaconvolve(x * (r.random((len(x), 1)) > .4), clack, axes=0)[:n(seconds)], -3); return norm((y + .25 * norm(low(noise(seconds, r, -4), 700), -3)) * (.8 + .2 * np.asarray(w))[:, None], -4)
def anvil(r, pitch=None, seconds=.9, dull=.35, heavy=.5): """A hammer on steel."""; p = pitch or r.uniform(260, 620); x = metal(r, p, seconds, 18, .55, dull, .3, .0005); put(x, drum(r, 105, .3, .4, .2, 1, .6), 0, todb(heavy + .01) - 3); return norm(x, -2)
def rivets(r, seconds=.9, rate=24, pitch=310):
    """A riveting hammer: a burst of blows on a plate that never quite stops ringing."""
    body = metal(r, pitch, .22, 16, .6, .3, .3, .0004) + band(noise(.22, r, -1), 700, 6000) * decay(.22, .025)[:, None] * 2; return norm(jerks(r, seconds, [(0, rate * .8), (.2, rate), (1, rate * .92)], body, .06) * np.minimum(1, (seconds - time(seconds)) / .15)[:, None], -3)
def weld(r, seconds=1.6):
    """An arc: it spits, hums and tears."""
    x = crackle(r, seconds, 70, 3600, .0016); y = band(noise(seconds, r, 0), 900, 9000) * (.35 + .65 * np.maximum(0, pulse(100 + 2 * drift(seconds, 6, r), .3)))[:, None]; return norm((x * .8 + norm(y, -8)) * (np.minimum(1, np.minimum(time(seconds) / .02, (seconds - time(seconds)) / (.35 * seconds))) * (.5 + .5 * drift(seconds, 11, r)))[:, None], -3)
def chain(r, seconds=.8, links=26, pitch=1500):
    """A chain that runs a little and hangs still again."""
    out = blank(seconds)
    for _ in range(links): p = pitch * 2 ** r.uniform(-.8, .8); put(out, pan(struck([(p, .05, 1), (p * 1.71, .035, .7), (p * 2.63, .025, .5), (p * .43, .03, .4)], .07, r, .0004).mean(1), r.uniform(-.3, .3)), (seconds - .1) * r.beta(1.6, 2.2), r.uniform(-14, 0))
    return norm(out, -3)
def cloth(r, seconds=.7, a=900, b=4500):
    """Cloth or a rope that slides over itself: soft noise that never stays on one tone."""
    x = shape(noise(seconds, r, -2), lambda f, t: peak(f, a * (b / a) ** np.interp(t, np.linspace(0, seconds, 9), r.random(9)), .7), 1024); return norm(x * (np.hanning(n(seconds)) * (.4 + .6 * drift(seconds, 16, r, 0, 1)))[:, None], -3)
def gull(r):
    """A gull: three or four cries, the first the longest."""
    out = blank(2.4); t, d, f = 0, r.uniform(.34, .5), r.uniform(880, 1150)
    for i in range(int(r.integers(2, 5))): g = curve([(0, f * .8), (d * .22, f * 1.45), (d * .5, f * 1.28), (d, f * .82)], d, "smooth") * (1 + .012 * drift(d, 45, r)); x = saw(g) + .25 * noise(len(g), r, 0, False); x = bell(bell(band(x, 700, 7500), 2500, 9, 1.6), 1300, 5, 2) * np.hanning(len(x)) ** .55; put(out, x, t, -1.5 * i); t += d * r.uniform(1.15, 1.5); d *= .74; f *= .985
    return norm(out, -3)
def bird(r, tune=None, seconds=.5, pitch=2600, trill=0.0, reed=.12):
    """A small bird: a whistle that moves quicker than any instrument. tune: points of time (0 to 1) and pitch (1 is the middle)."""
    tune = tune or [(0, r.uniform(.8, 1.2))] + [(u, r.uniform(.75, 1.35)) for u in np.sort(r.random(int(r.integers(2, 5))))] + [(1, r.uniform(.8, 1.1))]; f = pitch * curve([(a * seconds, b) for a, b in tune], seconds, "smooth") * (1 + trill * np.sin(phase(np.full(n(seconds), r.uniform(18, 34))))); p = phase(f); x = np.sin(p + .5 * np.sin(2 * p) * reed * 4) * np.minimum(np.minimum(1, time(seconds) / .02), (seconds - time(seconds)) / .04) * (.55 + .45 * drift(seconds, 14, r)); return norm(pan(x + reed * .3 * band(noise(len(x), r, 0, False), pitch * .8, pitch * 1.5)), -4)
def song(r, pitch=2700, parts=4):
    """A short song of one bird: a few figures, one of them said twice."""
    kinds = [bird(r, None, r.uniform(.08, .28), pitch * 2 ** r.uniform(-.3, .4), r.choice([0, 0, .06])) for _ in range(3)]; out = blank(2.4); t = 0
    for i in range(parts): x = kinds[int(r.integers(3))]; put(out, x, t, r.uniform(-6, 0)); t += len(x) / SR + r.uniform(.03, .14)
    return out[:n(min(2.4, t + .1))]
def cricket(r, seconds, pitch=None, rate=None):
    """One cricket: three or four beats of its wings, a pause, and again, faster when it is warm."""
    f = pitch or r.uniform(3700, 5200); every = 1 / (rate or r.uniform(1.6, 2.8)); k = int(r.integers(3, 5)); w = .017; one = np.sin(phase(np.full(n(w), f))) * np.hanning(n(w)); x = np.zeros(n(seconds + 1), np.float32); t = r.uniform(0, every)
    while t < seconds:
        for i in range(k): a = n(t + i * .026 + r.normal(0, .0006)); x[a:a + len(one)] += one * (.6 + .4 * min(i, 2) / 2)
        t += every * r.uniform(.94, 1.06) + (r.uniform(.5, 2.5) if r.random() < .06 else 0)
    return x[:n(seconds)]
def pass_by(r, x, at, near=14.0, pace=32.0, side=1, dull=70.0):
    """A thing drives, flies or rolls past the ear: its level, its pitch, its brightness and its place all follow from how far away it is. x: its sound, mono, a little longer than wanted. at: when it is nearest."""
    seconds = len(x) / SR - .6; t = time(seconds); along = pace * (t - at); d = np.sqrt(near ** 2 + along ** 2); y = speed(np.pad(x, (4, 4)), np.maximum(.3, 1 - np.gradient(d) * SR / 340)); y = np.pad(y, (0, max(0, len(t) - len(y))))[:len(t)]; k = np.linspace(0, seconds, 400); far_ = np.interp(k, t, d); y = shape(y, lambda f, u: 1 / (1 + (f / (15000 / (1 + np.interp(u, k, far_) / dull))) ** 1.6), 1024); return (pan(y, side * along / d * .9) * (near / d)[:, None] ** .9).astype(np.float32)

def wire(r, seconds, tones, loose=2.5, deep=2.0):
    """Cables, ice, glass and pipes that the wind makes sing: tones that come and go and are never quite pure. tones: (pitch, level)."""
    t = time(seconds); out = blank(seconds)
    for f, a in tones: x = drift(seconds, loose, r) * np.cos(2 * np.pi * f * t) + drift(seconds, loose, r) * np.sin(2 * np.pi * f * t); out += pan(x * drift(seconds, .22, r, 0, 1) ** deep * a, r.uniform(-.8, .8))
    return out
def passing(r, seconds, every, make, near=(18, 110), pace=(28, 60), dull=70.0, long=7.0):
    """Traffic: one thing after the other goes by, near and far, to the left and to the right."""
    out = blank(seconds); t = -long * .4
    while t < seconds: d = r.uniform(*near); y = pass_by(r, make(r, long + .6), long / 2, d, r.uniform(*pace), r.choice([-1, 1]), dull); put(out, fade(y, long * .2, long * .2), t, 9 * np.log2(near[0] / d) * .6); t += every * r.uniform(.4, 1.6)
    return out
def hover(r, seconds, pitch=None):
    """A car that floats: an electric hum and the air it presses down."""
    f = pitch or r.uniform(85, 170); x = pulse(f * (1 + .004 * drift(seconds, 3, r)), .3) * .5 + pulse(f * 1.503 * (1 + .004 * drift(seconds, 3, r)), .4) * .3 + .3 * sine(np.full(n(seconds), f * 6.02)); return norm(low(x, 1100) * .7 + band(noise(seconds, r, -2, False), 350, 5200, 1) * 2.4 * (.8 + .2 * drift(seconds, 14, r)), -4)
def ice(r, seconds=1.6, top=3800, end=240):
    """A crack runs through a sheet of ice: the high tones arrive first and the low ones after them, so it sings downwards."""
    out = blank(seconds); t = time(seconds)
    for k in range(4): e = end * r.uniform(.8, 1.7); f = e + (top * r.uniform(.6, 1.1) - e) * np.exp(-t / r.uniform(.018, .05)); put(out, pan(np.sin(phase(f, r.random())) * decay(seconds, r.uniform(.25, .9), .001), r.uniform(-.6, .6)), .0 if k == 0 else r.uniform(.002, .07), -3 * k)
    put(out, pan(band(noise(.02, r, 0, False), 900, 9000) * decay(.02, .012, .0003) * 3)); return norm(out, -3)
def gale(r, seconds, a, b, gusts=.3, edges=.25, tilt=-2.5):
    """Wind with weight: long gusts that climb from a to b (Hz), shake while they are strong, pass from one side to the other, and find edges to whistle on. No gust is so much larger than the others that one would know it again."""
    k = .6 * drift(seconds, gusts * 1.7, r, 0, 1) + .4 * drift(seconds, gusts * 4.5, r, 0, 1); k = k * k * (3 - 2 * k); g = np.linspace(0, seconds, 4000); w = np.interp(g, time(seconds), k); holes = [(f, drift(seconds, .5, r)[::480]) for f in a * (b / a) ** r.uniform(.45, 1.35, 4)]; h = np.linspace(0, seconds, len(holes[0][1]))
    def tone(f, t): v = np.interp(t, g, w); return peak(f, a * (b / a) ** v, .75) + .35 * v * peak(f, a * (b / a) ** v * 2.9, .7) + sum(edges * 2.2 * v ** 2.5 * peak(f, q * (1 + .06 * np.interp(t, h, d) + .1 * v), .045) for q, d in holes)
    side = drift(seconds, gusts * .8, r)[:, None] * np.array([[.35, -.35]]); return norm(shape(noise(seconds, r, tilt), tone) * ((.28 + .72 * k) * (1 + .38 * k * drift(seconds, 9, r)))[:, None] * (1 + side), -6)
def rill(r, seconds, dense=45, tone=800, flow=.3):
    """A little water that runs over stone: bubbles of every size, and the thin stream that makes them."""
    return norm(sow(r, seconds, 1 / dense, lambda r: drop(r, tone * 2 ** r.uniform(-1.2, 1.4)), (-24, 0), .9, 0, .1, 24, .12), -4) + flow * .5 * pour(r, seconds, tone * .6, tone * 6, 9)
def pour(r, seconds, a, b, bands=13, lively=.75):
    """Falling water: it is never one hiss but many small streams, and each of them stumbles at its own pace, the high ones quicker."""
    out = blank(seconds); f = a * (b / a) ** ((np.arange(bands + 1)) / bands)
    for i in range(bands): e = np.abs(drift(seconds, 5 + 26 * (i + 1) / bands, r)) ** 1.3; out += pan(band(noise(seconds, r, 0, False), f[i], f[i + 1], 1) * (1 - lively + 1.6 * lively * e) * (.75 + .25 * drift(seconds, .7, r)), r.uniform(-.7, .7)) * (f[i] / a) ** -.75
    return norm(out, -4)
def pipe_flow(r, seconds, a, b, tilt=-2): """Air in a duct or gas in a pipe: a soft flow whose tone wanders."""; k = drift(seconds, .35, r, 0, 1); g = np.linspace(0, seconds, len(k)); return shape(noise(seconds, r, tilt), lambda f, t: peak(f, a * (b / a) ** np.interp(t, g, k), .75) + .25 * peak(f, b * 2.2, .6)) * (.75 + .25 * drift(seconds, .8, r))[:, None]

# ---------------------------------------------------------------- places of Mars and Luna

LYKOS = dict(t60=3.0, dark=.6, size=.85, before=.028, seed="lykos")
@sound("place_lykos", "city", loud=-28, loop=True)
def lykos(r, k):
    """The common of the mine: a zither leads a quick dance in D minor (6/8, 128 dotted quarters a minute, five parts of eight bars), a hand drum and hundreds of hands go with it. The hall eats at long tables around it."""
    e = 60 / 128 / 3; whole = 240 * e; T = whole + OVER; chords = dict(d=(50, 57, 62, 65), c=(48, 55, 60, 64), f=(53, 60, 65, 69), b=(46, 53, 58, 65), a=(45, 52, 57, 64), g=(43, 50, 58, 62))
    one = [(74, 1), (76, 1), (77, 1), (76, 1), (74, 1), (69, 1), (72, 1), (69, 1), (67, 1), (69, 2), (64, 1), (74, 1), (76, 1), (77, 1), (81, 2), (79, 1), (77, 1), (76, 1), (72, 1), (76, 3), (70, 1), (74, 1), (77, 1), (79, 1), (77, 1), (74, 1), (72, 1), (77, 1), (81, 1), (77, 2), (72, 1), (74, 1), (72, 1), (69, 1), (67, 1), (64, 1), (67, 1), (69, 1), (65, 1), (64, 1), (62, 3)]
    two = [(81, 2), (81, 1), (79, 1), (81, 1), (77, 1), (79, 2), (76, 1), (72, 3), (77, 1), (79, 1), (81, 1), (82, 2), (81, 1), (79, 1), (77, 1), (76, 1), (79, 3), (81, 2), (81, 1), (84, 1), (82, 1), (81, 1), (82, 1), (81, 1), (77, 1), (74, 2), (77, 1), (76, 1), (77, 1), (79, 1), (76, 1), (72, 1), (69, 1), (74, 2), (69, 1), (74, 3)]
    low_part = [(62, 2), (69, 1), (62, 1), (65, 1), (69, 1), (62, 2), (69, 1), (72, 1), (69, 1), (67, 1), (60, 2), (67, 1), (60, 1), (64, 1), (67, 1), (62, 2), (69, 1), (74, 3)] * 2; seq = dict(A="d a d c b f a d".split(), B="d c f c d b a d".split(), C="d d c d d d c d".split())
    out = blank(whole + 3); kept = {}
    def string(m, bright=.55, long=1.3):
        if (m, bright) not in kept: x = pluck(r, hz(m), long, bright, .35); y = pluck(r, hz(m) * 1.0025, long, bright, .2); kept[m, bright] = pan(x, -.12) + pan(np.pad(y, (n(.004), 0))[:len(x)], .15) * .8
        return kept[m, bright]
    big, edge, soft = [drum(r, 78, .7, .3, .22, 1, .15) for _ in range(3)], [drum(r, 215 * q, .22, .9, .08, .6, .6) for q in (1, 1.05)], [drum(r, 128, .35, .4, .15, .8, .2) for _ in range(2)]; feet = [boot(r, .3, .8) for _ in range(6)]
    hands = [pan(band(noise(.05, r, 0, False), f * .6, f * 2.4) * decay(.05, .03, .0004), r.uniform(-.9, .9)) for f in r.uniform(750, 1900, 40)]
    for part, (name, tune) in enumerate((("A", one), ("A", one), ("B", two), ("B", two), ("C", low_part))):
        at = part * 48
        for m, d in tune:
            w = at % 6; t = at * e + (.010 if w % 3 == 1 else 0) + max(-.003, r.normal(0, .004)); v = (0, -5, -4, -1.5, -5, -3.5)[int(w)] + r.uniform(-1.5, .5); put(out, string(m), max(0, t), v)
            if part % 2 or d > 1: put(out, string(m - 12, .4), max(0, t + .006), v - 6)
            if part == 3 and w % 3 == 0: put(out, string(m - (3 if m % 12 in (0, 5, 7, 10) else 4), .5), max(0, t + .012), v - 5)
            if d >= 2 and part in (1, 3): put(out, string(m + 12, .6), t + e, v - 9)
            at += d
        for bar in range(8):
            c = chords[seq[name][bar]]; t = (part * 48 + bar * 6) * e
            for w, v in ((0, 0), (3, -2)): put(out, string(c[0] if w == 0 else c[1] - 12 if c[1] > 55 else c[1], .3, 1.8), t + w * e, v - 1); put(out, big[int(r.integers(3))], t + w * e + r.uniform(0, .006), v - 4 - 6 * (w == 3) + 2 * (name == "C"))
            for w in (2, 5): [put(out, string(q, .5), t + w * e + .007 * i, -9 - i) for i, q in enumerate(c[1:])]; put(out, edge[int(r.integers(2))], t + w * e, -13 + r.uniform(-2, 1))
            for w in ((1, 4) if (part * 8 + bar) % 4 == 3 else (4,)): put(out, soft[int(r.integers(2))], t + w * e, -14 + r.uniform(-2, 1))
            for w in ((3,) if name == "A" else (0, 3)): [put(out, hands[int(i)], max(0, t + w * e + r.normal(.004, .014)), -17 + r.uniform(-7, 0) + 2 * part * .4) for i in r.integers(0, 40, 22)]
            for w in (0, 3): [put(out, feet[int(i)], max(0, t + w * e + r.normal(.008, .02)), -21 + r.uniform(-6, 0)) for i in r.integers(0, 6, 10)]
    dance = wrap(gather(clear(out, room(**LYKOS), .40), .75), whole); hall = room(**LYKOS); people = echo(folk(r, T, 130, near=.55), hall, .5, tail=False); merry = echo(sow(r, T, 2.4, lambda r: laugh(r, r.random() < .5, int(r.integers(4, 9))), (-14, 0), .9) + sow(r, T, 7.0, lambda r: shout(r, r.uniform(.25, .5), r.random() < .4), (-12, -4), .9), hall, .7, tail=False)
    mugs = echo(sow(r, T, .8, lambda r: struck([(f * q, .05 * d, a) for f in [r.uniform(700, 1700)] for q, d, a in ((1, 1, 1), (2.3, .7, .5), (3.9, .4, .3), (.41, .9, .6))], .09, r, .0006), (-20, 0), .95), hall, .5, tail=False); rock = low(motor(r, T, 13, 62, .2), 260) + sow(r, T, 3, lambda r: drop(r, r.uniform(700, 1500)), (-26, -14), .9) * .5
    return np.roll(dance_over(whole, dance, (people, -26), (merry, -28), (mugs, -34), (echo(rock, hall, .8, tail=False), -33)), n(.07), axis=0)   # so that no stroke of the drum lies on the seam
def dance_over(whole, music, *layers): """Music that repeats by itself, and the life around it."""; return loud(music, -20) + ring(gather(mix(*layers)), whole, OVER)

@sound("place_silk", "city", loud=-34, loop=True)
def silk(r, k):
    """The hall of the silk worms: threads whisper against each other, wooden reels turn slowly, thousands of legs click on the girders. Four women hum a slow line, each a little on her own."""
    T = 30 + OVER; hall = room(2.6, .55, .7, .022, "silk"); line = [(62, 2.4), (65, 1.6), (64, 1.2), (62, 2.4), (57, 2.0), (60, 1.4), (62, 3.0), (0, 1.0), (65, 2.0), (67, 1.2), (69, 2.6), (67, 1.2), (65, 1.6), (64, 1.6), (60, 1.4), (62, 3.4)]; hum_ = blank(36)
    for i, (up, where) in enumerate(((0, -.5), (0, .4), (-5, .1), (0, -.15))): put(hum_, pan(sing(r, [((m + up if up == 0 or m in (62, 65, 67) else m - 7 if m else 0) if m else 0, d, "M" if (j // 8 + i) % 2 else "u") for j, (m, d) in enumerate(line)], 1.16 + .02 * i, .16, .10, 1500, .22, .8), where), .05 + .13 * i, -3 * i)
    song_ = wrap(gather(echo(low(hum_, 2200), hall, .9, .35), .8), 30); whisper = sow(r, T, .22, lambda r: cloth(r, r.uniform(.5, 1.7), 2200, 6800), (-14, 0), .95); legs = swell(sow(r, T, .018, lambda r: struck([(r.uniform(2400, 5200), .006, 1), (r.uniform(900, 1700), .009, .5)], .02, r, .0002), (-26, 0), .95, .3, 0, 14), r, .7, .15)
    reels = sum(sow(r, T, d, lambda r: np.concatenate([creak(r, .55, f, ((0, 22), (.5, 48), (1, 18)), .02, .15) * .5 * (1 - .3 * i), struck([(f * 1.4, .045, 1), (f * 3.1, .025, .5)], .08, r)]), (-5, 0), .1, .3, .93, 5) for i, (d, f) in enumerate(((1.9, 260), (2.35, 310), (2.9, 215)))); wash = rill(r, T, 14, 800, .5)
    return ring(gather(echo(mix((whisper, -27), (legs, -33), (reels, -30), (wash, -33), (band(noise(T, r, -4), 90, 420), -40)), hall, .55, tail=False)), 30, OVER) + loud(song_, -27.5)

@sound("place_drill", "city", loud=-25, loop=True)
def drill(r, k):
    """Ninety meters below a drill with ten fingers turns in molten rock: grinding that labors, steel that shrieks under it, bubbles of lava, gas. The shaft carries all of it up."""
    T = 24 + OVER; shaft = room(4.2, .5, 1.0, .045, "shaft"); work = 1 + .13 * drift(T, .45, r); f = 8.2 * work * (1 + .05 * drift(T, 6, r)); bite = .2 + .8 * np.abs(np.sin(np.pi * np.cumsum(f) / SR)) ** 1.6 * (.7 + .3 * drift(T, 11, r)); g = np.linspace(0, T, 900); w = np.interp(g, time(T), work)
    grind = shape(noise(T, r, -2.5), lambda f, t: sum(a * peak(f, c * np.interp(t, g, w) ** 1.5, b) for c, b, a in ((85, .35, 1.1), (165, .2, 1.1), (330, .16, 1.3), (610, .14, 1.4), (1180, .18, 1.2), (2300, .4, .8))), 1024) * bite[:, None]; steel = jerks(r, T, [(0, 130), (.3, 165), (.55, 120), (.8, 180), (1, 135)], struck([(q * r.uniform(.97, 1.03), .06, a) for q, a in ((710, 1), (1240, .9), (1890, .7), (2650, .5), (3900, .3))], .09, r, .0003, .4), .16) * (drift(T, .7, r, 0, 1) ** 2.2)[:, None]
    lava = sow(r, T, .11, lambda r: drop(r, r.uniform(75, 260)), (-16, 0), .7, .2) + .35 * crackle(r, T, 45, 1700, .003); gas = sow(r, T, 2.1, lambda r: steam(r, r.uniform(.9, 2.6), 1100, 6500, .12), (-12, 0), .7); return loop(24, (drive(norm(grind, -1), 2.2), -20), (motor(r, T, 21, 58, .15, work), -28), (steel, -28), (lava, -26), (gas, -27), ir=shaft, wet=.27)

@sound("place_taiga", "city", loud=-36, loop=True)
def taiga(r, k):
    """Open air above the mine: the wind goes through thousands of needles, here and there a branch lets its snow fall, far away one bird calls twice and gets no answer. Nothing else, and that is the point."""
    T = 40 + OVER; open_ = room(3.8, .75, 1.0, .09, "taiga"); a = drift(T, .16, r, 0, 1); g = np.linspace(0, T, len(a)); pines = shape(noise(T, r, -2), lambda f, t: peak(f, 480 * 3.2 ** np.interp(t, g, a), .8) + .35 * peak(f, 2600 * 1.5 ** np.interp(t, g, a), .7), 4096) * (.25 + .75 * a ** 1.4)[:, None]; deep = wind(r, T, 90, 260, .13, 0)
    def snow(r): d = r.uniform(.9, 1.5); x = shape(noise(d, r, -2), lambda f, t: peak(f, 230 * np.exp(-t * 1.2), .8) + .22 * peak(f, 3600 * np.exp(-t * .8), .8), 1024) * (np.minimum(1, time(d) / .05) * np.exp(-time(d) / d * 4))[:, None]; return norm(x)
    def call(r): f = 1080; return np.concatenate([bird(r, [(0, .96), (.25, 1), (.8, .99), (1, .93)], .42, f, 0, .3), blank(.16), bird(r, [(0, .78), (.3, .80), (1, .74)], .62, f, 0, .3)])
    birds = blank(T); [put(birds, pan(low(call(r), 2600), w), t, v) for t, w, v in ((9.3, -.7, 0), (24.8, -.62, -2), (31.6, .8, -7))]; return loop(40, (pines, -25), (deep, -29), (sow(r, T, 5.5, snow, (-15, 0), .9), -32), (echo(birds, open_, 1.1, .25, False), -36))

@sound("place_undercity", "city", loud=-29, loop=True)
def undercity(r, k):
    """The bottom of the capital of Luna: water comes down from fifteen floors, neon buzzes, barrels burn, the poor stand close together. Behind a wall a tavern drums and laughs, and over all of it hums the city that never looks down."""
    T = 30 + OVER; lane = room(2.2, .5, .6, .02, "undercity"); beat = 30 / 48; out = blank(T); hits = [(0, 72, 0), (1.5, 72, -4), (2, 96, -2), (3, 72, -3), (3.5, 96, -6)]; skins = {f: [drum(r, f, .8, .4, .2, 1, .2) for _ in range(3)] for f in (72, 96)}
    for bar in range(int(T / beat / 4) + 1): [put(out, skins[f][int(r.integers(3))], (bar * 4 + b) * beat + r.uniform(0, .012), v + r.uniform(-1.5, 0)) for b, f, v in hits if r.random() < .93]
    guests = folk(r, T, 40, 8, .3) * .5 + sow(r, T, 1.7, lambda r: laugh(r, r.random() < .4, int(r.integers(4, 10))), (-9, 0), .4); tavern = bell(low(high(pan(out, .35), 70), 560, 2), 230, 5, 1.2) + .22 * low(pan(guests, .35), 700, 2)
    neon = sum(pan(high(pulse(100 * (1 + .001 * drift(T, 1, r)), .22 + .1 * i), 700) * np.where(drift(T, 5, r) > -.62, 1, .15) * (.7 + .3 * drift(T, 12, r)), w) for i, w in enumerate((-.7, .15, .8))); drips = sow(r, T, .17, lambda r: drop(r, r.uniform(420, 1600)), (-24, 0), .95) + sow(r, T, .4, lambda r: norm(band(noise(.05, r, -1), 900, 6000) * decay(.05, .03, .0006)[:, None]), (-24, -9), .95)
    return loop(30, (tavern, -29), (folk(r, T, 110, near=.45, low_=True), -25), (drips, -29), (low(neon, 5200), -37), (fire(r, T, .3), -33), (rill(r, T, 16, 700, .6), -35), (pan(hum(r, T, 36.7, (.5, 1, .6, .5, .25, .2, .12))) + .5 * rumble(r, T, 120, .7), -32), ir=lane, wet=.4)

@sound("place_towers", "city", loud=-33, loop=True)
def towers(r, k):
    """Between towers above the clouds: the wind is squeezed through the gaps, cables sing in it, and cars go by above, below and on this level. From the ground comes only a dull rumble."""
    T = 30 + OVER; gap = room(2.8, .35, .9, .05, "towers"); return loop(30, (gale(r, T, 170, 900, .3, .3), -26), (wire(r, T, [(146.8, 1), (220.4, .8), (293.2, .7), (440.9, .35), (587, .2)], 5), -36), (passing(r, T, 1.15, hover, (22, 160), (35, 75)), -27), (passing(r, T, 4.5, lambda r, d: hover(r, d, r.uniform(48, 70)), (60, 180), (20, 35), 45), -32), (rumble(r, T, 110, .6), -37), ir=gap, wet=.3)

@sound("place_opera", "city", loud=-33, loop=True)
def opera(r, k):
    """An opera at the far end of a great hall, heard from outside its doors: strings, a harp, two horns and a soprano who sings vowels, slow, in D flat major (3/4, 64 beats a minute, sixteen bars, then again)."""
    q = 60 / 64; bar = 3 * q; whole = 16 * bar; chords = [(37, 56, 61, 65), (36, 55, 60, 63), (46, 53, 61, 65), (42, 54, 58, 61), (41, 53, 56, 61), (39, 54, 58, 63), (44, 54, 58, 61), (44, 54, 60, 63), (46, 53, 58, 65), (45, 53, 60, 63), (44, 53, 58, 65), (42, 54, 61, 66), (42, 54, 57, 61), (44, 53, 56, 61), (44, 54, 60, 63), (37, 53, 56, 61)]
    aria = [(68, 2, "a"), (73, 1, "a"), (72, 2, "O"), (75, 1, "O"), (77, 3, "a"), (75, 1, "A"), (73, 1, "A"), (70, 1, "O"), (68, 2.4, "u"), (0, .6, "u"), (70, 1, "O"), (75, 1, "O"), (78, 1, "a"), (77, 2, "a"), (75, 1, "A"), (72, 2.3, "O"), (0, .7, "a"), (77, 2, "a"), (80, 1, "a"), (81, 2, "a"), (77, 1, "A"), (82, 3, "a"), (80, 1, "a"), (78, 1, "A"), (77, 1, "O"), (78, 2, "a"), (76, 1, "O"), (77, 3, "a"), (75, 2, "O"), (72, 1, "O"), (73, 2.4, "u"), (0, .6, "a")]
    out = blank(whole + 6); swell_ = lambda i: -4 + 5 * np.sin(np.pi * min(1, i / 11)) ** 2 if i < 13 else -3 - i % 13
    for i, c in enumerate(chords):
        for j, m in enumerate(c): put(out, pan(strings(r, hz(m), bar + .9, 6, .45, .85, .35, .005), (.55, .3, -.2, -.55)[j]), i * bar + r.uniform(0, .03), swell_(i) - (2, 6, 6, 5)[j])
        if i % 2 == 0 or i > 8: put(out, brass(r, hz(c[1]), bar * .95, 2, .3, .6, .12, True), i * bar + .05, swell_(i) - 13)
        for b in range(6): put(out, pan(pluck(r, hz((c[1], c[2], c[3], c[1] + 12, c[3], c[2])[b] + (12 if b else 0)), 1.8, .35, .1), .35), (i * 3 + b * .5) * q + r.uniform(0, .02), swell_(i) - 12 - 2 * (b % 2))
    lead = sing(r, [(m, d * q, v) for m, d, v in aria], 1.17, .55, .11, 4200, .05); put(out, bell(pan(lead, -.08), 3000, 5, 1.5), .06, 1.5); return wrap(gather(low(echo(out, room(4.6, .5, .95, .06, "opera"), .85, .30), 3400, 1), .75), whole)

# ---------------------------------------------------------------- stations, yards and moons

HULL = dict(t60=2.4, dark=.8, size=.6, before=.012, seed="hull")
def through(x, cut=900):
    """What comes through a hull of steel: no air carries it, only the plates, and they have tones of their own."""
    x = low(stereo(x), cut, 2); return bell(bell(bell(x, 155, 6, 3), 268, 7, 4), 490, 6, 4)
def deck(r, seconds, pitch=36.7):
    """What the floor of a station does all day: four machines of almost the same speed that beat against each other and change their load, heard through plates, and the air that they move."""
    out = blank(seconds)
    for q, v in ((1, 0), (1.0042, -2), (1.507, -5), (2.018, -7)): f = pitch * q * (1 + .0022 * drift(seconds, .35, r)); x = saw(f, r.random()) * .45 + .5 * partials(f, [.3, 1, .6, .8, .4, .5, .2, .25], seconds, r, .5); x = x * (1 + .5 * drift(seconds, .25, r)) + .35 * low(noise(seconds, r, -2, False), 420) * (1 + .5 * np.sin(phase(f))); out += pan(low(x, 520, 1), r.uniform(-.6, .6)) * float(db(v))
    return norm(bell(bell(high(out, 45, 1), 212, 5, 2.5), 366, 4, 3)) + norm(rumble(r, seconds, 140, .5), -14)
@sound("place_station", "city", loud=-33, loop=True)
def station(r, k):
    """A station in space: hum and vents, engines that one feels through the soles, now and then a long groan of the hull, scraps of radio from another room."""
    T = 30 + OVER; ir = room(**HULL); scraps = sow(r, T, 4.6, lambda r: norm(high(radio(stereo(anybody(r, r.uniform(.5, 1.5))), 420, 2700, 2.2, .12, r), 300)), (-15, 0), .8, .4); return loop(30, (deck(r, T), -27), (pipe_flow(r, T, 380, 950), -26.5), (sow(r, T, 6.0, lambda r: groan(r, r.uniform(2.2, 4.2), r.uniform(52, 96), 1100), (-10, 0), .7), -29), (through(motor(r, T, 9, 48, .1), 300), -31), (scraps, -35), ir=ir, wet=.5)
@sound("place_yards", "city", loud=-32, loop=True)
def yards(r, k):
    """A warship is built, and one stands inside another one: riveting, welding and blows on plates come through the hull, dull and with the tone of the steel."""
    T = 24 + OVER; ir = room(3.4, .75, .8, .015, "yards"); return loop(24, (through(sow(r, T, 1.5, lambda r: rivets(r, r.uniform(.4, 1.3), r.uniform(20, 28), r.uniform(230, 420)), (-14, 0)), 1500), -27), (through(sow(r, T, .62, lambda r: anvil(r, r.uniform(180, 520), 1.1, .2), (-18, 0)), 1900), -28), (through(sow(r, T, 1.4, lambda r: weld(r, r.uniform(.5, 1.8)), (-10, 0)), 1300), -33), (deck(r, T, 41.2), -34), (sow(r, T, 5.0, lambda r: groan(r, r.uniform(1.6, 3.0), r.uniform(70, 120), 1000), (-9, 0)), -32), (low(sow(r, T, 4.2, lambda r: servo(r, r.uniform(1.2, 2.4), r.uniform(70, 130), r.uniform(150, 260), .1), (-10, 0)), 800), -36), ir=ir, wet=.55)
@sound("place_cages", "city", loud=-30, loop=True)
def cages(r, k):
    """The city of cages in a hollow moon: thousands of poor people hang in a cave of metal and talk, chains run, ropes slide through hands, the bars creak whenever somebody moves."""
    T = 30 + OVER; ir = bell(room(4.4, .35, .95, .035, "cages"), 640, 4, 2); rope = lambda r: mix((cloth(r, 1.2, 500, 2600), -20), (creak(r, 1.2, 640, ((0, 60), (.5, 130), (1, 50)), .012, .2), -24)); near = sow(r, T, 1.2, lambda r: anybody(r, r.uniform(.4, 1.6)), (-16, -3), .95) + sow(r, T, 4.5, lambda r: laugh(r, r.random() < .5, int(r.integers(3, 7))), (-14, -5), .95)
    return loop(30, (folk(r, T, 200, near=.25, low_=True), -23), (near, -29), (sow(r, T, 1.3, lambda r: chain(r, r.uniform(.4, 1.6), int(r.integers(8, 40)), r.uniform(900, 1900)), (-20, 0)), -31), (sow(r, T, 1.6, lambda r: creak(r, r.uniform(.5, 1.4), r.uniform(300, 760), ((0, 28), (.4, 75), (1, 22)), .07, .6), (-16, 0)), -32), (sow(r, T, 2.0, rope, (-14, 0)), -32), (low(swell(engine(r, T, 41, .4, .1), r, .2, .1), 500), -34), ir=ir, wet=.75)
@sound("place_tanks", "city", loud=-36, loop=True)
def tanks(r, k):
    """Halls melted into ice: rows of tanks hum, cold gas creeps out of the valves, the ice works and cracks far inside."""
    T = 30 + OVER; ir = room(5.2, .25, .95, .04, "tanks"); cold = shape(noise(T, r, -1), lambda f, t: peak(f, 3100 + 700 * np.sin(t * .7) + 300 * np.sin(t * 1.9), .45)) * (.35 + .65 * drift(T, .4, r, 0, 1))[:, None]
    return loop(30, (deck(r, T, 49), -31), (cold, -33), (sow(r, T, 5.5, lambda r: steam(r, r.uniform(1.4, 3.0), 1500, 6000, .25), (-12, 0)), -35), (sow(r, T, 5.2, lambda r: ice(r, 1.4, r.uniform(1800, 3600), r.uniform(150, 380)), (-22, 0)), -33), (sow(r, T, 3.6, lambda r: creak(r, r.uniform(.8, 2.0), r.uniform(240, 520), ((0, 14), (.5, 40), (1, 9)), .05, .5), (-16, 0)), -32), (low(noise(T, r, -4), 600), -40), ir=ir, wet=.6)
@sound("place_airless", "city", loud=-37, loop=True)
def airless(r, k):
    """A moon without air. What there is comes up through the boots and the suit: motors as a hum, a crane that sets something down, and the small fan that keeps one alive."""
    T = 30 + OVER; crane = blank(T); t = .8
    while t < T: d = r.uniform(3.2, 5.5); f = r.uniform(58, 92) * curve([(0, .3), (.7, 1), (d * .6, 1.03), (d - .5, .97), (d, .4)], d, "smooth"); put(crane, pan((partials(f, [.5, 1, .5, .7, .3, .4, .2, .2], d, r, .4) + .4 * low(noise(d, r, -2, False), 600) * (1 + .6 * np.sin(phase(f * .25)))) * np.minimum(np.minimum(1, time(d) / .5), (d - time(d)) / .3).clip(0), r.uniform(-.5, .5)), t, r.uniform(-8, 0)); t += d + r.uniform(.3, 2.4)
    fan = shape(noise(T, r, -2), lambda f, t: peak(f, 430 + 40 * np.sin(t * .5), .5) + .3 * peak(f, 1150, .35)) * (.85 + .15 * drift(T, 1.3, r))[:, None]; thud = lambda r: low(drum(r, r.uniform(52, 74), 1.2, .2, .15, 1, .5), 420, 2); return loop(30, (low(deck(r, T, 43.7), 420, 2), -27), (through(motor(r, T, 11, 66, .1), 420), -33), (through(crane, 620), -29), (fan, -29.5), (sow(r, T, 4.8, thud, (-12, 0), .5), -34), (low(sow(r, T, 6.5, lambda r: groan(r, r.uniform(1.8, 3.4), r.uniform(60, 90), 420), (-8, 0), .5), 500), -35), ir=room(.7, .9, .1, .003, "suit"), wet=.3)

# ---------------------------------------------------------------- places of single cities

@sound("place_senate", "city", loud=-31, loop=True)
def senate(r, k):
    """Ten rings of marble benches around one speaker. He is in no hurry. Between his sentences the rows give a low sound of assent, robes move, and a staff comes down on the stone."""
    T = 24 + OVER; hall = room(3.6, .28, .85, .03, "senate"); man = blank(T); t = .2; i = 0; pitch, _, how = SPEAKERS["gold"]; assent, staff, gaps = blank(T), blank(T), []
    while t < T - .5: d = r.uniform(1.5, 2.9); x = phrase(r, d, pitch * r.uniform(.94, 1.04), **dict(how, end=(-1, -5)[i % 2])); put(man, pan(x, -.05), t, r.uniform(-2, 0)); t += len(x) / SR + (r.uniform(.3, .6) if i % 2 == 0 else r.uniform(1.0, 1.7)); gaps += [t] if i % 2 else []; i += 1
    def mm(r): d = r.uniform(.3, .65); f = r.uniform(86, 128); return fade(speak(r, [("h", .8), (str(r.choice(["M", "M", "O"])), d)], curve([(0, f * 1.08), (d * .4, f * 1.12), (d + .1, f * .8)], d + .2, "smooth"), r.uniform(.92, 1.02), .15, .15, .6, 1500), .06, .15)
    pool = [mm(r) for _ in range(16)]
    for j, g in enumerate(gaps): [put(assent, pan(pool[int(q)], r.uniform(-.95, .95)), max(0, g - 1.1 + r.normal(0, .22)), r.uniform(-14, 0) - (0, 6, 2)[j % 3]) for q in r.integers(0, 16, 34)]
    for g in gaps[1::2]: put(staff, struck([(118, .16, 1), (262, .09, .8), (540, .05, .6), (1240, .03, .5), (2600, .015, .4)], .3, r, .0006) + .5 * band(noise(.3, r, -1), 600, 5000) * decay(.3, .03, .0005)[:, None], g - .25, r.uniform(-3, 0))
    return ring(gather(echo(mix((man, -24), (assent, -30), (staff, -33), (sow(r, T, 1.5, lambda r: cloth(r, r.uniform(.5, 1.3), 700, 3400), (-14, 0)), -38), (low(noise(T, r, -4), 700), -42)), hall, .85, .45, False)), 24, OVER)
@sound("place_roof", "city", loud=-37, loop=True)
def roof(r, k):
    """A frozen lake on the roof of a tower, two kilometers up: a thin wind without weight, and the ice that sings to itself."""
    T = 40 + OVER; sky = room(4.8, .45, 1.0, .07, "roof"); thin = shape(noise(T, r, -1.5), lambda f, t: 1 / (1 + (480 / np.maximum(f, 20)) ** 2.5) / (1 + (f / 5200) ** 2)) * .15; w = high(gale(r, T, 480, 1900, .2, .7), 300, 1); return loop(40, (w + thin, -26), (sow(r, T, 5.2, lambda r: ice(r, 2.2, r.uniform(1500, 3200), r.uniform(130, 300)), (-16, 0), .9, .7, .3), -29), (sow(r, T, 7.0, lambda r: creak(r, r.uniform(1.0, 2.2), r.uniform(300, 560), ((0, 8), (.6, 26), (1, 6)), .08, .5), (-14, 0)), -36), (wire(r, T, [(587.3, 1), (880, .7), (1174.7, .4)], 1.4, 3), -37), ir=sky, wet=.6)
@sound("place_furnaces", "city", loud=-27, loop=True)
def furnaces(r, k):
    """Nine blast furnaces pour slag into a black lake: a roar that beats in the chest, thick metal that runs, water that explodes into steam, and every three seconds a hammer as large as a house."""
    T = 24 + OVER; ir = room(2.8, .55, .9, .03, "furnaces"); beat = blank(T); roar = shape(noise(T, r, -3), lambda f, t: peak(f, 110, .7) + .9 * peak(f, 260, .5) + .5 * peak(f, 720, .7) + .16 * peak(f, 2400, .8)) * (.62 + .38 * drift(T, 9, r))[:, None] * (.7 + .3 * drift(T, .4, r))[:, None]
    for i in range(int(T / 3) + 1): t = i * 3 + r.uniform(0, .03); put(beat, drum(r, 47, 1.6, .5, .5, 1, .8), t, 0); put(beat, metal(r, 96, 1.8, 26, .45, .1, .4, .001), t + .004, -5); put(beat, band(noise(.25, r, -1), 500, 5000) * decay(.25, .12, .001)[:, None] * 3, t, -4); put(beat, low(groan(r, .7, 80), 700), t + 1.7, -20)
    melt = sow(r, T, .07, lambda r: drop(r, r.uniform(110, 420)), (-18, 0), .8, .2) + .4 * crackle(r, T, 40, 2100, .0025); return loop(24, (drive(norm(roar, -2), 1.6), -21), (melt, -27), (sow(r, T, 1.5, lambda r: steam(r, r.uniform(1.0, 3.2), 900, 7500, .03), (-14, 0)), -25), (beat, -25), (motor(r, T, 7, 52, .1), -33), ir=ir, wet=.4)
def walls(x, *ways):
    """The answer of the walls of a pit or a canyon: ways are (seconds, side, loudness)."""
    out = stereo(x).copy()
    for d, side, v in ways: put(out, pan(low(high(stereo(x), 180, 1), 2600, 1).mean(1), side), d, v)
    return out
def smiths(r, seconds, count=3, pitch=(260, 600), every=.72, dull=.35):
    """Men with hammers: each has his own steel and his own pace, strikes a few times, and rests."""
    out = blank(seconds)
    for _ in range(count):
        blow = anvil(r, r.uniform(*pitch), .8, dull); blows = [blow, speed(blow, .985), speed(blow, 1.012)]; where, dist, d, t = r.uniform(-.9, .9), r.uniform(-12, 0), every * r.uniform(.8, 1.25), r.uniform(-1, 3)
        while t < seconds:
            for i in range(int(r.integers(3, 10))): put(out, pan(low(blows[int(r.integers(3))], 9000 * 10 ** (dist / 20), 1), where), t, dist + r.uniform(-5, 0) + (-9 if i % 3 == 2 else 0)); t += d * r.uniform(.95, 1.05)
            t += r.uniform(.8, 4)
    return out
@sound("place_pit", "city", loud=-29, loop=True)
def pit(r, k):
    """An open mine 285 meters deep: haulers labor up the spiral road, a rig hammers into the rock, stones come down, and every sound returns from the walls."""
    T = 24 + OVER; hit = struck([(210, .05, 1), (460, .04, .9), (980, .03, .7), (1900, .02, .5), (3300, .012, .35)], .07, r, .0004, .3) + band(noise(.07, r, -1), 500, 6000) * decay(.07, .03, .0005)[:, None] * 1.6; rig = jerks(r, T, [(0, 15), (.5, 16.5), (1, 15)], hit, .05) * np.clip(4 * drift(T, .35, r) + 1.6, 0, 1)[:, None]
    haul = sum(pan(motor(r, T, f, p, .3, 1 + .16 * drift(T, .25, r)), w) * float(db(v)) for f, p, w, v in ((14, 72, -.6, 0), (18, 88, .5, -2), (11, 60, .05, -1))); fall = sow(r, T, 2.6, lambda r: norm(rubble(r, r.uniform(1.2, 2.6), 34, r.uniform(500, 1100))), (-14, -4))
    return ring(gather(echo(walls(mix((haul, -25), (rig, -23.5), (low(drive(norm(fall, -1), 3), 5200, 1), -26), (wind(r, T, 240, 800, .25, 0), -31), (sow(r, T, 7, lambda r: steam(r, 1.1), (-8, 0)), -35)), (.31, -.7, -7), (.52, .6, -10), (.86, -.2, -15)), room(3.0, .6, 1.0, .06, "pit"), .3, tail=False)), 24, OVER)
@sound("place_slips", "city", loud=-31, loop=True)
def slips(r, k):
    """Slipways by a rough northern sea: hammers on steel hulls, arcs that spit, gulls, and the surf against the stones."""
    T = 24 + OVER; shore = room(1.9, .6, .8, .03, "slips"); return loop(24, (surf(r, T, 6.5, 1.3), -26), (smiths(r, T, 5, (210, 560), .7, .15), -26), (sow(r, T, 2.4, lambda r: weld(r, r.uniform(.8, 2.4)), (-12, 0)), -33), (sow(r, T, 3.6, lambda r: rivets(r, r.uniform(.4, 1.0), 23, r.uniform(240, 380)), (-14, -4)), -32), (sow(r, T, 3.4, gull, (-18, 0), .95, .4), -32), (wind(r, T, 210, 760, .25, .05), -30), ir=shore, wet=.4)
@sound("place_pumps", "city", loud=-30, loop=True)
def pumps(r, k):
    """A mine in a hole in the sea lives by its pumps: two pistons as high as houses, one stroke in one and a half seconds, and the water that keeps falling down the wall of the shaft all the same."""
    T = 24 + OVER; shaft = room(3.4, .55, .95, .035, "pumps"); out = blank(T)
    def stroke(r, f): x = blank(1.5); d = .62; put(x, norm(shape(noise(d, r, -2), lambda q, t: peak(q, 190 + 620 * t / d, .5)) * (np.hanning(n(d)) ** .8)[:, None]), 0, -9); put(x, struck([(f * 7.3, .05, 1), (f * 13.1, .03, .6), (f * 21, .02, .4)], .1, r, .0006), .6, -10); put(x, drum(r, f, .8, .35, .3, 1, .4), .63, 0); put(x, struck([(f * 2.6, .3, 1), (f * 4.1, .2, .6), (f * 6.7, .12, .35)], .5, r, .002, .3), .635, -7); put(x, norm(shape(noise(.7, r, -2), lambda q, t: peak(q, 1100 * np.exp(-t * 2.2), .8)) * decay(.7, .6, .04)[:, None]), .66, -11); return x
    a, b = [stroke(r, 56) for _ in range(4)], [stroke(r, 68) for _ in range(4)]
    for i in range(int(T / 1.5) + 1): put(out, pan(a[int(r.integers(4))].mean(1), -.4), i * 1.5 + r.uniform(0, .012), r.uniform(-1, 0)); put(out, pan(b[int(r.integers(4))].mean(1), .45), i * 1.5 + .79 + r.uniform(0, .012), -4 + r.uniform(-1, 0))
    return loop(24, (out, -22.5), (pour(r, T, 260, 4200), -27), (sow(r, T, .1, lambda r: drop(r, r.uniform(260, 1100)), (-22, 0), .95, .4, 0), -30), (sow(r, T, 6, lambda r: groan(r, 2.2, 74), (-8, 0)), -35), (low(noise(T, r, -4), 300), -36), ir=shaft, wet=.45)
@sound("place_torches", "city", loud=-32, loop=True)
def torches(r, k):
    """Torches of burning gas, 150 meters high, under a black sky: the flame tears and folds, its pipes hum, a valve lets go. Nobody is there."""
    T = 24 + OVER; ir = room(3.2, .65, 1.0, .06, "torches"); out = blank(T)
    for where, f, v in ((-.55, 95, 0), (.6, 120, -4)): e = np.abs(drift(T, 13, r)) ** .7 * .6 + .25 + .3 * drift(T, 1.1, r, 0, 1); g = np.linspace(0, T, 3000); w = np.interp(g, time(T), e); x = shape(noise(T, r, -2.5), lambda q, t: peak(q, f * (1 + .5 * np.interp(t, g, w)), .8) + .95 * np.interp(t, g, w) * peak(q, f * 5.5 * (.6 + .8 * np.interp(t, g, w)), .8) + .4 * np.interp(t, g, w) ** 2 * peak(q, 2300, .8), 1024) * e[:, None]; put(out, pan(x.mean(1), where) + width(x, .5) * .5, 0, v)
    return loop(24, (drive(norm(out, -2), 1.5), -22), (wire(r, T, [(98, 1), (146.8, .8), (196.5, .5), (294, .3)], 3, 1), -31), (pipe_flow(r, T, 420, 800), -33), (sow(r, T, 4.6, lambda r: steam(r, r.uniform(.8, 2.4), 1200, 6500, .05), (-12, 0)), -32), (sow(r, T, 7, lambda r: anvil(r, r.uniform(200, 380), 1.0, .2), (-14, -4)), -38), ir=ir, wet=.4)

GARDEN = dict(t60=1.7, dark=.35, size=.5, before=.016, seed="garden")
@sound("place_wheat", "city", loud=-34, loop=True)
def wheat(r, k):
    """Wheat to the horizon: every gust runs through it from left to right as through water, a wind pump turns and creaks, somewhere a harvester works."""
    T = 30 + OVER; out = blank(T); t = -3.0; turn = blank(T)
    while t < T: d = r.uniform(4.5, 8.5); u = np.linspace(-1, 1, n(d)); x = shape(noise(d, r, -.5, False), lambda f, q: peak(f, 1900 + 2300 * np.sin(np.pi * q / d), .75) + .2 * peak(f, 620, .7), 1024) * np.hanning(n(d)) ** 1.3; put(out, pan(x * (1 + .35 * drift(d, 17, r)), u * .95), t, r.uniform(-9, 0)); t += d * r.uniform(.3, .6)
    ears = sow(r, T, .012, lambda r: band(noise(.012, r, 0), 2200, 9000) * decay(.012, .006, .0004)[:, None], (-22, -8), .95, .3, 0, 12) * drift(T, .4, r, .15, 1)[:, None]; wheel = [creak(r, .9, 480, ((0, 26), (.4, 60), (1, 20)), .06, .5) for _ in range(4)]; knock = struck([(170, .09, 1), (395, .06, .6), (930, .03, .3)], .2, r, .001)
    for i in range(int(T / 2.5) + 1): put(turn, pan(wheel[int(r.integers(4))], .45), i * 2.5 + r.uniform(0, .1), r.uniform(-6, 0)); put(turn, pan(knock, .45), i * 2.5 + 1.3 + r.uniform(0, .05), -8)
    return loop(30, (out, -25), (ears, -33), (wind(r, T, 170, 520, .2, 0), -31), (low(turn, 3600, 1), -36), (high(low(pan(motor(r, T, 12, 74, .35, 1 + .08 * drift(T, .3, r)), -.55), 620, 1), 130, 2) * drift(T, .22, r, .1, 1)[:, None], -37), ir=room(1.6, .9, .9, .05, "field"), wet=.15)
@sound("place_grass", "city", loud=-35, loop=True)
def grass(r, k):
    """Dry grass and heat: a rustle that hardly moves, crickets near and far, one bird a long way off."""
    T = 30 + OVER; a = drift(T, .22, r, 0, 1); g = np.linspace(0, T, len(a)); dry = shape(noise(T, r, -1), lambda f, t: peak(f, 1500 * 2.1 ** np.interp(t, g, a), .8) + .3 * peak(f, 5200, .6), 2048) * ((.2 + .8 * a ** 1.5) * (1 + .3 * drift(T, 15, r)))[:, None]; choir_ = blank(T)
    for i in range(11): d = r.uniform(0, 1); put(choir_, pan(low(cricket(r, T, r.uniform(3300, 5200)), 7000 - 4500 * d, 1), r.uniform(-.95, .95)), 0, -17 * d)
    calls = echo(sow(r, T, 7.5, lambda r: song(r, 2300, int(r.integers(2, 5))), (-10, 0), .9), room(2.6, .8, 1.0, .08, "taiga"), .9, .35, False); return loop(30, (dry, -26), (choir_, -31), (wind(r, T, 130, 420, .2, 0), -31), (low(calls, 4200, 1), -36))
@sound("place_cascades", "city", loud=-33, loop=True)
def cascades(r, k):
    """Water runs down seven terraces of marble from pool to pool: a broad fall far back, thinner ones to the left and the right, drops close by, birds in the garden."""
    T = 30 + OVER; out = blank(T)
    for where, a, b, v in ((-.75, 380, 2400, -1), (.7, 700, 5200, -3), (.05, 160, 1300, 0), (-.3, 1500, 7000, -10)): put(out, pan(pour(r, T, a, b).mean(1), where), 0, v)
    return loop(30, (out, -26), (rill(r, T, 60, 850, .1), -30), (sow(r, T, 2.6, lambda r: song(r, r.uniform(2100, 3700), int(r.integers(2, 6))), (-16, 0), .95, .6, .4, 14), -36), ir=room(**GARDEN), wet=.35)
@sound("place_atoll", "city", loud=-36, loop=True)
def atoll(r, k):
    """A ring of white sand: palm leaves clatter softly, a line slaps against a mast, somebody laughs, glasses touch, small waves come and go."""
    T = 30 + OVER; a = drift(T, .3, r, 0, 1); palm = sow(r, T, .03, lambda r: band(noise(.03, r, -1), 1400, 7000) * decay(.03, .014, .001)[:, None], (-22, 0), .95, .3, 0, 14) * (.15 + .85 * a ** 1.6)[:, None] + .5 * norm(shape(noise(T, r, -1.5), lambda f, t: peak(f, 2300, .9))) * (.05 + .3 * a ** 1.6)[:, None]
    mast = lambda r: mix((struck([(1320, .16, 1), (2110, .1, .5), (3370, .06, .3)], .3, r, .0006), -24), (cloth(r, .5, 220, 1300), -21)); guests = sow(r, T, 3.6, lambda r: laugh(r, r.random() < .6, int(r.integers(3, 7))), (-12, 0), .8) + sow(r, T, 1.5, lambda r: anybody(r, r.uniform(.5, 1.4)), (-16, -6), .8); return loop(30, (palm, -28), (low(surf(r, T, 4.2, .6), 3600, 1), -28), (low(guests, 3000, 1), -33), (sow(r, T, 3.2, lambda r: glass(r, r.uniform(2300, 3300), .6, .4), (-14, 0), .7), -39), (sow(r, T, 2.7, mast, (-12, 0), .8), -36), (wind(r, T, 160, 460, .25, 0), -34), ir=room(1.2, .7, .6, .02, "atoll"), wet=.28)
@sound("place_dome", "city", loud=-34, loop=True)
def dome(r, k):
    """A golden city under a dome of glass: no wind, only the breath of great fans, fountains, voices that have no walls to go to, and a rib of the dome that ticks in the heat."""
    T = 30 + OVER; ir = room(5.5, .35, 1.0, .08, "dome"); g = np.linspace(0, T, 6000)
    def fan(turn, f): p = phase(turn * (1 + .05 * drift(T, .3, r))); w = (.5 + .5 * np.sin(p + .7 * np.sin(p))) ** 1.6; v = np.interp(g, time(T), w); return shape(noise(T, r, -2.5), lambda q, t: peak(q, f * (1 + .7 * np.interp(t, g, v)), .7), 2048) * (.35 + .65 * w)[:, None]
    fans = width(fan(1.15, 190), .7) + width(fan(.83, 150), .7) * .8; rib = lambda r: struck([(1650, .05, 1), (2740, .035, .8), (4100, .02, .5), (620, .06, .4)], .1, r, .0004); return loop(30, (fans, -26.5), (pour(r, T, 420, 4200) + rill(r, T, 45, 900, 0) * .5, -30), (folk(r, T, 90, near=.2), -33), (sow(r, T, 2.2, lambda r: anybody(r, r.uniform(.5, 1.6)), (-14, 0), .95), -30.5), (sow(r, T, 3.4, rib, (-14, 0), .95), -39), (pipe_flow(r, T, 420, 700), -33), (sow(r, T, .6, lambda r: boot(r, .9, .3), (-18, 0)), -35), ir=ir, wet=.5)
@sound("place_mirrors", "city", loud=-34, loop=True)
def mirrors(r, k):
    """A tower of the sun over ten thousand mirrors: dry wind, a high tone that the light itself seems to make, and a conveyor that clatters and never arrives."""
    T = 30 + OVER; belt, t = blank(T), 0.0; rolls = [struck([(f, .035, 1), (f * 1.83, .025, .7), (f * 3.1, .015, .5)], .06, r, .0004) + .6 * band(noise(.06, r, -1), 700, 4200) * decay(.06, .02, .0005)[:, None] for f in r.uniform(420, 900, 9)]
    while t < T: put(belt, pan(rolls[int(r.integers(9))].mean(1), .5), t, r.uniform(-9, 0)); t += .105 * r.uniform(.8, 1.2) if r.random() < .75 else .21 * r.uniform(.8, 1.3)
    belt = belt * drift(T, .8, r, .45, 1)[:, None] + .1 * norm(band(noise(T, r, -3), 120, 900)); glow = wire(r, T, [(1174.7, 1), (1177.9, .7), (1760, .55), (880, .5), (2349.3, .16)], .7, .7); return loop(30, (gale(r, T, 380, 2300, .24, .15, -1.5), -27), (glow, -34), (belt, -32), (hum(r, T, 98, (.5, 1, .4, .3, .2, .1))[:, None] * np.ones((1, 2)), -43), ir=room(2.2, .5, .9, .05, "mirrors"), wet=.3)
@sound("place_geyser", "city", loud=-34, loop=True)
def geyser(r, k):
    """Fountains of ice behind the harbor, higher than any tower. Each one coughs a few times, stands up with a roar and sinks again, and a while later its fine ice comes down on the roofs."""
    T = 30 + OVER; ir = room(4.2, .6, 1.0, .09, "geyser"); jets, rain = blank(T), blank(T); t = -4.0; i = 0
    def jet(r, d, f): e = curve([(0, .1), (d * .12, .35), (d * .3, 1), (d * .6, .8), (d, 0)], d, "smooth"); g = np.linspace(0, d, 3000); v = np.interp(g, time(d), e); cough = 1 - (1 - drift(d, 5, r, 0, 1).clip(.05, 1) ** 2) * (1 - e) ** 2; return norm(shape(noise(d, r, -2), lambda q, t: peak(q, f * (1 + .9 * np.interp(t, g, v)), .8) + .45 * np.interp(t, g, v) * peak(q, f * 4.2, .8), 2048) * (e * cough * (1 + .35 * drift(d, 11, r)))[:, None], -3)
    grain = lambda r: struck([(f := r.uniform(900, 4200), r.uniform(.006, .02), 1), (f * r.uniform(1.4, 1.9), .008, .6)], .05, r, .0004) + .6 * band(noise(.05, r, 0), 1500, 7000) * decay(.05, .006, .0004)[:, None]; hail = sow(r, T, .011, grain, (-24, -2), .95, .3, 0, 24)
    while t < T: d = r.uniform(8, 13); v = r.uniform(-7, 0); put(jets, pan(jet(r, d, r.uniform(150, 290)), (-.6, .5, -.1, .75)[i % 4]), t, v); put(rain, (np.hanning(n(d)) ** 1.3)[:, None] * [[1, 1]], t + d * .45, v); t += d * r.uniform(.45, .75); i += 1
    return loop(30, (jets, -25), (hail * (.12 + rain) * (1 + .3 * drift(T, 6, r))[:, None], -35), (rumble(r, T, 120, .7), -35), (gale(r, T, 240, 800, .25, .1), -34), (sow(r, T, 6.5, lambda r: ice(r, 1.6, 2200, 160), (-14, 0)), -34), ir=ir, wet=.4, top=6500)
@sound("place_volcano", "city", loud=-34, loop=True)
def volcano(r, k):
    """A volcano on the horizon. The ground has the deep part of it; the ear gets the rolling above that: slow thunder without a beginning, which tumbles over itself, and now and then the dull cough of the crater."""
    T = 30 + OVER; ir = room(5.5, .75, 1.0, .1, "volcano"); a = .35 + .65 * drift(T, .35, r, 0, 1) ** 1.5
    def roll(r): d = r.uniform(1.8, 4.2); f = r.uniform(210, 380); return norm(shape(noise(d, r, -2), lambda q, t: peak(q, f * np.exp(-t * .28), .7) + .4 * peak(q, f * 2.6 * np.exp(-t * .5), .6), 2048) * (np.hanning(n(d)) ** 1.2 * (.45 + .55 * drift(d, 7, r, -1, 1)).clip(.03) ** 1.4)[:, None])
    def cough(r): d = 2.4; return norm(drive(norm(shape(noise(d, r, -2.5), lambda q, t: peak(q, 95 + 240 * np.exp(-t * 3), .8), 1024) * (np.minimum(1, time(d) / .06) * np.exp(-time(d) * 2.2) * (1 + .5 * drift(d, 16, r)))[:, None], -2), 2.2))
    return loop(30, (rumble(r, T, 66, .9, .3) * a[:, None], -30), (sow(r, T, .75, roll, (-15, 0), .85, .5), -24), (sow(r, T, 5.5, cough, (-10, 0), .6, .5), -29), (band(noise(T, r, -2.5), 180, 620) * (a * (1 + .5 * drift(T, 6, r)))[:, None], -30), (gale(r, T, 200, 620, .2, 0), -36), ir=ir, wet=.45, top=1900)
@sound("place_forest", "city", loud=-34, loop=True)
def forest(r, k):
    """A strange forest by a warm sea: something knocks on hollow wood and is answered, something else gives a long soft call, and it drips from every leaf."""
    T = 40 + OVER; ir = room(2.4, .7, .8, .03, "forest")
    def knocks(r): f = r.uniform(270, 520); x = blank(1.6); t = 0; [(put(x, struck([(f * q * (1 + .035 * i), d, a) for q, d, a in ((1, .09, 1), (2.02, .05, .3), (2.74, .03, .4), (4.6, .015, .25))], .14, r, .0012), t := t + r.uniform(.09, .2) * (1 - .07 * i), -1.2 * abs(i - 2))) for i in range(int(r.integers(3, 8)))]; return trim(x)
    def coo(r): d = r.uniform(.7, 1.3); f = r.uniform(300, 420) * curve([(0, .86), (d * .25, 1.05), (d * .7, 1), (d, .8)], d, "smooth") * (1 + .012 * np.sin(phase(np.full(n(d), 7.0)))); return norm((np.sin(phase(f)) + .22 * np.sin(phase(f * 2)) + .08 * np.sin(phase(f * 3)) + .4 * band(noise(d, r, 0, False), 280, 900)) * np.hanning(n(d)) ** .7)
    leaf = lambda r: struck([(f := r.uniform(500, 1700), .018, 1), (f * 2.3, .01, .5)], .04, r, .0008) + .5 * band(noise(.04, r, -1), 900, 5200) * decay(.04, .015, .0008)[:, None]
    return loop(40, (sow(r, T, 2.1, knocks, (-20, 0), .95), -29), (sow(r, T, 6.0, coo, (-14, 0), .9), -35), (sow(r, T, .16, leaf, (-26, 0), .95, .5, .1), -33), (sow(r, T, .9, lambda r: drop(r), (-20, 0)), -36), (low(surf(r, T, 8.0, .9), 1900, 1), -29), (shape(noise(T, r, -2), lambda f, t: peak(f, 1700 + 500 * np.sin(t * .5), .9)) * drift(T, .3, r, .3, 1)[:, None], -35), ir=ir, wet=.5)
@sound("place_haze", "city", loud=-34, loop=True)
def haze(r, k):
    """A harbor in amber haze so thick that it swallows sound: oily water that slaps slowly, lamps that buzz, a foghorn, and after a while another one that answers from farther out."""
    T = 30 + OVER; ir = room(3.6, .95, 1.0, .07, "haze"); horns = blank(T)
    def horn(f, d): e = np.minimum(np.minimum(1, time(d) / .22), (d - time(d)) / .45).clip(0); g = f * (.94 + .06 * np.minimum(1, time(d) / .3)) * (1 - .05 * (1 - np.minimum(1, (d - time(d)) / .35))) * (1 + .003 * drift(d, 3, r)); x = drive(saw(g) + .8 * saw(g * 1.4983) + .4 * low(noise(d, r, -2, False), 700) * (1 + .6 * np.sin(phase(g))), 2.0); return bell(bell(high(low(x, 900, 1), 200, 3), 310, 8, 1.2), 640, 7, 1.6) * e ** 1.3
    put(horns, pan(horn(73.4, 2.6), -.5), 5.2, 0); put(horns, pan(low(horn(87.3, 3.0), 560, 1), .65), 19.4, -2.5); slap = lambda r: mix((cloth(r, r.uniform(.5, 1.1), 170, 800), -20), (sow(r, .8, .12, lambda r: drop(r, r.uniform(160, 420)), (-14, 0), 0), -24))
    lamps = sum(pan(low(high(pulse(100 * (1 + .0008 * drift(T, 1, r)), .3), 300), 1700) * (.75 + .25 * drift(T, 7, r)), w) for w in (-.7, .5)); return loop(30, (pipe_flow(r, T, 130, 300, -3), -29), (sow(r, T, 1.1, slap, (-9, 0), .95), -29), (echo(horns, ir, .7, .6, False), -26.5), (lamps, -38), (sow(r, T, 6.5, lambda r: chain(r, .9, 12, 900), (-10, 0)), -39), (sow(r, T, 5, lambda r: creak(r, 1.5, 260, ((0, 12), (.5, 34), (1, 10)), .05, .3), (-10, 0)), -36), ir=ir, wet=.35, top=2300)
@sound("place_peaks", "city", loud=-34, loop=True)
def peaks(r, k):
    """A city of glass on seven peaks: cold wind, the cables of the cabins sing in it, the crowns of glass whistle softly, a tram rushes under a bridge."""
    T = 30 + OVER; return loop(30, (gale(r, T, 230, 1400, .32, .4), -26), (wire(r, T, [(110, .8), (146.8, 1), (174.6, .6), (220, .7), (293.7, .6), (440, .5)], 6, 1.8), -35), (wire(r, T, [(1174.7, .8), (1396.9, 1), (1760, .7), (2093, .35)], 5, 2.6), -38), (passing(r, T, 8.0, lambda r, d: hover(r, d, r.uniform(85, 125)), (45, 120), (30, 45), 40), -34), (band(noise(T, r, -1), 1500, 6500, 1) * (drift(T, .3, r, 0, 1) ** 3 * (1 + .3 * drift(T, 12, r)))[:, None], -38), ir=room(3.4, .3, 1.0, .08, "peaks"), wet=.35)
@sound("place_canyon", "city", loud=-33, loop=True)
def canyon(r, k):
    """The capital of Mars fills a canyon from wall to wall: a broad rich murmur, much traffic in the air, a river below, and the walls that give everything back a moment later."""
    T = 30 + OVER; near = mix((folk(r, T, 160, near=.3), -28.5), (sow(r, T, 1.3, lambda r: anybody(r, r.uniform(.5, 1.6)), (-16, 0), .95, .6, .4, 16), -28.5), (passing(r, T, 1.7, hover, (15, 120), (30, 65)), -26), (sow(r, T, .42, lambda r: boot(r, .7, .6), (-18, 0), .95), -35), (sow(r, T, 1.4, lambda r: anvil(r, r.uniform(300, 700), .8, .5, .2), (-20, -4)), -38), (sow(r, T, 2.2, lambda r: shout(r, r.uniform(.25, .7), r.random() < .4), (-18, -4)), -38), (rill(r, T, 30, 700, .8), -33), (norm(pan(hum(r, T, 55, (.4, 1, .6, .4, .3, .2, .1)))) + rumble(r, T, 150, .8), -36)); return ring(gather(echo(walls(near, (.46, .8, -5), (.71, -.8, -7), (1.18, .4, -12)), room(4.2, .55, 1.0, .09, "canyon"), .45, tail=False)), 30, OVER)
@sound("place_camp", "city", loud=-32, loop=True)
def camp(r, k):
    """A camp of the legions: three squares drill at three paces, orders fly over them and come back from the hills, metal knocks on metal, a dry wind."""
    T = 24 + OVER; drill_ = pan(ranks(r, T, 24 / 48, 60, .020, .6), -.6) + pan(low(ranks(r, T, 24 / 43, 60, .026, .5), 3200, 1), .65) * .6 + pan(low(ranks(r, T, 24 / 39, 80, .03, .4), 1700, 1), .05) * .4 + ranks(r, T, 24 / 48, 24, .03, .6) * .35; hey = lambda r: phrase(r, r.uniform(.3, .75), r.uniform(150, 205), 4.0, 5, -4, breath=.12, rough=.5, press=.40, bright=5200, size=.97, nose=.15, slur=.8)
    calls = walls(sow(r, T, 2.0, hey, (-14, 0), .8), (.38, .6, -8), (.74, -.5, -13)); return loop(24, (high(drill_, 140, 1), -26), (calls, -28), (sow(r, T, 1.3, lambda r: clash(r, r.uniform(900, 1500), .5, .5, .1), (-20, -4)), -38), (gale(r, T, 240, 1100, .3, .1), -29), (rumble(r, T, 140, .7), -38), ir=room(2.4, .7, 1.0, .06, "camp"), wet=.35)
@sound("place_tribe", "city", loud=-34, loop=True)
def tribe(r, k):
    """Polar night: bowls of fire flap in the wind, beyond them the dark; drums, slow and very far away, and once a horn as deep as a ship."""
    T = 30 + OVER; ir = room(5.0, .8, 1.0, .1, "tribe"); beat = blank(T); skins = [drum(r, 66, 1.1, .7, .3, 1, .5) for _ in range(4)]
    for i in range(int(T / 3.75) + 1): [put(beat, pan(skins[int(r.integers(4))], .3), i * 3.75 + b + r.uniform(0, .03), v + r.uniform(-2, 0)) for b, v in ((0, 0), (.62, -6), (1.875, -2))]
    d = 4.2; f = 73.4 * curve([(0, .93), (.5, 1), (3.4, 1), (d, .94)], d, "smooth"); call = blank(T); put(call, pan(mix((brass(r, f, d, 3, .7, 1.1, .4), -20), (band(noise(d, r, -2), 200, 900) * np.hanning(n(d))[:, None], -40)), -.35), 13.1); a = drift(T, 1.1, r); flames = fire(r, T, .45) * (.55 + .45 * np.abs(a))[:, None] + .5 * norm(shape(noise(T, r, -3), lambda q, t: peak(q, 310, .7))) * (np.maximum(0, drift(T, 7, r)) ** 1.5)[:, None]
    return loop(30, (gale(r, T, 170, 900, .22, .35), -27), (flames, -29), (low(clear(beat, ir, .7, .8, False), 1500, 1), -30), (bell(high(echo(call, ir, .5, .6, False), 95, 1), 340, 9, .9), -24.5), ir=ir, wet=.12)
@sound("place_radio", "city", loud=-35, loop=True)
def radio_(r, k):
    """Ships wait at a relay: a voice, a click, another voice, a row of dull signals, and the empty band between them that breathes."""
    T = 24 + OVER; small = room(.6, .8, .12, .004, "relay"); men = sow(r, T, 1.9, lambda r: norm(high(radio(stereo(anybody(r, r.uniform(.5, 1.9))), 380, 2900, 2.6, .10, r), 260)), (-9, 0), .7, .4, .6, 15); band_ = band(noise(T, r, -1), 420, 3000) * (.3 + .7 * drift(T, 1.4, r, 0, 1) ** 2)[:, None]
    def row(r): f = float(r.choice([293.7, 349.2, 440, 587.3])); x = blank(1.4); [put(x, fade(low(pulse(np.full(n(d := float(r.choice([.045, .09]))), f), .4) + .3 * noise(d, r, -1, False), 1500, 2), .006, .012), .11 * i, r.uniform(-4, 0)) for i in range(int(r.integers(4, 12))) if r.random() < .8]; return trim(x)
    click = lambda r: struck([(r.uniform(700, 1500), .02, 1), (2600, .01, .6), (310, .03, .6)], .06, r, .0004); return loop(24, (squeeze(men, -14, 3), -28.5), (band_, -32), (radio(sow(r, T, 3.1, row, (-12, 0), .6), 300, 2300, 1.4), -37), (sow(r, T, .8, click, (-16, 0), .8), -36), (deck(r, T, 49), -39), ir=small, wet=.35)

# ---------------------------------------------------------------- single events of single places

@sound("place_launch", "city", loud=-20)
def launch(r, k):
    """A freighter leaves its pad. Two horns warn the plain (0 to 2). At 4 the engines light: a blow that comes over the grass and does not end, a rumble with cracks in it like tearing cloth, which climbs, thins out and is gone at 38."""
    T = 41.0; plain = room(6.0, .8, 1.0, .13, "plain"); out = blank(T); d = 2.0
    for f, w in ((146.8, -.3), (155.6, -.24), (293.7, -.27)): x = low(saw(np.full(n(d), f) * (1 + .004 * drift(d, 5, r)) * curve([(0, .94), (.12, 1), (1.8, 1), (d, .95)], d)), 1500, 2); put(out, pan(bell(x, 720, 7, 1.4) * np.minimum(np.minimum(1, time(d) / .03), (d - time(d)) / .12).clip(0), w), 0, -12 if f < 200 else -17)
    m = T - 4; level_ = curve([(0, .55), (.9, 1), (5, .95), (11, .5), (18, .27), (26, .15), (31, .085), (34, .045), (m, 0)], m, "smooth"); g = np.linspace(0, m, 1500); cut = np.exp(np.interp(g, [0, .4, 2, 7, 16, 28, 36], np.log([5200, 1500, 2600, 1700, 800, 420, 260]))); e = np.interp(g, time(m), drift(m, 7, r)); gas = shape(noise(m, r, -3), lambda f, t: 1 / (1 + (f / (np.interp(t, g, cut) * (1 + .35 * np.interp(t, g, e)))) ** 2.2) * np.minimum(1, (f / 38) ** 2), 1024) * (1 + .3 * drift(m, 11, r))[:, None]
    tear = blank(m); snaps = [band(noise(.03, r, -2, False), 180, 3200) * np.exp(-time(.03) / q) for q in r.uniform(.0025, .008, 12)]; t = .2
    while t < 30: put(tear, pan(snaps[int(r.integers(12))], r.uniform(-.7, .7)), t, 14 * np.log10(r.pareto(1.8) * .5 + .12)); t += r.exponential(1 / 85)
    tear = shape(norm(np.tanh(tear * 2)), lambda f, t: 1 / (1 + (f / (np.interp(t, g, cut) * 1.7)) ** 2), 1024); blow = boom(r, 6.0, 36, 2.0, .8, .25, 1, 0, 2.6); fire_ = drive(norm(norm(gas, -1) + tear * .75, -1), 1.7) * level_[:, None]
    put(out, fire_, 4.0, 0); put(out, blow, 4.0, 1); put(out, low(blow, 380, 1), 4.62, -8); return until(gather(echo(out, plain, .36), .55), 41.0)
@sound("place_faces", "city", loud=-27, takes=2)
def faces(r, k):
    """The wind from the sea finds the open mouths of twelve faces of stone. Each has its own tone, they rise together as the gust grows, and almost agree on a chord."""
    T = 5.0; out = blank(T); notes = ((38, 45, 50, 51, 53, 57, 62, 65, 69, 70, 74, 75), (36, 38, 44, 50, 53, 56, 57, 62, 63, 68, 69, 74))[k]
    for i, note in enumerate(notes):
        t0 = r.uniform(0, .55) * (i > 2); d = T - t0 - r.uniform(0, .9); gust = curve([(0, .10 if i < 3 else 0), (d * r.uniform(.28, .42), 1), (d * .62, r.uniform(.5, .9)), (d, 0)], d, "smooth"); f = hz(note) * (1 + .035 * gust - .03) * (1 + .006 * drift(d, 3, r)); m = len(f); c = m // STEP + 1; g = np.interp(np.arange(c) * STEP, np.arange(m), gust); a, b = np.array(OPEN["u"], float), np.array(OPEN[str(r.choice(["O", "a", "A"]))], float); forms = np.concatenate([a + (b - a) * g[:, None] ** 1.3, np.repeat([[3300., 4300.]], c, 0)], 1) * r.uniform(.62, .95)
        x = .55 * cords(r, f, .5, .12, .68, 900) + noise(m, r, -1, False) * 1.1; whistle = shape(noise(m, r, 0, False), lambda q, t: sum(v * peak(q, np.interp(t, time(d), f) * h, .018) for h, v in ((1, 1), (2, .6), (3, .3))), 4096); y = tract(x, forms, np.repeat([[60., 80, 130, 200, 300]], c, 0)); put(out, pan((norm(y, -6) * (.35 + .65 * gust) + norm(whistle, -7)) * gust, (i / 11 * 2 - 1) * .85), t0, -.35 * abs(i - 5) + r.uniform(-3, 0))
    air = whoosh(r, T, 260, 1100, 240, .38, .9, -3, .35, (.5, -.4)); return until(gather(echo(low(norm(out, -3) + air * .35, 4200, 1), room(4.6, .5, 1.0, .06, "faces"), .34, .75), .75), 7.0)
@sound("place_griffin", "city", loud=-28, takes=3)
def griffin(r, k):
    """The cry of a bird as large as a boat, from far up: it breaks, it is hoarse, and the rock sends it back."""
    out = blank(1.7); cries = (((0, 1.15, 560),), ((0, .55, 640), (.68, .8, 590)), ((0, 1.45, 480),))[k]
    for at, d, f0 in cries:
        f = f0 * curve([(0, .8), (d * .14, 1.9), (d * .4, 1.72), (d * .75, 1.45), (d, .85)], d, "smooth") * (1 + .02 * drift(d, 38, r)); rasp = 1 + .55 * np.sin(phase(f / r.choice([4, 5]))) + .35 * drift(d, 90, r); x = (saw(f) + .55 * saw(f * .5) + .5 * noise(len(f), r, 0, False)) * rasp; x = drive(norm(x, -3), 2.5); c = len(f) // STEP + 1; g = np.linspace(0, 1, c)[:, None]; forms = np.concatenate([1150 + 500 * np.sin(np.pi * g), 2300 + 500 * np.sin(np.pi * g), 3700 + 0 * g, 5200 + 0 * g], 1)
        y = tract(high(x, 450), forms, np.repeat([[260., 320, 450, 700]], c, 0)); put(out, pan(norm(y, -3) * np.minimum(np.minimum(1, time(d) / .018), (1 - time(d) / d) ** .8), (-.2, .12, .25)[k]), at)
    return until(gather(echo(walls(low(out, 5200, 1), (.34, .7, -10), (.62, -.6, -14)), room(3.6, .55, 1.0, .07, "tribe"), .17, .8), .7), 3.6)
@sound("place_bell", "city", loud=-29, takes=2)
def ship_bell(r, k):
    """Two strokes of a high ship's bell over water. The second one hangs in the other tower: low, cracked since the war, one stroke that buzzes and dies too early."""
    bay = room(2.8, .5, 1.0, .055, "bay")
    if k == 0:
        x = blank(4.6)
        for at, v in ((0, 0), (.46, -2.5)): put(x, struck([(1174.7 * q * w, d, a) for q, d, a in ((.5, 4.6, .24), (1, 3.4, .6), (1.193, 2.6, .55), (1.506, .9, .35), (2.004, 1.3, .9), (2.52, .35, .35), (3.01, .4, .5), (4.17, .12, .35), (5.43, .07, .25)) for w in (1, 1 + r.uniform(.0006, .0022))], 4.0, r, .0006, .3), at, v); put(x, struck([(3300, .03, 1), (5100, .02, .6)], .05, r, .0003), at, v - 14)
        return echo(walls(high(low(x, 8000, 1), 500, 1), (.19, .6, -12)), bay, .3)
    d = 3.4; x = sum(bell_tone(r, 207.7 * q, d, .8) * float(db(v)) for q, v in ((1, 0), (1.013, -3), (1.53, -8))) * curve([(0, 1), (.4, .55), (1.4, .22), (d, .06)], d)[:, None]; rattle = band(np.maximum(0, x) ** 2 * noise(d, r, 0) * 40, 900, 5200) * decay(d, 1.0, .001)[:, None]; return gather(echo(low(drive(x, 2.2, .25) + rattle * .8 + np.pad(anvil(r, 330, .5, .5) * .25, ((0, n(d) - n(.5)), (0, 0))), 5200, 1), bay, .24), .7)
@sound("place_shuttle", "city", loud=-28, takes=3)
def shuttle(r, k):
    """A shuttle comes down on its pad: the engine swells until 4, lets go of the weight, a leg takes it up, vents hiss, and then the hot metal ticks."""
    T = 9.0; pad = room(2.0, .55, .7, .025, "pad"); out = blank(T); f = (44, 52, 39)[k]; side = (-.25, .3, .05)[k]; d = 6.4; v = curve([(0, 1.16), (2.6, 1.05), (4.0, 1.0), (4.9, .72), (d, .28)], d, "smooth"); e = curve([(0, .07), (1.6, .22), (3.3, .75), (4.0, 1), (4.6, .72), (5.3, .22), (d, 0)], d, "smooth"); x = norm(engine(r, d, f, .85, .10, v) + .5 * norm(band(noise(d, r, -2.5), 160, 1500, 1) * (1 + .35 * drift(d, 24, r))[:, None]), -3); g = np.linspace(0, d, 300); x = shape(x, lambda q, t: 1 / (1 + (q / (500 + 7500 * np.interp(t, time(d)[::480], e[::480]) ** 1.2)) ** 1.8), 1024)
    dust = band(noise(d, r, -1.5), 500, 5200, 1) * (np.clip(e - .35, 0, 1) ** 1.6 * (1 + .3 * drift(d, 14, r)))[:, None]; put(out, x * e[:, None], 0, 0); put(out, norm(dust), 0, -11); land = 4.75 + .12 * k; put(out, drum(r, 58, .8, .3, .3, 1, .5), land, -5); put(out, anvil(r, r.uniform(150, 230), 1.0, .45), land + .02, -14); put(out, creak(r, .7, 330, ((0, 60), (1, 18)), .05, .5), land + .1, -20)
    for at, q in ((land + .55, 1.5), (land + 1.25, 2.2)): put(out, steam(r, q, 1300, 7000, .05), at + r.uniform(0, .2), -14)
    t = land + 1.5
    while t < 8.7: put(out, pan(struck([(p := r.uniform(1300, 3600), .04, 1), (p * 1.7, .025, .6), (p * .4, .04, .4)], .07, r, .0004), r.uniform(-.5, .5)), t, r.uniform(-30, -21)); t += r.uniform(.09, .5)
    return gather(high(echo(out * np.array([1 - side, 1 + side], np.float32), pad, .25), 42), .5)
@sound("place_tram", "city", loud=-31, takes=3)
def tram(r, k):
    """A tram passes, nearest at 2.2: the hum of its motors, the rail under it, and at every joint the clack of two axles."""
    d = 5.6; f = (92, 104, 81)[k]; pace = (24, 30, 19)[k]; t = time(d); a = curve([(0, 1.0), (d, (1.12, .95, .86)[k])], d, "smooth"); x = low(pulse(f * a * (1 + .002 * drift(d, 4, r)), .28), 1300, 1) * .5 + .22 * partials(f * 6.7 * a, [1, .5, .2], d, r) + .10 * partials(f * 15.4 * a, [1, .3], d, r); rail = band(noise(d, r, -2, False), 260, 4200) * (1 + .4 * drift(d, 20, r)) * 1.5; clack = [struck([(q * u, .04, v) for u, v in ((1, 1), (1.9, .8), (3.3, .6), (6.1, .4))], .09, r, .0005).mean(1) + .7 * band(noise(.09, r, -1, False), 500, 5000) * decay(.09, .03, .0005) for q in (310, 335)]; m = blank(d)[:, 0]
    m += x + rail; every = (.62, .50, .78)[k]; at = .05 + .1 * k
    while at < d - .3:
        for j in (0, 1): i = n(at + j * every * .27); e = min(len(m), i + len(clack[j])); m[i:e] += clack[j][:e - i] * r.uniform(1.0, 1.5) * 1.5
        at += every * r.uniform(.98, 1.02)
    return gather(echo(fade(pass_by(r, m, 2.2, 13, pace, (1, -1, 1)[k], 60), .004, .5), room(1.6, .5, .6, .02, "tram"), .16), .8)
@sound("place_breaker", "city", loud=-20, takes=3)
def breaker(r, k):
    """One wave as high as a house breaks against the platform: the blow, a wall of water that stands up and tears, the steel that shudders, and the sea that falls back through it."""
    T = 5.0; out = blank(T); big = (1, 1.25, .85)[k]; put(out, drum(r, 41 / big, 1.6, .5, .8, 1, .2), 0, 0); put(out, drum(r, 74 / big, .9, .8, .5, 1, .4), .012, -4); slam = shape(noise(1.4, r, -2), lambda f, t: 1 / (1 + (f / (380 + 5200 * np.exp(-t * 5.5))) ** 2.2), 1024) * decay(1.4, 1.1, .003)[:, None]; put(out, norm(slam), 0, 0)
    d = 3.6; g = np.linspace(0, d, 1200); e = curve([(0, .12), (.35 * big, 1), (.9 * big, .72), (1.9, .3), (d, 0)], d, "smooth"); c = np.interp(g, [0, .4, 1.2, 2.4, d], [900, 2700, 2200, 1100, 500]); spray = shape(noise(d, r, -1), lambda f, t: peak(f, np.interp(t, g, c), 1.2) + .3 * peak(f, np.interp(t, g, c) * 2.7, .7), 1024) * (e * (1 + .45 * drift(d, 16, r)))[:, None]; put(out, norm(spray), .05, -3); put(out, norm(pour(r, 4.0, 220, 3600) * curve([(0, 0), (.9, 1), (1.9, .55), (4.0, 0)], 4.0, "smooth")[:, None]), .8, -8 + k)
    put(out, metal(r, 61 * (1, .9, 1.12)[k], 3.0, 22, .2, .1, .4, .004), .03, -11); put(out, groan(r, 2.4, 66, 800), .5 + .2 * k, -14); [put(out, pan(drop(r, r.uniform(180, 900)).mean(1), r.uniform(-.9, .9)), t, r.uniform(-30, -18)) for t in r.uniform(1.0, 4.5, 60)]; return until(gather(echo(norm(drive(norm(out, -1), 1.6), -1), room(3.0, .6, 1.0, .03, "breaker"), .24), .7), 6.0)

# ---------------------------------------------------------------- the writing over a city, and its orders

@sound("city_name", "city", loud=-36)
def name_(r, k):
    """The name of the city is cut letter by letter, a fine point in polished stone, and rings once when it stands."""
    x = blank(1.3); t = 0.0
    while t < .97: d = r.uniform(.035, .06); s_ = shape(noise(d, r, 0), lambda f, q: peak(f, 2600 + 1500 * r.random() + 18000 * q, .5) + .4 * peak(f, 900, .5), 512) * (np.hanning(n(d)) ** .6)[:, None]; put(x, norm(s_), t, r.uniform(-8, -3)); put(x, struck([(r.uniform(1500, 2100), .02, 1), (740, .025, .8)], .04, r, .0004), t, r.uniform(-12, -7)); t += r.uniform(.062, .098)
    put(x, glass(r, 587.3, 1.1, .95), 1.0, -9); put(x, glass(r, 880, .8, .95), 1.012, -16); return until(echo(low(x, 7200, 1), room(1.3, .5, .4, .01, "stone"), .25), 1.9)
@sound("city_point", "city", loud=-40, takes=2)
def point(r, k):
    """A fingertip touches glass, hardly there: it is heard again and again."""
    x = glass(r, (1980, 2090)[k], .07, .75) * .6; put(x, struck([(640 + 30 * k, .025, 1), (1290, .015, .5)], .05, r, .0006), 0, -4); return echo(low(x, 6500), room(.35, .6, .1, .002, "stone"), .15)
def card(r, seconds=.5):
    """What all four cards have in common: a plate that slides open under them, hardly heard."""
    x = blank(seconds + .1); put(x, norm(shape(noise(.26, r, -3), lambda f, t: peak(f, 330 + 900 * t, .8)) * np.hanning(n(.26))[:, None]), 0, -20); put(x, struck([(330, .08, 1), (905, .04, .4)], .12, r, .001), .15, -20); return x
OFFICE = dict(t60=.9, dark=.5, size=.3, before=.008, seed="office")
@sound("card_mine", "city", loud=-28)
def card_mine(r, k):
    """A pick bites into rock, chips fall, and the machine below knocks twice."""
    x = card(r); put(x, struck([(870, .05, 1), (1540, .035, .9), (2630, .025, .7), (4100, .012, .5), (390, .06, .6)], .1, r, .0003, .2), 0, 0); put(x, band(noise(.08, r, -1), 700, 7000) * decay(.08, .035, .0004)[:, None] * 2.5, 0, 0); put(x, rubble(r, .3, 60, 1700), .03, -9)
    for at, v in ((.15, 0), (.33, -5)): put(x, drum(r, 66, .3, .4, .3, 1, .5), at, v - 3); put(x, struck([(158, .10, 1), (337, .07, .7), (610, .04, .4)], .16, r, .001), at, v - 5)
    return until(echo(low(x, 7500, 1), room(1.2, .5, .5, .014, "lykos"), .2), .95)
@sound("card_market", "city", loud=-28)
def card_market(r, k):
    """Six coins are counted onto a wooden table; the last one takes a moment to lie flat."""
    x = card(r)
    def coin(f): return struck([(f, .11, .7), (f * 1.52, .07, .5), (f * 2.31, .04, .25), (f * .37, .03, .6)], .2, r, .0004, .3) + np.pad(struck([(285, .05, 1), (620, .03, .8), (1240, .015, .4)], .08, r, .001), ((0, n(.2) - n(.08)), (0, 0))) * 1.7
    for at, v in ((0, 0), (.062, -3), (.118, -1), (.19, -4), (.235, -2)): put(x, coin(r.uniform(2100, 3100)), at + r.uniform(0, .006), v - 4)
    t, gap = .30, .038
    while gap > .009: put(x, coin(2500) * .5, t, -12 - 3 * (.038 - gap) / .01); t += gap; gap *= .84
    return until(echo(low(x, 5600, 1), room(**OFFICE), .2), .95)
@sound("card_barracks", "city", loud=-28)
def card_barracks(r, k):
    """A hand closes around a weapon, a catch snaps, two boots are set side by side."""
    x = card(r); put(x, cloth(r, .16, 500, 2400), 0, -7); put(x, struck([(560, .05, 1), (1180, .04, .9), (2150, .03, .7), (3650, .015, .5)], .09, r, .0003, .2), .002, -1); put(x, band(noise(.03, r, 0), 1500, 8000) * decay(.03, .012, .0003)[:, None] * 2, .002, -2); put(x, struck([(910, .05, 1), (1730, .04, .8), (3120, .02, .6)], .09, r, .0003, .2), .115, -4)
    for at, v in ((.245, 0), (.262, -3), (.275, -5)): put(x, boot(r, .8, .9), at, v - 3)
    return until(echo(high(low(x, 7500, 1), 60), room(**OFFICE), .2), .95)
@sound("card_forts", "city", loud=-28)
def card_forts(r, k):
    """A gate of stone grinds over its sill and falls shut."""
    x = card(r, .6); d = .33; put(x, norm(jerks(r, d, [(0, 60), (.6, 110), (1, 45)], struck([(170, .04, 1), (365, .03, .9), (720, .02, .7), (1450, .01, .4)], .06, r, .0006) + 1.2 * band(noise(.06, r, -2), 250, 3000) * decay(.06, .04, .001)[:, None], .4) * np.minimum(1, time(d) / .004)[:, None] * curve([(0, .8), (.2, 1), (d, .5)], d)[:, None]), 0, 0); put(x, drum(r, 54, .5, .4, .5, 1, .3), d, 0); put(x, struck([(142, .12, 1), (268, .08, 1), (515, .05, .9), (1040, .03, .7), (1980, .015, .4)], .2, r, .001), d, 1); put(x, rubble(r, .22, 70, 900), d + .02, -14); return until(echo(low(x, 6500, 1), room(1.5, .45, .55, .016, "gate"), .22), 1.25)
SITE = dict(t60=1.1, dark=.6, size=.45, before=.014, seed="site")
@sound("site_begins", "city", loud=-26)
def site_begins(r, k):
    """Two beams are thrown down, a winch takes up its rope, and the first hammers fall in."""
    x = blank(1.5)
    for at, f, v in ((0, 165, 0), (.13, 210, -3)): put(x, struck([(f, .14, 1), (f * 1.83, .1, .9), (f * 3.4, .06, .7), (f * 6.2, .03, .4), (f * 10.5, .015, .25)], .25, r, .0008, .3), at, v); put(x, drum(r, 82, .3, .4, .2, 1, .8), at, v - 4)
    w = .62; put(x, jerks(r, w, [(0, 13), (.4, 24), (1, 29)], struck([(1050, .025, 1), (1890, .02, .8), (3150, .01, .5), (430, .03, .7)], .04, r, .0003, .3), .05), .28, -7); put(x, servo(r, w, 95, 170, .25), .28, -17); put(x, creak(r, .5, 520, ((0, 40), (1, 75)), .03, .3), .36, -15)
    for at, f, v in ((.70, 430, -4), (.93, 365, -1), (1.0, 440, -8), (1.17, 430, -3)): put(x, anvil(r, f, .35, .55, .4), at + r.uniform(0, .008), v)
    return until(echo(high(low(x, 8000, 1), 55), room(**SITE), .22), 1.9)
@sound("site_troops", "city", loud=-27)
def site_troops(r, k):
    """One command across the yard, recruits scrape into line, and all heels come down together."""
    x = blank(1.3); put(x, pan(low(phrase(r, .34, 178, 5.2, 5, -6, breath=.12, rough=.5, press=.40, bright=5200, size=.96, nose=.15, slur=.7), 6000, 1), .25), 0, 4); feet = [boot(r, .5, .8).mean(1) for _ in range(9)]
    for _ in range(46): put(x, pan(feet[int(r.integers(9))], r.uniform(-.8, .8)), .34 + .46 * r.beta(1.4, 1.6), r.uniform(-22, -9))
    for _ in range(46): put(x, pan(feet[int(r.integers(9))], r.uniform(-.8, .8)), max(.86, .90 + r.normal(0, .009)), r.uniform(-14, -3))
    put(x, drum(r, 88, .25, .3, .2, 1, .3), .895, -10); return until(echo(high(x, 60), room(**SITE), .24), 1.8)
@sound("site_ends", "city", loud=-29)
def site_ends(r, k):
    """The order is taken back: a hammer is laid on a plank, an iron bar rolls beside it, a rope drops."""
    x = blank(.9); put(x, struck([(238, .07, 1), (520, .05, .8), (1130, .03, .5), (2300, .015, .3)], .12, r, .001, .2), 0, 0); put(x, metal(r, 690, .3, 9, .4, .5, .2) * .35, .006, 0)
    t, gap = .17, .085
    while gap > .02: put(x, struck([(410, .05, .8), (930, .06, 1), (1840, .05, .7), (3010, .03, .4)], .1, r, .0005, .2), t, -5 - (.085 - gap) * 110); t += gap; gap *= .76
    put(x, cloth(r, .22, 350, 1700), .42, -9); put(x, drum(r, 105, .2, .1, .1, 1, .1), .50, -8); return until(echo(low(x, 6500, 1), room(**SITE), .22), 1.2)

# ---------------------------------------------------------------- the screens over the streets

AVENUE = dict(t60=2.2, dark=.5, size=1.0, before=.045, seed="avenue")
def speakers(x, *ways):
    """Loudspeakers down a street: the same thing from several masts, one after the other."""
    x = stereo(x); out = blank(len(x) / SR + .6)
    for d, side, v, cut in ways: put(out, pan(low(x, cut, 1).mean(1), side), d, v)
    return out
@sound("screen_break", "city", loud=-27, takes=3)
def screen_break(r, k):
    """The Rising breaks into the program: every screen of the street tears into static, a voice stands in it, bent beyond knowing, and somebody pulls the plug."""
    d = 1.38 + .12 * k; t = time(d); x = np.zeros(n(d), np.float32); s_ = band(noise(d, r, 0, False), 500, 7000) * (.3 + .7 * ((drift(d, 34, r) > -.1) | (t < .05))) * (.6 + .4 * pulse(np.full(n(d), 50.0), .4)); x += s_ * curve([(0, 1), (.2, .95), (.3, .28), (d - .16, .22), (d - .1, 1), (d, 1)], d) * 1.6; v = phrase(r, d - .5, (74, 92, 66)[k], (4.4, 5.6, 3.6)[k], 4, -4, breath=.2, rough=.5, press=.42, bright=5000, size=(.80, .90, .74)[k]); v = v[:n(d - .24)]; v = v * (1 - .45 * (np.sin(phase(np.full(len(v), (61.0, 83.0, 47.0)[k]))) > .2)); i = n(.2); x[i:i + len(v)] += v * 1.3
    for a in r.uniform(.3, d - .25, 3): i = n(a); w = n(r.uniform(.02, .05)); x[i:i + w] = np.tile(x[i:i + n(.008)], 9)[:w]
    x = radio(stereo(x), 260, 4200, 4.0) + .10 * low(pan(sine(np.full(n(d), 98.0)) + sine(np.full(n(d), 103.8))), 900) * curve([(0, 1), (.12, 0), (d - .1, 0), (d, .8)], d)[:, None]; x = np.concatenate([fade(x, .001, .003), blank(.02)]); return until(echo(speakers(x, (0, -.2, 0, 7500), (.085, .6, -7, 4200), (.17, -.75, -11, 2600)), room(**AVENUE), .15), 2.5)
@sound("screen_alarm", "city", loud=-30)
def screen_alarm(r, k):
    """Stay inside: three low tones, 1.2 s apart, from every mast of the street, not loud. They do not need to be."""
    x = blank(3.2); d = .62
    for i in range(3): f = 293.7 * curve([(0, .97), (.05, 1), (d * .8, 1), (d, .96)], d); y = pulse(f, .4) * .6 + pulse(f * 1.0595, .4) * .5 + .25 * pulse(f * .5, .3); put(x, y * np.minimum(np.minimum(1, time(d) / .012), (d - time(d)) / .14).clip(0) * (.9 + .1 * drift(d, 9, r)), 1.2 * i)
    x = radio(x, 260, 1900, 2.0); return until(echo(low(speakers(x, (0, -.3, 0, 3000), (.11, .55, -4, 2200), (.23, -.8, -8, 1500), (.37, .85, -12, 1000)), 2400, 1), room(**AVENUE), .2), 4.6)

# ---------------------------------------------------------------- the people in the street: 14 Colors and a child

STREET = dict(t60=.55, dark=.55, size=.28, before=.006, seed="street")
#            pitch, seconds, then: how fast, how wide the melody, how it ends, breath, roughness, how long the cords open, how bright, size of the throat, and what is special
SPEAKERS = {
    "gold":     (104, 1.35, dict(pace=3.7, span=4.0, end=-5, breath=.05, rough=.04, press=.50, bright=3000, size=.93)),
    "silver":   (113, 1.15, dict(pace=4.9, span=2.2, end=-2.5, breath=.08, rough=.02, press=.58, bright=2400, size=1.0, hard=.4)),
    "copper":   (146, 1.00, dict(pace=7.0, span=3.4, end=1.0, breath=.05, rough=.05, press=.42, bright=4600, size=1.07, teeth=1.4)),
    "white":    (102, 1.55, dict(pace=2.7, span=.9, end=-1.5, breath=.20, rough=.02, press=.62, bright=1900, size=.96, hard=.3)),
    "blue":     (131, 1.20, dict(pace=4.4, span=.25, end=-.2, breath=.12, rough=.01, press=.62, bright=1700, size=1.0)),
    "yellow":   (124, 1.15, dict(pace=3.9, span=3.0, end=-1.0, breath=.26, rough=.02, press=.66, bright=1700, size=1.01, hard=.3, slur=1.1)),
    "green":    (172, .90, dict(pace=7.8, span=4.5, end=2.5, breath=.05, rough=.04, press=.46, bright=4600, size=1.05, nose=1.0)),
    "violet":   (138, 1.40, dict(pace=4.0, span=9.0, end=5.0, breath=.10, rough=.02, press=.56, bright=2800, size=1.02, hard=.4)),
    "orange":   (110, 1.05, dict(pace=4.6, span=2.8, end=-3, breath=.12, rough=.34, press=.44, bright=2800, size=.91)),
    "gray":     (113, .85, dict(pace=6.2, span=1.8, end=-5, breath=.42, rough=.55, press=.48, bright=3200, size=.97, clip=.035)),
    "obsidian": (63, 1.50, dict(pace=2.8, span=2.2, end=-3, breath=.12, rough=.30, press=.46, bright=1900, size=.80, slur=1.3)),
    "red":      (133, 1.05, dict(pace=5.6, span=6.5, end=-4, breath=.14, rough=.36, press=.46, bright=4000, size=.99)),
    "brown":    (96, 1.10, dict(pace=3.8, span=1.4, end=-3, breath=.30, rough=.10, press=.68, bright=1150, size=.97, hard=.3, slur=1.15)),
    "pink":     (136, 1.25, dict(pace=3.7, span=4.2, end=-2, breath=.75, rough=.01, press=.80, bright=1300, size=1.04, hard=.2, slur=1.1)),
    "child":    (292, .95, dict(pace=5.8, span=7.5, end=4, breath=.16, rough=.04, press=.55, bright=4200, size=1.36))}
def person(r, who, lady, take):
    """One short phrase. The first take states something, the second is longer and sinks deeper, the third asks or calls."""
    pitch, seconds, how = SPEAKERS[who]; how = dict(how); lady_ = {"obsidian": 1.72, "gold": 1.80, "white": 1.82, "brown": 1.86, "gray": 1.70}.get(who, 1.76); how["size"] *= 1.165 if lady else 1; how["bright"] *= 1.15 if lady else 1; how["rough"] *= .75 if lady else 1; how["end"] += (0, -1.5, 4.5 if how["span"] > 1.2 else .8)[take]
    x = phrase(r, seconds * (.80, .96, .72)[take], pitch * (lady_ if lady else 1) * 2 ** ((0, -.5, 1.0)[take] / 12 * min(1, how["span"] / 2)), **how); x = squeeze(pan(shelf(x, 1900, 7), 0), -16, 2.5, .01, .1); away = who == "blue"; return echo(low(x, 4800 if away else 9500, 1), room(**STREET), .34 if away else .16)
def _sign(who, lady, name):
    """Three takes of one voice under its name."""
    sound(name, "city", loud=-26, takes=3)(lambda r, k: person(r, who, lady, k))
for _w in SPEAKERS:
    if _w == "child": _sign(_w, False, "say_child")
    else: _sign(_w, False, f"say_{_w}_m"); _sign(_w, True, f"say_{_w}_f")
