"""The orchestra of the game: notes on paper become players in a hall. Every piece in music_*.py is written with it.

    s = Score(bpm=66, bars=24, beats=4, seed="title", key="Dm")
    s.bow("violins", "D5:3 F5:1 | E5:4 | A4:4,", bar=5, level=-20, dyn=[(5, .3), (8, .8)])
    s.chords("violas", "Dm:4 | Bb:4 | F/A:4 | C:4", bar=1, low="A3", voices=3, level=-25)
    s.hits("taiko", "X..x..x.|X..x.xx.", bar=9, level=-19)
    return s.mix()

Notes: PITCH:BEATS, as in F#4:1.5, Bb3:2 or -:1 for a rest. The number stays the same until another one comes. D3+A3 is two notes at once. A bar line | is checked: whoever counts wrongly gets an error.
Behind the beats: , a breath after it   > louder   ' short   _ tied softly to the next one (no new bow)   / slides up into it from below.
Bars and beats count from 1. level is the loudness of that part alone in LUFS, measured where it plays, so a mix is a list of numbers: a melody -20, what carries it -26, drums -20, the lowest notes -23.
dyn: how strongly they play, from 0 to 1, as (bar, value) points. It changes the tone and not only the loudness.  send: how much of the hall is heard with it, 0 to 1.  pan: -1 left to 1 right.  back: 0 at the front of the stage, 1 far behind.

Who plays: strings, brass, woodwinds, organ, harp, piano, bells, pizzicato and most drums are recordings of real instruments (sampler.py). Voices, lute, zither, celesta, marimba, glass and all machines are made here. Where the recordings are missing, simpler ones made here take the place of all of them.
bow: violins high_violins second violas cellos basses solo_violin solo_cello solo_viola.  blow: horns trombones trumpets tuba low_brass solo_horn solo_trumpet, the woodwinds flute (C4 to C7) oboe (Bb3 to F6) clarinet (D3 to F#6) bassoon (Bb1 to D#5), and organ organ_soft organ_pedal.
pluck: harp pizz piano felt bells (tubular, C4 to E5) glock (G5 to C8) vibes (bowed, they come slowly) timpani (F2 to G#3), and lute zither celesta marimba glass.  hits: taiko low tom high_tom frame hand soft_hand stick snare anvil gong cymbal, and chain clap stamp boom tick shaker.

usage: python score.py NAME [out=FOLDER]      cooks one piece, and says what somebody without ears has to know about it: how loud it is over time, where the tones lie, which parts are heard, and where two of them rub against each other.
"""
import functools, re
from concurrent.futures import ThreadPoolExecutor
from dsp import *
import tones
from dsp import _weighted

STEPS = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
def midi(name):
    m = re.fullmatch(r"([A-G])([#b]*)(-?\d)", name); assert m, f"no such note: {name}"; return STEPS[m[1]] + m[2].count("#") - m[2].count("b") + 12 * (int(m[3]) + 1)
KINDS = {"": (0, 4, 7), "m": (0, 3, 7), "5": (0, 7), "sus2": (0, 2, 7), "sus4": (0, 5, 7), "7": (0, 4, 7, 10), "m7": (0, 3, 7, 10), "maj7": (0, 4, 7, 11), "add9": (0, 4, 7, 2), "madd9": (0, 3, 7, 2), "6": (0, 4, 7, 9), "m6": (0, 3, 7, 9), "dim": (0, 3, 6), "aug": (0, 4, 8), "7sus4": (0, 5, 7, 10), "m9": (0, 3, 7, 10, 2)}
def chord(name):
    """The tones of a chord as numbers from 0 (C) to 11, and its lowest one."""
    m = re.fullmatch(r"([A-G][#b]?)([a-z0-9]*)(?:/([A-G][#b]?))?", name); assert m and m[2] in KINDS, f"no such chord: {name}"; root = midi(m[1] + "0") % 12; return [(root + k) % 12 for k in KINDS[m[2]]], midi(m[3] + "0") % 12 if m[3] else root

class Note:
    __slots__ = ("at", "end", "pitch", "force", "tied", "slide", "beat")
    def __init__(s, at, end, pitch, force=.75, tied=False, slide=False, beat=0): s.at, s.end, s.pitch, s.force, s.tied, s.slide, s.beat = at, end, pitch, force, tied, slide, beat

# ---------------------------------------------------------------- players

SLOW = 32   # hands and breath move 1500 times a second and not 48000 times, which is enough
def _slow(m, rate, r):
    """A slow random line between -1 and 1, one value for each SLOW samples."""
    k = max(4, int(m * SLOW / SR * rate) + 4); return ndimage.uniform_filter1d(np.interp(np.arange(m) * SLOW / SR * rate, np.arange(k), r.uniform(-1, 1, k)), max(1, int(SR / SLOW / rate / 2)))
def _full(x, m): return np.interp(np.arange(m) / SLOW, np.arange(len(x)), x)
@functools.lru_cache(8)
def _hiss(tilt, a, b): return band(noise(23.0, rng("hiss", tilt, a), tilt, False), a, b) if a else noise(23.0, rng("hiss", tilt), tilt, False)
def _dirt(r, m, tilt, a=0, b=0): x = _hiss(tilt, a, b); i = r.integers(len(x)); return np.resize(np.roll(x, i), m)

@functools.lru_cache(64)
def _body(seed, low_, high_, count=46, ring_=.055):
    """The wooden box of one instrument: many small resonances, no two instruments alike. It is what makes a saw into a string."""
    r = rng("body", seed); m = n(.16); t = np.arange(m) / SR; x = np.zeros(m)
    for f in low_ * (high_ / low_) ** np.sort(r.random(count)): x += r.uniform(.25, 1) * (low_ * 2.2 / max(f, low_ * 2.2)) ** .35 * r.choice([-1, 1]) * np.sin(2 * np.pi * f * t + r.random() * 6) * 10 ** (-3 * t / (ring_ * r.uniform(.5, 1.6)))
    x /= np.sqrt(np.sum(x ** 2)); x *= .8; x[0] += .55; return x.astype(np.float32)
