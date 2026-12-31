"""The six tries of a person in one go, for choosing a face: python tries.py OUT_DIR [workers=8] [list=FILE] [names=a,b] [tries=0,1,2,3,4,5] [scale=.5] [samples=20]

Clothes and hair take most of the time, and between the tries only the face changes. So they are made once, for the first try, and follow the skin of the others.
Good enough to choose a face. The final pictures come from make.py or pc.py, where everything is made for the chosen face. OUT_DIR/<name>~<try>_loyal.webp, what exists is skipped, a file named STOP ends it."""
import os, subprocess, sys, threading, time
HERE = os.path.dirname(os.path.abspath(__file__))

def person(name, out, ks, scale, samples):
    import bpy, numpy as np
    from mathutils import Matrix
    from scipy.spatial import cKDTree
    import base, head, make, people, studio
    t = time.time(); first = people.get(f"{name}~{ks[0]}"); studio.scene().render.use_persistent_data = bool(os.environ.get("RR_KEEP")); studio.lights(tone=float(head.lin(first.skin) @ [.3, .59, .11]), yaw=first.pose[1]); rest = base.shape(head.face(first))
    d, extra = make.clothes(first, rest); cloth = list(extra) if d is not None else []; t1 = time.time(); extra = list(extra) + make.hairdo(first, rest, [o for o in extra if o.type == "MESH"]); print(f"  dressed {t1 - t:.0f}s hair {time.time() - t1:.0f}s", flush=True)
    for o in extra: M = np.array(o.matrix_world); q = make.places(o); make.put(o, q @ M[:3, :3].T + M[:3, 3]); o.parent = None; o.matrix_world = Matrix.Identity(4)
    under = make.shade(first, rest, extra); calm = [make.places(o) for o in extra]; body = rest[:base.BODY] if d is None else np.asarray(d.fit.b.v)[:base.BODY]; tree = cKDTree(body); near = []; gone = None
    for q in calm: r, i = tree.query(q, k=14); w = 1 / (r + .004) ** 2; near.append((i, w / w.sum(1, keepdims=True)))
    for k in ks:
        t1 = time.time(); before = set(bpy.data.objects); p = people.get(f"{name}~{k}"); p.name = f"{name}~{k}"; move = base.shape(head.face(p))[:base.BODY] - rest[:base.BODY]
        h = head.build(p, "loyal", dress=None if d is None else d if k == ks[0] else make.Kept(body + move, gone), under=under); gone = getattr(h, "gone", None) if k == ks[0] else gone; head.pose(h)
        go = make.follow(h)
        for o, q, (i, w) in zip(extra, calm, near): z = q + (move[i] * w[..., None]).sum(1); make.put(o, head.bend(go(z) if o.type == "CURVES" and o not in cloth else z, h.move))
        if cloth: studio.valet(cloth, p.valet)
        studio.ember([o for o in extra if o.type == "CURVES"] + [o for o in h.objs if o.name.startswith("brow")], head.lin(people.TONE.get(p.wear.get("tone"), p.hair))); l = studio.catch([o for o in h.objs if o.name.startswith(("tears", "line"))])
        studio.picture(h, f"{out}/{p.name}_loyal", scale, samples, None, False); print(f"  try {k} {time.time() - t1:.0f}s", flush=True)
        for o in set(bpy.data.objects) - before: bpy.data.objects.remove(o, do_unlink=True)
        for c in list(bpy.data.collections): bpy.data.collections.remove(c)
        bpy.data.orphans_purge(do_recursive=True)
    print(f"  {name} {time.time() - t:.0f}s, done", flush=True)

def main(out, *a):
    o = dict(x.split("=", 1) for x in a); tmp = os.path.join(out, "new"); os.makedirs(tmp, exist_ok=True); names = o["names"].split(",") if "names" in o else open(o["list"]).read().split(); ks = [int(k) for k in o.get("tries", "0,1,2,3,4,5").split(",")]; lock = threading.Lock(); start = time.time(); did = [0]; queue = list(names)
    def work():
        while not os.path.exists(os.path.join(out, "STOP")):
            with lock:
                if not queue: return
                n = queue.pop(0)
            left = [k for k in ks if not os.path.exists(os.path.join(out, f"{n}~{k}_loyal.webp"))]
            if not left: continue
            t = time.time()
            for _ in range(2):
                with open(os.path.join(tmp, n + ".log"), "w") as f: code = subprocess.run([sys.executable, os.path.abspath(__file__), "ONE", tmp, n, ",".join(map(str, left)), o.get("scale", ".5"), o.get("samples", "20")], stdout=f, stderr=subprocess.STDOUT, cwd=HERE).returncode
                for k in left:
                    f = os.path.join(tmp, f"{n}~{k}_loyal.webp")
                    if os.path.exists(f) and os.path.getsize(f) > 2000: os.replace(f, os.path.join(out, os.path.basename(f)))
                left = [k for k in left if not os.path.exists(os.path.join(out, f"{n}~{k}_loyal.webp"))]
                if not left: break
            with lock: did[0] += 1; print(f"{time.strftime('%H:%M:%S')} {n} {time.time() - t:.0f}s" + (f" FAILED {code}, tries {left}, see new/{n}.log" if left else "") + f", {did[0]} people done, {len(queue)} wait, about {(time.time() - start) / did[0] * len(queue) / 60:.0f} min", flush=True)
    T = [threading.Thread(target=work) for _ in range(int(o.get("workers", 8)))]; [(t.start(), time.sleep(1.5)) for t in T]; [t.join() for t in T]; print("finished", flush=True)

if __name__ == "__main__":
    if sys.argv[1] == "ONE": person(sys.argv[3], sys.argv[2], [int(k) for k in sys.argv[4].split(",")], float(sys.argv[5]), int(sys.argv[6]))
    else: main(*sys.argv[1:])
