# Erweiterungen und lokale API

Die Insel lässt sich mit eigenen Skripten erweitern. Eine Erweiterung startet zusammen mit der Insel. Über die lokale API zeigt sie Pillen und Hinweise an, legt Dateien in die Ablage und reagiert auf Antippen, Knöpfe und Songwechsel.

Die API läuft nur auf diesem PC: `http://localhost:7843`. Sie ist von außen nicht erreichbar und braucht keinen Schlüssel. Aufrufe aus Webseiten im Browser lehnt sie ab, damit keine Seite Pillen setzen oder mitlesen kann.

## Erweiterung anlegen

1. Einstellungen öffnen, dann **Erweiterungen** und **Ordner öffnen**.
   - Windows: `%APPDATA%\DynamicIsland\Erweiterungen`
   - Linux: `~/.config/die-geile-insel/Erweiterungen`
2. Ein Skript in den Ordner legen, entweder als einzelne Datei oder als Ordner mit einer Datei `start.*`.
3. Unter **Neu laden** erscheint die Erweiterung. Sie läuft erst, wenn du sie einschaltest.

**Beispiel anlegen** schreibt eine fertige Erweiterung in den Ordner. Sie zeigt die CPU-Last als Pille, und ihr Knopf öffnet den Task-Manager bzw. den Systemmonitor.

| System | Dateitypen | Gestartet mit |
|---|---|---|
| Windows | `.ps1` | `powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File …` |
| | `.py`, `.pyw` | `python.exe -u …` (oder `py.exe`) |
| | `.js` | `node.exe …` |
| | `.bat`, `.cmd` | `cmd.exe /c …` |
| | `.exe` | direkt |
| Linux | `.sh` | `sh …` |
| | `.py` | `python3 -u …` |
| | `.js` | `node …` |
| | ausführbare Datei, `.AppImage` | direkt |

**Was die Insel dabei tut:**
- Die erste Kommentarzeile des Skripts erscheint als Beschreibung in den Einstellungen.
- Jede Erweiterung bekommt diese Umgebungsvariablen mit:

  | Variable | Inhalt |
  |---|---|
  | `INSEL_API` | `http://localhost:7843` |
  | `INSEL_PORT` | `7843` |
  | `INSEL_ERWEITERUNG` | Name der Erweiterung |

- Ausgaben und Fehler landen in `<Name>.log` im selben Ordner. Die Datei wird ab 256 KB neu begonnen.
- Beendest du die Insel, endet die Erweiterung mit, samt aller Unterprozesse.

> [!NOTE]
> Eine Erweiterung läuft mit deinen Benutzerrechten. Schalte nur Skripte ein, deren Inhalt du kennst.

## Befehle

Alle Befehle sind einfache GET-Aufrufe, zum Beispiel mit `Invoke-RestMethod`, `curl` oder `fetch`. Die Antwort ist `ok`, nur `/state` antwortet mit JSON.

### `/show`: Pille oder Hinweis anzeigen

Ein zweiter Aufruf mit derselben `id` aktualisiert die Pille, statt eine neue anzuzeigen.

**Inhalt**

| Parameter | Bedeutung |
|---|---|
| `id` | Kennung, Standard `1` |
| `title` | Titel |
| `sub` | Untertitel (bei `banner=1`) |
| `left` | Text links in der Pille, Standard: `title` |
| `right` | Text rechts in der Pille |
| `detail` | Zusatztext in der großen Ansicht (Zeilen mit `%0A` trennen) |

**Aussehen**

| Parameter | Bedeutung |
|---|---|
| `icon` | Symbol als Hex-Code aus Segoe Fluent Icons, z. B. `E768` |
| `emoji` | Emoji statt Symbol |
| `image` | Bild statt Symbol: Pfad zu einer PNG- oder JPG-Datei auf diesem PC |
| `color` | Akzentfarbe, z. B. `30D158` |
| `progress` | Fortschritt von `0` bis `1`, als Balken |
| `banner=1` | größere Pille mit Titel und Untertitel |
| `width` | Breite der Pille in Pixeln, Standard `250` |
| `glow` | Licht-Effekt dazu: `orbit`, `halo`, `shine` oder `ring` |

**Verhalten**

| Parameter | Bedeutung |
|---|---|
| `seconds` | als kurzer Hinweis zeigen, der nach so vielen Sekunden verschwindet |
| `btn` | Knopf mit Symbol (Hex-Code), mehrfach möglich, höchstens 3. Ein Druck kommt als Ereignis `button`. |
| `open` | Antippen öffnet diese Webseite (nur `http://` und `https://`). Für alles andere auf das Ereignis `tap` reagieren. |

### Weitere Befehle

