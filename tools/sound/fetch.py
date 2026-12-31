"""Fetches the recordings of real instruments that the music is played with, and checks each of them. They are not part of the game or of this repository.

    python -I tools/sound/fetch.py tools/sound/recordings.json ../recordings
    python -I tools/sound/samples.py ../recordings

These are 1,436 files with 1.8 GB. The folder has to be called recordings and to lie beside the project or above it, or sampler.py does not find it. Each row of the list is [library, commit, path, size, git hash] of one file.

Both libraries are by Versilian Studios and in the public domain (CC0 1.0): VSCO 2 Community Edition (github.com/sgossner/VSCO-2-CE) and VCSL (github.com/sgossner/VCSL). It can be stopped and started again: what is there and right is kept.
"""
import concurrent.futures as cf, hashlib, json, os, pathlib, sys, time, urllib.parse, urllib.request

def right(b, size, sha): return len(b) == size and hashlib.sha1(b"blob %d\0" % len(b) + b).hexdigest() == sha
def one(row, to):
    lib, commit, path, size, sha = row; f = pathlib.Path(os.path.abspath(to / lib / path))
    if pathlib.Path(os.path.abspath(to)) not in f.parents or f.suffix.lower() != ".wav": return "a path that does not belong here: " + path
    if f.exists() and right(f.read_bytes(), size, sha): return ""
    for k in range(4):
        try:
            with urllib.request.urlopen(f"https://raw.githubusercontent.com/sgossner/{lib}/{commit}/{urllib.parse.quote(path)}", timeout=60) as r: b = r.read(size + 1)
            if right(b, size, sha): f.parent.mkdir(parents=True, exist_ok=True); f.write_bytes(b); return ""
            why = f"wrong content, {len(b)} bytes instead of {size}"
        except Exception as e: why = repr(e)
        time.sleep(2 ** k)
    return f"{path}: {why}"

def main(list, folder):
    rows, to = json.loads(pathlib.Path(list).read_text("utf8")), pathlib.Path(folder); bad = []; t = time.time(); got = 0
    with cf.ThreadPoolExecutor(10) as pool:
        for i, (row, why) in enumerate(zip(rows, pool.map(lambda r: one(r, to), rows)), 1):
            got += row[3]; bad += [why] if why else []
            if i % 100 == 0 or i == len(rows): print(f"{i} of {len(rows)}, {got / 1e6:.0f} MB, {time.time() - t:.0f} s, {len(bad)} failed", flush=True)
    print("\n".join(bad[:20]) or "all files are here and right"); return 1 if bad else 0

if __name__ == "__main__": sys.exit(main(*sys.argv[1:]))
