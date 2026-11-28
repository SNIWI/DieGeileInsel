#!/usr/bin/env sh
# Baut die Linux-Version (eigenständig, ohne installiertes .NET lauffähig).
# Aufruf: ./build-linux.sh [linux-x64|linux-arm64]
set -e
cd "$(dirname "$0")"
RID="${1:-linux-x64}"
OUT="Fertig/die-geile-insel"
rm -rf "$OUT"
dotnet publish DynamicIsland.Linux.csproj -c Release -r "$RID" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "$OUT" -nologo
chmod +x "$OUT/die-geile-insel" "$OUT/install.sh"
tar -czf "Fertig/die-geile-insel-$RID.tar.gz" -C Fertig die-geile-insel
echo "Fertig: Fertig/die-geile-insel-$RID.tar.gz"
