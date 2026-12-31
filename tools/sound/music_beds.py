"""The beds of the holocast: what lies below the voices of each channel. No melodies here, only light, weather and a floor to stand on, and a hollow in the middle where somebody is speaking."""
from book import sound
from score import *
from score import _tone

class Bed(Score):
    """A loop whose first beat comes 30 ms after the seam. Hands that are a little too early would otherwise be cut in the middle of the blow, and that clicks each time round."""
    def __init__(s, *a, **o): super().__init__(*a, loop=True, **o); s.grid = s.grid + .03
def closed(x, before=.11, after=.024):
    """The Ogg writer spoils the last 64 samples of a file, by as much as there is in them, and in a loop that clicks. So the seam moves by a few hundredths of a second, to where both sides are nearly silent for that long."""
    a, b = n(before), n(after); e = ndimage.maximum_filter1d(np.abs(np.roll(x, a, 0)[:a + b]).max(1), 72, origin=35, mode="nearest"); return np.roll(x, a - 72 - int(np.argmin(e[72:])), 0)
def hollow(x, deep=6):
    """Makes room for a voice between 300 and 3000 Hz. The loop is filtered as if it had gone round before, so that the seam stays closed."""
    k = n(1.5); y = np.concatenate([x[-k:], x]); return closed(bell(bell(y, 620, -deep * .6, .8), 1500, -deep, .55)[k:])
def turning(x, over=1.5):
    """A sound that already goes round without a seam becomes a part of a Score: it is played a little longer than the loop, and what is too long fades into the beginning."""
    k = n(over); u = np.linspace(0, 1, k, dtype=np.float32)[:, None]; y = np.concatenate([x, x[:k]]); y[:k] *= u; y[-k:] *= 1 - u; return y
def rounds(f):
    """The phase of a tone whose pitch is f, one value for each sample, bent by less than a hair so that it ends where it began."""
    p = np.cumsum(f) / SR; return p * np.round(p[-1]) / p[-1]
def air(r, seconds, a, b, tilt=-3): return ring(band(noise(seconds + 2.5, r, tilt), a, b), seconds, 2.0)
def pulse_on(roots, *patterns):
    """One deep tone for each bar, struck in eighths: X hard, x ordinary. The patterns take turns."""
    out = []
    for i, p in enumerate(roots.split()): out.append(" ".join(f"{p}:.5'>" if c == "X" else f"{p}:.5'" if c == "x" else "-:.5" for c in patterns[i % len(patterns)]))
    return " | ".join(out)