#                players from  to    lowest  body        vibrato attack bright noise release
SECTIONS = dict(
    violins=      (9, -.75, -.05, 190, (270, 5200), .16, .14, .62, .10, .30), high_violins=(8, -.8, .3, 190, (290, 6000), .17, .16, .70, .10, .35), second=(7, -.45, .2, 190, (260, 4800), .14, .15, .52, .10, .30),
    violas=       (7, -.1, .45, 125, (190, 3800), .13, .16, .50, .09, .32), cellos=(7, .1, .7, 62, (110, 2900), .12, .15, .50, .09, .35), basses=(5, .25, .8, 38, (62, 1700), .05, .18, .40, .07, .40),
    solo_violin=  (1, -.12, -.12, 190, (270, 5600), .24, .09, .62, .07, .22), solo_cello=(1, .1, .1, 62, (105, 3000), .20, .10, .56, .07, .30), solo_viola=(1, 0, 0, 125, (190, 3800), .20, .10, .54, .08, .25))
def _phrases(notes, gap=.5):
    out = []
    for x in notes:
        if out and x.at - out[-1][-1].end < gap: out[-1].append(x)
        else: out.append([x])
    return out
def _pitch(r, notes, t, late, glide, wide=1.0):
    """The hand on the string: it comes to each note a little early or late, and slides there."""
    xs, ys = [t[0] - 1], [notes[0].pitch - (1.6 if notes[0].slide else 0)]
    for i, x in enumerate(notes):
        j = r.normal(0, late); g = glide * (1 + .12 * abs(x.pitch - ys[-1])) * r.uniform(.7, 1.3) * (2.6 if x.slide else 1); a = x.at + j + (.07 if x.slide and i == 0 else 0) - g * .5; a = max(a, xs[-1] + 1e-3); xs += [a, a + g]; ys += [ys[-1], x.pitch]
    return np.interp(t, xs, ys)
def _bow(notes, t, attack, release, short, late, r):
    """How hard the bow presses at each moment, from 0 to 1."""
    e = np.zeros(len(t)); s = t[0]
    for i, x in enumerate(notes):
        j = r.normal(0, late * .7); at, end = x.at + j, x.end + j * .5; long = max(end - at, .03); joined = i > 0 and x.at - notes[i - 1].end < .03; k = 1 / (t[1] - t[0]); a0 = max(0, int((at - s) * k)); a1 = min(len(t), int((end + release - s) * k))
        if a1 <= a0: continue
        u = t[a0:a1] - at
        if short: y = np.minimum(1, u / .010) * np.exp(-u / max(.05, min(long, .5) * .42)); y *= np.clip((long + .05 - u) / .05, 0, 1)
        else:
            tied = joined and notes[i - 1].tied; rise = attack * (.4 if joined else 1); y = np.clip(u / max(rise, .01), 0, 1); y = y * y * (3 - 2 * y); y = y * (.5 if joined else 1) + (.5 if joined else 0) if not tied else np.ones(len(u))
            y = y * (1 + .16 * np.sin(np.pi * np.clip(u / long, 0, 1)) if long > .9 else 1) * np.clip((long + release - u) / release, 0, 1) ** 1.5
        e[a0:a1] = np.maximum(e[a0:a1], y * (.35 + .65 * x.force) * (1 if not short else 1.1))
    return np.maximum(ndimage.uniform_filter1d(e, max(1, int(.004 * k))) if len(notes) else e, 0)
def _since(part, t):
    """Seconds since the last note began."""
    y = np.full(len(t), 9.0)
    for x in part: i = max(0, int(np.ceil((x.at - t[0]) / (t[1] - t[0])))); y[i:] = t[i:] - x.at
    return y
def bowed(r, notes, seconds, kind="violins", dyn=None, short=False, tremble=False, players=0, vibrato=1.0, bright=0.0, attack=0, mute=False):
    """A section of strings plays one line. notes must not overlap."""
    count, left, right, lowest, box, vib, att, shine, dirt, rel = SECTIONS[kind]; count = players or count; att = attack or att; out = blank(seconds); solo = count == 1; dirt *= .8
    for part in _phrases(notes):
        a, b = max(0, part[0].at - .06), min(seconds, part[-1].end + rel + .1); m = n(b) - n(a); c = m // SLOW + 2; t = n(a) / SR + np.arange(c) * SLOW / SR; d = dyn(t) if dyn else np.full(c, .6); sum_ = np.zeros((m, 2), np.float32); since = _since(part, t)
        for k in range(count):
            q = rng(r.random(), k, part[0].at); late = .004 if solo else .007 if short else .016; p = _pitch(q, part, t, late, .035 if solo else .05); v = vib * vibrato * q.uniform(.75, 1.25) * (0 if short else 1) * np.clip((since - .12) / .55, 0, 1) * (.6 + .6 * d); p = p + v * np.sin(2 * np.pi * (q.uniform(4.9, 6.1) * t + q.random()) + .8 * _slow(c, 1.5, q)) + q.normal(0, .015 if solo else .045) + (.03 if solo else .05) * _slow(c, 2.5, q)
            e = _bow(part, t, att * q.uniform(.8, 1.25), rel, short, late, q) * (1 + .10 * _slow(c, 5, q))
            if tremble: w = q.uniform(6.6, 8.0); e = e * (.35 + .65 * np.abs(np.sin(np.pi * (w * 2 * t + q.random() + .3 * _slow(c, 2, q)))) ** .7)
            x = saw(_full(hz(p), m), q.random()) * _full(e, m); x = x + dirt * _dirt(q, m, -1, 900, 7500) * _full(e * (.6 + .4 * d) + .5 * np.exp(-since / .03) * e, m) * 2.0; x = signal.oaconvolve(x.astype(np.float32), _body((kind, k), *box))[:m]
            put(sum_, pan(x, left + (right - left) * (k / max(1, count - 1))), 0)
        d = _full(d, m)
        y = sum_ / np.sqrt(count); b_ = np.clip(shine + bright + .7 * (d - .5), .02, 1)[:, None]; dark = low(y, 750 if not mute else 520, 1); mid = low(y, 3600 if not mute else 1200, 1); y = dark * (1 - b_) + mid * b_ * .9 + low(y, 11000, 1) * b_ ** 2 * (.8 if not mute else .1); y = bell(bell(y, 2700, 2.0 if not mute else -3, .9), 420, 1.0, 1); put(out, high(y, lowest * .8) * db(-20 * (1 - d))[:, None], a)
    return out

