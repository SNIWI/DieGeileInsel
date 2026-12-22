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

## Neu in 2.5 (bisher ungeprüft)

Alles hier ist nur gebaut, noch nie auf einem echten Gerät gestartet worden. Die Vorschau-Knöpfe in den Einstellungen zeigen jede Funktion mit erfundenen Daten.

- [ ] Erster Start mit leerem Datenordner: die große Einführung läuft von selbst, Katzen erst im Finale
- [ ] Einführung über Einstellungen → Allgemein und über das Halte-Menü; einzelnes Kapitel abspielen; Antippen springt weiter, „Überspringen“ beendet
- [ ] Bildschirm abstecken, auf dem die Insel sitzt: sie wandert auf den Hauptbildschirm bzw. den einzigen übrigen
- [ ] Einstellungen → Animationen: pro Ereignis „Farben“ wählen; Abschnitt „Warten“ (KI, Claude, Download) mit Vorschau
- [ ] Farbpunkt antippen öffnet den freien Farbwähler (Farbfeld, Regenbogen, Hex-Feld, zuletzt benutzt)
- [ ] Seite „Farbverläufe“: eigenen Verlauf anlegen, Vorlage übernehmen; Rand, Laden und Balken im Verlauf
- [ ] Werkzeuge → Terminal: Befehl ausführen (zsh), `cd`, Strg+C bricht ab
- [ ] Werkzeuge → Teleprompter: Text läuft, +/− ändert das Tempo („folgt der Stimme“ gibt es hier nicht)
- [ ] Werkzeuge → Countdown: Eintrag anlegen, Ring neben der Insel, Lichtring am Tag selbst (Vorschau)
- [ ] Wetter → Regenwarnung (Vorschau: Regen, Gewitter)
- [ ] Datei auf die Insel ziehen → „Umwandeln“: JPG, PNG, PDF, ZIP, Kleiner; Ergebnis neben dem Original und in der Ablage
- [ ] „Aufs Handy“: QR-Code mit dem Handy im selben WLAN scannen, Datei lädt; Firewall-Nachfrage notieren
- [ ] App-Profile: App 3 s vorne → Antippen öffnet die Startseite des Profils (App-Namen wie „Safari“, „Code“, „Terminal“)
- [ ] Ruhe-Player: Musik an, Mac 1 min nicht anfassen (Einstellung „1 min“) → großes Cover und Uhr; Maus bewegen blendet ihn aus
- [ ] Last.fm: eigenen API-Schlüssel eintragen, im Browser anmelden, ein Titel wird gescrobbelt

## Nicht verfügbar

Diese Funktionen gibt es nur unter Windows. Hier nichts testen:

- Schüttel-Ablage – braucht die systemweite Mausabfrage beim Ziehen, die es hier nicht gibt
- Mauszeiger-Effekte – brauchen ein klickdurchlässiges Fenster über allem, das macOS so nicht erlaubt
- App-Bubbles – brauchen Live-Bilder fremder Fenster (Windows-DWM)
- Spiegel (Kamera) – braucht die Windows-Kamera-Schnittstelle
- „In der Nähe teilen“ – ist ein Windows-Dialog; stattdessen gibt es „Aufs Handy“
- Lautstärke pro App – braucht die Windows-Audiositzungen
- Teleprompter „folgt der Stimme“ – braucht den Mikrofonpegel über Windows-Audio

## Noch nicht übertragen

- Mehrere Ringe und einstellbare Rangfolge samt Kapitel in der Einführung (bisher ein Ring, feste Reihenfolge)
- Jahreszeiten, Feiertage, eigene Tage und Kostüme der Katzen
- Hinweise im Kreis und das ruhigere Einfahren der Kreise
- Hinweise schlummern samt Seite „Hinweise“, Einstellungen sichern und laden, Freie Tage
- Warteschlange „Als Nächstes“ im kleinen Spotify-Player (im großen Player gibt es sie)
- Claude-Büro (das Kapitel „Claude Code“ der Einführung zeigt dort einen Hinweis)
