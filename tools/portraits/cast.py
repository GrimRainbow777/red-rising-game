"""The casting list: everybody who appears in the game, by the name of the picture. All of them are invented.

    cast.person("lune_f4") -> head.Person       cast.jobs() -> [(name, mood)] in the order in which the pictures are needed

Each line picks a number (the face), age, skin, hair and clothes by hand. people.make() turns the number into a face, people.clothe() fills in what is not said here."""
import dataclasses
import people
from people import SKINS, TONE

F, S, D, H = "loyal", "loyal", "doubtful", "hostile"
ALL = dict(loyal=1, doubtful=1, hostile=1)
def armor(**k): return dict(dress="armor", dress_opt=k)
def caped(u="uniform", **k): return dict(dress="caped", dress_opt=dict(under=u, **k))
def coat(cut="guard", **k): return dict(dress="uniform", dress_opt=dict(cut=cut, **k))
def toga(**k): return dict(dress="toga", dress_opt=k)
def gown(**k): return dict(dress="gown", dress_opt=k)
def mantle(u="uniform", **k): return dict(dress="mantle", dress_opt=dict(under=u, **k))
def rim(**k): return dict(dress="rimcoat", dress_opt=k)

# name: seed, age, skin (index into people.SKINS), hair, tone, clothes, more. more: beard, ornament, shape (added to the face), any field of head.Person
AWAKE = {"eye-height2": .35, "eye-height3": .25, "mouth-angles": .35}                            # years close the lids and pull at the mouth: against that
P = {}
def house(h, **who):
    for k, (seed, age, skin, hair, tone, dress, *more) in who.items(): P[f"{h}_{k}"] = dict(color="gold", house=h, seed=seed, male=k[0] == "m", age=age, skin=skin, hair=hair, tone=tone, dress=dress, more=more[0] if more else {})

house("augustus",
    m1=(101, 26, 1, "swept", "ash_gold", armor(), dict(ornament="laurel")), m2=(102, 38, 2, "slick", "bronze", caped("armor"), dict(beard="short_full")), m3=(143, 52, 1, "slick", "ash_gold", coat("guard", medals=True), dict(beard="stubble", shape={"cheek-volume": -.5, "cheek-bones": .4, "nose-hump": .3, **AWAKE})),
    m4=(104, 23, 0, "curly", "honey", caped(), dict(stubble=.03)), m5=(105, 41, 3, "side_part", "bronze", coat("court"), dict(beard="pointed")), m6=(106, 71, 1, "thin", "gray_blond", toga()),
    f1=(111, 35, 1, "chignon", "ash_gold", armor()), f2=(112, 24, 2, "braid", "honey", caped("armor"), dict(shape={"head-scale-horiz": -.35, "chin-width": -.35, "cheek-volume": -.25})), f3=(113, 51, 0, "undercut", "ash_gold", coat("guard", cord=True)),
    f4=(114, 27, 0, "jaw", "honey", gown()), f5=(115, 40, 3, "braided_crown", "bronze", coat("court")), f6=(116, 68, 1, "half_up", "gray_blond", toga()))
house("bellona",
    m1=(201, 27, 1, "curly", "honey", armor()), m2=(202, 36, 3, "curly", "bronze", caped("armor"), dict(beard="short_full")), m3=(203, 50, 1, "swept", "ash_gold", coat("hussar", medals=True), dict(beard="moustache")),
    m4=(224, 22, 2, "curly", "ash_gold", coat("hussar"), dict(stubble=.02)), m5=(205, 43, 1, "shoulder", "honey", caped(), dict(beard="stubble", shape={"cheek-volume": -.3, "head-fat": -.3})), m6=(206, 69, 2, "side_part", "gray_blond", toga(), dict(beard="full")),
    f1=(211, 32, 1, "long_curls", "honey", armor()), f2=(212, 24, 3, "braid", "bronze", caped("armor")), f3=(213, 52, 2, "chignon", "ash_gold", coat("hussar")),
    f4=(214, 26, 0, "half_up", "honey", gown()), f5=(215, 39, 2, "long_curls", "bronze", caped()), f6=(216, 66, 1, "braided_crown", "gray_blond", toga()))
