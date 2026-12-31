# The music of the game

Written with `score.py` in the files `music_*.py`, one function for each piece. The melodies that come back everywhere are in `themes.py`. Pieces of the group `music` are heard one at a time and the game leaves some silence between them. Those of the group `theme` are short and stand alone, and the music steps aside for them.

What it has to be: a chamber orchestra, a few voices and old machines in one large hall. Rome in space, painted dark and gold, seen from below by those who dig. Quiet enough to think, for a game in which a turn takes minutes. It has one idea at a time. It never sounds like a toy, a march from a parade ground, or a trailer, except where the table says so.

`name | file | seconds | LUFS | loop | when it is heard, and what it is`


The orchestra plays with recordings of real instruments, tone by tone. The head of `score.py` lists them, with the range of each. Fast repeated notes sound best with short=True (strings) or as notes shorter than .24 s (brass), and a tone of a solo instrument that repeats at once should differ in length or strength.

## Pieces (group music)

song_title | music_title | 162 | -19 | | The title page. The hour before sunrise over the mines: a hum far below, then the throne, then RISING climbs, then the sun.
song_court_1 | music_court | 150-180 | -21 | | A match, nothing presses. Morning in the palace: harp and few strings, SOVEREIGN in a gentle dress, politics as a game of chess.
song_court_2 | music_court | 150-180 | -21 | | The same mood, from the other side: felt piano, solo cello, and a second voice that never says all it knows. Slow, a little cold.
song_court_3 | music_court | 150-180 | -21 | | The same mood in three four time: an old dance of the Golds with lute, pizzicato and a high solo violin, with one wrong tone in each strain.
song_space | music_court | 180 | -23 | | The same mood, seen from far away: glass, pads, women's voices far away, almost no beat. Distances.
song_claim | music_court | 120-140 | -19 | | The player has claimed the seat of the Sovereign and has to hold it: SOVEREIGN complete and proud, but the bass does not come to rest.
song_war_1 | music_war | 130-150 | -19 | | A match at war. Low strings that walk in short strokes, taikos far back, horns with a call. Purposeful, not loud.
song_war_2 | music_war | 130-150 | -19 | | War that has lasted long: heavier and slower, low brass, men's voices, a lament of the solo viola in the middle.
song_threat | music_war | 100-120 | -19 | | A rival has claimed the seat and only a few turns are left: a clock of sticks and pizzicato, strings that crowd upwards, no way out at the end.
song_battle | music_war | 70-80 | -16 | loop | Films of battles, 6 to 20 seconds at a time, so it is all there from the first beat on: drums, short strings, low brass in blocks, one hard idea.
song_rain | music_war | 80-90 | -16 | loop | Films of the Iron Rain: thousands of soldiers fall from orbit in shells of steel. High choir and brass over a storm of drums. Terrible and beautiful. There from the first beat on.
song_duel | music_war | 80-90 | -18 | loop | Films of duels with razors: two solo strings against each other over a hand drum, much air, sudden stops.
song_rising_1 | music_rising | 130-150 | -20 | | The Rising is no longer a secret: RED, first hummed by one, then by many, frame drums and stamping feet, zither. It becomes RISING near the end.
song_rising_2 | music_rising | 130-150 | -20 | | The same mood, nearer to a riot: a driving zither and hand drums, men's voices, short calls and answers.
song_last | music_rising | 120-140 | -21 | | The House of the player has only one or two provinces left: a solo cello alone, then a few strings under it. Pride without hope, and still warm.
song_ashes | music_rising | 110-130 | -21 | | The Rising has won and nobody of the Golds is left: RISING very slow and quiet in the hands of one zither and one voice, over the empty halls. It is right, and it is sad.
song_rite | music_rising | 75-85 | -19 | loop | Films of the night before the Rain: an oath, blood in the palm, a priestess. A drone, men's voices in low fifths, one slow drum, a bell. There from the first beat on.
song_defeat | music_rising | 70-90 | -20 | | Heard once at the end of a match that has been lost: SOVEREIGN breaks off, the solo cello goes on without it and lets go.
song_triumph | music_crown | 75-85 | -17 | loop | Films of a Triumph, a victor who rides through the city on a chariot: bright brass, clapping hands, cymbals, bells, D major. There from the first beat on.
song_victory | music_crown | 90-110 | -18 | | Heard once at the end of a match that has been won: SOVEREIGN in major with everything there is, and near the end, very small, three tones of RED.

## Beds (group music, all loops, -27): under the voices of the news, so far back that nobody would call them music. No melody, nothing that asks to be heard, and nothing between 300 and 3000 Hz that covers a voice.

bed_society | music_beds | 50-60 | -27 | loop | The channel of the Society: strings with mutes and a harp, calm, official, as clean as marble.
bed_legions | music_beds | 45-60 | -27 | loop | The channel of the legions: a soft drum, low brass far away, order.
bed_circuit | music_beds | 45-60 | -27 | loop | The channel of money and gossip: a pulse of celesta and plucked strings over a soft bass, quick and smooth, 100 to 110 beats.
bed_net | music_beds | 45-60 | -28 | loop | The forbidden channel: a tape that turns, a low electric tone that wavers, a zither that is far away and out of tune.
bed_black | music_beds | 40-50 | -29 | loop | The screens are black because the Society has cut the signal: one cold tone, almost nothing.
bed_live | music_beds | 45-60 | -26 | loop | A report live from the place where it happens: ticking, a deep pulse, long low strings.
bed_live_taken | music_beds | 45-60 | -25 | loop | The same report after the Rising has broken into it: the pulse has become a heart, frame drum and hummed voices below.

## Short ones (group theme, no loops). All of them end by themselves and ring out in the hall.

title_dawn | music_title | 6.8 | -16 | The first picture of all.
veil | music_crown | 2.5-3 | -18 | The curtain between the menu and a match: low strings close, one deep bell. With one player, the motif of the House follows .5 seconds later.
hand_over | music_crown | 2.5-3 | -18 | The screen passes to the next player at the same computer: the same backwards, upwards. The motif of a House follows 1.2 seconds later, so it has to be nearly gone by then.
fallen | music_crown | 6-8 | -16 | A House is out of the match: a gong, SOVEREIGN's first three tones downwards in the low brass, silence.
fare_claim | music_crown | 5-7 | -15 | The first turn in which the player holds a claim to the seat of the Sovereign: a call of horns and trumpets, open at the end like a question.
fare_conquest | music_crown | 3.5-5 | -15 | A film ends well for the player: brass and drums, short and proud.
fare_standing | music_crown | 3-4 | -17 | The player holds more provinces than another House that was ahead a turn ago: horns and harp upwards.
fare_loss | music_crown | 4-5 | -17 | A film ends badly for the player: low strings and one horn, downwards, no self pity.
fare_rising | music_crown | 5-6 | -16 | The Rising is no longer a secret: frame drums, a hummed D F E A, a far crowd of voices.
end_good | music_crown | 7-9 | -14 | The match has been won, when the last page opens: the greatest moment of all. song_victory follows.
end_bad | music_crown | 7-9 | -15 | The match has been lost to another House: the same call, broken. song_defeat follows.
end_cold | music_crown | 7-9 | -15 | The Rising has won: RISING in unison of voices and drums, then a wind. song_ashes follows.
house_augustus, house_bellona, house_julii, house_lune, house_telemanus, house_raa | music_crown | 4-5 | -18 | The motif of each House as in `themes.HOUSES`, in its own colors, heard when a player chooses the House and at the beginning of a turn of theirs.
