# Spezifikation – Die Geile Insel für Linux

- **Produkt:** Dynamic Island für den Linux-Desktop
- **Version:** 2.8.0 (noch nicht veröffentlicht, Download: 2.5.0)
- **Stand:** 25.12.2026
- **Vorbild:** [Windows-Spezifikation](../docs/SPEZIFIKATION.md). Diese Datei folgt derselben Gliederung (gleiche Kapitel und Nummern) und beschreibt nur, was unter Linux anders läuft.
- **Änderungen je Version:** [../CHANGELOG.md](../CHANGELOG.md)
- **Sprache der App:** Deutsch
- **Plattform:** Linux x64 und arm64. Läuft unter X11 und unter Wayland über XWayland.

Ab Version 2.0 ist die Linux-Version **deckungsgleich mit der Windows-Version**. Oberfläche, Seiten, Hinweise, Animationen und Einstellungen sind dieselben Quelldateien wie unter Windows: Sie werden mechanisch von WPF nach Avalonia übertragen (Ordner `Port/`). Nur der Zugriff auf das Betriebssystem ist für Linux neu geschrieben.

**Kennzeichnung je Abschnitt:**

| Zeichen | Bedeutung |
|---|---|
| **gleich** | gleicher Code und gleiches Verhalten wie unter Windows |
| **angepasst** | gleiche Oberfläche, aber ein anderer Weg zum System (Werkzeug oder Schnittstelle in Klammern) |
| **eingeschränkt** | unter Linux nur teilweise möglich; der Grund steht dabei |
| **nur Linux** | gibt es unter Windows nicht |

---

## 1. Überblick

**gleich**

