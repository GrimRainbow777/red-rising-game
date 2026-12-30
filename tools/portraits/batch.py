"""All pictures of the casting list, as long as it takes. Every picture is written under a temporary name first and what exists is skipped, so it can be stopped and started at any time.

    setsid nohup python3 batch.py OUT_DIR [scale=1] [samples=24] [workers=1] [threads=2] [only=lune_,speaker_] [moods=l, or 1: everybody once] >> /tmp/v6_heads/final.log 2>&1 &

A person takes a process of their own (Blender does not give memory back) and waits for a place with `heavy`, where that exists."""
import os, shutil, subprocess, sys, time
from concurrent.futures import ThreadPoolExecutor
import cast

HERE = os.path.dirname(os.path.abspath(__file__))
def main(out, *a):
    o = dict(x.split("=") for x in a); scale, samples, threads = o.get("scale", "1"), o.get("samples", "24"), o.get("threads", "2"); tmp = os.path.join(out if o.get("tmp") is None else o["tmp"], ".new"); os.makedirs(tmp, exist_ok=True); t0 = time.time(); count = [0, 0]
    jobs = [(k, [m for m in ms if o.get("moods", "1") == "1" or m[0] in o["moods"]]) for k, ms in cast.jobs() if "only" not in o or k.startswith(tuple(o["only"].split(",")))]; jobs = jobs if "moods" not in o or o["moods"] != "1" else [(k, ["loyal"]) for k in dict.fromkeys(k for k, _ in cast.jobs()) if "only" not in o or k.startswith(tuple(o["only"].split(",")))]; jobs = [(k, [m for m in ms if not os.path.exists(f"{out}/{k}_{m}.webp")]) for k, ms in jobs]; jobs = [j for j in jobs if j[1]]; total = sum(len(m) for _, m in jobs); print(f"{time.strftime('%H:%M')} {total} pictures to do", flush=True)
    def one(j):
        k, ms = j; ms = [m for m in ms if not os.path.exists(f"{out}/{k}_{m}.webp")]; t = time.time()
        if not ms: return
        for go in range(2):
            log = f"{tmp}/{k}.log"; cmd = [*(["heavy"] if shutil.which("heavy") else []), sys.executable, f"{HERE}/make.py", tmp, f"{k}:{''.join(m[0] for m in ms)}", f"scale={scale}", f"samples={samples}"]; r = subprocess.run(cmd, stdout=open(log, "w"), stderr=subprocess.STDOUT, env={**os.environ, "RR_THREADS": threads, "PYTHONDONTWRITEBYTECODE": "1"}).returncode
            for m in ms:
                f = f"{tmp}/{k}_{m}.webp"
                if os.path.exists(f) and os.path.getsize(f) > 2000: os.replace(f, f"{out}/{k}_{m}.webp"); count[0] += 1
            ms = [m for m in ms if not os.path.exists(f"{out}/{k}_{m}.webp")]
            if not ms: os.remove(log); break
            print(f"{time.strftime('%H:%M')} {k} FAILED ({r}), see {log}", flush=True)
        print(f"{time.strftime('%H:%M')} {count[0]}/{total} {k} {time.time() - t:.0f}s", flush=True)
    with ThreadPoolExecutor(int(o.get("workers", 1))) as e: list(e.map(one, jobs))
    print(f"{time.strftime('%H:%M')} all done, {count[0]} of {total}", flush=True)

if __name__ == "__main__": main(*sys.argv[1:])