HORNS = dict(horns=(4, .15, .6, .10, .20, 1.0, 1.7), trombones=(3, .25, .75, .07, .18, 1.25, 1.35), trumpets=(3, -.5, .1, .05, .14, 1.35, 1.5), tuba=(2, .3, .6, .10, .22, .8, 1.3), solo_horn=(1, .2, .2, .09, .2, .95, 1.7), low_brass=(5, -.4, .7, .09, .25, 1.35, 1.2))
def blown(r, notes, seconds, kind="horns", dyn=None, bright=0.0, attack=0, dirt=0.0):
    """Brass: the harder they blow, the more the tone opens. No player is ever quite with the others."""
    count, left, right, att, rel, loud, warm = HORNS[kind]; att = attack or att; out = blank(seconds)
    for part in _phrases(notes):
        a, b = max(0, part[0].at - .06), min(seconds, part[-1].end + rel + .1); m = n(b) - n(a); c = m // SLOW + 2; t = n(a) / SR + np.arange(c) * SLOW / SR; d = dyn(t) if dyn else np.full(c, .6); sum_ = np.zeros((m, 2), np.float32); since = _since(part, t); at_ = np.interp(t, [x.at for x in part], [x.force for x in part])
        env = _bow(part, t, att, rel, False, 0, rng(1)); base = hz(np.interp(t, [x.at for x in part], [x.pitch for x in part]))
        for k in range(count):
            q = rng(r.random(), k, part[0].at); p = _pitch(q, part, t, .010, .045) + q.normal(0, .03) + .035 * _slow(c, 3, q) - .30 * np.exp(-since / .035) * at_ + .05 * np.clip((since - .5) / .8, 0, 1) * np.sin(2 * np.pi * (q.uniform(4.6, 5.4) * t + q.random())); x = saw(_full(hz(p), m), q.random()) + .2 * _dirt(q, m, -2); put(sum_, pan((x * _full(_bow(part, t, att * q.uniform(.85, 1.2), rel, False, .008, q), m)).astype(np.float32), left + (right - left) * (k / max(1, count - 1))), 0)
        cut = (170 + base * warm) * (1 + (5.5 * loud + 3 * bright) * (env * (.25 + .85 * d)) ** 1.8 * (1 + .5 * np.exp(-since / .12))); y = shape(sum_ / np.sqrt(count), lambda f, u: 1 / (1 + (f / np.interp(u, t - t[0], cut)) ** 3.0), 1024); y = bell(bell(y, 480, 2.5, 1), 1300, 2.0, 1.1); y = norm(y, -8); d = _full(d, m)
        if dirt: y = drive(y, 1 + 5 * dirt)
        put(out, high(y, max(40, .6 * float(base.min()))) * db(-20 * (1 - d))[:, None], a)
    return out

def sung(r, notes, seconds, kind="women", dyn=None, vowel="A", singers=0, breath=.12, vibrato=1.0):
    """Voices. kind: women, men, boys, or one alone: solo_woman, solo_man. vowel: one letter of tones.VOWELS for all, or for each note of a phrase in turn, as in "umA"."""
    lady = kind in ("women", "boys", "solo_woman"); solo = kind.startswith("solo"); count = singers or (1 if solo else 9); groups = 1 if solo else 3; out = blank(seconds); size = {"women": 1.14, "boys": 1.24, "men": .98, "solo_woman": 1.15, "solo_man": 1.0}[kind]
    for part in _phrases(notes, .35):
        a, b = max(0, part[0].at - .1), min(seconds, part[-1].end + (.45 if solo else 1.0)); m = n(b) - n(a); c = m // SLOW + 2; t = n(a) / SR + np.arange(c) * SLOW / SR; d = dyn(t) if dyn else np.full(c, .5); since = _since(part, t)
        grid, letters = [], []
        for i, x in enumerate(part): v = vowel[i % len(vowel)]; grid += [x.at - t[0], max(x.at - t[0] + .01, x.end - t[0] - .12)]; letters += [v, v]
        for g_ in range(groups):
            src = np.zeros((m, 2), np.float32); mine = count // groups
            for k in range(mine):
                q = rng(r.random(), g_, k, part[0].at); late = .012 if solo else .035; p = _pitch(q, part, t, late, .075 if solo else .09); p = p + (.26 if solo else .16) * vibrato * q.uniform(.7, 1.3) * np.clip((since - .25) / .7, 0, 1) * np.sin(2 * np.pi * (q.uniform(4.7, 5.8) * t + q.random())) + q.normal(0, .02 if solo else .06) + (.05 if solo else .07) * _slow(c, 3, q)
                e = _bow(part, t, (.12 if solo else .32) * q.uniform(.8, 1.3), .28 if solo else .7, False, late, q); x = saw(_full(hz(p), m), q.random()); x = (x + breath * 2.2 * _dirt(q, m, 0) * (1 + .5 * x)) * _full(e, m); put(src, pan(x.astype(np.float32), 0 if solo else ((g_ * mine + k) / max(1, count - 1) * 2 - 1) * .8), 0)
            q = rng(kind, g_); s = size * (1 + (g_ - (groups - 1) / 2) * .06); forms = np.array([tones.VOWELS[v] + (3300, 4100) for v in letters]) * s; wide = np.array([80, 95, 130, 200, 260]); loud = np.array([1, .6, .30, .16, .07]); gd, push = t - t[0], d
            def mouth(f, u):
                y = 0; e = np.interp(u, gd, push)
                for k in range(5): c = np.interp(u, grid, forms[:, k]); y = y + loud[k] * (1 if k == 0 else .45 + .9 * e) / np.sqrt(1 + ((f - c) / (wide[k] / 2 * (1 + .6 * e))) ** 2)
                return y / (1 + (f / 500) ** 2) ** ((1.9 - 1.1 * e) / 4) * np.minimum(1, (f / 90) ** 2)
            y = norm(high(shape(src, mouth, 2048), .6 * float(hz(min(x.pitch for x in part)))), -8) / np.sqrt(groups); put(out, y * db(-20 * (1 - _full(d, m)))[:, None], a)
    return out

