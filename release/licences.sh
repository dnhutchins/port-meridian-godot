#!/usr/bin/env bash
# licences.sh <the built game's folder>: the texts of everything that is in the package, into its folder LICENCES. A part whose text can't be found stops the build.
set -euo pipefail
cd "$(dirname "$0")/.."; G=$(cd "$1" && pwd); OUT="$G/LICENCES"; mkdir -p "$OUT"
timeout 60 "$G/port-meridian.x86_64" --headless -- --licences="$OUT/Godot.txt" > /dev/null
P="${NUGET_PACKAGES:-$HOME/.nuget/packages}"; V=$(grep -o 'ClearScript.V8" Version="[^"]*' godot/PortMeridian.csproj | cut -d'"' -f3); N="$P/microsoft.clearscript.v8.native.linux-x64/$V"
{ cat "$N/License.txt"; find "$N/licenses" -type f | sort | while read -r f; do echo; echo "=== ${f#"$N/licenses/"}"; echo; cat "$f"; done; } > "$OUT/ClearScript-and-V8.txt"
D=$(dirname "$(readlink -f "$(command -v dotnet)")"); { cat "$D/LICENSE.txt"; echo; cat "$D/ThirdPartyNotices.txt"; } > "$OUT/dotnet.txt"
J=$(ls -d "$P"/newtonsoft.json/*/ | tail -1); cat "$J"/LICENSE.md > "$OUT/Newtonsoft.Json.txt"
cp LICENSE "$OUT/Port-Meridian.txt"; cp game/SOUNDTRACK_LICENSES.md "$OUT/Music.md"; cp godot/fonts/LICENSES.txt "$OUT/Fonts.txt"; cp game/apps/client/public/models/CREDITS.md "$OUT/Models.md"
cat > "$OUT/README.txt" <<END
What Port Meridian for Linux is made of, and on what terms its parts are used

  Port Meridian itself                 Port-Meridian.txt          MIT
  Godot Engine 4.8 and what is in it   Godot.txt                  MIT, and others named there
  .NET 10 runtime                      dotnet.txt                 MIT, and others named there
  ClearScript, V8, ICU                 ClearScript-and-V8.txt     MIT, BSD, Unicode
  Newtonsoft.Json                      Newtonsoft.Json.txt        MIT
  Inter, Noto Sans Symbols 2,
  Noto Emoji                           Fonts.txt                  SIL Open Font License 1.1
  The radio's 18 pieces                Music.md                   CC0 1.0
  Vehicles, aircraft, people           Models.md                  made for this game by its own programs

$(cat release/GAME-LICENCE.txt)
END
for f in Port-Meridian Godot ClearScript-and-V8 dotnet Newtonsoft.Json Music Fonts Models README; do s=$(cat "$OUT/$f".* | wc -c); [ "$s" -gt 700 ] || { echo "the licence of $f is missing"; exit 1; }; done; ls -s "$OUT"
