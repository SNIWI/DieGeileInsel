# Changelog

Alle wichtigen Änderungen an Die Geile Insel. Neueste Version oben.

## [Unveröffentlicht]

### Neu

- Lade-Animation: Beim Einstecken des Ladegeräts läuft die Akkufüllung hoch, der Blitz springt federnd auf und ein Lichtstreifen wandert durch die Füllung; einstellbar unter Animationen › Aufladen (an/aus, Ablauf, Tempo, Farbe)
- Lade-Anzeige am Bildschirmrand: auf Wunsch als eigene kleine Pille oben links oder oben rechts statt in der Island
- WLAN-Name beim Verbinden und beim Wechsel des Netzes (braucht unter Windows 11 die Standortfreigabe für Desktop-Apps, sonst wie bisher „Online“)
- Notch-Modus: Island klebt oben am Bildschirmrand, oben gerade und unten rund; Form „Geschwungen (MacBook)“ mit nach innen gewölbten Übergängen oder „Gerade“
- Eigene Tastenkürzel: jede Funktion unter Einstellungen › Tastenkürzel frei belegen (aufnehmen, zurücksetzen, ausschalten), Warnung bei doppelt oder von anderen Programmen belegten Kürzeln; neue Funktionen Timer, Einstellungen, Notch an/aus und Akkustand
- Akku voll: Hinweis mit Aufleuchten, wenn beim Laden 80, 90 oder 100 % erreicht sind; bei „Akku schwach“ pulsiert der Akku rot
- Notch: Maus drauf klappt die Notch auf (abschaltbar), der kleine Kreis daneben wird zur zweiten kleinen Notch
- Beispiele in den Einstellungen: Knöpfe bei Laden, WLAN und Notch sowie ein Abschnitt „Beispiele“ mit allen Demos; im Demo-Menü neu „Laden am Rand“, „WLAN verbunden“ und „Notch-Modus“
- Android-Version für Tablets (Ordner `Android/`, eigene README): native App ohne Fremdbibliotheken, Insel als Überlagerung über allen Apps mit Federanimationen; Musik aus jeder Mediensitzung mit Cover, Balken und Wischen zum Titelwechsel; Mitteilungen mit Antworten direkt aus der Insel und Verlauf; Timer, Download-Fortschritt, Ladekabel und Bluetooth als Live-Aktivität bzw. Hinweis; große Island mit Übersicht, Player, Wetter, Kalender, Timer, To Do, Notiz und Mitteilungen; Einstellungen mit Einrichtung, Schnelleinstellungs-Kachel und Autostart; Workflow „Android-APK“ (Tag `android-v…`)
- Ablage: Dateien, Bilder und Texte auf die Island ziehen, dort parken und später wieder herausziehen; Seite und Kachel „Ablage“, Knopf „Aus Zwischenablage“, beim Hineinziehen auf Wunsch direkt in Obsidian
- Bildschirmfoto-Vorschau: nach Snipping Tool, Win + Druck oder ShareX ein Vorschaubild zum Herausziehen, mit Knöpfen für Ablage, Text lesen und Ordner
- Erweiterungen: eigene Skripte (PowerShell, Python, Node, Programme) im Ordner „Erweiterungen“ starten mit der Island und steuern sie über die lokale API; Einstellungsseite mit Schaltern und Beispiel, Anleitung in `docs/ERWEITERUNGEN.md`
- Lokale API: `/state` (Zustand als JSON), `/events` (Ereignis-Strom für Antippen, Knöpfe und Songwechsel), `/shelf` (Ablage), bei `/show` neu `image`, `btn` und `open`
- Kamera- und Mikrofon-Punkte antippen zeigt, welche Apps sie gerade benutzen
- Linux: Ablage (über Zwischenablage und Dateiauswahl, da X11 unter Avalonia kein Ziehen zwischen Programmen kennt), Bildschirmfoto-Vorschau über den Screenshot-Ordner, Erweiterungen (`.sh`, `.py`, `.js`, ausführbare Dateien)
- macOS-Version (Vorabversion, noch nicht auf einem Mac geprüft): gleiche Oberfläche wie unter Windows und Linux, Systemzugriff über CoreAudio, IOBluetooth, CoreBluetooth, AppKit und Vision; Insel über der Menüleiste und am Notch, Musik aus Spotify und Musik (andere Player mit media-control), Mitteilungen über die Datenbank der Mitteilungszentrale, Texterkennung von macOS, Bereich „Berechtigungen (macOS)“; Ordner `Mac/`, GitHub-Workflow „macOS-App“ (Tag `mac-v…`)