@sound("bed_society", "music", loud=-27, loop=True)
def bed_society(r, take):
    """The channel of the Society. Strings with mutes in four real parts, as clean as marble: the bass walks down the stairs twice, the second time with all the half steps, and the parts above it hardly move."""
    s = Bed(66, 16, seed="society", key="F"); chords = "F:4 | C/E | Dm7 | Am/C | Bbmaj7 | F/A | Gm7 | C7sus4:2 C7 | Dm:4 | A7/C# | F/C | G7/B | Gm7/Bb | F/A | Db/Ab:2 Gm7 | C7sus4 C7"
    s.bow("second", "F4:4 | G4:4_ | G4:2 F4:2_ | F4:2 E4, | F4:4_ | F4:4_ | F4:4_ | F4:2 E4, | F4:4_ | G4:4_ | G4:2 A4:2_ | A4:1 G4:3_ | G4:4_ | G4:2 F4_ | F4:4_ | F4:2 E4,", level=-29, dyn=[(1, .4), (4, .35), (7, .5), (8.8, .3), (11, .62), (14, .45), (17, .35)], mute=True, send=.45, name="violins"); s.bow("violas", "C4:4_ | C4_ | C4_ | C4_ | C4:1 D4:3_ | D4:2 C4:2_ | C4:1 D4:3 | C4:4, | D4:4 | E4 | F4_ | F4_ | F4_ | F4:1 C4:3 | Db4:2 D4_ | D4:1 C4:3,", level=-28, dyn=[(1, .4), (7, .5), (8.8, .3), (11, .6), (17, .4)], mute=True, send=.45)
    s.bow("violas", "A3:4_ | A3:1 G3:3_ | G3:1 A3:3_ | A3:4_ | A3_ | A3 | Bb3:4_ | Bb3:4, | A3:4_ | A3 | C4 | D4_ | D4_ | D4:1 A3:3 | Ab3:2 Bb3_ | Bb3:4,", level=-29, dyn=[(1, .4), (7, .5), (8.8, .3), (11, .6), (17, .4)], mute=True, send=.4, pan=.2, players=4, name="violas low")
    walk = "F3:4 | E3 | D3 | C3, | Bb2 | A2 | G2 | C3, | D3 | C#3 | C3 | B2 | Bb2 | A2 | Ab2:2 G2 | C3:4,"; s.bow("cellos", walk, level=-26, dyn=[(1, .4), (4, .4), (7, .5), (8.8, .35), (11, .6), (17, .4)], mute=True, pan=.15); s.bow("basses", walk, up=-12, level=-28, dyn=.4, send=.25)
    # The harp has another hand every four bars, and sometimes it only listens.
    bars = chords.split(" | "); part = lambda a, b: " | ".join((c if ":" in c else c.replace(" ", ":2 ", 1) if " " in c else c + ":4") for c in bars[a - 1:b])
    s.broken("harp", part(1, 4), "1 0 3 0 4 0 0 0 2 0 4 0 0 0 0 0", bar=1, low="F3", voices=4, level=-28, dyn=[(1, .5), (5, .4)], pan=-.25, send=.45); s.broken("harp", part(5, 8), "1 2 3 4 5 0 0 0", bar=5, low="F3", voices=4, level=-28, dyn=[(5, .4), (8, .5)], pan=-.25, send=.45, name="harp up"); s.broken("harp", part(9, 12), "1 3 2 4 3 5 4 2 1 3 2 4 5 0 0 0", bar=9, low="F3", voices=4, level=-27, dyn=[(9, .45), (11, .7), (13, .5)], pan=-.25, send=.45, name="harp flowing"); s.broken("harp", part(13, 14), "4 0 3 0 2 0 0 0", bar=13, low="F3", voices=4, level=-29, dyn=.4, pan=-.25, send=.45, name="harp down")
    s.pluck("harp", "-:3 C6:1 | -:4 | -:2 A5 | -:4 | -:3 F6:1 | -:4 | -:2 D6 | -:4 | -:3 A6:1 | -:4 | -:1 E6:3", bar=2, level=-37, dyn=.35, send=.7, pan=.3, name="harp light", back=.3)
    return hollow(s.mix(hall=(3.0, .3, .85), glue=1.3), 3)