house("julii",
    m1=(331, 28, 4, "swept", "bronze", armor(), dict(shape={"cheek-volume": -.5, "head-fat": -.35, "cheek-bones": .3})), m2=(302, 37, 5, "coils", "dark_brown", caped("armor"), dict(beard="stubble")), m3=(303, 49, 3, "slick", "bronze", coat("night"), dict(beard="pointed", shape=AWAKE)),
    m4=(304, 24, 3, "shoulder", "bronze", coat("night"), dict(stubble=.02)), m5=(305, 40, 4, "side_part", "honey", toga(), dict(beard="moustache")), m6=(306, 67, 4, "wreath", "gray_blond", toga(), dict(beard="full")),
    f1=(311, 34, 4, "braid", "bronze", armor()), f2=(312, 25, 3, "undercut", "honey", armor()), f3=(313, 50, 5, "jaw", "dark_brown", coat("night")),
    f4=(314, 28, 3, "long_waves", "bronze", gown()), f5=(315, 38, 5, "chignon", "dark_brown", gown()), f6=(316, 65, 4, "straight", "gray_blond", gown()))
house("lune",
    m1=(431, 29, 1, "shoulder", "white_gold", armor(), dict(shape={"cheek-volume": -.4, "head-fat": -.3})), m2=(402, 38, 1, "slick", "white_gold", caped("armor")), m3=(403, 53, 0, "side_part", "white", coat("court", medals=True), dict(beard="pointed")),
    m4=(404, 23, 0, "straight", "white_gold", coat("court"), dict(ornament="circlet", stubble=0.)), m5=(405, 42, 4, "cropped", "white_gold", toga()), m6=(406, 73, 0, "bald", "white", toga(), dict(beard="long_beard")),
    f1=(411, 33, 0, "braided_crown", "white_gold", armor()), f2=(412, 25, 1, "undercut", "white_gold", caped("armor")), f3=(413, 51, 0, "chignon", "white", coat("court")),
    f4=(414, 26, 0, "straight", "white_gold", gown(), dict(ornament="crescent")), f5=(415, 39, 4, "long_waves", "white_gold", gown()), f6=(416, 70, 1, "jaw", "white", toga()))
house("telemanus",
    m1=(501, 27, 1, "cropped", "red_gold", armor(), dict(beard="short_full")), m2=(502, 39, 2, "bald", "red_gold", mantle("armor"), dict(beard="braided")), m3=(503, 51, 1, "crest", "rust", armor(), dict(beard="full")),
    m4=(504, 23, 1, "swept", "red_gold", mantle(), dict(stubble=.2)), m5=(505, 42, 3, "shoulder", "red_gold", coat("plastron"), dict(beard="forked")), m6=(506, 70, 2, "bald", "gray_blond", mantle(), dict(beard="long_beard")),
    f1=(511, 34, 1, "half_up", "red_gold", armor(), dict(ornament="rings")), f2=(512, 24, 2, "two_braids", "rust", mantle("armor")), f3=(513, 50, 1, "braid", "red_gold", coat("plastron")),
    f4=(514, 26, 1, "long_curls", "red_gold", mantle()), f5=(515, 40, 3, "long_waves", "rust", coat("plastron")), f6=(516, 67, 2, "braided_crown", "gray_blond", mantle()))