def synth(r, notes, seconds, kind="pad", dyn=None, bright=0.0, attack=0, release=0):
    """Machines: pad (a wide warm bed), glass (cold and slow), bass (deep and plain), growl (a bass with teeth), lead (one clean voice), brass (the old analog kind)."""
    out = blank(seconds); at, rel = {"pad": (.9, 1.6), "glass": (1.2, 2.2), "bass": (.02, .12), "growl": (.03, .2), "lead": (.05, .3), "brass": (.25, .7)}[kind]; at, rel = attack or at, release or rel; bank = {}
    for x in notes:
        a = max(0, x.at); b = min(seconds, x.end + rel); m = n(b) - n(a)
        if m < 64: continue
        t = np.arange(m) / SR; q = rng(r.random(), x.pitch, x.at); f = float(hz(x.pitch)); d = dyn(a + t) if dyn else np.full(m, .6); e = np.minimum(1, t / at) ** 1.3 * np.clip((m / SR - t) / rel, 0, 1) ** 1.5 * (.3 + .7 * x.force); y = np.zeros((m, 2), np.float32)
        if kind == "glass":
            for h, g in ((1, 1), (2.0, .4), (3.01, .28), (5.02, .14), (7.03, .07)):
                if f * h < 16000: s = np.sin(2 * np.pi * (f * h * t * (1 + q.normal(0, .0006)) + q.random())); y += pan((s * g * (.55 + .45 * drift(m / SR, .5, q)[:m])).astype(np.float32), q.uniform(-.8, .8), False)
        elif kind == "bass": y = stereo((np.sin(2 * np.pi * f * t) + .28 * low(saw(np.full(m, f), 0), 260 + 500 * bright, 2)).astype(np.float32))
        elif kind == "growl": s = saw(np.full(m, f * 1.003)) + saw(np.full(m, f * .997), .3) + .6 * saw(np.full(m, f * .5)); g = np.linspace(0, m / SR, 800); dd = np.interp(g, t, d * e); y = shape(pan(s, 0), lambda ff, u: 1 / (1 + (ff / (120 + f + 2600 * (.4 + bright) * np.interp(u, g, dd) ** 1.6)) ** 3.4), 1024); y = drive(norm(y, -3), 2.2)
        else:
            c = {"pad": 5, "lead": 2, "brass": 4}[kind]
            for k in range(c): y += pan(saw(f * 2 ** ((q.normal(0, .06 if kind != "lead" else .025) + .04 * drift(m / SR, 1, q)[:m]) / 12), q.random()), (k / (c - 1) * 2 - 1) * (.9 if kind == "pad" else .4), False) / np.sqrt(c)
            g = np.linspace(0, m / SR, 800); dd = np.interp(g, t, (d if kind != "brass" else d * (.35 + .65 * np.exp(-t / 1.4))) * np.minimum(1, t / at)); top = {"pad": 1500, "lead": 3200, "brass": 3600}[kind]; y = shape(y, lambda ff, u: 1 / (1 + (ff / (180 + f * 1.2 + top * (.5 + bright) * np.interp(u, g, dd) ** 1.5)) ** 2.8), 1024)
        put(out, y * (e * db(-18 * (1 - d)))[:, None], a)
    return out

# ---------------------------------------------------------------- strings that are plucked, bells and keys. Each tone is made once and used again.

def _piano(r, f, seconds, force):
    m = n(seconds); t = np.arange(m) / SR; out = np.zeros((m, 2)); stiff = 3e-4 * (f / 220) ** 1.2; long = 13 * (110 / f) ** .55; top = 500 + 5200 * force ** 1.7 + f * 1.5
    for k in range(1, 40):
        g = k * f * np.sqrt(1 + stiff * k * k)
        if g > 15000: break
        a = np.sin(np.pi * k / 7.7) / k ** .7 / (1 + (g / top) ** 2.2); life = long / (1 + (g / 1500) ** .9); side = r.uniform(-.35, .35) + (.25 if f > 300 else -.25)
        for cents, w, slow in ((-.35, .5, .35), (.3, .5, 1.0)): x = a * w * np.sin(2 * np.pi * (g * 2 ** (cents / 1200) * t + r.random())) * 10 ** (-3 * t / (life * slow)); out[:, 0] += x * np.sqrt((1 - side) / 2); out[:, 1] += x * np.sqrt((1 + side) / 2)
    knock = band(noise(.05, r, -2), 90, 900) * decay(.05, .04)[:, None]; out *= np.minimum(1, t / (.0035 - .002 * force))[:, None]; out = norm(out, -6); out[:len(knock)] += knock * .25; return out.astype(np.float32)
@functools.lru_cache(2048)
def _tone(kind, pitch, force, take):
    r = rng(kind, pitch, take); f = float(hz(pitch))
    if kind == "harp": x = pan(tones.pluck(r, f, min(5, 3.8 * (220 / f) ** .3), .30 + .35 * force, .12), 0); x = x + pan(sine(f, len(x) / SR) * decay(len(x) / SR, 1.6) * .25, 0)
    elif kind == "lute": x = sum(pan(tones.pluck(r, f * q, 2.4, .5 + .3 * force, .3), w) for q, w in ((.9992, -.25), (1.0011, .25))); x = stereo(signal.oaconvolve(x, _body("lute", 120, 3200)[:, None], axes=0)[:len(x)])
    elif kind == "zither": x = sum(pan(tones.pluck(r, f * q, 4.5, .75 + .2 * force, .35), w) for q, w in ((.9990, -.35), (1.0, 0), (1.0013, .35)))
    elif kind == "pizz": x = pan(tones.pluck(r, f, .7, .32 + .25 * force, .1), 0); x = stereo(signal.oaconvolve(x, _body("pizz", 100, 2800)[:, None], axes=0)[:len(x)]); x = x * decay(len(x) / SR, .75)[:, None]
    elif kind == "bells": x = tones.bell_tone(r, f, 6.0, .55)
    elif kind == "glass": x = tones.glass(r, f, 2.6, .85 - .5 * force)
    elif kind == "celesta": x = struck([(f, 1.8, 1), (f * 4.02, .5, .16 * force), (f * 2.01, .9, .12), (f * 9.1, .06, .1)], 2.0, r, .002, .3)
    elif kind == "piano": x = _piano(r, f, min(9, 9 * (110 / f) ** .4), force)
    elif kind == "felt": x = fade(low(_piano(r, f, min(8, 8 * (110 / f) ** .4), force * .45), 2200, 1), .009)
    elif kind == "marimba": x = struck([(f, .9 * (220 / f) ** .4, 1), (f * 3.93, .16, .35 * force), (f * 9.6, .05, .2 * force)], 1.6, r, .0008, .2) + pan(band(noise(1.6, r, -1, False), 300, 2500) * decay(1.6, .02), 0) * .2
    # These four are only heard where the recordings are missing.
    elif kind == "timpani": x = tones.drum(r, f, 2.5, .25 + .4 * force, .06, 1, .1)
    elif kind == "glock": x = struck([(f, 2.4, 1), (f * 2.76, .8, .3 * force), (f * 5.4, .25, .25 * force)], 2.6, r, .0008, .3)
    elif kind == "vibes": x = fade(tones.glass(r, f, 3.2, 1.0), .35)
    else: raise KeyError(kind)
    return norm(x, -3)