@sound("bed_legions", "music", loud=-27, loop=True)
def bed_legions(r, take):
    """The channel of the legions: a drum with a cloth over it, and trombones that stand very far away in a straight line. They speak, and then they are silent for as long as it takes to obey. In the second half horns take over and feet are heard."""
    s = Bed(76, 16, seed="legions", key="Gm")
    s.blow("trombones", "G3+Bb3+D4:4_ | G3+Bb3+D4:2, -:2 | G3+Bb3+Eb4:4 | F3+C4+F4:2, -:2 | F3+D4+F4:4_ | F3+D4+F4:2, -:2 | Ab3+C4+Eb4:4 | F#3+A3+D4:2, -:2", level=-27, dyn=[(1, .5), (2.5, .35), (3, .5), (4.5, .35), (5, .6), (6.5, .35), (7, .65), (8.5, .35)], back=.45, send=.75, attack=.16, bright=.25)
    s.blow("horns", "G3+Bb3+D4:4 | A3+C4+F4:4, | Bb3+Eb4+G4:4 | Bb3+F4+Bb4:3, -:1 | C4+Eb4+G4:4 | C4+Eb4+Ab4:4, | A3+D4+G4:4 | A3+D4+F#4:2, -:2", bar=9, level=-27, dyn=[(9, .45), (10.9, .45), (12, .65), (13, .5), (14, .6), (15, .55), (16.5, .35)], back=.4, send=.75, attack=.18, bright=.25)
    s.blow("trombones", "D3:4_ | C3:4, | Bb2:4_ | Bb2:3, -:1 | G2:4 | Eb3:4, | D3:4_ | D3:2, -:2", bar=9, level=-30, dyn=[(9, .3), (12, .45), (15, .4), (16.5, .2)], back=.6, send=.7, name="trombone low", attack=.16)
    s.blow("tuba", "G2:4_ | G2:2, -:2 | G2:4 | A2:2, -:2 | Bb2:4_ | Bb2:2, -:2 | C3:4 | D3:2, -:2 | G2:4 | F2:4, | Eb2:4 | D2:3, -:1 | C2:4 | Ab1:4, | D2:4_ | D2:2, -:2", level=-26, dyn=[(1, .4), (8, .45), (12, .55), (16, .35)], back=.4, send=.5)
    s.bow("basses", "G1:8_ | G1:4 | A1:4, | Bb1:8, | C2:4 | D2:4, | G1:4 | F1 | Eb2 | D2, | C2 | Ab1 | D2:8,", level=-31, dyn=[(1, .4), (12, .6), (16, .4)], send=.2)
    s.hits("low", "X...x...|X...x.o.|X...x...|X...x...|X...x...|X...x.o.|X...x...|X.......|X...x...|X...x...|X...x...|X.o.x.o.|X...x...|X...x...|X...x...|X.......", level=-34, dyn=[(1, .5), (8, .6), (12, .8), (16, .5)], send=.35); s.hits("taiko", "X...o...|X...o.o.|X...o...|X...o...|X...o...|X...o.o.|X...o...|x.......|X...o...|X...o...|X...o...|X.o.x.o.|X...o...|X...o...|X...o...|x.......", level=-27, dyn=[(1, .25), (8, .3), (12, .5), (16, .25)], send=.45, back=.3)
    s.hits("tom", "............o.o.|..........o.o.oo|............o.o.|....o.o.o.......|............o.o.|..........o.o.oo|................|......o.o.o.oooo", level=-31, dyn=[(1, .35), (8, .5)], back=.4, send=.5, pan=-.25, name="tom soft"); s.hits("frame", "x.....o.x...o...|x.....o.x.o.o...|x.....o.x...o...|x.......o.o.o.oo|x.....o.x...o...|x.....o.x.o.o...|x...o...x.......|....o.o.o...oo..", bar=9, level=-31, dyn=[(9, .3), (12, .5), (16, .3)], back=.4, send=.5, pan=.25)
    s.hits("stamp", "x.o.|x.o.|x.o.|x.o.|x.o.|x.o.|x...", bar=9, level=-30, dyn=[(9, .3), (12, .6), (15, .3)], back=.5, send=.6); s.hits("shaker", "x.o.|x.o.|x.o.|x.o.|x.o.|x.o.|x...", bar=9, level=-37, dyn=[(9, .3), (12, .6), (15, .3)], back=.4, send=.6, loose=.012, name="gravel")
    return hollow(s.mix(hall=(3.2, .4, .95), glue=1.4, air=4), 2.5)

