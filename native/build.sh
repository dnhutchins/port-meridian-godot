#!/usr/bin/env bash
# Builds the C++ library (bin/libpm.linux.x86_64.so) against godot-cpp, which is fetched once into cpp/godot-cpp. Needs g++ (C++20), scons and python3.
set -euo pipefail
cd "$(dirname "$0")"; REV=7d69bf214ce5f4bd2a75ce9047f606bdd536e679; D=cpp/godot-cpp
if [ "$(cat $D/.rev 2>/dev/null)" != $REV ]; then rm -rf $D; mkdir -p $D; curl -sSfL "https://codeload.github.com/godotengine/godot-cpp/tar.gz/$REV" | tar -xz -C $D --strip-components=1; echo $REV > $D/.rev; fi
(cd $D && scons -s platform=linux arch=x86_64 target=template_release api_version=4.8 build_profile="$PWD/../classes.json" -j"$(nproc)")
mkdir -p bin cpp/build; F="-std=c++20 -O2 -ffp-contract=off -fPIC -Wall -fno-diagnostics-show-caret -Wno-misleading-indentation"   # (ffp-contract: two sums in one step would round otherwise than JavaScript)
for f in src/skeleton src/town src/parcels src/ring src/shapes src/streets src/ways src/country src/doors src/inside src/surface src/picture src/houses src/models src/stands src/rails src/signs src/scatter src/lights src/bind third_party/ieee754; do o=cpp/build/$(basename $f).o; s=$(ls cpp/$f.c*); g++ $F -Icpp/godot-cpp/include -Icpp/godot-cpp/gen/include -Icpp/godot-cpp/gdextension -c $s -o $o & done; for j in $(jobs -p); do wait "$j"; done
g++ -shared -static-libgcc -static-libstdc++ -s cpp/build/*.o -Wl,--gc-sections $(ls $D/bin/libgodot-cpp*.a) -o bin/libpm.linux.x86_64.so; ls -lh bin
# Godot 4.8 crashes when it ends right after meeting a library for the first time (--import in a fresh folder): so it is told of it beforehand
mkdir -p .godot; [ -f .godot/extension_list.cfg ] || echo "res://pm.gdextension" > .godot/extension_list.cfg