def plucked(r, notes, seconds, kind="harp", dyn=None, damp=0):
    """harp, lute, zither, pizz, bells, glass, celesta, piano, felt (a piano with cloth between hammer and string), marimba. damp: seconds until a tone is stopped after its written length, or 0 to let it ring."""
    out = blank(seconds)
    for i, x in enumerate(notes):
        d = float(dyn(np.array([x.at]))[0]) if dyn else .6; f = np.clip(x.force * (.45 + .75 * d), .05, 1); y = _tone(kind, x.pitch, round(float(f) * 5) / 5, i % 3)
        if damp: k = n(x.end - x.at + damp); y = fade(y[:k], 0, min(damp, len(y[:k]) / SR))
        put(out, pan_(y, np.clip((x.pitch - 62) / 60, -.35, .35)), x.at + r.normal(0, .004), todb(f) - 9 * (1 - d) + r.uniform(-.8, .3))
    return out
def pan_(x, where): a = (where + 1) * np.pi / 4; return x * np.array([np.cos(a), np.sin(a)], np.float32) * 1.4142

# ---------------------------------------------------------------- drums

@functools.lru_cache(512)
def _drum(kind, force, take):
    r = rng("drum", kind, take); hard = force
    if kind == "taiko": x = put(tones.drum(r, 62 * r.uniform(.98, 1.02), 2.0, .35 + .5 * hard, .4, 1, .25), tones.drum(r, 94 * r.uniform(.98, 1.02), 1.4, .4 + .5 * hard, .3, 1, .4), 0, -6)
    elif kind == "low": x = tones.drum(r, 41 * r.uniform(.99, 1.01), 3.0, .2 + .4 * hard, .5, 1, .1)
    elif kind == "tom": x = tones.drum(r, 108 * (1, 1.12, .9, 1.05)[take % 4], 1.2, .4 + .5 * hard, .3, 1, .35)
    elif kind == "frame": x = tones.drum(r, 128 * r.uniform(.98, 1.02), .8, .5 + .4 * hard, .18, .8, .5); x = x + pan(band(noise(len(x), r, -1, False), 1500, 6000) * decay(len(x) / SR, .09), 0) * .25 * hard
    elif kind == "hand": x = tones.drum(r, 205 * r.uniform(.97, 1.03), .4, .6, .1, .6, .6)
    elif kind == "stick": x = struck([(820 * r.uniform(.97, 1.03), .07, 1), (1730, .05, .6), (3100, .03, .4)], .25, r, .0002)
    elif kind == "tick": x = pan(high(noise(.09, r, 0, False), 6500) * decay(.09, .045, .0005), r.uniform(-.2, .2))
    elif kind == "shaker": x = pan(band(noise(.16, r, 0, False), 4200, 12000) * np.hanning(n(.16)) ** 1.5, r.uniform(-.2, .2))
    elif kind == "anvil": x = tones.metal(r, 610 * r.uniform(.97, 1.03), 1.6, 22, .7, .35, .4)
    elif kind == "chain": x = sum(np.roll(np.pad(tones.metal(r, r.uniform(1500, 3800), .3, 9, .8, .6, .6), ((0, n(.3)), (0, 0))), n(r.uniform(0, .2)), 0) for _ in range(9))
    elif kind == "gong": x = tones.metal(r, 74, 8.0, 44, .35, .1, .7, .02)
    elif kind == "cymbal": x = band(noise(4.0, r, 1), 2500, 15000) * decay(4.0, 2.6, .004)[:, None] + .3 * tones.metal(r, 420, 4.0, 40, .9, .1, .8)
    elif kind == "clap": x = sum(put(blank(.4), pan(band(noise(.06, r, 0, False), 800, 3400) * decay(.06, .05), r.uniform(-.6, .6)), r.uniform(0, .025)) for _ in range(7))
    elif kind == "stamp": x = sum(put(blank(.9), pan_(tones.drum(r, r.uniform(66, 98), .5, .5, .2, .9, .5), r.uniform(-.7, .7)), r.uniform(0, .035)) for _ in range(9))
    elif kind == "boom": x = tones.boom(r, 4.0, 40, 1.8, .4, .15, 1, 0, 1)
    # Only heard where the recordings are missing.
    elif kind == "snare": x = put(tones.drum(r, 185 * r.uniform(.98, 1.02), .22, .7, .1, .6, .5), pan(band(noise(.16, r, 0, False), 900, 5200) * decay(.16, .11, .001), 0), 0, -4)
    elif kind == "high_tom": x = tones.drum(r, 165 * r.uniform(.97, 1.03), .9, .4 + .5 * hard, .2, 1, .35)
    elif kind == "soft_hand": x = low(tones.drum(r, 150 * r.uniform(.97, 1.03), .5, .3, .1, .9, .1), 1800, 1)
    else: raise KeyError(kind)
    return norm(x, -3)
