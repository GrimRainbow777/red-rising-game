"""Paints portraits on a PC with a graphics card: python pc.py OUT_DIR [workers=4] [threads=3] [samples=16] [scale=.8] [names=a,b:ld] [list=FILE] [tries=6] [moods=l]

Behind a name may stand its moods as letters: l loyal, d doubtful, h hostile. Without them everybody gets moods=, or the moods of cast.jobs().
name~3 is another face for the same person (try 3), name~0 the first one, and a name without a number the one that cast.FACE holds. tries=6 paints ~0 to ~5 of everybody who is named without a number.

Every person is a process of its own with all moods. What exists is skipped, so it can be stopped and started again at any time. It stops after the running people when a file named STOP lies in OUT_DIR."""
import os, subprocess, sys, threading, time
import cast
HERE = os.path.dirname(os.path.abspath(__file__))
def main(out, *a):
    o = dict(x.split("=", 1) for x in a); tmp = os.path.join(out, "new"); os.makedirs(tmp, exist_ok=True); lock = threading.Lock(); jobs = {}
    for k, ms in cast.jobs(): jobs.setdefault(k, []).extend(m for m in ms if m not in jobs.get(k, []))
    names = open(o["list"]).read().split() if "list" in o else o["names"].split(",") if "names" in o else list(jobs)[::-1]; pick = [(k, m or o.get("moods", "")) for k, _, m in (x.partition(":") for x in names)]; pick = [(f"{k}~{i}" if i is not None else k, m) for k, m in pick for i in (range(int(o["tries"])) if "tries" in o and "~" not in k else (None,))]; names = [k for k, _ in pick]
    unknown = [k for k in names if k.partition("~")[0] not in jobs]; jobs.update({k: [w for w in ("loyal", "doubtful", "hostile") if w[0] in m] if m else jobs.get(k.partition("~")[0], []) for k, m in pick if k not in unknown}); print(*[f"nobody has the name {k}" for k in unknown], sep="\n", end="\n" if unknown else ""); start = time.time(); did = [0]; tries = {}; busy = set()
    todo = lambda: [(k, r) for k in names if k in jobs and tries.get(k, 0) < 2 and k not in busy and (r := [m for m in jobs[k] if not os.path.exists(os.path.join(out, f"{k}_{m}.webp"))])]
    def work():
        while not os.path.exists(os.path.join(out, "STOP")):
            with lock:
                J = todo()
                if not J: return
                k, ms = J[0]; busy.add(k); tries[k] = tries.get(k, 0) + 1
            t = time.time()
            with open(os.path.join(tmp, k + ".log"), "w") as f: code = subprocess.run([sys.executable, os.path.join(HERE, "make.py"), tmp, f"{k}:{''.join(m[0] for m in ms)}", f"scale={1 if k.startswith('speaker_') and '~' not in k else o.get('scale', '.8')}", f"samples={o.get('samples', '16')}"], stdout=f, stderr=f, env={**os.environ, "RR_THREADS": o.get("threads", "3"), "PYTHONUTF8": "1", "PYTHONDONTWRITEBYTECODE": "1"}).returncode
            with lock:
                for m in ms:
                    f = os.path.join(tmp, f"{k}_{m}.webp")
                    if os.path.exists(f) and os.path.getsize(f) > 2000: os.replace(f, os.path.join(out, f"{k}_{m}.webp")); did[0] += 1
                bad = [m for m in ms if not os.path.exists(os.path.join(out, f"{k}_{m}.webp"))]; busy.discard(k); left = sum(len(r) for _, r in todo())
                print(f"{time.strftime('%H:%M:%S')} {k} {' '.join(ms)} {time.time() - t:.0f}s" + (f" FAILED {code}, see new/{k}.log" if bad else "") + f", {did[0]} done, {left} left, about {(time.time() - start) / max(did[0], 1) * left / 60:.0f} min", flush=True)
    T = [threading.Thread(target=work) for _ in range(int(o.get("workers", 4)))]
    for t in T: t.start(); time.sleep(2)
    for t in T: t.join()
    print("finished", flush=True)
if __name__ == "__main__": main(*sys.argv[1:])
