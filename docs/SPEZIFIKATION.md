# Spezifikation – Die Geile Insel

- **Produkt:** Dynamic Island für den Windows-Desktop
- **Version:** 2.10.1 (Windows), 2.8.0 (Linux als Vorabversion), 2.5.0 (macOS und Android)
- **Stand:** 30.12.2026
- **Änderungen je Version:** [CHANGELOG.md](../CHANGELOG.md)
- **Sprache der App:** Deutsch
- **Plattform:** Windows 10 (19041+) und Windows 11, x64
- **Linux-Version:** übertragene Oberfläche, ab 2.8 ohne Zelda-Layouts und Kostüme zum Aussuchen, eigene Spezifikation mit derselben Gliederung: [Linux/SPEZIFIKATION.md](../Linux/SPEZIFIKATION.md)

---

## 1. Überblick

- Schwarze Pille oben am Bildschirm, nach dem Vorbild der iPhone-Dynamic-Island
- Wächst und schrumpft mit Federanimationen
- Zeigt Live-Aktivitäten: Musik, Timer, Claude Code, Downloads, Anrufe
- Blendet Hinweise ein: Nachrichten, Fertig-Meldungen, Geräte, Termine
- Aufgeklappt: große Island mit wischbaren Seiten (Übersicht, Player, Wetter, Kalender, To Do, KI …)

### Ziele

- **Unaufdringlich:** nur sichtbar bei Hinweisen oder wenn der Nutzer sie hervorholt
- **Apple-Gefühl:** Federanimationen, Liquid-Glass-Regler, ruhige Typografie
- **Lokal:** keine eigene Cloud, externe Dienste nur nach Einrichtung durch den Nutzer
- **Persönlich:** Katzen, Farben, Größe, Schrift, Seiten und Animationen frei einstellbar

---

## 2. Technik

- **Sprache / UI:** C#, WPF (`UseWPF`), keine XAML-Dateien – Oberfläche komplett im Code
- **Laufzeit:** .NET 8 (`net8.0-windows10.0.19041.0`), `RollForward=Major` (läuft auch mit .NET 9/10)
- **Windows-APIs:**
  - WinRT: Medien-Sitzungen, Bluetooth, Benachrichtigungen, Geolocation, OCR
  - Win32 per P/Invoke
  - UI Automation (Discord-Stream, Anruf-Knöpfe)
  - HID (Logitech HID++ 2.0)
- **Einzelinstanz:** Mutex `DynamicIsland-Einzelinstanz`, zweiter Start zeigt Hinweis und beendet sich
- **Datenordner:** `%APPDATA%\DynamicIsland`
  - `einstellungen.json` (+ `.bak`, `.bad`)
  - `fehler.log` (ab 512 KB neu, das vorige als `fehler.alt.log`)
  - `Katzen\` (Fotos)
- **Fehler:** globale Handler, Ausnahmen nach `fehler.log`, gleiche Meldung nur einmal, Verbindungsfehler höchstens eine Zeile pro Stunde (`Program.IsOffline`)
- **Takt:** `DispatcherTimer`, 50 ms (20×/s) – Aktivitäten, Auto-Ausblenden, Abfragen; im Leerlauf 100 ms (siehe 12)

---

## 3. Architektur

```mermaid
flowchart LR
    subgraph Fenster
        IW[IslandWindow<br/>Fenster · Layout · Takt · Gesten]
        SW[SetupWindow<br/>Einstellungen]
    end
    subgraph Aktivitäten
        A[Activity<br/>kompakt · Kreis · groß]
        GA[GenericActivity]
        PL[MediaActivity / SpotifyActivity]
        CL[ClaudeActivity]
        SP[SpotlightActivity]
        PG[Seiten: Wetter, Kalender, To Do, KI, Ton …]
    end
    subgraph Dienste
        MS[MediaService]
        SPS[SpotifyService]
        DS[DiscordService + DiscordUi]
        CT[ClaudeTracker]
        WS[WeatherService]
        CS[CalendarService]
        AP[AirPodsEngine]
        LG[Logitech]
        DL[DownloadWatcher / GameDownloadWatcher]
        API[LocalApi :7843]
    end
    IW --> A
    A --> GA & PL & CL & SP & PG
    IW --> MS & SPS & DS & CT & WS & CS & AP & LG & DL & API
    API --> CT
    SW --> IW
```

### 3.1 Hauptbausteine

- **`IslandWindow`**
  - transparentes, randloses Topmost-Fenster (1000×580), aktiviert sich nicht
  - enthält Pille, Kreis („Bubble“), Kamera-/Mikro-Punkte, Katzen-Panel
  - verwaltet Aktivitätsliste, Auswahl (`Relayout`), Größen-/Inhaltsanimation
  - Gesten, Auto-Ausblenden, Menüs, Hotkeys, lokale API
- **`Activity`** – Basisklasse jeder Anzeige
  - Ansichten: **kompakt** (Pille), **minimal** (Kreis), **erweitert** (große Island)
  - Eigenschaften: `Priority`, `IsAlert`, `ExpiresAt`, `Finished`, `CanExpand`, `PreferBubble`, `BubbleHoverWidth`, `IconFactory`
  - für Zelda-Layouts (8.27): `Layout()` (große Ansicht als Daten), `Kurz()` (kleine Ansicht als Daten), `LayoutAuf()` (Seite wurde geöffnet)
- **`GenericActivity`** – universell (Symbol, Texte, Fortschritt, Knöpfe, Banner) für Hinweise, Demos, API
- **`SetupWindow`** – Einstellungen im Stil der Apple-Systemeinstellungen (Seitenleiste + Karten, Suche)
- **`Ui`** – Farben, Schriften, Bausteine (Text, Glyph, RoundButton, Bar, Row3 …), `SpringEase`, `TextBoost`
- **`LiquidGlass`** – Pixel-Shader für gläserne Reglerknöpfe (abschaltbar: „Flach“)
- **`Settings`** – JSON-Einstellungen mit Migrationen (`LayoutVersion`, `PagesVersion`, `TilesVersion`, `FeatureVersion`)

### 3.2 Anzeige-Auswahl (`Relayout`)

1. Abgelaufene (`ExpiresAt`) und beendete Aktivitäten entfernen (Hinweise bleiben, solange die Maus darauf liegt)
2. **Hinweis** = neueste Aktivität mit `IsAlert`; **Live** = übrige, nach `Priority` (angepinnte zuerst)
3. Rangfolge (Windows, `Fenster/Ringe.cs`, Abschnitt 8.22): Was läuft, wird nach `LiveRank` sortiert; `LivePlace` „ring“ (Standard bei `PreferBubble`: Claude, Musik, Countdown; für die Einstellungsseite `Settings.StartsInRing`) kommt nie in die Hauptpille, außer angepinnt
4. Hauptpille = Hinweis oder wichtigste Live-Aktivität; alle weiteren werden Ringe (höchstens `RingMax`)
5. Aufgeklappte Seite: Pille zeigt die große Island (einheitliche Seitengröße)

---

## 4. Darstellung

### 4.1 Zustände

- **Leerlauf:** Uhrzeit links, Wetter rechts (farbiges Symbol, abschaltbar); ohne Wetter Akku oder Datum; alternativ dünner Strich
- **Kompakt:** Symbol links, Inhalt rechts (z. B. Cover + Visualizer, Timer-Ring + Restzeit)
- **Kreis:** zweite Aktivität als 36-px-Kreis neben der Pille; Claude mit Ring + Dauer, beim Drüberfahren breit mit Text
- **Banner:** Titel + Untertitel (Nachrichten, Geräte, Termine); „klein“: 50 px hoch, max. 360 px breit
- **Spotlight („App im Vordergrund“):** App-Symbol im leuchtenden Kreis, Inhalt daneben; klein (eine Zeile) oder groß (zwei Zeilen)
- **Große Island:** Seiten mit Seitensymbolen oben, optional Katzen-Kratzbaum rechts

### 4.2 Größe

- Grundmaß der großen Island: 420×232
- `PageScale` (0,7–1): verkleinert die große Island
- `PageWide` (1–1,45): verbreitert sie, Inhalt bekommt mehr Breite, keine Verzerrung
- `Scale`: skaliert alles
- `PageFont`: Schrift der Seiten, unabhängig von der Island-Größe (siehe 7.2)

### 4.3 Mitte und Schatten

- **Genau in der Mitte** (`IslandFixedCenter`, Standard an): `SteadyRow` (`Fenster/RingPlatz.cs`) setzt die Pille im selben Layout-Durchgang genau in die Fenstermitte. Kreise, Hinweise und Punkte verschieben sie nie, auch nicht für ein einzelnes Bild
- Aus: Pille und Kreis werden zusammen zentriert
- Schatten auf eigener Fläche hinter der Pille, damit Wischen und Animationen flüssig bleiben

### 4.4 Notch-Modus

- `NotchMode` (Standard aus): Island klebt direkt am oberen Bildschirmrand (Reihe ohne 6-px-Abstand, `PosY` wird als 0 behandelt – nur seitlich verschiebbar). Mit einem Zelda-Layout ruht der Notch-Modus (`NotchOn`), denn das Layout hat seine eigene Form
- Ecken: oben eckig, unten rund; Rundung `min(h/2, max(10, min(0,38·h, 26)))` – straffer als die Pille (iPhone: `min(h/2, 44)`)
  - Zuschnitt des Inhalts: abgerundetes Rechteck, das um den Radius nach oben über die sichtbare Fläche hinausragt → oben gerade Kante
- `NotchShape`: `curve` (Standard) oder `straight`
  - `curve`: zwei „Ohren“ links und rechts oben außerhalb der Pille – nach innen gewölbter Viertelkreis, Größe `clamp(0,24·h, 7, 12)` px, 0,5 px Überlappung gegen Haarlinien, Füllung an den Hintergrund der Pille gebunden; skalieren mit allen Transformationen der Pille
  - `straight`: glatte Seiten bis oben
- Kreis daneben: im Notch-Modus zweite kleine Notch (Ecken unten 14 px, oben gerade, ohne Schatten)
- **Maus drauf = aufklappen** (`NotchHoverOpen`, Standard an): 380 ms auf der Notch verweilen → Übersicht; nicht beim Drücken oder Ziehen; Wegfahren schließt wie sonst nach 1,6 s
- `UpdatePillCorners()` bei jeder Größenänderung, `ApplyNotch()` beim Start, nach dem Laden des Fensters und nach jeder Einstellungsänderung
- **Beispiel** (`PreviewNotch`): schaltet die Notch 6 s lang vorübergehend ein (`notchPreview`), zeigt einen Hinweis darin, danach zurück
- **Ecken-Notch** (`NotchCorner`: `center` Standard · `left` · `right`):
  - Fenster bündig am Bildschirmrand (`WantLeft`: `r.Left` bzw. `r.Right − Width`), Reihe links bzw. rechts ausgerichtet; rechts gespiegelt (`FlowDirection.RightToLeft` auf der Reihe, Pille, Kreis, Punkte und Katzen wieder links nach rechts) → Kreis und Katzen stehen innen neben der Notch
  - nur die innere untere Ecke rund (Radius `clamp(0,5·h, 14, 34)`, höchstens 0,75·h), Zuschnitt ragt oben und außen über die sichtbare Fläche hinaus; bei `curve` oben nur das innere Ohr, dafür unten an der Außenseite ein Ohr (`notchEarB`, gleiche Größe), mit dem die Unterkante weich in den seitlichen Bildschirmrand übergeht
  - Animationen wachsen von der Ecke: `RenderTransformOrigin` der Pille und aller Ebenen darüber (Schatten, Licht-Effekte, Haken) = (0, 0) bzw. (1, 0) → Hüpfen, Tropfen und Lichtumlauf kleben am Rand; Größenänderungen wachsen nach innen; Platzhalter (`catsSpacer`, `bubbleSpacer`) und Randschub (`UpdateNudge`) aus
  - Mauszone (`CursorInZone`) beginnt am Rand; Ziehen mit der rechten Maustaste wechselt nur die Ecke (linke/rechte Bildschirmhälfte)
  - Beispiel `PreviewNotchCorner(side)`: 6 s in der Ecke (auch ohne Notch-Modus)
- **Animationen im Notch-Design** (Mitte und Ecke; die normale Island bleibt unverändert):
  - Lichtumlauf (`GlowOrbit`, Weg aus `NotchEdges`): ein Licht kommt am oberen Bildschirmrand heran, geht über das Ohr und die sichtbaren Kanten der Notch, läuft danach am Bildschirmrand weiter und verlischt wie eingestellt (8.14, „Licht am Rand“). Randstrecke je 60–140 px; Mitte: von links am oberen Rand heran, herunter, unten entlang, rechts hoch und am oberen Rand weiter nach rechts; Ecke: am oberen Rand von innen heran, an der Innenkante herunter, um die runde Ecke, unten entlang, bei `curve` durch die Rundung des unteren Ohrs und am seitlichen Bildschirmrand weiter nach unten. „Rahmen schließen“: ohne Randstrecke, das Licht zieht die Kante der Notch einmal nach, sie leuchtet und verblasst
  - Rahmen (`ring`) nur an den sichtbaren Kanten (`NotchEdgeThickness`), Schein (`halo`) und Rahmen wachsen nur nach unten bzw. von der Ecke weg, Glanz (`shine`) im Umriss der Notch (`PillClipAt`), in der rechten Ecke von der Ecke nach innen
  - Hüpfen: wie ein Tropfen nach unten ziehen, zurückfedern und ausschwingen (Höhe 1,2-fach, Breite 1,04 bzw. in der Ecke 1,08) statt in alle Richtungen aufzupumpen
  - Ausblenden: Notch fährt sichtbar in den Bildschirmrand hinein (Durchsichtigkeit erst ganz am Ende); im Leerlauf ohne Leerlauf-Pille verschwindet sie nach 0,6 s ganz im Rand (auch wenn „Automatisch ausblenden“ aus ist), Maus an den Rand holt sie wieder heraus
  - zweiter Kreis: kleine Notch mit denselben gewölbten Übergängen (`UpdateBubbleNotch`), kommt beim Erscheinen in voller Breite oben aus dem Rand und federt herunter, fährt beim Verschwinden wieder hinein (`DropBubble`)
  - Seiten: oben 8 px Luft unter dem Bildschirmrand (`NotchPagePad`, Seite unten angelegt), untere Rundung bei Seiten bis 34 px (`NotchRadius`), gemerkte Seiten werden beim Umschalten neu gebaut
  - Größe (`AnimateSize`): beim Wachsen erst breiter, Höhe 70 ms später (kommt aus dem Rand heraus); beim Schrumpfen erst die Höhe, Breite 90 ms später (fährt zurück in den Rand)
  - Auftauchen „Tropfen“ (`Morph`): statt schmal-hoch erst flach am Rand (Höhe 0,35-fach, in der Ecke Breite 0,72), dann herausfedern und ausschwingen; „Schieben“: Inhalt kommt in der Mitte von oben aus dem Rand (18 px), in der Ecke von der Ecke her; Texte im großen Hinweis ebenfalls von oben (`Ui.NotchDrop`)
  - Drüberfahren: schaut weiter aus dem Rand heraus (Höhe 1,08, Breite 1,025) statt rundum 1,04 zu wachsen
  - Aufklappen: Seiten wachsen aus der Ecke (`GrowOrigin`); Wischen in der Ecke dehnt die Notch nach innen (`pillStretch`), statt sie vom Rand wegzuschieben
  - Test: `/test?event=glow&style=orbit|halo|shine|ring|none&hop=1&alert=claude&snap=Datei&at=ms` (alert löst einen Hinweis dazu aus) (ein Bild zum Zeitpunkt, ein Bild dauert ~1 s)

### 4.5 Design-Stil (Standard / Pro)

- Einstellung `DesignPro` (Allgemein › Aussehen › Design), zur Laufzeit `Ui.Pro`; gilt für Island, Notch und Ecken-Notch
- **Standard:** Seitensymbole farbig oder weiß mit heller Pille hinter der aktiven Seite, Island aufgeklappt mit halber Höhe als Radius (höchstens 44), Musik-Pille mit Cover, Titel und Balken, Timer mit Ring
- **Pro:**
  - Icon-Leiste: Symbole 12 px in #9AA0A6, aktive Seite weiß mit Punkt (3,5 px) darunter, kein Hintergrund, Zelle 25 px hoch
  - Form: Pille im Leerlauf ganz rund, aufgeklappt (Höhe > 60) Radius 26 (`Ui.ProPanelRadius`); die Notch behält ihre eigene Rundung
  - Musik-Pille: Cover 24 px, Titel 12 / Künstler 10,5, rechts Play/Pause und Weiter, Hintergrund-Verlauf aus der Cover-Farbe (links kräftig, Mitte gedämpft, rechts Schwarz), wechselt mit dem Cover
  - Timer-Pille: Stoppuhr-Symbol in Gold, Balken 5 px (Dunkelrot #8E1B1B → Gold #E8B03A) füllt sich mit der abgelaufenen Zeit, Restzeit weiß
  - Farben: Schwarz #000, Flächen #1C1C1E, Nebentext #8E8E93 – wie im Standard-Design
- **Pro testen** (`TestDesignPro`, Knopf in den Einstellungen, Demo-Menü, `/test?event=pro`): gut 10 s große Island, danach Beispiel-Timer „Fokus“ (24:40); erneut drücken bzw. „Alle Test-Animationen stoppen“ bricht ab, danach gilt wieder die Einstellung

### 4.6 Zelda-Layouts

- Ist eins gewählt (`GameStyle`), zeichnet das Spiel Pille, Hinweise, Seiten und Kreise selbst: eigene Form, Anordnung, Zeichen und Bewegungen (Abschnitt 8.27)
- Schwarzer Grund, Schatten, eigener Rand und Notch ruhen so lange und kommen beim Ausschalten zurück
- Die Einführung sieht aus wie ohne Layout. Der große Player behält seinen Aufbau, nimmt aber die zwei Farben der Welt für Knöpfe, Balken, Reiter und Hintergrund (`LayoutPlayer`, an)

---

## 5. Bedienung

### 5.1 Gesten

- **Antippen:** Aktivität aufklappen · erneut: Übersicht · erneut: zu
- **Gedrückt halten:** direkt zur Übersicht (0,42 s)
- **Nach unten ziehen (klein, normaler Modus):** die Island dehnt sich zäh mit (Gummiband, höchstens 110 px); erreicht die um 0,3 s vorausberechnete Strecke 85 %, geht sie auf, sonst federt sie mit dem Tempo der Hand zurück (`PullMove`/`PullEnd`)
- **Kachel der Startseite 1/3 s halten (normaler Modus):** Kacheln wackeln, per Ziehen umsortieren, Klick daneben beendet (siehe 8.14)
- **Seitlich wischen (groß):** Seite wechseln, im Kreis (nach der letzten die erste); Nachbarseite schaut beim Ziehen herein
- **Seitlich wischen (klein):** links = Aktivität ausblenden · rechts = zurückholen
- **Mausrad (groß):** Seite wechseln; Listen scrollen zuerst, Regler behalten das Rad
- **Seitensymbol antippen:** direkt zur Seite
- **Rechte Maustaste ziehen:** Island verschieben, auch auf andere Bildschirme; rastet nur in der Mitte ein
- **Rechtsklick:** Menü mit allen Funktionen
- **Klick daneben:** große Island klappt zu
- **Maus an den oberen Rand:** versteckte Island kommt hervor
- **Maus auf der kleinen Island:** sie faltet sich ein Stück auf (8.14, „Drüberfahren“)
- **Karte der Zelda-Layouts (Startseite):** Pin antippen öffnet die Seite, freie Uhrzeit setzt einen Merker, Rechtsklick löscht ihn, Mausrad blättert, Mitte öffnet Seite oder Schnellrad (8.27)
- **Kreis antippen:** Pille und Kreis tauschen (anpinnen)
- **Antippen bis 6 s nach „Claude ist fertig“:** holt die gerade verschwundene Meldung für 30 s zurück

### 5.2 Tastenkürzel (global)

- `Strg + Alt + Leertaste` – Übersicht
- `Strg + Alt + K` – Kurzbefehle
- `Strg + Alt + D` – Downloads
- `Strg + Alt + M` – Mikro an/aus (in einer Teams-Besprechung Teams, sonst Discord)
- `Strg + Alt + V` – Zwischenablage-Verlauf
- `Strg + Alt + A` – App-Wechsler
- `Strg + Alt + G` – KI-Chat
- `Strg + Alt + T` – Text vom Bildschirm erkennen (OCR)
- `Strg + Alt + N` – neue Aufgabe (To Do)
- ohne Standard (frei belegbar): Timer mit letzter Dauer, Einstellungen öffnen, Notch-Modus an/aus, Akkustand zeigen
- **Eigene Kürzel** (`Hotkeys`: Funktion → „Ctrl+Alt+Space“, leer = aus, fehlt = Standard; `IslandWindow.HotkeyActions` mit fester Id je Funktion):
  - Einstellungen › Tastenkürzel: Feld anklicken, Kürzel drücken; ↺ = Standard, ✕ = aus, „Alle auf Standard“
  - gültig: mindestens Strg, Alt oder Win – allein nur F1–F24; Esc bricht ab, Entf/Rücktaste schaltet aus
  - doppelt belegt → abgelehnt mit Hinweis; von einem anderen Programm belegt (`RegisterHotKey` schlägt fehl) → Liste in Orange
  - während der Aufnahme sind alle Kürzel abgemeldet (sonst fängt Windows den Tastendruck ab); Seitenwechsel oder Schließen meldet sie wieder an
  - Abmelden betrifft jetzt alle Ids (früher nur 1–6, 7–9 blieben beim Beenden registriert)
  - Text ↔ Windows: `HotkeyText` (Parsen, deutsche Anzeige „Strg + Alt + Leertaste“)

---

## 6. Ein- und Ausblenden

### 6.1 Auto-Ausblenden

- Island fährt nach `HideDelay` (Standard 3 s) komplett nach oben weg
- Ausnahmen:
  - ein Hinweis läuft (Nachricht, Fertig-Meldung, Spotlight, Sprachmemo)
  - Maus auf der Island oder am oberen Rand, Taste gedrückt, Menü offen
  - Einstellungsfenster ist aktiv (im Hintergrund nicht)
  - große Island aufgeklappt – klappt nach 6 s ohne Maus von selbst zu
- Nur Hinweise und der Nutzer holen die Island hervor; laufende Aktivitäten (Claude, Timer, Musik) nicht
- Vollbild (Spiel/Video) auf demselben Bildschirm: Island blendet sich aus (abschaltbar)
- Hängende Zustände (verpasstes MouseLeave, Menü ohne „Closed“) werden alle 0,5 s bereinigt

### 6.2 Mehrere Hinweise

- **Gleichzeitig** (`AlertStack`, Standard an; `AlertStack.cs`): der wichtigste Hinweis steht in der Island, bis zu zwei weitere erscheinen sofort als kleine Pillen darunter (86 % Größe, 8 DIP unter der Island, 7 DIP Abstand, Schatten); Reihenfolge nach Prioritätsliste
  - **Anordnung** (`AlertStackSide`, Hinweise › „Anordnung“: Darunter · Seitlich): seitlich stehen die Pillen auf Höhe der Island daneben, die erste rechts (hinter einem Kreis), die zweite links, je 10 DIP Abstand; mit der Notch in der Ecke beide zur freien Seite. Ändert die Island ihre Größe, rücken sie per Feder mit; sie gleiten aus der Island heraus
  - jede Pille hat ihre eigene Anzeigezeit, die nur läuft, solange sie zu sehen ist (aufgeklappt/versteckt = Pause); Maus drauf hält sie
  - Pille antippen → kommt in die Island, der bisherige wartet als Pille weiter
  - wird die Island frei, rückt die oberste Pille mit ihrer Restzeit (mindestens 2 s) hinein, die anderen federn nach
  - erscheint von oben aus der Island (Feder), verschwindet mit kurzem Ausblenden; „Animationen aus“ ohne Bewegung
- Aus: neuer Hinweis wartet unsichtbar in einer Schlange, danach volle Anzeigezeit
- Wichtigerer Hinweis unterbricht weniger wichtigen; der unterbrochene kehrt mit Restzeit (min. 2 s) zurück
- Gleicher Typ ersetzt sich (z. B. zweimal „Kopiert“); Einträge älter als 90 s verfallen
- Kurze Systemanzeigen (Lautstärke, Feststelltaste, Discord-Mikro) laufen außerhalb der Schlange
- Prioritätsliste (einstellbar): Anrufe · Nachrichten · Claude · Termine · Timer · Downloads & Spiele · Geräte · Kopieren · Sonstiges

---

## 7. Seiten der großen Island

### 7.1 Seiten

- Reihenfolge und Auswahl: Einstellungen → Seiten & Widgets
- Laufende Aktivitäten (Timer, Claude, Discord …) automatisch hinter Übersicht/Player
- Schlüssel:
  - `dashboard` – Übersicht im Sperrbildschirm-Stil: Datum über großer Uhr, rechts Player (wenn Musik läuft) oder Wetter, unten runde Knöpfe gleichmäßig über die Breite
    - neben dem Datum der Akku als dieselbe Batterie wie bei der Lade-Animation (`BatteryIcon`) mit Prozent: beim Laden Blitz in der Ladefarbe, bis 20 % rot; beim Öffnen und Einstecken spielt die gewählte Lade-Animation; nur mit `ClockBattery` und Akku
    - Knöpfe mit Kurznamen (`DashTile.Short`: „Kopiert“, „Maus“, „Diktieren“, „Limits“), voller Name als Tooltip; 1/3 s halten → bearbeiten (8.14)
  - `weather` – Wetter: jetzt und die Wochentage; Tag antippen = Stunden dieses Tages (siehe 8.2)
  - `calendar` – Kalender: nächste Termine, optional Wetter links
  - `todo` – Microsoft To Do
  - `note` – Notiz: ein Zettel zum schnellen Aufschreiben, speichert beim Tippen (`notiz.txt` im Datenordner), Kopieren und Leeren im Kopf
  - `shelf` – Ablage: geparkte Dateien, Bilder und Texte zum Herausziehen (siehe 8.17)
  - `worldclock` – Weltuhr: bis zu 6 Städte mit Uhrzeit, Zeitunterschied und kleinem Ziffernblatt (hell am Tag, dunkel in der Nacht); öffnet sich auch beim Antippen der Uhr in der Übersicht
  - `battery` – Akku: Stand mit Rest- bzw. Ladezeit und Leistung (W), Kachel „Zustand“ (Kapazität jetzt/neu, Ladezyklen, Wh), Verlauf der letzten 12 h als 24 Balken (je 30 min; grün = am Netz, rot = unter 20 %), Energiemodus als drei Kapseln, Hinweis „Energiesparen an“; Akku-Widget antippen öffnet sie
  - `office` – Büro: Chats und Subagents von Claude Code als Pixel-Figuren, füllt die ganze Seite (siehe 8.4a)
  - `ai` – KI-Chat, Rechner, Text-Drop-Zone
  - `player` – Spotify- oder Medien-Player
  - `bluetooth` – Kopfhörer- oder Bluetooth-Seite (AirPods-Seite nur mit eingeschalteten AirPods-Funktionen)
  - `sound` – Lautstärke, Mikrofon
  - `w:<id>` – eigene Widget-Seite (bis 4 Widgets)
  - `downloads`, `clipboard`, `messages`, `apps`, `brightness`, `shortcuts` – Panels
  - `github` – GitHub: letzte Läufe, eigene Pull Requests, Reviews, Benachrichtigungen (nur mit Token)
  - `system` – Systemmonitor: CPU, Arbeitsspeicher, GPU, Datenträger, Netzwerk, Laufzeit mit 90-Sekunden-Verlauf
  - `hints` – Hinweise: Geschlummertes und der Verlauf von heute (siehe 8.24)
  - `freedays` – Freie Tage: Feiertage, Schulferien, Brückentage (siehe 8.26)
  - `terminal`, `mirror`, `prompter`, `countdown` – Werkzeug-Seiten (Tabelle `ToolPages` in `Werkzeuge.cs`, siehe 8.20)

### 7.2 Schrift und Stil

- **Schrift** (`PageFont`): Normal 1,0 · Groß 1,2 (Standard) · Größer 1,4 · Sehr groß 1,6
  - wirkt beim Aufbau einer Seite (`Ui.TextBoost`), Symbole wachsen zu 60 % mit
  - Island bleibt gleich groß
- **Stil** (`PageStyle`):
  - `clean` (aufgeräumt, Standard): weniger Einzelheiten, größer
  - `full` (ausführlich): alle Details
- **Pro Seite** (`PageLooks[key] = { Font, Style }`): Knopf „Aa“ in Seiten & Widgets, leer = wie alle
- **Aufgeräumt** im Detail:
  - Wetter: ohne Gefühlt/Wind/Feuchte, ohne Regen-%, 6 statt 7 Tage, etwas größer
  - Kalender: größere Termine, max. 3
  - Bluetooth: größere Kacheln, ohne Linkzeile

### 7.3 Einheitliches Design

- Alle Seiten im Stil der Übersicht: gleicher Rand (`Ui.PageMargin`), gedämpfte Schrift (`Ui.Soft`)
- Kopf (`Ui.PageHead`): optionale kleine Zeile über dem Titel (19 pt), rechts runde Knöpfe (`Ui.CircleButton`) statt Text-Links
- Listen (Downloads, Zwischenablage) als gruppierte Karte (`Ui.Group`)
- **Leere Seiten** (`Ui.EmptyState`): graues Symbol (22 px), kurzer Text mittig, darunter optional ein kleiner runder Knopf in der Akzentfarbe – Kalender, Wetter, Zwischenablage, Nachrichten, Downloads, Kurzbefehle

### 7.4 Navigation

- **Seitensymbole** oben: Symbol 13 px, Feld 21 px hoch; farbig oder alle weiß
- Claude, Discord und Teams mit eigenen gezeichneten Logos
- **Claude-Logo** (`Logos.Claude`): gefüllte, spitz zulaufende Strahlen (11, unregelmäßig) um einen Kern, in der Claude-Farbe
- **Wisch-Vorschau:** letzte Fassung jeder Seite zwischengespeichert, beim Ziehen daneben gezeigt; unbekannte Seiten als Symbol + Name
- Beim Loslassen gleitet die neue Seite nahtlos weiter (Federanimation, kein Ausblenden)
- **Schwung:** wohin der Wisch wollte, wird 0,3 s vorausgerechnet (`SwipeDecel` 0,99667 je ms, wie Apple); im normalen Modus übernehmen alte und neue Seite das Tempo der Hand (`FluidSpring`), ein Schnipser gleitet schnell, langsames Ziehen sanft
- **Unter den Symbolen** eine feine Linie (1 px, Weiß 8 %), der Inhalt beginnt darunter (`NavTop` 24, Seitenhöhe `PageH` 248)

---

## 8. Funktionen

### 8.1 Musik

- **MediaService:** Windows-Mediensitzungen (jede App, die Windows-Medien meldet)
  - Play/Pause, Spulen, Zufall, Wiederholen
  - Akzentfarbe aus dem Cover
  - **Musikdienste erkannt** (`Provider`, mit Markenfarbe `ProviderColor`): YouTube Music, YouTube, SoundCloud, Apple Music, Deezer, TIDAL, Amazon Music, Qobuz, Bandcamp, Mixcloud, Audiomack, Pandora, Napster, TuneIn, Plexamp, VLC, foobar2000, MusicBee, AIMP, Winamp
  - Erkennung: Desktop-App am App-Namen; Browser-Tab am Fenstertitel, in dem der Songtitel steht („YouTube Music“ vor „YouTube“)
  - **Webseiten im Browser** (`MediaService.Site`, `SiteLogo`): Adresse per UI Automation aus der Adressleiste des Fensters mit dem Medientitel
    - Name der Seite statt Browsername („In Twitch öffnen“); bekannte Dienste in ihrer Schreibweise
    - Ohne echtes Cover (Bild mit durchsichtigen Stellen = Browser-Logo) zeigt der Player das Logo der Seite: Icons aus dem HTML (größtes zuerst), sonst `apple-touch-icon.png`, sonst `favicon.ico`, sonst die Hauptdomain; mittig auf dunkler Fläche in der Logofarbe
    - Logos werden direkt von der Seite geladen (kein fremder Dienst) und pro Domain im Arbeitsspeicher gehalten
  - Anzeige: Quellenname im Player („In Deezer öffnen“), Player-Wechsler mit schönen App-Namen (auch Opera, Brave)
  - Titel, der nur eine Adresse ist (Stream oder Datei direkt im Browser): Dateiname als Titel („Mein Lied“), sonst „Livestream“; Server als Künstler (`MediaService.CleanTitle`)
- **SpotifyService:** Spotify Web API (OAuth, Redirect `http://127.0.0.1:8898/callback`)
  - Gefällt mir, Geräte, Playlists, Lautstärke (Steuern nur mit Premium)
