# Sicherheit

## Eine Lücke melden

Bitte **kein öffentliches Issue** schreiben. Nutze die [private Meldung](https://github.com/SNIWI/DieGeileInsel/security/advisories/new), die sehen nur du und das Projekt. Du brauchst dafür ein GitHub-Konto.

Das hilft beim Nachstellen:

- Version und System, zum Beispiel „2.10.1, Windows 11“
- die Schritte, am besten mit einem kleinen Beispiel
- was ein Angreifer damit erreichen könnte

Schick keine echten Schlüssel, Passwörter oder Nachrichten mit.

## Was danach passiert

Die Geile Insel ist ein Hobbyprojekt, eine feste Antwortzeit gibt es deshalb nicht. Ist die Lücke bestätigt, kommt eine neue Version, und danach wird sie hier veröffentlicht. Wenn du möchtest, wirst du dabei genannt. Bitte warte so lange mit eigenen Veröffentlichungen.

## Welche Versionen Reparaturen bekommen

Nur die jeweils [neueste Version](https://github.com/SNIWI/DieGeileInsel/releases) für dein System. Ältere werden nicht mehr repariert.

## Downloads prüfen

Lade die App nur von der [Release-Seite](https://github.com/SNIWI/DieGeileInsel/releases). Bei jeder Version liegt dort `SHA256SUMS.txt`. So bekommst du unter Windows die Prüfsumme deiner Datei zum Vergleichen:

```powershell
Get-FileHash .\DynamicIsland.exe -Algorithm SHA256
```

Die EXE ist nicht signiert, deshalb kann Windows beim ersten Start warnen.

## So geht die App mit deinen Daten um

- Keine eigenen Server und keine Telemetrie.
- Schlüssel und Tokens werden verschlüsselt gespeichert, unter Windows mit DPAPI, unter Linux und macOS mit AES-GCM.
- Die lokale Schnittstelle ist nur von deinem PC aus erreichbar und lehnt Aufrufe von Webseiten ab. Einzige Ausnahme ist die Spotify-App: Sie darf die Player-Steuerung aufrufen.
- Gibst du eine Datei fürs Handy frei, ist sie bis zu 10 Minuten in deinem WLAN abrufbar, danach nicht mehr.
- Erweiterungen laufen erst, wenn du sie einschaltest. Sie sind normale Programme und dürfen dann alles, was du auch darfst.

Alles Weitere steht in der [Spezifikation, Abschnitt 11](https://github.com/SNIWI/DieGeileInsel/blob/main/docs/SPEZIFIKATION.md#11-datenschutz-und-sicherheit).
