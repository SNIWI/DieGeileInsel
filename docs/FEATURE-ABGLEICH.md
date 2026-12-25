# Feature-Abgleich: Die Geile Insel gegen typische Smart-Island-Funktionen

Stand: 14.12.2026, Branch `version-2.3.0`, Windows-Version. Geprüft im Code und in der SPEZIFIKATION, nicht jede Funktion am laufenden Programm. Am 24.12.2026 nachgetragen, nur für 2.8 (noch nicht veröffentlicht): Mini-Begleiter, Themes und Licht am Rand.

✅ vorhanden · 🟡 teilweise · ❌ fehlt

## 1. Medien & Audio

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Universal-Player-Steuerung | ✅ | Alle Windows-Mediensitzungen und Spotify-API: Play/Pause, Weiter/Zurück, Spulleiste, Zufall, Wiederholen. Über 20 Dienste werden erkannt (Apple Music, YouTube, TIDAL, Deezer, VLC …), auch Browser-Tabs mit Seitenlogo. |
| Live-Songtexte | 🟡 | Synchronisierte Zeilen über LRCLIB in Pille, Player und Startseite, mit Animation beim Wechsel. **Fehlt:** Karaoke Wort für Wort. |
| Audio-Visualizer | ✅ | Balken in Pille, Kreis und großem Player, bewegt nach dem echten Pegel. |
| Warteschlange (Up Next) | ❌ | – |
| Sperrbildschirm-Player | ❌ | Die Übersicht ist nur im Sperrbildschirm-Stil gestaltet. Auf den echten Windows-Sperrbildschirm kommt die Insel nicht. |
| Lautstärke pro App | ❌ | Die Ton-Seite regelt nur die Gesamtlautstärke und das Mikrofon. |
| Last.fm-Scrobbling | ❌ | – |

## 2. Dateien & Teilen

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Drag-and-Drop-Ablage | ✅ | Seite „Ablage“ mit bis zu 40 Dateien, Ordnern, Bildern und Texten. Hinein- und wieder Herausziehen, Bildschirmfotos landen direkt dort. |
| Ablage durch Schütteln („Jiggle“) | ❌ | – |
| AirDrop | ❌ | Nur als Animations-Beispiel (Demo). |
| Handy-Sync / Beam | ❌ | – |
| Sofort-Cloud-Link | ❌ | – |
| Datei-Konverter / ZIP | ❌ | – |
| Hintergrund-Entferner | ❌ | – |
| *(eigenes Extra)* | ✅ | Text, Links und Dateien auf die Insel ziehen → direkt in den Obsidian-Vault. |

## 3. Zwischenablage, Notizen & Text

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Zwischenablage-Verlauf | ✅ | 25 Einträge mit Text und Bildern, nur im Arbeitsspeicher, `Strg + Alt + V`. |
| Anpinnen & Passwortschutz | 🟡 | Was wie ein Passwort aussieht, wird verdeckt angezeigt, aber trotzdem gespeichert. **Fehlt:** Einträge anpinnen; Kopien aus Passwort-Managern ganz ignorieren. |
| Schnell-Notizblock | ✅ | Seite „Notiz“, speichert beim Tippen. Kein Handy-Sync. |
| Webcam-Teleprompter | ❌ | – |
| Sprache zu Text | 🟡 | Diktieren für Claude (Windows-Spracheingabe), Sprachmemos. **Fehlt:** eigene Aufnahme, die Text in beliebige Apps einfügt. |
| *(eigenes Extra)* | ✅ | Texterkennung vom Bildschirm (OCR, `Strg + Alt + T`) und KI-Chat mit 7 Anbietern. |

## 4. System-Anzeigen & Hardware

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Ersatz für Systemanzeigen | 🟡 | Eigene Anzeigen für Lautstärke, Feststelltaste und Helligkeit (DDC/CI). Die Windows-Anzeige wird nicht ausgeblendet. **Fehlt:** Tastaturbeleuchtung. |
| Bluetooth-Pop-ups mit Akku | ✅ | Akku-Ring beim Verbinden, AirPods mit Case-Pop-up, Logitech-Mäuse und -Tastaturen direkt über HID++, USB-Sticks mit freiem Speicher. |
| Laden & Akku | ✅ | Lade-Animationen, „Akku voll“, Warnung bei schwachem und kritischem Akku, Restzeit, Akku-Zustand, 12-Stunden-Verlauf, Energiemodus. |
| Live-Systemwerte | 🟡 | Seite „System“: CPU, GPU, RAM, Datenträger, Netz rauf/runter, Laufzeit. **Fehlt:** Temperaturen, weil die Insel bewusst ohne Adminrechte läuft. |
| Kamera-/Mikro-Hinweis | ✅ | Punkte zeigen, wenn Kamera oder Mikrofon benutzt werden; antippen zeigt die Apps. |
| Bildschirmfoto & Aufnahme | 🟡 | Nach einem Bildschirmfoto erscheint eine Vorschau zum Herausziehen, Ablegen oder Text lesen. **Fehlt:** Bildschirmfoto oder Aufnahme aus der Insel starten, Aufnahme-Timer (nur als Demo). |

## 5. Produktivität, Zeit & Organisation

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Kalender | ✅ | Google, Outlook und iCloud über iCal, Countdown, „Beitreten“-Knopf bei Online-Meetings, Erinnerung mit Sprachausgabe. |
| Aufgaben | ✅ | Microsoft To Do: Aufgaben abhaken und anlegen (`Strg + Alt + N`). |
| Fokus- & Pomodoro-Timer | ✅ | Pomodoro 25/5/15 mit Ring um die Pille; Fokus-Modus mit Hinweis-Filter (neu in 2.3.0). |
| Stoppuhr & mehrere Timer | ✅ | Stoppuhr mit Runden. Laut Code laufen mehrere Timer parallel, jeder als eigene Aktivität. |
| Weltuhr & Wetter | 🟡 | Weltuhr mit bis zu 6 Städten; Wetter mit 7 Tagen, Stunden und Regenwahrscheinlichkeit. **Fehlt:** Wetterwarnungen. |