house("raa",
    m1=(601, 28, 2, "spikes", "ash_gold", armor()), m2=(602, 40, 3, "tied", "bronze", armor(), dict(beard="short_full", shape={"head-scale-horiz": -.35, "nose-width2": -.4, "nose-width3": -.3, "cheek-volume": -.3})), m3=(603, 52, 1, "cropped", "ash", caped("armor"), dict(beard="stubble", shape={**AWAKE, "head-scale-horiz": -.2, "cheek-volume": -.3})),
    m4=(604, 24, 1, "shoulder", "honey", rim(), dict(stubble=.1)), m5=(605, 38, 4, "ice_braid", "bronze", rim(scarf=False), dict(shape={"mouth-scale-horiz": .6, "nose-scale-vert": -.4, "chin-height": -.4, "head-scale-vert": -.2})), m6=(606, 72, 2, "topknot", "gray_blond", rim(), dict(beard="long_beard")),
    f1=(611, 36, 3, "undercut", "bronze", armor()), f2=(612, 25, 1, "two_braids", "ash_gold", armor()), f3=(613, 50, 2, "cropped", "ash", caped("armor")),
    f4=(614, 23, 2, "braid", "honey", rim()), f5=(615, 41, 1, "jaw", "bronze", rim(scarf=False)), f6=(616, 69, 3, "straight", "gray_blond", rim()))
house("gold")
BLACK = dict(pal=dict(cloth="#1f1e22", lining="#5a4a24", accent="#6b5522"))
P |= {f"gold_{i + 1}": dict(color="gold", house="", seed=s, male=bool(i % 2), age=a, skin=k, hair=h, tone=t, dress=d, more=m) for i, (s, a, k, h, t, d, m) in enumerate((
    (701, 31, 4, "chignon", "bronze", gown(), {}), (702, 45, 1, "side_part", "ash_gold", coat("guard"), dict(ornament="laurel")), (703, 54, 1, "straight", "ash_gold", coat("court"), {}), (704, 27, 2, "swept", "honey", caped(), dict(ornament="laurel"))))}

def folk(c, *who, **every):
    """Odd numbers are women, even numbers men."""
    for i, (seed, age, skin, hair, tone, *more) in enumerate(who): m = {**every, **(more[0] if more else {})}; P[f"{c}_{i + 1}"] = dict(color=c, house="", seed=seed, male=bool(i % 2), age=age, skin=skin, hair=hair, tone=tone, dress={k: m.pop(k) for k in ("dress", "dress_opt") if k in m}, more=m)
folk("silver", (11, 34, 1, "chignon", "silver"), (12, 48, 1, "slick", "silver", dict(beard="pointed")), (13, 61, 4, "jaw", "silver"), (14, 67, 0, "thin", "silver", dict(beard="moustache")))
folk("white", (21, 58, 0, "cropped", "white", dict(dress="hood", dress_opt=dict(up=True))), (22, 72, 0, "bald", "white", dict(beard="long_beard", dress="hood", dress_opt=dict(up=True, low=.046))), (23, 31, 4, "straight", "white", dict(dress="hood", dress_opt=dict(up=False))), (24, 45, 1, "bald", "white", dict(dress="hood", dress_opt=dict(up=False))))
folk("copper", (31, 37, 1, "braided_crown", "copper"), (32, 52, 1, "side_part", "copper", dict(beard="moustache")), (33, 59, 3, "chignon", "copper"), (34, 30, 0, "slick", "copper"))
folk("blue", (41, 29, 0, None, None), (42, 38, 1, None, None), (43, 52, 4, None, None), (44, 25, 6, None, None))
folk("yellow", (51, 41, 2, "half_up", "honey"), (52, 57, 1, "thin", "ash_gold"), (53, 28, 5, "jaw", "dark_brown"), (54, 36, 1, "side_part", "ash_gold", dict(beard="short_full")))
folk("green", (61, 26, 0, "undercut", "black_green"), (62, 31, 1, "spikes", "black_green"), (63, 44, 3, "twin_knots", "black_green"), (64, 23, 0, "crest", "black_green"))
folk("violet", (71, 30, 1, "undercut", "violet"), (72, 42, 0, "crest", "lilac"), (73, 55, 6, "two_braids", "lilac"), (74, 26, 2, "shoulder", "violet"))
folk("orange", (81, 38, 2, "jaw", "rust"), (82, 49, 3, "cropped", "copper", dict(beard="moustache")), (83, 25, 1, "jaw", "copper"), (84, 60, 2, "thin", "rust", dict(beard="full")))
folk("gray", (91, 33, 2, "cropped", "ash"), (92, 44, 1, "cropped", "ash", dict(beard="stubble")), (93, 27, 5, "undercut", "ash"), (94, 56, 3, "cropped", "ash", dict(beard="short_full")))
folk("brown", (1, 45, 3, "braided_crown", "dark_brown"), (2, 58, 4, "side_part", "ash"), (3, 24, 5, "chignon", "dark_brown"), (4, 33, 2, "cropped", "dark_brown"))
folk("obsidian", (1, 40, 0, "two_braids", "white"), (2, 34, 0, "ice_braid", "white", dict(beard="full")), (3, 62, 1, "undercut", "white"), (4, 55, 0, "bald", "white", dict(beard="forked")))
folk("pink", (1, 24, 0, "long_waves", "pink_blond", dict(dress="gown", dress_opt={})), (2, 25, 1, "curly", "pink_blond"), (3, 23, 4, "chignon", "pink_blond", dict(dress="livery", dress_opt=dict(silk=True))), (4, 26, 0, "shoulder", "pink_blond"))
folk("red", (1, 32, 1, "tied", "rust", dict(dress="overalls", dress_opt={})), (2, 36, 2, "cropped", "rust", dict(beard="short_full", dress="overalls", dress_opt={})), (3, 57, 2, "braid", "rust", dict(dress="rebel", dress_opt={})), (4, 22, 1, "curly", "rust", dict(beard="stubble", dress="rebel", dress_opt={})))