@sound("bed_circuit", "music", loud=-27, loop=True)
def bed_circuit(r, take):
    """The channel of money and gossip: celesta and plucked strings hand a pulse to each other over a soft bass, always moving, never in a hurry. For four bars it steps into D flat, as if a price had changed, and comes down from there in whole steps."""
    s = Bed(104, 24, seed="circuit", key="F"); first, second, third = "Fmaj7:8 | Dm7 | Bbmaj7 | Gm7:4 | C7sus4", "Am7:8 | Dm9 | Gm7 | Ebmaj7:4 | C7sus4", "Dbmaj7:8 | Cm7 | Bbmaj7:4 | Am7 | Gm7 | C7sus4"
    s.broken("celesta", first, "1 0 3 4 0 2 0 4", bar=1, low="C4", level=-28, dyn=[(1, .5), (5, .65), (9, .45)], pan=-.3, send=.35); s.broken("pizz", first, "0 0 1 0 0 0 3 0", bar=1, low="C3", level=-31, dyn=.5, pan=.3, send=.3)
    s.broken("lute", second, "1 3 0 2 4 0 3 0", bar=9, low="C3", level=-28, dyn=[(9, .4), (13, .6), (17, .45)], pan=.25, send=.3); s.broken("celesta", second, "0 0 0 0 0 4 5 0", bar=9, low="C4", level=-31, dyn=.5, pan=-.3, send=.45, name="celesta answers"); s.broken("pizz", second, "1 0 0 0 3 0 0 2", bar=9, low="C3", level=-31, dyn=.5, pan=-.1, send=.3, name="pizz 2")
    s.broken("celesta", third, "1 3 0 5 0 4 2 0", bar=17, low="C4", level=-28, dyn=[(17, .7), (21, .5), (24, .4)], pan=-.3, send=.4, name="celesta 3"); s.broken("pizz", "Dbmaj7:8 | Cm7", "1 0 4 0 3 0 4 2", bar=17, low="C3", level=-28, dyn=.65, pan=.3, send=.3, name="pizz 3"); s.broken("lute", "Bbmaj7:4 | Am7 | Gm7 | C7sus4", "0 0 1 0 0 3 0 0", bar=21, low="C3", level=-31, dyn=.45, pan=.3, send=.4, name="lute last")
    walk = lambda *q: " | ".join(f"{a}:1.5 {a}:.5' {b}:1, {c}:1'" if c else f"{a}:1.5 {a}:.5' {b}:1.5, -:.5" for a, b, c in q)
    s.machine("bass", walk(("F2", "C2", ""), ("F2", "C2", "E2"), ("D2", "A1", ""), ("D2", "A1", "C2"), ("Bb1", "F2", ""), ("Bb1", "F2", "A1"), ("G1", "D2", ""), ("C2", "G1", "Bb1"), ("A1", "E2", ""), ("A1", "E2", "C2"), ("D2", "A1", ""), ("D2", "A1", "D2"), ("G1", "D2", ""), ("G1", "D2", "F2"), ("Eb2", "Bb1", "Eb2"), ("C2", "G1", ""), ("Db2", "Ab1", ""), ("Db2", "Ab1", "Db2"), ("C2", "G1", ""), ("C2", "G1", "C2"), ("Bb1", "F2", "Bb1"), ("A1", "E2", "A1"), ("G1", "D2", ""), ("C2", "G1", "E2")), level=-32, dyn=[(1, .5), (17, .65), (21, .55), (24, .5)], attack=.02, release=.16, send=.08, bright=1.2)
    s.machine("pad", "C3+A3+E4:8 | C3+A3+F4 | D3+A3+F4 | D3+Bb3+F4:4 | C3+Bb3+F4 | C3+G3+E4:8 | F3+A3+E4 | F3+Bb3+D4 | G3+Bb3+D4:4 | F3+Bb3+C4 | F3+Ab3+C4:8 | Eb3+G3+C4 | D3+A3+C4:4 | E3+G3+C4 | D3+F3+Bb3 | F3+Bb3+C4", level=-35, dyn=[(1, .3), (9, .4), (17, .6), (21, .4), (24, .3)], send=.4)
    s.hits("shaker", "..o...o.|..o...o.|..o...o.|..o...oo|..o...o.|..o...o.|..o...o.|..o.o...", bar=9, level=-39, dyn=.5, pan=.2); s.hits("hand", "x..o....|x..o..o.|x..o....|x..o.oo.|x..o....|x..o..o.|x..o....|x..o.o..|x..o..o.|x..oo.o.|x..o..o.|x.......", bar=9, level=-33, dyn=[(9, .3), (17, .5), (20, .3)], pan=-.15, send=.35)
    s.pluck("celesta", "-:4 | -:2 C6 | -:4 | -:4 | -:2.5 A5:1.5 | -:4 | -:4 | -:4 | -:3 E6:1 | -:4 | -:4 | -:4 | -:2.5 D6:1.5 | -:4 | -:4 | -:4 | -:3 Ab6:1 | -:4 | -:2.5 G5:1.5", bar=2, level=-38, dyn=.4, send=.7, pan=.2, name="celesta light")
    return hollow(s.mix(hall=(1.8, .4, .5), glue=1.4))

