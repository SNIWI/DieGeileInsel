# Spezifikation – Die Geile Insel für Linux

- **Produkt:** Dynamic Island für den Linux-Desktop (Kern-Version)
- **Version:** 1.5.0
- **Stand:** 28.11.2026
- **Windows-Version:** [../SPEZIFIKATION.md](../SPEZIFIKATION.md) · **Änderungen:** [../CHANGELOG.md](../CHANGELOG.md)
- **Sprache der App:** Deutsch
- **Plattform:** Linux x64 und arm64, X11 oder Wayland über XWayland

---

## 1. Überblick

- Schwarze Pille oben in der Mitte des Bildschirms, im gleichen Look wie die Windows-Version
- Wächst und schrumpft mit gedämpften Federn
- Kompakt: Uhrzeit mit Wetter, laufende Musik oder Timer
- Aufgeklappt: große Insel mit sechs Seiten (Start, Musik, Wetter, Weltuhr, Timer, Kalender)
- Kurze Hinweise: neuer Titel, Ladekabel, Akku schwach, Timer abgelaufen

### Ziele

- **Gleiches Gefühl wie unter Windows:** gleiche Farben, Maße, Animationen und Texte
- **Unaufdringlich:** kleine Pille, das Fenster ist nie größer als die Insel (keine unsichtbare Fläche, die Klicks abfängt)
- **Ohne Abhängigkeiten:** eine eigenständige Datei; nur für Musik wird `playerctl` gebraucht
- **Lokal:** keine eigene Cloud; Wetter und Städtesuche über Open-Meteo ohne Konto, Kalender nur über eingetragene Adressen

### Abgrenzung zur Windows-Version

Nicht enthalten, weil sie Windows-Schnittstellen brauchen: AirPods und Bluetooth-Geräte, Microsoft Teams, Discord, Windows-Mitteilungen mit Antworten und Anrufen, Texterkennung (OCR), Logitech, Claude-Code-Anzeige, Downloads, Spotify-Konto, KI-Anbieter, Obsidian, To Do, Katzen, lokale API, globale Tastenkürzel, Liquid-Glass-Regler.

---

## 2. Technik

- **Sprache / UI:** C#, [Avalonia](https://avaloniaui.net) 11.3, keine XAML-Dateien – Oberfläche komplett im Code
- **Thema:** Fluent, dunkel; Schrift Inter (mitgeliefert über `Avalonia.Fonts.Inter`)
- **Laufzeit:** .NET 8 (`net8.0`), `RollForward=Major`
- **Veröffentlichung:** eigenständige Einzeldatei (`--self-contained`, `PublishSingleFile`, native Bibliotheken eingebettet), ca. 88 MB, gepackt ca. 38 MB
- **Pakete:** `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter` (alle 11.3.23)
- **Systemzugriff:** `playerctl` als Unterprozess, `/sys/class/power_supply`, `/proc/stat`, `/proc/meminfo`, `pw-play`/`paplay` für den Timer-Klang
- **Einzelinstanz:** benannter Mutex `DieGeileInsel.Linux.<Benutzer>`; zweiter Start schreibt „läuft bereits“ und beendet sich
- **Datenordner:** `$XDG_CONFIG_HOME/die-geile-insel` (Standard `~/.config/die-geile-insel`)
  - `einstellungen.json` (Rechte 600, atomar über `.tmp` geschrieben)
  - `protokoll.txt` (Fehler, wird ab 512 KB neu begonnen)
- **Takt:** `DispatcherTimer`, 250 ms (4×/s); Animationen getrennt über `RequestAnimationFrame`

---

## 3. Architektur

```mermaid
flowchart LR
    subgraph Fenster
        IW[IslandWindow<br/>Pille · Federn · Takt · Hinweise]
        SW[SettingsWindow<br/>Einstellungen]
    end
    subgraph Seiten
        P[Page<br/>Basisklasse]
        HP[Start] --- MP[Musik] --- WP[Wetter]
        WC[Weltuhr] --- TP[Timer] --- CP[Kalender]
    end
    subgraph Dienste
        M[MediaService<br/>playerctl]
        W[WeatherService<br/>Open-Meteo]
        C[CalendarService<br/>iCal]
        S[SystemInfo<br/>/sys · /proc]
        T[TimerService]
        ST[Settings<br/>JSON]
    end
    App --> IW
    IW --> P
    P --> HP & MP & WP & WC & TP & CP
    IW --> M & W & C & S & T & ST
    IW --> SW
```

