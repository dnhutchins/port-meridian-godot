#!/usr/bin/env bash
# Is the C++ land the browser game's, to the last bit? check/land.sh [cities...]  (needs node and g++; about half a minute)
set -euo pipefail
cd "$(dirname "$0")/.."; T=$(mktemp -d); trap 'rm -rf "$T"' EXIT
g++ -std=c++20 -O2 -ffp-contract=off -w check/land.cpp cpp/src/skeleton.cpp cpp/third_party/ieee754.cc -o "$T/check-land"; bad=0
for s in "${@:-harbor-falcon-42}"; do (node --stack-size=4000 check/land.mjs "$s" "$T/$s.bin" 20000 && "$T/check-land" "$s" "$T/$s.bin") || bad=1; done; exit $bad