def swell(r, seconds, kind="cymbal"):
    """A cymbal that is rolled from nothing: it ends where the next bar begins."""
    t = time(seconds); e = (t / seconds) ** 2.6 * np.clip((seconds - t) / .03, 0, 1); return norm(shape(noise(seconds, r, 0), lambda f, u: np.exp(-.5 * (np.log2(np.maximum(f, 20) / (3000 + 5000 * u / seconds)) / .9) ** 2)) * e[:, None], -3) if kind == "cymbal" else norm(low(noise(seconds, r, -5), 160, 2) * e[:, None], -3)

# ---------------------------------------------------------------- real players, if their recordings are there (sampler.py). ORCHESTRA=made plays everything with the instruments above.

import os, sampler
RECORDED = sampler.ready() and os.environ.get("ORCHESTRA") != "made"
# These are only there with recordings. Without them the nearest instrument from above plays their notes.
WOODS = dict(flute=("horns", 12), oboe=("trumpets", 0), clarinet=("horns", 0), bassoon=("tuba", 0), organ=("horns", 0), organ_soft=("horns", 0), organ_pedal=("tuba", 0), solo_trumpet=("trumpets", 0)); HORNS |= {k: HORNS[v] for k, (v, _) in WOODS.items()}
if RECORDED:
    bowed, blown, _made_tone, _made_drum, _made_swell = sampler.bowed, sampler.blown, _tone, _drum, swell
    @functools.lru_cache(2048)
    def _tone(kind, pitch, force, take): x = sampler.ring(kind, pitch, force, take); return x if x is not None else _made_tone(kind, pitch, force, take)
    @functools.lru_cache(512)
    def _drum(kind, force, take): x = sampler.drum(kind, force, take); return x if x is not None else _made_drum(kind, force, take)
    def swell(r, seconds, kind="cymbal"): return sampler.swell(r, seconds) if kind == "cymbal" else _made_swell(r, seconds, kind)

# ---------------------------------------------------------------- the paper and the desk