### 3.1 Hauptbausteine

- **`Program`** – Einstieg, Einzelinstanz, Fehlerprotokoll, Schalter `--demo`
- **`App`** – Avalonia-Anwendung, Thema, Insel-Fenster, Symbol im Infobereich
- **`IslandWindow`** – Pille, kompakte Ansichten, Hinweise, Seitenwechsel, Federn, Fenstergröße und -position, Takt
- **`Page`** – Basisklasse einer Seite: `Key`, Symbol, `Build()` (einmalig), `Update()` (4×/s, nur wenn sichtbar)
- **`SettingsWindow`** – Einstellungen, speichert jede Änderung sofort
- **`Ui`** – Farben, Text, Symbole (24 × 24-Pfade), runde Knöpfe mit Drück-Effekt, Chips, `SeekBar`, `Bars`, `Ring`, `Dial`, `BatteryGlyph`, `DemoCover`
- **`WeatherIcon`** – farbige Wetter-Symbole als Vektorgrafik (aus der Windows-Version übernommen)
- **`Spring`** – gedämpfte Feder (Steifigkeit, Dämpfungsgrad, Ruheschwelle), Teilschritte von 4 ms

### 3.2 Anzeige-Auswahl (`Relayout`)

1. Aufgeklappt → aktuelle Seite
2. Hinweis aktiv → Hinweis
3. sonst kompakt, Vorrang: **Timer** › **Musik** › **Uhrzeit**

---

## 4. Darstellung

### 4.1 Zustände und Größen (geräteunabhängige Pixel)

| Zustand | Breite | Höhe | Eckenradius |
|---|---|---|---|
| Uhrzeit | 210 | 34 | 17 |
| Musik | 320 | 34 | 17 |
| Timer | 236 | 34 | 17 |
| Zeiger darüber (kompakt) | +12 | +3 | +1,5 |
| Hinweis „neuer Titel“ | 360 | 58 | 29 |
| Hinweis Akku / Ladekabel | 280 | 38 | 19 |
| Hinweis Timer abgelaufen | 320 | 44 | 22 |
| Aufgeklappt | 440 | 252 | 40 |

### 4.2 Federn

| Feder | Steifigkeit | Dämpfung |
|---|---|---|
| Größe beim Wachsen | 320 (kompakt) / 260 (aufgeklappt) | 0,72 – leichtes Überschwingen |
| Größe beim Schrumpfen | wie oben | 0,90 – ruhig |
| Seitenwechsel (Versatz 46 px) | 380 | 0,90 |
| Stupser (Cover, Play/Pause) | 420 | 0,55 |
| Cover beim Pausieren (auf 0,88) | 420 | 0,85 |

- Inhalt der großen Insel blendet abhängig von der Höhe ein (quadratisch ab 60 px), damit nichts in zu kleiner Fläche erscheint
- Kompakter Inhalt blendet beim Aufklappen schnell aus, beim Zuklappen weich ein
- Hinweise blenden mit der Höhe ein

### 4.3 Fenster

- Ohne Rahmen, durchsichtig, immer oben, nicht in der Taskleiste, ohne Fokus beim Erscheinen
- Schatten der Pille: Unschärfe 22, Versatz 6, Schwarz 43 %; Rand für den Schatten 26 px (links, rechts, unten)
- **Größe folgt der Insel:** beim Wachsen sofort groß (mit Reserve gegen Überschwingen), beim Schrumpfen erst, wenn alle Federn ruhen – so fängt keine durchsichtige Fläche Klicks ab
- **Position:** waagerecht mittig auf dem gewählten Bildschirm, oben mit einstellbarem Abstand; berücksichtigt die Bildschirmskalierung

---

## 5. Bedienung

| Aktion | Wirkung |
|---|---|
| Klick auf die kompakte Insel | aufklappen: Musik-Seite bei Musik oder Titel-Hinweis, Timer-Seite bei Timer, sonst zuletzt gezeigte Seite |
| Mausrad (senkrecht oder waagerecht) | vorige / nächste Seite |
| Symbol in der Leiste oben | Seite direkt öffnen |
| Schieberegler-Symbol oben rechts | Einstellungen |
| Maus verlässt die Insel | nach 0,9 s zuklappen (zurück darüber bricht ab) |
| Klick in ein anderes Fenster | zuklappen |
| Rechtsklick | Menü: Einstellungen, Demo-Modus, Beenden |
| Symbol im Infobereich | Klick öffnet die Startseite; Menü: Insel öffnen, Einstellungen, Beenden |

