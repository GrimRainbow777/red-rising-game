"""Compares the names of sounds in three places: the recipes, the files in assets/sound, and the code in src that plays them. A wrong name is only silence in the game, so nobody would notice it.

    python names.py        ends with "every name fits", or says which ones do not
"""
import re, sys, pathlib
import book, dsp

# Names that the code puts together from parts, such as "at_" and the name of a world.
BUILT = r"(at|caste|speak|say|hc_(sting|cut|plate|voice|note)|house|fare|end|bed|act|ask|own|ord|fest|law)_|ui_crack_|duel_|song_"

# The moods of the HC, and two kinds of question. They are no sounds.
MOODS = dict.fromkeys("hc_black hc_circuit hc_legions hc_live hc_live_taken hc_net hc_society song_place song_spreads".split())

def main():
    all, sound = book.load(), dsp.GAME / "assets" / "sound"; bad = 0
    def tell(what, names):
        nonlocal bad
        if names: bad += len(names); print(f"{what}: {' '.join(sorted(names))}")
    want = {f for s in all.values() for f in s.files()}; have = {p.relative_to(sound).as_posix() for p in sound.rglob("*.ogg")}
    tell("a recipe without its file", want - have); tell("a file without a recipe", have - want)
    listed = set(re.findall(r'\["(\w+)"\] = new', (dsp.GAME / "src" / "SoundList.cs").read_text("utf8"))); tell("not in SoundList.cs, run make.py", set(all) - listed); tell("in SoundList.cs, but there is no recipe", listed - set(all))
    code = {p.name: p.read_text("utf8") for p in (dsp.GAME / "src").glob("*.cs") if p.name != "SoundList.cs"}; heads = "|".join(sorted({n.split("_")[0] for n in all})); said = {}
    for name, text in code.items():
        for m in re.finditer(rf'"((?:{heads})_[a-z0-9_]*[a-z0-9])(?:#\d*)?"', text): said.setdefault(m[1], set()).add(name)
    # Pictures and moods have names like these too, so only the files that are about sound count, and what is given to Sfx itself.
    tell("the code plays it, but there is no recipe", {f"{n} ({', '.join(sorted(w))})" for n, w in said.items() if n not in all | MOODS and any(re.search(r"Sound\.cs|Music\.cs", f) or re.search(rf'Sfx\.\w+\("{n}[#"]', code[f]) for f in w)})
    whole = "\n".join(code.values()); quiet = [n for n in all if n not in said and f'"{n}"' not in whole and not re.match(BUILT, n)]
    if quiet: print(f"nobody seems to play: {' '.join(sorted(quiet))}")
    print(f"{len(all)} recipes, {len(have)} files, {len(said)} names in the code: " + (f"{bad} BAD" if bad else "every name fits")); return bad

if __name__ == "__main__": sys.exit(1 if main() else 0)