def one(name, color, male, seed, age, skin, hair, tone, dress, **more): P[name] = dict(color=color, house="", seed=seed, male=male, age=age, skin=skin, hair=hair, tone=tone, dress=dress, more=more)
one("speaker_amarant", "violet", False, 801, 33, 1, "long_waves", "violet", dict(dress="violet", dress_opt={}), pose=(-7, 5, 1.5, 1), lips="#9c4468")
one("speaker_pell", "violet", True, 802, 61, 0, "slick", "lilac", dict(dress="brocade", dress_opt=dict(chain=True)), pose=(9, -6, 2, -2), beard="pointed")
one("speaker_harrow", "gray", True, 803, 47, 2, "cropped", "ash", dict(dress="combat", dress_opt={}), pose=(-10, 6, 0, 0), beard="stubble")
one("speaker_flamma", "pink", True, 804, 29, 1, "shoulder", "pink_blond", dict(dress="violet", dress_opt=dict(wing=True)), pose=(12, -9, 3, 3), ink=people.gild, ink_color="#a8325e", ink_alpha=.85)
one("speaker_lorne", "silver", False, 805, 49, 1, "jaw", "silver", dict(dress="brocade", dress_opt={}), pose=(-9, 6, 0, -1))
one("speaker_table1", "gold", True, 806, 55, 2, "swept", "ash_gold", dict(dress="toga", dress_opt={}), pose=(10, -8, 2, 0), beard="short_full")
one("speaker_table2", "copper", False, 807, 44, 1, "jaw", "copper", dict(dress="clerk", dress_opt={}), pose=(-12, 8, 0, 2))
one("speaker_table3", "white", True, 808, 70, 4, "bald", "white", dict(dress="hood", dress_opt=dict(up=False)), pose=(8, -5, 0, 0))
one("speaker_table4", "green", False, 811, 27, 0, "undercut", "black_green", dict(dress="tech", dress_opt={}), pose=(-10, 7, 0, 2))
one("speaker_throne", "gold", False, 809, 36, 1, "chignon", "white_gold", coat("court"), pose=(-6, 3, 2.5, 0), ornament="laurel", house="lune")
one("speaker_helm", "red", True, 810, 40, 2, None, None, dict(dress="rebel", dress_opt={}), pose=(-9, 5, -2, 0), helm=True, pal=dict(accent="#8a7a5c", cloth="#2b2a28"))
one("steward_copper", "copper", True, 23, 72, 1, "wreath", "gray_blond", dict(dress="clerk", dress_opt={}), pose=(-14, 6, 0, 2))
one("steward_pink", "pink", False, 812, 24, 0, "half_up", "pink_blond", dict(dress="livery", dress_opt={}), pose=(13, -8, 1, 2))