Schwarze Pille oben in der Mitte des Bildschirms mit Federanimationen, Live-Aktivitäten, Hinweisen und der großen Island mit allen Seiten der Windows-Version (siehe [Windows 1](../SPEZIFIKATION.md#1-überblick)).

### Ziele

- **Gleiche App auf beiden Systemen:** Eine Änderung an der Windows-Oberfläche wird für Linux nur neu übertragen und nicht nachgebaut.
- **Unaufdringlich:** Das Fenster lässt Klicks außerhalb der sichtbaren Insel durch (X11-Eingabeform, Abschnitt 4.3).
- **Lokal:** keine eigene Cloud. Externe Dienste nur, wenn sie eingerichtet sind (Abschnitt 9.2).
- **Eine Datei:** eigenständiges Programm ohne installiertes .NET. Für den Systemzugriff nutzt die App Werkzeuge, die die meisten Distributionen mitbringen. Fehlt ein Werkzeug, fällt nur die zugehörige Funktion weg.

---

## 2. Technik

**angepasst**

| Bereich | Windows | Linux |
|---|---|---|
| Oberfläche | WPF (.NET 8) | Avalonia 11.3 (.NET 8) mit WPF-Brücke (`Core/`) |
| Sprache | C# 12 | C# 14: Erweiterungsmitglieder bilden WPF-Eigenschaften nach. **Zum Bauen ist das .NET SDK 10 oder neuer nötig**, Ziel bleibt `net8.0`. |
| Schrift | Segoe UI Variable | Inter (mitgeliefert) |
| Symbole | Segoe Fluent Icons | dieselben Codepunkte, als Vektorpfade gezeichnet (`Core/Glyphs.cs`, `GlyphView`) |
| Emoji | Segoe UI Emoji | Noto Color Emoji bzw. Twemoji (falls installiert) |
| Fenster | WS_EX_LAYERED, DWM | randloses, durchsichtiges Avalonia-Fenster, Eingabeform über XShape |
| Auslieferung | Setup und portable EXE | eigenständige Datei, `.tar.gz`, `.deb`, `.rpm`, PKGBUILD |

---

## 3. Architektur

**angepasst**

```
Windows-Quelle (WPF)            Linux (Avalonia)
─────────────────────           ───────────────────────────────────────────
IslandWindow.cs        ──┐
SetupWindow.cs           │  tools/wpf2ava.ps1    Port/IslandWindow.cs, Port/SetupWindow.cs,
Ui.cs                    ├─ tools/wpfpost.ps1 ─▶ Port/Ui.cs, Port/Activities/*, Port/Services/*
Activities/*.cs          │  (+ wenige Handgriffe)
Services/ClaudeTracker…──┘
Services/Settings, Weather,  ── direkt eingebunden (#if LINUX) ──▶ Shared/*
Spotify, Gemini, Discord, …
                                Core/      WPF-Brücke: Animationen, Ereignisse, Dialoge, Zwischenablage
                                Services/  Systemzugriff für Linux (gleiche Klassennamen wie unter Windows)
```

- **Übertragung:** `wpf2ava.ps1` ersetzt Namensräume, Typen, Sichtbarkeit, Ereignisse und Transformationen. `wpfpost.ps1` folgt als zweiter Lauf (Mausereignisse, Pfade, Zwischenablage, Dialoge). Beide sind wiederholbar. Was dann noch fehlt (Geometrien, Bildquellen, einzelne Animationen), ist in den Dateien unter `Port/` von Hand angepasst.
- **Gemeinsamer Code:** Einstellungen, Wetter, Kalender, Spotify, Gemini, To Do, Obsidian, Discord, Teams, AirPods-Auswertung, Logitech und die lokale API sind dieselbe Datei wie unter Windows. Linux-Weichen stehen in `#if LINUX`. Das Windows-Projekt baut unverändert.
- **WPF-Brücke (`Core/`):**
  - WPF-Animationen mit Easing und Federn (`WpfAnim.cs`, ein Takt pro Eigenschaft wie bei WPF)
  - `Visibility`, `LayoutTransform` (`PageWrap`), Maus-Erfassung und Vorschau-Ereignisse
  - eine synchrone Zwischenablage, Datei- und Meldungsdialoge
  - `RenderTransformOrigin` oben links wie bei WPF
- **Systemzugriff (`Services/`):** gleiche Klassen- und Methodennamen wie die Windows-Dienste, damit der übertragene Code ohne Änderung läuft (`WinCompat.cs` und eigene Dateien).

### 3.1 Hauptbausteine

**gleich**: `IslandWindow`, Aktivitäten, `SetupWindow` und `Ui` sind die übertragenen Windows-Dateien.

### 3.2 Anzeige-Auswahl (`Relayout`)

**gleich**

---

## 4. Darstellung

### 4.1 Zustände

**gleich**

### 4.2 Größe

**gleich**: Große Island, Breite, Skalierung und Seitenschrift wie unter Windows. Die Skalierung des Bildschirms kommt aus Avalonia (`RenderScaling`).

### 4.3 Mitte und Schatten

**angepasst**

- Schatten und Mitte wie unter Windows.
- Klicks gehen nur an sichtbare Flächen. Unter X11 setzt die Island alle 90 ms die Eingabeform des Fensters (XShape) auf die gezeichneten Flächen. Beim Ziehen gilt das ganze Fenster.
- Unter reinem Wayland ohne XWayland gibt es keine Eingabeform. Die Island läuft deshalb über XWayland (Avalonia-Standard).

---

## 5. Bedienung

### 5.1 Gesten

**gleich**: Tippen, Gedrückthalten, Wischen, Mausrad, Rechtsklick-Menü und Ziehen mit der rechten Maustaste. Die Mausposition kommt über X11 (`XQueryPointer`). Ohne X11 nutzt die Island die letzte Zeigerposition über ihren eigenen Fenstern.

**angepasst**: Klick neben die große Island und Maustasten ohne `user32`. Windows fragt die Tasten mit `GetAsyncKeyState` ab. Unter Linux und macOS gibt es diese Bibliothek nicht: Jeder Takt hätte eine `DllNotFoundException` geworfen, und alles danach im Takt (Warteschlange der Hinweise, Katzen-Musik, Seiten-Updates) wäre ausgefallen.

- Klick daneben: `Native.ButtonDown` fragt den globalen Tastenzustand ab, unter Linux über X11 (`XQueryPointer`), unter macOS über CoreGraphics (`CGEventSourceButtonState`). Ganz kurze Klicks unter 50 ms zwischen zwei Takten sieht diese Abfrage nicht.
- Ohne X11 (reines Wayland) ist der Zustand unbekannt (`Native.ButtonsKnown`). Dann klappt die große Island nach 6 s ohne Maus von selbst zu.
- Hängende Tasten (Pille gedrückt, Loslassen verpasst) setzen Avalonia-Ereignisse zurück: `PointerReleased` am Insel-Fenster und Verlust der Zeigererfassung. Wo der Zustand bekannt ist, prüft der Takt zusätzlich mit `Native.ButtonDown`.
- Fensterwechsel (`AiNative`: vorderes Fenster, nach vorn holen, nicht aktivieren) ruft `user32` nur auf, wenn der Port zum Testen unter Windows läuft. Unter Linux und macOS tut er nichts, und das Zurückspringen ins vorige Fenster nach dem Tippen oder Antworten entfällt.
- Auf echten Linux- und Mac-Geräten noch ungetestet (Testliste, Abschnitt 2).

### 5.2 Tastenkürzel (global)

**angepasst** (X11 `XGrabKey`)

- Gleiche Kürzel wie unter Windows: Insel, Zwischenablage-Verlauf (Strg + Alt + V) und die übrigen Kürzel aus den Einstellungen.
- Registriert in allen Varianten von Feststell- und Num-Taste.
- **eingeschränkt** unter Wayland: Die Kürzel kommen nur an, solange ein XWayland-Fenster den Fokus hat. Abhilfe: das Kürzel im Desktop selbst auf `die-geile-insel` legen. Die Island wertet dabei die lokale API aus (Abschnitt 9.1).

---

## 6. Ein- und Ausblenden

### 6.1 Auto-Ausblenden

**angepasst**: Vollbild-Erkennung über `xprop` (`_NET_WM_STATE_FULLSCREEN` des aktiven Fensters).

### 6.2 Mehrere Hinweise

**gleich**

---

## 7. Seiten der großen Island

### 7.1 Seiten

**gleich**: Übersicht, Player, Spotify, Wetter, Weltuhr, Kalender, To Do, Notiz, Gemini, Widgets, Ton, Helligkeit, Bluetooth, Downloads, Zwischenablage, Nachrichten, Apps, Kurzbefehle sowie Live-Seiten (Claude, Discord, Teams).

### 7.2 Schrift und Stil

**angepasst**: Inter statt Segoe UI Variable. Optische Größen (Small/Text/Display) gibt es bei Inter nicht, deshalb nutzen alle Größen dieselbe Schrift. Zeilenhöhen, die unter Windows kleiner als die Schrift sind, nutzen unter Linux die natürliche Zeilenhöhe.

### 7.3 Einheitliches Design

**gleich**

### 7.4 Navigation

**gleich**

---

## 8. Funktionen

### 8.1 Musik

**angepasst** (MPRIS über D-Bus)

- Titel, Cover, Fortschritt, Steuerung und Player-Wechsel kommen von jedem MPRIS-Player: Spotify, Browser, VLC, mpv und weitere.
- Die Akzentfarbe wird aus dem Cover berechnet, wie unter Windows.
- Spotify über die Web-API ist **gleich** (gemeinsamer Code).
- **Großer Player** (`Port/GrosserPlayer.cs`) ist **angepasst**: Aussehen, Songtext über die ganze Breite mit Sängern, Reiter und Hinweis-Pille wie unter Windows. Esc wirkt, weil sich die Insel beim Öffnen die Tastatur holt; statt eines Klicks irgendwo daneben schließt ihn der Wechsel in ein anderes Fenster (Linux und macOS haben keine systemweite Maus- und Tastenabfrage wie Windows).

### 8.2 Wetter

**gleich** (Open-Meteo). Den Standort ohne Stadt liefert GeoClue2 statt der Windows-Ortung. Die **Regenwarnung** (bis 30 Minuten vorher, Vorschau unter Wetter) ist gemeinsamer Code.

### 8.3 Kalender

**gleich** (ICS-Adressen, gemeinsamer Code)

### 8.4 Claude Code

**gleich** (auch das Claude-Büro als Seite in der Island, mit Festtags-Schmuck; das zusätzliche Fenster am Bildschirmrand gibt es nur unter Windows): Hooks, Pille, Limits und Fertig-Hinweis. Erkannt werden `~/.claude`, `claude` im Suchpfad und die Claude-App (`~/.config/Claude`).

### 8.5 Claude: Limits und Spracheingabe

**angepasst**: Limits sind gleich. Die Spracheingabe nutzt statt Win+H **nerd-dictation** (offline, schreibt ins aktive Fenster). Ein zweites Tippen beendet das Diktat. Ohne nerd-dictation zeigt die Island einen Hinweis.

### 8.6 Nachrichten, Antworten, Anrufe

**angepasst / eingeschränkt**

- **Mitteilungen:** Die Island liest `org.freedesktop.Notifications.Notify` auf dem Sitzungsbus mit (`busctl monitor`). Hinweis, Verlauf und App-Logo sind wie unter Windows.
- **Antworten:** Die Island holt die App nach vorn (`wmctrl`), fügt den Text ein und sendet ihn (`xdotool`). Unsichtbares Senden im Hintergrund geht nicht, weil die Windows-Bedienungshilfen (UI Automation) unter Linux fehlen.
- **Anrufe annehmen/ablehnen:** **eingeschränkt**. Der Hinweis erscheint, die Knöpfe öffnen die App. Fremde Fensterknöpfe kann die Island unter Linux nicht drücken.

### 8.7 Discord

**angepasst**: Discord-RPC über das lokale IPC-Socket (`$XDG_RUNTIME_DIR/discord-ipc-0`, auch Flatpak und Snap). Sprach-Overlay und Nachrichten sind gleich. „Übertragung beenden“ öffnet Discord, statt den Knopf im Fenster zu drücken.

### 8.7a Microsoft Teams

**eingeschränkt**: Der Code ist gleich (lokale Teams-API auf 127.0.0.1:8124). Unter Linux gibt es aber kein natives Teams, und die Web-Version bietet diese API nicht.

### 8.8 Geräte

**angepasst**

| Gerät | Linux-Weg |
|---|---|
| Bluetooth-Geräte, Akku | BlueZ über D-Bus (`busctl`, `GetManagedObjects`, `Battery1`), gleiche Entprellung wie unter Windows |
| Bluetooth ein/aus | BlueZ `Adapter1.Powered` |
| AirPods-Akku und Ohrerkennung | Apple-Herstellerdaten aus der BLE-Suche (`bluetoothctl`, `ManufacturerData` 76), gleiche Auswertung wie unter Windows |
| AirPods Geräuschkontrolle, Konversation, 1-%-Akku | **direkter AAP-Kanal über einen L2CAP-Socket (PSM 0x1001)**. Windows braucht dafür den WPods-Dienst, unter Linux reicht BlueZ. |
| Auto-Pause der AirPods | MPRIS Pause/Play, Tonausgabe über `pactl` |
| Logitech-Akku | `/sys/class/power_supply/hidpp_battery_*` (Kernel-Treiber hid-logitech-hidpp) |
| Laptop-Akku, Ladekabel | `/sys/class/power_supply` |
| USB-Speicher | Laufwerke und freier Speicher wie unter Windows |
| Lautstärke, Ausgabegerät, Mikrofon | `pactl` (PulseAudio oder PipeWire), Änderungen live über `pactl subscribe` |
| Helligkeit | `brightnessctl` (Laptop), `ddcutil` (externe Monitore) |
| Kamera und Mikrofon in Benutzung | `pactl` Aufnahmeströme und `/proc/*/fd` → `/dev/video*` |

### 8.9 Downloads

**angepasst**: Downloads-Ordner nach `xdg-user-dirs`. Spiele-Downloads lesen die Steam-Bibliotheken unter `~/.local/share/Steam` und `~/.var/app/com.valvesoftware.Steam`.

### 8.10 Werkzeuge

**angepasst**

| Werkzeug | Linux-Weg |
|---|---|
| Kurzbefehle und Links | `LinuxShell.Open`: übersetzt Windows-Ziele auf den Desktop. `ms-settings:` öffnet die passende Seite von GNOME, KDE, Cinnamon oder XFCE, `shell:Downloads` den Ordner, `calc.exe` den Rechner usw. Sonst `xdg-open`, `gtk-launch` oder direkt der Befehl. |
| Standard-Kurzbefehle | Dateien, Downloads, Screenshot, Rechner, Systemmonitor, Einstellungen |
| Im Ordner zeigen | `org.freedesktop.FileManager1.ShowItems`, sonst Ordner öffnen |
| Zwischenablage-Verlauf | Avalonia-Zwischenablage mit 0,8-s-Abfrage: Text, Bilder, Dateien |
| App-Umschalter | `wmctrl -lx`, Fenster nach vorn mit `wmctrl -ia` |
| Text vom Bildschirm lesen | Bildschirmfoto (`grim`, `gnome-screenshot`, `spectacle`, `scrot` oder `import`), Bereich wählen, **Tesseract** (`deu+eng`) |
| Sprachmemo | `pw-record`, sonst `parecord` oder `arecord` |
| Ansage | `spd-say`, sonst `espeak-ng` |
| PC sperren | `loginctl lock-session` |
| Timer, Stoppuhr, Fokus, Weltuhr, Notiz, To Do, Countdown | **gleich** |
| Terminal (Seite) | Shell des Systems: Linux `bash -lc`, macOS `zsh -lc`. Kein Wechsel PowerShell/cmd. |
| Teleprompter | gleich, aber **ohne** „folgt der Stimme“ (braucht den Mikrofonpegel über Windows-Audio) |
| Umwandeln (JPG, PNG, PDF, ZIP, Kleiner) | `Port/Services/FileToolsPort.cs` mit **SkiaSharp** (kommt mit Avalonia, kein Download). HEIC kann SkiaSharp nicht lesen. Unter Linux Dateien über „Datei wählen …“ (Werkzeuge), weil X11-Ziehen fehlt (8.18); unter macOS auch per Ziehen auf die Island. Statt „Teilen“ gibt es dort „Aufs Handy“. |
| Aufs Handy | **gleich** (QR-Code, kleiner Server im WLAN, 10 Minuten) |
| App-Profile | App vorne: macOS `lsappinfo`, Linux `xprop` (`_NET_ACTIVE_WINDOW`, `_NET_WM_PID`) – nur X11. Eigene Vorschläge mit App-Namen des Systems. |
| Ruhe-Player | Leerlaufzeit: macOS `ioreg` (`HIDIdleTime`), Linux XScreenSaver-Erweiterung (`libXss`) – nur X11. Eigenes Vollbild-Fenster wie unter Windows. |
| Last.fm | **gleich** (gemeinsamer Code) |
| Schüttel-Ablage, Mauszeiger-Effekte, App-Bubbles, Spiegel, „In der Nähe teilen“, Lautstärke pro App | **nicht verfügbar** (Abschnitt 15) |

### 8.11 KI-Anbieter

**gleich** (Gemini und weitere Anbieter, gemeinsamer Code)

### 8.12 Obsidian

**gleich**: Tresore werden aus `~/.config/obsidian/obsidian.json` erkannt oder selbst gewählt.

### 8.13 Katzen

**gleich**, auch die Wahl der Seite (links oder rechts) und die Verkleidung zu Jahreszeiten und Festen. **Kostüme zum Aussuchen** gibt es nur unter Windows. Eine Auswahl aus einer eingespielten Sicherung bleibt gespeichert, wird hier aber nicht gezeichnet.

### 8.14 Animationen

**angepasst**

- Licht-Effekte, Hüpfen, App-Animationen und Federn sind gleich.
- **Liquid Glass** (Shader-Glas der Windows-Version) gibt es nicht. Knöpfe und Regler zeigen dann die normale Fläche, wie unter Windows ohne Glas.
- „Animationen reduzieren“ folgt der Einstellung in der App (Linux meldet keinen einheitlichen Systemwert).
- **Farbschemata, freier Farbwähler und Farbverläufe** (Version 2.5) sind gleich: pro Ereignis ein Schema, Warte-Animationen, eigene Verläufe, Rand/Laden/Balken im Verlauf. Avalonia dreht Verläufe über `Brush.Transform` statt `RelativeTransform`.
- **Licht am Rand** (Version 2.8): Es verlischt von hinten nach vorne, auf einmal oder gar nicht, mit Art, Stärke, Tempo und zwei eigenen Farben, getrennt für Island und Kreise und je Anlass. Die fünf freien Lichter (Lichtstoß, Blütenfest, Windstoß, Sternschnuppe, Wellenschlag) zeichnet `Port/FreieLichter.cs` auf einer eigenen Fläche (`Lichtebene`). Die Lichter der Zelda-Layouts fehlen.
- **Hüpfen** in drei Stärken, **Clean-Stil** und „Alle Animationen abspielen“ (`Port/Vorfuehrung.cs`, ohne Notch und Laptop-Animationen).
- **Ringe:** mehrere Kreise mit Rangfolge, Hinweise im Kreis, Schlummern und eigenes Aussehen je Kreis („Wie die Island“, „Schwarz“ oder eigene Farben). Die Island bleibt dabei stehen (`Port/RingPlatz.cs`).
- **Drüberfahren:** Die kleine Island faltet sich etwas auf und zeigt Termin, Musik, Timer oder Claude (`Port/Drueberfahren.cs`, Daten in `Port/Angaben.cs`).
- **Jahreszeiten, Feste und eigene Tage:** angepasst. Unter Windows liegt die Deko in einem zweiten Fenster, hier als Ebene im großen durchsichtigen Fenster der Island (`Port/JahresEffekte.cs`). Klicks gehen hindurch.
- **Zelda-Layouts** samt Welten und runder Karte: **nicht verfügbar** (Abschnitt 15).
- Endlos-Animationen laufen mit höchstens 30 Bildern pro Sekunde, im Akkubetrieb mit 20 (`AnimationTimeline.MaxFps` in `Core/WpfAnim.cs`).

### 8.15 Hinweise

**gleich**

### 8.16 Position und Monitore

**angepasst**: Bildschirme kommen von Avalonia (`Screens.All`), Änderungen über `Screens.Changed`. Wechsel und Verschieben auf einen anderen Bildschirm funktionieren wie unter Windows. Die Wahl läuft über `PickMonitor`: gewählter Bildschirm (Name), sonst Hauptbildschirm, sonst der einzige – nie ein abgesteckter. Avalonia liefert keine feste Kennung wie Windows, darum zählt hier der Name.

### 8.17 Update-Hinweis

**nur Linux**: Die Island prüft höchstens alle 12 Stunden bei GitHub, ob es ein neueres Release mit dem Tag `linux-v…` gibt, und zeigt dann einen Hinweis. Antippen öffnet das Release. Abschaltbar unter Einstellungen → Allgemein → System.

### 8.18 Ablage

**angepasst**: Seite, Kachel, Speicher (`ablage.json`, Bilder in `ablage/`) und API `/shelf` wie unter Windows. Avalonia 11 kennt unter X11 kein Ziehen zwischen Programmen (XDND), deshalb:

- **Hinein:** Knopf „Aus Zwischenablage“ (Dateien, Bild oder Text), „Datei wählen …“, API `/shelf`, Knopf in der Bildschirmfoto-Vorschau
- **Heraus:** Kopieren-Knopf auf jeder Kachel und „Alle kopieren“ legen die Dateiliste bzw. den Text in die Zwischenablage, danach im Dateimanager oder in der App einfügen
- Antippen öffnet (Text: kopieren), × entfernt

### 8.19 Bildschirmfoto-Vorschau

**angepasst**: Die Island beobachtet `Bilder/Screenshots`, `Bilder/Bildschirmfotos` und im Bilder-Ordner selbst Dateien, die mit „Screenshot“ oder „Bildschirmfoto“ beginnen (GNOME, KDE Spectacle, Flameshot, scrot). Der Bilder-Ordner kommt aus `user-dirs.dirs`. Knöpfe: in die Ablage, Text lesen (Tesseract), kopieren. Antippen öffnet das Bild.

### 8.20 Erweiterungen

**angepasst**: Wie unter Windows (`Extensions.cs` ist gemeinsamer Code), Ordner `~/.config/die-geile-insel/Erweiterungen`. Dateitypen: `.sh` (`sh`), `.py` (`python3 -u`), `.js` (`node`), `.AppImage` und ausführbare Dateien. Das Beispiel ist ein Shell-Skript mit `curl` und `/proc/stat`.

### 8.21 Einführung

**angepasst**: beim ersten Start von selbst, sonst über Einstellungen → Allgemein (auch einzelne Kapitel) und das Halte-Menü. Das Kapitel „Hinweise und Animationen“ zeigt auch drei freie Lichter. Das Kapitel über die Zelda-Layouts fehlt.

---

## 9. Schnittstellen

### 9.1 Lokale API

**gleich**: `http://localhost:7843`, gleiche Endpunkte (auch `/state`, `/events`, `/shelf`), nur dieser PC; Aufrufe aus Webseiten werden abgelehnt. Beschreibung: [docs/ERWEITERUNGEN.md](../docs/ERWEITERUNGEN.md).

### 9.2 Externe Dienste

**gleich**: Open-Meteo, Spotify, Microsoft Graph (To Do), Discord, Gemini, GitHub (Update-Prüfung). Nur wenn eingerichtet bzw. eingeschaltet.

---

## 10. Einstellungen

**gleich**: Das Einstellungsfenster ist die übertragene Windows-Datei mit denselben Bereichen.

- **Speicherort:** `$XDG_CONFIG_HOME/die-geile-insel/einstellungen.json` (Standard `~/.config/die-geile-insel/`). Dort liegt auch das Protokoll.
- **Autostart:** „Beim Anmelden starten“ legt `~/.config/autostart/die-geile-insel.desktop` an.
- **Texte:** Hinweise auf Windows-Funktionen sind durch die Linux-Wege ersetzt (Systemeinstellungen, GeoClue, Tesseract, Sprachausgabe, LibrePods).

---

## 11. Datenschutz und Sicherheit

**angepasst**

- Schlüssel (Gemini, Spotify, Discord) werden mit AES-GCM verschlüsselt gespeichert. Der Schlüssel liegt in einer Datei, die nur das eigene Benutzerkonto lesen kann (`0600`). Unter Windows übernimmt das DPAPI.
- Mitteilungen werden nur im Arbeitsspeicher gehalten, wie unter Windows.
- Der AirPods-Kanal spricht nur mit gekoppelten Geräten des Benutzers.

---

## 12. Robustheit

**angepasst**

- Fehlt ein Werkzeug, liefert der Aufruf „nicht verfügbar“, und nur die Funktion fällt weg. Die App läuft weiter.
- Systemaufrufe laufen außerhalb der Oberfläche und mit Zeitlimit.
- Fehler landen im Protokoll im Einstellungsordner.
- Fehlersuche: Mit `INSEL_DUMP=1` schreibt die Island Ausnahmen nach `ausnahmen.txt`. Eine Datei `baum.jetzt` im Einstellungsordner löst einen Abzug des Element-Baums nach `baum.txt` aus.

---

## 13. Bauen und Veröffentlichen

**angepasst**

- **Voraussetzung:** .NET SDK 10 oder neuer (C# 14), Ziel `net8.0`.
- **Bauen unter Linux:** `./build-linux.sh [linux-x64|linux-arm64]` → `Fertig/die-geile-insel/`
- **Bauen unter Windows:** `Linux-bauen.bat`
- **Pakete:** `./packaging/build-packages.sh` erzeugt `.deb` und `.rpm`. `packaging/PKGBUILD` dient für Arch und das AUR.
- **GitHub:** Der Workflow `.github/workflows/linux-release.yml` baut bei einem Tag `linux-v…` beide Architekturen und hängt die Pakete an das Release.
- **Oberfläche neu übertragen:** nach Änderungen an der Windows-Oberfläche
  1. `pwsh tools/wpf2ava.ps1 -In <Windows-Datei> -Out Port/<Datei>`
  2. `pwsh tools/wpfpost.ps1` darüberlaufen lassen
  3. die Handgriffe im Diff prüfen

---

## 14. Projektstruktur

```
Linux/
├─ App.cs                 Start, Infobereich, Einzelinstanz, Demo-Modus (--demo)
├─ Ui.cs, WeatherIcon.cs  Linux-Ergänzungen der Ui-Hilfen (Symbole, Wetter-Symbole)
├─ Port/                  übertragene Windows-Oberfläche
│  ├─ IslandWindow.cs, SetupWindow.cs, Ui.cs und ihre Teile (Kreise, Hinweise, Buero, Jahreszeiten, Licht …)
│  ├─ OhneLayout.cs       Antworten auf das, was es nur unter Windows gibt (Notch, Layouts)
│  ├─ Lichtblatt.cs, FreieLichter.cs   Zeichenfläche und die fünf freien Lichter
│  ├─ Vorfuehrung.cs      alle Animationen, Test-Routen für Bilder (snap, setupsnap, tour, light, intro, peek)
│  ├─ MehrAngaben.cs      Drüberfahren bei Claude und Timer
│  ├─ Activities/         alle Aktivitäten und Seiten
│  └─ Services/           ClaudeTracker, Downloads, GameDownloads
├─ Core/                  WPF-Brücke: WpfAnim, WpfMembers, WpfCompat, WpfMisc, WpfDialogs, WpfDraw (eigene Zeichnungen), PageWrap, Glyphs
├─ Services/              Systemzugriff für Linux
│  ├─ WinCompat.cs        Native, Audio, Bluetooth, Fenster, Helligkeit, Hotkeys, Mitteilungen
│  ├─ LinuxShell.cs       Öffnen von Zielen, Einstellungsseiten, Spracheingabe
│  ├─ AirPodsLinux.cs     BLE-Suche, Pause/Play, Tonausgabe
│  ├─ AirPodsAapLinux.cs  AAP-Kanal über L2CAP
│  ├─ InputShape.cs       Klick-Durchlass (XShape)
│  ├─ ScreenOcr.cs        Bildschirmfoto, Bereichswahl, Tesseract
│  ├─ Akkuzeit.cs         Restzeit des Akkus aus /sys/class/power_supply
│  ├─ Zwischenablage.cs   Passwörter erkennen, Zwischenablage leihen und zurückgeben
│  ├─ Media.cs, Bus.cs, Desktop.cs, Platform.cs, LogitechLinux.cs, SiteLogo.cs, Updates.cs
├─ tools/                 wpf2ava.ps1, wpfpost.ps1 (Übertragung WPF → Avalonia)
├─ packaging/             .desktop, PKGBUILD, RPM-Spec, build-packages.sh
├─ install.sh             Installation ohne Paket nach ~/.local
└─ build-linux.sh, Linux-bauen.bat
```

Eingebunden aus dem Windows-Projekt (`Shared/`): `Settings`, `LocalApi`, `Gemini`, `Spotify`, `TodoService`, `Obsidian`, `Discord`, `Weather`, `CalendarService`, `Teams`, `AirPods`, `Logitech`.

---

## 15. Bekannte Einschränkungen und offene Punkte

- **Wayland:** Die Island läuft über XWayland. Globale Tastenkürzel und die Mausposition gelten dort nur eingeschränkt (Abschnitt 5).
- **Antworten im Hintergrund und Anrufknöpfe:** Unter Linux gibt es keine Schnittstelle, mit der die Island Knöpfe in fremden Fenstern drücken könnte.
- **Liquid Glass:** nicht umgesetzt (braucht einen eigenen Shader in Skia).
- **Teams:** nur mit einer Teams-Version, die die lokale API anbietet.
- **Nicht verfügbar:** Schüttel-Ablage (keine systemweite Mausabfrage beim Ziehen), Mauszeiger-Effekte (kein klickdurchlässiges Fenster über allem unter Wayland/macOS), App-Bubbles (keine Live-Bilder fremder Fenster), Spiegel (Kamera-Schnittstelle), „In der Nähe teilen“ (Windows-Dialog), Lautstärke pro App (Windows-Audiositzungen), Teleprompter „folgt der Stimme“.
- **Zelda-Layouts und Kostüme zum Aussuchen:** bewusst nicht übertragen. Figuren und Welten gehören Nintendo und anderen, deshalb kommen hier nur eigene Zeichnungen hinein.
- **Notch, Laptop-Animationen, gestapelte Hinweise unter der Island, Büro am Bildschirmrand:** nur unter Windows.
- **Version 2.8 nur unter Windows gestartet:** Der Port baut mit 0 Fehlern und lief zum Testen auf einem Windows-Rechner (Seiten, Einstellungen, Büro, Ringe, Lichter, Winter, 150 zufällige Befehle ohne Absturz). Auf einem echten Linux-Gerät ist 2.8 noch ungeprüft, ebenso die Neuheiten aus 2.5. Was zu prüfen ist, steht in der [Testliste](TESTLISTE.md).
- **Getestet:** Die Oberfläche ist im Demo-Modus geprüft. Systemfunktionen wie BlueZ, XShape, Hotkeys und der AAP-Kanal sind nach Spezifikation umgesetzt, aber noch nicht auf allen Desktops (GNOME, KDE, XFCE, Cinnamon) erprobt. Rückmeldungen bitte als GitHub-Issue.

---

## Anhang: Abgleich mit der Windows-Version

| Bereich | Stand |
|---|---|
| Insel, Gesten, Seiten, Hinweise, Animationen | gleich |
| Einstellungsfenster | gleich |
| Musik | angepasst (MPRIS) |
| Spotify, Wetter, Kalender, To Do, Notiz, Gemini, Obsidian, Katzen, Weltuhr, Timer | gleich |
| Mitteilungen | angepasst (D-Bus) |
| Antworten | angepasst (wmctrl/xdotool); im Hintergrund nicht möglich |
| Anrufe annehmen | eingeschränkt |
| Discord | angepasst (IPC-Socket) |
| Teams | eingeschränkt |
| Bluetooth, Logitech, Akku, USB | angepasst (BlueZ, sysfs) |
| AirPods inkl. Geräuschkontrolle | angepasst (BLE + L2CAP, ohne Zusatzdienst) |
| Ton, Helligkeit | angepasst (pactl, brightnessctl, ddcutil) |
| Zwischenablage, Apps, Kurzbefehle, Downloads | angepasst |
| Text vom Bildschirm lesen | angepasst (Tesseract) |
| Claude Code | gleich; Spracheingabe angepasst (nerd-dictation) |
| Liquid Glass | fehlt |
| Update-Hinweis | nur Linux |
| Ablage | angepasst (Zwischenablage und Dateiauswahl statt Ziehen) |
| Bildschirmfoto-Vorschau | angepasst (Screenshot-Ordner) |
| Erweiterungen, lokale API | gleich (eigene Dateitypen) |
| Einführung, Farbschemata, Farbwähler, Farbverläufe | gleich (2.5, ungeprüft) |
| Countdown, Regenwarnung, Aufs Handy, Last.fm | gleich (2.5, ungeprüft) |
| Terminal, Teleprompter, Umwandeln | angepasst (2.5, ungeprüft) |
| App-Profile, Ruhe-Player | angepasst, Linux nur X11 (2.5, ungeprüft) |
| Ringe und Rangfolge, Hinweise im Kreis, Schlummern, Aussehen der Kreise | gleich (2.8, auf Linux ungeprüft) |
| Claude-Büro als Seite, Freie Tage, Einstellungen sichern | gleich (2.8, auf Linux ungeprüft) |
| Jahreszeiten, Feste, eigene Tage | angepasst: Ebene statt zweitem Fenster (2.8, auf Linux ungeprüft) |
| Licht am Rand, freie Lichter, Hüpfen, Drüberfahren | gleich (2.8, auf Linux ungeprüft) |
| Zelda-Layouts, Kostüme zum Aussuchen | fehlt mit Absicht |
| Schüttel-Ablage, Mauszeiger-Effekte, Bubbles, Spiegel, Lautstärke pro App | nicht verfügbar |
