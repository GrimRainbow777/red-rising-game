"""Real players: the orchestra of score.py, played with recordings of real instruments (see fetch.py and samples.py). The recordings lie outside of the project, in a folder "recordings" beside or above it. Without them score.py plays everything with instruments it makes itself.

One recording holds one long tone, played softly or loudly. A player here is: the recording whose tone is nearest, brought to the right pitch; loops so soft that nobody hears them, for longer notes; and from note to note the end of one tone lies under the beginning of the next. A section is the same line from two or three different recordings at once, never quite together.
"""
import functools, json, re
from dsp import *

HOME = next((p / q / "ready" for p in GAME.parents for q in ("recordings", "_tools/recordings") if (p / q / "ready" / "list.json").exists()), None)
def ready(): return HOME is not None

@functools.lru_cache(1)
def _all():
    by = {}
    for x in json.loads((HOME / "list.json").read_text("utf8")): by.setdefault(x["group"], []).append(x)
    return by
@functools.lru_cache(700)
def _raw(file): return np.load(HOME / file, allow_pickle=False).astype(np.float32) / 32767
@functools.lru_cache(400)
def _held(file, rise):
    """A long tone without the swells of the one who played it, so that the notes on the paper decide how loud it is, and always equally loud."""
    x = _raw(file); k = 480; e = np.sqrt((x[:len(x) // k * k].reshape(-1, k, 2) ** 2).mean((1, 2)) + 1e-12); e = ndimage.gaussian_filter1d(e, 22, mode="nearest"); i = min(rise // k + 12, len(e) - 1); e[:i] = e[i]; e = np.maximum(e, e.max() * .12); return x / (np.interp(np.arange(len(x)) / k, np.arange(len(e)) + .5, e)[:, None] ** .85 * np.median(e) ** .15).astype(np.float32) * .1
@functools.lru_cache(4096)
def _tones(group):
    """Each tone of an instrument with its recordings, from soft to loud. Recordings of the same strength are kept together, for repeated notes."""
    by = {}
    for x in _all()[group]: by.setdefault(round(x["pitch"]), []).append(x)
    out = []
    for p, v in sorted(by.items()):
        layers = {}
        for x in v: m = re.search(r"_(?:v|vl)(\d)|_(ppp|pp|p|mp|mf|f|ff|fff)\d?(?=_|$)|_(soft|medium|loud)|(loud|medium|soft)_", x["name"]); layers.setdefault(next((g for g in m.groups() if g), "") if m else "", []).append(x)
        out.append((p, sorted(layers.values(), key=lambda l: np.mean([x["rms"] for x in l]))))
    return out
def pick(group, pitch, force, r, off=0, stay=None):
    """The recording for a note. off: 1 takes the next best tone, so that a second player is not the same one twice. stay: how strongly this player blew or bowed the last note. The next one changes to another set of recordings only if it is clearly softer or louder, so that a line does not flicker between a dark and a bright sound."""
    near = sorted(_tones(group), key=lambda t: abs(t[0] - pitch) + (.3 if t[0] < pitch else 0)); layers = near[min(off, len(near) - 1)][1]; top = len(layers) - 1; i = int(np.clip(round(force * top + r.uniform(-.12, .12)), 0, top))
    if stay: was = round(stay[0] * top); i = was if abs(force * top - was) < .74 else i
    if stay is not None and top: stay[:] = [i / top]
    return (l := layers[i])[r.integers(len(l))]
def reach(group): t = _tones(group); return t[0][0], t[-1][0]

def _turn(x, at):
    """Reads a recording at any places between its samples."""
    i = np.clip(at.astype(np.int64), 1, len(x) - 3); f = (at - i).astype(np.float32)[:, None]; a, b, c, d = x[i - 1], x[i], x[i + 1], x[i + 2]; return b + .5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)))