- **Player-Wechsler:** alle Quellen mit Status und Titel; Auswahl angeheftet bis „Automatisch“
- **Player-Design (`PlayerUi`):**
  - Cover 124 px mit Farbleuchten links; Titel, Künstler, Gerät, Spulleiste, Steuerung rechts
  - Spulleiste (`PlayerUi.SeekBar`): schlank (4 px), hell, Knopf erst beim Drüberfahren/Ziehen (`DragBar.AutoKnob`); links gespielte, rechts verbleibende Zeit; ohne Länge (Livestream) ausgeblendet
  - Pause: Cover sinkt ruhig auf 0,88, Schatten wird flacher, Leuchten schwächer und hört auf zu atmen (spart Rechenzeit); Play: Cover federt mit leichtem Überschwingen zurück
  - Play/Pause-Symbol verwandelt sich: schrumpft, wechselt, federt zurück (statt zu springen)
  - Songwechsel: altes Cover gleitet hinaus, neues aus der anderen Seite herein und läuft weich aus (ohne Überschwingen), Titel gleitet mit Unschärfe herein (Unschärfe nur während der Animation, damit die Schrift scharf bleibt), Leuchten blitzt kurz auf
  - Kommt der Titel vor dem Cover (Windows-Medien), wird der Cover-Wechsel nachgeholt, sobald es da ist (max. 3 s)
  - Farbe des Leuchtens gleitet zum neuen Cover über; Leuchten atmet langsam, nur während Musik läuft
  - Weiter/Zurück-Knopf stupst in seine Richtung; kleine Island: Cover federt auf, Titel rollt von unten herein
  - Bei „Animationen aus“ in Windows ohne Bewegung
- „Zurück zum Player“ öffnet den Player immer (auch pausiert, 2 Minuten erreichbar)
- **Großer Player** (`GrosserPlayer.cs`, `BigPlayerActivity`): Erweitern-Knopf in beiden Playern; unter Linux und macOS als `Linux/Port/GrosserPlayer.cs` (Esc und Fensterwechsel statt systemweiter Abfrage)
  - Feste Bühne 720 × 460, als Ganzes vergrößert auf etwa die halbe Bildschirmbreite (höchstens ~66 % der Höhe, `BigK`); Fenster dafür kurz auf Bildschirmgröße wie bei der Einführung
  - Hintergrund: Cover klein gerendert, verschwommen, groß skaliert, dreht und wandert langsam; ohne Cover Verlauf aus der Akzentfarbe; abgedunkelt für Lesbarkeit
  - Songtext (`LyricStage`): ganze Breite, aktuelle Zeile 100 %, kommende 60 → 32 %, vergangene 28 %, oben und unten ausgeblendet; Zeilenwechsel rollt federnd (0,7 s); Mausrad blättert, nach 4 s zurück; Klick auf eine Zeile spult dorthin; nur Text ohne Zeiten zum Lesen
  - Sänger (`LyricsService.SplitVoices`): „Name: Zeile“ mit mindestens zwei Namen → Stimme je Zeile (gilt, bis ein neuer Name kommt); „Beide/Alle/Both/All/Zusammen/Chor“ = Mitte; Zeilen ganz in Klammern = Hintergrundgesang
  - Reiter: Songtext, Als Nächstes, Playlists (`PlaylistTracksAsync`, erst `/playlists/{id}/items`, sonst `/tracks`), Suche (`SearchAsync`, je bis 5 Treffer; Enter oder 0,45 s nach dem Tippen), Geräte; Song abspielen mit `PlayTrackAsync` (in der Playlist ab dieser Stelle)
  - Schließen: Klick daneben, Esc (systemweit abgefragt, solange er offen ist), X; klappt nicht von selbst zu, kein Wischen zur nächsten Seite
  - Hinweise schließen ihn nicht: der neueste erscheint 6 s als kleine Pille oben; Antippen schließt den Player, damit der Hinweis normal zu sehen ist

### 8.2 Wetter

- Quelle: Open-Meteo (ohne Konto), alle 15 min, 7 Tage Vorhersage (`AllHours` = alle Stunden, `Hours` = nächste 12)
- Ort: aus den Einstellungen oder – nur auf Wunsch – Windows-Standort (15 s Zeitlimit)
- **Wetter-Seite (Übersicht):**
  - Kopf: großes Symbol, Temperatur, Ort, Beschreibung · Max/Min (ausführlich: Gefühlt, Wind, Feuchte)
  - Wochentage als Karte: „Heute“, „Mi“ … mit Symbol, Höchstwert (weiß) und Tiefstwert (grau); aufgeräumt 6, ausführlich 7 Tage
  - keine Stundenleiste – Stunden nur auf Knopfdruck
- **Tagesansicht** (Tag antippen):
  - Kopf: Zurück-Knopf, Tag („Freitag, 27. November“), Beschreibung, Max/Min, Regen ab 20 %
  - heute: ab jetzt jede Stunde (max. 12, spät abends mit morgen aufgefüllt); andere Tage: alle 2 Stunden von 0 bis 22 Uhr
  - Raster 6 × 2: Uhrzeit, Symbol, Temperatur (ausführlich: Regen ab 30 %)
  - irgendwo auf die Island tippen → zurück zur Übersicht
- **Farbige Symbole** (`WeatherIcon`, Vektor, 24×24):
  - Sonne gelb, Mond hell, Wolken weiß/grau, Regen blau, Eisregen hellblau, Schnee hellblau, Gewitter mit gelbem Blitz, Nebel grau
  - in Leerlauf-Pille, Wetter-Seite, Kalender-Seite und Widget
- **Einstellungen:** eigene Seite an/aus, Wetter in der kleinen Ansicht an/aus
- Temperaturen ohne „-0°“

### 8.3 Kalender

- iCal-Adressen (Google, Outlook, iCloud), verschlüsselt gespeichert, alle 10 min geladen
- Erinnerung X Minuten vorher, Meldung bei Beginn, Ansage per Sprachausgabe
- „Beitreten“ bei Online-Meetings, Countdown-Aktivität
- Ladefehler werden auf der Seite angezeigt statt „Wird geladen …“; 401/403/404 als „Adresse abgelaufen – neu kopieren“; derselbe Fehler landet nur einmal im Protokoll
- **Einstellungen:** eigene Seite an/aus, Wetter links auf der Kalender-Seite (`CalendarWithWeather`)
- Migration v8 trennt die frühere Seite „Heute“ in Wetter und Kalender

### 8.4 Claude Code

- **Hooks** in `%USERPROFILE%\.claude\settings.json`
  - Ereignisse: UserPromptSubmit, PreToolUse, PostToolUse, Notification, Stop, SessionEnd, PreCompact
  - senden das Hook-JSON per `curl` asynchron an `http://localhost:7843/claude`
- **ClaudeTracker:** eine `ClaudeActivity` pro Sitzung
  - Zustände: arbeitet (Ring in der Claude-Farbe), wartet (gelb, „!“), fertig (Haken in der Claude-Farbe)
  - **Claude-Farbe** = eingestellte Farbe von „Claude ist fertig“ (Standard Claude-Orange): Kreis, Ring, Laufzeit, Logo, Seitensymbol
  - Pille zeigt beim Arbeiten das Claude-Logo statt eines Zeichens; auch Limit-Warnung, Limits-Seite und Kachel „Claude-Limits“
  - Werkzeuge als deutsche Sätze („Bearbeitet Cats.cs“, „Sucht …“, „Denkt nach …“)
- **„Claude ist fertig“:**
  - Kreis gleitet hinter die Pille und verschmilzt mit ihr (440 ms)
  - Haken gleitet an den rechten Rand der Meldung, mit 8 px Luft zum Rand (`ReserveRight` 26)
  - Meldung 4,5 s; endet sie, verschwindet auch der fertige Kreis und die Island fährt hoch
  - Antippen innerhalb von 6 s danach holt „Claude ist fertig“ für 30 s zurück (angepinnt)
  - Titel, Logo und Haken in der Ereignisfarbe
- **Laufzeit:**
  - zählt ab der Nachricht des Nutzers
  - nach Neustart der Island oder Fortsetzung ohne neue Nachricht: Beginn aus dem letzten echten Nachrichten-Zeitstempel im Verlauf (`transcript_path`, UTC → Ortszeit, max. 12 h)
  - „Werkzeug startet“ bis 4 s nach „fertig“ ignoriert, später = neue Aufgabe
  - `/compact` legt keinen neuen Kreis an
- **Kreis verschwindet ohne „Stop“:**
  - Abbruch mit Esc (Vermerk `[Request interrupted by user]` im Verlauf)
  - kein `claude`-Prozess mehr
  - Stille: 6 min, 12 min bei laufendem Werkzeug, 30 min beim Warten
- Einrichtung per Knopf in den Einstellungen; Seite „Claude“ nur, wenn Claude installiert ist

### 8.4a Claude-Büro in Pixel-Art

- **Idee:** Jeder Chat von Claude Code ist ein Mitarbeiter. Holt er sich Subagents, bekommt er ein eigenes Büro und ist dort der Boss, jeder Subagent ein Worker. Einzelne Chats sitzen im „Großraum“, „Dein Büro“ ist immer da
- **Daten** (`Services/BueroModell.cs`, `Services/Buero.cs`, ohne Oberfläche): `OfficeBook` macht aus den Hooks von Claude Code eine Liste von `OfficePerson` mit Zustand, Tätigkeit, Frage, Dauer und Ergebnis. Nichts davon wird gespeichert oder protokolliert
- **Zustände:**
  - `Working` tippt am Tisch
  - `Asking` steht auf, kommt groß nach vorne und fragt in einer gelben Sprechblase, der Raum wird dunkler, der Rahmen blinkt
  - `Queued` (nur Chats) fährt mit dem Aufzug in „Dein Büro“ und stellt sich an, über dem Tisch steht „n warten“
  - `Resting` (nur Chats) Pause am Tisch, bis eine neue Nachricht kommt
  - Subagents bringen ihr Ergebnis zum Boss und gehen nach Hause
- **Zeichnung** (`Effekte/PixelBuero.cs`, `PixelDaten.cs`, ohne WPF): 24 Farben, eigene Pixel-Schrift, 12 Bilder pro Sekunde. `BueroAnsicht.cs` zeigt das Bild so, dass jeder Kunst-Pixel genau n × n Bildschirm-Pixel groß ist (auch bei 125 % oder 150 %). Himmel und Wanduhr folgen der echten Zeit
- **Räume:** senkrecht bis zu vier Tische nebeneinander (Boss und drei Worker). Mehr Subagents bekommen im senkrechten Büro ein zweites Stockwerk, im waagerechten einen breiteren Raum. Passen nicht alle Räume, zeigt das Bild ganze Räume mit Pfeil und Anzahl, Mausrad oder Pfeil blättern. Waagerecht füllen die Räume jede Seite genau aus. Ein Gesicht (zehn gibt es) wiederholt sich erst, wenn alle vergeben sind
- **Sparsam:** 12 Bilder pro Sekunde nur, wenn sich jemand bewegt oder die Maus da ist, 6, solange alle nur tippen, eingeklappt keine
- **Bedienung:** Maus auf einer Figur zeigt, was sie macht und wie lange schon. Antippen: wer wartet, präsentiert an der Tafel (ein bis drei Punkte aus Claudes letzter Antwort, Dauer, „Chat öffnen“, „Danke“; ohne Maus nach 25 s von selbst beendet), sonst kommt der Chat nach vorn. Mausrad verschiebt die Räume, wenn nicht alle passen
- **In der Insel** (Seite `office`, `OfficeActivity`): Hier ist das Büro zu Hause, es füllt die ganze Seite unter den Seitensymbolen, die Räume stehen nebeneinander
  - Die Insel richtet sich nach dem Büro (`PageOf`): ein Kunst-Pixel ist so groß wie möglich, solange alle Räume auf rund 900 × 245 Einheiten passen, aber nie kleiner als 2 Einheiten. Mit mehr Räumen wird die Insel breiter (höchstens 72 % des Bildschirms und 1100 Einheiten), danach blättert das Büro. Zum Präsentieren wird sie so hoch, dass der Kasten passt; der Boden reicht dafür weiter nach unten
  - Beim Wachsen wird die Seite nur gestreckt, nicht neu gebaut, sonst fingen alle Figuren von vorn an
  - Die Seite gibt es, wenn Claude Code verbunden ist oder gerade jemand da ist (`OfficeReady`). Dann entfallen die einzelnen Claude-Seiten
  - `OfficeOnTap` (Standard an): Claude in Pille, Kreis oder Hinweis antippen öffnet das Büro. War der Chat gerade fertig, präsentiert er gleich. Aus: Antippen holt wie früher das Fenster nach vorn
  - `OfficeQueue` aus: Fertige bleiben am Tisch. Solange das Büro offen ist, kommt für Fertige kein eigener Hinweis
- **Zusätzlich am Bildschirmrand** (`Effekte/BueroFenster.cs`, `OfficeDock` „off“ (Standard), „left“, „right“, „bottom“): eigenes Fenster auf dem Bildschirm der Island, über der Taskleiste, nur solange Chats laufen, nie über Vollbild und nicht während der Einführung. Gleitet mit derselben Dauer und Kurve in den Rand wie die Island (8.14)
  - eingeklappt schauen die Köpfe der Chats heraus (höchstens 8, dann „+n“), Punkt orange = arbeitet, gelb = braucht dich, grün = fertig
  - `OfficeFolding` (`Services/BueroKlappe.cs`): auf nach 0,15 s Maus, bei einer neuen Frage (`OfficeOpenOnAsk`) für höchstens 20 s und während jemand präsentiert; zu 0,7 s nach der Maus (`OfficeFold`). Unbeantwortete Fragen blinken danach an der Leiste weiter
  - Rechtsklick: ein- und ausklappen, Seite wechseln, Einstellungen, ausschalten. `OfficeSize` 2/3/4 = Kantenlänge eines Kunst-Pixels bei 100 %
- **Festtage** (`PixelOffice.Feast`: `winter`, `xmas`, `nye`, `halloween` oder nichts): Deko und Kleidung liegen über der normalen Zeichnung, Wege und Plätze ändern sich nicht
  - `winter`: Schnee vor den Fenstern, Schals und Mützen
  - `xmas`: Baum und Geschenke in „Dein Büro“, Lichterketten, kleiner Baum beim Boss, Nikolausmützen, auch auf dem Bild der Präsentation
  - `nye`: Partyhüte, Wimpel, Sekt, ab Mitternacht Raketen in den Fenstern und Konfetti auf dem Boden
  - `halloween`: Kürbis, Spinnweben, lila und orange Lichter, Hexenhüte
  - Welche Deko gilt, sagt `Feste.ForOffice` nach demselben Kalender wie die Island (8.23): das erste von Silvester, Weihnachten, Halloween und Winter, das gerade läuft. Weihnachten gibt es deshalb nur mit eingeschalteten christlichen Feiertagen, sonst gilt der Winter. An stillen Tagen (Kerze) und ohne `SeasonsOn` oder `SeasonOffice` keine Deko
  - Neu berechnet wird höchstens einmal pro Sekunde (`OfficeFeast` in `Fenster/Buero.cs`)
- **Signale:** `SubagentStart`, `SubagentStop` und `PermissionRequest` kamen dazu. Wer schon verbunden war, trägt sie mit dem Knopf „Signale eintragen“ nach. Ohne sie läuft das Büro weiter, erkennt Subagents und Fragen aber ungenauer
- **Fenster finden** (`FocusAgent`, `Services/BueroFensterwahl.cs`): Fenstertitel mit dem Chat-Titel oder Ordnernamen, sonst ein Titel mit ✳/✻ oder „Claude…“, sonst die Claude-App. Windows verrät nicht, welches Terminal zu welcher Sitzung gehört. `OfficeWindows.Pick` sagt deshalb „sicher“ (Titel passt genau, nur ein Fenster kommt infrage, kein anderer Chat heißt so) oder „geraten“. Geraten: Fenster kommt nach vorn, dazu „Ist das der richtige Chat?“ (nicht bei der Claude-App, sie heißt immer nur „Claude“)
- **Punkte beim Präsentieren** (`OfficeBook.Points`): zuerst das Ergebnis, dann Einschränkungen und Aufzählungen vom Anfang, dann der Rest. Alle zusammen höchstens vier Zeilen, gemessen mit der Pixel-Schrift. „aber …“, „nicht …“ und „wenn …“ fallen nicht still weg. Einschränkungen („noch nicht getestet“, `OfficeCaveat`) bekommen ein gelbes „!“ statt eines Hakens
- `OfficeOnPermission` (Standard aus): Seite „Büro“ öffnet sich bei einer Erlaubnis-Anfrage
- Beispiel `OfficeDemo` (75 s, Knopf „Beispiel ansehen“): zehn ausgedachte Leute, zwei Fragen, drei Subagents melden sich ab, drei Chats werden fertig
- Test: `/test?event=office` (Beispiel), `&still=1` ohne Ablauf, `&many=1` viele Leute, `&who=web&set=ask|work|queue|rest|home|new`, `&dock=…&size=…` (nicht gespeichert), `&open=1|0`, `&over=1|0|auto`, `&hover=web`, `&click=web`, `&button=0|1`, `&page=1` (`&to=web` lässt sie präsentieren, `&hold=20` hält sie offen), `&tap=1` Claude antippen, `&swipe=1|-1`, `&in=page`, `&clock=22.5`, `&feast=winter|xmas|nye|halloween|off|auto` (`auto` = Kalender), `&path=…` (nur das Büro-Fenster als PNG), `&info=…` (Stand aller Figuren an diese Datei anhängen), `&end=1`. `/test?event=snap&path=…` speichert nur die Island (`&bg=none` durchsichtig)

### 8.5 Claude: Limits und Spracheingabe

- **Nutzungs-Limits** (Pro/Max) nur von Claude Code im Terminal (die Claude-App sendet keine)
  - nur echte Werte, höchstens 12 h alt
  - `used_percentage` auf 0–100 begrenzt; `resets_at` als Unix-Sekunden, Millisekunden oder ISO
  - „Verbinden“ trägt eine Statuszeile ein (nur wenn keine eigene existiert), die das JSON an `/claude-limits` sendet
  - Anzeige: Details der Claude-Pille, Kachel „Claude-Limits“, Einstellungen → Claude
  - Warnung bei 80 % und 95 % je Fenster (`ClaudeLimitWarn`), je Stufe einmal
- **Claude diktieren** (Kachel): holt das Claude-Fenster nach vorn, startet Windows-Spracheingabe (Win+H)

### 8.6 Nachrichten, Antworten, Anrufe

- Windows-Mitteilungen werden gespiegelt, Farbe von „Neue Nachricht“ oder eigene Farbe der App (`AppColors`, siehe 8.14)
- **Nachrichten-Verlauf** (`MessagesActivity`, `MessageHistory`):
  - letzte 30 Nachrichten nur im Arbeitsspeicher (beim Beenden weg)
  - Zeile: App-Logo, Absender, Text, Uhrzeit, App-Name in App-Farbe; Liste scrollt
  - Antippen öffnet die App; „Leeren“ im Kopf
  - erreichbar: Rechtsklick → „Nachrichten“, Kachel „Nachrichten“, `/page?key=messages`
- **App-Logo** aus Windows (`AppIcons`, einmal pro App geladen); Discord ohne Logo: Discord-Zeichen; Teams in Teams-Lila
- **Claude-App-Mitteilungen:** nicht als Chat; bei frischem Hook-Signal (≤ 45 s) gar nicht, sonst als Claude-Meldung
- **Antworten:**
  - Standard: Knopf nur bei Chat-Apps (WhatsApp, Discord, Teams, Telegram, Signal, Messenger, Slack, Instagram, Skype, Threema, Element); Smartphone-Link und andere Apps ohne Knopf
  - pro App einstellbar (`ReplyApps`, Einstellungen → Hinweise → „Antworten-Knopf pro App“; gespeichert werden nur Abweichungen vom Standard)
  - Eingabefeld in der Island → App aktivieren, Chat öffnen (WhatsApp: Suche; Discord-DM: Direktlink; Server-Kanal: Schnellsuche), Text einfügen
  - WhatsApp und Discord-DMs: optional direkt absenden (`ReplyAutoSend`)
  - **Unsichtbar senden** (`BackgroundReply`, `ReplyBackground`, Standard an): zuerst per UI Automation versuchen, ohne das Fenster nach vorn zu holen
    - nur wenn: App-Fenster offen (nicht minimiert), Chat mit dem Absender offen (Name über dem Eingabefeld, nicht in der Chat-Liste), Eingabefeld leer, Senden-Knopf vorhanden
    - gesendet gilt nur, wenn das Eingabefeld danach leer ist; sonst Text wieder entfernen und normaler Weg
    - geht nicht bei Apps, die ihren Inhalt nicht an die Bedienhilfen geben: WhatsApp (WebView2) und Discord (Electron) zeigen nur die Fensterknöpfe; Discord hat zudem keinen Senden-Knopf
  - **Zurück zum vorherigen Fenster** (`ReplyReturn`, Standard an): nach dem Senden springt die Island in das Fenster zurück, in dem du vorher warst (`ForceForeground` mit kurz gekoppelter Eingabe); war die App vorher minimiert oder nicht offen, wird sie wieder minimiert. Nur eingefügt (nicht gesendet): App bleibt vorne zum Prüfen