GROUND = dict(augustus=17, julii=17, gray=14, green=14, blue=13, brown=14, telemanus=14, bellona=12, raa=8, obsidian=10, lune=5, white=2, yellow=3, orange=7, red=8, copper=11, silver=9, violet=8, pink=8)     # how much light the clothes need
FACE = dict(                                                                                   # the choice of the judges, lune_f4=3. Who is not here has the face of try 0
    augustus_f1=4, augustus_f2=2, augustus_f3=4, augustus_f4=2, augustus_f5=2, augustus_f6=2, augustus_m1=4, augustus_m3=5, augustus_m5=2, augustus_m6=2,
    bellona_f2=4, bellona_f3=9, bellona_f4=3, bellona_f5=5, bellona_f6=3, bellona_m1=1, bellona_m2=2, bellona_m4=5, bellona_m5=2,
    blue_1=2, blue_2=1, blue_3=2, blue_4=3,
    brown_1=5, brown_2=3, brown_4=1,
    copper_1=5, copper_4=2,
    gold_2=2, gold_3=5, gold_4=2,
    gray_1=5, gray_2=5, gray_4=3,
    green_1=4, green_2=1, green_3=5, green_4=2,
    julii_f1=5, julii_f2=2, julii_f3=2, julii_f5=3, julii_f6=3, julii_m1=4, julii_m2=4, julii_m4=1, julii_m5=1, julii_m6=1,
    lune_f1=5, lune_f2=5, lune_f3=3, lune_f4=3, lune_f6=5, lune_m1=5, lune_m2=2, lune_m3=5, lune_m4=2, lune_m5=3,
    obsidian_1=5, obsidian_2=1, obsidian_3=2,
    orange_1=4, orange_2=4, orange_3=1, orange_4=5,
    pink_1=4, pink_2=4, pink_3=3, pink_4=2,
    raa_f1=2, raa_f3=3, raa_f4=3, raa_f5=4, raa_f6=1, raa_m1=1, raa_m2=2, raa_m3=3, raa_m4=2, raa_m6=1,
    red_2=2, red_3=2, red_4=5,
    silver_1=1, silver_2=1, silver_3=1, silver_4=4,
    speaker_flamma=1, speaker_harrow=1, speaker_pell=2, speaker_table1=2, speaker_table2=1, speaker_table3=4, speaker_table4=2, speaker_throne=4,
    steward_copper=2, steward_pink=2,
    telemanus_f1=2, telemanus_f3=3, telemanus_f4=1, telemanus_f5=1, telemanus_m1=3, telemanus_m3=4, telemanus_m4=4, telemanus_m6=3,
    violet_1=1, violet_3=2, violet_4=4,
    white_1=2, white_2=4, white_3=1, white_4=1,
    yellow_1=5, yellow_3=2)
