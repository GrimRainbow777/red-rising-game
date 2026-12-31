"""The title page: the hour before sunrise over the mines, and then the sun."""
from book import sound
from score import *
from score import _drum, _tone
from themes import *

@sound("song_title", "music", loud=-19)
def song_title(r, take):
    s = Score(66, 44, seed="title", key="Dm", tail=7, tempo=[(9, 66), (21, 70), (29, 74), (37, 70), (41, 58), (44, 50)])
    # Below everything one tone, like the ventilation of a mine, and over it the glass of the machines.
    s.machine("bass", "D2:16 | D2 | D2", level=-27, dyn=[(1, .55), (4, .7), (12, .5)], attack=1.6, release=3, send=.1); s.chords("glass", "D5:16 | Dm:16", bar=1, low="D5", voices=2, level=-32, dyn=[(1, .45), (5, .6), (9, .4)], send=.6)
    s.pluck("zither", "D3:3 A3:1 | -:4 | D3:3 A3:1 | F3:2 E3:2", bar=1, level=-27, dyn=.55, send=.5, name="zither far", back=.3)
    # Somebody hums, down there.
    s.sing("solo_woman", RED, bar=5, level=-20.5, dyn=[(5, .5), (8, .6), (10, .62), (12, .45)], vowel="mumu", send=.42, breath=.16); s.pluck("zither", "D3:2 A3:1 D4 | A2:2 E3:1 A3 | Bb2:2 F3:1 Bb3 | F2:2 C3:1 F3 | G2:2 D3:1 G3 | C3:2 G3:1 C4 | A2:2 E3:1 A3 | D3:2 A3:1 D4", bar=5, level=-28, dyn=.5, send=.35, pan=-.15); s.bow("solo_cello", "D3:4 | C3 | Bb2 | F2 | G2 | C3 | A2 | D3", bar=5, level=-31, dyn=[(5, .2), (9, .45), (12, .4)], send=.5, pan=.2, vibrato=.6)
    # High above them the Society wakes, and it sounds beautiful.
    s.broken("harp", SOVEREIGN_CHORDS, "1 2 3 4 5 4 3 2", bar=13, low="D3", voices=4, level=-27, dyn=[(13, .4), (20, .7)], send=.4, pan=-.2); s.bow("violins", SOVEREIGN, bar=13, up=12, level=-22, dyn=[(13, .35), (17, .55), (20, .72)], send=.45); s.chords("violas", SOVEREIGN_CHORDS, bar=13, low="A3", voices=2, level=-28, dyn=[(13, .3), (20, .6)]); s.bow("cellos", "D3:4 | F2:2 D3 | G2:4 | A2 | Bb2 | A2:2 D3 | C3:2 G2 | A2:4", bar=13, level=-26, dyn=[(13, .35), (20, .7)])
    s.chords("women", "Dm:4 | F:2 Dm | C:2 Gm | A:4", bar=17, low="D4", voices=2, level=-31, dyn=[(17, .2), (20, .5)], vowel="u", send=.7)
    # The first three tones come back. This time they climb.
    ost = lambda a, b, c: f"{a}:.5 {a} {b} {a} {c} {a} {b} {a}"; beat = " | ".join(ost(*x) for x in (("D3", "F3", "A3"), ("C3", "E3", "G3"), ("F2", "A2", "C3"), ("D3", "F3", "A3"), ("Bb2", "D3", "F3"), ("C3", "E3", "G3"), ("A2", "C3", "E3"), ("D3", "F3", "A3")))
    s.bow("cellos", beat, bar=21, level=-26, short=True, dyn=[(21, .35), (28, .8)], send=.25, name="cellos short"); s.bow("violas", beat, bar=25, up=12, level=-29, short=True, dyn=[(25, .4), (28, .8)], send=.25, name="violas short"); s.blow("solo_horn", RISING, bar=21, level=-21, dyn=[(21, .4), (28, .75)], send=.5); s.chords("pad", RISING_CHORDS, bar=21, low="D3", voices=4, level=-31, dyn=[(21, .3), (28, .7)]); s.machine("bass", "D2:4 | C2 | F1 | D2 | Bb1 | C2 | A1 | D2", bar=21, level=-26, dyn=[(21, .5), (28, .8)])
    s.hits("low", "X...|....|X...|..x.|X...|..x.|X.x.|X.xx", bar=21, level=-25, dyn=[(21, .5), (28, 1)]); s.hits("frame", "x..x..x.|x..x..x.|x..x..x.|x..x.xxx", bar=25, level=-29, dyn=[(25, .4), (28, .9)]); s.rise(29, 4, -27); s.rise(29, 6, -30, "rumble")
    # The sun.
    full = "D5:1 F5 E5 A5 | G5:2 F5:1 E5 | F5:1 A5 G5 C6 | A5:4, | Bb5:1.5 A5:.5 G5:1 F5 | E5:1 G5 C6:2 | A5:1.5 G5:.5 F5:1 E5 | D5:4,"; under = "Dm:4 | C:4 | F:4 | Dm:4 | Gm:4 | C:4 | Bb:3 A:1 | Dm:4"
    s.bow("high_violins", full, bar=29, level=-20.5, dyn=[(29, .8), (33, .95), (36, .7)], send=.45); s.bow("second", full, bar=29, up=-12, level=-25, dyn=.8, send=.4); s.blow("horns", "D4:4> | E4:2 G4 | A4:2 C5 | A4:4, | G4:2 Bb4 | C5:2 E4 | F4:3 E4:1 | F4:4,", bar=29, level=-23, dyn=[(29, .8), (33, .9), (36, .6)], send=.45); s.chords("women", under, bar=29, low="F4", voices=3, level=-25, dyn=[(29, .7), (36, .5)], vowel="A", send=.6); s.chords("men", under, bar=29, low="D3", voices=3, level=-27, dyn=[(29, .7), (36, .5)], vowel="O", send=.6)
    s.blow("low_brass", "D2+A2:4> | C2+G2 | F2+C3 | D2+A2 | G2+D3 | C2+G2 | Bb1+F2:3 A1+E2:1 | D2+A2:4", bar=29, level=-25, dyn=[(29, .7), (34, .85), (36, .5)]); s.machine("bass", "D2:4 | C2 | F1 | D2 | G1 | C2 | Bb1:3 A1:1 | D2:4", bar=29, level=-25); s.broken("cellos", under, "1 1 2 1 3 1 2 1", bar=29, low="D3", voices=3, level=-28, dyn=.8, how="bow", short=True, name="cellos short 2")
    s.hits("taiko", "X..x..x.|X..x.x..|X..x..x.|X.x.xxxx|X..x..x.|X..x.x..|X.x.X.x.|X.......", bar=29, level=-23, send=.35); s.hits("cymbal", "X...|....|....|....|X...|....|....|....", bar=29, level=-31); s.hits("boom", "X...", bar=29, level=-27)
    # And then somebody hums again. It is still early.
    s.sing("solo_woman", "D4:1.5 E4:.5 F4:2 | E4:1 C4 A3:2, | D4:1.5 C4:.5 A3:1 C4 | D4:4,", bar=39, level=-24, dyn=[(39, .45), (42, .35)], vowel="mumu", send=.5, breath=.18); s.pluck("zither", "D3:2 A3:1 D4 | A2:2 E3:1 A3 | F2:2 C3:1 F3 | D3:2 A3:1 D4 | D3:4 | D2:4", bar=39, level=-30, dyn=[(39, .5), (44, .3)], send=.45, pan=-.15); s.chords("violas", "Dm:4 | Dm:4 | Dm:4 | Am:4 | Bb:4 | D5:4 | D5:4 | D5:4", bar=37, low="D3", voices=2, level=-31, dyn=[(37, .5), (40, .3), (44, .15)], mute=True); s.machine("bass", "D2:32", bar=37, level=-30, dyn=[(37, .6), (44, .2)], attack=1, release=5)
    return s.mix(hall=(3.0, .4, .85))

