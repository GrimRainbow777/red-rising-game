#!/bin/bash
# Drags, throws, zooms and flies on the map without a window, with a real mouse, and says where it does not do what the hand meant (src/HandTest.cs). Takes about a minute after a Debug build.
# tools/check_mouse.sh [drags|clicks|zooms|flights|finds|backs|notches|replays|orbits|settings|page|path] [all]   Several parts with commas between them. all shows what is good too.
cd "$(dirname "$0")/.." || exit 1
if [ -z "$1" ]; then bash "$0" orbits "$2" & bash "$0" drags,clicks,zooms,flights,finds,backs,notches,replays,settings,page,path "$2"; rest=$?; wait $! && [ $rest = 0 ]; exit; fi   # the Solar System takes as long as half of the others
f=$(mktemp) out=$(mktemp); trap 'rm -f "$f" "$out"' EXIT; export XDG_DATA_HOME=$(mktemp -d)
printf 'soft\nfast .5\nsize 1600 900\nnew System 40 6 1 903 Augustus\ncalm\nsettle\nhands %s\nquit\n' "$1" > "$f"; timeout 500 godot --headless --fixed-fps 60 --path . -- "$f" > "$out" 2>&1
grep -E 'BAD|STUCK|^HANDS|ERROR' "$out" | cut -c1-400; [ -n "$2" ] && cat "$out"; grep -q '^HANDS good' "$out"