@functools.lru_cache(2048)
def _seam(file, rise, end):
    """Where the middle of a tone can begin again: the place near its end where the waves lie best upon those of the beginning, and how well they do (1: the same)."""
    x = _held(file, rise).mean(1); a, b = rise, min(end, len(x) - 200); lo, hi = a + int(.22 * (b - a)), a + int(.93 * (b - a)); over = int(min(.45 * SR, (hi - lo) * .4)); far = int(min(.6 * SR, (hi - lo) * .3))
    if hi - lo < SR // 3: return lo, hi, over, 0
    first = x[lo:lo + over]; last = x[hi - over - far:hi]; c = signal.fftconvolve(last, first[::-1], "valid"); p = np.concatenate([[0], np.cumsum(last.astype(float) ** 2)]); c = c / np.sqrt((first.astype(float) ** 2).sum() * (p[over:] - p[:-over]) + 1e-12); i = int(c.argmax()); return lo, hi - far + i, over, float(np.clip(c[i], 0, 1))
def _long(x, info, start, need):
    """A tone that goes on for as long as it has to: its middle comes again and again, each time over the end of the last."""
    lo, hi, over, same = _seam(info["file"], info["rise"], info["end"]); out = x[start:hi]
    if len(out) >= need or hi - lo < SR // 3: return out[:need] if len(out) >= need else np.concatenate([out, x[hi:]])[:need]
    w = np.linspace(0, 1, over, dtype=np.float32)[:, None]; k = 1 / np.sqrt(w * w + (1 - w) ** 2 + 2 * same * w * (1 - w)); up, down = w * k, (1 - w) * k; parts = [out[:-over]]; tail = out[-over:]; have = len(out)
    while have < need: s = x[lo:hi]; parts += [tail * down + s[:over] * up, s[over:-over]]; tail = s[-over:]; have += len(s) - over
    return np.concatenate(parts + [tail])[:need]

def join(notes):
    """Notes of the same pitch that are tied are one note."""
    out = []
    for x in notes:
        if out and out[-1][3] and out[-1][2] == x.pitch and x.at - out[-1][1] < .03: out[-1][1] = x.end; out[-1][3] = x.tied
        else: out.append([x.at, x.end, x.pitch, x.tied, x.force, x.slide])
    return out

def line(r, notes, seconds, groups, dyn, attack, release, spread=(0, 0), late=.012, detune=4, glide=0.0, width_=.7, hard=0.0, early=.35):
    """One line of long tones. groups: for each player, the instrument and which of its recordings he takes, such as ("horn", 1)."""
    out = blank(seconds); notes = join(notes)
    for k, (group, off) in enumerate(groups):
        q = rng(r.random(), k); place = spread[0] + (spread[1] - spread[0]) * ((k + .5) / len(groups)); mine = blank(seconds); lag = 0 if k == 0 else q.uniform(.004, late * 1.8); tune = 0 if k == 0 else q.normal(0, detune) / 100; stay = []
        for i, (at, end, pitch, tied, force, slide) in enumerate(notes):
            if i and at - notes[i - 1][1] > .4: stay.clear()   # after a breath he may begin anew
            before = notes[i - 1] if i and at - notes[i - 1][1] < .03 else None; after = notes[i + 1] if i + 1 < len(notes) and notes[i + 1][0] - end < .03 else None; d = float(dyn(np.array([(at + min(end, at + 1.5)) / 2]))[0]) if dyn else .6
            info = pick(group, pitch, np.clip(d * (.55 + .6 * force) + hard, 0, 1), q, off, stay); x = _held(info["file"], info["rise"]); rise = info["rise"]; ratio = 2 ** ((pitch + tune + q.normal(0, 1.2) / 100 - info["pitch"]) / 12); fast = min(1, (end - at) / .35)
            come = (.055 if not before[3] else .11) if before else max(.012, attack * (.55 + .45 * fast) * (1.25 - .5 * force)); go = .075 if after else release; start = max(0, int(rise + (.06 * SR if before else 0) - come * SR * ratio * (.9 if not before else 0)))
            a = max(0, at + lag + q.normal(0, late * .5) - (come * .5 if before else come * early)); m = n(end + go - a)
            if m < 200: continue
            t = np.arange(m) / SR; bend = np.zeros(m)
            if slide: bend -= 1.8 * np.exp(-t / .07)
            elif before and glide: bend += np.clip(before[2] - pitch, -5, 5) * .45 * np.exp(-t / glide)
            if len(groups) == 1: bend += .02 * np.sin(2 * np.pi * .31 * t + q.random() * 6)
            pos = np.cumsum(ratio * 2 ** (bend / 12)) if bend.any() else np.arange(m) * ratio; src = _long(x, info, start, int(pos[-1]) + 8); y = _turn(np.concatenate([src, np.zeros((8, 2), np.float32)]), np.minimum(pos, len(src) + 3))
            env = np.minimum(1, t / come) ** (.7 if before else 1.2) * np.clip((m / SR - t) / go, 0, 1) ** (.7 if after else 1.6)
            if end - at > 1.1 and not after: env = env * (1 + .10 * np.sin(np.pi * np.clip(t / (end - at), 0, 1)))
            put(mine, y * (env * (.5 + .5 * force)).astype(np.float32)[:, None], a)
        mine = width(mine, width_); out += mine * np.array([np.sqrt(1 - place), np.sqrt(1 + place)], np.float32)
    return out / np.sqrt(len(groups))
