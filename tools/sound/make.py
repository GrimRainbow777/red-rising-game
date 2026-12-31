"""Cooks the sounds of the game.

usage: python make.py [NAME or GROUP ..] [file=fx_ui] [out=FOLDER] [jobs=N] [look=FOLDER]     without names: everything. A star stands for anything: "duel_*". file= knows only the recipes in that file.
       python make.py plan [file=fx_ui]     compares the recipes and what they made with PLAN.md
Writes assets/sound/GROUP/NAME.ogg (or into FOLDER) and src/SoundList.cs, by which the game knows them. look= also writes a sheet with a picture of each sound to that folder, see look.py.
"""
import fnmatch, os, pathlib, sys, time as clock
from concurrent.futures import ProcessPoolExecutor, as_completed
for k in ("OMP_NUM_THREADS", "OPENBLAS_NUM_THREADS", "MKL_NUM_THREADS"): os.environ.setdefault(k, "2")
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))

def cook(name, take, out, look, only=None):
    import book, dsp
    t = clock.time(); s = book.load(only)[name]; x = s.cook(take); path = pathlib.Path(out) / s.files()[take]; dsp.write(path, x, s.rate, s.loop); long = dsp.length(path); note = f" LENGTH {len(x)} -> {long}" if long != len(x) else ""
    if look: import look as l; l.sheet(path, pathlib.Path(look) / (path.stem + ".png"), s.loop)
    return name, take, len(x) / dsp.SR, path.stat().st_size, clock.time() - t, note
def plan(all, only=None):
    """Whether everything that PLAN.md lists has been made as it says."""
    import re, dsp
    want, part = {}, ""; bad = 0
    for l in (dsp.HERE / "PLAN.md").read_text(encoding="utf8").splitlines():
        if l.startswith("## "): part = l[3:].split(".")[0]
        c = [c.strip() for c in l.split("|")]
        if l.startswith("say_"): want |= {n.strip(): (part, 3, 1.1, -26, False) for n in c[0].split(",")}
        elif len(c) > 4 and re.fullmatch(r"[a-z]+_[a-z0-9_]+", c[0]): want[c[0]] = (part, int(c[1]), float(c[2]), float(c[3]), c[4].startswith("*loop*"))
    if only: want = {k: v for k, v in want.items() if v[0] == only}
    for k, (part, takes, long, loud, loop) in want.items():
        s = all.get(k); e = []
        if s is None: print(f"{k}: no recipe in {part}.py"); bad += 1; continue
        if s.takes != takes: e.append(f"{s.takes} takes and not {takes}")
        if s.loop != loop: e.append("should be a loop" if loop else "should be no loop")
        if abs(s.loud - loud) > 3: e.append(f"made for {s.loud} LUFS and not {loud}")
        for f in s.files():
            p = dsp.GAME / "assets/sound" / f
            if not p.exists(): e.append(f"{f} has not been made"); continue
            got = dsp.length(p) / dsp.SR
            if not (long * .6 - .1 <= got <= long * 1.6 + 1) or loop and abs(got - long) > long * .35: e.append(f"{f} lasts {got:.2f} s and not {long:g}")
        if e: print(f"{k}: " + "; ".join(e)); bad += 1
    for k in all:
        if k not in want and all[k].group not in ("music", "theme"): print(f"{k}: not in PLAN.md"); bad += 1
    print(f"{len(want)} planned, {bad} BAD" if bad else f"{len(want)} planned, all there"); return bad
def register(all):
    """Writes the list for the game."""
    import dsp
    rows = [f'        ["{s.name}"] = new("{s.group}", {s.takes}, {"true" if s.loop else "false"}),' for s in sorted(all.values(), key=lambda s: (s.group, s.name))]
    text = "namespace RedRising;\n\n/// <summary>All sounds in assets/sound. Written by tools/sound/make.py: change the recipes there, not this list.</summary>\npublic static class SoundList\n{\n    /// <param name=\"Group\">The folder, and the volume it follows.</param>\n    /// <param name=\"Takes\">How many versions there are.</param>\n    /// <param name=\"Loop\">Whether it goes on until somebody stops it.</param>\n    public sealed record Entry(string Group, int Takes, bool Loop);\n    public static readonly Dictionary<string, Entry> All = new()\n    {\n" + "\n".join(rows) + "\n    };\n}\n"
    p = dsp.GAME / "src/SoundList.cs"
    if not p.exists() or p.read_text(encoding="utf8") != text: p.write_text(text, encoding="utf8", newline="\n"); print("src/SoundList.cs: new")

if __name__ == "__main__":
    import book, dsp
    words = [a for a in sys.argv[1:] if "=" not in a]; opts = dict(a.split("=", 1) for a in sys.argv[1:] if "=" in a); only = opts.get("file"); all = book.load(only)
    if words == ["plan"]: sys.exit(plan(all, only) > 0)
    out = opts.get("out", str(dsp.GAME / "assets/sound")); look = opts.get("look")
    picked = [s for s in all.values() if not words or any(fnmatch.fnmatch(s.name, w) or s.group == w for w in words)]; jobs = [(s.name, i) for s in picked for i in range(s.takes)]; bad = 0
    if not jobs: print("no such sound. There are:", ", ".join(sorted(all))); sys.exit(2)
    total = 0
    with ProcessPoolExecutor(min(len(jobs), int(opts.get("jobs", 10)))) as pool:
        for f in as_completed([pool.submit(cook, *j, out, look, only) for j in jobs]):
            try: name, take, long, size, took, note = f.result(); total += size; print(f"{name}{'' if all[name].takes == 1 else '_' + str(take + 1)}: {long:.2f} s, {size / 1024:.0f} KB, took {took:.1f} s{note}", flush=True); bad += bool(note)
            except Exception as e: bad += 1; import traceback; print("FAILED:", "".join(traceback.format_exception(e))[-1500:], flush=True)
    if out == str(dsp.GAME / "assets/sound") and not only: register(all)
    print(f"{len(jobs)} files, {total / 1e6:.1f} MB" + (f", {bad} BAD" if bad else "")); sys.exit(bad > 0)
