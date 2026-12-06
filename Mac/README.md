# Die Geile Insel für Mac

Die Insel für MacBooks: Sie schmiegt sich an die Notch, wächst beim Drüberfahren und zeigt Musik, Timer und Hinweise. Mit Federanimationen klappt sie zu einer großen Island mit Seiten auf. Auf Macs ohne Notch hängt sie als schwarze Pille oben in der Mitte.

Die Mac-Version ist eine eigene, native App (Swift und SwiftUI, ohne Fremdbibliotheken). Aussehen, Farben und Seiten folgen der Windows-Version.

## Funktionen

| Bereich | Auf dem Mac |
|---|---|
| **Insel** | an der Notch, oben bündig mit kleinen Ohren, Federanimationen, Leuchten in der Farbe des Covers; über allen Fenstern, auch über Vollbild-Apps und auf allen Schreibtischen |
| **Musik** | Spotify und die Musik-App: Cover links und tanzende Balken rechts neben der Notch, kurzer Hinweis beim Songwechsel, Player mit Spulleiste |
| **Timer** | Countdown neben der Notch, Voreinstellungen, Pause, +1 Minute, Ton am Ende |
| **Ladekabel** | Hinweis beim Ein- und Ausstecken mit Akkustand (rot, gelb, grün) |
| **Bluetooth** | Kopfhörer und Geräte beim Verbinden und Trennen |
| **Ablage** | Dateien auf die Insel ziehen, dort parken und später wieder herausziehen |
| **Seiten** | Übersicht (Uhr, Wetter, Musik oder Termine), Player, Wetter (Open-Meteo), Kalender, Timer, To Do, Notiz, Ablage; einzeln abschaltbar |
| **Menüleiste** | Symbol mit Ein- und Ausblenden, Demos, Einstellungen und Beenden; kein Dock-Symbol |
| **Einstellungen** | Beim Anmelden starten, Öffnen beim Drüberfahren, Haptik auf dem Trackpad, Bildschirm, Breite, Leuchten, Aktivitäten, Seiten, Wetter-Ort |

## Bedienung

- **Drüberfahren** öffnet die große Island. Wer das nicht mag, schaltet es in den Einstellungen ab und **klickt** stattdessen.
- **Schließen**: Maus wegbewegen (wenn per Drüberfahren geöffnet) oder daneben klicken.
- **Seiten** wechselt man über die Symbole links neben der Notch, das Zahnrad rechts öffnet die Einstellungen.
- **Dateien** auf die Insel ziehen öffnet die Ablage. Zum Herausziehen eine Datei einfach anfassen, Doppelklick öffnet sie.

## Installation

Voraussetzung: macOS 13 (Ventura) oder neuer und [Xcode](https://apps.apple.com/de/app/xcode/id497799835) aus dem App Store (die Command Line Tools reichen auch).

1. Das Repository herunterladen oder klonen.
2. Im Finder den Ordner `Mac` öffnen und **`Insel-bauen.command`** doppelklicken (oder im Terminal `./Insel-bauen.command --install`, dann landet die App direkt in „Programme“ und startet).
3. Die fertige App liegt in `Mac/Fertig/Die Geile Insel.app`. Am besten nach „Programme“ ziehen und starten.

Fragt macOS beim Doppelklick nach dem Skript, mit Rechtsklick → „Öffnen“ bestätigen.

**In Xcode:** `Mac/Package.swift` öffnen und auf „Run“ klicken. So startet die Insel direkt aus Xcode, gut zum Ausprobieren und Weiterentwickeln. Für den Autostart und eigene Berechtigungen ist aber die gebaute App aus Schritt 2 besser.

**Fertige App von GitHub:** Der Workflow „Mac-App“ baut bei jeder Änderung im Ordner `Mac/` eine ZIP-Datei (Artefakt unter Actions) und hängt sie bei einem Tag `mac-v…` an das Release. Die App ist nur ad hoc signiert. Beim ersten Start deshalb Rechtsklick → „Öffnen“, oder unter Systemeinstellungen → Datenschutz & Sicherheit „Dennoch öffnen“ wählen.

### Berechtigungen

| Berechtigung | Wofür | Wann |
|---|---|---|
| Automation für Spotify bzw. Musik | Cover, Spulen und Knöpfe | macOS fragt beim ersten Titel |
| Kalender | Termine in Übersicht und Kalender | Einstellungen → Berechtigungen → Erlauben |
| Bluetooth | Geräte beim Verbinden | macOS fragt beim ersten Start |

Titel und Interpret kommen auch ohne Automation-Freigabe an, denn Spotify und Musik melden sie selbst.

## Was anders ist als unter Windows

- Musik kommt aus Spotify und der Musik-App. Browser und andere Player kann macOS fremden Apps nicht mehr zeigen.
- Mitteilungen anderer Apps darf unter macOS keine App mitlesen. Die Insel zeigt deshalb keine fremden Mitteilungen und bietet kein Antworten.
- Teams, Discord, Claude Code, Gemini und Erweiterungen gibt es auf dem Mac (noch) nicht.

## Aufbau

| Datei | Inhalt |
|---|---|
| `App.swift` | Start, Menüleiste, Einstellungsfenster |
| `IslandWindow.swift` | Fenster an der Notch, Maus verfolgen, Durchklicken, Öffnen beim Drüberfahren |
| `Island.swift` | Zustand: Ruhe, Live, Hinweis, große Island; Größen und Hinweis-Warteschlange |
| `IslandView.swift` | Form der Insel, kleine Pille, Hinweise |
| `ExpandedView.swift` | große Island mit allen Seiten |
| `MediaCenter.swift` | Spotify und Musik über verteilte Mitteilungen und AppleScript |
| `Services.swift` | Timer, Akku, Bluetooth, Wetter, Kalender, To Do, Ablage |
| `SettingsView.swift`, `Prefs.swift`, `Theme.swift` | Einstellungen, Farben, Helfer |