def taps(r, notes, seconds, groups, dyn, spread=(0, 0), late=.006, long=9.0, width_=.7):
    """Short notes: each one is a recording of its own from its beginning to its end."""
    out = blank(seconds)
    for k, (group, off) in enumerate(groups):
        q = rng(r.random(), k); place = spread[0] + (spread[1] - spread[0]) * ((k + .5) / len(groups)); mine = blank(seconds)
        for x in notes:
            d = float(dyn(np.array([x.at]))[0]) if dyn else .6; info = pick(group, x.pitch, np.clip(d * (.5 + .65 * x.force), 0, 1), q, off); s = _raw(info["file"]); ratio = 2 ** ((x.pitch + q.normal(0, 2.5) / 100 - info["pitch"]) / 12); early = min(info["rise"], int(.05 * SR)); start = max(0, info["rise"] - int(.055 * SR)); m = int(min(len(s) - start - 4, long * SR * ratio) / ratio)
            y = _turn(s, start + np.arange(m) * ratio); y = fade(y, .002, min(.05, m / SR / 3)); e = np.sqrt((y[:SR // 3] ** 2).mean()) + 1e-6; put(mine, y * (.1 / e * (.35 + .65 * x.force)), max(0, x.at - .055 / ratio * (1 if info["rise"] > .055 * SR else info["rise"] / (.055 * SR)) + .012 + q.normal(0, late) + (0 if k == 0 else q.uniform(0, late * 2))))
        out += width(mine, width_) * np.array([np.sqrt(1 - place), np.sqrt(1 + place)], np.float32)
    return out / np.sqrt(len(groups))

def _voice(y, seconds, dyn, bright, soft=1.0):
    """What the hall hears of soft and loud playing, besides the loudness: a soft tone is darker."""
    t = np.linspace(0, seconds, 400); d = dyn(t) if dyn else np.full(400, .6); g = np.interp(np.arange(len(y)) / SR, t, d); b = np.clip(.42 + .75 * g + bright * .8, .12, 1.25)[:, None]; dark = low(y, 1500, 1); return ((dark + (y - dark) * (b * soft + 1 - soft)) * db(-20 * (1 - g))[:, None]).astype(np.float32)

# ---------------------------------------------------------------- the same calls as in score.py. What nobody recorded, such as a lute or a choir, goes on to the instruments made there.

BOWS = {"violins": ("violins", 2, (-.7, -.1)), "high_violins": ("violins", 2, (-.75, .1)), "second": ("violins", 2, (-.45, .15)), "violas": ("violas", 2, (-.05, .45)), "cellos": ("cellos", 2, (.1, .65)), "basses": ("bass", 3, (.2, .7)), "solo_violin": ("violin", 1, (-.12, -.12)), "solo_cello": ("cellos", 1, (.1, .1)), "solo_viola": ("violas", 1, (0, 0))}
def bowed(r, notes, seconds, kind="violins", dyn=None, short=False, tremble=False, players=0, vibrato=1.0, bright=0.0, attack=0, mute=False):
    g, count, spread = BOWS[kind]; solo = kind.startswith("solo"); w = .35 if solo else .75; second = 1 if kind in ("second", "high_violins") else 0; count = 1 if players in (1, 2) else count
    if short:
        f = {"violins": "violins_short", "violas": "violas_short", "cellos": "cellos_short", "bass": "bass_short", "violin": "violins_short"}[g]; y = taps(r, notes, seconds, [(f, k + second) for k in range(count)], dyn, spread, long=1.2, width_=w); y = _voice(y, seconds, dyn, bright, .6)
    else:
        f = {"violins": "violins_trem", "violas": "violas_trem", "cellos": "cellos_trem", "bass": "cellos_trem", "violin": "violins_trem"}[g] if tremble else "bass_still" if g == "bass" and vibrato < .5 else g
        y = line(r, notes, seconds, [(f, k + second) for k in range(count)], dyn, attack or (.10 if solo else .15), .22 if solo else .32, spread, .004 if solo else .014, 4, .045 if solo else 0, w, early=.6); y = _voice(y, seconds, dyn, bright)
    if mute: dark = low(y, 900, 1); y = dark + (y - dark) * .30
    return high(y, 30 if g == "bass" else 55 if g == "cellos" else 110)

BLOWS = {"horns": ([("horn", 0), ("horn", 1), ("horn", 2)], (.1, .6)), "trombones": ([("trombone", 0), ("trombone", 1), ("trombone", 2)], (.2, .75)), "trumpets": ([("trumpet", 0), ("trumpet", 1)], (-.5, .1)), "tuba": ([("tuba", 0)], (.4, .4)), "solo_horn": ([("horn", 0)], (.2, .2)), "low_brass": ([("trombone", 0), ("trombone", 1), ("horn", 1)], (-.3, .6)), "solo_trumpet": ([("trumpet", 0)], (-.15, -.15)),
    "flute": ([("flute", 0)], (-.2, -.2)), "oboe": ([("oboe", 0)], (.05, .05)), "clarinet": ([("clarinet", 0)], (-.1, -.1)), "bassoon": ([("bassoon", 0)], (.2, .2)), "organ": ([("organ", 0)], (0, 0)), "organ_soft": ([("organ_soft", 0)], (0, 0)), "organ_pedal": ([("organ_pedal", 0)], (0, 0))}
def blown(r, notes, seconds, kind="horns", dyn=None, bright=0.0, attack=0, dirt=0.0):
    who, spread = BLOWS[kind]; organ = kind.startswith("organ"); wood = kind in ("flute", "oboe", "clarinet", "bassoon"); y = blank(seconds); brief = [x for x in notes if x.end - x.at < .24 and not x.tied and f"{who[0][0]}_short" in _all()]; held = [x for x in notes if x not in brief]
    deep = [x for x in held if kind == "low_brass" and x.pitch < 45]; held = [x for x in held if x not in deep]; opts = dict(attack=attack or (.05 if organ else .06), release=.12 if organ else .16, late=.009, detune=5, hard=.05 if not wood else 0)
    if deep: y += line(r, deep, seconds, [("tuba", 0), ("trombone", 0), ("trombone", 1)], dyn, spread=(0, .5), width_=.6, **opts)
    if held: y += line(r, held, seconds, who, dyn, spread=spread, width_=1.0 if organ else .6, **opts)
    if brief: y += taps(r, brief, seconds, [(f"{g}_short", o) for g, o in who if f"{g}_short" in _all()], dyn, spread, .007, 1.0, .6)
    if dirt: y = drive(norm(y, -8), 1 + 5 * dirt)
    return high(_voice(y, seconds, dyn, bright if not organ else 0, 1 if not organ else 0), 28)

@functools.lru_cache(4096)
def ring(kind, pitch, force, take):
    """One tone that is struck or plucked and rings on, or None if nobody recorded this instrument."""
    r = rng("ring", kind, pitch, take); g = {"harp": "harp", "piano": "piano", "felt": "piano", "bells": "bells", "glock": "glockenspiel", "vibes": "vibes", "timpani": "timpani", "pizz": "bass_pizz" if pitch < 41 else "cellos_pizz" if pitch < 57 else "violins_pizz"}.get(kind)
    if g is None: return None
    info = pick(g, pitch, force if kind != "felt" else 0, r, 0 if take < 2 or kind in ("harp", "bells", "timpani", "vibes") else 1); s = _raw(info["file"]); ratio = 2 ** ((pitch - info["pitch"]) / 12); start = max(0, info["rise"] - int((.03 if kind != "vibes" else .4) * SR)); m = int((len(s) - start - 4) / ratio); y = fade(_turn(s, start + np.arange(m) * ratio), .001, min(.4, m / SR / 3))
    if kind == "felt": y = fade(low(y, 1700, 1), .008)
    return norm(y, -3)

DRUMS = {"taiko": [("giant_sticks", 0, 1.0), ("giant_mallet", 0, .8), ("bassdrum", -3, .9)], "low": [("bassdrum", 0, 1.0)], "tom": [("tom_low", 0, 1.0)], "high_tom": [("tom_high", 0, 1.0)], "frame": [("frame", 0, 1.0)], "hand": [("conga", 0, 1.0)], "soft_hand": [("giant_hand", 0, 1.0)], "stick": [("giant_rim", 0, 1.0)], "anvil": [("anvil", 0, 1.0), ("brake", -5, 1.0)], "gong": [("gong", 0, 1.0)], "cymbal": [("clash", 0, 1.0)], "snare": [("snare", 0, 1.0)]}
def _hits(group): return sorted([x for x in _all()[group] if not re.search(r"cresc|bow|scrape|brush|roll|flam|muted", x["name"], re.I)], key=lambda x: x["rms"])
@functools.lru_cache(1024)
def drum(kind, force, take):
    if kind not in DRUMS: return None
    out = None
    for group, level, speed_ in DRUMS[kind]:
        r = rng("drum", kind, group, take); all = _hits(group); i = int(np.clip(round(force ** 1.2 * (len(all) - 1)) - take % 3, 0, len(all) - 1)); s = _raw(all[i]["file"]); start = max(0, all[i]["rise"] - int(.012 * SR)); speed_ *= 2 ** (r.normal(0, .12) / 12); m = int((len(s) - start - 4) / speed_); y = norm(fade(_turn(s, start + np.arange(m) * speed_), .001, min(.3, m / SR / 3)), -3); y = y * float(db(level)); out = y if out is None else put(out if len(out) >= len(y) else np.pad(out, ((0, len(y) - len(out)), (0, 0))), y, 0)
    return norm(out, -3)
def swell(r, seconds):
    """A cymbal rolled with soft mallets. Its loudest moment is at the end."""
    all = [x for x in _all()["cymbal"] if "cresc" in x["name"]]; tops = [(int(np.argmax(ndimage.uniform_filter1d((_raw(x["file"]) ** 2).mean(1), 4800))), x) for x in all]; top, x = min(tops, key=lambda t: abs(np.log(t[0] / SR / seconds))); s = _raw(x["file"])[:top + 480]; need = n(seconds); s = s[-need:] if len(s) >= need else np.pad(s, ((need - len(s), 0), (0, 0))); t = np.linspace(0, 1, len(s)); return norm(s * ((.15 + .85 * t ** 1.5) * np.minimum(1, (1 - t) * seconds / .03) * np.minimum(1, t / .1))[:, None], -3)