@sound("bed_net", "music", loud=-28, loop=True)
def bed_net(r, take):
    """The forbidden channel. Somebody has recorded over an old tape, and it turns a little unevenly: one low electric tone that wavers and sinks and is pulled up again, and behind it a zither that was never in tune with it. It begins the song of the mines and does not dare to go on."""
    s = Bed(56, 12, seed="net", key="Dm"); end = s.end; m = n(end); t = np.arange(m) / SR; turns = 30; beat = lambda b, q=1: s.place(b, q)
    wave = lambda k, start=0: np.sin(2 * np.pi * (k * t / end + start))
    def electric():
        low_ = np.interp(t, [0, beat(5), beat(6), beat(8), beat(9), beat(10, 3), beat(11, 3), end], [38, 38, 36, 36, 34, 34, 38, 38]); shake = np.interp(t, [0, beat(4), beat(5), beat(9), beat(11, 3), end], [.05, .10, .25, .08, .35, .05]); f = hz(low_ + shake * (.7 * wave(23) + .5 * wave(37, .3))); p = rounds(f); swell_ = lambda k, a: .62 + .38 * wave(k, a)
        y = sum(pan((g * swell_(k, a) * np.sin(2 * np.pi * (p * h + a))).astype(np.float32), w, False) for h, g, k, a, w in ((1, .5, 3, .1, 0), (1, .3, 5, .4, .4), (2, .5, 4, .7, -.5), (3, .26, 7, .2, .5), (4, .12, 5, .9, -.6), (5, .10, 9, .5, .6), (7, .05, 11, .3, -.4))); return drive(norm(y, -4), 1.6, .15)
    s.add("electric tone", turning(electric()), -25, send=.15)
    def tape():
        k = 1 + .35 * wave(turns) + .15 * wave(turns * 2, .2); y = air(r, end, 1800, 9000, -2) * (k * (.8 + .2 * wave(2)))[:, None] * .5
        for i in range(turns): at = i * end / turns; q = blank(.5); put(q, band(noise(.3, r, -4), 60, 340) * decay(.3, .16 * r.uniform(.8, 1.2), .02)[:, None], 0, r.uniform(-4, 0)); put(q, band(noise(.05, r, -1), 900, 2600) * decay(.05, .03, .003)[:, None], .13 + r.normal(0, .004), -15); put(y, pan(q, -.35), at, 2)
        return y
    s.add("tape", turning(tape()), -39, send=.12)
    notes = s.read("D3:3 A3:1 | -:4 | F3:2 E3:2 | -:4 | D3:1.5 E3:.5 F3:2 | -:3 A2:1 | G3:2 E3:2 | -:4 | F3:1 D3:3 | -:4 | -:2 C#3:2 | -:2 E3:1 A2:1"); s.notes += [("zither", x) for x in notes[0]]
    def zither():
        x = plucked(r, notes[0], s.seconds, "zither", lambda q: np.interp(q, [0, beat(5), beat(8), end], [.5, .6, .4, .45]))
        for bar, p in ((3, 53), (7, 55), (11, 49)): y = _tone("zither", p, .6, 1)[:n(1.9)]; put(x, fade(y, 0, .4)[::-1], beat(bar) - 1.9, -9)
        q = np.arange(len(x)) / SR; late = .008 + .0052 * np.sin(2 * np.pi * turns * q / end) + .010 * np.sin(2 * np.pi * 7 * q / end) + .00010 * np.sin(2 * np.pi * 340 * q / end); at = np.clip((q - late) * SR, 0, len(x) - 2); i = at.astype(int); u = (at - i)[:, None]; return drive(band(x[i] * (1 - u) + x[i + 1] * u, 110, 3800, 1).astype(np.float32), 1.5)
    s.add("zither", zither, -27, pan=.25, send=.85, back=.5)
    # Twice the tape is worn through, and for a moment there is nearly nothing on it.
    x = s.mix(hall=(2.4, .6, .55), glue=1.0); worn = sum(d * np.exp(-.5 * ((t - beat(*b)) / w) ** 4) for b, w, d in (((4, 2.6), .11, .8), ((8, 3.2), .16, .85), ((8, 3.7), .05, .6))); return hollow(x * (1 - worn)[:, None].astype(np.float32), 5)

