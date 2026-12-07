#!/usr/bin/env sh
# Baut die macOS-Version als App („Die Geile Insel.app“) und packt sie als zip.
# Muss auf einem Mac laufen (Signatur mit codesign). Aufruf: ./build-mac.sh [osx-arm64|osx-x64]
set -e
cd "$(dirname "$0")"
RID="${1:-osx-arm64}"
VERSION="$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' DynamicIsland.Mac.csproj | head -1)"
OUT="Fertig/$RID"
APP="$OUT/Die Geile Insel.app"
rm -rf "$OUT"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

dotnet publish DynamicIsland.Mac.csproj -c Release -r "$RID" --self-contained true \
  -p:UseAppHost=true -p:DebugType=none -o "$APP/Contents/MacOS" -nologo

sed "s/@VERSION@/$VERSION/g" packaging/Info.plist > "$APP/Contents/Info.plist"

# Symbol aus der SVG-Grafik (braucht rsvg-convert aus librsvg; ohne bleibt das Standardsymbol)
if command -v rsvg-convert >/dev/null 2>&1; then
  ICONSET="$OUT/AppIcon.iconset"
  mkdir -p "$ICONSET"
  for s in 16 32 128 256 512; do
    rsvg-convert -w $s -h $s ../Linux/Assets/die-geile-insel.svg -o "$ICONSET/icon_${s}x${s}.png"
    rsvg-convert -w $((s*2)) -h $((s*2)) ../Linux/Assets/die-geile-insel.svg -o "$ICONSET/icon_${s}x${s}@2x.png"
  done
  iconutil -c icns "$ICONSET" -o "$APP/Contents/Resources/AppIcon.icns"
  rm -rf "$ICONSET"
fi

# Ad-hoc-Signatur (Apple Silicon startet unsignierte Programme nicht)
codesign --force --deep --sign - "$APP"

ZIP="Fertig/die-geile-insel-mac-${RID#osx-}.zip"
rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"
echo "Fertig: $ZIP"
