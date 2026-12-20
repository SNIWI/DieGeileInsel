# Testliste für macOS

Zum Abhaken auf deinem Mac (Apple Silicon). Die macOS-Version ist unter Windows gebaut und hier zum ersten Mal auf echter Hardware. Klappt etwas nicht: kurz notieren, was passiert ist, und `~/Library/Application Support/die-geile-insel/protokoll.txt` mitschicken.

Für ausführliche Fehlerberichte die Insel aus dem Terminal starten (Meldungen erscheinen dann direkt):

```sh
INSEL_DUMP=1 "/Applications/Die Geile Insel.app/Contents/MacOS/die-geile-insel"
```

## 0. System notieren

| | |
|---|---|
| Mac-Modell und Chip (Apfel-Menü → Über diesen Mac) | |
| macOS-Version | |
| Notch vorhanden (ja / nein) | |
| Externer Monitor angeschlossen | |

## 1. Installation und Start

- [ ] zip aus dem Workflow-Artefakt bzw. Release entpackt, App in „Programme“ gezogen
- [ ] Rechtsklick → Öffnen startet die App (ohne Absturz)
- [ ] Pille erscheint oben in der Mitte, Hintergrund durchsichtig (kein schwarzes Rechteck)
- [ ] Pille liegt über der Menüleiste bzw. am Notch und bleibt beim Wechsel des Schreibtischs sichtbar
- [ ] Kein Symbol im Dock, aber ein Symbol in der Menüleiste (rechts oben)
- [ ] Ein zweiter Start öffnet keine zweite Insel
- [ ] „Beim Anmelden starten“ einschalten, ab- und anmelden: Insel startet

## 2. Bedienung und Oberfläche

- [ ] Antippen öffnet die Insel, nochmal antippen zeigt die Übersicht
- [ ] Gedrückthalten öffnet direkt die Übersicht
- [ ] Scrollen (Trackpad und Maus) und Symbolleiste wechseln die Seiten
- [ ] Klick neben die Pille geht an das Fenster darunter (Klick-Durchlass), auch in die Menüleiste
- [ ] Große Island offen, dann irgendwo daneben klicken (links oder rechts): Sie klappt sofort zu. Danach kommen Hinweise aus der Warteschlange weiter, und die Katzen wippen zur Musik (der Takt läuft). In ein Textfeld der Island tippen geht. Seit der Umstellung weg von user32 noch ungetestet.
- [ ] Rechtsklick öffnet das Menü, „Demos“ zeigen Hinweise
- [ ] Einstellungsfenster öffnet sich, alle Bereiche lassen sich anklicken, Texte lassen sich eintippen
- [ ] Schriften scharf (Retina), nichts abgeschnitten
- [ ] Neben einer Vollbild-App (z. B. Safari im Vollbild) bleibt die Insel sichtbar bzw. versteckt sich wie eingestellt

## 3. Berechtigungen

Einstellungen → Allgemein → „Berechtigungen (macOS)“: jeder „Öffnen“-Knopf führt zur richtigen Stelle der Systemeinstellungen.

- [ ] Bedienungshilfen
- [ ] Bildschirmaufnahme
- [ ] Festplattenvollzugriff
- [ ] Bluetooth (fragt macOS beim Einschalten der AirPods-Funktion auch selbst)
- [ ] Automation (fragt macOS beim ersten Spotify-/Musik-Zugriff)

## 4. Musik

- [ ] Spotify: Titel, Künstler, Cover, Fortschritt; Pause, Weiter, Zurück, Spulen
- [ ] Spotify: Zufall und Wiederholen
- [ ] Musik (Apple Music): Titel, Cover, Steuerung, Wiederholen in drei Stufen
- [ ] Mit `brew install media-control`: YouTube in Safari oder Chrome erscheint in der Insel
- [ ] Antippen des App-Namens holt die richtige App nach vorn
- [ ] Songtext: `curl "http://localhost:7843/test?event=lyrics"` zeigt den Beispielsong mit mitlaufender Zeile im Player; `&open=home` auf der Startseite (kleiner Player, Zeile darunter), `&off=1` beendet
- [ ] Songtext mit echtem Song (Spotify oder Musik): Zeile wechselt sauber im Takt; Schriftgröße Klein/Mittel/Groß in den Einstellungen
- [ ] Großer Player: Erweitern-Knopf oben rechts im Player öffnet ihn (etwa halbe Bildschirmbreite); `curl "http://localhost:7843/test?event=lyrics"` und danach `curl "http://localhost:7843/test?event=bigplayer"` zeigt den Beispielsong mit zwei Sängern (links, rechts, gemeinsam in der Mitte)
- [ ] Großer Player: Hintergrund ist das verschwommene Cover und bewegt sich langsam; Songtext rollt beim Zeilenwechsel weich, Mausrad blättert, Klick auf eine Zeile spult dorthin
- [ ] Großer Player: Reiter Als Nächstes, Playlists, Suche, Geräte (mit Spotify-Konto); ohne Konto „Mit Spotify verbinden“
- [ ] Großer Player schließt mit X, mit Esc und beim Klick in ein anderes Fenster; neue Hinweise erscheinen als kleine Pille oben im Player
- [ ] Katzen wippen zur Musik (nicken, Schwanz schwingt, Noten steigen auf) und schlafen dabei nicht ein