@sound("bed_black", "music", loud=-29, loop=True)
def bed_black(r, take):
    """The screens are black, because the Society has cut the signal. One cold tone is left on the line. It breathes slowly, once it sags as if somebody had leaned on the switch, and it goes on."""
    s = Bed(60, 11, seed="black"); end = s.end; m = n(end); t = np.arange(m) / SR; wave = lambda k, a=0: np.sin(2 * np.pi * (k * t / end + a)); sag = np.exp(-.5 * ((t - 29) / 1.9) ** 2)
    p = rounds(hz(59 + .02 * wave(3) + .015 * wave(7, .4) - .55 * sag)); y = np.zeros((m, 2), np.float32)
    for h, off, g, k, a, w in ((1, 0, 1, 2, .0, -.35), (1, 5, .6, 3, .4, .35), (.5, 0, .5, 1, .7, 0), (2, 3, .16, 5, .2, .6), (3, -4, .10, 4, .6, -.6), (6, 2, .035, 7, .1, .5), (8, 0, .018, 3, .8, -.5)): y += pan((g * (.66 + .34 * wave(k, a)) * np.sin(2 * np.pi * (p * h + off * t / end + a))).astype(np.float32), w, False)
    s.add("tone", turning(y * (1 - .55 * sag)[:, None]), -27, send=.35); s.add("dead air", turning(air(r, end, 60, 7000, -4)), -46, send=0)
    return closed(s.mix(hall=(3.4, .3, .9), glue=1.0))

# The report from the place itself, and the same report after the Rising has broken into it. Both have the same bars, the same bass and the same length, so one can take the place of the other in the middle of a sentence (their seams lie at most a tenth of a second apart).
HEART = "Xo....Xo....|" * 7 + "Xo..........|" + "Xo.xo.Xo.xo.|" * 7 + "Xo.xo.Xo...."; LIVE_BASS = "D2 D2 C2 C2 Bb1 Bb1 Bb1 A1 F1 F1 G1 G1 A1 A1 Bb1 C2"; LIVE_HIGH = "A3:4_ | A3:1 Bb3 A3:2, | A3:4 | G3:4_ | G3:2 F3:2_ | F3:4, | G3:4_ | G3:4, | A3:4_ | A3:4 | Bb3:4_ | Bb3:4, | D4:4 | C#4:4 | D4:4 | E4:2 C4:2,"; LIVE_LOW = "F3:4_ | F3:4 | E3:4_ | E3:4 | D3:4_ | D3:4_ | D3:4_ | D3:2 C#3:2, | C3:4 | D3:4_ | D3:4 | Eb3:4 | E3:4_ | E3:4 | G3:4_ | G3:4,"

@sound("bed_live", "music", loud=-26, loop=True)
def bed_live(r, take):
    """A report live from the place where it happens. The bass goes down for eight bars and climbs back for eight, long low strings lean on it, and the clock is handed from one player to the next so that nobody grows tired of it."""
    s = Bed(72, 16, seed="live", key="Dm")
    s.machine("bass", pulse_on(LIVE_BASS, "Xx..x.x.", "Xx..x...", "Xx..x.x.", "Xx.xx.x."), level=-28, dyn=[(1, .55), (8, .5), (12, .6), (16, .7), (17, .6)], attack=.008, release=.14, send=.1, name="pulse", bright=.8); s.hits("low", "X...|x...|X...|x...|X...|x...|X...|....|X...|x...|X...|x.x.|X...|x.x.|X.x.|X.x.", level=-36, dyn=[(1, .6), (8, .5), (16, .7)], send=.3)
    s.bow("cellos", "D3:4_ | D3 | C3:4_ | C3 | Bb2:4_ | Bb2:4_ | Bb2:4 | A2:4, | F2:4_ | F2:4 | G2:4_ | G2:4 | A2:4_ | A2:4 | Bb2:4 | C3:4,", level=-26, dyn=[(1, .5), (2.5, .58), (4, .45), (6, .55), (8.8, .42), (12, .52), (14, .55), (15, .5), (17, .5)], bright=.22, send=.35); s.bow("violas", LIVE_LOW, level=-29.5, dyn=[(1, .45), (2.5, .55), (4, .42), (7, .52), (8.8, .42), (14, .54), (15, .48), (17, .47)], bright=.25, players=4, pan=-.35, name="violas low"); s.bow("violas", LIVE_HIGH, level=-29, dyn=[(1, .42), (2.5, .55), (4, .42), (7, .52), (8.8, .42), (14, .54), (15, .5), (17, .45)], bright=.25, players=5, pan=.1)
    # The clock: metal, then a plucked string, then wood, then all that is left of the time.
    s.hits("tick", "x.o.x.o.|x.o.x.o.|x.o.x.o.|x.o.x...", bar=1, level=-40, dyn=.6, pan=.3, send=.15); s.pluck("pizz", "A3:.5 A3 -:1 A3:.5 -:1.5 | A3:.5 A3 -:1 A3:.5 -:.5 A3 -:.5 | G3:.5 G3 -:1 G3:.5 -:1.5 | G3:.5 G3 -:1 G3:.5 -:1.5", bar=5, level=-32, dyn=.45, pan=.3, send=.25); s.hits("stick", "..o...o.|..o...o.|..o...o.|..o..oo.", bar=9, level=-36, dyn=.45, pan=-.35, back=.5, send=.5); s.hits("tick", "x.o.x.o.|x.o.x.oo|xoooxooo|xooox...", bar=13, level=-40, dyn=[(13, .5), (16, .8)], pan=.3, send=.15, name="tick last")
    s.rise(17, 6, -40, "rumble")
    return hollow(s.mix(hall=(2.2, .5, .6), glue=1.6), 2.5)

