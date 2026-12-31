#!/bin/bash
# Goes to very different cities without a window and tries everything that a hand may do there: drag, turn, throw, the wheel, the keys, the arrival and the way out. Takes about twenty seconds after a Debug build.
# tools/check_city.sh [REGION..]
cd "$(dirname "$0")/.." || exit 1; f=$(mktemp) out=$(mktemp); trap 'rm -f "$f" "$out"' EXIT; export XDG_DATA_HOME=$(mktemp -d); all=${*:-4 3 16 6 20 40}
{ printf 'soft\nsize 1600 900\nmatch System 3 4 903\ncalm\nsettle\nbare\n'; for c in $all; do printf 'city %s\ncity wait\nwait 20\ncity hands\ncity off\nwait 5\n' $c; done; echo quit; } > "$f"
timeout 300 godot --headless --fixed-fps 60 --path . -- "$f" > "$out" 2>&1; grep -E 'BAD|^HANDS' "$out" | cut -c1-400; ! grep -q BAD "$out" && [ "$(grep -c '^HANDS' "$out")" = "$(wc -w <<< "$all")" ]