Knöpfe werden beim Drücken auf 88 % verkleinert und lösen nur aus, wenn die Maus beim Loslassen noch darauf ist.

---

## 6. Seiten

Leiste oben mit kleinen Symbolen; die aktive Seite ist weiß hinterlegt. Reihenfolge und Sichtbarkeit über Einstellungen → Seiten.

### 6.1 Start

- Links: große Uhrzeit (52 pt, optional mit Sekunden) und Datum; antippen öffnet die Weltuhr
- Rechts: Wetter (antippen → Wetter-Seite), nächster Termin der kommenden 7 Tage mit rotem Strich (antippen → Kalender), Akku (nur ohne Musik), Mini-Player mit Play/Pause (antippen → Musik-Seite)

### 6.2 Musik

- Cover 72 px mit Schatten, darüber Name des Players in Großbuchstaben, Titel, Künstler
- Spulleiste: 4 px dünn, beim Darüberfahren 6 px mit Knopf, ziehen zum Spulen; links gespielte, rechts verbleibende Zeit; bei Livestreams (ohne Länge) ausgeblendet
- Knöpfe Zurück, Play/Pause, Weiter; Play/Pause-Symbol schrumpft beim Wechsel auf 0,4 und federt zurück
- Cover stupst beim Titelwechsel, wird beim Pausieren auf 0,88 kleiner
- Ohne Musik: Hinweis; ohne `playerctl`: Installationsbefehl

### 6.3 Wetter

- Symbol, Ort, Temperatur (40 pt), Beschreibung, Höchst-/Tiefstwert, gefühlte Temperatur
- Leiste mit den nächsten 7 Stunden (gleich breit verteilt)
- Ohne Stadt: „Trage in den Einstellungen deine Stadt ein.“

### 6.4 Weltuhr

- Bis zu 6 Städte; bis 3 untereinander (Zifferblatt 44 px), ab 4 zweispaltig (34 px, kurze Abstandsangabe)
- Je Stadt: analoges Zifferblatt (6–18 Uhr hell, sonst dunkel, orangener Sekundenzeiger), Name, „Heute/Morgen/Gestern, ±Std.“, Uhrzeit

### 6.5 Timer

- Ring 128 px mit Restzeit, darunter „endet HH:mm“ oder „pausiert“
- Einstellen: − / + (unter 10 min in 1er-, bis 60 in 5er-, darüber in 15er-Schritten, 1–180 min), Vorauswahl 1 / 5 / 10 / 25 min, „Starten“
- Laufend: Pause/Weiter, Stopp
- Gewählte Dauer wird gespeichert

### 6.6 Kalender

- Datum als Überschrift, die nächsten 4 Termine der kommenden 7 Tage mit Farbstreifen
- Zeitangabe: „Jetzt · bis …“, „in 12 min · 14:30“, „Heute · 14:30–15:00“, „Morgen …“, „ganztägig“
- Ohne Adresse: Hinweis auf die Einstellungen; bei Fehlern der Status des Dienstes

---

## 7. Kompakte Ansichten

| Ansicht | Links | Mitte | Rechts |
|---|---|---|---|
| Uhrzeit | Uhrzeit | – | Wetter-Symbol und Temperatur; ohne Wetter Akku in %; sonst Datum |
| Musik | Cover 22 px | Titel (grau) | Equalizer, vier Balken in Akzentfarbe (grau bei Pause, 25 Bilder/s nur beim Abspielen) |
| Timer | Timer-Symbol und „Timer“ (orange) | – | Restzeit (orange) |

---

## 8. Funktionen

### 8.1 Musik (`MediaService`)

- Abfrage jede Sekunde: `playerctl -a metadata --format …` (Player, Status, Titel, Künstler, Album, Cover-Adresse, Länge, Position; Trennzeichen U+001F)
- Auswahl: spielender, zuletzt benutzter Player › irgendein spielender › zuletzt benutzter › erster
- Position wird zwischen den Abfragen hochgerechnet (fließende Spulleiste)
- Steuerung: `playerctl -p <Player> play-pause | next | previous | position <s>`; Play/Pause wird sofort angezeigt, danach bestätigt
- Cover aus `file://` (Browser) oder `http(s)://` (Spotify), auf 160 px verkleinert, bis 30 im Speicher
- Titel-Bereinigung wie unter Windows: Adresse als Titel → Dateiname oder „Livestream“, Server als Künstler
- Lesbare Player-Namen (Spotify, Firefox, Chrome, VLC, Rhythmbox, mpv, Elisa …)
- Zeitlimit je Aufruf 4 s; fehlt `playerctl`, gilt Musik als nicht verfügbar

