# Die Geile Insel für Linux

Die Linux-Version der Insel: eine schwarze Pille oben in der Mitte des Bildschirms. Sie wächst mit Federanimationen zu Seiten mit Musik, Wetter, Weltuhr, Timer und Kalender. Gebaut mit [Avalonia](https://avaloniaui.net), im gleichen Look wie die Windows-Version.

Das ist die **Kern-Version**. Funktionen, die nur mit Windows-Schnittstellen gehen, fehlen hier: AirPods, Teams, Discord, Mitteilungen und Antworten, Bildschirmtext-Erkennung, Logitech, Claude-Code-Anzeige.

## Funktionen

| | |
|---|---|
| **Kompakt** | Uhrzeit mit Wetter oder Akku · bei Musik Cover, Titel und Equalizer · laufender Timer |
| **Start** | große Uhr (antippen öffnet die Weltuhr), Wetter, nächster Termin, Akku, Mini-Player |
| **Musik** | Cover, Titel, Spulleiste zum Ziehen, Zurück / Play-Pause / Weiter mit Morph-Animation |
| **Wetter** | aktuelle Werte und die nächsten Stunden (Open-Meteo, ohne Konto) |
| **Weltuhr** | bis zu 6 Städte mit analogem Mini-Zifferblatt (Tag hell, Nacht dunkel) |
| **Timer** | Vorauswahl, Ring mit Restzeit, Pause, Klang beim Ablauf |
| **Kalender** | iCal-Adressen (Google, Outlook, iCloud, Nextcloud), Serientermine |
| **Hinweise** | neuer Titel, Ladekabel an/ab, Akku schwach, Timer abgelaufen |

Bedienung: Insel anklicken öffnet sie, Mausrad wechselt die Seiten, Maus wegbewegen schließt sie. Rechtsklick öffnet das Menü mit den Einstellungen.

## Installation

1. Aus dem [Linux-Release](https://github.com/SNIWI/DieGeileInsel/releases/tag/linux-v1.5.0) `die-geile-insel-linux-x64.tar.gz` (PC, Laptop, Steam Deck) oder `die-geile-insel-linux-arm64.tar.gz` (z. B. Raspberry Pi) herunterladen und entpacken
2. Im entpackten Ordner: `sh install.sh`
3. Starten über das Anwendungsmenü oder mit `die-geile-insel`
4. Einstellungen → „Mit dem Rechner starten“ für Autostart

Entfernen: `sh ~/.local/share/die-geile-insel/install.sh --remove`

| Voraussetzung | |
|---|---|
| **System** | Linux x64 oder arm64, X11 oder Wayland über XWayland |
| **Laufzeit** | keine – .NET ist in der Datei enthalten |
| **Für Musik** | `playerctl` (Debian/Ubuntu: `sudo apt install playerctl`, Fedora: `sudo dnf install playerctl`, Arch: `sudo pacman -S playerctl`) |
| **Durchsichtigkeit** | ein Compositor (bei GNOME, KDE, Cinnamon, Xfce mit Compositing eingebaut) |

## Bauen

- Voraussetzung: [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Unter Linux: `./build-linux.sh` (oder `./build-linux.sh linux-arm64`)
- Unter Windows: `Linux-bauen.bat`
- Ergebnis: `Fertig/die-geile-insel-linux-x64.tar.gz`
- Ausprobieren ohne Musik: `die-geile-insel --demo`
- Technische Beschreibung: [SPEZIFIKATION.md](SPEZIFIKATION.md)

## Hinweise

- **Einstellungen:** `~/.config/die-geile-insel/einstellungen.json` (nur für den eigenen Benutzer lesbar, enthält evtl. Kalender-Adressen)
- **Protokoll:** `~/.config/die-geile-insel/protokoll.txt`
- **GNOME-Leiste:** Wenn die Insel die obere Leiste verdeckt, in den Einstellungen den Abstand vom oberen Rand erhöhen (z. B. 34)
- **Wayland:** Die Insel läuft über XWayland. Reine Wayland-Sitzungen ohne XWayland erlauben Fenstern nicht, ihre Position selbst zu wählen
- **Symbol im Infobereich:** braucht unter GNOME die Erweiterung „AppIndicator“
- **Bazzite, Silverblue, SteamOS:** läuft im Desktop-Modus, nicht im Spielmodus. Installiert wird nur nach `~/.local`, das geht auch auf schreibgeschützten Systemen. `playerctl` bei Bedarf mit `brew install playerctl` oder `rpm-ostree install playerctl` (danach neu starten)
