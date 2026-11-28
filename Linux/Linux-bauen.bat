@echo off
title Die Geile Insel - Linux-Version bauen
cd /d "%~dp0"
if exist "Fertig\die-geile-insel" rmdir /s /q "Fertig\die-geile-insel"
dotnet publish DynamicIsland.Linux.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "Fertig\die-geile-insel" -nologo
if errorlevel 1 (
  pause
  exit /b 1
)
tar -czf "Fertig\die-geile-insel-linux-x64.tar.gz" -C Fertig die-geile-insel
echo.
echo Fertig: Fertig\die-geile-insel-linux-x64.tar.gz
pause
