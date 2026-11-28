#!/usr/bin/env sh
# Die Geile Insel – Installation für den eigenen Benutzer (ohne root).
# Aufruf im entpackten Ordner:  ./install.sh      Entfernen:  ./install.sh --remove
set -e

BIN="$HOME/.local/bin"
SHARE="$HOME/.local/share/die-geile-insel"
APPS="$HOME/.local/share/applications"
ICONS="$HOME/.local/share/icons/hicolor/scalable/apps"
HERE="$(cd "$(dirname "$0")" && pwd)"

if [ "$1" = "--remove" ]; then
  pkill -x die-geile-insel 2>/dev/null || true
  rm -rf "$SHARE" "$BIN/die-geile-insel" "$APPS/die-geile-insel.desktop" "$ICONS/die-geile-insel.svg" \
         "${XDG_CONFIG_HOME:-$HOME/.config}/autostart/die-geile-insel.desktop"
  echo "Entfernt. Einstellungen bleiben in ${XDG_CONFIG_HOME:-$HOME/.config}/die-geile-insel"
  exit 0
fi

mkdir -p "$BIN" "$SHARE" "$APPS" "$ICONS"
pkill -x die-geile-insel 2>/dev/null || true
cp -r "$HERE"/. "$SHARE"/
chmod +x "$SHARE/die-geile-insel"
ln -sf "$SHARE/die-geile-insel" "$BIN/die-geile-insel"
cp "$HERE/die-geile-insel.svg" "$ICONS/die-geile-insel.svg"

cat > "$APPS/die-geile-insel.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=Die Geile Insel
Comment=Dynamic Island für Linux
Exec=$SHARE/die-geile-insel
Icon=die-geile-insel
Categories=Utility;
Terminal=false
EOF

echo "Installiert. Starten über das Anwendungsmenü oder mit: die-geile-insel"
if ! command -v playerctl >/dev/null 2>&1; then
  echo
  echo "Hinweis: Für die Musik-Anzeige wird 'playerctl' gebraucht:"
  echo "  Debian/Ubuntu: sudo apt install playerctl"
  echo "  Fedora:        sudo dnf install playerctl"
  echo "  Arch:          sudo pacman -S playerctl"
fi
