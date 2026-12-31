"""All pictures of the casting list, as long as it takes. Every picture is written under a temporary name first and what exists is skipped, so it can be stopped and started at any time.

    setsid nohup nice -n 15 python3 batch.py OUT_DIR [scale=.8] [samples=16] [pair=2] [threads=2] [only=lune_,speaker_] [names=raa_f3,gold_1] [skip=FILE] [moods=1: the first mood of everybody, or l, d, h] >> /tmp/v6_heads/final.log 2>&1 &

pair people come up at the same time, each in a process of their own (Blender does not give memory back). A person's moods that are due at the same time share one process. A picture that was thrown away while this runs is made again. What failed twice is left out. skip: a list of name_mood that another machine paints, read again before every person."""
import os, subprocess, sys, threading, time
import cast

HERE = os.path.dirname(os.path.abspath(__file__))
def main(out, *a):
    o = dict(x.split("=") for x in a); tmp = f"{out}/.new"; os.makedirs(tmp, exist_ok=True); tries, busy, lock = {}, set(), threading.Lock(); count = [0]; start = time.time()
    def rows():
        seen = set()
        for k, ms in cast.jobs():
            first = k not in seen; seen.add(k); ms = ms[:1] if o.get("moods") == "1" and first else [] if o.get("moods") == "1" else [m for m in ms if m[0] in o.get("moods", "ldh")]
            if ("only" not in o or k.startswith(tuple(o["only"].split(",")))) and ("names" not in o or k in o["names"].split(",")): yield k, ms
    def away():
        try: return set(open(o.get("skip", "/tmp/v6_heads/pc_list.txt")).read().split())
        except OSError: return set()
    def todo(): pc = away(); return [(k, r) for k, ms in rows() if (r := [m for m in ms if f"{k}_{m}" not in pc and not os.path.exists(f"{out}/{k}_{m}.webp") and tries.get((k, m), 0) < 2])]
    def work():
        while True:
            with lock:
                J = todo(); J = [j for j in J if j[0] not in busy]
                if not J: return
                k, ms = J[0]; busy.add(k)
                for m in ms: tries[(k, m)] = tries.get((k, m), 0) + 1
            t = time.time(); full = k.startswith("speaker_")                                     # the HC shows them large
            with open(f"{tmp}/{k}.log", "w") as f: subprocess.run([sys.executable, f"{HERE}/make.py", tmp, f"{k}:{''.join(m[0] for m in ms)}", f"scale={1 if full else o.get('scale', .8)}", f"samples={o.get('samples', 16)}"], stdout=f, stderr=f, env={**os.environ, "RR_THREADS": o.get("threads", "2"), "PYTHONDONTWRITEBYTECODE": "1"})
            with lock:
                for m in ms:
                    f = f"{tmp}/{k}_{m}.webp"
                    if os.path.exists(f) and os.path.getsize(f) > 2000: os.replace(f, f"{out}/{k}_{m}.webp"); count[0] += 1
                bad = [m for m in ms if not os.path.exists(f"{out}/{k}_{m}.webp")]; busy.discard(k); left = sum(len(m) for _, m in todo()); print(f"{time.strftime('%H:%M')} {k} {' '.join(ms)} {time.time() - t:.0f}s" + (f" FAILED, see {tmp}/{k}.log" if bad else "") + f", {count[0]} done, {left} left, about {(time.time() - start) / max(count[0], 1) * left / 60:.0f} min", flush=True)
    print(f"{time.strftime('%H:%M')} {sum(len(m) for _, m in todo())} pictures to do", flush=True); T = [threading.Thread(target=work) for _ in range(int(o.get("pair", 2)))]
    for t in T: t.start(); time.sleep(3)
    for t in T: t.join()
    print(f"{time.strftime('%H:%M')} finished", flush=True)

if __name__ == "__main__": main(*sys.argv[1:])
