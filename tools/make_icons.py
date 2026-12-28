"""Writes the white SVG icons used by the game from the game-icons.net set (npm package @iconify-json/game-icons).

usage: python make_icons.py path/to/icons.json path/to/assets/icons
"""
import json, pathlib, sys
ICONS = {
    "credits": "two-coins", "helium": "atom-core", "influence": "tied-scroll", "standing": "laurels", "command": "vertical-banner",
    "legion": "centurion-helmet", "fort": "white-tower", "mine": "mine-wagon", "market": "trade", "rising": "sickle",
    "recruit": "barracks", "march": "walking-boot", "attack": "crossed-swords", "rain": "burning-meteor", "informants": "spyglass", "crackdown": "mailed-fist",
    "relief": "wheat", "court": "rose", "parley": "peace-dove", "duel": "fencer", "war": "sword-clash", "reform": "scroll-unfurled", "claim": "imperial-crown",
    "loyalty": "hearts", "fear": "dread-skull", "praetor": "crested-helmet", "spymaster": "hooded-figure", "heir": "sharp-crown",
    "cunning": "semi-closed-eye", "blade": "plain-dagger", "reward": "jewel-crown", "bribe": "receive-money", "appoint": "stairs-goal",
    "news": "newspaper", "circle": "throne-king", "rivals": "flying-flag", "menu": "cog", "save": "save", "solar": "orbit", "map": "treasure-map", "globe": "globe",
    "lock": "padlock", "endturn": "hourglass", "help": "white-book", "exit": "exit-door", "ship": "spaceship", "dock": "space-needle", "check": "check-mark", "close": "cancel",
    "sell": "receive-money", "world": "ringed-planet", "minor": "greek-temple", "hidden": "one-eyed", "undo": "return-arrow", "load": "load", "play": "play-button",
    "gold": "crown", "silver": "scales", "copper": "quill-ink", "blue": "ship-wheel", "gray": "spartan-helmet", "red": "mining-helmet",
    "sigil_augustus": "lion", "sigil_bellona": "eagle-emblem", "sigil_julii": "barbed-sun", "sigil_lune": "moon", "sigil_telemanus": "fox-head", "sigil_raa": "ringed-planet",
    "dice": "perspective-dice-six-faces-random", "trash": "trash-can",
}
src = json.load(open(sys.argv[1]))["icons"]; out = pathlib.Path(sys.argv[2]); out.mkdir(parents=True, exist_ok=True)
for name, key in ICONS.items():
    if key not in src: print("missing", name, key); continue
    body = src[key]["body"].replace("currentColor", "#fff")
    (out / f"{name}.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" viewBox="0 0 512 512">{body}</svg>\n')
