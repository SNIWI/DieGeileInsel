# Regeln beim Bau der Geilen Insel

Diese Regeln stammen aus den Vorgaben des Nutzers im Lauf der Sitzungen und aus den Konventionen, die das Projekt schon hatte.

## 1. Zusammenarbeit

1. Immer auf Deutsch antworten. Das gilt für Antworten, Texte in der Oberfläche, Commit-Nachrichten und die Doku.
2. Committen, mergen, pushen und veröffentlichen nur auf Ansage. Gearbeitet wird auf einem eigenen Branch (z. B. `version-2.3.0`), am Ende wird nachgefragt.
3. Keine Passwörter eingeben, keine Anmeldungen für den Nutzer. Braucht eine Seite eine Anmeldung (GitHub, Spotify …), meldet er sich selbst an.
4. Downloads nur nach Rückfrage, mit Datei, Quelle und Größe. Beispiel: Das .NET 10 SDK wurde nach einem „Nein“ nicht geladen.
5. Die laufende Island nie beenden. Die Release-Instanz auf Port 7843 bleibt unangetastet. Beendet werden nur Debug-Prozesse aus `bin\Debug\`.
6. Vorschau vor Design-Änderungen, wenn danach gefragt wird: erst Bilder oder Mockups zeigen, dann umbauen.
7. Neue Features erst planen, dann bauen. Mit `/grill-me` Entscheidung für Entscheidung durchgehen, in Runden mit nummerierten Fragen und Empfehlung. Gebaut wird erst nach „leg los“.
8. Ehrlich berichten. Was nicht getestet ist oder nicht kompiliert wurde, klar sagen, z. B. „macOS-Port ungeprüft, erste Fehler zeigt erst der Workflow“.

## 2. Privatsphäre

1. Keine Aufnahmen mit echten Daten veröffentlichen. GIFs und Screenshots mit echtem Musiktitel, Nachrichten oder Konten bleiben lokal. Beispiel: `gh-ci.gif` mit echtem Song ist gesperrt.
2. Vor Doku-Aufnahmen den Demo-Modus nutzen (`demo?on=1`) und das Bild prüfen, denn der Modus blendet echte Medien nicht zuverlässig aus.
3. Keine persönlichen Daten an fremde Dienste schicken. Der User-Agent ist nur „DieGeileInsel“, ohne E-Mail oder Namen.
4. Tokens werden verschlüsselt gespeichert: unter Windows mit DPAPI, unter Linux und macOS mit AES-GCM und einem Schlüssel in `.schluessel`. In `einstellungen.json` steht nie ein Token im Klartext.
5. Was die Island nicht braucht, holt sie nicht. Kein Adminrecht, keine Treiber, GitHub nur lesend.
6. Testbilder nur vom Fenster der Island (`snap`, `islandsnap`, `setupsnap`), nie Bildschirmfotos (`CopyFromScreen`). Ein Bildschirmfoto zeigt sonst fremde Fenster mit echten Inhalten.

## 3. Testen

1. Immer mit der Test-Instanz testen, nie mit der laufenden Island:

   ```
   INSEL_INSTANZ=test
   INSEL_DATEN=…\scratchpad\insel-test
   INSEL_API_PORT=7899
   bin\Debug\net8.0-windows10.0.19041.0\DynamicIsland.exe
   ```

2. Vor jedem Build die Debug-Instanz beenden, sonst ist die EXE gesperrt:
   `Get-Process DynamicIsland | Where-Object { $_.Path -like '*\bin\Debug\*' } | Stop-Process`
3. Build: `dotnet build DynamicIsland.csproj -c Debug -nologo -v q`. Ziel ist „0 Fehler“ nach jeder Änderung.
4. Mit Bildern prüfen, nicht raten:
   - Auslösen über die Test-Routen (`test?event=github&page=1`, `system`, `focus`, `update`, `ghalert` …).
   - Bild machen mit `test?event=snap&path=…`, dann ansehen.
5. Zeitfenster beachten: Eine per API geöffnete Seite klappt nach etwa 3 s ohne Maus zu, deshalb nach 1,5–2 s fotografieren.
6. Jede neue Funktion bekommt eine Test-Route, damit sie sich ohne echte Daten (Token, Nachricht, Update) vorführen lässt. In den Einstellungen sind das die Knöpfe „Vorschau“.
7. Migrationen nur mit erfundenen Werten in der Test-Instanz testen, danach aufräumen (so lief der DPAPI-Test mit `test-refresh-123`).
8. Nach dem Testen `fehler.log` prüfen, ob neue Fehler dazugekommen sind.
9. Erststart mit leerem Datenordner testen (`INSEL_DATEN` auf einen neuen Ordner), wenn sich etwas am ersten Start ändert, z. B. die Einführung.
10. Teile ohne Oberfläche in `Tests/Pruefung` prüfen (`Skripte\Pruefen.bat`), ohne fremde Pakete. Neue Berechnungen dort ergänzen.
11. Bildschirme mit der Test-Route nachstellen: `test?event=monitor&mode=lost|gone|back|to`, Lage unter `/monitor` prüfen. Echtes Abstecken trotzdem als „ungeprüft“ melden, bis es jemand gemacht hat.

## 4. Dateien bearbeiten

1. Zeilenenden erhalten. Viele Dateien (IslandWindow.cs, SetupWindow.cs, Panels.cs, alle Port-Dateien) haben CRLF. Mehrzeilige perl-Ersetzungen brauchen deshalb `\r\n`.
2. Kein Python vorhanden, also das Edit-Werkzeug oder perl verwenden.
3. Jede Skript-Ersetzung nachprüfen, mit grep oder Trefferzählung („ok / FEHLER: 2 Treffer“). Eine Ersetzung muss genau einmal greifen, sonst wird nichts geändert.
4. Vor großen Skript-Eingriffen eine Sicherung anlegen. Beim Port-Hook-Skript hat das gerettet: `$1` war zu früh ausgewertet worden, die Sicherung wurde zurückgespielt und das Skript neu geschrieben.
5. Lange Daten nie abtippen, sondern kopieren. Pfaddaten wie das GitHub-Logo werden aus der Quelldatei übernommen und per `diff` als identisch geprüft.
6. Symbol-Kürzel können umgeschrieben werden: Nach dem Speichern steht statt `"\uE73E"` manchmal das Zeichen selbst in der Datei. Ersetzungen an solchen Zeilen deshalb mit Muster (`Ui.Glyph("[^"]*", 26`) statt wörtlich.

