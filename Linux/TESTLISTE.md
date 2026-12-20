# Testliste für Linux 2.0.0

Zum Abhaken auf **Bazzite** (KDE oder GNOME, Desktop-Modus) und **Ubuntu** (GNOME). Jeden Punkt einmal pro System prüfen. Klappt etwas nicht: kurz notieren, was passiert ist, und `~/.config/die-geile-insel/protokoll.txt` mitschicken.

Für ausführliche Fehlerberichte die Insel einmal so starten:

```sh
INSEL_DUMP=1 die-geile-insel
```

Das schreibt zusätzlich `ausnahmen.txt` in denselben Ordner.

## 0. System notieren

| | Bazzite | Ubuntu |
|---|---|---|
| Version (`cat /etc/os-release`) | | |
| Desktop (GNOME / KDE) und Version | | |
| Sitzung (`echo $XDG_SESSION_TYPE`: x11 / wayland) | | |
| Installiert über (.rpm / .deb / Archiv) | | |

## 1. Installation und Start

**Ubuntu:**

```sh
sudo apt install ./die-geile-insel_2.0.0_amd64.deb
sudo apt install wmctrl xdotool brightnessctl tesseract-ocr tesseract-ocr-deu espeak-ng
```

**Bazzite:** das Archiv nehmen, damit nichts am System geändert wird:

```sh
tar xzf die-geile-insel-linux-x64.tar.gz && cd die-geile-insel && sh install.sh
```

Alternativ das Paket: `rpm-ostree install ./die-geile-insel-2.0.0-1.x86_64.rpm`, danach neu starten.

- [ ] Eintrag „Die Geile Insel“ im Anwendungsmenü vorhanden
- [ ] Start über das Menü und über `die-geile-insel` im Terminal
- [ ] Pille erscheint oben in der Mitte, Hintergrund durchsichtig (kein schwarzes Rechteck)
- [ ] Ein zweiter Start öffnet keine zweite Insel
- [ ] Symbol im Infobereich (GNOME: nur mit Erweiterung „AppIndicator“)
- [ ] Einstellungen → Allgemein → System → „Beim Anmelden starten“, abmelden und wieder anmelden: Insel startet

## 2. Bedienung und Oberfläche

- [ ] Antippen öffnet die Insel, nochmal antippen zeigt die Übersicht
- [ ] Gedrückthalten öffnet direkt die Übersicht
- [ ] Mausrad und Symbolleiste wechseln die Seiten
- [ ] Animationen flüssig, nichts ruckelt oder flackert
- [ ] Klick neben die Pille geht an das Fenster darunter (Klick-Durchlass)
- [ ] Große Island offen, dann irgendwo daneben klicken (links oder rechts): Sie klappt sofort zu. Danach kommen Hinweise aus der Warteschlange weiter, und die Katzen wippen zur Musik (der Takt läuft). In ein Textfeld der Island tippen geht. Unter reinem Wayland ohne XWayland klappt sie stattdessen nach 6 s zu. Seit der Umstellung weg von user32 noch ungetestet.
- [ ] Rechtsklick öffnet das dunkle Menü, „Demos“ zeigen Hinweise
- [ ] Einstellungsfenster öffnet sich, alle Bereiche lassen sich anklicken, Suche funktioniert
- [ ] Insel verdeckt die obere Leiste nicht (sonst: mit rechter Maustaste tiefer ziehen)
- [ ] Schriften sehen sauber aus, kein Text abgeschnitten

## 3. Musik

Mit Spotify, Firefox (YouTube) und einem lokalen Player (VLC oder mpv) prüfen.

- [ ] Titel, Interpret und Cover erscheinen; Akzentfarbe passt zum Cover
- [ ] Play/Pause, Weiter, Zurück und Spulen funktionieren
- [ ] Hinweis beim Songwechsel
- [ ] Wechsel zwischen zwei gleichzeitig laufenden Playern
- [ ] Spotify-Seite nach Anmeldung (Einstellungen → Spotify)
- [ ] Songtext: `curl "http://localhost:7843/test?event=lyrics"` zeigt den Beispielsong mit mitlaufender Zeile im Player; `&open=home` auf der Startseite (kleiner Player, Zeile darunter), `&off=1` beendet
- [ ] Songtext mit echtem Song: Zeile wechselt sauber im Takt; Schriftgröße Klein/Mittel/Groß in den Einstellungen
- [ ] Großer Player: Erweitern-Knopf oben rechts im Player öffnet ihn (etwa halbe Bildschirmbreite); `curl "http://localhost:7843/test?event=lyrics"` und danach `curl "http://localhost:7843/test?event=bigplayer"` zeigt den Beispielsong mit zwei Sängern (links, rechts, gemeinsam in der Mitte)
- [ ] Großer Player: Hintergrund ist das verschwommene Cover und bewegt sich langsam; Songtext rollt beim Zeilenwechsel weich, Mausrad blättert, Klick auf eine Zeile spult dorthin
- [ ] Großer Player: Reiter Als Nächstes, Playlists, Suche, Geräte (mit Spotify-Konto); ohne Konto „Mit Spotify verbinden“
- [ ] Großer Player schließt mit X, mit Esc und beim Klick in ein anderes Fenster; neue Hinweise erscheinen als kleine Pille oben im Player
- [ ] Katzen wippen zur Musik (nicken, Schwanz schwingt, Noten steigen auf) und schlafen dabei nicht ein