- **Anrufe** (WhatsApp, Teams, Discord ohne RPC, Skype, Telegram, Signal):
  - grüner/roter Knopf im Anruf-Banner
  - `CallUi` sucht per UI Automation „Annehmen“/„Ablehnen“ in der Windows-Mitteilung, dann in den App-Fenstern (Audio vor Video)
  - nicht gefunden: App öffnen + Hinweis

### 8.7 Discord

- RPC über Named Pipe (`discord-ipc-N`) mit eigener Anwendung (Client-ID/Secret)
- Seite im Discord-Look:
  - Kopf: Discord-Logo, grünes „Sprachverbindung“ / „Anruf verbunden“ mit Dauer, Kanalname
  - Steuerung rechts im Kopf: Mikro, Ton aus, Stream beenden (dunkelgraue Kreise, rot wenn aus), Auflegen als rote Kapsel
  - Teilnehmer als dunkle Kacheln (Avatar mittig, Name unten links in dunkler Kapsel), rotes Abzeichen bei stumm/Ton aus
  - Sprechen: groß nur grüner Rahmen um die Kachel, klein (Pille) nur grüner Ring ums Profilbild
  - Kacheln werden mit mehr Teilnehmern kleiner (bis 4 / 8 / mehr)

### 8.7a Microsoft Teams

- Lokale Teams-„Drittanbieter-App-API“ (neues Teams), WebSocket `ws://127.0.0.1:8124`, Protokoll 2.0.0
- Einrichten: in Teams Einstellungen → Datenschutz → „Drittanbieter-App-API“ aktivieren, in der Island „Mit Teams verbinden“
- Kopplung: nur während einer Besprechung; die Island bietet einmal „Mit Teams koppeln“ an (oder Einstellungen → Teams → „Koppeln“), Teams fragt „Zulassen“
- Token von Teams (`tokenRefresh`) wird lokal gespeichert, danach Verbindung ohne Nachfrage; „Kopplung aufheben“ löscht ihn
- Neuer Verbindungsversuch alle 5 s, solange Teams nicht läuft
- Sichtbar nur, wenn gekoppelt **und** in einer Besprechung (`isInMeeting`), verschwindet beim Verlassen
- Seite im Teams-Look:
  - Kopf: Teams-Logo, „Besprechung“ mit Dauer, rote „REC“-Kapsel bei Aufnahme, „Du teilst“ beim Teilen, rote „Verlassen“-Taste
  - eigene Kachel „Du“: lila Rahmen bei offenem Mikro, Stumm-Symbol, gelbe Hand
  - Leiste wie in Teams (Symbol über Beschriftung): Kamera, Mikro, Hand, Chat, Unschärfe – aktiv lila, Mikro aus rot
  - Reaktionen: Gefällt mir, Herz, Lachen; Kapsel „Neue Nachrichten“ öffnet den Chat
  - Knöpfe ausgegraut, wenn Teams die Aktion nicht erlaubt (`meetingPermissions`)
- Pille: Logo, „Besprechung“ / „Hand gehoben“ / „Du teilst“, roter Punkt bei Aufnahme, Mikro-Status, Dauer
- Rechtsklick-Menü „Teams stummschalten“; `Strg + Alt + M` schaltet das Teams-Mikro
- Teilnehmerliste liefert die Schnittstelle nicht

### 8.8 Geräte

- **Bluetooth-Seite:** runder Schalter (blau = an), Status, Zahnrad; Geräte als Kacheln in zwei Spalten
- **Kopfhörer-Seite:** Akku-Ring, Name + Status, „Ton läuft hier“ / „Ton hierher holen“, Lautstärke
- **Kopfhörer als Standard:** alle Kopfhörer (auch AirPods) laufen als normale Kopfhörer; Einstellungsseite „Kopfhörer“ zeigt die verbundenen
- **AirPods-Funktionen** (`AirPodsEnabled`, Standard aus; Migration `FeatureVersion` 1 schaltet sie einmalig aus):
  - nur nach Einschalten (Einstellungen → Kopfhörer → „AirPods-Funktionen“); läuft wair-pods, fragt die Island einmal, ob sie die AirPods zeigen soll
  - BLE: Akku, Case, Ohrerkennung; Auto-Pause/-Weiter, Auto-Umschalten
  - Geräuschkontrolle, Case-Karte und Bedienung: siehe 8.28
  - AirPods verbunden (Audiogerät erscheint, nicht in den ersten 15 s nach dem Start) → Animation „Gerät verbunden“
- **Bluetooth/Controller:** Meldung mit Akku-Ring (ohne bekannten Akku: Haken), pro Gerät max. alle 3 h und nur nach ≥ 20 min Abwesenheit
  - Animation „Gerät verbunden“ in der Gerätefarbe (`DeviceColors`), Symbol in der Gerätefarbe
  - **Licht nach Akkustand** (`BatteryGlow`, Standard aus): rot unter `BatteryLow` (10–40 %, Standard 20), grün ab `BatteryHigh` (50–90 %, Standard 80), dazwischen gelb; färbt Licht und Akku-Ring, geht vor der Gerätefarbe; nur bei bekanntem Akku (nicht USB-Speicher)
  - **USB-Stick / externe Festplatte** = Gerät (Name = Laufwerksname): statt Akku-Ring freier Speicher („12,4 GB frei“) mit Balken für den belegten Anteil (blau, ab 80 % orange, ab 90 % rot); Untertitel „E: · 16,5 GB von 28,9 GB belegt“; Antippen öffnet das Laufwerk; Abziehen nur kurz „Entfernt“
  - Migration: „Gerät verbunden“ nur mit „App“ → „App + Licht“ (Geräte haben keine große App-Ansicht, daher sonst kein Licht)
- **Logitech** (`Logitech.cs`, `LogitechEnabled`):
  - HID++ 2.0 direkt über Windows, ohne G HUB/Options+
  - Empfänger (Lightspeed, Bolt, Unifying; Geräte 1–6, FF00/0002) und Bluetooth (FF43/0202)
  - Funktionen 0x1004, 0x1000, 0x1001 (Spannung → %)
  - Abfrage alle 2 min im Hintergrund
  - schlafendes Gerät: letzter Wert bis 24 h mit „Ruhezustand“
  - Warnung nur unter `LogitechWarnAt` (10/15/20/30 %, Standard 15 %) und bei 5 %, je einmal bis geladen wird
  - Anzeige: Bluetooth-Seite (zuerst), Kachel „Maus & Tastatur“, API `/logitech`
- **Ladegerät** (`PollPower`, `ShowChargingAlert`): Hinweis „Lädt“ / „Akkubetrieb“ beim Ein- und Ausstecken (3,5 s), siehe 8.14 Lade-Animation
  - `ChargePlace`: `island` (Standard, Pille in der Island) · `left` / `right` (eigenes Fenster `SideToast` oben am Bildschirmrand der Island: schwarze 36-px-Pille, federt vom Rand herein, gleitet nach 3,5 s hinaus, Werkzeugfenster ohne Fokus, klickdurchlässig; ein neuer Hinweis ersetzt den alten)
  - Farbe `ChargeColor` (leer = Grün) gilt für Symbol, Füllung und Prozent
  - **Akku voll** (`BatteryFullAlert`, Standard an; `BatteryFullAt` 80/90/100, Standard 100): beim Laden einmal, wenn der Stand die Grenze überschreitet – Banner „Akku voll“ / „Akku bei 80 %“ mit vollem Akku (Füllung + Blitz), 5 s, dazu Licht in der Ladefarbe
  - **Akku schwach** (20 % / 10 % ohne Netz): Füllung pulsiert rot (`BatteryIcon.Pulse`, 650 ms hin und zurück)
  - **Restzeit** (`ShowBatteryTime`, Standard an): `PowerInfo` – im Akkubetrieb aus `BatteryLifeTime` bzw. dem Entladestrom (`AggregateBattery.GetReport`), beim Laden aus Ladestrom und fehlender Kapazität; Text im Lade-Hinweis („Akku · noch 3:20 h“, „Lädt · voll in 45 min“), im Akku-Widget und auf der Akku-Seite
  - **Akku-Zustand:** `powercfg /batteryreport /xml` im Hintergrund (höchstens alle 6 h): Design- und Vollladekapazität, Ladezyklen; Zustand = voll / neu
  - **Verlauf:** eine Messung pro Minute (Stand, am Netz), 12 h, gespeichert alle 10 min und beim Beenden in `akku-verlauf.json`
  - **Akku kritisch** (`BatteryCritical`, Standard an): beim Fallen auf 5 % ohne Netz Banner „Akku fast leer“ mit Countdown aus der Restzeit, pulsierendem Akku und rotem Licht (120 s); verschwindet beim Einstecken
- **Energiemodus** (`ShowPowerMode`, Standard an): Abfrage alle 2 s über `PowerGetEffectiveOverlayScheme` (Effizienz / Ausbalanciert / Beste Leistung), Hinweis beim Wechsel; Umschalten auf der Akku-Seite und in den Einstellungen über `PowerSetActiveOverlayScheme`; Energiesparmodus (`PowerManager.EnergySaverStatus`) an/aus als eigener Hinweis
- **Bildschirme** (`ShowMonitors`, Standard an; `FollowNewMonitor`, Standard aus): nach `DisplaySettingsChanged` 2,5 s Ruhe abwarten, dann Liste vergleichen; Hinweis „Bildschirm verbunden/getrennt“ mit Nummer, Auflösung und Anzahl; nicht in den ersten 20 s; mit `FollowNewMonitor` setzt ein neuer externer Bildschirm `MonitorName`, beim Trennen kommt die vorherige Wahl zurück
- **Flugmodus und Bluetooth** (`ShowRadios`, Standard an): `Windows.Devices.Radios`, `StateChanged` mit 0,7 s Ruhe; gehen mehrere Funkarten gleichzeitig aus (bzw. aus „alles aus“ wieder an) = „Flugmodus an/aus“, sonst „Bluetooth an/aus“ (1,6 s, wie Feststelltaste)
- **WLAN** (`ShowWifiName`, Standard an):
  - `NetworkAvailabilityChanged` online → WLAN abfragen; mit WLAN Hinweis „Name · Verbunden“ (Symbol E701, blau, 3 s, Breite 250–340 je nach Name), sonst wie bisher „Online“
  - `NetworkAddressChanged` (z. B. Wechsel von einem WLAN ins andere) → nach 1,5 s Ruhe abfragen, Hinweis nur bei neuem Namen
  - Abfrage `Native.CurrentWifiName()` im Hintergrund über `netsh wlan show interfaces` (UTF-8), liest „Status/State“ und „SSID“ (nicht „BSSID“); beim Start nur merken, ohne Hinweis
  - Windows gibt den Namen nur mit Standortfreigabe für Desktop-Apps heraus; ohne sie bleibt es bei „Online“ (Hinweis + Knopf „Standort-Einstellungen öffnen“ in den Einstellungen)

### 8.9 Downloads

- Browser-Downloads über Temp-Dateien (`.crdownload`, `.part` …) mit Größe und Geschwindigkeit
- Steam (`appmanifest_*.acf`): Prozent, Geschwindigkeit, Restzeit
- Epic: ohne Prozent

### 8.10 Werkzeuge

- **Timer-Auswahl:** drei Drehräder (Std · Min · Sek), Schnellwahl (1–30 min, Pomodoro), letzte Dauer gemerkt
- **Laufender Timer:** Ring füllt sich mit der abgelaufenen Zeit (`TimerActivity.Fraction`; Pille, Kreis, groß), „Endet um …“, +1/+5/Pause/Beenden
- Pomodoro (25/5/15), Stoppuhr mit Runden, Sprachmemos
- Notiz: Seite `note` und Kachel „Notiz“, antippen und lostippen, Esc beendet
- Zwischenablage-Verlauf: 25 Einträge, nur im Arbeitsspeicher, Passwörter verdeckt
- App-Wechsler, Helligkeit (DDC/CI + intern), Kurzbefehle
- Texterkennung (OCR) per Mittelklick oder Hotkey

### 8.11 KI-Anbieter

- Gemini, ChatGPT (OpenAI), Grok (xAI), Claude (Anthropic), Mistral, DeepSeek, OpenRouter
- je Anbieter eigener Schlüssel (DPAPI) und Modell (leer = Standard)
- OpenAI-kompatibel über `chat/completions`, Claude über `messages`
- unbekanntes Modell: passendes aus der Modell-Liste des Anbieters wählen und speichern
- Chat, Drop-Zone und Texterkennung zeigen den Namen des Anbieters

### 8.12 Obsidian

- Text, Links und Dateien auf die Island ziehen → Vault (`Obsidian.cs`)
- **Ziel:**
  - Inbox-Ordner (Standard; automatisch der Ordner mit „Inbox“/„Eingang“): je Text eine neue Notiz mit Frontmatter `erstellt`, `quelle`; Dateien direkt in den Ordner
  - Tagesnotiz (Ordner + Format aus `.obsidian/daily-notes.json`)
  - feste Notiz (`ObsidianNote`, Standard „Eingang“)
  - optional Uhrzeit vor jedem Eintrag
- Vault aus `%APPDATA%\obsidian\obsidian.json` oder selbst gewählt
- Anhänge in den Anhang-Ordner (`attachmentFolderPath`), Bilder/PDF/Audio eingebettet
- Dateien immer nach Obsidian; Text nur, wenn die KI-Drop-Zone aus ist (sonst Karte „In Obsidian“)

### 8.13 Katzen

- Bis zu 4 Katzen: Vorlage (9 Rassen), Fell-/Augenfarbe, Muster, Flauschig, Zubehör, Größe, Charakter, optional Foto
- Blinzeln, Schwanzwedeln, Umschauen, Hüpfen, Schnurren beim Streicheln, Einschlafen
- **Kratzbaum** (`Activities/Kratzbaum.cs`) in der großen Island (Plätze: oben, Mitte links, Boden links/rechts). `CatTree`: `match` passend zum Stil (am Anfang) oder `wood` immer Holz, Regeln in `PlainStyles.TreeOf` (8.30)
  - alle 4–9 s: Sprung auf freien Platz, Einschlafen (12–32 s) oder zu zweit oben schlafen (18–36 s)
  - Streicheln weckt; Verteilung bleibt, nach > 40 s zu neu verteilt
- **Seite** (`CatsSide`: „left“, „right“ oder leer = rechts, in einem Zelda-Layout links): gilt in der großen Island, daneben und im Layout. Die Island bleibt dabei stehen, Kreise und Katzen teilen sich den Platz (`RingPlatz.cs`). In der Notch in der Ecke sitzen sie immer zur Bildschirmmitte hin
- **Beim Öffnen** sitzen sie 640 ms still und fahren als Bild mit (`CatsRide`, `CatView.Still`), dann hüpfen sie zur Begrüßung
- **Zusammenrollen** (`CatsCurl`): im Schlaf eingerollt, nur gezeichnete Katzen
- **Herumlaufen** (`CatsWalk`): trippeln ab und zu zur Seite und zurück
- **Laune** (`CatsMoodAuto`): Charakter + Tageszeit + Wetter (Sonne verspielt; Regen, Schnee, Gewitter, Hitze, Kälte müde)
- Vorlage wählen setzt eigene Farben/Muster zurück
- **Wüsten-Kostüme** (Zubehör): Wüstenmantel (sandfarbener Kapuzenmantel mit Spange, Ohren schauen heraus), Wüstenanzug (dunkler Anzug mit Rippen, Kapuze, Gesichtstuch), Wüstenbrille (bernsteinfarbene Gläser mit Band); feste Farben, unabhängig von der Zubehör-Farbe
- **Eigene Begleiter** statt Katzen (`CompanionPack`, Einstellungen › Katzen › Begleiter; `Activities/Companions.cs`): Pakete im Ordner `Erweiterungen\Begleiter\<Paket>` – nur Bilder (jedes ein Begleiter) oder `begleiter.json` mit Namen, `fps`, `groesse`, `pixel` und Bildern je Zustand (sitzen, schlafen, laufen, freuen); bis zu 4
  - erscheinen überall, wo Katzen sitzen (neben der Island, Kratzbaum, Katzen-Widget) und verhalten sich gleich (hüpfen, laufen, schlafen, Herz); nicht zusammenrollen, kein Blinzeln (außer im Bild)
  - Bild je Zustand: freuen (nach Anklicken, 1,4 s) › schlafen › laufen (mind. 6 Bilder/s) › sitzen; jeder Begleiter mit eigenem Takt
  - Katzen bleiben gespeichert und Standard; Paket fehlt → Katzen; Änderungen im Ordner werden nach höchstens 2 s erkannt
  - Beispiel „Wüste“ (Knopf „Beispiel anlegen“, überschreibt nur die eigenen Bilder): Sandwurm (24×24: rundes Maul mit Zahnkranz und glühendem Schlund, Glühen pulsiert; schläft als Buckel im Sand; kriecht schwankend mit Sandspritzern; freut sich mit hellem Glühen), Wüstenkrieger (24×24: Kapuzenmantel, dunkler Rippen-Anzug, Gesichtstuch; blinzelt, Schritte beim Laufen), Springmaus (16×16); große Figuren als gespiegelte linke Hälfte gezeichnet, Varianten werden aus dem Raster erzeugt, gespeichert etwa 64–72 px
  - Anleitung: docs/ERWEITERUNGEN.md, „Eigene Begleiter“

### 8.14 Animationen

- **Eine Regel für alles, was schwarz ist** (`Fenster/Bewegung.cs`): Island und Kreise benutzen denselben Code. Neue Bewegungen nehmen diese Bausteine, statt eigene Zeiten zu erfinden.

  | Was | Regel | Baustein |
  | --- | --- | --- |
  | Größe, Standard | Feder 0,42 s mit Dämpfung 0,78; behält Position und Tempo | `ShapeMotion.To` |
  | Größe, Hinweise und zurück auf Kreisgröße | ohne Nachfedern: Feder 0,38 s mit Dämpfung 1 | `smooth` |
  | Größe, Clean | 460 ms, bremst weich ab (Quint) | `ShapeMotion` |
  | Größe, Notch | erst breiter, 70 ms später tiefer; zurück erst flacher, 90 ms später schmaler | `ShapeMotion` |
  | Inhalt wechseln | alt in 110 ms weg, neu nach 110 ms in 240 ms da | `FadeOutMs`, `FadeInMs`, `FadeWaitMs` |
  | Hinweis tritt auf | gleitet 26 px herein (440 ms) oder fällt als Tropfen, wie gewählt | `SlideIn`, `Morph` |
  | Symbol tritt auf | „Schieben“ und Clean: 0,7 → 1 in 380 ms; „Tropfen“: springt federnd hinein | `SpotlightActivity.PopIn` |
  | Neben der Island erscheinen | gleitet 22 px aus ihr hervor, 0,8 → 1, verschwindet auf demselben Weg | `RingFace.Show`, `AlertStack` |
  | Verstecken und Notch-Kreise | 340 ms in den Bildschirmrand, Auftauchen genau rückwärts | `TuckMs`, `TuckEase` |
  | Kreise gehen auf oder zu | die Island bleibt stehen, die Kreise teilen sich den Platz bis zum Rand | `SteadyRow`, `ShareRingRoom` |
  | Drüberfahren | Zoom 1,04 in 250 ms (Notch 1,025 × 1,08) | `HoverZoom` |
  | Ausfalten beim Drüberfahren | nach der Wartezeit auf 264 × 64 (Musik 300 × 64), mit Knöpfen 300 × 94 (Musik 320 × 98); zurück auf demselben Weg | `PeekView`, `MehrDaten.Mass` |
  | Licht und Hüpfen | nach der Wahl für das Ereignis, 320 ms nach dem Strecken | `FxStage`, `Glow`, `Bounce` |
  | Hüpfen | `HopMode`: „clear“ (Standard) 1,12 → 0,95 → 1,04 → 1 in 700 ms, „soft“ 1,03 und zurück in 520 ms, „off“ aus; Schatten, Rand, Lichtring und Kreise gehen im selben Takt mit | `Bounce`, `RingsAside` |
  | Licht am Rand verlischt | der Kopf ist 1,75 s unterwegs, das Ende startet 0,62 s später und holt ihn ein | `Lights.At`, `Randlicht` |
  | Zelda-Layouts | dieselben Federn wie oben; Karte, Uhrzeit, Akku und Wetter wandern an ihren neuen Platz (8.27) | `Insel`, `Buehne` |
  | „Animationen aus“ in Windows | nur überblenden, nichts bewegt sich | `Ui.ReduceMotion` |
- **Fluide Bewegungen (normaler Modus)** nach Apples „Fluid Interfaces“ – gelten nur im Standard-Design ohne Clean, nicht im Pro-Design, nicht bei „Animationen aus“ in Windows (`FluidSpring.On`):
  - **Echte Feder** (`Fluid.cs`, `FluidSpring`): gedämpfte harmonische Schwingung mit Wert und Tempo, im Bildtakt gerechnet (Teilschritte 4 ms), meldet sich im Ruhezustand ab; Antwortzeit 0,42 s, Dämpfung 0,78 (beim starken Schrumpfen und bei `smooth` 1,0)
  - **Island-Größe** (`AnimateSize` → `ShapeMotion`): Breite und Höhe per Feder; ein neues Ziel mitten in der Bewegung übernimmt Position und Tempo (schnell drüber und weg, Auf- und gleich wieder Zuklappen ruckelt nicht). Die Notch behält ihre Abfolge (erst breiter, dann tiefer) mit `DoubleAnimation`
  - **Wischen:** siehe 7.4 (Tempo der Hand geht in die Feder der neuen und der alten Seite, höchstens 5000 DIP/s; erneutes Greifen hält die Feder an)
  - **Herunterziehen:** siehe 5.1; Dehnung: Breite + 0,55 × Zug, Höhe + 0,2 × Zug, Zug hyperbolisch begrenzt (`FluidSpring.Rubber`, max · (1 − 1/(x/max · 0,9 + 1)))
  - **Kacheln bearbeiten** (`Activities/TileEditor.cs`): 1/3 s gedrückt halten auf einer Kachel der Startseite → alle wackeln; drei unabhängige Sinus-Bewegungen je Kachel (seitlich und hoch/runter ±1,1 DIP, Kippen ±2,2°, nach Größe kleiner), Takt je Achse 0,25 s ± 3 %, zufälliger Startpunkt – nie im Gleichtakt, etwa 4 Wackler pro Sekunde. Gezogene Kachel folgt der Maus (senkrecht höchstens ±30 DIP), die anderen weichen per Feder aus; Reihenfolge wird beim Loslassen in `DashboardTiles` gespeichert. „Mehr“ und automatisch eingefügte Kacheln (verbundene Kopfhörer) bleiben stehen. Klick neben die Kacheln oder Seitenwechsel beendet; Seitenwischen ist dabei aus (`TileEditor.Active`)
  - Haptik (kein Motor im PC), Tipp-Vorhersage (keine Tastatur) und Vorschläge mit Zerfall gibt es nicht
  - Vorführung ohne Maus: `/test?event=fluid&what=pull|pullsoft|swipe|swipeslow|interrupt|wiggle` (`FluidDemo.cs`)
- **Stil: Standard oder Clean** (Einstellungen › Animationen › Stil, `CleanAnim`, zur Laufzeit `Ui.Clean`): zwei Kacheln mit kleiner Vorschau; antippen wählt den Stil und spielt das Beispiel ab
  - Clean macht alle Animationen ruhig und schlicht:
    - Größe (`AnimateSize`): immer weich abbremsend (Quint, 460 ms) statt Feder
    - Tropfen (`Morph`) aus
    - Hüpfen richtet sich nicht nach Clean, sondern nach `HopMode`; „Sanft“ ist der frühere Puls von Clean (1,03-fach, im Notch-Modus 1,07-fach nach unten, 520 ms)
    - alle Federn (`SpringEase`) kritisch gedämpft, also ohne Über- und Nachschwingen: Kreis, Haken, Wischen
    - Licht: Umlauf von selbst als dünner Streifen ohne Kometenkopf (eine selbst gewählte Art bleibt), schwächeres Leuchten, Schein blasser, Rahmen leuchtet nur einmal, bei mehreren gewählten Effekten nur der erste
    - Hinweise mit großem Symbol: Symbol blendet ruhig ein, das Leuchten pulsiert nicht
    - Katzen hüpfen bei Hinweisen nicht mit
    - Laptop-Symbole ohne Zittern, Aufspringen und Aufblitzen (sofern danach noch ein Teil übrig ist), 20 % langsamer; Lade-Animation 25 % langsamer
  - **Testen** (`TestAnimStyle(clean)`, je Kachel, `/test?event=style&clean=1|0`): zeigt ein Beispiel im Stil, ohne die Einstellung zu ändern – Hinweis mit Lichtumlauf, Hüpfer und danach „Bildschirm verbunden“; nach gut 7 s gilt wieder die Einstellung (`cleanDemo`)
- **Aufbau der Seite:** Stil · Licht (Effekt) · Licht am Rand · Ereignisse · Laden & Laptop · Farben · Alle abspielen
  - Ereignisse, Laden & Laptop und Farben sind aufklappbare Zeilen (`Disclosure`): Symbol bzw. Farbpunkt, Name, Zusammenfassung rechts (z. B. „App + Licht“, „Bewegt · rechts oben“), ▶ spielt das Beispiel ohne Aufklappen; offen bleibt offen, solange das Fenster offen ist (`openSections`)
- **Alle abspielen** (Einstellungen › Animationen und › Beispiele, Demo-Menü der Island, `/test?event=tour`): `PlayAllAnimations` zeigt nacheinander zuerst die Zelda-Layouts (`GameTourSteps`, 8.27), die fünf freien Lichter (`FreeLightSteps`, allein über `/test?event=lights` oder den Knopf „Freie Lichter ansehen“), dann vier Licht-Effekte, Hüpfen, Licht + Hüpfen, Claude fertig, Gerät, Nachricht, Timer, Download, Kopiert, Aufladen, Akku voll, Akkubetrieb, Licht nach Akkustand, WLAN, Akku kritisch, Energiemodus, Energiesparen, Bildschirm, Flugmodus, Bluetooth und zuletzt die Kreise (`RingTourSteps`) – je mit Mindestzeit (Schrittdauer − 1,5 s, mindestens 1,2 s), danach wartet die Vorführung, bis nichts mehr läuft (`AnimBusy`: kein sichtbarer oder wartender Hinweis, kein Licht in `activeGlows`, kein Hüpfer/Tropfen) plus 0,45 s Pause, höchstens 12 s länger; in der aktuellen Form (Island, Notch, Ecke) und mit den aktuellen Einstellungen; erneut drücken stoppt; Fortschritt „Schritt von Anzahl: Name“ unter dem Knopf (`AnimTourProgress`) und in `/state` als `tour`
- **Gleichzeitige Animationen** (dürfen sich nicht gegenseitig abbrechen):
  - Zoom beim Drüberfahren (`pillScale`) und Hüpfen/Tropfen (`pillFx`) sind zwei getrennte Ebenen im `TransformGroup` der Pille (auch für Schatten, Licht und Rahmen) → sie multiplizieren sich, statt sich per `BeginAnimation` zu ersetzen
  - Hüpfen während eines Tropfens oder Hüpfers wartet, bis er fertig ist (`FxStage.Until`, `FxStage.Wait`); ein neuer Tropfen bricht ein wartendes Hüpfen ab und startet weich vom aktuellen Wert (40 ms) statt zu springen
  - neues Licht blendet ein noch laufendes Licht in 180 ms aus (`FxStage.Dim`) statt darüber zu laufen
  - Das Licht am Rand folgt in jedem Bild der echten Größe (`Randlicht`), also auch der wachsenden Island, Notch oder Seite und einem nächsten Hinweis
