#!/bin/bash
# Drags, throws, zooms and flies on the map without a window, with a real mouse, and says where it does not do what the hand meant (src/HandTest.cs). Takes less than a minute after a Debug build.
# tools/check_mouse.sh [drags|clicks|zooms|flights|finds|backs|notches|wheels|ways|replays|orbits|settings|page|path|alone] [all]   Several parts with commas between them, alone as the last one. all shows what is good too. SIZE="1280 720" before it tries another window.
cd "$(dirname "$0")/.." || exit 1
if [ -z "$1" ]; then bad=0; for part in orbits drags,clicks,zooms,flights,finds,wheels backs,notches,replays,settings,page,path,ways,alone; do bash "$0" $part & done; for job in $(jobs -p); do wait "$job" || bad=1; done; exit $bad; fi
f=$(mktemp) out=$(mktemp); trap 'rm -f "$f" "$out"' EXIT; export XDG_DATA_HOME=$(mktemp -d)
printf 'soft\nfast .5\nsize %s\nnew System 40 6 1 903 Augustus\ncalm\nsettle\nhands %s\nquit\n' "${SIZE:-1600 900}" "$1" > "$f"; timeout 500 godot --headless --fixed-fps 60 --path . -- "$f" > "$out" 2>&1
grep -E 'BAD|STUCK|^HANDS|ERROR' "$out" | cut -c1-400; [ -n "$2" ] && cat "$out"; grep -q '^HANDS good' "$out"