class Score:
    last = None
    def __init__(s, bpm, bars, beats=4, seed="piece", key="", tail=5.0, tempo=(), loop=False):
        """tempo: (bar, bpm) points, between which the speed changes evenly. key: Dm, F .., for the report only. loop: it goes round, so what rings on at the end is laid over the beginning."""
        s.beats, s.bars, s.key, s.tail, s.loop, s.r, s.tracks, s.notes = beats, bars, key, tail, loop, rng("score", seed), [], []; g = np.arange(0, bars * beats + 64 * beats + 1) / 1.0; speed_ = np.interp(g / beats + 1, [1] + [b for b, _ in tempo], [bpm] + [v for _, v in tempo]) if tempo else np.full(len(g), float(bpm)); s.pool = ThreadPoolExecutor(6); s.grid = np.concatenate([[0], np.cumsum(60 / ((speed_[1:] + speed_[:-1]) / 2))]); s.end = s.when(bars * beats); s.seconds = s.end + (tail if not loop else 9.0); Score.last = s
    def when(s, beat): return float(np.interp(beat, np.arange(len(s.grid)), s.grid))
    def place(s, bar, beat=1): """Seconds from the start to a beat of a bar."""; return s.when((bar - 1) * s.beats + beat - 1)
    def read(s, text, bar=1, beat=1, up=0):
        """Text becomes notes. Two or more notes at once become that many lines."""
        at = start = (bar - 1) * s.beats + beat - 1; long = 1.0; lines = []; since = beat - 1; more = 1
        for w in text.split():
            if w == "|": assert abs(since - round(since / s.beats) * s.beats) < 1e-6 and since > 0, f"bar {at / s.beats + 1:.2f}: {since:g} beats before the bar line in ..{text[:60]}"; since = 0; continue
            m = re.fullmatch(r"(-|[A-G][#b]*-?\d(?:\+[A-G][#b]*-?\d)*)(?::([\d./]+))?([,>'_/]*)", w); assert m, f"what is {w}?"
            if m[2]: a, _, b = m[2].partition("/"); long = float(a) / float(b or 1)
            if m[1] != "-":
                for i, p in enumerate(m[1].split("+")):
                    while len(lines) <= i: lines.append([])
                    t0, t1 = s.when(at), s.when(at + long); lines[i].append(Note(t0, t1 - (min(.28 * (t1 - t0), .22) if "," in m[3] else .5 * (t1 - t0) if "'" in m[3] else 0), midi(p) + up, .98 if ">" in m[3] else .72, "_" in m[3], "/" in m[3], at))
            at += long; since += long
        return lines
    def dyn(s, points):
        if points is None: return None
        if np.isscalar(points): return lambda t: np.full(len(t), float(points))
        x = [s.place(b) for b, _ in points]; y = [v for _, v in points]; return lambda t: np.interp(t, x, y)
    def add(s, name, x, level=-24, pan=0, send=.3, back=0.0, low_=0, width_=1.0, at=0.0):
        """Puts a finished sound into the mix. level None leaves it as loud as it is."""
        def done():
            y = stereo(x() if callable(x) else x)[:n(s.seconds) - n(at)]
            if width_ != 1: y = width(y, width_)
            if pan: y = y * np.array([np.sqrt(1 - pan), np.sqrt(1 + pan)], np.float32)
            if low_: y = high(y, low_)
            if back: y = low(y, 16000 - 11000 * back, 1)
            was = lufs(y); return (y * float(db(level - was)) if level is not None and was > -90 else y).astype(np.float32)
        s.tracks.append((name, s.pool.submit(done), send, back, at)); return s
    def _lines(s, how, kind, lines, level, dyn, pan, send, back, name, opts):
        r = rng("part", len(s.tracks), kind, s.r.random()); d = s.dyn(dyn); s.notes += [(name or kind, y) for l in lines for y in l]; first = max(0, min(y.at for l in lines for y in l) - .3); last = min(s.seconds, max(y.end for l in lines for y in l) + (9.5 if how is plucked else 3.5))
        def play():
            x = blank(last - first)
            for l in lines: x += how(r, [Note(y.at - first, y.end - first, y.pitch, y.force, y.tied, y.slide, y.beat) for y in l], last - first, kind, d and (lambda q: d(q + first)), **opts)
            return x
        return s.add(name or kind, play, level, pan, send, back, at=first)
    def bow(s, kind, text, bar=1, level=-24, dyn=.6, pan=0, send=.35, back=.0, up=0, name="", beat=1, **o): """Strings. o: short, tremble, players, vibrato, bright, attack, mute."""; return s._lines(bowed, kind, s.read(text, bar, beat, up), level, dyn, pan, send, back, name, o)
    def blow(s, kind, text, bar=1, level=-22, dyn=.6, pan=0, send=.4, back=.2, up=0, name="", beat=1, **o): """Brass. o: bright, attack, dirt."""; return s._lines(blown, kind, s.read(text, bar, beat, up), level, dyn, pan, send, back, name, o)
    def sing(s, kind, text, bar=1, level=-25, dyn=.5, pan=0, send=.5, back=.2, up=0, name="", beat=1, **o): """Voices. o: vowel, singers, breath, vibrato."""; return s._lines(sung, kind, s.read(text, bar, beat, up), level, dyn, pan, send, back, name, o)
    def machine(s, kind, text, bar=1, level=-26, dyn=.6, pan=0, send=.2, back=.0, up=0, name="", beat=1, **o): """Synthesizers. o: bright, attack, release."""; return s._lines(synth, kind, s.read(text, bar, beat, up), level, dyn, pan, send, back, name, o)
    def pluck(s, kind, text, bar=1, level=-24, dyn=.6, pan=0, send=.3, back=.0, up=0, name="", beat=1, **o): """Harp, lute, zither, pizz, bells, glass, celesta, piano, felt, marimba. o: damp."""; return s._lines(plucked, kind, s.read(text, bar, beat, up), level, dyn, pan, send, back, name, o)
    def voices(s, text, bar=1, low="A3", voices=3, beat=1):
        """Chords, such as "Dm:4 | F/A:2 C:2", become as many lines as there are voices, each of which moves as little as it can."""
        import itertools
        at = (bar - 1) * s.beats + beat - 1; since = beat - 1; long = float(s.beats); base = midi(low); was = None; lines = [[] for _ in range(voices)]
        for w in text.split():
            if w == "|": assert abs(since - round(since / s.beats) * s.beats) < 1e-6 and since > 0, f"bar {at / s.beats + 1:.2f}: {since:g} beats before the bar line in ..{text[:60]}"; since = 0; continue
            c, _, l = w.partition(":"); long = float(l) if l else long
            if c != "-":
                have, _ = chord(c); all = [p for p in range(base - 3, base + 7 + 5 * voices) if p % 12 in have]; best = min((v for v in itertools.combinations(all, voices) if v[-1] - v[0] <= 7 * voices), key=lambda v: (8 * len(set(have[:4]) - {p % 12 for p in v}) + sum(3 for a, b in zip(v, v[1:]) if b - a < 3)) + (sum(abs(a - b) for a, b in zip(v, was)) if was else abs(sum(v) / voices - base - 2.5 * voices) * 2) + .3 * abs(v[0] - base)); was = best
                for l_, p in zip(lines, best): same = l_ and l_[-1].pitch == p and abs(l_[-1].end - s.when(at)) < .01; l_.append(Note(s.when(at), s.when(at + long), p, .7, False, False, at)); 
                for l_ in lines:
                    if len(l_) > 1 and abs(l_[-2].end - l_[-1].at) < .01: l_[-2].tied = l_[-2].pitch == l_[-1].pitch
            at += long; since += long
        return lines
    def chords(s, kind, text, bar=1, low="A3", voices=3, level=-26, dyn=.5, pan=0, send=.4, back=.1, name="", beat=1, **o):
        """Chords for any section, choir or machine, with smooth voices."""
        how = bowed if kind in SECTIONS else blown if kind in HORNS else sung if kind in ("women", "men", "boys") else synth; return s._lines(how, kind, s.voices(text, bar, low, voices, beat), level, dyn, pan, send, back, name or kind, o)
    def broken(s, kind, text, order="1 2 3 2", step=.5, bar=1, low="D3", voices=4, level=-26, dyn=.5, pan=0, send=.3, back=0, name="", beat=1, how="pluck", **o):
        """A chord, one tone after the other. order: the tones from below, in turn, 0 for a rest. step: beats between them."""
        lines = s.voices(text, bar, low, voices, beat); turn = [int(k) for k in order.split()]; one = []; k = 0
        for i in range(len(lines[0])):
            x = lines[0][i]; long = np.interp(x.end, s.grid, np.arange(len(s.grid))) - x.beat; c = int(round(long / step))
            for j in range(c):
                q = turn[(k + j) % len(turn)] if len(turn) > c else turn[j % len(turn)]; t0, t1 = s.when(x.beat + j * step), s.when(x.beat + (j + 1) * step)
                if q: one.append(Note(t0, t1, lines[(q - 1) % voices][i].pitch + 12 * ((q - 1) // voices), .8 if j == 0 else .62, beat=x.beat + j * step))
            k += c
        return s._lines({"pluck": plucked, "bow": bowed, "machine": synth}[how], kind, [one], level, dyn, pan, send, back, name or kind, o)
    def hits(s, kind, pattern, bar=1, step=0, level=-22, dyn=.8, pan=0, send=.3, back=.1, name="", times=1, loose=.005):
        """A row of blows: X hard, x, o soft, . nothing. | is a bar line; without step a bar is divided evenly."""
        d = s.dyn(dyn); rows = [p for p in pattern.replace(" ", "").split("|") if p] * times; k = 0; first = max(0, s.place(bar) - .1); out = blank(s.place(bar + len(rows)) + 5 - first)
        for i, one in enumerate(rows):
            w = step or s.beats / len(one); assert abs(w * len(one) - s.beats) < 1e-6, f"{one}: {w * len(one):g} beats"
            for j, c in enumerate(one):
                if c == ".": continue
                at = s.when((bar - 1 + i) * s.beats + j * w); f = {"X": 1.0, "x": .7, "o": .42}[c]; g = float(np.clip(f * (.35 + .65 * d(np.array([at]))[0]), .05, 1)); put(out, _drum(kind, round(g * 4) / 4, k % 5), max(0, at - first + s.r.normal(0, loose)), todb(g) * 1.3 + s.r.uniform(-1, .3)); k += 1
        return s.add(name or kind, out, level, pan, send, back, at=first)
    def rise(s, bar, beats=4, level=-26, kind="cymbal", send=.3): """A cymbal or a rumble that grows until the first beat of a bar."""; a, b = s.when((bar - 1) * s.beats - beats), s.place(bar); return s.add("rise", swell(s.r, b - a, kind), level, 0, send, .2, at=a)
    def mix(s, hall=(2.6, .42, .75), glue=1.7, warm=0.0, air=0.0):
        """All parts together in one hall: (seconds, dark, size) as in dsp.room."""
        s.tracks = [(a, x.result(), c, d, e) for a, x, c, d, e in s.tracks]; s.pool.shutdown(); dry, wet = blank(s.seconds), blank(s.seconds)
        for _, x, send, back, at in s.tracks: put(dry, x, at, -5 * back); put(wet, x, at, todb(send))
        ir = room(*hall, .022, "stage"); y = dry + high(echo(wet, ir, 1.0, 0, False), 130) * .85 if s.tracks else dry
        y = high(y, 27, 2); y = shelf(y, 180, warm, False) if warm else y; y = shelf(y, 7000, air) if air else y; k = lufs(y); y = squeeze(y * float(db(-18 - k)), -20, glue, .02, .25)
        if s.loop: return wrap(y, s.end)
        return fade(trim(y, -62, .8), .004)

# ---------------------------------------------------------------- what somebody without ears has to know

def report(s, x):
    t = len(x) / SR; print(f"{t:.1f} s, {lufs(x):.1f} LUFS, true peak {truepeak(x):.1f} dB")
    f = np.abs(np.fft.rfft(x.mean(1) if len(x) < SR * 240 else x[:SR * 240].mean(1))) ** 2; h = np.fft.rfftfreq(len(x[:SR * 240]), 1 / SR); mid = [31.25 * 2 ** k for k in range(10)]; have = np.array([10 * np.log10(f[(h >= m / 1.414) & (h < m * 1.414)].sum() + 1e-20) for m in mid]); want = np.array([-9, -2, 0, -1, -2.5, -5, -9, -14, -20, -27.0]); have -= np.max(have[1:5]); off = have - want; off -= np.median(off[1:7]); print("octaves   " + " ".join(f"{int(m):>6}" for m in mid)); print("too much  " + " ".join(f"{o:+6.1f}" for o in off) + "   compared with a film score. Beyond 6 it needs a reason")
    print("loudness over time, one number for each 4 bars: " + " ".join(f"{lufs(x[n(s.place(b)):n(s.place(min(b + 4, s.bars + 1)))]):.0f}" for b in range(1, s.bars + 1, 4) if n(s.place(b)) + SR < len(x)))
    l, r = x[:, 0], x[:, 1]; print(f"left and right are alike by {float(np.sum(l * r) / np.sqrt(np.sum(l * l) * np.sum(r * r))):.2f} (below .1 it falls apart, above .95 it is flat)")
    print("parts, loudness and the bars in which they are heard:")
    for name, y, send, back, at in s.tracks:
        c = np.concatenate([[0], np.cumsum(_weighted(y).astype(float).__pow__(2).sum(1))]); cut = [min(max(n(s.place(b)) - n(at), 0), len(y)) for b in range(1, s.bars + 2)]; e = [(c[q] - c[p]) / max(1, n(s.place(i + 2)) - n(s.place(i + 1))) > 10 ** -4.4 for i, (p, q) in enumerate(zip(cut, cut[1:]))]; runs, a = [], None
        for i, v in enumerate(e + [False]):
            if v and a is None: a = i + 1
            if not v and a is not None: runs.append(f"{a}-{i}" if i > a else f"{a}"); a = None
        print(f"  {name:14s} {lufs(y):6.1f}  {', '.join(runs)}")
    rub = {}
    for i, (na, a) in enumerate(s.notes):
        for nb, b in s.notes[i + 1:]:
            over = min(a.end, b.end) - max(a.at, b.at); d = abs(a.pitch - b.pitch)
            if over > .45 and d in (1, 13, 11, 6): rub.setdefault(int(max(a.beat, b.beat) // s.beats) + 1, set()).add((d, NAMES[a.pitch % 12] + str(a.pitch // 12 - 1), na, NAMES[b.pitch % 12] + str(b.pitch // 12 - 1), nb))
    bad = {b: [q for q in v if q[0] in (1, 13)] for b, v in rub.items()}; bad = {b: v for b, v in bad.items() if v}; print(f"half tones against each other for longer than .45 s, in {len(bad)} bars: is each of them wanted?")
    for b in sorted(bad)[:24]: print(f"  bar {b}: " + "; ".join(f"{p} {a} / {q} {c}" for _, p, a, q, c in bad[b][:4]))
    if s.key: scale = [(midi(s.key.rstrip("m") + "0") + k) % 12 for k in ((0, 2, 3, 5, 7, 8, 10) if s.key.endswith("m") else (0, 2, 4, 5, 7, 9, 11))]; out = sorted({(int(y.beat // s.beats) + 1, NAMES[y.pitch % 12], a) for a, y in s.notes if y.pitch % 12 not in scale}); print(f"tones outside of {s.key}: " + (", ".join(f"{p} in bar {b} ({a})" for b, p, a in out[:30]) or "none"))
NAMES = "C C# D Eb E F F# G G# A Bb B".split()

if __name__ == "__main__":
    import sys, time as clock, book, look
    import score
    words = [a for a in sys.argv[1:] if "=" not in a]; opts = dict(a.split("=", 1) for a in sys.argv[1:] if "=" in a); out = pathlib.Path(opts.get("out", GAME / "assets/sound")); all = book.load(opts.get("file"))
    for w in words:
        t = clock.time(); sd = all[w];  score.Score.last = None; x = sd.cook(0); p = out / sd.files()[0]; write(p, x, sd.rate, sd.loop); print(f"== {w}, took {clock.time() - t:.0f} s, {p.stat().st_size / 1024:.0f} KB")
        if score.Score.last: report(score.Score.last, x)
        if "look" in opts: print(look.sheet(p, pathlib.Path(opts["look"]) / (p.stem + ".png"), sd.loop))