- **Pro Ereignis frei kombinierbar:** App · Licht · Hüpfen (`AnimModes[evt]` = z. B. `app,glow,bounce`, `off` = aus)
  - `FeatureVersion` 3 hat das Hüpfen bei Nachricht, Claude und Gerät ergänzt, sofern dort „App + Licht“ stand; eine andere Wahl bleibt
  - alte Werte werden gelesen: `appglow` = App + Licht, `both` = Licht + Hüpfen
  - App + Licht/Hüpfen: erst wird die Island länger, nach 320 ms Licht bzw. Hüpfer
  - „App“ ohne große Ansicht (Nachricht, Gerät): allein gewählt = Hüpfer
- **Licht-Effekte**, mehrere gleichzeitig (`GlowStyle` = z. B. `orbit,halo`; pro Ereignis `GlowStyles[evt]`, leer = Standard):
  - Umlauf: ein Licht läuft um den Rand (Aussehen und Ende: „Licht am Rand“)
  - Schein: weicher Schimmer dahinter
  - Glanz: Reflex zieht über die Island
  - Rahmen: Rand leuchtet zweimal
- **Ausfalten beim Drüberfahren** (Regeln `Services/Drueberfahren.cs`, Anbindung und schwarze Island `Fenster/Drueberfahren.cs`, Layouts `Effekte/Zelda/Mehr.cs`, Einstellungen `Fenster/SetupDrueberfahren.cs`): Die kleine Island zeigt mit der Maus darauf etwas mehr, ohne eine Seite zu öffnen
  - **Wie weit** (`PeekLevel`): `off` · `some` etwas mehr (Standard) · `more` mit Knöpfen (Musik vor und zurück, Timer verlängern, Chat öffnen …)
  - **Wartezeit** (`PeekDelay`): `now` sofort · `short` 0,16 s (Standard) · `long` 0,5 s; wer nur vorbeifährt, löst nichts aus
  - **Inhalt:** Musik mit Zeit und Verlauf, Timer mit Ende, Claude mit dem, was er gerade tut. Läuft nichts, steht unter der Uhrzeit eine Zeile (`PeekLine`): `termin` (Standard), `wetter`, `akku` oder `datum`; hat sie nichts zu zeigen, steht dort das Datum
  - In der Notch mit „Maus drauf klappt auf“ entfällt der Zwischenschritt
  - Test-Route: `peek[&on=0|1][&level=some|more][&kind=uhr|musik|timer|claude][&line=…]` (faltet ohne Maus aus, erfundene Beispiele)
