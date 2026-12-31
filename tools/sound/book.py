"""The list of all sounds. Every recipe signs up here with @sound, and make.py cooks them.

@sound("rite_stamp", "film", loud=-13, takes=3)
def rite_stamp(r, take): return array

group: which volume of the game it follows and in which folder it lies: ui, map, film, hc, city, music, theme (fanfares and motifs).  loud: the loudness of its loudest .4 seconds in LUFS, or of the whole piece for loops and music.
takes: how many versions there are, so that a sound that comes often is never twice the same. The recipe gets the number of the take, from 0.  loop: it goes on for ever, so it must come out of dsp.ring or dsp.wrap.  rate: kilobits a second.
"""
import dataclasses, importlib, pathlib, sys
from dsp import *

@dataclasses.dataclass
class Sound:
    name: str; group: str; make: object; loud: float; takes: int; loop: bool; rate: int; peak: float; module: str
    def files(self): return [f"{self.group}/{self.name}{'' if self.takes == 1 else f'_{i + 1}'}.ogg" for i in range(self.takes)]
    def cook(self, take):
        x = stereo(np.asarray(self.make(rng(self.name, take), take), np.float32)); assert np.isfinite(x).all(), f"{self.name}: not a number"
        if not self.loop and self.group != "music": x = trim(high(x, 18, 2))
        return level(x, self.loud, self.peak, long=self.loop or self.group == "music")
ALL: dict[str, Sound] = {}
def sound(name, group, loud=-20.0, takes=1, loop=False, rate=0, peak=-1.5):
    def sign(f): assert name not in ALL, f"twice: {name}"; ALL[name] = Sound(name, group, f, loud, takes, loop, rate or (160 if loop or group == "music" else 144), peak, f.__module__); return f
    return sign
def load(only=None):
    """Reads all recipes, which are in the files fx_*.py and music_*.py beside this one, or only one of those files."""
    for f in sorted(HERE.glob("*.py")):
        if f.stem == only or not only and f.stem.startswith(("fx_", "music_")): importlib.import_module(f.stem)
    return ALL
