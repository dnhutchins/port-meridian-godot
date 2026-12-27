#!/usr/bin/env bash
# Builds what is needed and runs the game from this folder. GODOT=/path/to/godot ./run.sh [--far] [--seed=name] [--fps]
set -euo pipefail
cd "$(dirname "$0")"; GODOT="${GODOT:-godot}"
[ -d host/node_modules ] || (cd host && npm ci --no-audit --no-fund); (cd host && node build.mjs); (cd godot && dotnet build -v q)
[ -d godot/.godot/imported ] || "$GODOT" --headless --path godot --import
exec "$GODOT" --path godot -- "$@"
