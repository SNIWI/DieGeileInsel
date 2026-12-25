using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DynamicIsland
{
    /// <summary>
    /// Ersatz für die Symbolschrift „Segoe Fluent Icons“ der Windows-Version (die es unter Linux nicht gibt):
    /// jedes Zeichen, das die Windows-Version benutzt, bekommt ein gleichwertiges Vektorsymbol (24 × 24).
    /// So kann übertragener Code dieselben Zeichen weiterverwenden.
    /// </summary>
    public static class Glyphs
    {
        public readonly struct Def
        {
            public readonly string Data; public readonly bool Fill; public readonly double Stroke;
            public Def(string d, bool fill = false, double stroke = 1.8) { Data = d; Fill = fill; Stroke = stroke; }
        }

        static readonly Dictionary<string, Geometry> cache = new();

        public static readonly Dictionary<int, Def> Map = new()
        {
            [0xE821] = new("M5 20.5V4h9v16.5 M14 9.5h5v11 M3 20.5h18 M8 8h3 M8 12h3 M8 16h3"),                                     // Gebäude (Claude-Büro)
            [0xE895] = new("M19.5 12a7.5 7.5 0 0 1-13.4 4.6 M4.5 12a7.5 7.5 0 0 1 13.4-4.6 M18 3.5v4h-4 M6 20.5v-4h4"),              // Abgleichen
            [0xE753] = new("M7.5 18.5a4 4 0 0 1-.4-8 5.3 5.3 0 0 1 10.2-1.2 4.6 4.6 0 0 1-.6 9.2z"),                                // Wolke
            [0xEA3A] = new("M12 4a8 8 0 1 0 0 16a8 8 0 1 0 0-16z"),                                                                // Kreis (Ringe)
            [0xEC92] = new("M4.5 6h15v14h-15z M4.5 10h15 M8.5 3.5V7 M15.5 3.5V7 M12 12.2v5.6 M9.6 13.6l4.8 2.8 M14.4 13.6l-4.8 2.8"),   // Kalender mit Stern (Jahreszeiten)
            [0xE8E5] = new("M4 6.5h5l2 2h9v9.5a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 18z M12 11.5v5 M9.5 14h5"),            // Datei wählen
            [0xEA86] = new("M5 8h3.2a2 2 0 1 1 3.6 0H15v3.2a2 2 0 1 1 0 3.6V18h-3.2a2 2 0 1 0-3.6 0H5v-3.2a2 2 0 1 0 0-3.6z"),     // Erweiterung (Puzzle)
            [0xE72D] = new("M12 15V4 M8 7.5L12 3.5l4 4 M6 11v8.5h12V11"),                                                       // Teilen
            [0xE930] = new("M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 1 0 0-17z M8.2 12.3l2.6 2.6 5-5.4"),                           // Erledigt (Kreis mit Haken)
            [0xE006] = new("M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z"),         // Herz leer
            [0xE00B] = new("M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z", true),   // Herz voll
            [0xEB51] = new("M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z"),         // Herz leer (großer Player)
            [0xE740] = new("M14 4h6v6 M20 4l-7 7 M10 20H4v-6 M4 20l7-7"),                                                         // Erweitern (großer Player)
            [0xE734] = new("M12 3.5l2.6 5.3 5.8.8-4.2 4.1 1 5.8-5.2-2.7-5.2 2.7 1-5.8-4.2-4.1 5.8-.8z"),                           // Stern (Einführung)
            [0xE738] = new("M5 12h14"),                                                                                  // Strich
            [0xE756] = new("M3.5 5.5h17v13h-17z M7 10l3 2.5-3 2.5 M12 15.5h5"),                                          // Eingabeaufforderung (Terminal)
            [0xE894] = new("M4 19.5h16 M7.5 15.5l8-8a2 2 0 0 1 2.8 0l.7.7a2 2 0 0 1 0 2.8l-5.5 5.5H8.5z"),                 // Leeren
            [0xE8A4] = new("M6 3.5h8l4 4v13H6z M14 3.5v4h4 M9 12h6 M9 15h6 M9 18h4"),                                     // Lesen (Teleprompter)
            [0xE8BB] = new("M6.5 6.5l11 11 M17.5 6.5l-11 11"),                                                           // Schließen
            [0xE90F] = new("M14.5 5.5a4 4 0 0 0-5 5L4 16l4 4 5.5-5.5a4 4 0 0 0 5-5l-2.5 2.5-2.5-.5-.5-2.5z"),              // Werkzeuge
            [0xE76C] = new("M9.5 6l6 6-6 6"),                                                                                     // Pfeil nach rechts
            [0xE772] = new("M3 5h13v9H3z M7 18h5 M9.5 14v4 M17.5 9h3.5v11h-3.5z"),                                               // Geräte
            [0xE77B] = new("M12 4a4 4 0 1 0 0 8a4 4 0 1 0 0-8z M4.5 20.5a7.5 7.5 0 0 1 15 0"),                                     // Person (Künstler)
            [0xE90B] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M12 9.5a2.5 2.5 0 1 0 0 5a2.5 2.5 0 1 0 0-5z"),                   // Album (Platte)
            [0xE93C] = new("M6 4.5h12A1.5 1.5 0 0 1 19.5 6v12a1.5 1.5 0 0 1-1.5 1.5H6A1.5 1.5 0 0 1 4.5 18V6A1.5 1.5 0 0 1 6 4.5z M12 8.5a3.5 3.5 0 1 0 0 7a3.5 3.5 0 1 0 0-7z M12 12h.01"), // Playlist
            [0xEB52] = new("M12 20s-7.5-4.6-7.5-10.2A4.3 4.3 0 0 1 12 7.2a4.3 4.3 0 0 1 7.5 2.6C19.5 15.4 12 20 12 20z", true),
            [0xE701] = new("M2.5 9a14 14 0 0 1 19 0 M5.5 12.2a9.5 9.5 0 0 1 13 0 M8.6 15.4a5 5 0 0 1 6.8 0 M12 19h.01"),            // WLAN
            [0xE702] = new("M7 7l10 10-5 4.5V2.5L17 7 7 17"),                                                                       // Bluetooth
            [0xE706] = new("M12 8a4 4 0 1 0 0 8a4 4 0 1 0 0-8z M12 2.5v2 M12 19.5v2 M2.5 12h2 M19.5 12h2 M5.3 5.3l1.4 1.4 M17.3 17.3l1.4 1.4 M5.3 18.7l1.4-1.4 M17.3 6.7l1.4-1.4"), // Helligkeit
            [0xE708] = new("M20 14.5A8 8 0 0 1 9.5 4a8 8 0 1 0 10.5 10.5z"),                                                         // Mond
            [0xE709] = new("M21 15.5l-8-5V4.8a1.5 1.5 0 0 0-3 0v5.7l-8 5v2l8-2.5v4.5l-2 1.5v1.5l3.5-1 3.5 1V20.5l-2-1.5V14.5l8 2.5z", true), // Flugzeug
            [0xE70A] = new("M6.5 3h11A1.5 1.5 0 0 1 19 4.5v15a1.5 1.5 0 0 1-1.5 1.5h-11A1.5 1.5 0 0 1 5 19.5v-15A1.5 1.5 0 0 1 6.5 3z M11 18h2"), // Tablet
            [0xE70B] = new("M6 3.5h9l4 4v13H6z M15 3.5v4h4 M9 12h7 M9 15.5h5"),                                                     // Notiz
            [0xE70D] = new("M6 9l6 6 6-6"),                                                                                         // runter
            [0xE70E] = new("M6 15l6-6 6 6"),                                                                                        // hoch
            [0xE70F] = new("M4 20h4L19 9l-4-4L4 16z M13.5 6.5l4 4"),                                                                // Stift
            [0xE710] = new("M12 5v14 M5 12h14"),                                                                                    // Plus
            [0xE711] = new("M6 6l12 12 M18 6L6 18"),                                                                                // X
            [0xE712] = new("M5.5 12h.01 M12 12h.01 M18.5 12h.01", false, 3),                                                       // …
            [0xE713] = new("M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6z M19.4 13.5l1.6 1.2-1.8 3.1-1.9-.6a7 7 0 0 1-1.7 1l-.4 2H10.8l-.4-2a7 7 0 0 1-1.7-1l-1.9.6-1.8-3.1 1.6-1.2a7 7 0 0 1 0-2L5 10.3l1.8-3.1 1.9.6a7 7 0 0 1 1.7-1l.4-2h3.6l.4 2a7 7 0 0 1 1.7 1l1.9-.6 1.8 3.1-1.6 1.2a7 7 0 0 1 0 2z"), // Zahnrad
            [0xE714] = new("M4 7h10a1 1 0 0 1 1 1v8a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1z M15 10.5l5-3v9l-5-3"),            // Kamera
            [0xE716] = new("M9 11a3.5 3.5 0 1 0 0-7a3.5 3.5 0 1 0 0 7z M2.5 20a6.5 6.5 0 0 1 13 0 M16 4.3a3.5 3.5 0 0 1 0 6.4 M18 14a6.5 6.5 0 0 1 3.5 6"), // Personen
            [0xE717] = new("M5 3.5h3l1.5 4.5-2 1.5a11 11 0 0 0 7 7l1.5-2 4.5 1.5v3a2 2 0 0 1-2 2A17 17 0 0 1 3 5.5a2 2 0 0 1 2-2z"),   // Telefon
            [0xE71A] = new("M6 7.5a1.5 1.5 0 0 1 1.5-1.5h9A1.5 1.5 0 0 1 18 7.5v9a1.5 1.5 0 0 1-1.5 1.5h-9A1.5 1.5 0 0 1 6 16.5z", true), // Stopp
            [0xE71D] = new("M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z"),                                                // alle Apps
            [0xE720] = new("M12 3a3 3 0 0 1 3 3v6a3 3 0 0 1-6 0V6a3 3 0 0 1 3-3z M5.5 11.5a6.5 6.5 0 0 0 13 0 M12 18v3"),             // Mikrofon
            [0xE721] = new("M10.5 4a6.5 6.5 0 1 0 0 13a6.5 6.5 0 1 0 0-13z M15.5 15.5L20 20"),                                      // Suche
            [0xE722] = new("M4 8h3l1.5-2.5h7L17 8h3a1 1 0 0 1 1 1v9a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V9a1 1 0 0 1 1-1z M12 10a3.5 3.5 0 1 0 0 7a3.5 3.5 0 1 0 0-7z"), // Foto
            [0xE724] = new("M4 12l16-8-6 16-2.5-6.5z M11.5 13.5L20 4"),                                                              // Senden
            [0xE72B] = new("M19 12H5 M11 6l-6 6 6 6"),                                                                               // zurück
            [0xE72C] = new("M4 12a8 8 0 1 0 2.4-5.7 M4 4v4h4"),                                                                     // neu laden
            [0xE72E] = new("M7 10.5V8a5 5 0 0 1 10 0v2.5 M5.5 10.5h13v10h-13z"),                                                   // Schloss
            [0xE785] = new("M7 10.5V8a5 5 0 0 1 9.7-1.7 M5.5 10.5h13v10h-13z"),                                                    // offen
            [0xE735] = new("M12 3.5l2.6 5.4 5.9.8-4.3 4.1 1 5.8L12 16.8l-5.2 2.8 1-5.8-4.3-4.1 5.9-.8z", true),                     // Stern
            [0xE737] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M3.5 12h17 M12 3c2.4 2.5 3.6 5.5 3.6 9s-1.2 6.5-3.6 9 M12 3c-2.4 2.5-3.6 5.5-3.6 9s1.2 6.5 3.6 9"),
            [0xE774] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M3.5 12h17 M12 3c2.4 2.5 3.6 5.5 3.6 9s-1.2 6.5-3.6 9 M12 3c-2.4 2.5-3.6 5.5-3.6 9s1.2 6.5 3.6 9"),
            [0xE909] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M3.5 12h17 M12 3c2.4 2.5 3.6 5.5 3.6 9s-1.2 6.5-3.6 9 M12 3c-2.4 2.5-3.6 5.5-3.6 9s1.2 6.5 3.6 9"),
            [0xE73A] = new("M5 4h14a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1z M8 12l3 3 5-6"),                // Häkchen-Kästchen
            [0xE73E] = new("M5 12.5l4.5 4.5L19 7.5", false, 2.2),                                                                  // Haken
            [0xE8FB] = new("M5 12.5l4.5 4.5L19 7.5", false, 2.2),
            [0xE74A] = new("M12 19V5 M6 11l6-6 6 6"),                                                                               // hoch-Pfeil
            [0xE74D] = new("M4.5 6.5h15 M9.5 6.5V4.5h5v2 M6.5 6.5l1 13.5h9l1-13.5 M10 10.5v6 M14 10.5v6"),                         // Papierkorb
            [0xE74F] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z M16 9.5l5 5 M21 9.5l-5 5"),                                              // stumm
            [0xE992] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z"),
            [0xE993] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z M15.5 10a3 3 0 0 1 0 4"),
            [0xE994] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z M15.5 9a4 4 0 0 1 0 6 M18 7a7 7 0 0 1 0 10"),
            [0xE995] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z M15.5 9a4 4 0 0 1 0 6 M18 6.5a7.5 7.5 0 0 1 0 11"),
            [0xE767] = new("M4 9.5h3.5L12 5.5v13l-4.5-4H4z M15.5 9a4 4 0 0 1 0 6 M18 6.5a7.5 7.5 0 0 1 0 11"),
            [0xE7F5] = new("M7 3h10a1 1 0 0 1 1 1v16a1 1 0 0 1-1 1H7a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1z M12 10.5a3.5 3.5 0 1 0 0 7a3.5 3.5 0 1 0 0-7z M12 6h.01"), // Lautsprecher
            [0xE765] = new("M4 6h16a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1z M7 10h.01 M11 10h.01 M15 10h.01 M8 14h8"), // Tastatur
            [0xE768] = new("M8 5.6v12.8a1.1 1.1 0 0 0 1.7.93l10-6.4a1.1 1.1 0 0 0 0-1.86l-10-6.4A1.1 1.1 0 0 0 8 5.6z", true),       // Play
            [0xE769] = new("M6.5 5.5a1 1 0 0 1 1-1h2.4a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1H7.5a1 1 0 0 1-1-1z M13.1 5.5a1 1 0 0 1 1-1h2.4a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1h-2.4a1 1 0 0 1-1-1z", true), // Pause
            [0xE76E] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M8 14a4.5 4.5 0 0 0 8 0 M9 9.5h.01 M15 9.5h.01"),                   // Lachen
            [0xE778] = new("M2.5 13.5c5-4.6 14-4.6 19 0l-2.5 2.5-3.5-1.5v-2.2a10 10 0 0 0-7 0v2.2L5 16z", true),                     // Auflegen
            [0xE77F] = new("M8.5 4.5h7v2.5h-7z M7 5.5H5.5v15h13v-15H17 M8.5 11h7 M8.5 14.5h7 M8.5 18h4"),                           // Zwischenablage
            [0xE783] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M12 7.5v6 M12 16.5h.01"),                                          // Fehler
            [0xE7BA] = new("M12 3.5l9.5 16.5h-19z M12 10v4.5 M12 17h.01"),                                                          // Warnung
            [0xE787] = new("M6 5h12a2 2 0 0 1 2 2v11a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M4 10h16 M8.5 3v4 M15.5 3v4"),   // Kalender
            [0xE790] = new("M12 3.5s-6 6.6-6 10.5a6 6 0 0 0 12 0c0-3.9-6-10.5-6-10.5z"),                                            // Tropfen
            [0xE7B8] = new("M4 8l8-4 8 4v8l-8 4-8-4z M4 8l8 4 8-4 M12 12v8"),                                                       // Paket (Case)
            [0xE7C1] = new("M5 21V4 M5 4h11l-2 4 2 4H5"),                                                                           // Fahne
            [0xE7C4] = new("M3.5 6h11v12h-11z M17 8h3.5v8H17"),                                                                     // App-Wechsler
            [0xE7E8] = new("M12 3v8 M6.5 6.5a8 8 0 1 0 11 0"),                                                                      // Ein/Aus
            [0xE7F4] = new("M3.5 5h17v11h-17z M8 20h8 M12 16v4"),                                                                   // Bildschirm
            [0xE7F6] = new("M4 15v-3a8 8 0 0 1 16 0v3 M4 15a2 2 0 0 1 2-2h1v7H6a2 2 0 0 1-2-2z M20 15a2 2 0 0 0-2-2h-1v7h1a2 2 0 0 0 2-2z"), // Kopfhörer
            [0xE7F8] = new("M5 6h14v9H5z M2.5 18.5h19"),                                                                            // Laptop
            [0xE7FC] = new("M7 8h10a4 4 0 0 1 4 4.5l-.6 4a2.6 2.6 0 0 1-4.6 1.2L14.5 16h-5l-1.3 1.7a2.6 2.6 0 0 1-4.6-1.2l-.6-4A4 4 0 0 1 7 8z M8 11v3 M6.5 12.5h3 M15.5 12h.01 M17.5 14h.01"), // Controller
            [0xE804] = new("M5 16.5V12l2-5h10l2 5v4.5z M3.5 12h17 M7.5 14.5h.01 M16.5 14.5h.01 M6 16.5v2 M18 16.5v2"),               // Auto
            [0xE80F] = new("M4 11l8-7 8 7 M6 9.5V20h12V9.5 M10 20v-5h4v5"),                                                         // Start
            [0xE823] = new("M12 3.5a8.5 8.5 0 1 0 0 17a8.5 8.5 0 1 0 0-17z M12 7.5V12l3 2"),                                        // Uhr
            [0xE838] = new("M3.5 6.5h6l2 2h9v10h-17z M3.5 11h17"),                                                                  // Ordner offen
            [0xE8B7] = new("M3.5 6.5h6l2 2h9v10h-17z"),                                                                             // Ordner
            [0xE8EF] = new("M6.5 3.5h11v17h-11z M9 6h6v3H9z M9 12h.01 M12 12h.01 M15 12h.01 M9 15h.01 M12 15h.01 M15 15h.01 M9 18h.01 M12 18h.01 M15 18h.01"), // Rechner
            [0xE83F] = new("M4 8h14v8H4z M18 10.5h2v3h-2 M6 10v4"),                                                                 // Akku
            [0xE88E] = new("M9 3h6v6H9z M7.5 9h9v7a4.5 4.5 0 0 1-9 0z M12 20.5V21"),                                               // USB
            [0xEDA2] = new("M4 6h16v12H4z M4 13h16 M16 15.5h.01 M7.5 15.5h4"),                                                      // Festplatte
            [0xE892] = new("M20.5 6.4v11.2a.9.9 0 0 1-1.4.75L12 13.3v4.3a.9.9 0 0 1-1.4.75L3 12.75a.9.9 0 0 1 0-1.5l7.6-5.6a.9.9 0 0 1 1.4.75v4.3l7.1-5.05a.9.9 0 0 1 1.4.75z", true), // Zurück
            [0xE893] = new("M3.5 6.4v11.2a.9.9 0 0 0 1.4.75L12 13.3v4.3a.9.9 0 0 0 1.4.75l7.6-5.6a.9.9 0 0 0 0-1.5l-7.6-5.6a.9.9 0 0 0-1.4.75v4.3L4.9 5.65a.9.9 0 0 0-1.4.75z", true), // Weiter
            [0xE896] = new("M12 4v11 M7.5 10.5 12 15l4.5-4.5 M5 19.5h14"),                                                          // Download
            [0xE898] = new("M12 15V4 M7.5 8.5 12 4l4.5 4.5 M5 19.5h14"),                                                            // Upload
            [0xE897] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M9.5 9.5a2.5 2.5 0 1 1 3.5 2.3c-.7.3-1 .9-1 1.7v.5 M12 17h.01"),    // Hilfe
            [0xE946] = new("M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18z M12 11v5.5 M12 7.5h.01"),                                          // Info
            [0xE8A5] = new("M6 3.5h8l4 4v13H6z M14 3.5v4h4"),                                                                       // Dokument
            [0xE8A7] = new("M14 4h6v6 M20 4l-9 9 M18 14v6H4V6h6"),                                                                  // öffnen
            [0xE8A9] = new("M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z"),                                                // Raster
            [0xF0E2] = new("M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z"),
            [0xECA5] = new("M4 4h7v7H4z M13 4h7v4h-7z M13 10h7v10h-7z M4 13h7v7H4z"),                                               // Kacheln
            [0xE8AB] = new("M4 8h14 M14 4l4 4-4 4 M20 16H6 M10 12l-4 4 4 4"),                                                       // wechseln
            [0xE8B1] = new("M3.5 7h3.5c4.5 0 5.5 10 10 10h3.5 M18 14l2.5 3-2.5 3 M3.5 17h3.5c1.6 0 2.7-1.3 3.6-3 M13.4 10c.9-1.7 2-3 3.6-3h3.5 M18 4l2.5 3L18 10"), // Zufall
            [0xE8EE] = new("M4 11V9a3 3 0 0 1 3-3h13 M17 3l3 3-3 3 M20 13v2a3 3 0 0 1-3 3H4 M7 21l-3-3 3-3"),                     // Wiederholen
            [0xE8ED] = new("M4 11V9a3 3 0 0 1 3-3h13 M17 3l3 3-3 3 M20 13v2a3 3 0 0 1-3 3H4 M7 21l-3-3 3-3 M11.5 10.5l1-.8v4.8"),  // eins wiederholen
            [0xE8BD] = new("M4 5h16v11H9l-5 4z"),                                                                                   // Nachricht
            [0xE8F2] = new("M3.5 4.5h12v8H8l-4.5 3.5z M18 9h2.5v8l-3-2.5H10V13"),                                                   // Unterhaltung
            [0xE97A] = new("M10 6l-6 6 6 6 M4 12h10a6 6 0 0 1 6 6"),                                                                // Antworten
            [0xE8C7] = new("M3.5 6h17v12h-17z M3.5 10h17 M7 14.5h4"),                                                               // Karte
            [0xE8C8] = new("M9 9h11v11H9z M5 15H4V4h11v1"),                                                                         // Kopieren
            [0xE8D2] = new("M3.5 18l4.5-12 4.5 12 M5.2 13.5h5.6 M15 13.5a2.5 2.5 0 1 0 5 0v-2a2.5 2.5 0 1 0-5 0 M20 11v7"),          // Aa
            [0xE8D6] = new("M9 17.5a3 3 0 1 1-2-2.83V6.2a1 1 0 0 1 .76-.97l10-2.5A1 1 0 0 1 19 3.7v11.8a3 3 0 1 1-2-2.83V7.3l-8 2z", true), // Musik
            [0xE8E1] = new("M7 11v9H4v-9z M7 11l4-7a2 2 0 0 1 2 2v4h5.5a2 2 0 0 1 2 2.3l-1.1 6A2 2 0 0 1 17.4 20H7"),               // Daumen
            [0xE8EA] = new("M8 2.5h8a1.5 1.5 0 0 1 1.5 1.5v16a1.5 1.5 0 0 1-1.5 1.5H8A1.5 1.5 0 0 1 6.5 20V4A1.5 1.5 0 0 1 8 2.5z M11 18.5h2"), // Handy
            [0xE8FD] = new("M9 6.5h11 M9 12h11 M9 17.5h11 M4.5 6.5h.01 M4.5 12h.01 M4.5 17.5h.01"),                                // Liste
            [0xE916] = new("M12 6a7.5 7.5 0 1 0 0 15a7.5 7.5 0 1 0 0-15z M12 10v4 M10 2.5h4 M18.5 6.5l1.2-1.2"),                   // Stoppuhr
            [0xE945] = new("M13 2 4.5 13.5H11L10 22l8.5-11.5H12z", true),                                                           // Blitz
            [0xE962] = new("M12 3a5.5 5.5 0 0 1 5.5 5.5v7a5.5 5.5 0 0 1-11 0v-7A5.5 5.5 0 0 1 12 3z M12 7v3"),                     // Maus
            [0xE9CA] = new("M7 19h10.5a4.5 4.5 0 0 0 .7-8.95A6.5 6.5 0 0 0 5.6 9.3 4.9 4.9 0 0 0 7 19z"),                           // Wetter
            [0xE9D2] = new("M4 20V10 M10 20V4 M16 20v-7 M21 20H3"),                                                                 // Balken
            [0xE9D9] = new("M4.5 17a8.5 8.5 0 1 1 15 0 M12 13l4-4 M12 13h.01"),                                                     // Tacho
            [0xE9E9] = new("M6 4v16 M12 4v16 M18 4v16 M4 9h4 M10 15h4 M16 8h4"),                                                    // Mixer
            [0xEA8F] = new("M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15z M10 20.5a2.2 2.2 0 0 0 4 0"),                                      // Glocke
            [0xEB9F] = new("M4 5h16v14H4z M4 16l5-5 4 4 2.5-2.5L20 17 M15.5 9h.01"),                                               // Bild
            [0xE943] = new("M8.5 7l-5 5 5 5 M15.5 7l5 5-5 5 M13.5 5l-3 14"),                                            // Code (GitHub)
            [0xE91F] = new("M12 4.5a7.5 7.5 0 1 0 0 15a7.5 7.5 0 1 0 0-15z"),                                          // Kreis (wartet)
            [0xE8F4] = new("M3 12s3.2-6 9-6 9 6 9 6-3.2 6-9 6-9-6-9-6z M12 9.5a2.5 2.5 0 1 0 0 5a2.5 2.5 0 1 0 0-5z"),  // Auge (Review)
            [0xE9F5] = new("M5 19V10 M10 19V5 M15 19v-7 M20 19V8"),                                                   // Prozesse
            [0xE99A] = new("M12 3.5l2 6.5 6.5 2-6.5 2-2 6.5-2-6.5-6.5-2 6.5-2z"),                                      // Funke (Claude)
        };

        public static bool TryGet(string text, out Def def, out Geometry geo)
        {
            def = default; geo = null;
            if (string.IsNullOrEmpty(text) || text.Length != 1) return false;
            int cp = text[0];
            if (cp < 0xE000 || cp > 0xF8FF) return false;
            if (!Map.TryGetValue(cp, out def)) { def = Map[0xE946]; }
            if (!cache.TryGetValue(def.Data, out geo)) { geo = Geometry.Parse(def.Data); cache[def.Data] = geo; }
            return true;
        }
    }

    /// <summary>
    /// Entspricht dem TextBlock, den Ui.Glyph unter Windows liefert: zeigt ein Symbol (Segoe-Zeichen → Vektor)
    /// oder, bei normalen Zeichen und Emojis, den Text selbst.
    /// </summary>
    public sealed class GlyphView : TextBlock
    {
        protected override Type StyleKeyOverride => typeof(TextBlock);

        public GlyphView() { TextAlignment = TextAlignment.Center; }

        bool IsGlyph(out Glyphs.Def def, out Geometry geo) => Glyphs.TryGet(Text, out def, out geo);

        protected override Size MeasureOverride(Size availableSize)
        {
            if (IsGlyph(out _, out _)) return new Size(FontSize + Padding.Left + Padding.Right, FontSize + Padding.Top + Padding.Bottom);
            return base.MeasureOverride(availableSize);
        }

        protected override Size ArrangeOverride(Size finalSize) => IsGlyph(out _, out _) ? finalSize : base.ArrangeOverride(finalSize);

        protected override void RenderTextLayout(DrawingContext dc, Point origin)
        {
            if (!IsGlyph(out var def, out var geo)) { base.RenderTextLayout(dc, origin); return; }
            var b = Bounds;
            var fg = Foreground ?? Brushes.White;
            double s = FontSize;
            double ox = (b.Width - s) / 2, oy = (b.Height - s) / 2;
            double k = s / 24.0;
            using (dc.PushTransform(Matrix.CreateScale(k, k) * Matrix.CreateTranslation(ox, oy)))
            {
                if (def.Fill) dc.DrawGeometry(fg, null, geo);
                else dc.DrawGeometry(null, new Pen(fg, def.Stroke * Math.Max(1, 16 / Math.Max(8, s)), lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), geo);
            }
        }
    }
}