### Geändert

- README gekürzt: nur noch Animationen und kurze Stichpunkte, Details in der Spezifikation
- Lokale API: `/state` liefert jetzt auch `claude` (Sitzung und Limits), `weather` und `next` (nächster Termin), z. B. für Smart-Dock
- Lokale API lehnt Aufrufe aus Webseiten im Browser ab, damit keine Seite Pillen setzen oder mitlesen kann
- Für Tests: `INSEL_DATEN`, `INSEL_INSTANZ` und `INSEL_API_PORT` starten eine zweite, getrennte Insel

### Behoben

- Tastenkürzel 7–9 (KI, Texterkennung, To Do) blieben nach dem Beenden bei Windows angemeldet
- Linux: kopierte Bilder landeten nie im Zwischenablage-Verlauf
- Linux: Umlaute im Menü des Infobereichs waren verstümmelt („Insel Ã¶ffnen“)

## [2.0.0] – 03.12.2026

Ab dieser Version tragen Windows und Linux dieselbe Versionsnummer (Tags `v2.0.0` und `linux-v2.0.0`).

### Neu

- Linux 2.0.0: deckungsgleich mit der Windows-Version. Oberfläche, alle Seiten, Hinweise, Animationen, Katzen und das Einstellungsfenster sind die übertragenen Windows-Dateien (WPF → Avalonia mit `Linux/tools/wpf2ava.ps1` und `wpfpost.ps1`, WPF-Brücke in `Linux/Core/`). Dazu ein neuer Systemzugriff für Linux:
  - Musik über MPRIS
  - Mitteilungen über D-Bus, mit Antworten
  - Bluetooth und AirPods über BlueZ, AirPods-Geräuschkontrolle direkt über L2CAP ohne Zusatzdienst
  - Ton über PipeWire/PulseAudio, Helligkeit über brightnessctl/ddcutil
  - Logitech-Akku über sysfs, App-Umschalter über wmctrl
  - Text vom Bildschirm lesen mit Tesseract, Klick-Durchlass über XShape, globale Tastenkürzel über X11
  - Windows-Ziele (`ms-settings:`, `calc.exe` …) öffnen die passenden Programme von GNOME, KDE, Cinnamon und XFCE

  Außerdem eine eigene Spezifikation und README für Linux, Pakete für Debian/Ubuntu (.deb), Fedora/Bazzite (.rpm) und Arch (PKGBUILD) samt GitHub-Workflow. Zum Bauen ist jetzt das .NET SDK 10 nötig.
- Linux-Version (Kern-Version mit Avalonia, Ordner `Linux/`, eigene Spezifikation): Insel mit Federanimationen, Musik über MPRIS (playerctl), Start, Wetter, Weltuhr, Timer, Kalender, Hinweise zu Titel, Ladekabel und Timer; eigenständige Datei für linux-x64 und linux-arm64, Installation per `install.sh`, läuft auch auf Bazzite im Desktop-Modus (Release linux-v1.5.0)
- Antworten-Knopf pro App ein- und ausschaltbar (Einstellungen → Hinweise)
- Licht beim Verbinden nach Akkustand: rot, gelb, grün mit einstellbaren Grenzen (Einstellungen → Animationen)
- Player bei Webseiten: Logo und Name der Seite statt Chrome-Logo und „Google Chrome“
- Notiz: neue Seite und Kachel zum schnellen Aufschreiben, speichert automatisch
- Weltuhr: Uhr in der Übersicht antippen zeigt Uhrzeiten anderer Städte, Städte einstellbar wie beim Wetter (Einstellungen → Weltuhr), auch als Seite und Kachel
- Player: Play/Pause-Symbol verwandelt sich weich, Schatten des Covers wird beim Pausieren flacher
- Player-Animationen: Cover gleitet beim Songwechsel in Richtung Weiter/Zurück, Titel mit Unschärfe, Leuchten wechselt die Farbe fließend und atmet, Knöpfe stupsen, kleine Island federt beim Songwechsel
- Antworten: nach dem Senden zurück zum vorherigen Fenster, App wird wieder minimiert, wenn sie es vorher war
- Antworten: unsichtbar senden, wenn die App es zulässt und der Chat schon offen ist (nicht bei WhatsApp und Discord möglich)

### Geändert

- Mitteilungen über Smartphone-Link standardmäßig ohne Antworten-Knopf
- Player aufgeräumt: schlanke Spulleiste, Knopf erst beim Drüberfahren, links gespielte und rechts verbleibende Zeit; Songwechsel gleitet ruhiger ohne Nachfedern; Leuchten atmet nur, während Musik läuft

