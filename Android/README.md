# Die Geile Insel für Android

Die Insel für Android-Tablets (und Handys): eine schwarze Pille oben in der Mitte, die über allen Apps liegt, Live-Aktivitäten zeigt, Hinweise mit Federanimationen aufklappt und sich zu einer großen Island mit wischbaren Seiten öffnet.

Die Android-Version ist eine eigene, native App (Kotlin, ohne Fremdbibliotheken). Aussehen, Farben und Bedienung folgen der Windows-Version. Den Zugriff auf das System übernimmt Android selbst: Mediensitzungen, Mitteilungen, Kalender, Akku und Bluetooth.

## Funktionen

| Bereich | Unter Android |
|---|---|
| **Insel** | schwarze Pille über allen Apps, Federanimationen beim Auf- und Zuklappen, Leuchten in der Farbe von Cover oder App |
| **Farben** | 19 fertige Farbverläufe wie unter Windows (Gemini, Regenbogen, Ozean …), eigener Farbwähler (Farbfeld, Farbton-Regler, Hex, zuletzt benutzt) und eigene Verläufe mit 2–5 Farben; anwendbar auf das Leuchten bei Hinweisen und einen feinen Rand der Pille (Standard: wie bisher) |
| **Musik** | jede App mit Mediensitzung (Spotify, YouTube Music, Browser, VLC …): Cover und tanzende Balken in der Pille, Player mit Spulleiste; auf der Pille wischen springt zum nächsten oder vorigen Titel |
| **Songtexte** | mitlaufende Songtexte von LRCLIB im Player (Zeile für Zeile mit der Position der Mediensitzung, auch nach dem Spulen); Antippen einer Zeile spult dorthin |
| **Großer Player** | Vollbild mit verschwommenem Cover als Hintergrund, großer Songtext über die volle Breite, Zeit und Zurück/Pause/Weiter |
| **Mitteilungen** | neue Mitteilungen klappen mit App-Symbol oder Profilbild auf, Antippen öffnet die App, **Antworten** direkt aus der Insel (WhatsApp, Signal, Telegram, Messages …), Verlauf auf eigener Seite, Apps einzeln stummschaltbar |
| **Discord** | Discord-Nachrichten mit Discord-Logo und Antworten (wenn Discord die Aktion anbietet), laufender Sprachkanal als Pille und Seite mit Kanalname, Dauer und Auflegen |
| **Timer** | Countdown als Live-Aktivität in der Pille, Voreinstellungen, Pause, +1 Minute, Ton und Vibration am Ende |
| **Countdown** | Liste mit Name und Datum, eigene Seite mit Karten und großer Tageszahl, auf Wunsch als kleine Pille, am Tag selbst ein Hinweis |
| **Regenwarnung** | warnt bis 30 Minuten vorher (Open-Meteo, 15-Minuten-Vorhersage), höchstens alle 2 Stunden |
| **Katze** | kleine gezeichnete Katze neben der Pille: blinzelt, wippt bei Musik mit, schläft ein, schnurrt beim Antippen; sechs Fellfarben (Standard: aus) |
| **Einführung** | beim ersten Start und über die Einstellungen: sieben kurze Kapitel mit Animationen und Beispieldaten, überspringbar |
| **Downloads** | Fortschritt aus Mitteilungen (Play Store, Browser, Dateien …) als Ring in der Pille |
| **Ladekabel** | Hinweis beim Ein- und Ausstecken mit Akkustand (rot, gelb, grün) |
| **Bluetooth** | Kopfhörer und Geräte beim Verbinden und Trennen, mit Akkustand, wenn das Gerät ihn meldet |
| **Seiten** | Übersicht (Uhr, Wetter, Musik oder Termine), Player, Wetter (Open-Meteo), Kalender, Timer, Countdown, To Do, Notiz, Mitteilungen, Discord (nur während eines Sprachkanals); einzeln abschaltbar |
| **Einstellungen** | Größe, Abstand nach oben, Breite der großen Island, ruhende Pille, Leuchten, Farben, Katze, Haptik, Anzeigedauer, Wetter-Ort, Countdowns, Demos zum Ausprobieren für jede Neuerung |
| **Schnelleinstellung** | Kachel „Insel“ zum Ein- und Ausblenden, dazu ein Knopf in der Mitteilung des Dienstes |

## Bedienung

- **Antippen** öffnet die große Island (bei Musik direkt den Player, beim Timer den Timer).
- **Gedrückt halten** öffnet die Übersicht.
- **Auf der Pille wischen**: nach links nächster Titel, nach rechts voriger Titel, nach unten aufklappen.
- **In der großen Island** wechselt seitliches Wischen oder die Symbolleiste die Seite. Das Zahnrad oben rechts öffnet die Einstellungen.
- **Schließen**: nach oben wischen (über der Symbolleiste), daneben tippen oder Zurück.
- **Hinweise**: Antippen öffnet die Mitteilung, nach oben wischen schließt sie, „Antworten“ öffnet ein Eingabefeld.

## Installation

