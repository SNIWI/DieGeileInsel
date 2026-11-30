#!/usr/bin/env sh
# Baut .deb und .rpm aus dem fertigen Ordner von build-linux.sh.
# Aufruf (unter Linux, im Ordner Linux/):  ./packaging/build-packages.sh [linux-x64|linux-arm64]
# Braucht: dpkg-deb (für .deb) und rpmbuild (für .rpm); fehlt eins, wird das Paket übersprungen.
set -e
cd "$(dirname "$0")/.."
RID="${1:-linux-x64}"
SRC="Fertig/die-geile-insel"
[ -x "$SRC/die-geile-insel" ] || { echo "Erst ./build-linux.sh $RID ausführen."; exit 1; }
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' DynamicIsland.Linux.csproj)"
case "$RID" in
  linux-arm64) DEBARCH=arm64; RPMARCH=aarch64 ;;
  *)           DEBARCH=amd64; RPMARCH=x86_64 ;;
esac
cp packaging/die-geile-insel.desktop "$SRC/"

# ---- .deb (Debian, Ubuntu, Mint, Pop!_OS) ----
if command -v dpkg-deb >/dev/null 2>&1; then
  D="$(mktemp -d)"
  install -Dm755 "$SRC/die-geile-insel" "$D/opt/die-geile-insel/die-geile-insel"
  install -Dm644 "$SRC/die-geile-insel.svg" "$D/usr/share/icons/hicolor/scalable/apps/die-geile-insel.svg"
  install -Dm644 packaging/die-geile-insel.desktop "$D/usr/share/applications/die-geile-insel.desktop"
  mkdir -p "$D/usr/bin" "$D/DEBIAN"
  ln -s /opt/die-geile-insel/die-geile-insel "$D/usr/bin/die-geile-insel"
  cat > "$D/DEBIAN/control" <<EOF
Package: die-geile-insel
Version: $VERSION
Architecture: $DEBARCH
Maintainer: Die Geile Insel
Depends: libx11-6, libice6, libsm6, fontconfig
Recommends: bluez, pulseaudio-utils, wmctrl, xdotool, brightnessctl
Suggests: playerctl, ddcutil, tesseract-ocr, tesseract-ocr-deu, gnome-screenshot, pipewire-bin, espeak-ng
Section: utils
Priority: optional
Homepage: https://github.com/SNIWI/DieGeileInsel
Description: Dynamic Island für den Linux-Desktop
 Gleiche Oberfläche wie die Windows-Version: Musik, Spotify, Wetter, Kalender,
 To Do, Notiz, Gemini, Mitteilungen mit Antworten, AirPods, Bluetooth, Katzen.
EOF
  dpkg-deb --root-owner-group --build "$D" "Fertig/die-geile-insel_${VERSION}_${DEBARCH}.deb"
  rm -rf "$D"
else
  echo "dpkg-deb fehlt – .deb übersprungen."
fi

# ---- .rpm (Fedora, Bazzite, openSUSE) ----
if command -v rpmbuild >/dev/null 2>&1; then
  R="$(mktemp -d)"
  mkdir -p "$R/SOURCES" "$R/SPECS"
  tar -czf "$R/SOURCES/die-geile-insel.tar.gz" -C Fertig die-geile-insel
  rpmbuild -bb --target "$RPMARCH" --define "_topdir $R" --define "insel_version $VERSION" packaging/die-geile-insel.spec
  find "$R/RPMS" -name '*.rpm' -exec cp {} Fertig/ \;
  rm -rf "$R"
else
  echo "rpmbuild fehlt – .rpm übersprungen."
fi
ls -1 Fertig/*.deb Fertig/*.rpm 2>/dev/null || true