## 6. Benachrichtigungen & Kommunikation

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Benachrichtigungen aus der Insel | ✅ | Windows-Mitteilungen erscheinen als Banner in der Insel, mit 5 Designs und Hinweisstapel. |
| Direkt antworten | ✅ | Antworten-Knopf für WhatsApp, Discord, Teams, Telegram, Signal, Slack …; senden auf Wunsch ohne Fenster nach vorn. |
| Anrufe steuern | ✅ | Annehmen und Ablehnen (WhatsApp, Teams, Discord, Telegram, Signal). Stummschalten in Discord- und Teams-Gesprächen, auch mit `Strg + Alt + M`. |
| Live-Aktivitäten | 🟡 | Downloads aus dem Browser, Steam und Epic; Claude-Sitzungen; GitHub-CI-Läufe; Timer. **Fehlt:** Uploads, Render-Fortschritt, Lieferdienste (nur Demo). |
| App-Bubbles für minimierte Fenster | ❌ | – |

## 7. Entwickler, KI & Power-User

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| KI-Coding-Agenten überwachen | 🟡 | Claude Code über Hooks: Status pro Sitzung, Laufzeit, „fertig“-Meldung, Pixel-Büro mit allen Chats und Subagents als Seite in der Insel. Bei einer Erlaubnis-Anfrage holt die Insel das richtige Fenster nach vorn. **Fehlt:** Freigabe per Klick in der Insel; Codex und MCP-Server. |
| KI-Token- & API-Monitor | 🟡 | Claude-Limits (Pro/Max) mit Warnung bei 80 und 95 %. **Fehlt:** Guthaben bei OpenRouter und anderen Anbietern. |
| Mini-Terminal | ❌ | – |
| Profile je nach aktiver App | ❌ | – |
| Automationen & Launcher | 🟡 | Kurzbefehle, App-Wechsler, frei belegbare Tastenkürzel, lokale API. **Fehlt:** Anbindung an Raycast oder Power Toys Run. |
| Plugins / Erweiterungen | 🟡 | Erweiterungen-Ordner (PowerShell, Python, JS, EXE) steuern die Insel über die API; eigene Begleiter-Pakete. **Fehlt:** ein Store zum Nachladen. |
| *(eigenes Extra)* | ✅ | GitHub: CI-Läufe, Pull Requests und Hinweise (neu in 2.3.0). |

## 8. Kamera, Design & Bedienung

| Funktion | Stand | Was die Insel hat |
|---|---|---|
| Webcam-Spiegel | ❌ | – |
| Mini-Begleiter | ✅ | Bis zu 4 Katzen (9 Rassen, Kratzbaum, Laune, wippen zur Musik) oder eigene Pixel-Begleiter. Dazu 30 Kostüme aus 23 Spielen, pro Katze wählbar. |
| Mauszeiger-Effekte | ❌ | Die Maus am oberen Rand holt nur die versteckte Insel hervor, ohne Effekt. |
| Themes | 🟡 | Design Standard oder Pro, Notch-Modus, Animationsstil Standard oder Clean, Liquid Glass für die Bedienelemente. Drei Zelda-Layouts (Breath of the Wild, Tears of the Kingdom, Twilight Princess) bauen die ganze Insel um, mit 16 Welten und Dark Mode (ab 2.8). **Fehlt:** Milchglas oder Liquid Glass für die ganze Insel. |
| Mehrere Monitore & Vollbild | 🟡 | Bildschirm frei wählbar, folgt auf Wunsch einem neuen Monitor, blendet sich bei Vollbild aus. **Fehlt:** die Insel auf mehreren Bildschirmen gleichzeitig. |
| Gesten | ✅ | Tippen, Halten, Herunterziehen (Gummiband), Wischen mit Schwung, Mausrad, Rechtsklick-Menü, Kacheln per Halten umsortieren. |

## Zusammenfassung

- **Vorhanden (✅):** 17
- **Teilweise (🟡):** 14
- **Fehlt (❌):** 16

### Fehlt ganz

| Bereich | Funktionen |
|---|---|
| Medien | Warteschlange, Lautstärke pro App, Last.fm, Sperrbildschirm-Player |
| Dateien | Schüttel-Ablage, Handy-Beam, Cloud-Link, Konverter/ZIP, Hintergrund-Entferner, AirDrop |
| Text | Teleprompter |
| Kommunikation | App-Bubbles |
| Entwickler | Mini-Terminal, App-Profile |
| Design | Webcam-Spiegel, Mauszeiger-Effekte |

### Was die Insel zusätzlich hat (in der Liste nicht enthalten)

- **Agenten:** Claude-Büro in Pixel-Art als Seite in der Insel, zu Festtagen geschmückt
- **Dienste:** Discord- und Teams-Seiten, Obsidian-Eingang, GitHub-CI
- **Geräte:** Akku von Logitech-Geräten ohne Zusatzsoftware, AirPods-Funktionen
- **Laptop:** Lade-Animationen, Laptop-Hinweise (Energiemodus, Flugmodus, Bildschirm, WLAN-Name)
- **Aussehen:** Zelda-Layouts für die ganze Insel mit eigenen Animationen (ab 2.8)
- **Bedienung:** Hinweisstapel mit Prioritäten, frei kombinierbare Licht-Effekte pro Ereignis, Licht am Rand mit eigener Art, eigenen Farben und eigenem Tempo (ab 2.8), lokale API mit Test-Routen