## 4. Mitteilungen

Testmitteilung: `notify-send "Test" "Hallo von der Insel"`

- [ ] Mitteilung erscheint als Hinweis in der Insel mit App-Logo
- [ ] Erscheint im Verlauf (Rechtsklick → Nachrichten)
- [ ] Antworten aus der Insel bei einer Chat-App (z. B. Discord, Telegram): Text kommt im richtigen Chat an
- [ ] Doppelte Anzeige durch den Desktop: lässt sich dort abschalten

## 5. Bluetooth und AirPods

- [ ] Gekoppeltes Gerät verbinden: Hinweis mit Akkustand
- [ ] Bluetooth-Seite zeigt die Geräte mit Akku
- [ ] AirPods: Akku links, rechts und Case
- [ ] AirPods: Ohr herausnehmen pausiert die Musik, wieder einsetzen spielt weiter
- [ ] AirPods: Geräuschkontrolle ANC, Transparenz, Adaptiv und Konversation umschalten
- [ ] Läuft LibrePods: „LibrePods schließen & übernehmen“ funktioniert
- [ ] Logitech-Maus oder -Tastatur: Akku wird angezeigt

## 6. Ton, Helligkeit, Akku, USB

- [ ] Lautstärke-Seite: Regler ändert die Lautstärke, Ausgabegerät wechseln, Mikrofon stumm
- [ ] Helligkeit: Laptop-Bildschirm; externer Monitor (braucht `ddcutil` und meist Rechte für `/dev/i2c-*`)
- [ ] Ladekabel ein und aus: Hinweis mit Akkustand (Laptop / Steam Deck)
- [ ] USB-Stick einstecken: Hinweis mit freiem Speicher

## 7. Werkzeuge und Kurzbefehle

- [ ] Zwischenablage-Verlauf mit `Strg + Alt + V`, Eintrag einfügen
- [ ] App-Umschalter zeigt offene Fenster und wechselt dorthin
- [ ] Kurzbefehle: Dateien, Downloads, Screenshot, Rechner, Systemmonitor, Einstellungen öffnen das passende Programm
- [ ] Systemlinks aus den Einstellungen (z. B. Bluetooth, Ton) öffnen die Einstellungen des Desktops
- [ ] Downloads-Seite zeigt neue Dateien; „Im Ordner zeigen“ öffnet den Dateimanager
- [ ] Gemini → Text vom Bildschirm lesen (Tesseract)
- [ ] Sprachmemo aufnehmen und abspielen
- [ ] Bildschirm sperren

## 8. Weitere Seiten

- [ ] Wetter mit Standort (GeoClue) oder eingetragener Stadt
- [ ] Weltuhr, Kalender (iCal-Adresse), To Do, Notiz, Timer
- [ ] Claude Code: Pille während einer Sitzung, Hinweis „fertig“
- [ ] Discord: Sprach-Overlay in einem Sprachkanal (auch Flatpak)
- [ ] Steam-Downloads erscheinen bei Downloads (Bazzite)
- [ ] Update-Hinweis lässt sich unter Einstellungen → Allgemein → System abschalten

## 9. Wayland (nur wenn die Sitzung `wayland` ist)

- [ ] Insel liegt über anderen Fenstern und bleibt oben
- [ ] Klick-Durchlass funktioniert
- [ ] Globale Tastenkürzel: notieren, wann sie ankommen und wann nicht

## Ergebnis

| Bereich | Bazzite | Ubuntu | Anmerkung |
|---|---|---|---|
| 1. Installation und Start | | | |
| 2. Bedienung | | | |
| 3. Musik | | | |
| 4. Mitteilungen | | | |
| 5. Bluetooth und AirPods | | | |
| 6. Ton, Helligkeit, Akku, USB | | | |
| 7. Werkzeuge | | | |
| 8. Weitere Seiten | | | |
| 9. Wayland | | | |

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
