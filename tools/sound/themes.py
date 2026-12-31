"""The melodies that everything else in the game is made of. All of them were written for it. Whoever composes a piece takes them from here, in any key, speed and dress, so that the ear learns who is meant.

RED: the song of the people in the mines. It is hummed, by one voice, and it begins low and does not get far. RISING: the same three first tones, but this time they climb (D F E, and then up to A instead of down). SOVEREIGN: the throne and the order of the Colors, broad and even, with its eyes on the horizon.
"""
RED = "D4:1.5 E4:.5 F4:2 | E4:1 C4 A3:2, | D4:1.5 E4:.5 F4:1 G4 | A4:4, | Bb4:1.5 A4:.5 G4:1 F4 | E4:1 F4 C4:2, | D4:1.5 C4:.5 A3:1 C4 | D4:4,"
RED_CHORDS = "Dm:4 | Am:4 | Bb:4 | F:4 | Gm:4 | C:4 | Am:4 | Dm:4"
RISING = "D4:1 F4 E4 A4 | G4:2 F4:1 E4 | F4:1 A4 G4 C5 | A4:4, | Bb4:1 D5 C5 F5 | E5:2 D5:1 C5 | D5:1 C5 A4 C5 | D5:4,"
RISING_CHORDS = "Dm:4 | C:4 | F:4 | Dm:4 | Bb:4 | C:4 | Am:4 | Dm:4"
SOVEREIGN = "D4:3 E4:1 | F4:2 A4 | G4:3 F4:1 | E4:4, | F4:3 G4:1 | A4:2 D5 | C5:1.5 Bb4:.5 A4:1 G4 | A4:4,"
SOVEREIGN_CHORDS = "Dm:4 | F:2 Dm | Gm:4 | A7sus4:2 A | Bb:4 | F/A:2 Dm | C:2 Gm | A:4"

# Each House has a few tones of its own, two bars of four beats. (melody, chords, key)
HOUSES = dict(
    augustus=("D4:.75 D4:.25 A4:1.5> F#4:.5 A4:1 | D5:4>", "D:4 | G:1 D:3", "D"),               # a lion: proud, bright brass, the fifth and then the octave
    bellona=("G4:.5' D5:.5' Bb4:.5' G4:.5' Eb5:1.5> D5:.5 | G5:4>", "Gm:2 Eb | Gm:4", "Gm"),      # an eagle: strings that march, and strike down from above
    julii=("F4:.5 A4 C5 E5 D5:1 C5 | A5:4", "Fmaj7:2 Bb6:2 | Fmaj7:4", "F"),                     # silk and silver: a harp, light as money that is not counted
    lune=("B4:2 F#5:1 E5 | C#5:4", "Bm:2 F#m | A6:4", "Bm"),                                     # the moon: glass and far voices, cold and correct
    telemanus=("C4:1 F4:.5 G4 A4:1 C5 | F4:4>", "F:3 C:1 | F:4", "F"),                           # a hunt with drums, warm horns, a large family
    raa=("E4:2 F4:1 E4 | B3:4", "Em:4 | Em:4", "Em"))                                            # dust and ice: few strings, dry, half a tone that never settles
