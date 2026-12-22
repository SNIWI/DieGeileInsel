@echo off
title Die Geile Insel - Pruefung
cd /d "%~dp0.."
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Das .NET SDK wurde nicht gefunden: https://dotnet.microsoft.com/download
  pause
  exit /b 1
)
dotnet run --project Tests\Pruefung -c Debug
echo.
pause