### Behoben

- USB-Stick und externe Festplatte zeigten beim Einstecken einen Ring, der wie eine Akkuanzeige aussah; jetzt freier Speicher mit Balken (blau, ab 80 % belegt orange, ab 90 % rot)
- Titel im Player war bei Streams im Browser nur eine Adresse (z. B. „stream.example.com/live.mp3“); jetzt „Livestream“ oder der Dateiname, leere Spulleiste bei Livestreams ausgeblendet
- Titel im Player wurde nach dem Songwechsel nicht mehr ganz scharf (Unschärfe blieb aktiv)
- Kalender: abgelaufene Adresse (401) schrieb alle 10 Minuten einen Fehler ins Protokoll; jetzt einmal, mit Hinweis „neu kopieren“

## [1.5.0] – 24.11.2026

### Neu

- Nachrichten-Verlauf: die letzten 30 Nachrichten mit App-Logo, nur im Arbeitsspeicher (Rechtsklick → Nachrichten, Kachel „Nachrichten“)
- Animationen frei kombinierbar: App, Licht und Hüpfen pro Ereignis beliebig zusammen
- Mehrere Licht-Effekte gleichzeitig (z. B. Umlauf + Schein)
- Eigene Farbe pro App (Nachrichten) und pro Gerät (Bluetooth, Controller, USB-Stick)
- Wetter: 7 Tage als Wochenübersicht, Tag antippen öffnet die Stunden dieses Tages
- Musikdienste erkannt: YouTube Music, YouTube, Deezer, TIDAL, Amazon Music, Qobuz, Bandcamp, VLC, foobar2000, MusicBee, AIMP, Winamp und weitere

### Geändert

- Lichtring neu: Komet mit weichem Schweif oder Streifen, Ende wählbar (weich auslaufen oder Rahmen schließen)
- Animations-Einstellungen neu gestaltet: Kapseln zur Mehrfachauswahl, eine Karte pro Ereignis
- Claude: neu gezeichnetes Logo, Kreis und Logo in der eingestellten Claude-Farbe
- „Claude ist fertig“ verschwindet mit dem Hochfahren der Island; Antippen kurz danach holt die Meldung zurück
- Haken bei „Claude ist fertig“ mit mehr Abstand zum Rand
- Kopfhörer statt AirPods als Standard; AirPods-Funktionen (mit WPods) nur nach Einschalten
- Wetter-Seite ohne Stundenleiste, Stunden nur auf Knopfdruck

### Behoben

- Acht Seiten in den Einstellungen ohne Symbol; Discord, Claude und Teams zeigen jetzt ihr Logo
- „Gerät verbunden“ zeigte mit der Einstellung „App“ kein Licht

## [1.4.0] – 24.11.2026

### Neu

- Microsoft Teams: Seite im Teams-Look während einer Besprechung (Mikro, Kamera, Hand, Chat, Unschärfe, Reaktionen, Verlassen)
- `Strg + Alt + M` schaltet in einer Besprechung das Teams-Mikro

### Geändert

- Neues Design: Übersicht im Apple-Stil, alle Seiten mit einheitlicher Kopfzeile, Discord-Seite im Discord-Look
- Größere Vorschau-Animationen im README

## [1.3.0]

### Neu

- Wetter und Kalender als eigene Seiten, einzeln an- und abschaltbar
- Farbige Wetter-Symbole in kleiner Ansicht, Seite und Widget
- Schriftgröße und Stil der Seiten einstellbar, global oder pro Seite

### Geändert

- Größere Seitensymbole, Datum mit vollem Wochentag
- Antworten-Knopf nur noch bei Chat-Apps
- Kalender zeigt Ladefehler statt „Wird geladen …“

### Behoben

- Anzeige „-0°“

## [1.2.0]

### Behoben

- Claude-Laufzeit zählt ab der eigenen Nachricht, auch nach Neustart der Island
- Claude-Limits nur noch mit echten Werten aus Claude Code
- Logitech: schlafende Maus behält den letzten Akkustand

## [1.1.0]

### Neu

- Obsidian: Text, Links und Dateien auf die Island ziehen
- Mehrere KI-Anbieter: Gemini, ChatGPT, Grok, Claude, Mistral, DeepSeek, OpenRouter
- Anrufe annehmen (WhatsApp, Teams, Discord), App-Logo bei jeder Mitteilung
- Claude per Spracheingabe, Katzen-Laune nach Tageszeit und Wetter, Suche in den Einstellungen
- Logitech-Akku, Claude-Limits

## [1.0.0]

- Erste Version als einzelne EXE
