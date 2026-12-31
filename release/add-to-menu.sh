#!/bin/sh
# Puts Port Meridian into the desktop's menu, for you alone; --remove takes it out again.
here=$(cd "$(dirname "$0")" && pwd); to="${XDG_DATA_HOME:-$HOME/.local/share}/applications"; file="$to/port-meridian.desktop"
if [ "$1" = "--remove" ]; then rm -f "$file"; echo "Taken out of the menu."; exit 0; fi
mkdir -p "$to"
cat > "$file" <<END
[Desktop Entry]
Type=Application
Name=Port Meridian
Comment=An endless generated city to drive, walk and fly in
Exec="$here/port-meridian.x86_64"
Path=$here
Icon=$here/icon.png
Categories=Game;
Terminal=false
END
echo "In the menu now. If you move this folder, run this again."