- **Licht am Rand** (Regeln `Services/Randlichter.cs`, ohne Oberfläche; Zeichnung `Effekte/Randlicht.cs`, Weg `Effekte/Wegtafel.cs`; Anbindung `Fenster/Licht.cs`, Einstellungen `Fenster/SetupLicht.cs`): gilt überall, wo „Umlauf“ gewählt ist
  - **Stellen:** überall gleich (`Light`) oder mit `LightEach` einzeln (`Lights`): `game` (Zelda-Layouts), `plain` (schwarze Island), `ring` (kleine Kreise)
  - **Ausgehen** (`End`): `back` von hinten nach vorne (Standard: das Ende holt den Anfang ein) · `once` alles auf einmal (fester Schweif, verblasst überall gleichzeitig) · `close` Rahmen schließen (das Ende bleibt stehen, bis der Rand ganz leuchtet) · `off` kein Licht. Kreise mit dem Stil „Nur Licht“ leuchten trotzdem, sonst käme der Hinweis nicht an
  - **Art** (`Kind`): Komet `comet`, Streifen `line`, Faden `thread`, Leiterbahn `trace`, Quadrate `squares`, Funkenflug `sparks`, Doppelt `double`; leer = von selbst: im Zelda-Layout das Licht vom Spiel, sonst Komet, im Clean-Modus Streifen. Das Licht vom Spiel kennt nur `back` und `once`
  - **Anlass** (`When`, Regeln `Lights.WhyOf` und `Lights.Pick`): Nachricht `message`, Claude fragt `ask`, Fertig `done` und Fehler `error` können je ein eigenes Licht haben, aus den sieben Arten, den fünf freien Lichtern, dem Rundlauf vom Spiel `round` und den zwölf Lichtern der Layouts. Ohne Wahl gilt die allgemeine Art, ohne diese im Zelda-Layout das Licht des Spiels für den Anlass
  - **Zwölf Lichter** (`Effekte/Zelda/Schein.cs`), auch an der schwarzen Island und an Kreisen:

    | Anlass | Breath of the Wild | Tears of the Kingdom | Twilight Princess |
    | --- | --- | --- | --- |
    | Nachricht | `erwacht` Schrein erwacht | `spirale` Lichtspirale | `faeden` Goldene Fäden |
    | Claude fragt | `sternbild` Sternbild | `bodenringe` Bodenringe | `schattenlinien` Schattenlinien |
    | Fertig | `huelle` Lichtschluss | `vierlichter` Vier Lichter | `traenen` Lichttränen |
    | Fehler | `zielstrahl` Zielstrahl | `dunst` Roter Dunst | `schattentor` Schattentor |

  - **Freie Lichter** (`Effekte/Zelda/ScheinFrei.cs`, `Lights.IsFree`): `lichtstoss` Lichtstoß, `bluetenfest` Blütenfest, `windstoss` Windstoß, `sternschnuppe` Sternschnuppe, `wellenschlag` Wellenschlag. Sie gehören zu keinem Spiel und keinem Anlass, laufen also nie von selbst. Farben: im Zelda-Layout die der Welt, sonst die des Hinweises, eigene gehen vor
  - **Kräfte** (nur Windows, `Effekte/Zelda/ScheinKraefte.cs`, `Fenster/Kraefte.cs`): `quellteich` Quellteich (2,6 s), `steilflug` Steilflug (3,0 s), `felshuelle` Felshülle (2,7 s), `donnerschlag` Donnerschlag (2,5 s), `schwur` Vierer-Schwur (3,0 s). Eigene Entwürfe mit eigenen Farben; sie laufen nur, wenn man sie aussucht, und haben in `Lights.Special` deshalb keinen Anlass. „Kräfte einsetzen“ trägt `Lights.Champions` ein: Akku voll, Fertig, Modus, Fehler, Claude fragt. Vorführen: `/test?event=kraefte`, einzeln mit `&kind=…&snap=Datei&at=ms`.
    - **Bewegung der Island** (`Flight`, `LandPill`): eigene Ebene `pillFlight` hinter Hover-Zoom, Hüpfen und Wischen. Keine Bewegung unter der Maus, bei offener Seite, an der Notch, im Kreis, im Clean-Stil, bei reduzierter Bewegung oder wenn Hüpfen aus ist; bei „Sanft“ 35 %. Bricht das Licht ab, gleitet die Island in 220 ms zurück, ein Zeitgeber sichert das ab.
    - **Weitere Anlässe** (`Lights.More`, nicht im Kreis): Akku voll `full` und Modus geht an `quiet`. Ein Modus leuchtet nur mit ausgesuchtem Licht. Hat er „kein Licht“, leuchtet er nur, wenn man ihn selbst einschaltet, und bei „ganz versteckt“ nie.
  - **Stärke** (`Power`): `soft` 0,6-fach, `normal`, `strong` 1,5-fach (Leuchten und Menge)
  - **Tempo** (`Speed`): `slow` 0,6-fach, `normal`, `fast` 1,7-fach
  - **Farben** (`A`, `B`): leer = die Farbe vom Hinweis; eigene gelten für jeden Hinweis an dieser Stelle
  - Um einen geschlossenen Rand läuft der Kopf 1,25 Runden (Doppelt 0,75, Rahmen schließen genau eine), weich los und weich an. Zu sehen ist das Licht bei `normal` 2,4 s (`back`), 2 s (`once`) oder 2,75 s (`close`)
  - Der Weg folgt der Form: runde Ecken, Radius von „Pro“, Notch-Kante (4.4) oder Umriss des Layouts (`LayoutOutline`)
  - Linux nutzt dieselben Einstellungen (`Linux/Port/Licht.cs`, `FreieLichter.cs`), ohne die Lichter der Zelda-Layouts
  - Test-Route: `glow&end=back|once|close|off&kind=comet|line|thread|trace|squares|sparks|double|lichtstoss|…&speed=slow|normal|fast&power=soft|normal|strong&a=…&b=…&why=message|ask|done|error` (Farben mit `%23` statt #; stellt das Licht überall gleich um)
- **Farben:** pro Ereignis (`AnimColors`), pro App bei Nachrichten (`AppColors`), pro Gerät (`DeviceColors`); Reihenfolge: App/Gerät vor Ereignis vor Standard
- **Farbschemata** (`Effekte/Farbschemata.cs` `Schemes`, `Fenster/Farben.cs`, Einstellungen in `Fenster/SetupFarben.cs`):
  - fertige Schemata `gemini`, `rainbow`, `sunset`, `ocean`, `forest`, `aurora`, `neon`, `fire`, `ice`, `pastel`, `galaxy`, `sakura`, `gold`, `mint`, `lava`, `autumn`, `midnight`, `candy`, `synth`, dazu `accent` (Akzentfarbe hell/dunkel) und eigene (`CustomSchemes`: Name + 2–5 Hex-Farben, Schlüssel `c:Name`)
  - pro Ereignis `AnimSchemes[evt]` (fehlt = einfarbig); Licht-Effekte nehmen dann einen waagrechten Verlauf (`glowCols`, `GlowBr`), der Schatten die mittlere Farbe (WPF leuchtet nur einfarbig); App-/Gerätefarbe (`exact`) gewinnt
  - Wartezeiten `ai` (KI antwortet), `claude` (Claude arbeitet), `work` (Umwandeln, Spiele-Download): Stil `WaitStyles[key]` (`bar`, `rim`, `aurora`, `dots`, `text`; Claude `circle`/`rim`; work `bar`/`rim`) und Farben `WaitSchemes[key]`; Standard KI = Balken in Gemini-Farben, sonst einfarbig
  - Leuchtrand (`CheckWaitRim`, alle 200 ms im Takt): drehender Verlaufsrand um die Pille, Reihenfolge KI vor Claude vor Umwandeln; einfarbig = zwei Töne der bisherigen Farbe; im Vollbild aus
  - Balken im Verlauf über `GenericActivity.BarColors`; Claude-Kreis (`ClaudeActivity.WaitColors`) dreht im Verlauf
  - alle Endlos-Animationen mit `Ambient()` (30/20 Bilder/s); Polarlicht im Akkubetrieb still; `ReduceMotion` = stehend
  - Vorschau `PreviewWait(key)` (Knopf in den Einstellungen, 5 s); Test-Routen `/test?event=scheme&scheme=rainbow&glow=orbit|halo|shine|ring`, `/test?event=aiwait&wait=ai|claude|work&style=…&colors=…|none`
  - Apps/Geräte erscheinen nach der ersten Nachricht bzw. Verbindung in der Liste (`SeenApps`, `SeenDevices`, je max. 40) oder werden selbst eingetragen
- **Einstellungsseite:** Kapseln (Mehrfachauswahl) für Licht-Effekte; Abschnitt „Licht am Rand“ mit Vorschau, überall gleich oder je Stelle; je Ereignis eine Karte (Farbpunkt, Name, Zusammenfassung, Testen, Kapseln „Animation“, bei Licht „Licht“); Listen „Farbe pro App“/„Farbe pro Gerät“; Schnellknöpfe
- **Spotlight-Inhalte:**
  - Claude fertig: Logo · Projekt · Dauer, Haken rechts
  - Timer abgelaufen: Symbol · Uhrzeit
  - Download/Spiel fertig: Datei bzw. Spiel · Größe/Store
  - Kopieren: Symbol · Textanfang
  - Nachricht/Gerät: Banner + Hüpfer
- Katzen hüpfen mit; „Bewegungen reduzieren“ (Windows) schaltet Animationen ab
- **Lade-Animation** (`BatteryIcon.Set(pct, charging, anim, speed, color)`, nur beim Laden):
  - `ChargeAnim` (Standard an) schaltet sie ab; `ChargeAnimParts` frei kombinierbar, mindestens ein Teil (Standard `fill,bolt,shine`):
    - `fill`: Füllung von leer auf den aktuellen Stand, 850 ms, kubisch auslaufend
    - `bolt`: Blitz springt federnd auf (Feder ζ 0,5, 520 ms, nach 180 ms)
    - `shine`: weißer Verlaufsstreifen (9 px) läuft endlos durch die Füllung (900 ms, ab 700 ms)
  - `ChargeAnimSpeed`: `slow` (×1,6) · `normal` · `fast` (×0,6) – Faktor auf alle Zeiten
  - endlose Animation wird beim Entladen des Symbols (`Unloaded`) gestoppt; „Bewegungen reduzieren“ → ruhiges Symbol
  - Einstellungen › Animationen › „Aufladen“: Schalter, Kapseln „Ablauf“, Tempo, Ort, Farbe (Grün, Gelb, Orange, Türkis, Blau, Lila, Weiß); jede Änderung spielt die Animation ab; Beispiele 78 % / 12 % / 100 % / Akkubetrieb und je Ort
- **Laptop-Animationen** (`LaptopAnims.cs`, `LaptopAlert`): eigene Ereignisse in „Pro Ereignis“ – `batcrit` (Akku fast leer, Standard Licht + Hüpfen), `powermode` (Energiemodus / Energiesparen, Standard Licht), `monitor` (Bildschirm, Standard Hüpfen), `radio` (Flugmodus / Bluetooth, Standard aus); Farbe, Licht-Effekt und App/Licht/Hüpfen wie bei den anderen Ereignissen, „App“ zeigt den Hinweis groß (außer der Warnung mit Countdown)
  - Einstellungen › Animationen › „Laptop“: je Hinweis eine Karte wie „Aufladen“ – Schalter „Animation“ (`IconMotion[evt]` = `off`), Kapseln „Ablauf“ (`LaptopAnimParts[evt]`, fehlt = alle Teile, mindestens einer bleibt an), Tempo (`IconMotion[evt]`: `slow` ×0,6 · `normal` · `fast` ×1,6), Ort (`LaptopPlace[evt]`: `island` · `left` · `right` = Pille am Bildschirmrand über `SideToast`; nicht für `batcrit`), Farbe (`AnimColors[evt]`), Beispiel-Knöpfe; App/Licht/Hüpfen weiter unter „Pro Ereignis“
  - Ablauf-Teile: `batcrit` pulse · shake · count (Countdown, sonst nur Prozent) · `powermode` needle · arc · leaf · `monitor` slide · flash · shake · `radio` fly · tilt · waves · pop
  - die Symbole:
    - Energiemodus: gezeichneter Tacho mit drei Abschnitten, Nadel schwingt federnd (ζ 0,42) vom alten zum neuen Modus
    - Energiesparen: gezeichnetes Blatt wächst federnd und wippt (an) bzw. kippt und verblasst (aus)
    - Bildschirm: rutscht federnd von rechts herein, Fläche leuchtet kurz auf (verbunden) bzw. zittert und fällt hinaus (getrennt)
    - Flugmodus: Flugzeug steigt schräg von links unten auf (an) bzw. sinkt und setzt mit Hüpfer auf (aus)
    - Bluetooth: Symbol springt auf, zwei Funkwellen breiten sich zweimal aus (an) bzw. schrumpft und verblasst (aus)
    - Akku 5 %: Akku pulsiert in der Ereignisfarbe und zittert alle 2,2 s
  - ▶ in der Karte spielt das passende Beispiel ab; „Bewegungen reduzieren“ → ruhige Symbole
  - Test: `/test?event=laptop&kind=crit|mode|saver|saveroff|monitor|monoff|plane|planeoff|bt|btoff|page`

### 8.15 Hinweise

- **Design** (`AlertSize`): Klein (Standard) · Groß · Mitteilung (iPhone-Stil) · Minimal · Leuchtend
- **Erscheinen** (`AlertMotion`): Schieben (Standard) · Tropfen · Ohne
- Vorschau-Knöpfe für Claude, Gerät, Nachricht
- **Kurz anzeigen:** Lautstärke, Kopieren, Feststelltaste, Geräte, WLAN-Name, Kamera-/Mikro-Punkte, Downloads, Bildschirmfoto-Vorschau
- **Beispiele:** Abschnitt mit allen Demos als Knöpfe (Navigation, Flug, Fahrdienst, Essen, Sport, Anruf, Bildschirmaufnahme, Hotspot, AirDrop, Face ID, Apple Pay, AirPods, Laden, Laden am Rand, WLAN, Stummmodus, Notch); dieselben neuen Einträge auch im Demo-Menü der Island
- **Kamera-/Mikro-Punkte antippen:** Hinweis mit den Apps, die gerade Kamera bzw. Mikrofon benutzen
- **Reihenfolge** (`AlertPriority`): oben zuerst, wichtigere unterbrechen

### 8.16 Position und Monitore

- DPI aus dem Fenster statt aus der Hauptbildschirm-Breite
- nach `DisplaySettingsChanged` und `WM_DISPLAYCHANGE` mehrfach neu platzieren (0,4 / 1,5 / 4 / 9 s), Wächter alle 2 s
- Bildschirm-Wahl (`PickMonitor`): erst feste Kennung (`MonitorId`, Geräte-Schnittstelle „\\?\DISPLAY#…“ aus `EnumDisplayDevices`), dann Name (`MonitorName`, „\\.\DISPLAY2“), sonst Hauptbildschirm, sonst der einzige angeschlossene; leer = Hauptbildschirm
- Wächter prüft die echte Fensterlage (`GetWindowRect`): liegt die Mitte auf keinem oder dem falschen Bildschirm, wird neu platziert und das Fenster direkt in Pixeln verschoben (`PushWindowPx`) – WPF übergeht sonst „Left = derselbe Wert“
- während Windows die Bildschirme umbaut (leere Liste), wird kein Bildschirm festgehalten
- Test: `/test?event=monitor&mode=lost|gone|back|to&name=…&renamed=1`, Lage als JSON unter `/monitor`
- gespeicherte Position bleibt unverändert
- Bildschirm angeschlossen/getrennt: Hinweis und auf Wunsch Mitziehen, siehe 8.8

---

### 8.17 Ablage

- Seite `shelf` und Kachel „Ablage“: geparkte Dateien, Ordner, Bilder und Texte als Kacheln (`ShelfActivity`, `Shelf.cs`)
- **Hinein:** Dateien und Bilder auf die Island ziehen (`ShelfDrop`, Standard an; Text nur, wenn die KI-Drop-Zone aus ist), Knopf „Aus Zwischenablage“, API `/shelf`, Knopf in der Bildschirmfoto-Vorschau
- Beim Hineinziehen zeigt die Seite eine Ablagefläche; ist Obsidian eingerichtet, daneben die Fläche „In Obsidian“
- **Heraus:** Kachel in eine App oder einen Ordner ziehen (echtes Drag & Drop: Dateiliste, Text), Griff „Alle herausziehen“; Antippen öffnet (Text: kopieren), × entfernt
- Dateien bleiben am Ort (nur Verweis), fehlende verschwinden aus der Liste; gezogene Bilder und Screenshots als PNG in `ablage\` im Datenordner, beim Entfernen gelöscht
- Liste in `ablage.json`, höchstens 40 Einträge

### 8.18 Bildschirmfoto-Vorschau

- Nach einem Bildschirmfoto (`ShowScreenshots`, Standard an) ein Hinweis mit Vorschaubild, 8 s
- Erkennung: Bild in der Zwischenablage von Snipping Tool, ScreenClippingHost, ShareX, Greenshot, Lightshot, Flameshot, PicPick, Snagit (Besitzer der Zwischenablage) und neue PNG im Screenshot-Ordner von Windows (Win + Druck); doppelte Meldungen werden zusammengefasst
- Vorschaubild herausziehen = als Bilddatei in eine App legen; Antippen öffnet das Bild
- Knöpfe: in die Ablage, Text lesen (bei eingeschalteter KI), im Ordner zeigen
- Ohne gespeicherte Datei legt die Island eine PNG im Temp-Ordner an

### 8.19 Erweiterungen

- Skripte und Programme im Ordner `Erweiterungen` im Datenordner, einzeln oder als Ordner mit `start.*` (`Extensions.cs`)
- Windows: `.ps1` (PowerShell, `-ExecutionPolicy Bypass`), `.py`/`.pyw`, `.js`, `.bat`/`.cmd`, `.exe`
- Laufen nur, wenn eingeschaltet (`Extensions`), neue werden einmal gemeldet (`ExtensionsSeen`), Einstellungsseite „Erweiterungen“ mit Schalter, Beschreibung (erste Kommentarzeile), Ordner öffnen, Beispiel anlegen (CPU-Last als Pille)
- Umgebung: `INSEL_API`, `INSEL_PORT`, `INSEL_ERWEITERUNG`; Ausgaben in `<Name>.log` (ab 256 KB neu)
- Beim Beenden der Island werden alle Erweiterungen samt Unterprozessen beendet
- Steuern die Island über die lokale API (9.1)
- **Begleiter-Pakete** im Unterordner `Begleiter` (keine Programme, nur Bilder + `begleiter.json`) ersetzen die Katzen (siehe 8.13)


### 8.20 Neu in 2.3 (nur Windows)

- **Einführung** (`IntroActivity`, `Einfuehrung.cs`): 17 Kapitel nach Wichtigkeit, zusammen knapp drei Minuten (`IntroActivity.Chapters`: Schlüssel, Titel, Text, Stichpunkte, Farbe, Dauer, Übergang, Bild, optional Live-Teil).
  - Bühne 960 × 540, als Ganzes vergrößert (`IntroK`): höchstens 92 % der Bildschirmbreite und 88 % der Höhe. Das Fenster wächst dafür auf Bildschirmgröße und kommt danach auf 1600 × 580 zurück.
  - Kapitel: Willkommen, Bedienung, Musik, Hinweise und Animationen (live), Ringe und Rangfolge (live, seit 2.6), Claude Code, Nachrichten und Anrufe (live), Discord und Teams, Kalender und Wetter, Apps und Kurzbefehle, KI-Chat, Notizen/Ablage/Zwischenablage, GitHub und System, Werkzeuge, Zelda-Layouts (`IntroStile.cs`: Spiele mit Welten, Dark Mode und verkleideten Katzen), Katzen (Finale), Los geht’s.
  - Links echte Seiten in einer leuchtenden Karte (`IntroPage`: eigene Instanzen von Player, Büro, Startseite, KI, Wetter, GitHub, System), rechts Titel und Stichpunkte, die nacheinander aufsteigen.
  - Beispieldaten: Beispielsong über `LyricsDemo`, `GitHub.FillDemo()`, vier ausgedachte Claude-Agenten. Die KI-Seite ist eine frische Instanz ohne Verlauf; Spotify- und Player-Pille sind ausgeblendet. Danach wird alles zurückgesetzt, auch beim Überspringen.
  - Die Island bleibt die ganze Zeit groß. Übergänge nur innerhalb der Bühne: `slide`, `flip`, `drop`, `zoom`, `climax` (dunkle Bühne mit atmendem Punkt, dann Lichtring, Konfetti, Katzen).
  - Hinweise und Anrufe: kleiner Bildschirm in der Bühne (`Desk`) mit echten `GenericActivity`-Pillen, die sich federnd verwandeln; dazu Lichtring und Hinweisstapel. `IntroHolds` hält echte Hinweise zurück und spielt sie nach dem Ende ab.
  - Katzen: neben der Island ausgeblendet (`CatStrip`, `PlaceCats`). Im Finale laufen bis zu fünf eigene Katzen herein (ab drei eigenen) oder fünf Beispielkatzen mit Kostümen.
  - Steuerung: Antippen oder „Weiter“, „Zurück“, „Anhalten“, „Überspringen“. Verliert sie die Bühne auf anderem Weg (Klick daneben, Verschieben, Gedrückthalten, Vollbild, andere Seite), beendet `IntroTick` sie genauso sauber; noch einmal abspielen geht unter Einstellungen › Allgemein. Ohne Bewegung (nur Überblenden), wenn Windows-Animationen aus sind.
  - Start: beim ersten Start statt der Begrüßung (`IntroSeen`; bestehende Einstellungsdateien gelten als gesehen), sonst über Allgemein (ganze Einführung oder ein Kapitel aus der Übersicht) und das Halte-Menü.
  - Test: `/test?event=intro&step=0–16` (ab Kapitel), `&key=player` (Kapitel per Schlüssel), `&single=1` (nur dieses Kapitel), `&end=1` (beenden)
- **GitHub** (Seite `github`, CI-Pille, Hinweise `gh-…`), **Fokus** (seit 2.9 Modi, siehe 8.29), **Systemmonitor** (Seite `system`), **Songtexte** (LRCLIB, „Der Geile Player“), **Update-Hinweis** (`AppUpdate`, nur echte Releases)
- **Lautstärke pro App** (Seite `sound`), **Warteschlange** (Spotify, „Als Nächstes“)
- **Werkzeuge** (Einstellungsseite `tools`): Terminal (`terminal`), Umwandeln/Teilen beim Ziehen, Schüttel-Ablage, Spiegel (`mirror`), Mauszeiger-Effekte, Teleprompter (`prompter`), Ruhe-Player, Last.fm, App-Bubbles (Testfunktion, aus)
- Test-Routen: `appvol`, `queue`, `terminal`, `dropzones`, `convert&to=…`, `shake`, `mirror`, `pointerfx&mode=…&snap=…`, `prompter`, `bubbles&hover=1&snap=…`, `idleplayer&snap=…`, `lastfm`, `setupsnap&page=…&path=…`
- Keine Test-Route führt Terminal-Befehle aus; Bilder der Test-Routen zeigen nur Fenster der Island, nie den Bildschirm

### 8.21 Neu in 2.5 (nur Windows)

- **Farbwähler** (`Fenster/Farbwaehler.cs`, `ColorPicker.Show(anker, aktuell, settings, pick, onDefault, onRemove)`): Popup mit Sättigung/Helligkeit-Feld, Farbton-Regler, Hex-Feld, zehn schnellen Farben und `RecentColors` (höchstens 8, ohne die schnellen); ersetzt die Palettenmenüs bei Ereignisfarben, Farbe pro App/Gerät und eigenen Verläufen; Akzent-, Spotify- und Ladefarbe bekommen ein Feld „Eigene Farbe“
- **Farbverläufe** (`Fenster/SetupVerlaeufe.cs`, Seite `gradients`): Editor für `CustomSchemes` (2–5 Farben, Balken- und Pillen-Vorschau, Umdrehen, Testen, Löschen räumt Verweise in `AnimSchemes`, `WaitSchemes`, `IslandRim`, `ChargeScheme`, `AccentScheme` auf); Liste der fertigen Verläufe mit „Als Vorlage nehmen“
- **Verläufe in der Island** (`ApplyIslandRim` in `Extras.cs`, auch im Takt): `IslandRim` = Rand (Border über der Pille, an Breite, Höhe und Ecken gebunden, gleiche Transformationen); `ChargeScheme` → `BatteryIcon.ChargeColors` (Füllung beim Laden); `AccentScheme` → `Ui.AccentColors` (Balken von Hinweisen, deren Akzent die Akzentfarbe ist); leer = wie bisher
- Test-Routen: `test?event=accentbar` (Balken in der Akzentfarbe), `test?event=pickersnap&path=…&color=…` (Farbwähler als Bild)
- **Countdown** (`Activities/CountdownActivity.cs`, Werkzeug-Seite `countdown`, Kachel `countdown`): `Countdowns` (Name, Datum und Starttag `Start`, beide `yyyy-MM-dd`) in den Einstellungen; Seite zeigt die nächsten 4 (heute und später) als Karten mit Tageszahl; `CountdownPill` (Standard an) = kleine Ringe `countdown-pill|…` neben der Island (`Countdowns.WithRing`: der nächste, alle mit `Important`, alle mit höchstens `CountdownSoonDays` Tagen, Standard 3): Tage in der Mitte (auch in den Zelda-Layouts, `HinweisDaten.Zahl`), der Ring schließt sich laufend vom Starttag bis zum Tag selbst (`Countdowns.Ring`; ab dem Starttag sind mindestens 4 % zu sehen), Drüberfahren zeigt Name und Tage, Antippen öffnet die Seite; die Reihenfolge der Ringe folgt der Rangfolge (8.22); hält die Island nicht sichtbar, wenn sie sich ausblenden soll; am Tag selbst einmal Hinweis `countdown-today` (Kategorie `reminder`) mit Ring im Regenbogen-Schema, gemerkt in `CountdownShown`; Eingabe `TT.MM.JJJJ`, `TT.MM.` = nächstes Vorkommen; der Starttag ist beim Anlegen heute und lässt sich mit dem Stift ändern, Einträge ohne Starttag bekommen beim ersten Start den heutigen (`Countdowns.FillStarts`)
- **Regenwarnung** (`WeatherService.RainSoonAsync`, gemeinsam mit Linux/Mac): Open-Meteo `minutely_15=precipitation,weather_code`, 4 Schritte; nass = ab 0,1 mm oder Code ≥ 51, Gewitter = Code ≥ 95; warnt nur, wenn der aktuelle Schritt trocken und einer in den nächsten 30 Minuten nass ist; Abfrage alle 15 Minuten, Hinweis `rain-soon` (Kategorie `reminder`) höchstens alle 2 Stunden; `RainAlert` (an), nur mit Wetter an
- **Aufs Handy** (`Services/PhoneShare.cs`, `Services/QrCode.cs`, `Activities/PhoneActivity.cs`): Fläche in der Ablage beim Ziehen von Dateien (`PhoneShare`, an); kleiner HTTP-Server (`TcpListener`, freier Port) nur auf der privaten IPv4-Adresse mit Gateway; Pfad `/<Schlüssel>/` (12 Zufallsbytes, Base64-URL) = Seite mit den Dateien, `/<Schlüssel>/<Nummer>/<Name>` = Download, alles andere 404; höchstens 20 Dateien, nur lesen, endet nach 10 Minuten oder mit „Beenden“; Hinweis `phone-done` je Download; QR-Code selbst erzeugt (Byte-Modus, Korrektur M, Version 1–10, Maske nach vereinfachter Bewertung); Abfrage `/phone` (nur von diesem PC) für Tests
- Kamera- und Mikrofon-Punkte gab es schon (`ShowPrivacy`, `PollPrivacy`); daran hat sich nichts geändert
- Test-Routen: `countdown&demo=1` (Beispiele nur im Speicher), `countdown&today=1`, `countdown&pill=1|0`, `rain&min=10&thunder=1`, `rain&check=1`, `phone` (QR-Code mit Beispieldatei, ohne Server), `phone&file=<Pfad>`, `phone&off=1`

### 8.22 Ringe und Rangfolge (nur Windows)

- **Auswahl** (`Relayout`): laufende Aktivitäten ohne Hinweise und ohne `LivePlace` „off“, sortiert nach `LiveRankOf` (angetippt, Priorität ab 70, Liste `LiveRank`, geöffnete Seiten zuletzt). Der erste, der nicht „ring“ ist, bekommt die Island; ist ein Hinweis zu sehen, werden alle anderen Ringe.
- **Schlüssel** (`LiveKinds`): `call`, `claude`, `music`, `memo`, `timer`, `stopwatch`, `focus`, `github`, `other` (Termine, Downloads, Spiele, `/show`), `countdown`
- **Verteilung** (`SplitRings`): höchstens `RingMax` (1–8, Standard 8), Seite `RingSide` (`right`, `left`, `alternate`), pro Eintrag `LiveSide`. Der wichtigste steht direkt an der Island. Ein Kreis mit laufendem Hinweis behält seinen Platz vom letzten Aufbau (`slotsR`, `slotsL`) und rutscht nie in „+N“. Zu viele: letzter Ring `RingOverflowActivity` „+N“ (nicht bei `RingMax` 1). Notch in der Ecke: alle auf der freien Seite.
- **Darstellung:** Der erste rechte Ring ist der bisherige Kreis (`bubble`, mit Einfließen bei „Claude ist fertig“), alle weiteren sind `RingView`. Die Pille hält `SteadyRow` an ihrem Platz (siehe 4.3), Platzhalter gibt es nicht mehr.
- **Platz am Bildschirmrand** (`Fenster/RingPlatz.cs`, Rechnung ohne Oberfläche in `RingFit`, `Services/Kreishinweise.cs`): Nichts wird abgeschnitten, und die Island weicht dafür nie aus.
  - Jede Seite hat ihren eigenen Platz (`SideRoom`), 8 px Abstand zum Rand. `RingCaps` rechnet aus, wie viele Ringe passen; ist eine Seite voll, nimmt `BalanceRings` die andere, der Rest steckt in „+N“ ganz außen
  - Aufgeklappte Hinweise teilen sich den freien Platz (`ShareRingRoom`): zuerst der unter der Maus, dann Wichtiges, dann schon offene, dann der älteste. Wer keinen Platz hat, leuchtet nur und geht auf, sobald etwas frei wird (höchstens 40 s)
  - Passt ein Hinweis auch allein nicht neben die Island (`RingCanOpen`), kommt er in der Island. Drüberfahren macht einen Ring nur breit, wenn der Platz reicht
  - Fenster so breit wie nötig (`WantedW`: 1600 bis 1920)
- **Bedienung:** Drüberfahren macht den Ring breit (`BuildBubbleHover`), Antippen holt ihn in die Island; Countdown öffnet seine Seite, „+N“ die Übersicht.
- **Inhalt** (`RingFace` in `Fenster/Kreise.cs`, für `bubble` und `RingView`): Der kleine Ring liegt immer links im Kreis. Breites und Hinweise blenden darüber ein und aus, während sich die Breite ändert; kommt die Maus zurück, kehrt die Bewegung um. Auf der linken Seite wandert der Ring mit der Außenkante mit.
- **Hinweise im Kreis** (`TryRingHint`, abgefangen in `Add` vor der Warteschlange): Gehört ein Hinweis zu einem sichtbaren Kreis, spielt er dort. Zuordnung und Dauer stehen in `Services/Kreishinweise.cs` (`RingRules`), der Besitzer kommt aus `FindRingOwner`. Kein passender Kreis zu sehen (in „+N“, in der Island, Seite offen, Vollbild): wie bisher in der Island.
  - Timer, Downloads und Läufe enden, bevor ihr Hinweis kommt: `RingHolds` hält ihren Kreis 250 ms fest und danach, bis der Hinweis vorbei ist
  - Stil `RingHintStyle`: `wide` (36 hoch, höchstens 330 breit), `big` (58 hoch, zwei Zeilen), `light` (bleibt klein, Text beim Drüberfahren)
  - Wichtiges (`RingRules.Important`) 12–16 s, sonst wie der Hinweis selbst; Maus drauf hält ihn; Mond zum Schlummern; Antippen = Aktion des Hinweises
  - Aussehen: dieselbe Ansicht wie in der Island (`SpotlightActivity.View`) mit dem gewählten Hinweis-Design; `wide` eine Zeile, `big` zwei
  - Licht und Hüpfen: dieselben Effekte wie in der Island (`FxStage`), nach der Wahl für Claude, Timer und Download; Termine, GitHub und Tage ohne Licht, wie in der Island. Bei `light` leuchtet der Kreis immer, bei Wichtigem alle 2,3 s bis zum Schluss
  - `ClaudeWaits`: Wartet Claude, geht der Kreis mit Hinweis auf (vorher wurde er nur gelb)
  - Geschlummertes kommt aus seinem eigenen Ring heraus (`HintAgainActivity.From`)
  - Einstellungen: `RingHints`, `RingHintStyle`, `RingHintMain` (Arten, die trotzdem in die Island kommen)
- **Aussehen** (Regeln `RingStyles` in `Services/Kreisstile.cs`, Farben `Effekte/Kreisfarben.cs`, Anbindung `Fenster/Kreisstil.cs`): `RingLook` gilt für alle Kreise und für „+N“, `RingLooks` (Schlüssel aus `LiveKinds`) für einzelne.
  - `Mode` `isle` (am Anfang: wie die Island, also im Zelda-Layout oder schwarz), `normal` (schwarz mit eigenen Farben) oder `game` (eins der drei Spiele mit `Style`, `World`, `Dark`), auch wenn die Island keins hat. Unbekanntes gilt als `isle`, auch ein Stil, den es nur in 2.7 gab. Die Welt eines Kreises steht fest.
  - `normal`: `Ground`, `Rim` (Farbe oder Farbschema) und `Symbol`. `game`: `Symbol` und im Dark Mode die Leuchtfarben `InkA` und `InkB`. Ist ein heller Grund gewählt und kein Symbol, wird das Symbol von selbst dunkel (`OnGround`).
  - Einen Kreis mit Spiel zeichnet das Layout selbst (`LayoutRingView` in `Fenster/ZeldaKreis.cs`, siehe 8.27), samt Fortschritt und Text beim Drüberfahren. Gefärbt wird dort nur das Symbol; Bilder (Cover, Logos) behalten ihre Farbe.
  - Geht ein Kreis auf, behält er sein Aussehen. Bei eigenen Farben hat dann nur der kleine Kreis links die volle Farbe, unter dem Text liegt derselbe Farbton dunkel (`Shade`), damit er lesbar bleibt. Bei Hinweisen zeigt das Symbol die Farbe des Ereignisses.
  - Warnungen bleiben fest: Wartet Claude (`RingWarns`), steht das Symbol in Gelb auf Schwarz. Fehler (z. B. „CI rot“) kommen als Hinweis, also in Rot auf dem dunklen Farbton.
  - In der Notch läuft der Grund oben in Schwarz aus. In der Einführung sehen die Kreise immer normal aus.
  - Einstellungen: Unterseite „Aussehen der Kreise“ (`Fenster/SetupKreisstil.cs`) mit allen zehn Kreisen als Vorschau; „Zelda-Layouts“ führt dorthin
- **Test-Knopf „Alles testen“** (`PlayRingTour`, erneut = Stopp): acht Beispiele nacheinander mit den eigenen Einstellungen (Drüberfahren, Claude fertig, Claude wartet, Timer, GitHub-Lauf, Termin, Download, Morgen frei); steht eine Art auf „In der Insel“, kommt sie dort. Wichtiges dauert dabei nur 4 s. Beispiel-Kreise (`ringForced`) räumt `EndRingDemos` weg, echte bleiben. Die ersten beiden Schritte hängen auch an „Alle Animationen abspielen“, und das Kapitel „Ringe und Rangfolge“ der Einführung zeigt einen Hinweis im Ring.
- **Test-Route:** `ringtour` (Test-Knopf), `rings&n=…&side=…&max=…&hover=1&corner=…`, `rings&off=1`, `rings&fit=Datei[&shot=Bild]` (misst, ob etwas über den Rand ragt), `rings&steady=Datei[&s=8]` (misst Bild für Bild, ob die Island stehen bleibt); `ringhint&kind=claude|wait|timer|download|cal|ci|cifail` mit `&style=…`, `&on=0|1`, `&main=claude,timer`, `&hover=1|0`, `&tap=1`, `&frames=Pfad&ms=60&n=8` (Bilderfolge), `&info=Datei`; `rings&kinds=claude,timer,…|all` (Beispiel-Kreise mit dem Aussehen ihrer Art); `ringlook[&kind=claude]&mode=isle|normal|game|like&style=wild&world=hebra&dark=1&a=FF2D95&b=7A5CFF&ground=sunset&rim=FFD60A&symbol=30D158` (Aussehen bis zum Neustart), `&clear=1` (alles zurück), `&open=1[&one=claude]` (Einstellungsseite)

### 8.23 Jahreszeiten, Feiertage und eigene Tage (nur Windows)

- **Kalender** (`Services/Festtage.cs`, ohne Oberfläche und Internet): `Feste.All` mit Gruppe (`season`, `christian`, `muslim`, `jewish`), Zeichnung (`Look`), Gruß, Kostüm und Zeiträumen. Ostern nach der Formel von Butcher, muslimische Tage nach `UmAlQuraCalendar` (bis 2076, `MuslimShift` −1/0/+1 Tag), jüdische nach `HebrewCalendar`; beide beginnen am Vorabend um 18 Uhr.
- **Rangfolge** (`Feste.Current`): eigener Geburtstag, andere eigene Tage, Feiertage, Jahreszeit. Mehrere vom selben Rang wechseln alle 10 Minuten.
- **Stille Tage** (`Look` „candle“: Karfreitag, Allerheiligen, Aschura, Jom Kippur, eigene Tage mit „Kerze“): keine Bewegung, kein Kostüm.
- **Zeichnen** (`Effekte/Jahreszeiten.cs`): eigenes durchsichtiges Fenster direkt über der Island, Klicks gehen hindurch. Der Takt (30 Bilder/s) läuft nur bei Bewegung oder wenn sich die Pille verändert. Große Island, Banner und Hinweise darunter blenden die Deko aus. Das Fenster ist 560 Einheiten breit und wächst bei breiten Seiten in 200er-Stufen mit, damit die Schneedecke bis in die Ecken reicht.
- **Bewegung** (`Fenster/Jahreszeiten.cs`): 20 s alle 10 Minuten und beim Drüberfahren. Pause bei Vollbild, in Modi, die Nachrichten zurückhalten, im Akkubetrieb und wenn Windows-Animationen aus sind.
- **Wegfahren:** Verschwindet die Island nach oben, fährt die Deko mit derselben Kurve mit (`SeasonTuck` aus `SetTucked`) und kommt auch so zurück. Dabei fallen ein paar Flocken, Blätter oder Konfetti herunter (nicht im Fokus, im Akkubetrieb und an stillen Tagen).
- **Silvester:** ab 23:59 Hinweis „Noch … Sekunden“ (kommt auch im Fokus durch, nicht über Vollbild), um 0 Uhr „Frohes neues Jahr!“ und 28 s Feuerwerk (`fireUntil`), auch im Akkubetrieb und im Fokus. Es startet, sobald die Island zu sehen ist. Wartet der Countdown unter einem anderen Hinweis, zählt er dort weiter; eine offene Seite geht vor, weggewischt kommt er erst um 0 Uhr wieder.
- **Eigene Tage** (`OwnDays`, nur auf dem PC gespeichert): Ring ab `OwnDaySoon` Tagen vorher (0 = nie), Hinweis am Tag ab 7 Uhr, sobald jemand am PC ist (`AtPc`: Eingabe in den letzten 2 Minuten), einmal pro Tag (`OwnDayShown`). Die nächsten 30 Tage stehen auch auf der Seite „Countdown“, ihr Ring zählt ab dem letzten Mal (`Feste.InYear`). Der 29. Februar wird in normalen Jahren am 28. gefeiert.
- **Katzen:** `SeasonCostume` gilt nur für gezeichnete Katzen an der Island; `Accessory` in den Einstellungen bleibt unverändert.
- **Gruß in der Uhr-Pille** statt des Wetters; in Advent und Ramadan nur, solange sich etwas bewegt.
- **Einstellungen:** `SeasonsOn`, `SeasonsOff`, `SeasonStrength` (`dezent`, `normal`, `viel`), `SeasonCats`, `SeasonOffice` (Büro schmückt sich mit, Standard an), `FeastsChristian`, `FeastsMuslim`, `FeastsJewish`, `MuslimShift`, `OwnDays`, `OwnDaySoon`
- **Test-Routen:** `season&key=…` (Fest), `&own=me|other|hearts|confetti|stars|candle` (`&alert=1` mit Hinweis), `&date=2026-12-31T23:59:50` (Uhr verstellen), `&soon=2` (Ring vorher), `&secs=…`, `&still=1`, `&tuck=1|0` (wegfahren/zurück, `&path=…` speichert 8 Bilder), `&off=1`; `set&autohide=0|1`; `seasonsnap&path=…&bg=#RRGGBB` (Bild nur der Island-Fenster), `seasoninfo&path=…`, `seasonsetup&open=muslim`

### 8.24 Hinweise schlummern und Verlauf (nur Windows)

- **Mond:** Mit der Maus auf einem Hinweis wächst die Pille um 40 DIP und zeigt rechts einen Mond (`UpdateSnoozeLayer` in `Fenster/Hinweise.cs`). Er liegt als eigene Ebene über dem Inhalt, der Hinweis wird dafür nicht neu aufgebaut. Antippen zeigt „10 Min · 1 Std · Morgen · ✕“; solange die Auswahl offen ist, bleibt der Hinweis stehen (ohne Maus höchstens 8 s). Geschlummert wird der Stand beim Antippen des Mondes (`snoozePickCopy`), auch wenn inzwischen eine neue Nachricht da ist.
- **Was schlummern darf** (`Snooze.Allowed`): Nachrichten, Termine und eigene Tage, Downloads, GitHub, Claude. Nicht: Anrufe, Regler, Kopieren, Timer, Rückfragen von Claude, Regenwarnung.
- **Zeiten:** „Morgen“ heißt 9 Uhr am nächsten Tag, vor 5 Uhr früh am selben Tag. Bei Terminen (`Activity.EventAt`) wird „in 15 Minuten“ beim Wiederkommen neu gerechnet, sonst steht „von 14:32“ dabei.
- **Wiederkommen** (`HintsTick`, alle 2 s): nacheinander, nur wenn jemand am PC ist (`AtPc`), nicht über Vollbild, einer großen Seite, der Einführung oder einem anderen Hinweis. Im Fokus landet er wie jeder Hinweis in der Zusammenfassung. In den letzten 10 Minuten zählt ein oranger Ring herunter; Antippen holt den Hinweis sofort.
- **Speicher:** `geschlummert.dat` (DPAPI), überlebt den Neustart. Eigene Aktionen des Originals (Antworten, Link) gibt es danach nicht mehr, Antippen öffnet dann die passende Seite.
- **Verlauf** (`HintLog`, an): bis zu 60 Hinweise von heute, nur im Arbeitsspeicher. Nachrichten und Anrufe nur, wenn `MessageHistory` an ist. Vorschauen, Demo-Modus und Einführung zählen nicht.
- **Test-Routen:** `snooze&kind=cal|msg|dl|claude`, dazu `&hover=1` (Mond), `&pick=1` (Auswahl), `&choose=10|60|morgen`; `snooze&secs=…` (alle bald fällig), `&wake=1`, `&reload=1` (wie nach einem Neustart), `&clear=1`, `&pc=0|1|echt` („niemand am PC“ vorspielen); `hints&demo=1|0`

### 8.25 Einstellungen sichern und laden (nur Windows)

- **Datei** (`Services/Sicherung.cs`): JSON mit Fassung, Version, Datum, den Feldern aus `Backup.Groups` und den Katzenfotos (bis 4 MB je Foto, ohne ihren Pfad). Pfade im Benutzerordner stehen als `%USERPROFILE%\…` darin, leere Werte werden mitgeschrieben. Bereiche: Aussehen und Farben, Hinweise und Animationen, Seiten/Ringe/Tastenkürzel, Katzen, Meine Tage (nur auf Wunsch, samt Religion der Feiertage).
- **Nie dabei** (`Backup.Never`): Zugänge, Kalender-Adressen, Wetter-Ort, Verläufe, Gerätenamen, Platz und Bildschirm, Erweiterungen, Obsidian, Teleprompter-Text, Merker der Karte. Jedes Feld der Einstellungen muss in genau einer der beiden Listen stehen, sonst schlägt die automatische Prüfung an.
- **Laden:** erst in frische Einstellungen, dann `Settings.Fix` (hebt ältere Fassungen an), dann nur die gewählten Bereiche. Unlesbare Werte werden übersprungen, Größen begrenzt, Felder außerhalb der Bereiche ignoriert.
- **Rückgängig:** Der bisherige Stand liegt bis dahin als `vor-dem-laden.json` im Datenordner, als genaue Kopie (`Backup.Snapshot`: Fotos jeder Größe, echte Pfade, leere Werte). Lässt er sich nicht sichern, wird nichts geändert.
- **Test-Route:** `backup&save=…` (`&days=1`), `backup&file=…`, `&apply=1`, `&undo=1`

### 8.26 Freie Tage (nur Windows)

- **Feiertage** (`Services/FreieTage.cs`, ohne Internet): `FreeDays.Holidays(Jahr, Land)` für alle 16 Bundesländer, verglichen mit den Terminen 2027 und 2028 von OpenHolidays. Tage, die nur in einzelnen Gemeinden gelten, fehlen (Augsburger Friedensfest, Fronleichnam in Teilen Sachsens und Thüringens); Mariä Himmelfahrt steht für ganz Bayern drin.
- **Meldung** (`FreeDays.Tomorrow`): „Morgen frei“ vor einem Feiertag unter der Woche, „Langes Wochenende“ am letzten Arbeitstag davor, nie vor einem gewöhnlichen Wochenende. Ring ab 15 Uhr, Hinweis einmal ab 18 Uhr, sobald die Maus bewegt wird (`FreeShown`).
- **Brückentage:** einzelner Arbeitstag zwischen freien Tagen, der mindestens vier Tage am Stück ergibt; nur auf der Seite.
- **Schulferien** (`FreeSchool`, aus): höchstens einmal im Monat von OpenHolidays, gespeichert in `ferien.json`. Nach einem Fehler neuer Versuch in einer Stunde oder sobald das Netz zurück ist.
- **Einstellungen:** `FreeLand` (leer = nichts anzeigen), `FreeRing`, `FreeSchool`, `FreeBridge`
- **Test-Route:** `free&at=2026-12-24T18:00&land=BY` mit `&alert=1`, `&page=1`, `&secs=…`; `&off=1`

### 8.27 Zelda-Layouts (nur Windows)

Drei inoffizielle Fan-Layouts: „Breath of the Wild“ (`wild`), „Tears of the Kingdom“ (`himmel`) und „Twilight Princess“ (`zwie`). Ist eins an, zeichnet das Spiel die ganze Island selbst, mit eigener Form, Anordnung, eigenen Zeichen, Wetter-Symbolen und Bewegungen. Alles ist selbst gezeichnet: keine Logos, Bilder, Schriften oder Zeichen aus den Spielen. Namen von Spielen, Figuren und Welten bleiben im Original.

- **Die drei Spiele:**

  | | Breath of the Wild | Tears of the Kingdom | Twilight Princess |
  | --- | --- | --- | --- |
  | Form | Steintafel mit leuchtenden Linien, die Karte ragt rechts oben heraus | wie das Purah Pad | geschmiedetes Altgold mit Ranken und Spitzen |
  | Leitinstrument | runde Karte | runde Karte, links daneben die schwarze Wetter-Kapsel, darüber die Uhrzeit | Himmelsbogen mit wandernder Sonne |
  | Akku | Ausdauer-Ring | Energiezellen, groß als Batterien (`LayoutCell`) | Herzen, beim Laden eine Laterne |
  | Hinweis | Wellen laufen von der Karte aus, Orange wird zu Blau | grüne Fäden ziehen Symbol und Text heran | zerfällt in Quadrate und setzt sich neu zusammen |
  | Seite öffnen | ein Tropfen fällt, das Blau legt die Seite frei | die Teile wandern, beim Schließen läuft eine Spirale rückwärts in die Karte | ein Riss in der Luft öffnet sich |
  | Licht am Rand | Strom in Leiterbahnen | zäher Faden mit goldenem Kern | Zug aus Quadraten |
  | Zeichnung | `Botw` | `Totk` | `Tp` |

- **Wandern statt überblenden:** Uhrzeit, Akku, Wetter und Karte gibt es in der Zeichnung nur einmal. Bei jedem Wechsel fahren sie mit Federn an ihren neuen Platz; was ein Zustand nicht braucht, fährt bei den beiden Spielen mit Karte dahinter.
- **Gerüst** (`Effekte/Zelda/`, kennt weder Fenster noch Island):
  - `Insel` ist der Motor: Zustände, Federn, Zeitläufe, Maus und die Ebenen Hinten, Grund, Inhalt, Vorne. Zustände: `ruhe`, `maus`, `hinweis`, `warten` (Claude fragt), `musik`, `laden` (etwas läuft), `start` (Übersicht), `wetter` und `s:<Seite>`. Größen folgen den Regeln aus 8.14: Seiten, Musik und Drüberfahren mit Feder, Hinweise und Ruhe ohne Nachfedern
  - `Spiel` ist die Basis der drei Klassen `Botw`, `Totk` und `Tp`: Maße je Zustand (`Mass`), Umriss (`Formweg`, `Lichtweg`), Überstand von Karte und Spitzen (`Ueberstand`), Farben, Inhalt, Kreise und eigenes Licht. `Botw3.cs`, `Totk3.cs` und `Tp3.cs` enthalten die Welten, `BotwSeiten.cs`, `TotkSeiten.cs` und `TpSeiten.cs` die Seiten
  - `Kn` ist ein Knoten der Zeichnung (Form, Text oder Gruppe) mit Angaben wie in SVG, `Weg` baut die Wege dazu
  - `Palette` hält die Farben unter Namen. Beim Wechsel der Welt färben sich deshalb alle fertigen Zeichnungen weich um, ohne neu gebaut zu werden
  - `Buehne` ist das WPF-Element dazu: trägt die Zeichnung, folgt der Größe der Pille und legt echte Textfelder an ihre Plätze. Der Takt läuft nur, solange sich etwas bewegt: im Bildtakt von Windows (höchstens 75 Bilder/s), solange Größe oder Inhalt fahren, mit eigenem Zeitgeber (etwa 20 Bilder/s), wenn sich nur Schmuck bewegt (`Feder.Schmuck`, z. B. das Pendeln der kleinen Laterne), danach schläft sie. Regelmäßige Aufrufe ohne Änderung wecken sie nicht (`Schau`)
  - `Daten.cs`: alles, was ein Layout anzeigt (`Daten`), und Seiten als Daten (`Seite`). `Zeichen.cs`: gemeinsame Zeichen (24 × 24) und die Farben der Welten. `Beispiele.cs`: erfundene Seiten für Bilder und Prüfungen
- **Seiten als Daten:** `Activity.Layout()` liefert eine `Seite` aus Bausteinen (Liste, Regler, Raster, Knöpfe, Kurve, Ringe, Textfeld, Chat, Eingabe, Monat, Uhren, Player, Eigen), dazu die wichtigste Zahl für Karte oder Himmelsbogen (`Haupt`). Jedes Spiel zeichnet dieselben Bausteine auf seine Weise. Die Daten der Seiten stehen in `Activities/Layout/`.
  - Rund 34 Seiten: Player, Ton, Helligkeit, Akku, Bluetooth, System, Downloads, Zwischenablage, Ablage, Apps, Kurzbefehle, Kalender, To Do, Notiz, Weltuhr, Countdown, Freie Tage, Timer, Fokus, Nachrichten, Anruf, Discord, Teams, Hinweise, Claude, Büro, KI, GitHub, GitHub-Lauf, Terminal, Umwandeln, Spiegel, Teleprompter, Widgets. Übersicht und Wetter sind eigene Zustände
  - Liefert eine Seite keine Daten oder tippt man auf „Alles“, steht die gewohnte Ansicht im Rahmen des Spiels (`LayoutFrame`, `LayoutKlassisch`)
  - **Größe:** Seiten sind auf den Pixel so groß wie die der schwarzen Island, also 420 × `PageWide` mal 248, verkleinert um `PageScale` (`LayoutFit`). Gezeichnet wird mindestens 484 breit, schmalere Seiten werden als Ganzes verkleinert. Nur Ranken, Spitzen und die kleine Laterne von `zwie` stehen ein paar Pixel über; die runde Karte bleibt innen. Auf der Büro-Seite rückt sie klein in die Kopfzeile, damit das Büro die ganze Breite füllt; präsentiert dort jemand, wird die Seite höher
  - **Flüssig beim Öffnen:** Solange die Pille fährt (`Insel.Faehrt`), werden fertige Teile der Zeichnung als Bild bewegt (`Kn.Merke`, `BitmapCache`). Steht sie, wird jedes Bild einmal in genau der richtigen Größe gemacht und Schrift auf ganze Bildpunkte gesetzt, so bleibt sie scharf
  - **Offene Seite:** Der Schmuck bewegt sich nach dem Öffnen und nach jeder Mausbewegung noch 7, 14 oder 30 Sekunden (`GameStyles.OpenSeconds`, nach `GameDeco`), danach steht die Zeichnung still. Auf der Player-Seite läuft er weiter, solange Musik spielt
  - **Schrift** (`Services/Layoutseiten.cs`, `LayoutPages`): `PageFont` und die Schrift einzelner Seiten gelten auch hier, 1,2 ist die gezeichnete Größe. Kleines wächst voll mit, ab 28 px nichts mehr, und kein Text wird höher als seine Zeile (`Kn.GrEcht`). Beschriftungen in Karte und Ringen bleiben
  - **Freie Zeilen der Startseite** (`LayoutFill`, an): bis zu drei Zeilen zusammen mit den Terminen, in dieser Reihenfolge: Timer, Musik, Aufgaben (höchstens zwei), erster Termin von morgen, nächster Regen. Im Demo-Modus erfundene
- **Verbindung** (`Fenster/ZeldaLayout.cs`): wählt den Zustand (`LayoutState`), füllt die echten Daten ein (`FillLayout`) und gibt Maus und Tastatur weiter. Offene Seiten werden viermal, die Pille zweimal pro Sekunde geprüft; ist der Inhalt als Text gleich (`Stand`), wird nichts neu gezeichnet. Uhrzeit, Akku und Wetter werden bei jeder Änderung und bei jedem Wechsel der Ansicht nachgezogen (`LayoutFresh`), auch wenn das Wetter mitten im Öffnen ankommt. Eingesetzte Teile wie das Claude-Büro sind auf die Form beschnitten und blenden beim Zuklappen in 0,12 s aus. Beim Wischen hängt nur der Inhalt an der Maus, Rahmen und Karte bleiben stehen.
- **Runde Karte** (`LayoutMap`): `tag` Mein Tag (am Anfang), `wetter`, `akku`, `musik`, `timer`, `system` oder `welt` Landkarte. Bei `zwie` gilt es für den Himmelsbogen. Auf Seiten zeigt sie deren wichtigste Zahl. Ohne Akku oder Wetter zeigt sie „Mein Tag“. Ein Klick auf der Startseite öffnet die passende Seite (`Wahl.KartenSeite`), ohne Akku, Wetter oder Musik den Kalender. Test: `test?event=game&tap=x,y` tippt ins Layout, x und y von 0 bis 1.
- **Karte als Uhr** (`MapRim`, nur `wild` und `himmel` mit „Mein Tag“; Regeln `Services/Kartenrand.cs`, Zeichnung `Effekte/Zelda/Kartenrand.cs`, Daten `Fenster/Karte.cs`, Einstellungen `Fenster/SetupKarte.cs`):
  - **Rand:** Jeder Pin sitzt bei seiner Uhrzeit, der Pfeil zeigt auf jetzt, ein heller Bogen reicht bis zum nächsten Pin. `Hours` 6 oder 12 = Zifferblatt mit zwölf Stunden, 24 = ganzer Tag mit dem Mittag oben. Höchstens acht Pins; liegen sie dichter als 16,5°, rückt jeder zweite nach innen
  - **Arten:** `termin` Termine (Kalender), `regen` Regen und Schnee (wann das Wetter kippt), `sonne` Sonnenaufgang und -untergang, `akku` leer oder voll (Schätzung von Windows), `timer`, `fokus` und `eigen` Merker. Jede lässt sich ausschalten (`Hidden`) und einfärben (`Colors`)
  - **Aussehen:** Bogen (`Arc`), Stunden (`Ticks`: `off`, `dots`, `lines`, `numbers`), Text zum nächsten Pin (`Note`: `off`, `in`, `time`, `name`), Größe (`Size`), farbige Punkte in der kleinen Ansicht (`Small`)
  - **Maus:** Über einem Pin zeigt die Karte Uhrzeit, Name und Dauer, Antippen öffnet seine Seite. Eine freie Uhrzeit setzt einen Merker (auf 5 Minuten gerundet), Rechtsklick löscht ihn. Das Mausrad (`Scroll`) und die Punkte darunter (`Dots`) blättern durch die Inhalte; ohne Wetter, Akku, Musik oder Timer wird der jeweilige übersprungen, dazu alles in `SkipFaces` (am Anfang `welt`)
  - **Mitte** (`Click`): `page` öffnet die passende Seite, `wheel` das Schnellrad mit acht Kacheln (`Wheel`), gewählt in Richtung der Maus. Ein Doppelklick wählt nichts aus
  - **Puls** (`Pulse`: `off`, `soft`, `strong`; ab `PulseFrom` 10, 30 oder 60 Minuten vorher; bei Terminen und Merkern oder mit `PulseAll` bei allen): ein Schlag dauert 2,6 s bis 0,55 s, dazwischen 60 s bis 6 s Ruhe, in der nichts gezeichnet wird
  - **Merker** (`MapMarks`): melden sich als Hinweis der Kategorie Kalender, pünktlich oder `Early` 5 oder 10 Minuten vorher, auch ohne Layout; war der PC aus, beim nächsten Start
  - Test-Route: `maprim&demo=1&near=28` (Beispiel-Pins für 5 Minuten), `&mark=3&text=…`, `&clear=1`, `&on= &hours= &ticks= &note= &size= &pulse= &click= &small=`, `&at=Grad,Halbmesser` mit `&tap=1`, `&right=1` oder `&roll=1|-1`, `&beat=1`, `&wheel=1`; Einstellungsseite: `gamesetup&sub=karte`
- **Zelda Pro** (`GamePro`, am Anfang aus): ruhige Fassung desselben Layouts, für alle drei Spiele (`GameStyle.Pro`; ohne das Merkmal bliebe ein Spiel klassisch und die Zeile „Stil“ fehlte). Nur Windows.
  - `Wahl.Pro` reicht es an die Zeichnung, `GameLook.Pro` gehört zum Schlüssel `Build` (Wechsel baut neu). Die Teile stehen in `Effekte/Zelda/BotwPro.cs`, `TpPro.cs` und `TotkPro.cs`, Gemeinsames in `ZeldaPro.cs` (`ProTon` für die Farben, `TagBild` für die Tageslinie): `Gedeckt` (bei `zwie` `Tafel`) dämpft die Farben der Welt, `Je(klassisch, pro)` wählt die Maße. Rillen, Ranken, Eckwinkel, Gras, Türme, Teilchen und das Merkmal der Welt fehlen, die Karte hat einen Zeiger statt des Pfeils.
  - **Tageslinie** (`Tageslinie.cs`, nur Rechnen): Termine von heute mit Uhrzeit (`Daten.Heute`, Beginn und Dauer) als Gipfel, meist von 7 bis 22 Uhr. Ein laufender Termin gilt als der nächste. Nur in der ruhenden Pille; sie ist dann 246 (`wild`), 248 (`himmel`) oder 256 (`zwie`) statt 200 breit, und die Karte „Mein Tag“ zeigt dort die Temperatur. Beim Drüberfahren faltet sich die Pille aus wie bisher, die Linie macht dann dem nächsten Termin Platz.
  - **Schattenseite** (`zwie`): `Daten.Fokus` und `Daten.Wartend` (Zahl der zurückgehaltenen Hinweise). Nur wenn beides zutrifft, wird die Pille um 30 breiter, die rechte Hälfte geht in die Schattenfarbe über und zeigt die Zahl.
  - **Drei Ebenen** (`himmel`, `Fenster/Ebenen.cs`): nur in der offenen Übersicht. Nach oben gezogen kommt morgen (`s:morgen`, Termine des nächsten Tages), nach unten der Verlauf (`s:verlauf`, dieselben Zeilen wie die Seite „Hinweise“). Es sind normale Seiten des Layouts, offen bleibt dabei die Übersicht (`LayoutState`). Als senkrecht gilt ab 10 Pixeln und dem 1,3-Fachen der waagerechten Bewegung, sonst wechselt wie gewohnt die Seite. Der Inhalt hängt an der Feder `Insel.Hub`, über Weg und Schwung entscheidet `LevelDrop`, am Ende der Ebenen zieht es sich wie ein Gummiband. Zurück geht es mit dem Pfeil oder den Strichen am Rand (`Geh = "ebene:n"`); beim Schließen beginnt es wieder bei heute.
  - Test-Routen: `game&pro=0|1`, `game&waiting=3` (Fokus mit drei wartenden Hinweisen nachstellen, `-1` = echt), `level&to=1|0|-1` (Übersicht auf eine Ebene), `level&drag=-90` (so ziehen, als käme es von der Maus)
- **Dark Mode** (`GameDark`): schwarzer Grund, gezeichnet wird nur mit den beiden Leuchtfarben der Welt. Beide lassen sich je Spiel ersetzen (`GameInk`, „#A #B“, „-“ = die der Welt), das gilt nur im Dark Mode.
- **Welten** (`Services/Spielwelten.cs`, ohne Oberfläche): 16 Welten, jede mit eigenen Farben, eigener Landschaft und eigenem Material. Die erste ist das normale Aussehen.
  - `wild`: Hyrule Field (dunkelgrün), Gerudo Desert (gelb), Hebra (eisweiß), Eldin (rot), Zora’s Domain (blau), Faron (sattgrün), Korok Forest (türkis). Die Hauptfarbe färbt Rand, Zeichen und Knöpfe, im Dark Mode dazu den Horizont. Warnungen bleiben in jeder Welt orange oder gelb
  - `himmel`: Sky Islands, Hyrule, The Depths, Thunderhead Isles
  - `zwie`: Twilight Realm, Faron Woods, Snowpeak, Arbiter’s Grounds, Lake Hylia
- **Wechsel der Welt** (je Spiel, `GameWorlds.Pick`): `fest` (am Anfang), `tag` (jeden Tag die nächste) oder `wetter` (nach Wettercode, Temperatur und Tageszeit aus dem Wetter der Island, `GameWorlds.Moods`). Als Abend zählt es ab 18 Uhr, solange es hell ist, und im Dunkeln von 15 bis 20 Uhr (im Winter also ab der Dämmerung); im Dunkeln gilt außerdem immer die Nacht. Passt keine Welt zum Wetter, fehlen die Daten oder ist das Wetter ausgeschaltet, bleibt die ausgesuchte.
- **Eigene Animationen** (`LayoutAnims`, `Effekte/Zelda/Baukasten.cs`): fehlt ein Eintrag, gilt die Animation vom Spiel (`spiel`). Tempo und Menge gehen von 0,5 bis 2, leere Farben sind die der Welt.
  - `hinweis`: `wellen`, `funken`, `quadrate`, `blaetter`, `spirale`, `ruhig`, mit zwei Farben, Tempo und Menge
  - `teilchen`: `funken` (Glühwürmchen), `blaetter`, `schnee`, `quadrate`, `tropfen` (Lichttropfen), `aus`, mit zwei Farben, Tempo und Menge
  - `auf` (Öffnen, beim Schließen rückwärts): `kreis`, `vorhang`, `bloecke`, `streifen`, `ruhig`, mit Tempo
- **Kreise** (`Fenster/ZeldaKreis.cs`): `LayoutRingView` liegt im Kreis der Island und folgt dessen Zustand (klein, breit, Hinweis); darüber stehen nur Mond und Schlummer-Auswahl. Die Hinweis-Stile „Breit“ und „Groß“ sehen im Layout gleich aus. Jeder Kreis kann ein eigenes Spiel haben (8.22). Die Karte ragt über die Pille hinaus, deshalb halten die Kreise mehr Abstand (`LayoutOver`).
- **Ruhe und Bewegung** (`Fenster/Spielstil.cs`, `GameDeco`): `dezent` alle 10, `normal` alle 5, `viel` alle 2 Minuten bewegt sich 20 s lang etwas, dazu beim Drüberfahren und auf offenen Seiten für ein paar Sekunden. Pause bei Vollbild, im Fokus und im Akkubetrieb. Im Clean-Modus und bei „Animationen aus“ federt nichts nach.
- **Vorrang:** Feiertage, Silvester, Halloween und eigene Tage behalten ihre Deko. Winter, Frühling, Sommer und Herbst machen dem Layout Platz (`GameStyles.OwnsDeco`).
- **Batterien** (`Effekte/Zelda/Energiezelle.cs`, nur `himmel`, Schalter `LayoutCell`, an): auf der Startseite vier flache Batterien mit je drei Zellen (Klick öffnet die Akku-Seite), auf der Akku-Seite links ein Bündel aus acht Röhren an einer Steinsäule (`Buendel`), die sich von oben nach unten füllen, jede von der Säule nach außen. Der übrige Inhalt der Seite beginnt rechts daneben (`Ct.Links`). Unter 20 % orange. Beim Laden atmet nur die Zelle, die sich gerade füllt. Das Bündel besteht aus drei eigenen, gezeichneten Bildern (`Effekte/Zelda/Bilder/batterie-voll|leer|wenig.png`, 520 × 630, in der EXE), zugeschnitten auf den Stand (`Buendelstand`).
- **Tippen:** Solange jemand tippt oder eine Antwort offen ist, warten ein anderes Spiel und der Dark Mode, weil der Neubau das Eingabefeld wegnähme.
- **Katzen im Layout:** In großen Seiten sitzen sie auf einem eigenen kleinen Stück unten neben der Seite (`LayoutCatHouse`), damit die Karte frei bleibt; ohne Auswahl links, sonst auf der Seite aus `CatsSide` (8.13).
- **Katzenkostüme** (`Activities/Kostueme.cs`, Tabelle `GameStyles.Wardrobe`): dreißig Kostüme aus 23 Spielen, unabhängig vom Layout (Zonai, Construct, Link; Guardian, Champion, Korok, Hylian Hood; Wolf Link, Midna, Link; Lumafly; Phantom Thief; Celestial Brush; Traveler; Splat Roller; Miner; Wind Waker; Inkwell; Netrunner; Wastelander; Strawberry; Underworld; Sacred Geometry; Resident; Sheik; Skull Kid; Loftwing; Bunny Link; Marin; Ezlo). Jede Katze hat ihr eigenes `Costume` (Schlüssel wie `wolf`, leer = keins, unbekannt = keins) und `CostumeDark` (Dark-Mode-Farben des Spiels). Ausgesucht wird auf der Seite „Katzen“ (`Fenster/SetupKostuem.cs`), die Seite „Zelda-Layouts“ führt nur dorthin. Ein Kostüm geht vor `Accessory` und vor den Kostümen der Feiertage. Katzen mit eigenem Foto und eigene Begleiter tragen keins.
- **Vorführung:** eigenes Kapitel in der Einführung und die ersten Schritte von „Alle Animationen abspielen“ (`GameTourSteps`). Während der Vorführung geht das Layout auch Feiertagen vor, danach gilt wieder die eigene Einstellung.
- **Einstellungen** (Persönlich › Zelda-Layouts): `GameStyle` (leer = aus, unbekannt = aus), `GameDark`, `GamePro`, `GameInk`, `GameWorld` und `GameChange` (je Spiel: ausgesuchte Welt und Wechsel), `GameDeco` (mehr Deko zieht die nächste Bewegung vor, `GameStyles.NextMove`), `LayoutMap`, `LayoutFill`, `LayoutPlayer`, `MapRim`, `MapMarks`, `LayoutAnims`; pro Katze `Costume` und `CostumeDark`
- **Test-Routen:** `game&key=wild|himmel|zwie|off&dark=0|1&pro=0|1&deco=…&move=Sekunden&alert=1[&kind=…]&low=35` (Lade-Hinweis mit diesem Stand), `&akku=12[&ac=1]` (Stand im Layout vortäuschen, ohne Zahl wieder der echte), `&world=hebra&change=fest|tag|wetter&mood=snow` (Wetter vortäuschen), `&map=tag|wetter|akku|musik|timer|system|welt`, `&anim=hinweis|auf|teilchen&art=wellen&a=FF2D95&b=7A5CFF&speed=1&amount=1` (ohne `art` = zurück zum Spiel); `gamesetup[&sub=wild]` (Einstellungsseite und Welten), `gameinfo&path=…` (Zustand als Text), `layout&page=…[&tipp=…]&path=…` (Seite als Text speichern, vorher einen Eintrag antippen), `weather` (erfundenes Wetter), `costume&key=wolf,waechter&dark=0|1[&open=1]` (Kostüme reihum anziehen, Auswahl öffnen)

### 8.28 AirPods mit wair-pods (nur Windows)

Windows lässt normale Apps nicht an die Geräuschkontrolle der AirPods. Den Zugang gibt der signierte Dienst der freien App wair-pods. Die Island nutzt nur dessen Schnittstellen; Code und Zeichnungen sind eigene (wair-pods steht unter GPL, die Island unter MIT).

- **Zusammen** (Standard, `Services/WairPods.cs`): Läuft wair-pods, liest die Island alle 0,7 s dessen Zustandsdatei (Akku, Ohr, Modus) und schaltet die Geräuschkontrolle über dessen Befehlszeile um. Startet wair-pods später, gibt die Island den eigenen Kanal frei.
- **„Insel übernimmt“** (`AirPodsTakeOver`, aus): beendet wair-pods und öffnet den Kanal selbst (`AirPodsAap.cs`). Nur dann gehen Konversation, Lautstärke anpassen, Drücktempo, Haltedauer, „Halten wechselt“ (mindestens zwei Modi) und ANC mit einem AirPod. Mikrofon-Modi und Mixer von wair-pods sind so lange aus. Beim Ausschalten startet wair-pods wieder.
- **Modelle** (`AirPodsModelle.cs`): Tabelle, was jedes Modell kann. Es erscheint nur, was geht, AirPods 4 (ANC) zum Beispiel ohne „Aus“.
- **Seite** (`AirPodsActivity`): Ringe für links, rechts und Case (rot bis 20 %), Geräuschkontrolle, „Ton hierher“; Reiter „Bedienung“. In den Zelda-Layouts mit denselben Funktionen.
- **Karte beim Öffnen des Case:** auch für AirPods, die gerade am Handy sind, dann mit „Verbinden“. Fremde AirPods zeigen sie nur selten: Modell und ungefährer Akkustand müssen zu deinen passen. Die Karte von wair-pods schaltet man dort selbst aus.
- **Hinweis** beim Umschalten (`AirPodsModeHint`, an), auch am Stiel oder in wair-pods; Tastenkürzel „AirPods: nächster Modus“ (Vorschlag Win+Alt+N, am Anfang frei).
- **Test:** `airpods&mode=page|controls|card|switch|next|offer`, `&away=1` (Karte mit „Verbinden“). Mit der Umgebungsvariable `INSEL_WAIR` (nur Test-Instanz) schreibt `&state=anc&l=85&r=87&c=60` erfundene AirPods; Befehle landen dann in `befehl.txt`, nie bei echten AirPods.

### 8.29 Modi (nur Windows)

Ein Modus hält Hinweise der Island zurück und ändert ihr Aussehen. Regeln ohne Oberfläche in `Services/Modi.cs`, Steuerung in `Fenster/Modi.cs`.

- **Standard:** acht Modi, dazu eigene (zusammen höchstens zwölf). Die acht lassen sich ändern und zurücksetzen, aber nicht löschen.

| Modus | Durch kommt | AirPods | Island |
| --- | --- | --- | --- |
| Nicht stören | Anrufe | – | kein Licht |
| Arbeiten | alles außer Nachrichten (Teams schon), Downloads, GitHub | ANC | Seite „Kalender“, Katzen schlafen |
| Lernen | Anrufe, Termine, Claude-Fragen | ANC | wie immer |
| Spielen | Anrufe, Discord, Claude-Fragen | Adaptiv | Seite „System“ |
| Schlafen | Anrufe deiner Personen | – | gedimmt, kein Licht, keine Kreise, Katzen schlafen |
| Lesen | Anrufe | Transparenz | kein Licht, keine Kreise, Katzen schlafen |
| Film | nichts, auch keine Anrufe | ANC | versteckt sich, kein Licht |
| Freizeit | alles außer Teams, Outlook, Slack und GitHub | – | Seite „Player“ |

- **Immer durch:** Timer-Ende, Akku unter 10 %, eigene Meldungen der Modi, der Silvester-Countdown und Hinweise, die du selbst noch einmal öffnest. Claude-Fragen und CI-Ergebnisse sind je Modus einstellbar.
- **Personen:** ganzes Wort im Titel oder vor dem Doppelpunkt (Gruppen). „Nur Personen“ ohne eingetragene Personen lässt alle Anrufe durch, damit nichts Wichtiges verloren geht. Namen stehen getrennt in `ModePeople` und in keiner Sicherung.
- **Zurückgehalten** heißt: kein Hinweis, kein Licht, kein Hüpfen, keine Ansage. Nachrichten und Anrufe zählen einzeln, die Pille zeigt „2 warten“, am Ende kommt die Zusammenfassung (15 Minuten im Kreis).
- **Von selbst** (`ModeRules.Pick`, `ModeAuto`): App oder Vollbild geht vor Termin, Termin vor Uhrzeit, sonst zählt die Reihenfolge der Liste. Start nach 3 s, Ende 20 s nach dem Verlassen der App. Von Hand geht vor; ein von Hand beendeter Modus bleibt aus, bis sein Auslöser einmal vorbei war. Zeiten über Mitternacht gehören zum Tag, an dem sie beginnen.
- **AirPods:** einmal pro Modus umschalten, auch wenn sie erst später verbunden werden. Am Ende zurück, außer du hast inzwischen selbst umgeschaltet.
- **Pomodoro:** „Arbeiten“ läuft in jeder Fokusrunde mit (`FocusWithPomodoro`), außer es ist schon ein anderer Modus an.
- **Übernahme** (`ModesVersion` 1): `FocusHold` und `FocusMinutes` gehen in „Arbeiten“ auf, das Profil „Spielen“ in „Spielen“, geänderte oder eigene App-Profile werden eigene Modi.
- **Grenze:** Ein Modus gilt nur für die Island. Die Banner von Windows kommen weiter.
- **Test:** `mode&key=lernen&min=50`, `&stop=1`, `&open=pick|run`, `&own=4`, `&from=Mia&app=WhatsApp[&call=1]` (erfundene Nachricht), `&auto=time|apps|full|calendar` mit `&at=22:30&day=1–7&exe=…&full=1&title=…` (Lage vortäuschen, `&real=1` beendet das), `&info=Datei` (Zustand anhängen).

### 8.30 Gewohnte Island mit Farben und Animationen der Spiele (nur Windows)

Regeln in `Services/Stilfarben.cs` (`PlainStyles`, ohne Oberfläche), Anbindung in `Fenster/Stilfarben.cs`, Einstellungen im Abschnitt „Gewohnte Island“ auf der Seite „Zelda-Layouts“. Läuft ein Zelda-Layout oder die Einführung, gilt nichts davon.

- **Nur Farben** (`PlainColors`, leer = aus): ein Spiel (`wild`) oder eine Welt (`wild:gerudo`), Unbekanntes = aus
  - färbt Grund, Karten, Akzent, Rand und die Kreise, die der Island folgen; Symbole behalten ihre Farbe, weil sie etwas bedeuten
  - die Flächen sind sehr dunkel und nach Helligkeit berechnet, damit Text überall lesbar bleibt (weiß mindestens 7 : 1, gedämpft 4,5 : 1, auf Karten unter der Maus 3,6 : 1; geprüft in `Tests/Pruefung`)
  - in der Notch beginnt der Verlauf schwarz; eigener Rand und eigene Verläufe ruhen und kommen danach zurück
- **Animationen** (`PlainAnims`, leer = aus, am Anfang aus): Licht am Rand des Spiels (ein selbst gewähltes Licht geht vor), Hinweise und Seiten

  | | Breath of the Wild | Tears of the Kingdom | Twilight Princess |
  | --- | --- | --- | --- |
  | Hinweis | Text tippt sich ein | Text gleitet herein | setzt sich aus Blöcken zusammen |
  | Seite | Streifen | Kreis | Blöcke |

  - Aufdecken 550 ms, Schließen 240 ms auf demselben Weg, mittendrin umkehrbar; aus bei „Clean“ und bei reduzierten Bewegungen
- **Kratzbaum** (`CatTree`): im Layout der Baum des Spiels oder Schreins, mit „Nur Farben“ der Holzbaum in deren Farben, sonst Holz. Plätze und Größe sind immer gleich
- **Test-Route:** `plain&colors=wild|himmel|zwie|wild:gerudo|off&anims=…|off&tree=match|wood`, `&alert=1[&why=message]` (Hinweis), `&light=message|ask|done|error` (nur das Licht), `&open=1` (Startseite)

### 8.31 Schreine (nur Windows)

Zwei weitere Layouts neben den drei Spielen: `s-wild` „Stufentor · Breath of the Wild“ und `s-himmel` „Bogentor · Tears of the Kingdom“. Sie haben je ein Aussehen und den Dark Mode, keine Welten, keine Karte und keine Kostüme (`GameStyle.Shrine`). Alles ist selbst entworfen und gezeichnet, ohne Bilder, Schriftzeichen oder Figuren aus den Spielen.

- **Aufbau:** `Effekte/Zelda/Schrein.cs` (`Schrein`, erbt von `Totk`) führt Räume, Tor, Schrein-Ende und Kreise. `Stufentor.cs` und `Bogentor.cs` zeichnen Umriss, Halle, Tor, Akku und Knöpfe. `Stift.cs` malt freie Formen mit Leuchten und Korn und merkt sich das Bild, solange sich nichts ändert
- **Räume:** Startseite, Player und Timer haben eigene Räume. Alle übrigen Seiten stehen als Liste in der Halle, mit den Bausteinen aus 8.27

  | | Stufentor | Bogentor |
  |---|---|---|
  | Farben | Schwarz und Blau, Orange für „knapp“ und „fragt“ | Grau und Grün |
  | Umriss | Stufen in den Ecken | glatte Rundung, Stein links und rechts |
  | Tor | Gitter aus Licht | zwei Steinhälften |
  | Startseite | Uhr im Lichtkäfig, Termine auf Stufen | Uhr zwischen Bögen, Termine auf Steinleisten |
  | Akku | Lichtsäule mit fünf Feldern | Batterien wie in 8.27, abschaltbar (`LayoutCell`) |
  | Kreise | kleine Stufentore | runder Stein |

- **Tor:** Bei jedem Wechsel des Zustands schließt es in 150 ms (`SPERRE`), dann erscheint der neue Inhalt, und es öffnet sich wieder. Uhr, Wetter und Akku wandern an ihren neuen Platz und verschwinden hinter dem geschlossenen Stein. Zwischen den kleinen Zuständen (Ruhe, Musik, Laden, Drüberfahren) bleibt es offen
- **Schrein-Ende** (`ShrineEnd`, an): Meldet sich Claude als fertig, läuft statt des Rundlichts das Ende eines Schreins. Das Tor löst sich auf, ein Licht steigt auf und landet nach 2,4 s bei den fünf Lichtern „heute geschafft“ (`Gelandet`), dann blitzen die Kreise mit. Dieser Hinweis kommt immer auf die Island, nicht in den Kreis. Ausgeschaltet bleibt es beim normalen Hinweis
- **Zähler:** `DoneCount` für den Tag `DoneDay`, um Mitternacht beginnt er neu. Nach fünf fängt die Reihe von vorne an
- **Licht am Rand:** Von selbst nehmen beide ihr Umlauflicht für jeden Anlass; eine eigene Wahl unter Licht am Rand geht vor
- **Test-Route:** `shrine` (Schrein-Ende mit dem nächsten Licht), `&done=3` (so viele Lichter), `&end=0|1` (aus, an), `&weather=1` (Beispiel-Wetter), `&show=0` (nur einstellen). Der Schrein selbst: `game&key=s-wild|s-himmel`

## 9. Schnittstellen

### 9.1 Lokale API (`http://localhost:7843`, nur dieser PC)

- **`/show`** (GET) – eigene Aktivität anzeigen/aktualisieren
  - Parameter: `id`, `title`, `sub`, `left`, `right`, `detail`, `icon` (Hex-Glyph), `emoji`, `image` (Pfad zu PNG/JPG statt Symbol), `color`, `progress` (0–1), `banner=1`, `width`, `seconds` (als Hinweis), `glow` (orbit/halo/shine/ring, mehrere mit Komma), `btn` (Knopf mit Hex-Glyph, mehrfach, max. 3 → Ereignis `button`), `open` (nur http/https: Antippen öffnet die Seite)
  - Antippen meldet immer das Ereignis `tap`
  - Beispiel: `/show?id=spiel&title=FCB%202:1%20BVB&right=67'&icon=E7FC`
- **`/hide`** (GET) – Aktivität `id` entfernen
- **`/state`** (GET) – JSON: `version`, `expanded`, `page`, `media` (Titel, Interpret, läuft, App; `null` im Demo-Modus), `activities` (eigene `id`s), `shelf` (Anzahl), `tour` (`step`, `count`, `busy` während „Alle Animationen abspielen“, sonst `null`)
- **`/events`** (GET) – Server-Sent Events: `tap`, `button` (`id`, `index`), `media` (Songwechsel, Play/Pause; nicht im Demo-Modus)
- **`/shelf`** (GET) – Ablage: `add=Pfad` (mehrfach), `text=…`, `clear=1`, `open=0` (Seite nicht öffnen)
- **`/mode`** (GET) – Modus: `name=Lernen` (Name oder Schlüssel), `min=50` (0 = ohne Ende), `on=0` beenden, ohne Angaben den letzten an oder aus; `/focus` startet weiter „Arbeiten“
- Aufrufe aus Webseiten (Kopf `Sec-Fetch-Site` ≠ `none`) werden mit 403 abgelehnt; Skripte, curl und PowerShell senden ihn nicht
- Beschreibung für Entwickler: [docs/ERWEITERUNGEN.md](ERWEITERUNGEN.md)
- **`/claude`** (POST) – Claude-Code-Hook-JSON
- **`/claude-limits`** (POST) – Statuszeilen-JSON (Nutzungs-Limits)
- **`/logitech`** (GET) – Akku von Logitech-Maus/-Tastatur zeigen
- **`/page`** (GET)
  - `?key=` – Seite öffnen (weather, calendar, todo …), `close` = zuklappen
  - `?dir=1|-1` – wischen (mit Animation)
- **`/settings`** (GET) – Einstellungen öffnen, `?page=…&q=…` (Seite, Suche)
- **`/test`** (GET) – `?event=message|claude|timer|download|copy|device`: Ereignis-Animation vorführen (für Aufnahmen)
  - `?event=msg&app=…&title=…&body=…`: echte Nachricht durchspielen (Verlauf, App-Farbe, Antworten-Knopf)
  - `?event=battery&pct=…`: Kopfhörer mit diesem Akkustand verbinden (Licht nach Akkustand)
  - `?event=site&title=…`: Webseite zum Fenstertitel suchen, Logo als `site-logo.png` im Datenordner speichern
  - `?event=song&dir=1|-1`: Songwechsel-Animation im offenen Player vorführen
  - `?event=pause`: Play/Pause-Animation im offenen Player vorführen (2,5 s)
  - `?event=usb`: Meldung „USB-Stick eingesteckt“ vorführen
  - `?event=shot&path=…`: Bildschirmfoto-Vorschau vorführen (ohne `path`: Bildschirm)
  - `?event=replyprobe&app=…&sender=…`: prüfen, ob unsichtbares Antworten ginge (sendet nichts), Ergebnis in `replyprobe.txt`
  - `?event=fg&title=…`: Fenster nach vorn holen (Zurückspringen testen)
  - `?event=play&what=bounce|claude|message|device|charge|full|wifi`: einzelne Animation vorführen
  - `?event=laptop&kind=…`, `?event=style&clean=1|0`, `?event=pro` (Design „Pro“ testen, `&on=1|0` schaltet um), `?event=tour`, `?event=stopall`, `?event=appledesign`: siehe 8.14 und 10
  - `?event=companion&example=1&pack=Wueste&mode=always|expanded&cats=3&costume=desertcloak,desertsuit,goggles`: Begleiter-Beispiel anlegen und wählen (`pack=` leer = Katzen), Beispiel-Katzen anlegen, Kostüme reihum anziehen, `&side=left|right` = Seite
  - `?event=stack`: drei Hinweise fast gleichzeitig (Nachricht, Download, Timer) – mehrere gleichzeitig vorführen (`&side=1` seitlich, `&side=0` darunter)
  - `?event=fluid&what=pull|pullsoft|swipe|swipeslow|interrupt|wiggle`: Apple-Gesten ohne Maus vorführen (Herunterziehen, Wischen mit Schwung, Umlenken, Kacheln wackeln)
  - `?event=set&notch=0|1&corner=center|left|right&clean=0|1&pro=0|1`: Modi für Aufnahmen umschalten (speichert die Einstellungen)
  - `?event=record&file=…&secs=5&scale=1.1&h=300&fps=20&w=860`: Island als GIF aufnehmen (siehe 13.1), fertig, wenn `Datei.txt` daneben liegt
  - `?event=islandsnap&snap=…&expand=1&timer=1&at=ms`, `?event=setsnap&page=…&snap=…`: Island bzw. Einstellungsseite als PNG
  - `?event=github|system|focus|update|lyrics|geilerplayer`: Funktionen aus 2.3 mit erfundenen Daten
  - Werkzeuge aus 2.3, `?event=intro&step=…` und `?event=monitor&mode=…`: siehe 8.20 und 8.16
  - `?event=bigplayer&tab=lyrics|queue|playlists|search|devices&q=…&playlist=1&off=1`: großer Player (8.1); mit `?event=lyrics` (Beispielsong mit zwei Sängern) oder `?event=geilerplayer` (Spotify mit Beispiellisten)
  - `?event=seek&to=0.5`: vorspulen wie mit dem Balken
- **`/monitor`** (GET) – JSON zur Bildschirm-Lage (gewählt, Kennung, echte Fensterlage, angeschlossene Bildschirme); nur zum Testen
- **`/player`** (GET) – `?app=…`: Player wechseln (Teil von App-Name, App-ID oder Titel)

### 9.2 Externe Dienste (nur wenn eingerichtet)

- Spotify Web API
- Microsoft Teams Drittanbieter-API (lokal, `127.0.0.1:8124`)
- Microsoft Graph (To Do, Gerätecode-Anmeldung)
- KI-Anbieter (Gemini, OpenAI, xAI, Anthropic, Mistral, DeepSeek, OpenRouter)
- Open-Meteo (Wetter + Geocoding, Stadtsuche der Weltuhr)
- iCal-Adressen des Nutzers
- GitHub REST-API (nur lesend) und GitHub Releases (Update-Hinweis, Tag-Präfix `v`)
- LRCLIB (Songtexte, ohne Konto)
- Last.fm (Scrobbling mit eigenem API-Schlüssel)
- OpenHolidays (Schulferien, ohne Konto; erfährt nur das Bundesland, höchstens einmal im Monat)

---

## 10. Einstellungen

- Datei: `%APPDATA%\DynamicIsland\einstellungen.json`
- **Suche** in der Seitenleiste (Strg+F, Esc leert, Enter öffnet ersten Treffer)
  - durchsucht Seitennamen und alle Texte, Umlaute egal
  - bis zu 3 Fundstellen je Seite, Antippen hebt die Stelle hervor
- **Schlüssel (Auswahl):**
  - Größe & Position: `PageScale`, `PageWide`, `Scale`, `PosX`, `PosY`, `MonitorName`, `IslandFixedCenter`, `NotchMode`, `NotchShape`, `NotchCorner`, `NotchHoverOpen`
  - Seiten: `Pages`, `WidgetPages`, `DashboardTiles`, `PageFont`, `PageStyle`, `PageLooks`, `NavIconsColor`
  - Aussehen: `DesignPro`, `AccentColor`, `IdlePill`, `PeekLevel`, `PeekDelay`, `PeekLine`, `Material`, `GlassTint`, `SpotifyColor`
  - Uhr: `ClockDate`, `ClockBattery`, `ClockSeconds`, `ClockStyle`, `ClockSize`
  - Ausblenden: `AutoHide`, `HideWithActivities`, `HideDelay`, `HideInFullscreen`
  - Animationen: `CleanAnim`, `HopMode`, `AnimModes`, `AnimColors`, `AnimSchemes`, `WaitStyles`, `WaitSchemes`, `CustomSchemes`, `GlowStyle`, `GlowStyles`, `Light`, `LightEach`, `Lights`, `AppColors`, `DeviceColors`, `SeenApps`, `SeenDevices`
  - Zelda-Layouts: `GameStyle`, `GameDark`, `GamePro`, `GameInk`, `GameWorld`, `GameChange`, `GameDeco`, `LayoutMap`, `MapRim`, `MapMarks`, `LayoutAnims`, `LayoutCell`, `ShrineEnd`, `DoneDay`, `DoneCount`; gewohnte Island: `PlainColors`, `PlainAnims`; Katzen: `CatTree`
  - Laden: `ChargeAnim`, `ChargeAnimParts`, `ChargeAnimSpeed`, `ChargeColor`, `ChargePlace`, `BatteryFullAlert`, `BatteryFullAt`
  - Laptop: `ShowBatteryTime`, `BatteryCritical`, `ShowPowerMode`, `ShowMonitors`, `FollowNewMonitor`, `ShowRadios`, `IconMotion`, `LaptopAnimParts`, `LaptopPlace`
  - Tastenkürzel: `Hotkeys`
  - Hinweise: `AlertSize`, `AlertMotion`, `AlertPriority`, `ShowVolume`, `ShowClipboard`, `ShowCapsLock`, `ShowBluetooth`, `ShowWifiName`, `ShowPrivacy`, `ShowScreenshots`, `MirrorNotifications`, `ReplyAutoSend`, `ReplyBackground`, `ReplyReturn`, `ShowDownloads`, `MessageHistory`, `ReplyApps`
  - Geräte-Licht: `BatteryGlow`, `BatteryLow`, `BatteryHigh`
  - Kopfhörer/AirPods: `AirPodsEnabled`, `AirPodsAap`, `AirPodsAutoPause`, `AirPodsAutoResume`, `AirPodsAutoSwitch`, `AirPodsNameFilter`, `AirPodsTakeOver`, `AirPodsModeHint`
  - Modi: `Modes`, `ModePeople` (nie in der Sicherung), `ModesVersion`, `LastMode`, `FocusWithPomodoro`
  - Wetter: `WeatherEnabled` (kleine Ansicht), `WeatherCity`, `WeatherUseLocation`
  - Weltuhr: `WorldClocks` (Liste aus Name, Land, IANA-Zeitzone; Standard New York, London, Tokio)
  - Kalender: `CalendarUrls`, `CalendarEnabled`, `CalendarRemind`, `CalendarAtStart`, `CalendarSpeak`, `CalendarWithWeather`
  - Katzen: `CatsMode`, `CatsStayVisible`, `CatsCurl`, `CatsWalk`, `CatsMoodAuto`, `Cats`
  - KI: `AiEnabled`, `AiProvider`, `AiKeysProtected`, `AiModelFor`
  - Geräte: `LogitechEnabled`, `LogitechWarnAt`
  - Obsidian: `ObsidianEnabled`, `ObsidianVault`, `ObsidianTarget`, `ObsidianFolder`, `ObsidianNote`, `ObsidianTime`
  - Ablage und Erweiterungen: `ShelfDrop`, `Extensions`, `ExtensionsSeen`
  - Claude: `ClaudeEnabled`, `ClaudeLimitWarn`, `OfficeOnTap`, `OfficeOnPermission`
  - Timer: `LastTimerSeconds`
- **Seitenleiste:** jede Seite mit farbigem Quadrat und Symbol (`PageIcon`, leichter Verlauf von hell nach dunkel); Discord, Claude, Teams mit echtem Logo; Spotify fest grün; Gruppen in normaler Schreibweise
- **Aussehen der Seiten:**
  - Kopf mit großem Seitensymbol (46 px), Titel und einer Zeile Beschreibung; Fenster 940 × 720
  - Abschnittsüberschriften halbfett in normaler Schreibweise; Karten mit 12 px Rundung und hauchdünnem hellem Rand
  - lange Erklärtexte (über 170 Zeichen) zeigen erst den ersten Satz und „Mehr“, aufgeklappt „Weniger“; die Suche findet trotzdem den ganzen Text (`Tag`)
  - schmale dunkle Bildlaufleisten (nur ein runder Griff, beim Drüberfahren heller)
  - Allgemein: Notch als eigener Abschnitt, Form, Platz und „Maus drauf“ nur sichtbar, wenn der Notch-Modus an ist
- **Test:** `/test?event=setsnap&page=…&snap=Datei` speichert Seitenleiste und ganze Seite als Bild, `&open=anim-charge,anim-ev-claude,…` klappt Zeilen vorher auf
- **Beispiel-GIFs:** Seiten mit passendem GIF aus `docs/bilder/` (Allgemein, Übersicht, Seiten & Widgets, Hinweise, Animationen, Laptop, Teams, Wetter, Claude; Liste in 13.1) zeigen unter dem Kopf eine Karte „Beispiel“; mehrere GIFs sind über kleine Knöpfe rechts wählbar (Auswahl bleibt bis zum Beenden). Die GIFs sind als Ressource eingebaut; `GifView` setzt die Einzelbilder selbst zusammen (Versatz, Transparenz, Entsorgungsart), entpackt sie erst beim Zeigen und läuft nur, solange es sichtbar ist
- **Apple Design Test** (Animationen, ganz unten; Demo-Menü der Island; `/test?event=appledesign`): prüft die Regeln für flüssige Oberflächen. Gemessen bzw. abgeleitet: Folgen 1:1 (Seiten ja, kleine Island 35 %), Schwung-Vorausberechnung (`SwipeDecel` 0,99 → 0,1 s, Apple 0,3 s), Schwellen (22 % / 70 px / 8 px), langer Druck (0,42 s, Apple ~0,33 s), Gummiband hyperbolisch (rechnerisch mit `Rubberband`), Federn live: die Island wächst um 140 px, wird nach 180 ms zurückgelenkt, und je Bild wird die Breite gemessen – kein Sprung = Position übernommen, Tempo direkt danach in gleicher Richtung = Schwung übernommen. Haptik, Tastatur, Zeiger-Beschleunigung und Wackeln gelten als „trifft auf einen PC nicht zu“. Ergebnis: Liste nach Bereichen mit ✓ / ≈ / ✗ / –, dazu `apple-design-test.txt` im Datenordner
- **Alle Test-Animationen stoppen** (Knopf neben „Alle abspielen“ auf Animationen und Hinweise › Beispiele, Demo-Menü der Island, `/test?event=stopall`): `StopAllTestAnimations` beendet Vorführung und Stil-Test, leert die Hinweis-Warteschlange, beendet alle sichtbaren Hinweise und Demos, blendet laufendes Licht in 160 ms aus, setzt Hüpfen/Tropfen in 200 ms zurück, zieht die Pille am Rand ein und beendet die Notch-Vorschau. Dauerhafte Aktivitäten (Musik, Timer, Downloads) bleiben
- **Design „Pro“** (Allgemein › Aussehen › Design: Standard / Pro; Einstellung `DesignPro`, zur Laufzeit `Ui.Pro`): Seitensymbole 12 px in #9AA0A6, aktive Seite weiß mit 3,5-px-Punkt darunter, ohne Hintergrund (farbige Symbole sind dann aus); aufgeklappte Island (Höhe > 60) mit Radius 26 statt halber Höhe (Notch behält ihre Rundung); Musik-Pille: Cover, Titel und Künstler, rechts Play/Pause und Weiter, Hintergrund-Verlauf aus der Cover-Farbe nach Schwarz; Timer-Pille: Stoppuhr-Symbol, Balken Dunkelrot #8E1B1B → Gold #E8B03A, Restzeit weiß. „Pro testen“ (auch Demo-Menü, `/test?event=pro`) zeigt gut 10 s lang große Island und einen Beispiel-Timer, ohne die Einstellung zu ändern; `/test?event=pro&on=1|0` schaltet um, `/test?event=islandsnap&expand=1&timer=1&snap=Datei` speichert die Island als Bild
- **Migrationen** beim Laden: neue Seiten einfügen, Wetter/Kalender trennen (v8), Ablage hinter der Notiz (v10), alte Schalter übernehmen, `FeatureVersion` 1 (Gerät mit Licht, AirPods-Funktionen aus) und 2 (`OrbitLook` „Streifen“ und `OrbitEnd` „Rahmen schließen“ werden zu `Light`)

---

## 11. Datenschutz und Sicherheit

- Keine eigenen Server, keine Telemetrie
- Lokale API nur auf `localhost`; Aufrufe aus Webseiten im Browser werden abgelehnt
- Erweiterungen laufen nur nach Einschalten in den Einstellungen
- **Verschlüsselt (DPAPI):** KI-Schlüssel, To-Do-Token, Kalender-Adressen, Tokens und Schlüssel von Spotify, Discord, Teams, GitHub und Last.fm
- Zwischenablage-Verlauf nur im Arbeitsspeicher (`ClipGuard`): von Passwort-Managern Markiertes wird weder gezeigt noch aufgehoben (`ExcludeClipboardContentFromMonitorProcessing`, `Clipboard Viewer Ignore`, `CanIncludeInClipboardHistory` = 0), passwortähnliche Einträge sind verdeckt
- Nachrichten-Verlauf nur im Arbeitsspeicher; gespeichert werden nur App- und Gerätenamen für die Farblisten (`SeenApps`, `SeenDevices`)
- Geschlummerte Hinweise verschlüsselt (DPAPI) im Datenordner, der Verlauf von heute nur im Arbeitsspeicher
- Sicherungsdatei ohne Zugänge, Adressen, Orte und Verläufe; Namen aus „Meine Tage“ nur auf Wunsch
- Wetter: nur Ortsname bzw. ungefähre Koordinaten an Open-Meteo
- Demo-Modus (`/demo`) für Aufnahmen ohne private Medien-Titel

---

## 12. Robustheit

- **Vollbild-Erkennung:** maximierte Fenster ohne Titelleiste (Electron: Claude, Discord, VS Code) gelten nicht als Vollbild
- **Einstellungen:** sicher gespeichert (Hilfsdatei → Austausch, vorige Fassung `.bak`); kaputte Datei → `.bak` laden, kaputte als `.bad`
- **Lokale API** (`LocalApi`): jede Anfrage läuft für sich, Befehle bleiben auf dem Oberflächen-Thread. Inhalt höchstens 16 MB und 5 s Wartezeit (sonst 408); Ereignisse der Reihe nach, wer 3 s nicht liest, wird getrennt; alle 30 s ein Lebenszeichen
- **Ohne Internet:** Wetter wartet 1, 2, 4, 8, dann 15 Minuten, Spotify 5 bis 120 Sekunden; meldet Windows das Netzwerk zurück, wird sofort gefragt
- **Update** (`AppUpdate`): MZ-Kopf, Größe und Prüfsumme aus `SHA256SUMS.txt` müssen stimmen. Die vorige EXE bleibt 14 Tage als `.alt`; startet die neue nicht, wird zurückgetauscht. Der Knopf in den Einstellungen tauscht beide und hebt den Stand als `einstellungen.<Version>.json` auf: Die neuere Version ergänzt daraus später nur, was die ältere nicht kannte. Unbekannte Felder schreibt `Settings.Unknown` unverändert mit; die verlassene Version wird nicht von selbst wieder angeboten (`UpdateSkipped`)
- **Windows-Mitteilungen:** Lesefehler übersprungen; nach Fehlern Neuverbindung mit wachsendem Abstand (30 s … 10 min)
- **Discord:** normales Trennen nicht im Fehlerprotokoll, erneuter Versuch; nur echter CLOSE-Rahmen = „abgelehnt“
- **Claude:** Esc zählt nur als neueste Nutzer-Zeile; Prozessregel nur, wenn während der Aufgabe ein `claude`-Prozess lief; Antippen von „fertig“ pinnt 30 s
- **Kratzbaum:** feste Ebene über den Seiten, wird beim Wischen nicht neu gebaut
- **Sparsam zeichnen** (`Sparsam.cs`, `Ui.Ambient`):
  - Fensterhöhe (`FitWindow`, jeder Takt und vor jedem `Relayout`): eingeklappt Unterkante der Pille + 70 DIP (mindestens 160), sonst 580. Sofort 580 bei offener Seite, Hinweis, Hinweisstapel, Warteschlange, Maus, Ziehen, Menü, Tippen; verkleinert erst nach 1,2 s Ruhe. Großer Player und Einführung setzen die Größe selbst.
  - Hintergrund: Das Fenster ist durchsichtig, Windows setzt bei jeder Änderung die ganze Fläche neu zusammen – je kleiner, desto billiger jedes Bild
  - Musik-Balken (`Visualizer`): volle Höhe, gestreckt per `ScaleTransform`, kleinste Änderungen werden ausgelassen
  - Endlos-Animationen: `Timeline.DesiredFrameRate` 30 (Akkubetrieb 20) über `.Ambient()`; einmalige Übergänge bleiben bei der Bildrate des Bildschirms
  - Leerlauf-Takt (`IdleNow`): Island zu, keine Maus, keine Musik, keine Hinweise, Katzen schlafen → 100 ms; `Takt.Next` zählt dann doppelt, damit „alle n Takte“ dieselbe Zeit bleibt, und immer auf geraden Zahlen (alle Abstände sind gerade)
  - Akkubetrieb (`Ui.SaveEnergy`, aus `PollPower`): mit Akku und ohne Netzteil; großer Player ohne bewegten Hintergrund
  - Ausprobiert und verworfen: `BitmapCache` am verschwommenen Hintergrund des großen Players (Grafikkarte deutlich höher) und am Leuchten des Players (kein messbarer Gewinn)

---

## 13. Bauen und Veröffentlichen

- **Entwicklung:** `Skripte\Starten.bat` → `dotnet build -c Release` und Start
- **Einzelne EXE (mit .NET):** `Skripte\Als-EXE-bauen.bat` → `dotnet publish -r win-x64 --self-contained false -p:PublishSingleFile=true`
- **Eigenständige EXE (Releases):**
  - `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none`
  - ca. 78 MB, läuft ohne .NET
  - baut der GitHub-Workflow „Windows-EXE“ (`.github/workflows/windows-release.yml`) bei einem Tag `v…` und hängt sie samt `SHA256SUMS.txt` an das Release
- **Automatische Prüfungen:** `Skripte\Pruefen.bat` → `dotnet run` im Ordner `Tests/Pruefung`, Rückgabe 0 = in Ordnung. Eigenes Projekt ohne fremde Pakete, eigener Datenordner und Port 7896. `Pruefung bilder ORDNER` zeichnet stattdessen Zelda Pro neben der klassischen Fassung als Bilder, mit erfundenen Daten und ohne laufende Island. Mit der Umgebungsvariable `INSEL_NUR` laufen nur die Teile, in deren Namen der Text vorkommt (z. B. `Licht`). `PruefungKarte.cs` prüft die Karte als Uhr (auch mit der Maus durchgespielt), das Ausfalten und die Lichter je Anlass, `PruefungMasse.cs` Ringe, Hüpfen, Seite der Katzen und dass jede Seite der Zelda-Layouts so groß ist wie die gewohnte. Der Workflow „Pruefung“ (`.github/workflows/pruefung.yml`) startet sie bei jedem Push und Pull Request
- **Autostart:** Einstellungen → System → Mit Windows starten (`HKCU\…\Run`)
- **Releases:**
  - v1.0.0 – erste EXE
  - v1.1.0 – Logitech, Obsidian, KI-Anbieter, Claude-Limits, Anrufe
  - v1.2.0 – Claude-Zeiten/-Limits korrigiert, Logitech-Ruhezustand
  - v1.3.0 – Wetter/Kalender getrennt, farbige Wetter-Symbole, Schrift und Stil der Seiten, neue Animationen
  - v1.4.0 – Microsoft Teams, neues Design, größere Vorschau-Animationen
  - v1.5.0 – kombinierbare Animationen, neuer Lichtring, Nachrichten-Verlauf, Wetter-Tagesansicht, Musikdienste
  - v2.0.0 – Notiz, Weltuhr, Player-Animationen, Antworten unsichtbar senden, Licht nach Akkustand; ab hier gleiche Nummer wie Linux (Details: [CHANGELOG.md](../CHANGELOG.md))
  - v2.1.0 – Lade-Animation, Notch-Modus (auch in der Ecke), WLAN-Name, Akku-Seite, Laptop-Animationen, Clean-Modus, überarbeitete Einstellungen mit Beispiel-GIFs, Apple Design Test, eigene Tastenkürzel
  - v2.2.0 – Design „Pro“, fluide Apple-Animationen (Feder mit Schwung, Wischen, Herunterziehen, wackelnde Kacheln), mehrere Hinweise gleichzeitig (darunter oder seitlich), eigene Begleiter statt Katzen (Beispiel „Wüste“), Wüsten-Kostüme, Akku auf der Startseite, einheitliche leere Seiten
  - ab v2.3.0 – siehe [CHANGELOG.md](../CHANGELOG.md)

### 13.1 Beispiel-GIFs aufnehmen

- **Recorder** (`GifRecorder.cs`, nur über `/test?event=record`): nimmt einen 860 px (`&w=`) breiten Ausschnitt um die Island auf (am Bildschirmrand bündig, z. B. Ecken-Notch links), Höhe `h` in DIP, Skalierung `scale`
  - Hintergrund #39395A wie die älteren GIFs; Aufnahme im Bildtakt (`CompositionTarget.Rendering`), Ziel 20 Bilder/s, real etwa 17 (eine Aufnahme kostet ~30 ms)
  - am Ende: Ausschnitt auf den Inhalt plus 16 px Rand zuschneiden, eine Palette mit 254 Farben + Hintergrund per Median-Cut über alle Bilder, pro Bild nur der geänderte Bereich mit durchsichtigen Pixeln für Unverändertes, Dauer pro Bild aus der echten Zeit, endlos wiederholend
  - kein Fremdprogramm nötig (kein ffmpeg)
  - während der Aufnahme bleibt das Fenster voll hoch (`GifRecorder.AnyRunning`, sonst schneidet das kleine Fenster aus `Sparsam.cs` unten ab); die Einführung mit `scale=0.45&w=1600&h=1080` aufnehmen, erst nach dem Start der Einführung
- **Ablauf** (Test-Instanz mit `INSEL_INSTANZ`, `INSEL_DATEN`, `INSEL_API_PORT`, `/demo?on=1` blendet Musik aus): Modus mit `/test?event=set&…` setzen, `stopall`, Aufnahme starten, nach 0,4 s die Animationen per `/test` auslösen, auf `Datei.txt` warten
- **Aufnahmen in `docs/bilder/`** (Skalierung 1,1):
  - `lichter-frei.gif` – die fünf freien Lichter an der schwarzen Island (13 s)
  - `notch.gif` – Notch Mitte: Licht kommt am Rand heran und läuft um die Notch, Tropfen, Hinweis „Claude ist fertig“ (11 s)
  - `notch-ecke.gif` – Ecken-Notch links: Licht fährt die Rundung mit, Hinweis wächst aus der Ecke (9 s)
  - `laden.gif` – Island: Laden mit Lade-Animation, danach „Akku voll“ (9 s)
  - `laptop.gif` – Energiemodus, Bildschirm verbunden, Flugmodus (15 s)
  - `clean-modus.gif` – Stil-Test erst Standard, dann Clean (15 s)
  - `design-pro.gif` – „Pro testen“: große Island mit Icon-Leiste, Timer mit Verlaufsbalken (11 s)
  - `ringe.gif`, `hinweise-im-kreis.gif`, `winter.gif`, `weihnachten.gif`, `halloween.gif`, `geburtstag.gif`, `silvester.gif`, `schlummern.gif`, `hinweise-seite.gif`, `freie-tage.gif` – Neues in 2.6, nur für das README
  - `layout-botw.gif`, `layout-totk.gif`, `layout-tp.gif` – Zelda-Layouts, je Pille → Hinweis → Übersicht; `layout-welten.gif` (Welten), `layout-seiten.gif` (Seiten), `layout-dark.gif` (Dark Mode) und `stil-katzen.gif` (Kostüme), nur für das README
  - Was nur das README zeigt, ist in der `.csproj` von der EXE ausgenommen, damit sie klein bleibt
- **Aufnahme-Route:** `record&file=…&secs=…&w=…&h=…&scale=…&fps=…&dx=…` (`dx` schiebt den Ausschnitt nach rechts); Schnee, Lichter und Feuerwerk aus dem Effekt-Fenster sind mit im Bild
- **Kopf des README:** `kopf.svg`, reine SVG-Animation ohne Skript, mit derselben Feder wie die Island; bei „Bewegung verringern“ zeigt das README stattdessen `banner.png`. `vorschaubild.png` (1280 × 640) ist das Bild für geteilte Links
- **Verwendung:** README und Einstellungen; README (Abschnitte „Licht-Effekte, Notch und Stile“ und „Laden, Laptop und WLAN“) und Beispiel-Karten der Einstellungen (Allgemein: Notch, Ecke, Pro; Animationen: Licht-Effekte, Lichtring, Clean, Laden; Laptop: Laptop, Laden)

---

## 14. Projektstruktur

```
DynamicIsland/
├─ Program.cs              Einstieg, Einzelinstanz, Fehlerprotokoll
├─ Ui.cs                   Design-Bausteine, Farben, Federanimation, TextBoost, BatteryIcon (Lade-Animation)
├─ Fenster/                die beiden Fenster und ihre Teile (partial class)
│  ├─ IslandWindow.cs      Fenster, Layout, Gesten, Takt, Menüs, Ereignisse
│  ├─ ApiRouten.cs         Befehle der lokalen API und Test-Routen
│  ├─ SetupWindow.cs       Einstellungsfenster
│  ├─ Arbeit.cs, SetupArbeit.cs  GitHub, System (Island bzw. Einstellungen)
│  ├─ Modi.cs, SetupModi.cs  Modi: starten, zurückhalten, Automatik, Aussehen, Einstellungsseite
│  ├─ AirPods.cs, SetupAirPods.cs  Case-Karte, Hinweise, Tastenkürzel, Einstellungen zu wair-pods
│  ├─ AlertStack.cs        mehrere Hinweise gleichzeitig (Pillen unter der Island)
│  ├─ Werkzeuge.cs         Werkzeug-Seiten, Last.fm, Test-Routen der Werkzeuge
│  ├─ Einfuehrung.cs       Einführung starten/beenden, erster Start
│  ├─ GrosserPlayer.cs     Großer Player: Bühne, Songtext über die ganze Breite, Reiter
│  ├─ Songtexte.cs         Songtexte in Player und Pille
│  ├─ Farben.cs, SetupFarben.cs  Farbschemata: Licht im Verlauf, Leuchtrand beim Warten, Einstellungen
│  ├─ Ringe.cs, SetupRinge.cs   Rangfolge, mehrere Ringe neben der Island, Einstellungsseite
│  ├─ Jahreszeiten.cs, SetupJahreszeiten.cs  Takt, Silvester, eigene Tage, Einstellungsseite (Kalender: Services/Festtage.cs)
│  ├─ SetupKostuem.cs      Kostüme der Katzen aussuchen (Seite „Katzen“)
│  ├─ Spielstil.cs, SetupSpielstil.cs  Zelda-Layouts: welches Spiel und welche Welt gelten, Ruhe, Test-Route, Einstellungsseite (Tabellen: Services/Spielstile.cs, Spielwelten.cs)
│  ├─ Schrein.cs           Schreine: Zähler „heute geschafft“, Gruß an die Kreise, Test-Route
│  ├─ Stilfarben.cs        gewohnte Island: „Nur Farben“, Animationen der Spiele, welcher Kratzbaum steht (Regeln: Services/Stilfarben.cs)
│  ├─ ZeldaLayout.cs       Zelda-Layouts mit der Island verbinden: Zustand, echte Daten, Größe, Maus
│  ├─ Ebenen.cs            drei Ebenen der Übersicht (Tears of the Kingdom Pro): morgen, heute, Verlauf
│  ├─ ZeldaKreis.cs        kleine Kreise, die ein Zelda-Layout zeichnet
│  ├─ Karte.cs, SetupKarte.cs  Karte als Uhr: Pins, Merker, Puls, Einstellungen (Regeln: Services/Kartenrand.cs)
│  ├─ Drueberfahren.cs, SetupDrueberfahren.cs  kleines Ausfalten beim Drüberfahren (Regeln: Services/Drueberfahren.cs)
│  ├─ Licht.cs, SetupLicht.cs  Licht am Rand: was wo gilt, Einstellungen (Regeln: Services/Randlichter.cs)
│  ├─ Bewegung.cs               Bewegungsregeln für Island und Kreise (Größe, Hereingleiten, Zoom, Licht-Bühne)
│  ├─ Kreise.cs                 Inhalt der Kreise, Hinweise im Kreis (Regeln: Services/Kreishinweise.cs)
│  ├─ Kreisstil.cs, SetupKreisstil.cs  Stil und Farben der Kreise, Einstellungsseite (Regeln: Services/Kreisstile.cs)
│  ├─ Hinweise.cs               Schlummern und Verlauf (Regeln und Speicher: Services/Schlummern.cs)
│  ├─ FreieTage.cs, SetupFreieTage.cs  Ring und Hinweis „Morgen frei“, Einstellungen (Rechnung: Services/FreieTage.cs)
│  ├─ SetupSicherung.cs         Einstellungen speichern und laden (Inhalt: Services/Sicherung.cs)
│  ├─ Buero.cs, SetupBuero.cs   Claude-Büro: Takt, Beispiel, Chat öffnen, Test-Route, Einstellungen
│  ├─ Extras.cs, SetupExtras.cs  Version 2.5: Countdown, Regenwarnung, Aufs Handy, Rand im Verlauf
│  ├─ Farbwaehler.cs, SetupVerlaeufe.cs  Freier Farbwähler und Seite „Farbverläufe“
│  └─ Sparsam.cs           Fensterhöhe eingeklappt (sparsam zeichnen)
├─ Effekte/                Bewegung, Aufnahmen, kleine Zusatzfenster
│  ├─ Fluid.cs             echte Feder mit Tempo (FluidSpring), Gummiband
│  ├─ DesignPro.cs         Design „Pro“: Test-Vorführung, Look neu aufbauen
│  ├─ SideToast.cs         kleine Pille am Bildschirmrand (Laden links/rechts oben)
│  ├─ GifView.cs           GIF-Player für die Beispiel-Karten der Einstellungen
│  ├─ GifRecorder.cs       GIF-Aufnahme der Island (Test-Route record)
│  ├─ Farbschemata.cs      Farbschemata und Warte-Animationen (Balken, Punkte, Text, Polarlicht)
│  ├─ Jahreszeiten.cs           Schnee, Lichter, Kerzen, Feuerwerk (eigenes Fenster über der Island)
│  ├─ Randlicht.cs, Wegtafel.cs  Licht am Rand: Arten zeichnen, Rand mit Längenmaß
│  ├─ Spielblick.cs        was Island oder Kreis gerade trägt: Spiel, Welt, Dark Mode, Leuchtfarben
│  ├─ Zelda/               Zelda-Layouts, ohne Fenster
│  │  ├─ Insel.cs          Motor: Zustände, Federn, Zeitläufe, Maus; Basisklasse Spiel
│  │  ├─ Kn.cs, Weg.cs, Palette.cs  Knoten der Zeichnung, Wege, Farben mit Namen
│  │  ├─ Buehne.cs         WPF-Element: Takt, Größe, echte Textfelder
│  │  ├─ Daten.cs, Beispiele.cs  Inhalte und Seiten als Daten, erfundene Beispielseiten
│  │  ├─ Baukasten.cs, Zeichen.cs  eigene Animationen, gemeinsame Zeichen und Weltfarben
│  │  ├─ Kartenrand.cs     Rand der Karte: Pins, Uhr, Puls, Schnellrad
│  │  ├─ Mehr.cs           Ausfalten beim Drüberfahren
│  │  ├─ Schein.cs, ScheinFrei.cs  zwölf Lichter der Layouts, fünf freie Lichter
│  │  ├─ ScheinKraefte.cs     vier Kräfte und der Schwur (bewegen die Island: Fenster/Kraefte.cs)
│  │  ├─ Tageslinie.cs, ZeldaPro.cs  Termine von heute als Bergkette (nur Rechnen), Gemeinsames von Zelda Pro
│  │  ├─ Botw*.cs          Breath of the Wild
│  │  ├─ Totk*.cs          Tears of the Kingdom
│  │  ├─ Energiezelle.cs, Bilder/  Akku als Batterien: flache Reihe und Röhrenbündel
│  │  ├─ Schrein.cs, Stufentor.cs, Bogentor.cs  die zwei Schreine
│  │  ├─ Stift.cs          freies Malen mit Leuchten und Korn
│  │  └─ Tp*.cs            Twilight Princess
│  ├─ Kreisfarben.cs       Grund, Rand und Symbolfarbe der Kreise
│  ├─ PixelBuero.cs, PixelDaten.cs  Zeichnung des Pixel-Büros: Räume, Wege, Figuren, Schrift
│  ├─ BueroAnsicht.cs, BueroFenster.cs  Pixel-Büro als Steuerelement und als Fenster am Bildschirmrand
│  └─ ShakeShelf.cs, PointerFx.cs, Bubbles.cs, IdlePlayer.cs  Schüttel-Ablage, Mauszeiger-Effekte, App-Bubbles, Ruhe-Player
├─ Tests/                  Vorführungen und Prüfungen über Test-Routen
│  ├─ AppleDesignTest.cs   Apple Design Test (Regeln prüfen, Federn live messen)
│  ├─ FluidDemo.cs         Apple-Gesten vorführen (Test-Route fluid)
│  └─ Pruefung/            automatische Prüfungen (eigenes Projekt)
├─ Skripte/
│  ├─ Starten.bat          bauen (Release) und starten
│  ├─ Pruefen.bat          automatische Prüfungen
│  └─ Als-EXE-bauen.bat    einzelne EXE nach „Fertige App“
├─ Activities/
│  ├─ Activity.cs          Basisklasse + GenericActivity
│  ├─ Activities.cs        Medien-Player, Timer, Stoppuhr, Sprachmemo, Uhr, Übersicht
│  ├─ AlertLook.cs         Hinweis-Designs
│  ├─ CountdownActivity.cs, PhoneActivity.cs  Countdown-Seite und -Pille, QR-Code „Aufs Handy“
│  ├─ SpotifyPlayer.cs     Spotify-Player, Geräte-/Playlist-Liste
│  ├─ PlayerUi.cs          gemeinsames Player-Layout
│  ├─ Spotlight.cs         „App im Vordergrund“
│  ├─ TimerPicker.cs       Timer-Auswahl (Drehräder)
│  ├─ WeatherActivity.cs   Seite „Wetter“ + Widget
│  ├─ WeatherIcon.cs       farbige Wetter-Symbole (Vektor)
│  ├─ CalendarActivity.cs  Seite „Kalender“
│  ├─ TodoActivity.cs, AiActivity.cs, Panels.cs, Widgets.cs
│  ├─ DiscordVoice.cs, TeamsActivity.cs, ReplyActivity.cs
│  ├─ AirPodsActivity.cs, HeadphonesActivity.cs, BluetoothActivity.cs
│  ├─ Cats.cs              Katzen
│  ├─ Kratzbaum.cs         Kratzbaum aus Holz, gefärbt und je einer pro Zelda-Layout und Schrein
│  ├─ Kostueme.cs          Katzenkostüme aus 23 Spielen
│  ├─ Layout/              Seiten als Daten für die Zelda-Layouts
│  ├─ ShelfActivity.cs     Seite „Ablage“
│  ├─ BatteryActivity.cs   Seite „Akku“ (Zustand, Verlauf, Energiemodus)
│  ├─ LaptopAnims.cs       bewegte Symbole der Laptop-Hinweise
│  ├─ OfficeActivity.cs    Seite „Büro“ (Pixel-Büro über die ganze Seite)
│  ├─ Logos.cs             gezeichnete Claude-/Discord-/Teams-Logos
│  ├─ TileEditor.cs        Kacheln der Startseite: Wackeln und Umsortieren
│  ├─ Companions.cs        eigene Begleiter statt Katzen (Pakete, Beispiel „Wüste“)
│  ├─ GitHubActivity.cs, SystemActivity.cs
│  ├─ FocusActivity.cs, ModesActivity.cs, ModeArt.cs  laufender Modus, Auswahl, eigene Zeichen
│  ├─ TerminalActivity.cs, ConvertActivity.cs, MirrorActivity.cs, PrompterActivity.cs
│  ├─ IntroActivity.cs     Einführung (17 Kapitel, Übergänge, Finale)
│  ├─ IntroStile.cs        Einführung: Kapitel zu den Zelda-Layouts
│  ├─ IntroLichter.cs      Einführung: freie Lichter im Kapitel „Hinweise und Animationen“
│  └─ Demos.cs             Vorführ-Aktivitäten
├─ Services/
│  ├─ MediaService.cs, Spotify.cs, AudioService.cs
│  ├─ Discord.cs, DiscordUi.cs, Teams.cs, Notifications.cs, CallUi.cs
│  ├─ ClaudeTracker.cs, LocalApi.cs, Extensions.cs, HotkeyText.cs
│  ├─ Buero.cs, BueroTexte.cs, BueroModell.cs, BueroSeite.cs, BueroFensterwahl.cs, BueroKlappe.cs  Claude-Büro ohne Oberfläche: wer tut was, Texte, Größe der Seite, Fenster zum Chat, Auf- und Zuklappen
│  ├─ Zwischenablage.cs    leiht sich die Zwischenablage zum Einfügen und legt alles zurück (Text, Bild, Dateien)
│  ├─ Shelf.cs             Ablage (Liste, Bilder, Drag-Daten)
│  ├─ PhoneShare.cs, QrCode.cs  Freigabe im WLAN (10 Minuten), QR-Code ohne fremdes Paket
│  ├─ Weather.cs, CalendarService.cs, TodoService.cs, Gemini.cs, Obsidian.cs
│  ├─ AirPods.cs, AirPodsAap.cs, AirPodsModelle.cs, AirPodsVerbinden.cs, WairPods.cs  Akku, Kanal, Fähigkeiten je Modell, Zusammenspiel mit wair-pods
│  ├─ Modi.cs              Modi: was durchkommt, Zeitfenster, Auswahl, Übernahme (Regeln)
│  ├─ Logitech.cs, SystemInfo.cs
│  ├─ PowerInfo.cs        Restzeit, Akku-Zustand, Verlauf, Energiemodus
│  ├─ Downloads.cs, GameDownloads.cs
│  ├─ GitHub.cs, SystemMonitor.cs, Lyrics.cs, AppUpdate.cs, LastFm.cs, FileTools.cs, AppVolume.cs
│  ├─ ScreenOcr.cs, SystemTools.cs, Native.cs, LiquidGlass.cs
│  ├─ Kartenrand.cs, Drueberfahren.cs  Karte als Uhr und Ausfalten beim Drüberfahren (Regeln)
│  ├─ Layoutseiten.cs      Schriftgröße und freie Zeilen der Startseite in den Zelda-Layouts (Regeln)
│  ├─ Randlichter.cs      Licht am Rand: Stellen, Arten, wo Anfang und Ende gerade sind
│  ├─ Spielstile.cs, Spielwelten.cs  Zelda-Layouts, Welten und Kostüme (Tabellen und Regeln)
│  ├─ Stilfarben.cs       „Nur Farben“: dunkle Flächen aus den Farben der Welten, Regeln für Animationen und Kratzbaum
│  ├─ Takt.cs             Haupttakt im Leerlauf (langsamer, aber nie stehen bleiben)
│  └─ Settings.cs
├─ README.md, CHANGELOG.md, LICENSE, CLAUDE.md
├─ .github/               Mitmachen, Verhaltensregeln, Sicherheit, Vorlagen für Issues und Pull Requests, workflows/
└─ docs/                   SPEZIFIKATION.md, ERWEITERUNGEN.md (API und Erweiterungen), REGELN.md, FEATURE-ABGLEICH.md
   ├─ index.html           leitet weiter auf rundgang/ (GitHub Pages: Zweig main, Ordner /docs)
   ├─ rundgang/            Einführung zum Durchklicken: 14 Folien, ohne fremde Abrufe
   │                       Quellen in quelle/, neu bauen mit „node docs/rundgang/quelle/bau.mjs“
   │                       buero/: Bildstreifen des Pixel-Büros, 10 Bilder pro Sekunde untereinander
   └─ bilder/              README-Grafiken; einige GIFs sind auch als Beispiele in die EXE eingebaut (13.1)
                           icons/: Symbole für „Auf einen Blick“ (SVG), einfuehrung-starten.svg: Knopf zur Einführung
                           PNG: banner, player, grosser-player, claude, animationen, katzen, begleiter-wueste
                           GIF: uebersicht, seiten, wetter, teams, ereignisse, claude-fertig, licht-effekte,
                                lichtring, kopieren, claude-limits, logitech, notch, notch-ecke, laden,
                                laptop, clean-modus, design-pro, einfuehrung (nicht in der EXE, zu groß),
                                hinweise-gleichzeitig, hinweise-seitlich, katzen-kostueme (mit GifRecorder, siehe 13.1),
                                layout-botw, layout-totk, layout-tp, layout-welten, layout-seiten, layout-dark,
                                stil-katzen (nur README)
                           Neu aufgenommen am 19.12.2026: uebersicht, seiten, ereignisse, claude-fertig, kopieren,
                                lichtring, licht-effekte, laden, laptop, notch, notch-ecke, clean-modus, design-pro,
                                einfuehrung, player, grosser-player (Test-Instanz, Demo-Modus, Beispielsong)
                           (aufgenommen mit Skalierung 1,35, Demo-Modus, /test und nachgebauter Teams-API)
```

Der Ordner `Linux/` (eigenes Projekt, vom Windows-Projekt ausgeschlossen) ist in der [Linux-Spezifikation](../Linux/SPEZIFIKATION.md) beschrieben. Die Linux-Version übernimmt die Oberfläche dieses Projekts (Übertragung mit `Linux/tools/`) und bindet gemeinsame Dienste aus `Services/` direkt ein; Linux-Weichen darin stehen in `#if LINUX`. Nach Änderungen an Oberfläche oder Diensten deshalb auch das Linux-Projekt bauen.

Der Ordner `Mac/` (eigenes Projekt `DynamicIsland.Mac.csproj`, ebenfalls ausgeschlossen) baut die macOS-Version aus den Quellen der Linux-Version mit `LINUX` und `MACOS`. Ersetzt werden nur die Systemdienste (`Mac/Services/`: Objective-C-Brücke, CoreAudio, CoreGraphics, IOBluetooth, CoreBluetooth, Carbon-Tastenkürzel, Vision, Mitteilungsdatenbank); macOS-Abweichungen in gemeinsamen Dateien stehen in `#if MACOS`. Gebaut und signiert (ad hoc) wird auf einem Mac mit `Mac/build-mac.sh` oder im Workflow „macOS-App“ (`.github/workflows/mac-release.yml`, Tag `mac-v…`, von Hand ohne Tag nur als Artefakt). Beschreibung und Berechtigungen: [Mac/README.md](../Mac/README.md).

---

## 15. Bekannte Einschränkungen und offene Punkte

- Sparsam zeichnen: Akkubetrieb und echtes Wechseln oder Abstecken von Bildschirmen mit kleinem Fenster sind ungeprüft; nur unter Windows (Linux und macOS unverändert)
- AirPods: Geräuschkontrolle, „Verbinden“ und „Insel übernimmt“ sind nur mit erfundenen Daten geprüft, noch nicht mit echten AirPods
- Modi und die neuen AirPods-Funktionen gibt es nur unter Windows
- Windows-Mitteilungen brauchen die Freigabe von Windows; ohne sie kein App-Logo und keine Anruf-Knöpfe
- Eine Island pro Bildschirm nicht umgesetzt (eine Island, frei verschiebbar)
- WhatsApp-Antworten öffnen den Chat über die Suche – bei ähnlichen Namen evtl. falscher Treffer (Direkt-Senden abschaltbar)
- Flugmodus wird nur geschätzt (WLAN und Bluetooth gehen gleichzeitig aus); Windows meldet ihn Desktop-Apps nicht direkt
- Büro: welches Fenster zu welcher Claude-Sitzung gehört, wird über den Fenstertitel geschätzt; Erlaubnisse lassen sich nicht aus der Island erteilen (nur das Fenster nach vorn holen)
- Akku-/Energie-Mitteilungen von Windows werden über Absender (Windows, Einstellungen, System, Windows.SystemToast…) plus Wörter wie Akku/Energie/Battery erkannt (`IsPowerToast`) – ungewöhnlich benannte Meldungen können noch als Nachricht durchrutschen
- Energiemodus umschalten geht nur mit den Standard-Energiesparplänen; Akku-Zustand nur, wenn `powercfg` einen Akkubericht liefert
- Epic-Downloads ohne Prozent; Steam-Fortschritt teils sprunghaft
- WPF zeichnet Emojis einfarbig – Wetter nutzt deshalb eigene Vektor-Symbole
- Discord „Stream beenden“ hängt von der Beschriftung im Discord-Fenster ab (deutsch/englisch)
- Antworten-Knopf per App-Namensliste (Windows verrät nicht, ob eine Mitteilung eine Antwort-Funktion hat)
- Teams: Kopplung nur während einer Besprechung möglich; Teilnehmer und Sprecher liefert die Teams-API nicht
- Musikdienste nur am Namen erkannt; gesteuert wird über Windows-Medien (volle Anbindung mit Playlists nur bei Spotify)
- Browser-Tabs als Musikdienst nur erkennbar, wenn der Songtitel im Fenstertitel steht (aktiver Tab)
- Wetter-Tagesansicht für andere Tage nur in 2-Stunden-Schritten
- Nachrichten-Verlauf geht beim Beenden verloren (gewollt)
- WLAN-Name braucht die Standortfreigabe für Desktop-Apps (Windows 11); ohne sie nur „Online“
- Laptop-Lade-Animation, Pille am Rand, WLAN-Name und Notch-Modus bisher nur unter Windows (Linux und macOS noch nicht übertragen)
- Zelda-Layouts und Katzenkostüme zum Aussuchen gibt es nur unter Windows; Linux bekommt sie mit Absicht nicht
- Linux 2.8 ist gebaut und unter Windows gestartet, aber auf keinem echten Linux-Gerät geprüft ([Testliste](../Linux/TESTLISTE.md))
- Neu in 2.3 noch nicht mit echten Daten geprüft: Kamera (Spiegel), Teilen-Dialog, Schütteln beim echten Ziehen (erkannt am Mauszeiger), Last.fm-Anmeldung und Scrobbeln, „folgt der Stimme“, Live-Vorschau der App-Bubbles; Abstecken eines echten Bildschirms nur nachgestellt
- Neu in 2.10 nur nachgestellt geprüft: Ziehen zwischen den drei Ebenen (Tears of the Kingdom Pro) mit echter Maus, Tageslinie mit echtem Kalender, Schrein-Ende nach einem echten Claude-Chat, Kräfte an der Notch, „Akku voll“ am echten Gerät
- Was Linux aus den Versionen 2.3 bis 2.8 hat und was fehlt, steht im Anhang der [Linux-Spezifikation](../Linux/SPEZIFIKATION.md)
