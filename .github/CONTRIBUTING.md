# Mitmachen

Schön, dass du helfen willst. Du musst dafür nicht programmieren können: Ein gut beschriebener Fehler oder eine Idee hilft genauso.

Das Projekt ist auf Deutsch, in der App, im Code und in der Doku. Issues und Pull Requests auf Englisch sind auch in Ordnung.

## Fehler melden

1. Schau nach, ob du die [neueste Version](https://github.com/SNIWI/DieGeileInsel/releases) hast. Unter Windows steht deine ganz unten in Einstellungen › Allgemein.
2. Such in den [Issues](https://github.com/SNIWI/DieGeileInsel/issues?q=is%3Aissue), ob es den Fehler schon gibt.
3. Wenn nicht, [melde ihn](https://github.com/SNIWI/DieGeileInsel/issues/new/choose). Die Vorlage fragt alles Nötige ab.

> **Achtung, Issues sind öffentlich.** Verdecke auf Bildern Namen, Nachrichten, Termine und Musiktitel. Häng nie deine `einstellungen.json` an, darin stehen persönliche Angaben.

Eine Sicherheitslücke gehört nicht in ein Issue, sondern in eine [private Meldung](https://github.com/SNIWI/DieGeileInsel/security/policy).

## Idee vorschlagen

Schreib in die [Vorlage für Ideen](https://github.com/SNIWI/DieGeileInsel/issues/new/choose), was du gern hättest und wobei es dir hilft. Bei neuem Aussehen hilft eine Skizze sehr.

## Code beitragen

Sprich größere Änderungen und neues Aussehen bitte vorher in einem Issue ab, damit du nichts umsonst baust. Kleine Reparaturen kannst du direkt schicken.

1. Forke das Repo und leg einen eigenen Branch von `main` an.
2. Bau die App und probier deine Änderung aus.
3. Lass die Prüfungen laufen.
4. Öffne einen Pull Request nach `main`. GitHub lässt die Prüfungen dort noch einmal laufen, außer es ändern sich nur Doku oder Android.

### Bauen

| System | Du brauchst | Befehl |
| --- | --- | --- |
| **Windows** | .NET SDK 8 oder neuer | `Skripte\Starten.bat` |
| **Linux** | .NET SDK 10 | siehe [Linux/README.md](https://github.com/SNIWI/DieGeileInsel/blob/main/Linux/README.md#bauen) |
| **macOS** | .NET SDK 10 | siehe [Mac/README.md](https://github.com/SNIWI/DieGeileInsel/blob/main/Mac/README.md#bauen) |
| **Android** | JDK 17 und Android SDK 34 | siehe [Android/README.md](https://github.com/SNIWI/DieGeileInsel/blob/main/Android/README.md#bauen) |

### Prüfen

- **Automatisch (Windows):** `Skripte\Pruefen.bat` muss ohne Fehler durchlaufen. Neue Berechnungen bekommen dort eine eigene Prüfung.
- **Von Hand:** Teste mit einer eigenen Test-Instanz, damit deine echte Island und deine Einstellungen unberührt bleiben. Wie das geht, steht in den [Projektregeln](https://github.com/SNIWI/DieGeileInsel/blob/main/docs/REGELN.md).
- **Ehrlich sagen, was du nicht testen konntest**, zum Beispiel ein zweiter Bildschirm oder ein echter Linux-Rechner. Das ist kein Problem, man muss es nur wissen.

### Worauf es ankommt

- **Kurze deutsche Texte** in der App, ohne Fachwörter. Eigennamen bleiben im Original.
- **Eigene Zeichnungen:** Bitte keine Bilder, Logos, Schriften oder Töne aus Spielen und fremden Programmen.
- **Bewegungen** kommen aus `Fenster/Bewegung.cs`, damit sich alles gleich anfühlt.
- **Privatsphäre:** Keine Telemetrie. Zugänge werden nur verschlüsselt gespeichert und stehen nie im Code.
- **Keine echten Daten** in Bildern und Aufnahmen. Dafür gibt es den Demo-Modus.

Wie alles aufgebaut ist, beschreibt die [Spezifikation](https://github.com/SNIWI/DieGeileInsel/blob/main/docs/SPEZIFIKATION.md). Eigene Anzeigen ohne Änderung am Programm gehen mit [Erweiterungen](https://github.com/SNIWI/DieGeileInsel/blob/main/docs/ERWEITERUNGEN.md).

## Lizenz und Umgang

Dein Beitrag steht wie das ganze Projekt unter der [MIT-Lizenz](https://github.com/SNIWI/DieGeileInsel/blob/main/LICENSE). Für alle gelten die [Verhaltensregeln](https://github.com/SNIWI/DieGeileInsel/blob/main/.github/CODE_OF_CONDUCT.md).
