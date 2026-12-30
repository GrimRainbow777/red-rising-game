"""Pictures of the clothes, to judge them: heavy python3 dress_sheet.py OUT.png [name who outfit house [word=value ...]] : one outfit in the studio of the portraits, on a plain head.

dress_sheet.py ALL DIR [turn= spp= scale= ...] : every outfit into DIR, four for every place in the queue (those that are there already are left alone).
dress_sheet.py SOME DIR NAME NAME .. [turn= ...] : these outfits, in one go."""
import math, subprocess, sys, time, warnings
warnings.filterwarnings("ignore")
import dress, dress_stuff as M
from dress_form import base

PILOT = [("augustus_uniform", "gold_man", "uniform", "augustus", {}), ("augustus_armor", "gold_man", "armor", "augustus", {}), ("bellona_caped", "gold_man", "caped", "bellona", {}), ("bellona_armor", "gold_woman", "armor", "bellona", {}), ("julii_gown", "gold_woman", "gown", "julii", {}), ("julii_armor", "gold_woman", "armor", "julii", {}), ("lune_gown", "gold_woman", "gown", "lune", {}), ("lune_uniform", "gold_woman", "uniform", "lune", {}), ("lune_toga", "gold_man", "toga", "lune", dict(suit="#1a1522")),
    ("telemanus_mantle", "gold_man", "mantle", "telemanus", dict(under="leather")), ("raa_rimcoat", "gold_man", "rimcoat", "raa", {}), ("red_overalls", "red_man", "overalls", "red", {}), ("orange_overalls", "red_man", "overalls", "orange", dict(towel=False)), ("gray_combat", "gold_man", "combat", "gray", {}), ("white_hood", "copper_man", "hood", "white", {}), ("yellow_medic", "copper_man", "medic", "yellow", {}),
    ("green_tech", "blue_woman", "tech", "green", {}), ("blue_pilot", "blue_woman", "pilot", "blue", {}), ("brown_livery", "red_man", "livery", "augustus", {}), ("obsidian_hide", "obsidian_man", "obsidian", "obsidian", {}), ("silver_brocade", "copper_man", "brocade", "silver", {}), ("copper_clerk", "copper_man", "clerk", "copper", {}), ("violet_coat", "gold_woman", "violet", "violet", {}), ("rising_rebel", "red_man", "rebel", "rising", {})]


def picture(out, who, what, house, words, turn=-18, spp=32, scale=.85, **studio_words):
    import bpy, studio
    t = time.time(); studio.scene(); b = base.load(base.sample(who)); d = dress.wear(b, what, house, **words); g = M.G("skin"); g.set(Base_Color=(.55, .33, .23, 1), Roughness=.45, Subsurface_Weight=.12, Subsurface_Radius=(.01, .004, .002), Subsurface_Scale=1.); b.obj.data.materials.append(g.mat); r = bpy.data.objects.new("root", None); bpy.context.scene.collection.objects.link(r); r.rotation_euler[2] = math.radians(turn)
    for o in [b.obj, *d.objects]: o.parent = r
    studio.camera(**studio_words); studio.lights(); s = bpy.context.scene; s.render.image_settings.file_format = "PNG"; s.render.film_transparent = False; s.world.node_tree.nodes["Background"].inputs[0].default_value = (.045, .05, .06, 1); s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"; t2 = time.time(); studio.shoot(out, spp, scale=scale); print(f"{out}: built {t2 - t:.0f}s, rendered {time.time() - t2:.0f}s", flush=True)


if __name__ == "__main__":
    if sys.argv[1] == "ALL":
        import pathlib
        todo = [p[0] for p in PILOT if not pathlib.Path(sys.argv[2], p[0] + ".png").exists()]
        for i in range(0, len(todo), 4): subprocess.run(["heavy", sys.executable, __file__, "SOME", sys.argv[2], *todo[i:i + 4], *sys.argv[3:]], check=False)
    elif sys.argv[1] == "SOME":
        c = {k: eval(v) for k, v in (x.split("=") for x in sys.argv[3:] if "=" in x)}
        for n, who, what, house, words in PILOT:
            if n in sys.argv[3:]: picture(f"{sys.argv[2]}/{n}.png", who, what, house, words, **c)
    else:
        out, *a = sys.argv[1:]; w = {}
        for x in [x for x in a if "=" in x]:
            k, v = x.split("=", 1)
            try: v = eval(v)
            except Exception: pass
            w[k] = v
        a = [x for x in a if "=" not in x]; n, who, what, house, words = next(p for p in PILOT if p[0] == a[0]) if len(a) == 1 else ("", *a, {}); c = {k: w.pop(k) for k in ("turn", "spp", "scale", "size", "top") if k in w}; picture(out, who, what, house, {**words, **w}, **c)
