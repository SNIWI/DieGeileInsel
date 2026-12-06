#!/bin/bash
# Baut „Die Geile Insel.app“ und legt sie in den Ordner „Fertig“ neben diesem Skript.
# Voraussetzung: Xcode (oder die Command Line Tools) mit Swift 5.9 oder neuer, macOS 13 oder neuer.
# Im Finder doppelklicken oder im Terminal: ./Insel-bauen.command   (mit --install wird nach /Programme kopiert)
set -euo pipefail
cd "$(dirname "$0")"

APP="Fertig/Die Geile Insel.app"
echo "▸ Baue (Release, Apple Silicon und Intel) …"
if swift build -c release --arch arm64 --arch x86_64 >/dev/null 2>&1; then
    BIN="$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)/DieGeileInsel"
else
    echo "  (nur für diesen Mac)"
    swift build -c release
    BIN="$(swift build -c release --show-bin-path)/DieGeileInsel"
fi

echo "▸ Packe die App …"
rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$BIN" "$APP/Contents/MacOS/DieGeileInsel"
cp Support/Info.plist "$APP/Contents/Info.plist"

# App-Symbol aus Support/AppIcon.png
ICONSET="$(mktemp -d)/AppIcon.iconset"
mkdir -p "$ICONSET"
for s in 16 32 128 256 512; do
    sips -z $s $s Support/AppIcon.png --out "$ICONSET/icon_${s}x${s}.png" >/dev/null
    sips -z $((s * 2)) $((s * 2)) Support/AppIcon.png --out "$ICONSET/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"

# Ad-hoc signieren: reicht zum Starten auf diesem Mac
codesign --force --deep --sign - "$APP"
echo "✓ Fertig: $(pwd)/$APP"

if [[ "${1:-}" == "--install" ]]; then
    pkill -x DieGeileInsel 2>/dev/null || true
    rm -rf "/Applications/Die Geile Insel.app"
    cp -R "$APP" /Applications/
    echo "✓ Installiert in /Programme"
    open "/Applications/Die Geile Insel.app"
fi