### 8.2 Wetter (`WeatherService`)

- Open-Meteo: aktuelle Werte, stündlich und 7 Tage; Ort per Geokodierung der eingetragenen Stadt
- Prüfung jede Minute, neu geladen höchstens alle 15 Minuten (sofort nach Änderung der Stadt)
- Kein Standortdienst

### 8.3 Kalender (`CalendarService`)

- iCal-Leser der Windows-Version: Serientermine (RRULE), Ausnahmen (EXDATE), Änderungen (RECURRENCE-ID), Zeitzonen
- Lädt alle 10 Minuten den Zeitraum gestern bis +8 Tage; `webcal://` wird zu `https://`
- Fehlermeldungen: 401/403 „abgelaufen oder ohne Freigabe – neu kopieren“, 404 „gibt es nicht mehr“, sonst „nicht erreichbar“; jeder Fehler nur einmal im Protokoll

### 8.4 System (`SystemInfo`)

- Akku: Durchschnitt aller Akkus mit `type = Battery` (ohne `hid*`-Geräte wie Mäuse), lädt bei Status `Charging` oder `Full`
- Netzteil: `type = Mains`, `online = 1`
- CPU aus der Differenz von `/proc/stat`, RAM aus `MemTotal` und `MemAvailable`
- Abfrage alle 2 Sekunden

### 8.5 Hinweise

| Anlass | Inhalt | Dauer |
|---|---|---|
| Neuer Titel (nur beim Abspielen, nicht aufgeklappt) | Cover 38 px, Titel, Künstler, Equalizer | 3,2 s |
| Ladekabel angesteckt | „Lädt“, Prozent, Akku grün mit Blitz | 2,6 s |
| Ladekabel abgezogen | „Akku“, Prozent | 2,6 s |
| Akku ≤ 20 % ohne Netzteil | „Akku schwach“ in Rot (erneut erst nach > 25 % oder Netzteil) | 4 s |
| Timer abgelaufen | Glocke, „Timer abgelaufen“, Knopf „Nochmal“, Klang | 6 s |

Antippen eines Hinweises öffnet die passende Seite.

### 8.6 Demo-Modus

- Start mit `--demo` oder über das Rechtsklick-Menü
- Drei Beispiel-Titel mit Farbverlauf-Cover, läuft ab 1:02, wechselt am Ende automatisch
- Akku 76 %, ohne Netzteil; RAM 7,4 von 16 GB
- Titel-Hinweis 2,5 s nach dem Start (für Aufnahmen)

---

## 9. Einstellungen

| Bereich | Einstellung | Standard |
|---|---|---|
| Allgemein | Mit dem Rechner starten (`~/.config/autostart/die-geile-insel.desktop`) | aus |
| | Sekunden auf der Startseite | aus |
| | Hinweis bei neuem Titel | an |
| | Hinweise zu Akku und Ladekabel | an |
| | Abstand vom oberen Rand (0–200 px) | 6 |
| | Bildschirm (nur bei mehreren) | Hauptbildschirm |
| | Akzentfarbe (Blau, Grün, Orange, Pink, Lila, Türkis, Gelb, Weiß) | Blau |
| Wetter | Stadt | leer |
| Weltuhr | Städte: suchen und hinzufügen, nach oben, entfernen (max. 6) | New York, London, Tokio |
| Kalender | iCal-Adressen, eine pro Zeile | leer |
| Seiten | sichtbare Seiten | alle |

- Jede Änderung wird sofort gespeichert und angewendet (Fenster neu ausgerichtet, Wetter und Kalender neu geladen)
- Abschnitt „Info“: ob `playerctl` gefunden wurde, Pfad der Einstellungen

---

## 10. Datenschutz und Sicherheit

- Keine Telemetrie, keine eigene Cloud
- Ausgehende Verbindungen nur zu Open-Meteo (Wetter, Städtesuche), zu eingetragenen Kalender-Adressen und zu Cover-Adressen der Player
- Kalender-Adressen enthalten geheime Schlüssel: Einstellungsdatei nur für den eigenen Benutzer lesbar (600); anders als unter Windows nicht zusätzlich verschlüsselt
- Unterprozesse werden mit Argumentliste gestartet (keine Shell)