| Befehl | Zweck |
|---|---|
| `/hide?id=…` | Pille entfernen |
| `/shelf?add=Pfad` | Datei oder Ordner in die Ablage legen, `add` mehrfach möglich |
| `/shelf?text=…` | Text in die Ablage legen |
| `/shelf?clear=1` | Ablage leeren |
| `/shelf` mit `open=0` | Ablage ändern, ohne die Seite zu öffnen |
| `/page?key=…` | Seite öffnen: `dashboard`, `player`, `weather`, `calendar`, `shelf`, `note`, `todo` …; `close` klappt zu |
| `/page?dir=1` | zur nächsten Seite wischen, `-1` zur vorigen |
| `/settings?page=…` | Einstellungen öffnen, z. B. `extensions` |
| `/state` | Zustand als JSON, siehe unten |
| `/events` | Ereignis-Strom, siehe unten |

### `/state`

```json
{
  "app": "Die Geile Insel",
  "version": "2.0.0",
  "expanded": false,
  "page": null,
  "media": { "title": "…", "artist": "…", "playing": true, "app": "Spotify" },
  "activities": ["cpu"],
  "shelf": 3,
  "claude": { "page": "live:claude-1a2b", "state": "working", "project": "smart-dock", "action": "Bearbeitet App.cs", "seconds": 84, "five": 42, "week": 18 },
  "weather": { "temp": 7, "code": 3, "day": true, "text": "Bewölkt", "place": "Berlin" },
  "next": { "title": "Daily", "start": "2026-12-08T09:30:00", "end": "2026-12-08T09:45:00", "location": "Teams" }
}
```

`media` ist `null`, wenn nichts läuft oder der Demo-Modus aktiv ist. `activities` listet die `id`s der eigenen Pillen.

`claude` zeigt die wichtigste Claude-Code-Sitzung (arbeitet vor wartet vor fertig): `page` öffnet sie mit `/page?key=…`, `state` ist `working`, `waiting` oder `done`, `seconds` die bisherige Dauer, `five` und `week` die Nutzungs-Limits in Prozent (`null`, solange die Statuszeile nichts geschickt hat). Ohne Sitzung und ohne Limits ist `claude` `null`. `weather` ist `null`, bis das Wetter geladen ist; `code` ist der WMO-Wettercode von Open-Meteo. `next` ist der nächste Termin in den kommenden 24 Stunden (ohne ganztägige), sonst `null`. Smart-Dock liest diese Felder für seine Widgets.

### `/events`: Ereignis-Strom

