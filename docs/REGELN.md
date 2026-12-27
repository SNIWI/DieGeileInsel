# Regeln für die Arbeit an der Geilen Insel

Diese Regeln gelten beim Bauen, Testen und Veröffentlichen der Geilen Insel. Sie fassen die Vorgaben des Projekts und die bisherigen Konventionen zusammen.

---

## 1. Zusammenarbeit

1. **Immer auf Deutsch.** Das gilt für Antworten, Texte in der Oberfläche, Commit-Nachrichten und die Doku.
2. **Committen, mergen, pushen und veröffentlichen nur auf Ansage.** Gearbeitet wird auf einem eigenen Branch (z. B. `version-2.3.0`); am Ende wird nachgefragt.
3. **Keine Passwörter eingeben, keine Anmeldungen für andere.** Wenn eine Seite eine Anmeldung braucht (GitHub, Spotify …), meldet sich der Besitzer selbst an.
4. **Downloads nur nach Rückfrage**, mit Angabe von Datei, Quelle und Größe.
5. **Die laufende Island nie beenden.** Die Release-Instanz auf Port 7843 bleibt unangetastet. Beendet werden nur Debug-Prozesse aus `bin\Debug\`.
6. **Vorschau vor Design-Änderungen**, wenn danach gefragt wird: erst Bilder oder Mockups zeigen, dann umbauen.
7. **Neue Features erst planen, dann bauen.** Mit `/grill-me` geht man Entscheidung für Entscheidung durch, in Runden mit nummerierten Fragen und einer Empfehlung. Gebaut wird erst nach dem „leg los“.
8. **Ehrlich berichten.** Was nicht getestet ist oder nicht kompiliert wurde, wird klar gesagt.

## 2. Privatsphäre

1. **Keine Aufnahmen mit echten persönlichen Daten veröffentlichen.** GIFs und Screenshots, auf denen ein echter Musiktitel, echte Nachrichten oder Konten zu sehen sind, bleiben lokal.
2. **Vor Doku-Aufnahmen den Demo-Modus nutzen** (`demo?on=1`) und das Bild prüfen, denn der Modus blendet echte Medien nicht zuverlässig aus.
3. **Keine persönlichen Daten an fremde Dienste schicken.** Der User-Agent ist nur „DieGeileInsel“, ohne E-Mail oder Namen.
4. **Tokens werden verschlüsselt gespeichert.** Unter Windows mit DPAPI, unter Linux und macOS mit AES-GCM und einem Schlüssel in `.schluessel`. In `einstellungen.json` steht nie ein Token im Klartext.
5. **Was die Island nicht braucht, holt sie nicht.** Kein Adminrecht, keine Treiber, GitHub nur lesend.
6. **Testbilder nur vom Fenster der Island** (`snap`, `islandsnap`, `setupsnap`), nie Bildschirmfotos (`CopyFromScreen`). Ein Bildschirmfoto zeigt sonst fremde Fenster mit echten Inhalten.

## 3. Testen

1. **Immer mit der Test-Instanz testen, nie mit der eigenen Island:**
   ```
   INSEL_INSTANZ=test
   INSEL_DATEN=<eigener Test-Ordner>
   INSEL_API_PORT=7899
   bin\Debug\net8.0-windows10.0.19041.0\DynamicIsland.exe
   ```
2. **Vor jedem Build die Debug-Instanz beenden**, sonst ist die EXE gesperrt:
   ```powershell
   Get-Process DynamicIsland | Where-Object { $_.Path -like '*\bin\Debug\*' } | Stop-Process -Force
   ```
3. **Build:** `dotnet build DynamicIsland.csproj -c Debug -nologo -v q`. Ziel ist „0 Fehler“ nach jeder Änderung.
4. **Mit Bildern prüfen, nicht raten:**
   - Auslösen über die Test-Routen (`test?event=github&page=1`, `system`, `focus`, `update`, `ghalert` …).
   - Bild machen mit `test?event=snap&path=…`, dann ansehen.
5. **Zeitfenster beachten:** Eine per API geöffnete Seite klappt nach etwa 3 s ohne Maus zu, deshalb nach 1,5–2 s fotografieren.
6. **Jede neue Funktion bekommt eine Test-Route.** So lässt sie sich ohne echte Daten (Token, Nachricht, Update) vorführen. In den Einstellungen sind das die Knöpfe „Vorschau“.
7. **Migrationen nur mit erfundenen Werten in der Test-Instanz testen**, danach aufräumen.
8. **Nach dem Testen `fehler.log` prüfen**, ob neue Fehler dazugekommen sind.
9. **Erststart mit leerem Datenordner testen** (`INSEL_DATEN` auf einen neuen Ordner), wenn sich etwas am ersten Start ändert, z. B. die Einführung.
10. **Bildschirme mit der Test-Route nachstellen:** `test?event=monitor&mode=lost|gone|back|to`, Lage unter `/monitor` prüfen. Echtes Abstecken trotzdem als „ungeprüft“ melden, bis es jemand gemacht hat.

## 4. Dateien bearbeiten

1. **Zeilenenden erhalten.** Viele Dateien (IslandWindow.cs, SetupWindow.cs, Panels.cs, alle Port-Dateien) haben CRLF. Mehrzeilige Ersetzungen per Skript brauchen deshalb `\r\n`.
2. **Jede Skript-Ersetzung nachprüfen,** entweder mit grep oder mit Trefferzählung. Eine Ersetzung muss genau einmal greifen, sonst wird nichts geändert.
3. **Vor großen Skript-Eingriffen eine Sicherung anlegen** und das Ergebnis per `git diff --stat` prüfen. Mehr gelöschte als erwartete Zeilen heißt: zurückspielen.
4. **Lange Daten nie abtippen, sondern kopieren.** Pfaddaten wie Logos werden aus der Quelldatei übernommen und dann per `diff` als identisch geprüft.
5. **Symbol-Kürzel können umgeschrieben werden.** Nach dem Speichern steht statt `"\uE73E"` manchmal das Zeichen selbst in der Datei. Ersetzungen an solchen Zeilen deshalb mit Muster (`Ui.Glyph("[^"]*", 26`) statt wörtlich.

