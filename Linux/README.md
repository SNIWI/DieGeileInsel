# Die Geile Insel für Linux

Die Linux-Version der Insel: eine schwarze Pille oben in der Mitte des Bildschirms, die mit Federanimationen zu einer großen Island mit Seiten aufklappt und kurze Hinweise einblendet.

> [!NOTE]
> Version 2.8 ist eine Vorabversion: gebaut und unter Windows ausprobiert, aber noch auf keinem Linux-Rechner gestartet. Was zu prüfen ist, steht in der [Testliste](TESTLISTE.md). Zelda-Layouts, Kostüme zum Aussuchen und die Notch gibt es nur unter Windows.

Ab Version 2.0 ist die Linux-Version **deckungsgleich mit der Windows-Version**. Oberfläche, Seiten, Hinweise, Animationen und Einstellungen sind dieselben Quelldateien, die von WPF nach [Avalonia](https://avaloniaui.net) übertragen werden. Nur der Zugriff auf das System ist für Linux neu geschrieben (D-Bus, BlueZ, PipeWire/PulseAudio, X11). Was unter Linux anders läuft, steht im [Abgleich der Spezifikation](SPEZIFIKATION.md#anhang-abgleich-mit-der-windows-version).

## Funktionen

Alle Funktionen der [Windows-Version](../README.md), unter Linux so umgesetzt:

| Bereich | Unter Linux |
|---|---|
| **Insel, Seiten, Hinweise, Animationen, Katzen** | gleich wie unter Windows |
| **Einstellungen** | gleiches Einstellungsfenster mit allen Bereichen |
| **Musik** | jeder MPRIS-Player (Spotify, Browser, VLC, mpv …), Cover-Farbe, Player-Wechsel; Spotify-Player über die Web-API |
| **Wetter, Weltuhr, Kalender, To Do, Notiz, Timer** | gleich (Open-Meteo, iCal-Adressen, Microsoft To Do) |
| **Gemini** | Fragen, Rechnen, kopierten Text zusammenfassen oder übersetzen, **Text vom Bildschirm lesen** (Tesseract) |
| **Mitteilungen** | Mitteilungen aller Programme als Hinweis und im Verlauf, **Antworten** direkt aus der Island |
| **Claude Code** | Pille, Fertig-Hinweis, Limits; Spracheingabe über nerd-dictation |
| **Discord** | Sprach-Overlay und Nachrichten über das lokale Discord-Socket (auch Flatpak und Snap) |
| **AirPods** | Akku links/rechts/Case, Ohrerkennung mit Auto-Pause und **Geräuschkontrolle** (ANC, Transparenz, Adaptiv, Konversation) direkt über Bluetooth, ohne Zusatzdienst |
| **Geräte** | Bluetooth-Geräte mit Akku, Logitech-Mäuse und -Tastaturen, Laptop-Akku, USB-Speicher |
| **Ton und Helligkeit** | Lautstärke, Ausgabegerät und Mikrofon (PipeWire/PulseAudio), Helligkeit von Laptop und externen Monitoren |
| **Werkzeuge** | Zwischenablage-Verlauf (Strg + Alt + V), App-Umschalter, Kurzbefehle, Downloads mit Steam-Spielen, Sprachmemo, Bildschirm sperren |
| **Ablage** | Dateien, Bilder und Texte parken: hinein über die Zwischenablage oder „Datei wählen“, heraus über „Kopieren“ (Ziehen zwischen Programmen geht unter X11 nicht) |
| **Bildschirmfoto-Vorschau** | neues Bildschirmfoto im Screenshot-Ordner als Vorschau mit Ablage, Text lesen und Kopieren |
| **Erweiterungen** | eigene Skripte (`.sh`, `.py`, `.js`) starten mit der Insel und steuern sie über die lokale API, siehe [Anleitung](../docs/ERWEITERUNGEN.md) |

Bedienung wie unter Windows: Antippen öffnet die Insel, nochmal antippen zeigt die Übersicht, das Mausrad oder die Symbolleiste wechselt die Seiten. Gedrückthalten öffnet direkt die Übersicht. Ein Rechtsklick öffnet das Menü mit Einstellungen und Demos.

## Installation

Aus dem [neuesten Linux-Release](https://github.com/SNIWI/DieGeileInsel/releases?q=linux&expanded=true) die passende Datei herunterladen:

| Datei | Für |
|---|---|
| `die-geile-insel-linux-x64.tar.gz` | alle Distributionen, PC, Laptop, Steam Deck |
| `die-geile-insel-linux-arm64.tar.gz` | ARM, z. B. Raspberry Pi 4/5 (64 Bit) |
| `die-geile-insel_<version>_amd64.deb` | Debian, Ubuntu, Mint, Pop!_OS (`sudo apt install ./die-geile-insel_*.deb`) |
| `die-geile-insel-<version>-1.x86_64.rpm` | Fedora, openSUSE (`sudo dnf install ./die-geile-insel-*.rpm`), Bazzite (`rpm-ostree install ./die-geile-insel-*.rpm`) |
| `packaging/PKGBUILD` | Arch Linux (`makepkg -si` im Ordner `packaging`) |

So geht es mit dem Archiv:

1. Entpacken, dann im entpackten Ordner `sh install.sh` ausführen.
2. Über das Anwendungsmenü oder mit `die-geile-insel` starten.
3. Für den Autostart: Einstellungen → Allgemein → System → „Beim Anmelden starten“.

Entfernen: `sh ~/.local/share/die-geile-insel/install.sh --remove`

Die Insel meldet neue Versionen selbst. Abschalten lässt sich das unter Einstellungen → Allgemein → System.

### Voraussetzungen

| | |
|---|---|
| **System** | Linux x64 oder arm64, X11 oder Wayland über XWayland, ein Compositor für die Durchsichtigkeit (GNOME, KDE, Cinnamon, Xfce mit Compositing) |
| **Laufzeit** | keine, .NET steckt in der Datei |
| **Immer genutzt** | `busctl` (systemd), `pactl` (PipeWire oder PulseAudio), `bluetoothctl` (BlueZ) |

Diese Werkzeuge sind optional. Fehlt eines, fällt nur die zugehörige Funktion weg:

| Werkzeug | Wofür |
|---|---|
| `wmctrl`, `xdotool` | App-Umschalter, Antworten auf Mitteilungen, Einfügen aus dem Verlauf |
| `brightnessctl`, `ddcutil` | Helligkeit von Laptop bzw. externem Monitor |
| `tesseract` mit deutschem Sprachpaket | Text vom Bildschirm lesen |
| `grim`, `gnome-screenshot`, `spectacle` oder `scrot` | Bildschirmfoto für die Texterkennung |
| `pw-record` (PipeWire) | Sprachmemo |
| `spd-say` oder `espeak-ng` | Ansagen |
| `nerd-dictation` | Spracheingabe für Claude |

Beispiel Ubuntu: `sudo apt install wmctrl xdotool brightnessctl tesseract-ocr tesseract-ocr-deu espeak-ng`

## Bauen

- **Voraussetzung:** [.NET SDK 10](https://dotnet.microsoft.com/download) oder neuer. Die WPF-Brücke nutzt C# 14, das Programm selbst läuft auf .NET 8.
- **Unter Linux:** `./build-linux.sh` (oder `./build-linux.sh linux-arm64`), danach `./packaging/build-packages.sh` für .deb und .rpm.
- **Unter Windows:** `Linux-bauen.bat` (nur das Archiv).
- **Automatisch:** Der GitHub-Workflow „Linux-Pakete“ baut bei einem Tag `linux-v…` alle Pakete und hängt sie an das Release.
- **Ausprobieren ohne eigene Musik:** `die-geile-insel --demo` (Demo-Titel). Weitere Demos zeigt das Rechtsklick-Menü → Demos.
- **Windows-Oberfläche neu übertragen:** `tools/wpf2ava.ps1` und `tools/wpfpost.ps1`, siehe [Spezifikation, Abschnitt 13](SPEZIFIKATION.md#13-bauen-und-veröffentlichen).
- **Technische Beschreibung:** [SPEZIFIKATION.md](SPEZIFIKATION.md)
- **Testen auf echten Systemen:** [TESTLISTE.md](TESTLISTE.md)

## Hinweise

- **Einstellungen und Protokoll:** `~/.config/die-geile-insel/` (`einstellungen.json`, `protokoll.txt`). Schlüssel sind verschlüsselt und nur für den eigenen Benutzer lesbar.
- **Wayland:** Die Insel läuft über XWayland. Globale Tastenkürzel kommen dort nur an, wenn ein XWayland-Fenster den Fokus hat. Ein Kürzel lässt sich aber in den Desktop-Einstellungen anlegen.
- **GNOME-Leiste:** Verdeckt die Insel die obere Leiste, die Insel mit gedrückter rechter Maustaste etwas tiefer ziehen.
- **Doppelte Anzeigen:** Mitteilungen und Lautstärke zeigt der Desktop zusätzlich selbst. Wer nur die Insel will, schaltet die Anzeige im Desktop ab.
- **AirPods-Geräuschkontrolle:** Die AirPods müssen gekoppelt und verbunden sein. Läuft LibrePods, übernimmt die Insel den Kanal mit „LibrePods schließen & übernehmen“.
- **Symbol im Infobereich:** Unter GNOME braucht es die Erweiterung „AppIndicator“.
- **Bazzite, Silverblue, SteamOS:** läuft im Desktop-Modus, nicht im Spielmodus. Das Archiv installiert nur nach `~/.local` und geht deshalb auch auf schreibgeschützten Systemen.
- **Nicht möglich unter Linux:** Antworten im Hintergrund, Anrufknöpfe fremder Apps drücken, Liquid Glass, Microsoft Teams (kein natives Teams).
