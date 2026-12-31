#!/bin/bash
# Plays the tutorial from the first step to the last without a window, with real clicks on whatever the guide asks for. Takes about a minute after a Debug build.
# tools/check_tutorial.sh [good|wrong|early|leave|help|sizes]
cd "$(dirname "$0")/.." || exit 1; f=$(mktemp) out=$(mktemp); trap 'rm -f "$f" "$out"' EXIT; export XDG_DATA_HOME=$(mktemp -d); from=1
for piece in 1 2 3 4 5; do   # a slow computer needs several pieces, which also tests going on later
    printf 'soft\nfast .5\nsize 1600 900\nlesson %s %s\nquit\n' "${1:-good}" $from > "$f"; timeout 150 godot --headless --path . -- "$f" > "$out" 2>&1; from=0; grep -E 'BAD|STUCK|^END|ERROR' "$out" | cut -c1-400; grep -q '^TIME' "$out" || break
done
grep -q '^END.*winner 0' "$out" && ! grep -qE 'BAD|STUCK' "$out" || exit 1
if [ "${1:-good}" = good ]; then bash tools/check_mouse.sh & bash tools/check_city.sh; city=$?; wait $! && [ $city = 0 ]; fi   # whoever checks the whole game tries the hand on the map and in a few cities too
