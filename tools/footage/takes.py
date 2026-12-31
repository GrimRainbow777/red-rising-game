"""Turns takes.txt into a script for the camera crew (src/Footage4Test.cs).

usage: python takes.py FOLDER dump|WxH KEY.. > script.txt     (a KEY may end in * for all that begin so. dump: the city writes itself down for places.py, WxH: a quick picture out of the game itself)
takes.txt has one take per line:  KEY | city ID or reel NAME.. | command; command; ..   A command without its first word belongs to the city: "eye ..", "light ..", "hour 18".
Takes of the same city follow each other, so it is built once. "= KEY" as the last field copies the commands of another take and adds its own.
Play the script with: godot --path . --fixed-fps 60 --resolution 320x180 -- script.txt   (Forward+, a debug build).
"""
import fnmatch, pathlib, sys

def takes():
    out = {}
    for line in (pathlib.Path(__file__).parent / "takes.txt").read_text().splitlines():
        if not line.strip() or line[0] == "#": continue
        key, where, what = [x.strip() for x in line.split("|", 2)]; out[key] = (where, [c.strip() for c in what.split(";") if c.strip()])
    return out

def script(raw, size, keys):
    all_ = takes(); want = [k for k in all_ if any(fnmatch.fnmatch(k, p) for p in keys)]; want.sort(key=lambda k: (all_[k][0], list(all_).index(k))); dump = size == "dump"; w, h = (320, 180) if dump else size.split("x")
    out = ["match System 18 6 7 Augustus", "calm", "settle", f"shoot into {raw} {w} {h}"]; here = None
    for k in want:
        where, what = all_[k]
        if where != here and here and here.startswith("reel"): out.append("reel off")
        if where.startswith("city"):
            if where != here: out += [where, "city set off", "city weather Clear", "city clean"]
            else: out += ["city set off", "city weather Clear", "city fresh"]
        elif where != here: out.append(where)
        here = where; words = ("eye", "light", "sky", "hour", "weather", "state", "crowd", "where", "actor", "ship", "stop", "things", "shade", "spots", "clean", "set", "form")
        out += [("city " + c) if where.startswith("city") and c.split()[0] in words else c for c in what] + [f"city dump {raw}/{k}" if dump else "shoot " + k]
    return "\n".join(out + ["quit"]) + "\n"

if __name__ == "__main__": sys.stdout.write(script(sys.argv[1], sys.argv[2], sys.argv[3:]))