1. Die Datei `DieGeileInsel-android.apk` aus dem [neuesten Android-Release](https://github.com/SNIWI/DieGeileInsel/releases?q=android&expanded=true) auf das Tablet laden. Alternativ steht sie bei jedem Build unter Actions → „Android-APK“ als Artefakt bereit.
2. Öffnen und das Installieren aus dieser Quelle erlauben.
3. Die App „Die Geile Insel“ starten und unter **Einrichtung** die Berechtigungen erteilen:

| Berechtigung | Wofür | Pflicht |
|---|---|---|
| Über anderen Apps anzeigen | die Insel selbst | ja |
| Zugriff auf Mitteilungen | Musik, Mitteilungen, Antworten, Downloads | empfohlen |
| Mitteilung des Dienstes (ab Android 13) | zeigt an, dass die Insel läuft | empfohlen |
| Im Hintergrund weiterlaufen | verhindert, dass Android die Insel beendet | empfohlen |
| Kalender | Termine in Übersicht und Kalender | optional |
| Bluetooth-Geräte (ab Android 12) | Gerätenamen beim Verbinden | optional |

**Ab Android 13 ist der Schalter für den Mitteilungszugriff ausgegraut?** Android sperrt ihn für Apps, die nicht aus dem Play Store kommen. Dann: App-Info öffnen (Knopf in der Einrichtung) → oben rechts ⋮ → „Eingeschränkte Einstellungen zulassen“, danach den Zugriff erneut erlauben.

**Samsung, Xiaomi, Huawei:** Diese Hersteller beenden Hintergrund-Apps besonders gern. Zusätzlich zur Akku-Optimierung die Insel unter Akku → Hintergrundnutzung auf „Nicht eingeschränkt“ stellen.

### Voraussetzungen

| | |
|---|---|
| **System** | Android 8.0 oder neuer, ausgelegt für Tablets (Hoch- und Querformat), läuft auch auf Handys |
| **Internet** | nur für Wetter, Regenwarnung (Open-Meteo) und Songtexte (LRCLIB) |

## Was anders ist als unter Windows

- Die Insel liegt **unter dem Statusbalken** von Android, nicht darin: Android lässt keine App über dem Statusbalken zeichnen, und dort fängt das System Berührungen ab. Der Abstand ist einstellbar (auch in den Statusbalken hinein).
- Teams, Claude Code, Gemini, Ablage, Umwandeln, Erweiterungen, Logitech, der Mauszeiger und die AirPods-Geräuschkontrolle gibt es unter Android nicht. Mitteilungen dieser Apps erscheinen aber ganz normal in der Insel.
- **Discord** kennt unter Android keine Schnittstelle wie Discord-RPC am PC. Alles kommt aus den Mitteilungen von Discord: Teilnehmer, Profilbilder und die grüne Sprechanzeige fehlen darum. Auflegen und Stummschalten gibt es nur, wenn die Discord-Mitteilung diese Knöpfe anbietet.
- Das **Leuchten im Farbverlauf** wird aus schmalen einfarbigen Streifen zusammengesetzt (Android zeichnet nur einfarbige Schatten) und braucht wie das normale Leuchten Android 9 oder neuer.
- Die Termine kommen aus dem Android-Kalender (alle dort synchronisierten Konten) statt aus iCal-Adressen.

## Bauen

- **Automatisch:** Der Workflow „Android-APK“ baut bei jeder Änderung im Ordner `Android/` eine APK (Artefakt) und hängt sie bei einem Tag `android-v…` an das Release.
- **Lokal:** Android Studio oder JDK 17 mit Android SDK 34, dann im Ordner `Android`: `./gradlew assembleRelease`. Die APK liegt unter `app/build/outputs/apk/release/`.
- **Signieren:** Ohne weitere Einstellungen wird mit dem Debug-Schlüssel signiert. Das reicht zum Installieren, aber jeder Build in GitHub Actions hat dann einen anderen Schlüssel, und ein Update verlangt vorher das Deinstallieren. Für Updates ohne Deinstallieren einen eigenen Schlüssel als Secrets hinterlegen: `ANDROID_KEYSTORE_BASE64` (Keystore als Base64), `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD`.

### Aufbau

| Datei | Inhalt |
|---|---|
| `IslandService.kt` | Dienst im Vordergrund, legt die Insel als Überlagerung oben auf den Bildschirm |
| `IslandView.kt` | die Insel: Zustände Ruhe, Live, Hinweis, große Island; Federn, Fenstergröße, Gesten |
| `CompactView.kt` | Inhalt der kleinen Pille (Musik, Timer, Fortschritt, Sprachkanal, Countdown) |
| `BannerView.kt` | aufgeklappte Hinweise mit Antworten |
| `ExpandedView.kt`, `Pages.kt` | große Island mit Symbolleiste, wischbaren Seiten und allen Seiten |
| `Hub.kt` | Zustand und Ereignisse: Hinweise, Timer, Akku, Bluetooth, Verlauf |
| `NotifyListener.kt`, `Media.kt` | Mitteilungen und Mediensitzungen aller Apps |
| `Weather.kt`, `CalendarRepo.kt` | Open-Meteo und Android-Kalender |
| `Spring.kt`, `Glyphs.kt`, `Colors.kt`, `Ui.kt` | Federn, Symbole, Farben, Bausteine der Oberfläche |
| `MainActivity.kt` | Einstellungen und Einrichtung |
| `Lyrics.kt`, `LyricView.kt`, `BigPlayer.kt` | Songtexte von LRCLIB, mitlaufende Anzeige, großer Player |
| `Schemes.kt`, `ColorPicker.kt` | Farbverläufe und Farbwähler |
| `Countdown.kt`, `Discord.kt`, `Cats.kt`, `Intro.kt` | Countdown, Discord (Sprachkanal und Logo), Katze, Einführung |