`/events` hält die Verbindung offen und sendet [Server-Sent Events](https://developer.mozilla.org/de/docs/Web/API/Server-sent_events). Jedes Ereignis hat eine Zeile `event:` und eine Zeile `data:` mit JSON:

| Ereignis | Daten | Wann |
|---|---|---|
| `tap` | `{"type":"tap","id":"cpu"}` | eigene Pille angetippt |
| `button` | `{"type":"button","id":"cpu","index":0}` | Knopf einer eigenen Pille gedrückt (`index` ab 0) |
| `media` | `{"type":"media","title":"…","artist":"…","playing":true,"app":"…"}` | Songwechsel oder Play/Pause (nicht im Demo-Modus) |

## Beispiele

**PowerShell: Fortschritt eines Backups**

```powershell
$api = $env:INSEL_API ?? 'http://localhost:7843'   # PowerShell 7; in 5.1: if (-not $api) { $api = 'http://localhost:7843' }
foreach ($p in 0..10) {
    Invoke-RestMethod "$api/show?id=backup&title=Backup&right=$($p*10)%25&icon=E896&progress=$($p/10)"
    Start-Sleep 1
}
Invoke-RestMethod "$api/show?id=backup&title=Backup fertig&icon=E930&color=30D158&seconds=4"
```

**Python: auf Knöpfe reagieren**

```python
import json, os, urllib.request
api = os.environ.get("INSEL_API", "http://localhost:7843")
urllib.request.urlopen(f"{api}/show?id=lampe&title=Licht&btn=EA80&btn=E708")
with urllib.request.urlopen(f"{api}/events") as stream:
    for raw in stream:
        line = raw.decode().strip()
        if line.startswith("data:"):
            ev = json.loads(line[5:])
            if ev.get("type") == "button" and ev.get("id") == "lampe":
                print("Knopf", ev["index"])
```

**Shell (Linux): Datei in die Ablage legen**

```sh
curl -s "http://localhost:7843/shelf?add=$(printf %s "$HOME/Bilder/foto.png" | jq -sRr @uri)"
```


## Eigene Begleiter

Statt der Katzen können eigene kleine Wegbegleiter neben der Island und auf dem Kratzbaum sitzen. Die Katzen bleiben Standard. Umschalten geht unter Einstellungen › Katzen › Begleiter.

Ein Begleiter-Paket ist ein Ordner unter `Erweiterungen\Begleiter\`:

```
Erweiterungen\Begleiter\Wueste\
  begleiter.json
  sandwurm-sitzen-1.png
  sandwurm-sitzen-2.png
  sandwurm-schlafen.png
  …
```

**Am einfachsten:** Lege nur Bilder in den Ordner, ohne `begleiter.json`. Jedes Bild wird ein Begleiter, höchstens 4. Der Dateiname wird zum Namen.

**Mit `begleiter.json`** bekommen sie Namen und eigene Bilder für jeden Zustand:

```json
{
  "name": "Wüste",
  "beschreibung": "Sandwurm, Springmaus und Wüstenkrieger",
  "pixel": true,
  "begleiter": [
    {
      "name": "Sandwurm",
      "fps": 3,
      "groesse": 1.0,
      "bilder": {
        "sitzen":   ["sandwurm-sitzen-1.png", "sandwurm-sitzen-1.png", "sandwurm-sitzen-2.png"],
        "schlafen": ["sandwurm-schlafen.png"],
        "laufen":   ["sandwurm-laufen-1.png", "sandwurm-laufen-2.png"],
        "freuen":   ["sandwurm-freuen.png"]
      }
    }
  ]
}
```

| Feld | Bedeutung |
|---|---|
| `name`, `beschreibung` | So heißt das Paket in den Einstellungen |
| `pixel` | `true` vergrößert Pixelbilder scharf statt weich (für das ganze Paket oder je Begleiter) |
| `begleiter` | bis zu 4 Einträge |
| `fps` | Bilder pro Sekunde (0,5–24). Beim Laufen mindestens 6 |
| `groesse` | 0,7–1,3 |
| `bilder.sitzen` | Pflicht. Ein Bild oder mehrere als Schleife. Ein Bild doppelt eintragen = es bleibt länger stehen |
| `bilder.schlafen`, `laufen`, `freuen` | freiwillig. Fehlt einer, wird „sitzen“ gezeigt. „Freuen“ kommt beim Anklicken |

- **Bilder:** PNG, GIF (erstes Bild), JPG, BMP oder WebP, quadratisch, mit durchsichtigem Hintergrund. Die Figur steht unten und schaut nach links, beim Laufen nach rechts wird sie gespiegelt.
- **Verhalten:** Begleiter verhalten sich wie die Katzen. Sie hüpfen, laufen herum, schlafen ein (mit „z“), bekommen beim Anklicken ein Herz und wechseln auf dem Kratzbaum die Plätze.
- **Neu laden:** Änderungen an Bildern oder an der `begleiter.json` erkennt die Island nach ein paar Sekunden. Sonst in den Einstellungen auf „Neu laden“ klicken.
- **Beispiel:** „Beispiel anlegen (Wüste)“ erzeugt das Paket oben mit Pixelbildern zum Abschauen und Austauschen.

## Der Geile Player

[Der Geile Player](https://github.com/SNIWI/der-geile-player) ist eine große Spotify-App, die sich in den Spotify-Player der Insel einklinkt. Sie braucht keine eigene Pille:

| Aufruf / Ereignis | Zweck |
|---|---|
| `/player?hello=1` | Lebenszeichen, alle paar Sekunden |
| `/player?track=ID&lyric=…&next=…` | aktuelle und nächste Lyrics-Zeile zum Song mit dieser Spotify-ID |
| `/player?bye=1` | Player wurde beendet |
| Ereignis `player-open` | Cover im Spotify-Player der Insel angeklickt: Player in den Vordergrund holen |

Solange der Player verbunden ist (Lebenszeichen der letzten 25 Sekunden und offener Ereignis-Strom), zeigt der Spotify-Player der Insel die aktuelle Zeile anstelle der Gerätezeile. Ein Klick aufs Cover öffnet dann den Geilen Player statt der Spotify-App.

**Vorführen ohne Konto:** `/test?event=geilerplayer` zeigt einen Beispielsong mit Lyrics-Zeile im Spotify-Player (danach `/page?key=player`), `/test?event=geilerplayer&off=1` beendet die Vorführung.

**Aus der Spotify-App:** Die gepatchte Spotify-App (Der Geile Player als Spotify-Design) ruft `/player` mit `src=spotify` direkt auf. Dafür ist genau dieser Pfad für die Herkunft `https://xpui.app.spotify.com` freigegeben (mit CORS- und Private-Network-Antwort); alle anderen Pfade und Webseiten bleiben gesperrt. Ein Klick aufs Cover holt dann die Spotify-App nach vorn.
