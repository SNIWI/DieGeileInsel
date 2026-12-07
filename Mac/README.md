# Die Geile Insel für macOS

Die macOS-Version der Insel: eine schwarze Pille oben in der Mitte des Bildschirms, auf MacBooks direkt am Notch. Sie klappt mit Federanimationen zu einer großen Island mit Seiten auf und blendet kurze Hinweise ein.

Oberfläche, Seiten, Hinweise, Animationen und Einstellungen sind dieselben Quelldateien wie unter Windows und Linux (aus WPF nach [Avalonia](https://avaloniaui.net) übertragen, siehe [Linux-Version](../Linux/README.md)). Für macOS neu geschrieben ist nur der Zugriff auf das System, im Ordner `Services`: CoreAudio, CoreGraphics, IOBluetooth, CoreBluetooth, AppKit und Vision, ohne Zusatzpakete.

> **Vorabversion.** Die macOS-Version ist unter Windows gebaut und noch nicht auf einem echten Mac geprüft. Die Prüfpunkte stehen in der [Testliste](TESTLISTE.md).

## Funktionen

| Bereich | Unter macOS |
|---|---|
| **Insel, Seiten, Hinweise, Animationen, Katzen** | gleich wie unter Windows; die Insel liegt über der Menüleiste und auf allen Schreibtischen, auch neben Vollbild-Apps |
| **Einstellungen** | gleiches Einstellungsfenster, dazu der Bereich „Berechtigungen (macOS)“ |
| **Musik** | Spotify und Musik mit Cover, Steuerung, Zufall und Wiederholen; andere Player (Browser, Podcasts, VLC) mit [media-control](https://github.com/ungive/media-control) |
| **Wetter, Weltuhr, Kalender, To Do, Notiz, Timer** | gleich (Open-Meteo, iCal-Adressen, Microsoft To Do) |
| **Gemini** | Fragen, Rechnen, Zusammenfassen und Übersetzen; **Text vom Bildschirm lesen** mit der Texterkennung von macOS |
| **Mitteilungen** | Mitteilungen anderer Apps als Hinweis und im Verlauf (braucht „Festplattenvollzugriff“), Antworten über die App |
| **Claude Code** | Pille, Fertig-Hinweis, Limits |
| **Discord** | Sprach-Overlay und Nachrichten über das lokale Discord-Socket |
| **AirPods** | Akku links/rechts/Case und Ohrerkennung mit Auto-Pause über Bluetooth; Geräuschkontrolle, wenn macOS den Kanal freigibt |
| **Geräte** | Bluetooth-Geräte mit Akku (auch Logitech per Bluetooth), Mac-Akku, Controller |
| **Ton und Helligkeit** | Lautstärke, Ausgabegerät und Mikrofon (CoreAudio), Helligkeit des eingebauten Bildschirms, externe Monitore mit `m1ddc` |
| **Werkzeuge** | Zwischenablage-Verlauf, App-Umschalter, Kurzbefehle, Downloads, Sprachmemo, Bildschirm sperren |
| **Ablage, Bildschirmfoto-Vorschau, Erweiterungen** | wie unter Linux; die Vorschau beobachtet den Ablageort von „Bildschirmfoto“ (Standard: Schreibtisch) |

Bedienung wie unter Windows: Antippen öffnet die Insel, nochmal antippen zeigt die Übersicht, Scrollen oder die Symbolleiste wechselt die Seiten, Gedrückthalten öffnet direkt die Übersicht, ein Rechtsklick öffnet das Menü. Die Insel erscheint nicht im Dock; Menü und Beenden gibt es über das Symbol in der Menüleiste.

## Installation

1. Aus dem neuesten macOS-Release die passende Datei laden: `die-geile-insel-mac-arm64.zip` (Apple Silicon, M1 bis M4) oder `die-geile-insel-mac-x64.zip` (Intel).
2. Entpacken und „Die Geile Insel.app“ in den Ordner „Programme“ ziehen.
3. Beim ersten Start: Rechtsklick auf die App → **Öffnen** → **Öffnen**. Die App ist nicht von Apple beglaubigt; ohne diesen Schritt meldet macOS „kann nicht geöffnet werden“. Alternativ im Terminal:

```sh
xattr -dr com.apple.quarantine "/Applications/Die Geile Insel.app"
```

4. Für den Autostart: Einstellungen → Allgemein → System → „Beim Anmelden starten“.

**Voraussetzung:** macOS 12 Monterey oder neuer. .NET steckt in der App.

### Berechtigungen

macOS fragt für jede Fähigkeit einzeln. Alles ist freiwillig; ohne eine Erlaubnis fällt nur die zugehörige Funktion weg. Einstellungen → Allgemein → „Berechtigungen (macOS)“ führt direkt zur passenden Stelle.

| Erlaubnis | Wofür |
|---|---|
| Bedienungshilfen | Einfügen aus dem Verlauf, Antworten auf Mitteilungen, Tasten senden |
| Bildschirmaufnahme | Text vom Bildschirm lesen, Fenstertitel im App-Umschalter |
| Festplattenvollzugriff | Mitteilungen anderer Apps mitlesen |
| Bluetooth | AirPods-Akku, Ohrerkennung, Geräuschkontrolle |
| Automation | Spotify und Musik anzeigen und steuern |
| Mikrofon | Sprachmemos |

Optional über [Homebrew](https://brew.sh): `brew install media-control` (Musik aus allen Playern) und `brew install m1ddc` (Helligkeit externer Monitore, Apple Silicon).

## Bauen

- **Auf einem Mac:** [.NET SDK 10](https://dotnet.microsoft.com/download), dann `./build-mac.sh` (Apple Silicon) oder `./build-mac.sh osx-x64` (Intel). Ergebnis: `Fertig/die-geile-insel-mac-*.zip`. Für das App-Symbol `brew install librsvg`.
- **Ohne Mac:** Der GitHub-Workflow „macOS-App“ baut beide Fassungen. Von Hand gestartet ohne Tag liegen die zips als Artefakt am Workflow-Lauf; mit einem Tag `mac-v…` hängt er sie an das Release.
- **Unter Windows** lässt sich das Projekt übersetzen (`dotnet build Mac/DynamicIsland.Mac.csproj -r osx-arm64`), aber nicht signieren und starten.
- **Ausprobieren ohne eigene Musik:** `"/Applications/Die Geile Insel.app/Contents/MacOS/die-geile-insel" --demo`

## Hinweise

- **Einstellungen und Protokoll:** `~/Library/Application Support/die-geile-insel/` (`einstellungen.json`, `protokoll.txt`).
- **Tastenkürzel:** Strg steht für die Control-Taste, Alt für Option. Strg + Alt + V öffnet also mit Control + Option + V den Verlauf.
- **Diktieren:** Die Kachel „Claude diktieren“ holt Claude nach vorn; das Diktat startet mit zweimal Fn (Diktierfunktion von macOS).
- **Nach einem Update** fragt macOS die Berechtigungen eventuell neu ab, weil die App nur ad hoc signiert ist.
- **Nicht möglich unter macOS:** Antworten im Hintergrund, Anrufknöpfe fremder Apps drücken, Liquid Glass, Ziehen in die Ablage (kommt mit einer späteren Version).