@sound("title_dawn", "theme", loud=-16)
def title_dawn(r, take):
    """The first picture of all, from its quarter second on: a line is drawn, light runs down the sides of the pyramid, and at 1.93 the sun strikes. Then fourteen small panes of glass fall, and coal begins to glow."""
    x = blank(8.0); t = 1.93; put(x, tones.whoosh(r, 1.95, 200, 3200, 5000, .97, .5, -3, .1, (-.6, .4)), 0, -15); put(x, fade(synth(r, [Note(0, t, 38, .8), Note(.8, t, 50, .8), Note(1.0, t, 57, .7)], 3.4, "growl", lambda q: np.clip(.25 + .5 * q / t, 0, .8), bright=.2), .5, .4), 0, -9); put(x, swell(r, t), 0, -14)
    hit = blank(6.0); put(hit, _hit(r), 0, -2)
    for p, f, l in ((62, .8, -9), (69, .8, -10), (74, .9, -8), (78, .7, -12), (81, .8, -10)): put(hit, bowed(r, [Note(0, 2.6, p, f)], 4.5, "violins" if p > 70 else "cellos", lambda q: np.interp(q, [0, .1, 2.6], [.95, .85, .3]), attack=.05), 0, l)
    put(hit, blown(r, [Note(0, 1.9, 50, 1), ], 4, "low_brass", lambda q: np.interp(q, [0, 1.9], [.9, .35])), 0, -8); put(hit, blown(r, [Note(0, 1.9, 57, 1), ], 4, "horns", lambda q: np.interp(q, [0, 1.9], [.9, .35])), 0, -9); put(x, hit, t, 0)
    for i in range(14): put(x, pan(_tone("glass", (98, 93, 90, 86, 93, 86, 81, 90, 86, 78, 81, 74, 78, 74)[i], .6, i % 3), r.uniform(-.7, .7)), t + .08 + 1.1 * (i / 13) ** .85, -17 - .3 * i)
    put(x, fade(tones.fire(r, 2.6, .3), .8, 1.4), 2.6, -24); return echo(x, room(3.0, .4, .85, .022, "stage"), .3)[:n(8.4)] * curve([(0, 1), (6.4, 1), (8.4, 0)], 8.4)[:, None]
def _hit(r): return put(tones.boom(r, 4.0, 46, 1.6, .5, .1, 1, 0, 1), _drum("taiko", 1.0, 1), 0, -3)