## 5. Aufbau des Codes

1. Alles ist eine Activity mit `BuildCompact` (Pille), `BuildExpanded` (groß), `BuildMinimal` (Kreis), `Update` und `OnTap`.
2. Kurze Hinweise laufen über `Alert(id, sekunden, setup)` mit einer `GenericActivity`, nie als eigenes Fenster.
3. Hinweis-IDs bestimmen die Kategorie und folgen einem Präfix-Schema (`gh-…` → github, `bt-…` → device, `clip` → copy). Die Kategorie steuert Reihenfolge (`AlertPriority`), Hinweisstapel und Fokus-Filter.
4. Eine neue Seite immer an allen Stellen eintragen:
   - `PanelKeys`, `PageKeys` (mit Bedingung, z. B. „GitHub nur mit Token“)
   - `PageKeyOf`, `OpenPage`
   - `PageColor`, `PageGlyph`, `PageTitle`, Seiten-Symbol
   - `IsPanel`
   - Kachel in `DashTiles`
   - Einstellungsseite: Eintrag in der `Page`-Liste und `case` in `FillPage`
   - Test-Route
5. Große Features in eigene Dateien als `partial class`: `Arbeit.cs` für IslandWindow, `SetupArbeit.cs` für SetupWindow. In den Riesendateien landen nur kurze Haken.
6. Dienste ohne Oberfläche (GitHub.cs, SystemMonitor.cs) enthalten keinen WPF-Code, damit Windows, Linux und macOS sie gemeinsam nutzen können.
7. UI-Updates aus Hintergrund-Threads gehen immer über den Dispatcher.
8. Werkzeug-Seiten über die Tabelle `ToolPages` in `Werkzeuge.cs` anlegen (Schlüssel, Titel, Symbol, Farbe, Öffnen); die Haken in IslandWindow lesen sie von dort.
9. Bildschirm nur über `PickMonitor` wählen: erst feste Kennung (`MonitorId`), dann Name, dann Hauptbildschirm, dann der einzige. Die Nummer „DISPLAY2“ allein reicht nie, Windows vergibt sie nach dem Abstecken neu.
10. Ordnung im Projekt: Fenster und ihre `partial`-Teile in `Fenster/`, Effekte und Zusatzfenster in `Effekte/`, Vorführungen in `Tests/`, `.bat`-Dateien in `Skripte/`, Doku in `docs/`, Bilder in `docs/bilder/`. Im Hauptordner bleiben nur `Program.cs`, `Ui.cs`, die `.csproj`, README, CHANGELOG, LICENSE und CLAUDE.md.

## 6. Einstellungen

1. Neue Felder bekommen einen sinnvollen Standardwert. Dazu kommt in `Load` ein Null-Schutz für Listen (`GitHubAlerts`, `FocusHold`), damit alte Einstellungsdateien nicht abstürzen.
2. Migrationen laufen über Versionszähler, z. B. `PagesVersion 11` fügt „github“ nach der Übersicht ein. Nutzerentscheidungen werden dabei nicht überschrieben.
3. Alte Klartext-Tokens werden automatisch übernommen:
   - Die alte Eigenschaft liest nur (`JsonPropertyName("SpotifyAccessToken")`, `WhenWritingNull`).
   - Gespeichert wird nur noch `…Enc`.
   - Entschlüsselt wird mit Zwischenspeicher pro Slot, damit nicht bei jedem Zugriff gerechnet wird.
