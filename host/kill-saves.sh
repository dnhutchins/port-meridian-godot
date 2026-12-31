#!/bin/bash
# The game killed in the middle of saving, thirty times: what is on the disk must be whole each time (Store.cs). kill-saves.sh <the built game>
set -e; D=$(mktemp -d); G=("$1" --headless -- --check-saves="$D")
for i in $(seq 1 30); do "${G[@]}" > /dev/null 2>&1 & P=$!; sleep 1.$((RANDOM % 9))$((RANDOM % 9)); kill -9 $P 2>/dev/null; wait $P 2>/dev/null || true; "${G[@]}" --verify 2>/dev/null | tail -1 | grep -E "whole$" > "$D.said" || { echo "WRONG after kill $i: $(cat "$D.said")"; ls -la "$D"; exit 1; }; done
echo "killed 30 times while saving: whole each time; at last: $(cat "$D.said")"; rm -r "$D" "$D.said"