def person(key, turn=None):
    """turn: number of a try (name~3), None for the face that was chosen."""
    q = P[key]; c, h, more = q["color"], q["house"], dict(q["more"]); p = people.make(c, q["seed"], q["male"], q["age"], more.pop("house", h), tone=q["skin"]); own = p.house; wear = dict(p.wear)
    p = people.clothe(p, "politico"); w = p.wear; w["hair"], w["tone"] = q["hair"], q["tone"]; w.pop("beard", None); w.pop("ornament", None); w |= q["dress"]
    if q["hair"] is None: w.pop("hair"); w.pop("tone")
    else: p.hair = TONE[q["tone"]]
    for k in ("beard", "ornament", "pal", "house", "hair_opt", "kind", "beard_tone", "helm"):
        if k in more: w[k] = more.pop(k)
    if w.get("beard") not in (None, "stubble"): p.stubble = .1
    p.turn = FACE.get(key, 0) if turn is None else turn; mates = [k for k in P if k.rsplit("_", 1)[0] == key.rsplit("_", 1)[0] and P[k]["male"] == q["male"]]; j = mates.index(key); people.differ(p, people.deal(len(mates), sum(map(ord, key.rsplit("_", 1)[0])) * 2 + q["male"] + 997 * p.turn)[j]); p.kinds = people.kinds(p, j, sum(map(ord, key.rsplit("_", 1)[0])) * 2 + q["male"] + 5)      # nobody looks like his neighbor
    if p.brow: people.brows(p, (people.MANS if q["male"] else people.WOMANS)[(j + sum(map(ord, h or c))) % 6])
    if p.age >= 60: p.shape = {**p.shape, **{k: (.7 if p.male else .4) * v + p.shape.get(k, 0) for k, v in AWAKE.items()}}
    if p.age > 44: a = min((p.age - 44) / 25, 1) * (.35 if p.male else .55); p.shape = {**p.shape, **{k: p.shape.get(k, 0) - a for k in ("mouth-upperlip-volume", "mouth-lowerlip-volume", "mouth-upperlip-height", "mouth-lowerlip-height")}}      # the years make the lips thin
    if p.turn: p.first = person(key, 0).shape
    p.name = key; p.wear = w; p.shape = {**p.shape, **{k: v + p.shape.get(k, 0) for k, v in more.pop("shape", {}).items()}}; p.valet = GROUND.get(own or c, 16)
    if w.get("dress") == "toga" and own == "lune": p.valet = 11
    if c == "gold" and p.age >= 48: p.folds = {k: v + p.folds.get(k, 0) for k, v in dict(nose=.25, brow=.2, crow=.3, glabella=.15).items()}      # lines that tell of decisions, not of tired nights
    if q["tone"] in ("white", "silver", "gray_blond", "white_gold", "lilac") and not p.brow_hex: p.brow_hex = dict(white="#97908a", silver="#80848a", gray_blond="#8d8068", white_gold="#8f7448", lilac="#7a6490")[q["tone"]]
    i = list(k for k in P if k.rsplit("_", 1)[0] == key.rsplit("_", 1)[0]).index(key); a = 1 if (i + (i // 6)) % 2 else -1; t = (17, 25, 12, 21, 15, 28)[i % 6]; p.pose = (a * t, -a * (3 + (5 * i) % 9), (1.5, .5, 1, 0, 2, -.5)[i % 6], (0, 1.5, -1.5, 2.5, 0, -2)[i % 6])     # half of them look to the left, nobody stands like his neighbor
    for k, v in more.items(): setattr(p, k, v)
    p.close = dict(obsidian=.88 if p.male else .92, telemanus=.94 if p.male else 1.).get(own or c, 1.)                         # giants
    if key.startswith("speaker_"): p.frame = (784, 768)                                        # the HC shows them cut out, with whole shoulders
    return p

HOUSES = ("augustus", "bellona", "julii", "lune", "telemanus", "raa")
THREE = ("red", "copper", "silver", "pink", "gray", "obsidian")
def jobs():
    """[(name, [moods])], the most important first: everybody with the mood they are seen in most, then the others. Colors who are not THREE are only shown doubtful and hostile."""
    h = [f"{h}_{x}{i}" for i in range(1, 7) for x in "mf" for h in HOUSES]; sp = [k for k in P if k.startswith("speaker_")]; st = ["steward_copper", "steward_pink"]; g = [f"gold_{i}" for i in range(1, 5)]; c = [k for k in P if k not in h + sp + st + g]; loyal = lambda k: k.split("_")[0] in THREE
    return [(k, ["loyal"]) for k in h + sp + st + g] + [(k, ["loyal" if loyal(k) else "doubtful"]) for k in c] + [(k, ["doubtful", "hostile"]) for k in st + h + g] + [(k, ["doubtful", "hostile"] if loyal(k) else ["hostile"]) for k in c]