4. Jedes neue Feld in `Services/Sicherung.cs` einteilen: in einen Bereich (`Groups`) oder nach `Never`, wenn es Zugänge, Namen, Orte, Verläufe oder nur diesen PC betrifft. `Skripte\Pruefen.bat` meldet vergessene Felder.
5. Plattform-Konflikte mit `#if` lösen. Beispiel: Die Linux/macOS-Settings haben schon `UpdateCheck`, also sind die Windows-Update-Felder `#if !LINUX`.

## 7. Design

1. Apple-Stil:
   - schwarze Insel, runde Pillen, Ring-Anzeigen
   - Banner mit App-Symbol, Titel und Untertitel
   - gruppierte Karten in den Einstellungen mit Schaltern und Segmenten
2. Einheitliche leere Seiten über `Ui.EmptyState`: graues Symbol, kurzer Text, optionaler kleiner Knopf.
3. Farben mit Bedeutung: Grün für ok, Rot für Fehler oder Konflikt, Orange für Warnung oder Änderungen. Jede Seite hat ihre eigene Farbe (Fokus Indigo, System Teal, CI Amber).
4. Kurze deutsche Texte in der Oberfläche, ohne Fachchinesisch, mit Erklärung im Footer der Einstellungsseite.
5. Nicht nerven:
   - Flutbremse (GitHub: höchstens 1 Hinweis pro Thread alle 5 Minuten, Kommentare gebündelt)
   - Timer-Ende und Akku unter 10 % kommen in jedem Modus durch. Anrufe, Claude-Anfragen und CI-Ergebnis auch, außer der Modus hält sie ausdrücklich zurück (Film: auch Anrufe)
   - Vieles ist standardmäßig nur auf der Seite statt als Hinweis
6. Bewegungen nur aus `Fenster/Bewegung.cs` nehmen (Größe, Überblenden, Hereingleiten, Zoom, Licht, Hüpfen), damit Island und Kreise gleich aussehen. Keine eigenen Zeiten oder Kurven. Erscheinen und Verschwinden laufen auf demselben Weg, jede Bewegung lässt sich mittendrin umkehren. Die Regeln stehen als Tabelle in der SPEZIFIKATION, 8.14.
7. Sparsam abfragen: GitHub jede Minute nur, solange ein Lauf aktiv ist, sonst alle 5 Minuten. Detailmessungen (GPU, Datenträger) laufen nur, solange die Seite offen war.

## 8. macOS / Linux

1. Gemeinsamer Avalonia-Code liegt in `Linux\Port\`. macOS kompiliert ihn mit `LINUX;MACOS`. Was dort landet, bekommt Linux automatisch mit.
2. Erst mechanisch übertragen, dann von Hand nacharbeiten: `Linux\tools\wpf2ava.ps1` und danach `wpfpost.ps1`. Bekannte Stolperstellen:
   - `Ui.Glyph` liefert `GlyphView` statt `TextBlock`.
   - Runde Ecken schneidet man per `Border.ClipToBounds` statt mit `RectangleGeometry`.
   - Es gibt kein echtes `PasswordBox`, nur eine Nachbildung.
3. Jedes neue Segoe-Symbol braucht einen Vektor-Ersatz in `Linux\Core\Glyphs.cs`, sonst bleibt es unter Linux und macOS leer.
4. Plattformeigene Ziele mit `#if MACOS / LINUX`, z. B. Aktivitätsanzeige, gnome-system-monitor oder Task-Manager.
5. Ehrlich markieren, was ungeprüft ist. Ohne .NET 10 SDK kompiliert der Port hier nicht.

## 9. Releases

1. Tags pro Plattform: `v…` (Windows), `mac-v…`, `linux-v…`. Der Update-Hinweis jeder Plattform sucht nur nach seinem eigenen Präfix.
2. Windows-Assets: `DynamicIsland.exe` (eigenständig, ohne .NET lauffähig) und `SHA256SUMS.txt`.
3. Die Workflows hängen die Dateien ans Release an. Fehlt das Release noch, warten sie bis zu 15 Minuten und legen es sonst selbst an (Lehre aus dem gescheiterten v2.2.0-Lauf).
4. Selbst-Update nur für echte Releases, nie für selbst gebaute Versionen aus `bin\` oder `obj\`. Die neue EXE wird geprüft (MZ-Kopf, Größe, Prüfsumme aus `SHA256SUMS.txt`) und die alte zwei Wochen als `.alt` aufgehoben.
5. Vor jedem Release:
   - Version in der `.csproj` setzen.
   - `CHANGELOG.md`, `docs/SPEZIFIKATION.md` und `README.md` aktualisieren.
   - Lizenz prüfen (MIT, „Copyright (c) 2026 SNIWI“).
   - Dann den Nutzer fragen.