---

## 11. Robustheit

- Ausnahmen aus Diensten werden protokolliert, die Insel läuft weiter
- Hängt `playerctl`, wird es nach 4 s beendet
- Beschädigte Einstellungsdatei → Standardwerte (Fehler im Protokoll)
- Abfragen laufen nie doppelt (`busy`-Sperre je Dienst)

---

## 12. Bauen und Installieren

- **Voraussetzung:** .NET 8 SDK
- **Unter Linux:** `./build-linux.sh [linux-x64|linux-arm64]`
- **Unter Windows:** `Linux-bauen.bat` (nur linux-x64)
- **Ergebnis:** `Fertig/die-geile-insel/` und `Fertig/die-geile-insel-<rid>.tar.gz`
- **Releases:** eigene Tags `linux-v…`, als Vorabversion und nicht als „neueste Version“ markiert, damit der Windows-Download-Link (`releases/latest`) gültig bleibt
  - linux-v1.5.0 – erste Linux-Version (x64 und arm64)
- **Installation:** `sh install.sh`
  - kopiert nach `~/.local/share/die-geile-insel`
  - Verknüpfung `~/.local/bin/die-geile-insel`
  - Menüeintrag `~/.local/share/applications/die-geile-insel.desktop`, Symbol (SVG) unter `hicolor/scalable/apps`
  - weist auf `playerctl` hin, falls es fehlt
- **Entfernen:** `sh install.sh --remove` (Einstellungen bleiben)
- Das Windows-Projekt schließt den Ordner `Linux/` aus (`Compile/None/EmbeddedResource Remove`)

---

## 13. Projektstruktur

```
Linux/
├─ DynamicIsland.Linux.csproj   Projekt (Avalonia, net8.0)
├─ App.cs                       Program (Einstieg, Einzelinstanz, Protokoll) + App (Thema, Infobereich)
├─ IslandWindow.cs              Pille, kompakte Ansichten, Hinweise, Federn, Fenster, Takt
├─ SettingsWindow.cs            Einstellungen
├─ Ui.cs                        Farben, Text, Symbole, Knöpfe, SeekBar, Bars, Ring, Dial, BatteryGlyph
├─ WeatherIcon.cs               farbige Wetter-Symbole
├─ Pages/Pages.cs               Page + Start, Musik, Wetter, Weltuhr, Timer, Kalender
├─ Services/
│  ├─ Media.cs                  MPRIS über playerctl, Demo-Titel
│  ├─ Weather.cs                Open-Meteo
│  ├─ Calendar.cs               iCal-Dienst und -Leser
│  ├─ SystemInfo.cs             Akku, CPU, RAM
│  ├─ TimerService.cs           Timer + Spring (Feder)
│  └─ Settings.cs               JSON, Autostart
├─ Assets/die-geile-insel.svg   App-Symbol
├─ install.sh                   Installation für den Benutzer
├─ build-linux.sh               Bauen unter Linux
├─ Linux-bauen.bat              Bauen unter Windows
├─ README.md                    Kurzanleitung
└─ SPEZIFIKATION.md             diese Datei
```

---

## 14. Bekannte Einschränkungen und offene Punkte

- Bisher nur unter Windows (Avalonia-Desktop) im Demo-Modus geprüft; auf einem echten Linux-System, mit `playerctl` und echtem Akku noch nicht getestet
- Spielmodus von Bazzite/SteamOS (gamescope): Insel nicht sichtbar, nur Desktop-Modus
- Reines Wayland ohne XWayland: Fenster dürfen ihre Position nicht selbst wählen
- Manche Fenstermanager setzen „immer oben“ oder die Position nicht für rahmenlose Fenster
- Durchsichtigkeit braucht einen Compositor, sonst schwarzer Hintergrund um die Pille
- Symbol im Infobereich unter GNOME nur mit der Erweiterung „AppIndicator“
- Musik wird jede Sekunde abgefragt (kein Abonnieren der MPRIS-Signale über D-Bus)
- Kein Standortdienst für das Wetter, keine Wetter-Tagesansicht
- Keine Tastenkürzel, keine Gesten (Wischen, Gedrückthalten)
- Keine Lizenzdatei im Repository