@sound("bed_live_taken", "music", loud=-25, loop=True)
def bed_live_taken(r, take):
    """The same report after the Rising has broken into it. The clock has stopped. The pulse has become a heart, a hand lies on a frame drum, and below it people hum with closed mouths, more of them with every line."""
    s = Bed(72, 16, seed="taken", key="Dm")
    s.hits("low", HEART, level=-35, dyn=[(1, .6), (8, .55), (15, .8), (17, .6)], send=.25, name="heart far below"); s.hits("taiko", HEART, level=-25, dyn=[(1, .35), (8, .3), (9, .28), (15, .38), (17, .33)], send=.25, name="heart"); s.machine("bass", " | ".join(f"{p}:3, -:1" for p in LIVE_BASS.split()), level=-30, dyn=[(1, .5), (8, .45), (15, .65), (17, .5)], attack=.05, release=.4, send=.1, bright=.6)
    s.hits("frame", "x.....o..o..|x.....o.oo..|x.....o..o..|x..o..o.....|x.....o..o..|x.....o.oo..|x.....o.....|...o..o.oo.o|x..o.ox..o..|x..o.ox.oo..|x..o.ox..o..|x..o.oo.oo.o|x..o.ox.oo..|x..o.ox.oo.o|x.oo.ox.oo.o|x..o..x.....", level=-27, dyn=[(1, .55), (8, .6), (15, .75), (17, .55)], pan=-.25, send=.35)
    s.sing("men", "D3:2 F3:2, | F3:1 E3:3, | E3:4_ | E3:4, | D3:4_ | D3:3, -:1 | D3:4 | D3:2 C#3:2, | C3:2 A2:2 | D3:4, | D3:4 | Eb3:4, | E3:4_ | E3:4, | G3:4 | G3:2 E3:2,", level=-24, dyn=[(1, .5), (2, .6), (4, .48), (7, .56), (8.8, .47), (12, .55), (14.9, .54), (15, .33), (16, .42), (17, .5)], vowel="mumO", send=.5, breath=.1); s.sing("men", "D3:4_ | D3:3, -:1 | C3:4_ | C3:3, -:1 | Bb2:4_ | Bb2:4_ | Bb2:4, | A2:4, | A2:4_ | A2:4, | G2:4_ | G2:4, | A2:4_ | A2:4, | Bb2:4 | C3:4,", level=-27, dyn=[(1, .5), (8, .47), (14, .55), (15, .48), (17, .5)], vowel="mu", send=.5, name="men low", pan=.2)
    s.sing("women", "A3:4_ | A3:4, | Bb3:4_ | Bb3:4, | D4:4 | C#4:4, | D4:4 | E4:2 C4:2,", bar=9, level=-29, dyn=[(9, .38), (12, .5), (15, .54), (17, .42)], vowel="mu", send=.7, back=.4)
    s.hits("chain", "............|.........o..", bar=6, level=-43, dyn=.4, pan=.4, back=.5, send=.7); s.hits("chain", "...o........", bar=14, level=-43, dyn=.4, pan=-.4, back=.5, send=.7, name="chain again")
    s.pluck("zither", "D3+A3:4 | -:4 | -:4 | -:2 G3:1 E3:1 | D3:4 | -:4 | -:4 | -:2 C#3:2 | F3:4 | -:4 | -:4 | -:4 | A2+E3:4 | -:4 | Bb2:4 | -:4", level=-32, dyn=[(1, .5), (15, .7)], pan=.3, send=.45)
    return hollow(s.mix(hall=(2.4, .45, .65), glue=1.7, air=4), 2)