## 5. Aufbau des Codes

1. **Alles ist eine Activity.** Jede hat `BuildCompact` (Pille), `BuildExpanded` (groß), `BuildMinimal` (Kreis), `Update` und `OnTap`.
2. **Kurze Hinweise laufen über `Alert(id, sekunden, setup)`** mit einer `GenericActivity`, nie als eigenes Fenster.
3. **Hinweis-IDs bestimmen die Kategorie.** Sie folgen einem Präfix-Schema (`gh-…` → github, `bt-…` → device, `clip` → copy). Die Kategorie steuert Reihenfolge (`AlertPriority`), Hinweisstapel und Fokus-Filter.
4. **Eine neue Seite immer an allen Stellen eintragen:**
   - `PanelKeys`, `PageKeys` (mit Bedingung, z. B. „GitHub nur mit Token“)
   - `PageKeyOf`, `OpenPage`
   - `PageColor`, `PageGlyph`, `PageTitle`, Seiten-Symbol
   - `IsPanel`
   - Kachel in `DashTiles`
   - Einstellungsseite: Eintrag in der `Page`-Liste und `case` in `FillPage`
   - Test-Route
   - dasselbe im Avalonia-Port (`Linux\Port\`)
5. **Große Features in eigene Dateien als `partial class`:** z. B. `Arbeit.cs` für IslandWindow, `SetupArbeit.cs` für SetupWindow. In den großen Dateien landen nur kurze Haken.
6. **Dienste ohne Oberfläche** (z. B. `Services\GitHub.cs`, `Services\SystemMonitor.cs`) enthalten keinen WPF-Code. So können Windows, Linux und macOS sie gemeinsam nutzen.
7. **UI-Updates aus Hintergrund-Threads** gehen immer über den Dispatcher.
8. **Werkzeug-Seiten über die Tabelle `ToolPages`** in `Werkzeuge.cs` anlegen (Schlüssel, Titel, Symbol, Farbe, Öffnen); die Haken in IslandWindow lesen sie von dort.
9. **Bildschirm nur über `PickMonitor` wählen:** erst feste Kennung (`MonitorId`), dann Name, dann Hauptbildschirm, dann der einzige. Die Nummer „DISPLAY2“ allein reicht nie, Windows vergibt sie nach dem Abstecken neu.
10. **Ordnung im Projekt:** Fenster und ihre `partial`-Teile in `Fenster/`, Effekte und Zusatzfenster in `Effekte/`, Vorführungen in `Tests/`, `.bat`-Dateien in `Skripte/`, Doku in `docs/`, Bilder in `docs/bilder/`. Im Hauptordner bleiben nur `Program.cs`, `Ui.cs`, die `.csproj`, README, CHANGELOG, LICENSE und CLAUDE.md.

## 6. Einstellungen

1. **Neue Felder bekommen einen sinnvollen Standardwert.** Dazu kommt in `Load` ein Null-Schutz für Listen, damit alte Einstellungsdateien nicht abstürzen.
2. **Migrationen laufen über Versionszähler**, z. B. `PagesVersion`. Entscheidungen des Nutzers werden dabei nicht überschrieben.
3. **Alte Klartext-Tokens werden automatisch übernommen:**
   - Die alte Eigenschaft liest nur (`JsonPropertyName("…")`, `JsonIgnoreCondition.WhenWritingNull`).
   - Gespeichert wird nur noch `…Enc`.
   - Entschlüsselt wird mit Zwischenspeicher pro Slot, damit nicht bei jedem Zugriff gerechnet wird.
4. **Plattform-Konflikte mit `#if` lösen.** Beispiel: Die Linux/macOS-Settings haben schon `UpdateCheck`, also sind die Windows-Update-Felder `#if !LINUX`.

## 7. Design

1. **Apple-Stil:**
   - schwarze Insel, runde Pillen, Ring-Anzeigen
   - Banner mit App-Symbol, Titel und Untertitel
   - gruppierte Karten in den Einstellungen mit Schaltern und Segmenten
2. **Einheitliche leere Seiten** über `Ui.EmptyState`: graues Symbol, kurzer Text, optionaler kleiner Knopf.
3. **Farben mit Bedeutung:** Grün für ok, Rot für Fehler oder Konflikt, Orange für Warnung oder Änderungen. Jede Seite hat ihre eigene Farbe (Fokus Indigo, System Teal, CI Amber).
4. **Kurze deutsche Texte** in der Oberfläche, ohne Fachchinesisch, mit Erklärung im Footer der Einstellungsseite.
5. **Nicht nerven:**
   - Flutbremse (z. B. GitHub: höchstens 1 Hinweis pro Thread alle 5 Minuten, Kommentare gebündelt)
   - Timer-Ende und Akku unter 10 % kommen in jedem Modus durch. Anrufe, Claude-Anfragen und CI-Ergebnis auch, außer der Modus hält sie ausdrücklich zurück (Film: auch Anrufe)
   - Vieles ist standardmäßig nur auf der Seite statt als Hinweis
6. **Bewegungen nur aus `Fenster/Bewegung.cs`:** Island und Kreise teilen sich Größe, Überblenden, Hereingleiten, Zoom, Licht und Hüpfen. Keine eigenen Zeiten oder Kurven; Erscheinen und Verschwinden auf demselben Weg, jede Bewegung lässt sich mittendrin umkehren (Tabelle in der SPEZIFIKATION, 8.14).
7. **Sparsam abfragen:** GitHub jede Minute nur, solange ein Lauf aktiv ist, sonst alle 5 Minuten. Detailmessungen (GPU, Datenträger) laufen nur, solange die Seite offen war.

## 8. macOS / Linux

1. **Gemeinsamer Avalonia-Code** liegt in `Linux\Port\`. macOS kompiliert ihn mit `LINUX;MACOS`. Was dort landet, bekommt Linux automatisch mit.
2. **Erst mechanisch übertragen, dann von Hand nacharbeiten:** `Linux\tools\wpf2ava.ps1` und danach `wpfpost.ps1`. Bekannte Stolperstellen:
   - `Ui.Glyph` liefert `GlyphView` statt `TextBlock`.
   - Runde Ecken schneidet man per `Border.ClipToBounds` statt mit `RectangleGeometry`.
   - Es gibt kein echtes `PasswordBox`, nur eine Nachbildung.
3. **Jedes neue Segoe-Symbol braucht einen Vektor-Ersatz** in `Linux\Core\Glyphs.cs`, sonst bleibt es unter Linux und macOS leer.
4. **Plattformeigene Ziele mit `#if MACOS / LINUX`**, z. B. Aktivitätsanzeige, gnome-system-monitor oder Task-Manager.
5. **Neue gemeinsame Dienste** in beiden Projektdateien verlinken (`Linux\DynamicIsland.Linux.csproj`, `Mac\DynamicIsland.Mac.csproj`).
6. **Zum Kompilieren braucht der Port das .NET 10 SDK** (C#-14-Erweiterungsblöcke). Ohne SDK ist er ungeprüft und wird erst im GitHub-Workflow übersetzt; das wird so auch gesagt.

## 9. Releases

1. **Tags pro Plattform:** `v…` (Windows), `mac-v…`, `linux-v…`. Der Update-Hinweis jeder Plattform sucht nur nach seinem eigenen Präfix.
2. **Windows-Assets:** `DynamicIsland.exe` (eigenständig, ohne .NET lauffähig) und `SHA256SUMS.txt`.
3. **Die Workflows hängen die Dateien ans Release an.** Fehlt das Release noch, warten sie bis zu 15 Minuten und legen es sonst selbst an.
4. **Selbst-Update nur für echte Releases,** nie für selbst gebaute Versionen aus `bin\` oder `obj\`. Die neue EXE wird geprüft (MZ-Kopf, Größe) und die alte als `.alt` aufgehoben.
5. **Vor jedem Release:**
   - Version in der `.csproj` setzen.
   - `CHANGELOG.md`, `docs/SPEZIFIKATION.md` und `README.md` aktualisieren.
   - Lizenz prüfen (MIT, „Copyright (c) 2026 SNIWI“).
   - Dann nachfragen, erst danach taggen und veröffentlichen.
