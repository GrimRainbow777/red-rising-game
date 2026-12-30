"""All pictures of the casting list, as long as it takes. Every picture is written under a temporary name first and what exists is skipped, so it can be stopped and started at any time.

    setsid nohup python3 batch.py OUT_DIR [scale=1] [samples=24] [pair=2] [hold=4] [threads=2] [only=lune_,speaker_] [list=FILE] [moods=l, or 1: everybody once] >> /tmp/v6_heads/final.log 2>&1 &

list: only the names in this file, which may grow while it runs. The word "end" in it ends the work.

A person takes a process of their own (Blender does not give memory back). hold people come up for one place of `heavy`, where that exists, pair of them at the same time: tailor and hairdresser only use one core each."""
import os, shlex, shutil, subprocess, sys, time
import cast

HERE = os.path.dirname(os.path.abspath(__file__))
def main(out, *a):
    o = dict(x.split("=") for x in a); n, tmp = int(o.get("pair", 2)), f"{out}/.new"; os.makedirs(tmp, exist_ok=True); have = lambda k, m: os.path.exists(f"{out}/{k}_{m}.webp"); said = lambda: set(open(o["list"]).read().split()) if "list" in o else None; mine = lambda k, s=None: ("only" not in o or k.startswith(tuple(o["only"].split(",")))) and (s is None or k in s); count = 0; tries = {}
    def todo():
        s = said()                                                             # read again every time: a picture that was thrown away is made again
        J = [(k, ["loyal"]) for k in dict.fromkeys(k for k, _ in cast.jobs())] if o.get("moods") == "1" else [(k, [m for m in ms if m[0] in o.get("moods", "ldh")]) for k, ms in cast.jobs()]; J = [(k, [m for m in ms if not have(k, m)]) for k, ms in J if mine(k, s)]; return [j for j in J if j[1] and tries.get((j[0], *j[1]), 0) < 2]
    print(f"{time.strftime('%H:%M')} {sum(len(m) for _, m in todo())} pictures to do", flush=True)
    while True:
        J = todo()
        if not J and (said() is None or "end" in said()): break
        if not J: time.sleep(20); continue
        J, t = J[:int(o.get("hold", 2 * n))], time.time(); line = "\n".join(shlex.join([sys.executable, f"{HERE}/make.py", tmp, f"{k}:{''.join(m[0] for m in ms)}", f"scale={o.get('scale', 1)}", f"samples={o.get('samples', 24)}"]) + f" > {tmp}/{k}.log 2>&1" for k, ms in J)
        subprocess.run([*(["heavy"] if shutil.which("heavy") else []), "xargs", "-d", "\n", "-P", str(n), "-I{}", "bash", "-c", "{}"], input=line, text=True, env={**os.environ, "RR_THREADS": o.get("threads", "2"), "PYTHONDONTWRITEBYTECODE": "1"})
        for k, ms in J:
            tries[(k, *ms)] = tries.get((k, *ms), 0) + 1
            for m in ms:
                f = f"{tmp}/{k}_{m}.webp"
                if os.path.exists(f) and os.path.getsize(f) > 2000: os.replace(f, f"{out}/{k}_{m}.webp"); count += 1
            if all(have(k, m) for m in ms): os.remove(f"{tmp}/{k}.log")
            else: print(f"{time.strftime('%H:%M')} {k} FAILED, see {tmp}/{k}.log", flush=True)
        print(f"{time.strftime('%H:%M')} {count} done, {sum(len(m) for _, m in todo())} left: {' '.join(k for k, _ in J)} {time.time() - t:.0f}s", flush=True)
    print(f"{time.strftime('%H:%M')} finished", flush=True)

if __name__ == "__main__": main(*sys.argv[1:])
