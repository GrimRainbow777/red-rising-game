#!/bin/bash
# Drags, throws, zooms and flies on the map without a window, with a real mouse, and says where it does not do what the hand meant (src/HandTest.cs). Takes about two minutes after a Debug build.
# tools/check_mouse.sh [drags|clicks|zooms|flights|finds|backs|notches|replays|orbits|settings|page|path]
cd "$(dirname "$0")/.." || exit 1; f=$(mktemp) out=$(mktemp); trap 'rm -f "$f" "$out"' EXIT; export XDG_DATA_HOME=$(mktemp -d)
printf 'soft\nfast .5\nsize 1600 900\nnew System 40 6 1 903 Augustus\ncalm\nsettle\nhands %s\nquit\n' "$1" > "$f"; timeout 500 godot --headless --fixed-fps 60 --path . -- "$f" > "$out" 2>&1
grep -E 'BAD|STUCK|^HANDS|ERROR' "$out" | cut -c1-400; [ -n "$2" ] && cat "$out"; grep -q '^HANDS good' "$out"