## 5. Ton, Helligkeit, Akku

- [ ] Lautstärketasten zeigen den Lautstärke-Hinweis der Insel
- [ ] Lautstärke-Regler der Insel ändert die Systemlautstärke, Stumm funktioniert
- [ ] Ausgabegerät wechseln (z. B. Lautsprecher ↔ AirPods)
- [ ] Helligkeitstasten zeigen den Helligkeits-Hinweis (MacBook)
- [ ] Akkustand und Laden stimmen (MacBook)
- [ ] Mikrofon-Punkt: z. B. FaceTime oder Sprachmemos öffnen → Punkt erscheint, Antippen zeigt die App
- [ ] Kamera-Punkt: Photo Booth öffnen → Punkt erscheint

## 6. Bluetooth und AirPods

- [ ] Bluetooth-Gerät verbinden/trennen zeigt einen Hinweis mit Akku
- [ ] AirPods-Funktion einschalten: Akku links/rechts/Case erscheint
- [ ] AirPods herausnehmen pausiert, wieder einsetzen spielt weiter
- [ ] Geräuschkontrolle: Status unter Einstellungen → AirPods notieren (verbunden oder „macOS nutzt den Kanal selbst“)
- [ ] Falls verbunden: ANC / Transparenz / Adaptiv schalten

## 7. Mitteilungen

- [ ] Ohne Festplattenvollzugriff: Status sagt „Festplattenvollzugriff fehlt“
- [ ] Mit Festplattenvollzugriff und Neustart der Insel: Nachricht (z. B. Nachrichten-App an dich selbst oder Erinnerung) erscheint als Hinweis
- [ ] App-Symbol im Hinweis stimmt

## 8. Werkzeuge

- [ ] Zwischenablage-Verlauf mit Control + Option + V, Einfügen eines alten Eintrags (braucht Bedienungshilfen)
- [ ] App-Umschalter zeigt offene Apps und holt sie nach vorn
- [ ] Text vom Bildschirm lesen: Bereich aufziehen, Text landet in der Zwischenablage
- [ ] Bildschirmfoto (Umschalt + Befehl + 4) zeigt die Vorschau; Ablage, Text lesen, Kopieren funktionieren
- [ ] Ablage: „Aus Zwischenablage“, „Datei wählen“, Kopieren
- [ ] Sprachmemo aufnehmen (macOS fragt nach dem Mikrofon) und abspielen
- [ ] Bildschirm sperren
- [ ] Downloads-Seite zeigt neue Downloads aus `~/Downloads`

## 9. Weitere Seiten

- [ ] Wetter, Weltuhr, Kalender, To Do, Notiz, Timer
- [ ] Gemini (mit eigenem Schlüssel)
- [ ] Claude Code: Pille beim Arbeiten, Fertig-Hinweis
- [ ] Discord: Sprach-Overlay in einem Sprachkanal
- [ ] Erweiterungen: Beispiel anlegen, einschalten, CPU-Pille erscheint
- [ ] Lokale API: `curl "http://localhost:7843/show?text=Hallo"` zeigt eine Pille

## Noch nicht übertragen (Version 2.3, nur Windows)

Diese Funktionen gibt es bisher nur unter Windows. Hier nichts testen – sie fehlen im Port noch:

- Lautstärke pro App (Seite „Ton“)
- Farbschemata für Animationen und Warte-Animationen (Leuchtrand, Polarlicht …)
- Countdown, Regenwarnung und „Aufs Handy“ (Version 2.5)
- Freier Farbwähler, Seite „Farbverläufe“ und Verläufe in der Island (Rand, Laden, Balken) (Version 2.5)
- Warteschlange „Als Nächstes“ im Spotify-Player
- Terminal-Seite
- Umwandeln (JPG, PNG, PDF, ZIP, Kleiner) und „In der Nähe teilen“ beim Ziehen
- Schüttel-Ablage
- Spiegel (Kamera)
- Mauszeiger-Effekte
- Teleprompter
- App-Profile
- App-Bubbles (Testfunktion)
- Ruhe-Player
- Last.fm-Scrobbling
