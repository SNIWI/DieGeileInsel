using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
#if !LINUX
using Microsoft.Win32;
#endif

namespace DynamicIsland
{
    /// <summary>Eine eigene Seite mit bis zu 4 Widgets.</summary>
    public sealed class WidgetPageConfig
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "Widgets";
        public List<string> Widgets { get; set; } = new List<string>();
    }

    /// <summary>Eigene Darstellung einer Seite (0 / null = wie bei allen Seiten).</summary>
    public sealed class PageLook
    {
        public double Font { get; set; }
        public string Style { get; set; }
    }

    /// <summary>Countdown bis zu einem Tag, z. B. „Urlaub“ am 14.02. (Datum als yyyy-MM-dd).</summary>
    public sealed class CountdownItem
    {
        public string Name { get; set; } = "";
        public string Date { get; set; } = "";
        /// <summary>Ab hier zählt der Ring (yyyy-MM-dd): am Start leer, am Tag selbst voll. Leer = wird auf heute gesetzt.</summary>
        public string Start { get; set; } = "";
        /// <summary>Stern: bekommt immer einen eigenen Ring neben der Island.</summary>
        public bool Important { get; set; }
    }

    /// <summary>Eine Animation im Zelda-Layout nach Wunsch: Hinweis, Öffnen oder Teilchen (Einstellungen › Zelda-Layouts).</summary>
    public sealed class LayoutAnim
    {
        /// <summary>„spiel“ = die eigene des Layouts, sonst ein Schlüssel aus Wahl.Arten.</summary>
        public string Kind { get; set; } = "spiel";
        /// <summary>Eigene Farben („#RRGGBB“, leer = die der Welt).</summary>
        public string A { get; set; } = "";
        public string B { get; set; } = "";
        /// <summary>Tempo und Menge von 0,5 bis 2.</summary>
        public double Speed { get; set; } = 1;
        public double Amount { get; set; } = 1;
        internal void Fix() { Kind ??= "spiel"; A ??= ""; B ??= ""; if (!(Speed >= 0.5 && Speed <= 2)) Speed = 1; if (!(Amount >= 0.5 && Amount <= 2)) Amount = 1; }
        public override string ToString() => FormattableString.Invariant($"{Kind},{A},{B},{Speed},{Amount}");
    }

    /// <summary>Wie das Licht am Rand läuft (Einstellungen › Animationen › Licht am Rand).</summary>
    public sealed class LightLook
    {
        /// <summary>Wie es ausgeht: „back“ = von hinten nach vorne, „once“ = überall gleichzeitig, „close“ = schließt sich zum Rahmen, „off“ = kein Licht.</summary>
        public string End { get; set; } = "back";
        /// <summary>Art: leer = von selbst (Zelda-Layout: das Licht vom Spiel, sonst Komet), sonst ein Schlüssel aus Lights.Choices.</summary>
        public string Kind { get; set; } = "";
        /// <summary>„slow“, „normal“ oder „fast“.</summary>
        public string Speed { get; set; } = "normal";
        /// <summary>Eigene Farben („#RRGGBB“, leer = die Farbe vom Hinweis).</summary>
        public string A { get; set; } = "";
        public string B { get; set; } = "";

        /// <summary>„soft“, „normal“ oder „strong“.</summary>
        public string Power { get; set; } = "normal";
        /// <summary>Eigene Art je Anlass („message“, „ask“, „done“, „error“); fehlt einer, gilt Kind.</summary>
        public Dictionary<string, string> When { get; set; } = new Dictionary<string, string>();

        /// <summary>Kaputte oder unbekannte Werte aus der Datei gelten als leer.</summary>
        internal void Fix() { End ??= "back"; Kind ??= ""; Speed ??= "normal"; A ??= ""; B ??= ""; Power ??= "normal"; When ??= new Dictionary<string, string>(); }
        public LightLook Copy() { var c = (LightLook)MemberwiseClone(); c.When = new Dictionary<string, string>(When ?? new Dictionary<string, string>()); return c; }
    }

    /// <summary>Aussehen der Kreise neben der Island: für alle (Settings.RingLook) oder für eine Art (Settings.RingLooks). Regeln: Services/Kreisstile.cs.</summary>
    public sealed class RingLook
    {
        /// <summary>„isle“ = wie die Island, „normal“ = ohne Layout mit eigenen Farben, „game“ = eigenes Zelda-Layout.</summary>
        public string Mode { get; set; } = "isle";
        /// <summary>Zelda-Layout, Welt (leer = die erste) und Dark Mode, wenn Mode „game“ ist.</summary>
        public string Style { get; set; } = "";
        public string World { get; set; } = "";
        public bool Dark { get; set; }
        /// <summary>Die beiden Leuchtfarben im Dark Mode („#RRGGBB“, leer = die vom Spiel).</summary>
        public string InkA { get; set; } = "";
        public string InkB { get; set; } = "";
        /// <summary>Nur „normal“: Grund (leer = schwarz) und Rand (leer = keiner) als „#RRGGBB“ oder Farbverlauf (Schlüssel aus Schemes).</summary>
        public string Ground { get; set; } = "";
        public string Rim { get; set; } = "";
        /// <summary>Farbe des Symbols („#RRGGBB“, leer = von selbst).</summary>
        public string Symbol { get; set; } = "";

        public RingLook Copy() => (RingLook)MemberwiseClone();
        internal void Fix()
        {
            Mode ??= "isle"; Style ??= ""; World ??= ""; InkA ??= ""; InkB ??= ""; Ground ??= ""; Rim ??= ""; Symbol ??= "";
        }
    }

    /// <summary>Geburtstag oder anderer wichtiger Tag, der jedes Jahr wiederkommt (Einstellungen › Jahreszeiten & Tage). Bleibt auf dem PC.</summary>
    public sealed class OwnDay
    {
        public string Name { get; set; } = "";
        /// <summary>Eigener Geburtstag: mit Konfetti und Lichtring.</summary>
        public bool Me { get; set; }
        /// <summary>true = Geburtstag, false = anderer Tag.</summary>
        public bool Birthday { get; set; } = true;
        public int Day { get; set; }
        public int Month { get; set; }
        /// <summary>Geburtsjahr bzw. Jahr des Ereignisses; 0 = nicht angegeben.</summary>
        public int Year { get; set; }
        /// <summary>Zeichnung bei anderen Tagen: „hearts“, „confetti“, „stars“ oder „candle“ (stiller Tag).</summary>
        public string Look { get; set; } = "hearts";
    }

    /// <summary>Eigenes Farbschema für Licht-Effekte und Warte-Animationen: Name und 2–5 Farben (Hex).</summary>
    public sealed class ColorScheme
    {
        public string Name { get; set; } = "";
        public List<string> Colors { get; set; } = new List<string>();
    }

    /// <summary>
    /// App-Profil: Ist eine der Apps 3 s im Vordergrund, gilt das Profil – andere erste Seite beim Aufklappen
    /// und andere zurückgehaltene Hinweise (wie beim Fokus). Die übrige Seitenreihenfolge bleibt.
    /// </summary>
    public sealed class AppProfile
    {
        public string Name { get; set; } = "";
        public bool On { get; set; }
        /// <summary>Programmnamen ohne .exe, z. B. "code", "WindowsTerminal".</summary>
        public List<string> Apps { get; set; } = new List<string>();
        /// <summary>Seite beim Aufklappen ("" = wie sonst).</summary>
        public string FirstPage { get; set; } = "";
        /// <summary>Zurückgehaltene Hinweis-Arten (wie FocusHold).</summary>
        public List<string> Hold { get; set; } = new List<string>();

        /// <summary>Unter Windows nur noch zum Übernehmen in die Modi (Services/Modi.cs).</summary>
        public static List<AppProfile> Defaults() => new List<AppProfile>
        {
#if MACOS
            new AppProfile { Name = "Coding", Apps = new List<string> { "Code", "Xcode", "Terminal", "iTerm2", "Rider", "IntelliJ IDEA" }, FirstPage = "github" },
            new AppProfile { Name = "Browser", Apps = new List<string> { "Safari", "Google Chrome", "Firefox", "Arc", "Brave Browser" }, FirstPage = "player" },
            new AppProfile { Name = "Spielen", Apps = new List<string> { "Steam", "steam_osx" }, Hold = new List<string> { "message", "download", "github", "claude", "reminder", "device", "copy", "other" } },
#elif LINUX
            new AppProfile { Name = "Coding", Apps = new List<string> { "code", "rider", "idea", "gnome-terminal-server", "konsole", "kitty", "alacritty" }, FirstPage = "github" },
            new AppProfile { Name = "Browser", Apps = new List<string> { "firefox", "chrome", "chromium", "brave" }, FirstPage = "player" },
            new AppProfile { Name = "Spielen", Apps = new List<string> { "steam", "steamwebhelper" }, Hold = new List<string> { "message", "download", "github", "claude", "reminder", "device", "copy", "other" } },
#else
            new AppProfile { Name = "Coding", Apps = new List<string> { "code", "devenv", "rider64", "idea64", "WindowsTerminal", "pwsh", "powershell", "cmd" }, FirstPage = "github" },
            new AppProfile { Name = "Browser", Apps = new List<string> { "chrome", "msedge", "firefox", "brave", "opera" }, FirstPage = "player" },
            new AppProfile { Name = "Spielen", Apps = new List<string> { "steam", "EpicGamesLauncher" }, Hold = new List<string> { "message", "download", "github", "claude", "reminder", "device", "copy", "other" } },
#endif
        };
    }

    public sealed partial class Settings
    {
        public bool IdlePill { get; set; } = true;
        public bool HideInFullscreen { get; set; } = true;
        public bool ShowVolume { get; set; } = true;
        public bool ShowClipboard { get; set; } = true;
        public bool ShowCapsLock { get; set; } = true;
        public bool ShowBluetooth { get; set; } = true;
        public bool ShowPrivacy { get; set; } = true;
        /// <summary>Vorschau nach einem Bildschirmfoto (Snipping Tool, Win+Druck, ShareX …).</summary>
        public bool ShowScreenshots { get; set; } = true;
        /// <summary>Auf die Island gezogene Dateien, Bilder und Texte landen in der Ablage.</summary>
        public bool ShelfDrop { get; set; } = true;
        /// <summary>Eingeschaltete Erweiterungen (Dateiname im Ordner „Erweiterungen“).</summary>
        public List<string> Extensions { get; set; } = new List<string>();
        /// <summary>Schon gemeldete Erweiterungen (Hinweis „neue Erweiterung gefunden“ nur einmal).</summary>
        public List<string> ExtensionsSeen { get; set; } = new List<string>();
        /// <summary>Im Leerlauf nach ein paar Sekunden nach oben wegfahren.</summary>
        public bool AutoHide { get; set; } = true;
        /// <summary>Auch ausblenden, während Musik, Timer oder Downloads laufen.</summary>
        public bool HideWithActivities { get; set; } = true;
        /// <summary>Sekunden bis zum Ausblenden.</summary>
        public double HideDelay { get; set; } = 3;
        /// <summary>Größe der Island (1 = normal).</summary>
        public double Scale { get; set; } = 1;
        /// <summary>Größe der großen (aufgeklappten) Island: 0,75 klein · 0,85 mittel · 1 groß.</summary>
        public double PageScale { get; set; } = 0.8;
        /// <summary>Breite der großen Island im Verhältnis zur Höhe: 1 normal · 1,15 breit · 1,3 extra breit.</summary>
        public double PageWide { get; set; } = 1.3;
        /// <summary>Seitensymbole oben in der großen Island farbig (sonst alle weiß).</summary>
        public bool NavIconsColor { get; set; } = true;
        /// <summary>Schrift in den Seiten der großen Island – unabhängig von deren Größe (1 = wie entworfen).</summary>
        public double PageFont { get; set; } = 1.2;
        /// <summary>Stil der Seiten: „clean“ = aufgeräumt (weniger, größer) · „full“ = ausführlich.</summary>
        public string PageStyle { get; set; } = "clean";
        /// <summary>Pro Seite eigene Schrift / eigener Stil (Schlüssel wie in Pages).</summary>
        public Dictionary<string, PageLook> PageLooks { get; set; } = new Dictionary<string, PageLook>();
        /// <summary>Animation, wenn etwas fertig ist (Claude, Timer, Download): off, glow, bounce, both.</summary>
        public string DoneAnimation { get; set; } = "both";
        /// <summary>Bei welchen Ereignissen die Animation läuft (claude, timer, download, copy, message, device).</summary>
        public List<string> AnimEvents { get; set; } = new List<string> { "claude", "timer", "download", "copy" };
        /// <summary>Animation pro Ereignis: off, app (Island wird länger: App-Symbol + Inhalt), glow, bounce, both.</summary>
        public Dictionary<string, string> AnimModes { get; set; }
        /// <summary>Licht-Effekt bei „Licht“: ring (Rahmen pulsiert), orbit (Licht läuft einmal um die Island), halo (weicher Schein), shine (Glanz zieht durch).</summary>
        public string GlowStyle { get; set; } = "orbit";
        /// <summary>Licht-Effekt pro Ereignis (leer/fehlt = der allgemeine GlowStyle).</summary>
        public Dictionary<string, string> GlowStyles { get; set; } = new Dictionary<string, string>();
        /// <summary>Hinweis-Design (alter Name „AlertSize“ bleibt für die Kompatibilität): small, normal, ios, minimal, glow.</summary>
        /// <summary>Design der Hinweise: small (klein), normal (groß), ios (Mitteilung), minimal, glow (leuchtend).</summary>
        public string AlertSize { get; set; } = "small";
        /// <summary>Pille bleibt genau in der Mitte, auch wenn rechts der kleine Kreis erscheint.</summary>
        public bool IslandFixedCenter { get; set; } = true;
        /// <summary>Wie Hinweise erscheinen: slide (sanft hineinschieben), morph (Apple-Tropfen mit Federn), none (ohne).</summary>
        public string AlertMotion { get; set; } = "slide";
        /// <summary>Clean-Modus: alle Animationen ruhig und schlicht (kein Federn, Hüpfen nur als sanfter Puls, dünnes Licht).</summary>
        public bool CleanAnim { get; set; }
        /// <summary>Wie stark die Island bei „Hüpfen“ federt: off (gar nicht), soft (kleiner Puls), clear (deutlich, mit Nachfedern). Gilt auch im Clean-Stil.</summary>
        public string HopMode { get; set; } = "clear";
        /// <summary>Design „Pro“ der Island (siehe Ui.Pro).</summary>
        public bool DesignPro { get; set; }
        /// <summary>Reihenfolge, wenn mehrere Hinweise gleichzeitig kommen (oben = zuerst; höhere Priorität unterbricht).</summary>
        public List<string> AlertPriority { get; set; } = new List<string> { "call", "message", "claude", "reminder", "timer", "download", "device", "copy", "github", "other" };
        /// <summary>Mehrere Hinweise gleichzeitig: weitere erscheinen als kleine Pillen unter der Island (sonst nacheinander).</summary>
        public bool AlertStack { get; set; } = true;
        /// <summary>Weitere Hinweise seitlich neben der Island statt darunter.</summary>
        public bool AlertStackSide { get; set; }
        /// <summary>Zuletzt gewählte Timer-Dauer in Sekunden.</summary>
        public int LastTimerSeconds { get; set; } = 300;
        /// <summary>Eigene Farbe pro Ereignis (Hex, leer = Standardfarbe).</summary>
        public Dictionary<string, string> AnimColors { get; set; } = new Dictionary<string, string>();
        /// <summary>Farbschema pro Ereignis (leer/fehlt = einfarbig wie bisher): gemini, rainbow, sunset, ocean, forest, accent oder c:Name (eigenes).</summary>
        public Dictionary<string, string> AnimSchemes { get; set; } = new Dictionary<string, string>();
        /// <summary>Warte-Animation pro Wartezeit (ai, claude, work): Stil bar, rim, aurora, dots, text, circle.</summary>
        public Dictionary<string, string> WaitStyles { get; set; } = new Dictionary<string, string>();
        /// <summary>Farbschema pro Wartezeit (fehlt = Standard: KI in Gemini-Farben, sonst einfarbig).</summary>
        public Dictionary<string, string> WaitSchemes { get; set; } = new Dictionary<string, string>();
        /// <summary>Eigene Farbschemata (Name + 2–5 Farben als Hex).</summary>
        public List<ColorScheme> CustomSchemes { get; set; } = new List<ColorScheme>();
        /// <summary>Bewegtes Symbol der Laptop-Hinweise pro Ereignis: off (ruhig), slow, normal (Standard), fast.</summary>
        public Dictionary<string, string> IconMotion { get; set; } = new Dictionary<string, string>();
        /// <summary>Ablauf der Laptop-Animationen pro Ereignis (z. B. powermode = "needle,arc"); fehlt = alle Teile.</summary>
        public Dictionary<string, string> LaptopAnimParts { get; set; } = new Dictionary<string, string>();
        /// <summary>Ort der Laptop-Hinweise pro Ereignis: island (Standard), left, right (Pille am Bildschirmrand).</summary>
        public Dictionary<string, string> LaptopPlace { get; set; } = new Dictionary<string, string>();
        /// <summary>Umlauf-Look: comet (Komet mit weichem Schweif) oder line (gleichmäßiger Streifen).</summary>
        public string OrbitLook { get; set; } = "comet";
        /// <summary>Umlauf-Ende: soft (läuft weich aus und verglüht) oder close (schließt sich zum leuchtenden Rahmen).</summary>
        public string OrbitEnd { get; set; } = "soft";
        /// <summary>Licht am Rand: überall gleich, oder mit LightEach je Stelle („game“, „plain“, „ring“). OrbitLook und OrbitEnd gelten nur noch unter Linux und macOS.</summary>
        public LightLook Light { get; set; } = new LightLook();
        public bool LightEach { get; set; }
        public Dictionary<string, LightLook> Lights { get; set; } = new Dictionary<string, LightLook>();
        /// <summary>Zelda-Layouts: Was die runde Karte (oder der Himmelsbogen) zeigt: tag, wetter, akku, musik, timer, system, welt.</summary>
        public string LayoutMap { get; set; } = "tag";
        /// <summary>Layouts: freie Zeilen der Startseite mit Musik, Aufgaben und dem ersten Termin von morgen füllen.</summary>
        public bool LayoutFill { get; set; } = true;
        /// <summary>Tears of the Kingdom: der Akku als große Energiezelle auf der Startseite und der Akku-Seite.</summary>
        public bool LayoutCell { get; set; } = true;
        /// <summary>Schreine: Ist Claude fertig, spielt die ganze Island das Ende eines Schreins.</summary>
        public bool ShrineEnd { get; set; } = true;
        /// <summary>Wie viele Aufgaben Claude an diesem Tag geschafft hat („2026-12-29“): die Lichter in den Schreinen.</summary>
        public string DoneDay { get; set; } = "";
        public int DoneCount { get; set; }
        /// <summary>Layouts: Der große Player nimmt die Farben des Layouts.</summary>
        public bool LayoutPlayer { get; set; } = true;
        /// <summary>Drüberfahren mit der Maus: off, some (etwas mehr) oder more (mit Knöpfen).</summary>
        public string PeekLevel { get; set; } = "some";
        /// <summary>Wartezeit bis zum Ausfalten: now, short oder long.</summary>
        public string PeekDelay { get; set; } = "short";
        /// <summary>Zeile beim Ausfalten, wenn gerade nichts läuft: termin, wetter, akku oder datum.</summary>
        public string PeekLine { get; set; } = "termin";
        /// <summary>Zelda-Layouts: Uhr, Pins und Bedienung am Rand der runden Karte (Services/Kartenrand.cs).</summary>
        public MapRim MapRim { get; set; } = new MapRim();
        /// <summary>Eigene Merker am Rand der Karte, bleiben auf dem PC.</summary>
        public List<MapMark> MapMarks { get; set; } = new List<MapMark>();
        /// <summary>Zelda-Layouts: eigene Animationen für „hinweis“, „auf“ (Öffnen) und „teilchen“; fehlt ein Eintrag, gilt die vom Spiel.</summary>
        public Dictionary<string, LayoutAnim> LayoutAnims { get; set; } = new Dictionary<string, LayoutAnim>();
        /// <summary>Animation des Akku-Symbols beim Einstecken des Ladegeräts.</summary>
        public bool ChargeAnim { get; set; } = true;
        /// <summary>Teile der Lade-Animation: fill (Füllung läuft hoch), bolt (Blitz springt auf), shine (Lichtstreifen).</summary>
        public string ChargeAnimParts { get; set; } = "fill,bolt,shine";
        /// <summary>Tempo der Lade-Animation: slow, normal, fast.</summary>
        public string ChargeAnimSpeed { get; set; } = "normal";
        /// <summary>Farbe von Füllung und „Lädt“ beim Laden (Hex, leer = Grün).</summary>
        public string ChargeColor { get; set; }
        /// <summary>Farbverlauf statt der Ladefarbe (Schlüssel eines Farbschemas, leer = einfarbig).</summary>
        public string ChargeScheme { get; set; } = "";
        /// <summary>Feiner Rand um die Island im Farbverlauf (Schlüssel eines Farbschemas, leer = aus).</summary>
        public string IslandRim { get; set; } = "";
        /// <summary>Balken in der Akzentfarbe (Timer, Downloads …) im Farbverlauf (leer = einfarbig).</summary>
        public string AccentScheme { get; set; } = "";
        /// <summary>Zuletzt im Farbwähler übernommene Farben (höchstens 8).</summary>
        public List<string> RecentColors { get; set; } = new List<string>();
        /// <summary>Wo die Lade-Anzeige erscheint: island (in der Island), left / right (eigene Pille am Bildschirmrand oben).</summary>
        public string ChargePlace { get; set; } = "island";
        /// <summary>Notch-Modus: Die Island klebt oben am Bildschirmrand – oben flach, nur unten abgerundet (wie beim MacBook).</summary>
        public bool NotchMode { get; set; }
        /// <summary>Form der Notch: curve (oben geschwungen in den Bildschirmrand übergehend, wie beim MacBook) oder straight (gerade Seiten).</summary>
        public string NotchShape { get; set; } = "curve";
        /// <summary>Wo die Notch sitzt: center (oben mittig), left / right (in der Ecke oben links bzw. rechts).</summary>
        public string NotchCorner { get; set; } = "center";
        /// <summary>Notch-Modus: mit der Maus drüberfahren klappt die Notch auf (Übersicht).</summary>
        public bool NotchHoverOpen { get; set; } = true;
        /// <summary>Hinweis, wenn der Akku beim Laden <see cref="BatteryFullAt"/> erreicht.</summary>
        public bool BatteryFullAlert { get; set; } = true;
        /// <summary>Ab welchem Akkustand „Akku voll“ gemeldet wird (80, 90 oder 100 %).</summary>
        public int BatteryFullAt { get; set; } = 100;
        /// <summary>Restzeit („noch 3:20 h“) bzw. Zeit bis voll („voll in 45 min“) beim Laden-Hinweis und in der Akku-Kachel.</summary>
        public bool ShowBatteryTime { get; set; } = true;
        /// <summary>Warnung mit Countdown, wenn der Akku ohne Netz auf 5 % fällt.</summary>
        public bool BatteryCritical { get; set; } = true;
        /// <summary>Hinweis beim Wechsel des Energiemodus (Effizienz / Ausbalanciert / Beste Leistung) und des Energiesparmodus.</summary>
        public bool ShowPowerMode { get; set; } = true;
        /// <summary>Hinweis, wenn ein Bildschirm angeschlossen oder getrennt wird.</summary>
        public bool ShowMonitors { get; set; } = true;
        /// <summary>Neu angeschlossener Bildschirm: Island zieht mit dorthin (zurück, sobald er getrennt wird).</summary>
        public bool FollowNewMonitor { get; set; }
        /// <summary>Hinweis bei Flugmodus und Bluetooth an/aus.</summary>
        public bool ShowRadios { get; set; } = true;
        /// <summary>Eigene Tastenkürzel: Funktion → Kürzel („Ctrl+Alt+Space“, leer = aus). Fehlt eine Funktion, gilt der Standard.</summary>
        public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();
        /// <summary>Beim Verbinden mit einem WLAN dessen Namen in der Island zeigen.</summary>
        public bool ShowWifiName { get; set; } = true;
        /// <summary>Eigene Farbe pro App bei Nachrichten (App-Name → Hex).</summary>
        public Dictionary<string, string> AppColors { get; set; } = new Dictionary<string, string>();
        /// <summary>Eigene Farbe pro Gerät (Gerätename → Hex).</summary>
        public Dictionary<string, string> DeviceColors { get; set; } = new Dictionary<string, string>();
        /// <summary>Apps, von denen schon Nachrichten kamen (für die Farbliste).</summary>
        public List<string> SeenApps { get; set; } = new List<string>();
        /// <summary>Geräte, die schon verbunden waren (für die Farbliste).</summary>
        public List<string> SeenDevices { get; set; } = new List<string>();
        /// <summary>Antworten-Knopf pro App (App-Name → an/aus); fehlt = Standard (Chat-Apps an, Smartphone-Link aus).</summary>
        public Dictionary<string, bool> ReplyApps { get; set; } = new Dictionary<string, bool>();
        /// <summary>Licht beim Verbinden eines Geräts nach Akkustand färben (rot / gelb / grün).</summary>
        public bool BatteryGlow { get; set; }
        /// <summary>Unter diesem Akkustand rot (Prozent).</summary>
        public int BatteryLow { get; set; } = 20;
        /// <summary>Ab diesem Akkustand grün, dazwischen gelb (Prozent).</summary>
        public int BatteryHigh { get; set; } = 80;
        public int LayoutVersion { get; set; }
        /// <summary>Bedienelemente: "glass" = Apple Liquid Glass, "flat" = flach.</summary>
        public string Material { get; set; } = "glass";
        /// <summary>Glasfarbe der Knöpfe: "clear" (Kristall), "sapphire" oder "smoke".</summary>
        public string GlassTint { get; set; } = "clear";
        /// <summary>Akzentfarbe der Island (Regler, Häkchen, Symbole).</summary>
        public string AccentColor { get; set; } = "#0A84FF";
        /// <summary>Farbe des Spotify-Players.</summary>
        public string SpotifyColor { get; set; } = "#1ED760";
        /// <summary>Kacheln in der Übersicht, in dieser Reihenfolge (null = Standard).</summary>
        public List<string> DashboardTiles { get; set; }
        public int TilesVersion { get; set; }
        /// <summary>Seiten zum Wischen in der großen Island, in dieser Reihenfolge (bearbeitbar).</summary>
        public List<string> Pages { get; set; }
        /// <summary>Eigene Seiten mit Widgets.</summary>
        public List<WidgetPageConfig> WidgetPages { get; set; }
        public int PagesVersion { get; set; }

        // Uhr (Startseite, Uhr beim Drüberfahren, Uhr-Widget)
        // Kalender (iCal-Adressen, verschlüsselt)
        public List<string> CalendarUrls { get; set; } = new List<string>();
        public bool CalendarEnabled { get; set; } = true;
        public int CalendarRemind { get; set; } = 10;      // Minuten vorher, 0 = aus
        public bool CalendarSpeak { get; set; } = true;
        public bool CalendarAtStart { get; set; } = true;
        /// <summary>Wetter zusätzlich links auf der Kalender-Seite (früher Seite „Heute“).</summary>
        public bool CalendarWithWeather { get; set; }

        // Microsoft To Do
        public string TodoClientId { get; set; }
        public string TodoRefresh { get; set; }        // verschlüsselt (DPAPI)
        public string TodoListId { get; set; }
        public bool TodoShowAll { get; set; }
        public bool TodoReminders { get; set; } = true;
        public bool TodoSpeak { get; set; } = true;

        // KI (Gemini)
        public bool AiEnabled { get; set; } = true;
        public string GeminiKeyProtected { get; set; }   // verschlüsselt (DPAPI)
        public string GeminiModel { get; set; } = "gemini-3.5-flash-lite";
        /// <summary>Welche KI antwortet: gemini, openai (ChatGPT), grok, claude, mistral, deepseek, openrouter.</summary>
        public string AiProvider { get; set; } = "gemini";
        /// <summary>API-Schlüssel der anderen Anbieter (verschlüsselt, DPAPI).</summary>
        public Dictionary<string, string> AiKeysProtected { get; set; } = new Dictionary<string, string>();
        /// <summary>Gewähltes Modell je Anbieter (leer = Standard).</summary>
        public Dictionary<string, string> AiModelFor { get; set; } = new Dictionary<string, string>();
        public string AiTranslateTo { get; set; } = "Deutsch";
        public bool AiMiddleClickOcr { get; set; } = true;

        public bool Clock24 { get; set; } = true;
        public bool ClockSeconds { get; set; }
        /// <summary>short, long, week, numeric, off</summary>
        public string ClockDate { get; set; } = "short";
        /// <summary>bold, regular, light</summary>
        public string ClockStyle { get; set; } = "bold";
        /// <summary>medium, large, xl</summary>
        public string ClockSize { get; set; } = "large";
        public bool ClockBattery { get; set; } = true;
        public bool DashPlayer { get; set; } = true;
        /// <summary>Player auch pausiert dauerhaft erreichbar lassen.</summary>
        public bool KeepPlayer { get; set; } = true;
        /// <summary>Songtexte (LRCLIB) im Player zeigen – Zeile läuft mit dem Song mit.</summary>
        public bool Lyrics { get; set; } = true;
        /// <summary>Songtext-Zeile auch im Player der Startseite (statt Interpret).</summary>
        public bool LyricsHome { get; set; } = true;
        /// <summary>Songtext-Zeile in der kleinen Pille (statt Titel).</summary>
        public bool LyricsPill { get; set; }
        /// <summary>Schriftgröße des Songtexts auf der Startseite: 0 klein · 1 mittel · 2 groß.</summary>
        public int LyricsHomeSize { get; set; } = 1;
        /// <summary>Zwischenablage-Verlauf merken (nur im Arbeitsspeicher).</summary>
        public bool ClipHistory { get; set; } = true;
        /// <summary>Nachrichten-Verlauf merken (nur im Arbeitsspeicher, geht beim Beenden verloren).</summary>
        public bool MessageHistory { get; set; } = true;
        /// <summary>Position: Abstand von der Bildschirmmitte (X) und vom oberen Rand (Y).</summary>
        public double PosX { get; set; } = 0;
        public double PosY { get; set; } = 0;
        /// <summary>Bildschirm, auf dem die Island sitzt (z. B. „\\.\DISPLAY2“; leer = Hauptbildschirm).</summary>
        public string MonitorName { get; set; } = "";
        /// <summary>Feste Kennung desselben Bildschirms (bleibt gleich, auch wenn Windows ihm nach dem Abstecken eine neue Nummer gibt).</summary>
        public string MonitorId { get; set; } = "";
        /// <summary>Einführung schon gesehen (bestehende Einstellungsdateien zählen als gesehen, siehe Load).</summary>
        public bool IntroSeen { get; set; }

        // Katzen
        public bool ShowCats { get; set; } = true;
        /// <summary>"expanded" = nur wenn die Island groß ist, "always" = immer, "off" = aus.</summary>
        public string CatsMode { get; set; }
        public bool CatsStayVisible { get; set; } = true;
        /// <summary>Auf welcher Seite die Katzen sitzen: "left", "right" oder "" = noch nicht gewählt (schwarze Island rechts, Zelda-Layout links).</summary>
        public string CatsSide { get; set; } = "";
        /// <summary>Katzen rollen sich im Schlaf zusammen.</summary>
        public bool CatsCurl { get; set; } = true;
        /// <summary>Katzen neben der Island laufen ab und zu herum.</summary>
        public bool CatsWalk { get; set; } = true;
        /// <summary>Katzen wippen zur Musik mit (Takt aus dem Pegel), Musik weckt sie und hält sie wach.</summary>
        public bool CatsVibe { get; set; } = true;
        /// <summary>Warnen, wenn das Claude-Limit (5 Std / Woche) bei 80 % bzw. 95 % ist.</summary>
        public bool ClaudeLimitWarn { get; set; } = true;
        /// <summary>Seite „Büro“ in der Island öffnen, sobald ein Chat eine Erlaubnis braucht.</summary>
        public bool OfficeOnPermission { get; set; }
        /// <summary>Antippen von Claude (Pille, Kreis, „ist fertig“) öffnet das Büro statt der einfachen großen Ansicht.</summary>
        public bool OfficeOnTap { get; set; } = true;
        /// <summary>Claude-Büro zusätzlich in einem eigenen Fenster am Bildschirmrand: „off“, „right“, „left“ oder „bottom“. Zu sehen nur, solange Chats laufen.</summary>
        public string OfficeDock { get; set; } = "off";
        /// <summary>Größe eines Kunst-Pixels bei 100 % Windows-Skalierung: 2 klein, 3 normal, 4 groß.</summary>
        public int OfficeSize { get; set; } = 3;
        /// <summary>Büro einklappen, wenn die Maus weg ist (dann schauen nur die Köpfe heraus).</summary>
        public bool OfficeFold { get; set; } = true;
        /// <summary>Büro ausklappen, wenn jemand eine Erlaubnis braucht.</summary>
        public bool OfficeOpenOnAsk { get; set; } = true;
        /// <summary>Fertige Chats stellen sich vor deinem Büro an, bis du sie antippst.</summary>
        public bool OfficeQueue { get; set; } = true;

        // ---- Obsidian: auf die Island gezogene Texte / Dateien landen in einer Notiz ----
        public bool ObsidianEnabled { get; set; }
        /// <summary>Vault-Ordner ("" = der zuletzt in Obsidian geöffnete).</summary>
        public string ObsidianVault { get; set; } = "";
        /// <summary>"folder" = je Eintrag eine Datei im Inbox-Ordner (ObsidianFolder), "daily" = Tagesnotiz, "note" = feste Notiz (ObsidianNote).</summary>
        public string ObsidianTarget { get; set; } = "folder";
        /// <summary>Inbox-Ordner im Vault ("" = automatisch, z. B. „00 Inbox“).</summary>
        public string ObsidianFolder { get; set; } = "";
        public string ObsidianNote { get; set; } = "Eingang";
        /// <summary>Uhrzeit vor jeden Eintrag schreiben.</summary>
        public bool ObsidianTime { get; set; } = true;

        /// <summary>Akku von Logitech-Maus/-Tastatur lesen (HID++) und bei wenig Akku warnen.</summary>
        public bool LogitechEnabled { get; set; } = true;
        /// <summary>Unter wie viel Prozent Akku gewarnt wird (danach nochmal bei 5 %).</summary>
        public int LogitechWarnAt { get; set; } = 15;

        /// <summary>Laune der Katzen hängt von Tageszeit und Wetter ab.</summary>
        public bool CatsMoodAuto { get; set; } = true;
        public List<CatConfig> Cats { get; set; } = new List<CatConfig>();
        /// <summary>Eigene Begleiter statt Katzen: Ordnername unter Erweiterungen\Begleiter (leer = Katzen).</summary>
        public string CompanionPack { get; set; } = "";

        // Claude Code: zeigt in der Island, was Claude gerade macht (über Hooks)
        public bool ClaudeEnabled { get; set; } = true;

        // Wetter (Open-Meteo). Leerer Ort = Windows-Standort
        public bool WeatherEnabled { get; set; } = true;
        public string WeatherCity { get; set; } = "";
        /// <summary>Ohne Stadt den Windows-Standort benutzen (nur auf Wunsch).</summary>
        public bool WeatherUseLocation { get; set; }

        // Weltuhr (null = Standard-Städte beim ersten Start)
        public List<WorldCity> WorldClocks { get; set; }

        // Kurzbefehle (null = Standard-Liste beim ersten Start)
        public List<ShortcutConfig> Shortcuts { get; set; }

        // Downloads + Windows-Mitteilungen
        public bool ShowDownloads { get; set; } = true;
        public bool MirrorNotifications { get; set; } = true;
        /// <summary>Antworten aus der Island bei WhatsApp/Discord-DMs direkt absenden (sonst nur in den Chat einfügen).</summary>
        public bool ReplyAutoSend { get; set; } = true;
        /// <summary>Wenn möglich unsichtbar senden (Chat ist in der App schon offen, App hat einen Senden-Knopf) – ohne das Fenster nach vorn zu holen.</summary>
        public bool ReplyBackground { get; set; } = true;
        /// <summary>Nach dem Senden zurück zum vorherigen Fenster (App wieder minimieren, wenn sie es vorher war).</summary>
        public bool ReplyReturn { get; set; } = true;

        // Discord (eigene Anwendung aus dem Developer Portal; wird nur lokal gespeichert)
        public bool DiscordEnabled { get; set; }
        public string DiscordClientId { get; set; } = "";
        // Geheimnisse liegen verschlüsselt in *Enc (Windows: DPAPI, Linux/macOS: AES mit eigenem Schlüssel);
        // die alten Klartext-Felder werden beim Laden einmalig übernommen und danach nicht mehr geschrieben.
        public string DiscordClientSecretEnc { get; set; }
        [JsonIgnore] public string DiscordClientSecret { get => Dec(DiscordClientSecretEnc, 0); set => DiscordClientSecretEnc = Enc(value, 0); }
        [JsonPropertyName("DiscordClientSecret"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string DiscordClientSecretOld { get => null; set { if (!string.IsNullOrEmpty(value)) DiscordClientSecret = value; } }
        public string DiscordAccessTokenEnc { get; set; }
        [JsonIgnore] public string DiscordAccessToken { get => Dec(DiscordAccessTokenEnc, 1); set => DiscordAccessTokenEnc = Enc(value, 1); }
        [JsonPropertyName("DiscordAccessToken"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string DiscordAccessTokenOld { get => null; set { if (!string.IsNullOrEmpty(value)) DiscordAccessToken = value; } }
        public string DiscordRefreshTokenEnc { get; set; }
        [JsonIgnore] public string DiscordRefreshToken { get => Dec(DiscordRefreshTokenEnc, 2); set => DiscordRefreshTokenEnc = Enc(value, 2); }
        [JsonPropertyName("DiscordRefreshToken"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string DiscordRefreshTokenOld { get => null; set { if (!string.IsNullOrEmpty(value)) DiscordRefreshToken = value; } }
        public DateTime DiscordTokenExpires { get; set; }

        // Microsoft Teams (lokale Drittanbieter-API, Token kommt von Teams nach der Kopplung)
        public bool TeamsEnabled { get; set; }
        public string TeamsTokenEnc { get; set; }
        [JsonIgnore] public string TeamsToken { get => Dec(TeamsTokenEnc, 3); set => TeamsTokenEnc = Enc(value, 3); }
        [JsonPropertyName("TeamsToken"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string TeamsTokenOld { get => null; set { if (!string.IsNullOrEmpty(value)) TeamsToken = value; } }

        // AirPods (früher eigene App „AirPods Companion“, jetzt fest eingebaut)
        /// <summary>AirPods-Funktionen (Akku-Karte, Ohrerkennung, WPods). Aus = AirPods gelten als normale Kopfhörer.</summary>
        public bool AirPodsEnabled { get; set; } = false;
        /// <summary>Einmalige Umstellungen (1 = Gerät verbunden mit Licht, Kopfhörer statt AirPods als Standard).</summary>
        public int FeatureVersion { get; set; }
        public bool AirPodsAutoPause { get; set; } = true;
        public bool AirPodsAutoResume { get; set; } = true;
        public bool AirPodsAutoSwitch { get; set; } = true;
        public bool AirPodsSwitchCommunications { get; set; }
        public bool AirPodsPopup { get; set; } = true;
        public bool AirPodsLowBattery { get; set; } = true;
        /// <summary>Signalstärke-Grenze in dBm: -55 nah, -65 normal, -75 weit.</summary>
        public int AirPodsRssi { get; set; } = -65;
        public string AirPodsNameFilter { get; set; } = "AirPods";
        public bool AirPodsImported { get; set; }
        /// <summary>Über WPods direkt mit den AirPods sprechen (ANC, Konversationserkennung, genaue Prozente).</summary>
        public bool AirPodsAap { get; set; } = true;
        /// <summary>„Insel übernimmt“: eigener Kanal statt zusammen mit wair-pods (dessen Mikrofon-Modi und Mixer sind dann aus).</summary>
        public bool AirPodsTakeOver { get; set; }
        /// <summary>Kurzer Hinweis, wenn du am Stiel oder per Kürzel die Geräuschkontrolle umschaltest.</summary>
        public bool AirPodsModeHint { get; set; } = true;
        /// <summary>Einmal gefragt, ob die Island die AirPods zeigen soll (wair-pods lief, Funktion war aus).</summary>
        public bool AirPodsOffered { get; set; }
        /// <summary>Modellnummer der zuletzt verbundenen eigenen AirPods – damit nur dein Case die Karte öffnet.</summary>
        public int AirPodsOwnModel { get; set; }

        // Spotify (eigene App aus dem Spotify Developer Dashboard; nur lokal gespeichert)
        public string SpotifyClientId { get; set; } = "";
        public string SpotifyAccessTokenEnc { get; set; }
        [JsonIgnore] public string SpotifyAccessToken { get => Dec(SpotifyAccessTokenEnc, 4); set => SpotifyAccessTokenEnc = Enc(value, 4); }
        [JsonPropertyName("SpotifyAccessToken"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string SpotifyAccessTokenOld { get => null; set { if (!string.IsNullOrEmpty(value)) SpotifyAccessToken = value; } }
        public string SpotifyRefreshTokenEnc { get; set; }
        [JsonIgnore] public string SpotifyRefreshToken { get => Dec(SpotifyRefreshTokenEnc, 5); set => SpotifyRefreshTokenEnc = Enc(value, 5); }
        [JsonPropertyName("SpotifyRefreshToken"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string SpotifyRefreshTokenOld { get => null; set { if (!string.IsNullOrEmpty(value)) SpotifyRefreshToken = value; } }
        public DateTime SpotifyTokenExpires { get; set; }

        // GitHub: Token der GitHub CLI (gh) oder ein eigener (verschlüsselt)
        /// <summary>GitHub-Anbindung an (wirkt nur mit Token).</summary>
        public bool GitHubEnabled { get; set; } = true;
        public string GitHubTokenEnc { get; set; }
        [JsonIgnore] public string GitHubToken { get => Dec(GitHubTokenEnc, 6); set => GitHubTokenEnc = Enc(value, 6); }
        /// <summary>Welche GitHub-Ereignisse als Hinweis kommen (die übrigen nur auf der Seite): ci, pr, review, ownrelease, issue, comment, release.</summary>
        public List<string> GitHubAlerts { get; set; } = new List<string> { "ci", "pr", "review", "ownrelease" };
        /// <summary>Laufende CI-Läufe als Pille mit Ring.</summary>
        public bool GitHubCiPill { get; set; } = true;

        // Systemmonitor
        /// <summary>Hinweis, wenn CPU oder Arbeitsspeicher länger als eine Minute über 90 % liegen.</summary>
        public bool SysWarn { get; set; } = true;

        // Fokus-Modus
        /// <summary>Was während Fokus zurückgehalten wird (Hinweis-Arten): message, download, github, claude, reminder, device, copy, other.</summary>
        public List<string> FocusHold { get; set; } = new List<string> { "message", "download", "github" };
        /// <summary>Fokus automatisch während einer Pomodoro-Fokusrunde.</summary>
        public bool FocusWithPomodoro { get; set; } = true;
        /// <summary>Zuletzt gewählte Fokus-Dauer in Minuten (0 = ohne Ende).</summary>
        public int FocusMinutes { get; set; } = 25;
        /// <summary>Modi (Nicht stören, Arbeiten, Lernen …). null = noch nie geladen, ModeRules.Migrate füllt sie.</summary>
        public List<IslandMode> Modes { get; set; }
        /// <summary>1 = Fokus und App-Profile sind übernommen.</summary>
        public int ModesVersion { get; set; }
        /// <summary>Personen, die durchkommen, je Modus. Getrennt gespeichert: Namen gehören in keine Sicherung.</summary>
        public Dictionary<string, List<string>> ModePeople { get; set; } = new Dictionary<string, List<string>>();
        /// <summary>Zuletzt von Hand eingeschalteter Modus (Kürzel „Modus an / aus“).</summary>
        public string LastMode { get; set; } = "arbeit";

        // ---- Werkzeuge (2.3) ----
        /// <summary>Terminal-Seite: "powershell" oder "cmd".</summary>
        public string TerminalShell { get; set; } = "powershell";
        /// <summary>Datei ziehen + Maus schütteln → Ablage erscheint unter dem Mauszeiger.</summary>
        public bool ShakeShelf { get; set; } = true;
        /// <summary>Beim Ziehen auf die Island: Flächen Ablage · Teilen · Umwandeln.</summary>
        public bool DropTools { get; set; } = true;
        /// <summary>Mauszeiger-Effekt nahe der Island: "" = aus, "radar", "glow", "particles".</summary>
        public string PointerFx { get; set; } = "";
        /// <summary>Teleprompter: Text, Tempo (Zeilen pro Sekunde-Faktor) und „folgt der Stimme“.</summary>
        public string PrompterText { get; set; } = "";
        public double PrompterSpeed { get; set; } = 1.0;
        public bool PrompterVoice { get; set; }
        public double PrompterSize { get; set; } = 17;
        /// <summary>Countdowns (Seite „Countdown“), der nächste als kleiner Ring neben der Island; am Tag selbst ein Hinweis.</summary>
        public List<CountdownItem> Countdowns { get; set; } = new List<CountdownItem>();
        public bool CountdownPill { get; set; } = true;
        /// <summary>Ab so vielen Tagen vorher bekommt auch ein weiterer Countdown einen Ring.</summary>
        public int CountdownSoonDays { get; set; } = 3;
        /// <summary>Jahreszeiten, Feiertage und eigene Tage an der Island zeigen (Services/Festtage.cs).</summary>
        public bool SeasonsOn { get; set; } = true;
        /// <summary>Einzeln abgewählte Jahreszeiten und Feiertage (Schlüssel aus Feste.All).</summary>
        public List<string> SeasonsOff { get; set; } = new List<string>();
        /// <summary>Wie viel sich bewegt: „dezent“, „normal“ oder „viel“.</summary>
        public string SeasonStrength { get; set; } = "dezent";
        /// <summary>Katzen ziehen passende Kostüme an (das eigene Zubehör bleibt gespeichert).</summary>
        public bool SeasonCats { get; set; } = true;
        /// <summary>Das Claude-Büro schmückt sich im Winter, an Weihnachten, Silvester und Halloween.</summary>
        public bool SeasonOffice { get; set; } = true;
        /// <summary>Zelda-Layout der Island („himmel“, „wild“, „zwie“, leer = aus) und ob er im Dark Mode läuft (Services/Spielstile.cs).</summary>
        public string GameStyle { get; set; } = "";
        public bool GameDark { get; set; } = false;
        /// <summary>Serie „Zelda Pro“: das Layout ruhig und gedeckt, mit Tageslinie (nur Spiele mit GameStyle.Pro).</summary>
        public bool GamePro { get; set; } = false;
        /// <summary>Welt je Layout (Spiel → Welt aus Services/Spielwelten.cs) und wie sie wechselt („fest“, „tag“, „wetter“); fehlt etwas, gilt die erste Welt und „fest“.</summary>
        public Dictionary<string, string> GameWorld { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> GameChange { get; set; } = new Dictionary<string, string>();
        /// <summary>Wie oft sich im Layout von selbst etwas bewegt: „dezent“ (alle 10 Minuten), „normal“ (5) oder „viel“ (2).</summary>
        public string GameDeco { get; set; } = "dezent";
        /// <summary>Eigene Leuchtfarben im Dark Mode je Stil („#RRGGBB #RRGGBB“, „-“ = die vom Spiel); fehlt der Stil, gelten seine eigenen.</summary>
        public Dictionary<string, string> GameInk { get; set; } = new Dictionary<string, string>();
        /// <summary>Gewohnte Island in den Farben eines Spiels („wild“, „himmel“, „zwie“, mit Welt „wild:gerudo“) und mit seinen Animationen; leer = aus (Services/Stilfarben.cs).</summary>
        public string PlainColors { get; set; } = "";
        public string PlainAnims { get; set; } = "";
        /// <summary>Kratzbaum: „match“ = passend zum Stil, „wood“ = immer Holz.</summary>
        public string CatTree { get; set; } = "match";
        public bool FeastsChristian { get; set; } = true;
        public bool FeastsMuslim { get; set; } = false;
        public bool FeastsJewish { get; set; } = false;
        /// <summary>Muslimische Termine verschieben: −1, 0 oder +1 Tag.</summary>
        public int MuslimShift { get; set; } = 0;
        public List<OwnDay> OwnDays { get; set; } = new List<OwnDay>();
        /// <summary>Verlauf der Hinweise von heute auf der Seite „Hinweise“ (nur im Arbeitsspeicher).</summary>
        public bool HintLog { get; set; } = true;
        /// <summary>Freie Tage: Bundesland („BY“, leer = noch nicht gewählt, dann erscheint nichts).</summary>
        public string FreeLand { get; set; } = "";
        /// <summary>Am Vortag als Ring und um 18 Uhr als Hinweis zeigen.</summary>
        public bool FreeRing { get; set; } = true;
        /// <summary>Schulferien laden (OpenHolidays, einmal im Monat). Aus, solange nicht eingeschaltet.</summary>
        public bool FreeSchool { get; set; } = false;
        public bool FreeBridge { get; set; } = true;
        /// <summary>Tag, an dem „Morgen frei“ schon kam (yyyy-MM-dd).</summary>
        public string FreeShown { get; set; } = "";
        /// <summary>So viele Tage vorher erscheint ein eigener Tag als Ring; 0 = nie.</summary>
        public int OwnDaySoon { get; set; } = 3;
        /// <summary>Tag, an dem der Hinweis auf eigene Tage schon kam (yyyy-MM-dd).</summary>
        public string OwnDayShown { get; set; } = "";
        /// <summary>Ringe neben der Island: höchstens so viele (1–8) und auf welcher Seite („right“, „left“, „alternate“).</summary>
        public int RingMax { get; set; } = 8;
        public string RingSide { get; set; } = "right";
        /// <summary>Hinweise im passenden Kreis zeigen statt in der Island; Stil „wide“, „big“ oder „light“; Arten (RingRules.Kinds), die trotzdem in die Island kommen.</summary>
        public bool RingHints { get; set; } = true;
        public string RingHintStyle { get; set; } = "wide";
        public List<string> RingHintMain { get; set; } = new List<string>();
        /// <summary>Stil und Farben aller Kreise und die Ausnahmen je Art (Schlüssel aus IslandWindow.LiveKinds).</summary>
        public RingLook RingLook { get; set; } = new RingLook();
        public Dictionary<string, RingLook> RingLooks { get; set; } = new Dictionary<string, RingLook>();
        /// <summary>Rangfolge dessen, was gerade läuft (Schlüssel aus IslandWindow.LiveKinds, oben = am wichtigsten).</summary>
        public List<string> LiveRank { get; set; } = new List<string> { "call", "claude", "music", "memo", "timer", "stopwatch", "focus", "github", "other", "countdown" };
        /// <summary>Platz pro Eintrag: „auto“ (Island oder Ring), „ring“ (immer Ring), „off“. Fehlt er, gilt StartsInRing.</summary>
        public Dictionary<string, string> LivePlace { get; set; } = new Dictionary<string, string>();
        /// <summary>Startet ohne eigene Wahl im kleinen Kreis statt auf der Island: Claude, Musik und Countdown (passend zu Activity.PreferBubble).</summary>
        public static bool StartsInRing(string key) => key is "claude" or "music" or "countdown";
        /// <summary>Eigene Seite pro Eintrag („left“ oder „right“); fehlt er, gilt RingSide.</summary>
        public Dictionary<string, string> LiveSide { get; set; } = new Dictionary<string, string>();
        /// <summary>Tag, an dem der Hinweis „Heute ist …“ schon kam (yyyy-MM-dd), damit er nur einmal erscheint.</summary>
        public string CountdownShown { get; set; } = "";
        /// <summary>Warnt vor Regen oder Gewitter in den nächsten 30 Minuten (Open-Meteo, alle 15 Minuten).</summary>
        public bool RainAlert { get; set; } = true;
        /// <summary>Beim Ziehen auf die Island: Fläche „Aufs Handy“ (QR-Code, Download über das eigene WLAN).</summary>
        public bool PhoneShare { get; set; } = true;
        /// <summary>App-Profile: Startseite und Hinweis-Filter je nach App im Vordergrund.</summary>
        public bool ProfilesOn { get; set; }
        public List<AppProfile> Profiles { get; set; } = AppProfile.Defaults();
        /// <summary>Minimierte Fenster als Blasen neben der Island.</summary>
        public bool AppBubbles { get; set; }
        /// <summary>Ruhe-Player: Vollbild mit Cover und Uhr, wenn Musik läuft und niemand am PC ist.</summary>
        public bool IdlePlayer { get; set; }
        public int IdlePlayerMinutes { get; set; } = 3;
        /// <summary>Last.fm-Scrobbling (eigener API-Schlüssel; Secret und Sitzung verschlüsselt).</summary>
        public bool LastFmOn { get; set; }
        public string LastFmKey { get; set; } = "";
        public string LastFmUser { get; set; } = "";
        public string LastFmSecretEnc { get; set; }
        [JsonIgnore] public string LastFmSecret { get => Dec(LastFmSecretEnc, 7); set => LastFmSecretEnc = Enc(value, 7); }
        public string LastFmSessionEnc { get; set; }
        [JsonIgnore] public string LastFmSession { get => Dec(LastFmSessionEnc, 8); set => LastFmSessionEnc = Enc(value, 8); }

#if !LINUX
        // Updates (nur die heruntergeladene EXE; Linux/macOS haben ihr eigenes UpdateCheck in Platform.cs)
        public bool UpdateCheck { get; set; } = true;
        /// <summary>self = selbst aktualisieren (mit Nachfrage), page = Release-Seite öffnen.</summary>
        public string UpdateMode { get; set; } = "self";
        public DateTime UpdateLastCheck { get; set; }
        /// <summary>„Später“ gewählt: diese Version erst am nächsten Tag wieder melden.</summary>
        public string UpdateSnoozed { get; set; } = "";
        /// <summary>Von dieser Version ging es zurück zur vorigen: nicht von selbst wieder anbieten.</summary>
        public string UpdateSkipped { get; set; } = "";
#endif

        /// <summary>Felder, die diese Version nicht kennt (die Datei stammt aus einer neueren): beim Speichern unverändert wieder mitschreiben.</summary>
        [JsonExtensionData] public Dictionary<string, JsonElement> Unknown { get; set; }

        // ---- Ver-/Entschlüsseln mit Zwischenspeicher (Secret.Unprotect wäre bei jedem Zugriff zu teuer) ----
        readonly string[] encSeen = new string[10], decCache = new string[10];

        string Dec(string enc, int slot)
        {
            if (string.IsNullOrEmpty(enc)) return "";
            if (encSeen[slot] == enc) return decCache[slot] ?? "";
            var plain = Secret.Unprotect(enc) ?? "";
            encSeen[slot] = enc; decCache[slot] = plain;
            return plain;
        }

        string Enc(string plain, int slot)
        {
            if (string.IsNullOrEmpty(plain)) { encSeen[slot] = null; decCache[slot] = null; return null; }
            if (decCache[slot] == plain && encSeen[slot] != null) return encSeen[slot];
            var enc = Secret.Protect(plain);
            encSeen[slot] = enc; decCache[slot] = plain;
            return enc;
        }

        static string FilePath => Path.Combine(Program.DataDir, "einstellungen.json");

        public static Settings Load()
        {
            Settings s = null;
#if !LINUX
            BringBack();
#endif
            try
            {
                if (File.Exists(FilePath))
                {
                    var json = File.ReadAllText(FilePath);
                    s = JsonSerializer.Deserialize<Settings>(json);
                    // wer die Island schon benutzt, bekommt die Einführung nicht ungefragt (nur über den Knopf)
                    if (s != null && !json.Contains("\"IntroSeen\"")) s.IntroSeen = true;
                }
            }
            catch (Exception ex)
            {
                // kaputte Datei: Sicherung (.bak vom letzten Speichern) nehmen und die kaputte als .bad aufheben,
                // statt alles still auf Standard zurückzusetzen und gleich zu überschreiben
                Program.Log(ex);
                try { File.Copy(FilePath, FilePath + ".bad", true); } catch { }
                try { if (File.Exists(FilePath + ".bak")) s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath + ".bak")); }
                catch (Exception ex2) { Program.Log(ex2); }
            }
            return Fix(s ?? new Settings());
        }

#if !LINUX
        // ---- Zurück zur vorigen Version und wieder her: Versionen bis 2.5 lassen beim Speichern alles weg, was sie nicht kennen ----
        /// <summary>Stand der Version, von der es zurück ging (z. B. einstellungen.2.6.0.json).</summary>
        public static string KeptPath(string version) => Path.Combine(Program.DataDir, "einstellungen." + version + ".json");

        /// <summary>Vor dem Wechsel zur älteren Version: den ganzen Stand aufheben. Wirft, wenn das nicht geht.</summary>
        public void Keep(string version)
        {
            Directory.CreateDirectory(Program.DataDir);
            File.WriteAllText(KeptPath(version), JsonSerializer.Serialize(this));
        }

        /// <summary>Aufgehobenen Stand dieser oder einer früheren Version einarbeiten und wegräumen.</summary>
        static void BringBack()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                string best = null; Version bestV = null;
                var done = new List<string>();
                foreach (var file in Directory.GetFiles(Program.DataDir, "einstellungen.*.json"))
                {
                    var name = Path.GetFileNameWithoutExtension(file);   // einstellungen.2.6.0
                    if (!Version.TryParse(name.Substring(name.IndexOf('.') + 1), out var v) || v > AppUpdate.Current) continue;   // neuere bleibt liegen, bis es wieder vorwärts geht
                    done.Add(file);
                    if (bestV == null || v > bestV) { bestV = v; best = file; }
                }
                if (best == null) return;
                Write(FillUnknown(File.ReadAllText(FilePath), File.ReadAllText(best)));
                foreach (var file in done) File.Delete(file);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Nur ergänzen, was in „now“ ganz fehlt: Was die ältere Version kannte, steht dort und gilt, auch wenn es geändert wurde.</summary>
        public static string FillUnknown(string now, string kept)
        {
            var a = JsonNode.Parse(now).AsObject();
            foreach (var (name, value) in JsonNode.Parse(kept).AsObject())
            {
                if (!a.ContainsKey(name)) { a[name] = value?.DeepClone(); continue; }
                if (a[name] is not JsonArray list || value is not JsonArray old) continue;
                // Listen mit Einträgen (z. B. Countdowns): Neues nur bei Einträgen zurückholen, die sonst gleich geblieben sind
                foreach (var e in list.OfType<JsonObject>())
                {
                    var twin = old.OfType<JsonObject>().FirstOrDefault(o => e.All(p => o.ContainsKey(p.Key) && JsonNode.DeepEquals(p.Value, o[p.Key])));
                    if (twin == null) continue;
                    foreach (var (key, v) in twin) if (!e.ContainsKey(key)) e[key] = v?.DeepClone();
                }
            }
            return a.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }
#endif

        /// <summary>Alte Fassungen anheben und Lücken füllen (nach dem Laden und beim Einspielen einer Sicherung).</summary>
        public static Settings Fix(Settings s)
        {
#if LINUX
            s.MigrateLinux();
#endif
            s.Cats ??= new List<CatConfig>();
            if (s.OfficeDock is not ("right" or "left" or "bottom" or "off")) s.OfficeDock = "off";
            s.CatsMode ??= s.ShowCats ? "expanded" : "off";
            if (s.CatsSide is not ("left" or "right")) s.CatsSide = "";
            s.PlainColors ??= ""; s.PlainAnims ??= ""; s.CatTree ??= "match";
            s.DashboardTiles ??= DashTiles.DefaultKeys();
            if (s.TilesVersion < 2)
            {
                // neue Kacheln einmalig in die Übersicht aufnehmen (vor „Einstellungen“)
                foreach (var key in new[] { "player", "apps", "clipboard", "brightness" })
                {
                    if (s.DashboardTiles.Contains(key) || s.DashboardTiles.Count >= DashTiles.Max) continue;
                    int at = s.DashboardTiles.IndexOf("settings");
                    if (at < 0) s.DashboardTiles.Add(key);
                    else s.DashboardTiles.Insert(at, key);
                }
                s.TilesVersion = 2;
            }
            if (s.TilesVersion < 3)
            {
                if (!s.DashboardTiles.Contains("airpods") && s.DashboardTiles.Count < DashTiles.Max)
                {
                    int at = s.DashboardTiles.IndexOf("settings");
                    if (at < 0) s.DashboardTiles.Add("airpods");
                    else s.DashboardTiles.Insert(at, "airpods");
                }
                s.TilesVersion = 3;
            }
            if (s.PagesVersion < 1 || s.Pages == null)
            {
                s.WidgetPages ??= new List<WidgetPageConfig>();
                if (s.WidgetPages.Count == 0)
                    s.WidgetPages.Add(new WidgetPageConfig { Id = "1", Name = "Widgets", Widgets = new List<string> { "clock", "battery", "volume", "cpu" } });
                s.Pages = new List<string> { "dashboard", "player", "w:1", "sound", "bluetooth", "downloads" };
                s.PagesVersion = 2;
            }
            if (s.PagesVersion < 2)
            {
                // AirPods-Seite → Bluetooth-Seite (zeigt die AirPods, wenn sie verbunden sind) + Downloads dazu
                int i = s.Pages.IndexOf("airpods");
                if (i >= 0) s.Pages[i] = "bluetooth";
                else if (!s.Pages.Contains("bluetooth")) s.Pages.Add("bluetooth");
                if (!s.Pages.Contains("downloads")) s.Pages.Add("downloads");
                s.PagesVersion = 2;
            }
            if (s.PagesVersion < 3)
            {
                // neue KI-Seite links neben der Übersicht
                if (!s.Pages.Contains("ai"))
                {
                    int i = s.Pages.IndexOf("dashboard");
                    s.Pages.Insert(i >= 0 ? i + 1 : 0, "ai");
                }
                s.PagesVersion = 3;
            }
            if (s.PagesVersion < 4)
            {
                // Kalender-Seite neben die Übersicht
                if (!s.Pages.Contains("calendar"))
                {
                    int i = s.Pages.IndexOf("dashboard");
                    s.Pages.Insert(i >= 0 ? i + 1 : 0, "calendar");
                }
                s.PagesVersion = 4;
            }
            if (s.PagesVersion < 5)
            {
                if (!s.Pages.Contains("todo"))
                {
                    int i = s.Pages.IndexOf("calendar");
                    s.Pages.Insert(i >= 0 ? i + 1 : Math.Min(1, s.Pages.Count), "todo");
                }
                s.PagesVersion = 5;
            }
            if (s.PagesVersion < 6)
            {
                // neue Wetter-Seite direkt hinter der Übersicht
                if (!s.Pages.Contains("weather"))
                {
                    int i = s.Pages.IndexOf("dashboard");
                    s.Pages.Insert(i >= 0 ? i + 1 : 0, "weather");
                }
                s.PagesVersion = 6;
            }
            if (s.PagesVersion < 7)
            {
                // Wetter + Kalender sind jetzt eine Seite („Heute“, Schlüssel „calendar“)
                int wi = s.Pages.IndexOf("weather");
                if (wi >= 0)
                {
                    s.Pages.RemoveAt(wi);
                    if (!s.Pages.Contains("calendar")) s.Pages.Insert(Math.Min(wi, s.Pages.Count), "calendar");
                }
                s.PagesVersion = 7;
            }
            if (s.PagesVersion < 8)
            {
                // Wetter und Kalender sind wieder getrennte Seiten (einzeln an-/abschaltbar)
                int ci = s.Pages.IndexOf("calendar");
                if (ci >= 0 && !s.Pages.Contains("weather")) s.Pages.Insert(ci, "weather");
                s.PagesVersion = 8;
            }
            if (s.PagesVersion < 9)
            {
                // neue Seite „Notiz“ hinter To Do (sonst hinten)
                if (!s.Pages.Contains("note"))
                {
                    int ti = s.Pages.IndexOf("todo");
                    s.Pages.Insert(ti >= 0 ? ti + 1 : s.Pages.Count, "note");
                }
                s.PagesVersion = 9;
            }
            if (s.PagesVersion < 10)
            {
                // neue Seite „Ablage“ hinter der Notiz (sonst hinten)
                if (!s.Pages.Contains("shelf"))
                {
                    int ni = s.Pages.IndexOf("note");
                    s.Pages.Insert(ni >= 0 ? ni + 1 : s.Pages.Count, "shelf");
                }
                s.PagesVersion = 10;
            }
            s.Extensions ??= new List<string>();
            s.ExtensionsSeen ??= new List<string>();
            s.PageLooks ??= new Dictionary<string, PageLook>();
            if (s.PageFont <= 0) s.PageFont = 1.2;
            if (string.IsNullOrEmpty(s.PageStyle)) s.PageStyle = "clean";
            s.WidgetPages ??= new List<WidgetPageConfig>();
            s.WorldClocks ??= WorldClockActivity.Defaults();
            if (!s.Pages.Contains("dashboard")) s.Pages.Insert(0, "dashboard");
            if (string.IsNullOrWhiteSpace(s.AirPodsNameFilter)) s.AirPodsNameFilter = "AirPods";
            if (s.AirPodsRssi == 0) s.AirPodsRssi = -65;
            if (s.HideDelay <= 0) s.HideDelay = 3;
            if (s.Scale <= 0) s.Scale = 1;
            if (s.PageScale <= 0 || s.LayoutVersion < 3) { s.PageScale = 1; s.LayoutVersion = 3; }
            if (s.LayoutVersion < 4)
            {
                // große Island: etwas kleiner und flacher, dafür breiter
                s.PageScale = Math.Min(s.PageScale, 0.9);
                s.PageWide = 1.15;
                s.LayoutVersion = 4;
            }
            if (s.LayoutVersion < 5)
            {
                // noch flacher: kleiner skaliert, dafür deutlich breiter
                s.PageScale = Math.Min(s.PageScale, 0.8);
                s.PageWide = Math.Max(s.PageWide, 1.3);
                s.LayoutVersion = 5;
            }
            if (s.PageWide < 1 || s.PageWide > 1.5) s.PageWide = 1.3;
            if (s.AnimModes == null)
            {
                // aus den alten Schaltern übernehmen; neue Standard-Art: „App im Vordergrund“
                s.AnimModes = new Dictionary<string, string>();
                foreach (var k in new[] { "claude", "timer", "download", "copy", "message", "device" })
                {
                    bool on = s.AnimEvents != null && s.AnimEvents.Contains(k) && s.DoneAnimation != "off";
                    s.AnimModes[k] = on ? "app" : "off";
                }
            }
            if (s.FeatureVersion < 1)
            {
                // „Gerät verbunden“ nur mit „App“ zeigte kein Licht (Geräte haben keine große App-Ansicht) → Licht dazu
                if (s.AnimModes.TryGetValue("device", out var dm) && dm == "app") s.AnimModes["device"] = "app,glow";
                // Standard sind jetzt normale Kopfhörer; die AirPods-Funktionen (mit WPods) schaltet man bei Bedarf ein
                s.AirPodsEnabled = false;
                s.FeatureVersion = 1;
            }
            s.MapRim ??= new MapRim(); s.MapRim.Fix(); s.MapMarks ??= new List<MapMark>(); s.MapMarks.RemoveAll(m => m == null);
            s.LayoutMap ??= "tag"; s.LayoutAnims ??= new Dictionary<string, LayoutAnim>();
            foreach (var k in s.LayoutAnims.Where(x => x.Value == null).Select(x => x.Key).ToList()) s.LayoutAnims.Remove(k);
            foreach (var a in s.LayoutAnims.Values) a.Fix();
            s.Light ??= new LightLook();
            if (s.FeatureVersion < 2)
            {
                // „Umlauf-Look“ und „Umlauf-Ende“ sind jetzt „Licht am Rand“; weich auslaufen heißt: von hinten nach vorne
                if (s.OrbitLook == "line") s.Light.Kind = "line";
                if (s.OrbitEnd == "close") s.Light.End = "close";
                s.FeatureVersion = 2;
            }
            if (s.FeatureVersion < 3)
            {
                // Hüpfen auch bei Nachrichten, Claude und Geräten – nur wo noch „App + Licht“ eingestellt ist, eine eigene Wahl bleibt
                foreach (var k in new[] { "message", "claude", "device" })
                    if (s.AnimModes.TryGetValue(k, out var am) && am is "app,glow" or "appglow") s.AnimModes[k] = "app,glow,bounce";
                s.FeatureVersion = 3;
            }
            if (s.HopMode is not ("off" or "soft" or "clear")) s.HopMode = "clear";
            s.Light.Fix();
            s.Lights ??= new Dictionary<string, LightLook>();
            foreach (var place in new List<string>(s.Lights.Keys))
                if (s.Lights[place] == null) s.Lights.Remove(place); else s.Lights[place].Fix();
            // neue Laptop-Ereignisse: Standard-Animation, solange noch nichts gewählt ist
            foreach (var (k, m) in new[] { ("batcrit", "glow,bounce"), ("powermode", "glow"), ("monitor", "bounce"), ("radio", "off") })
                s.AnimModes.TryAdd(k, m);
            s.IconMotion ??= new Dictionary<string, string>();
            s.LaptopAnimParts ??= new Dictionary<string, string>();
            s.LaptopPlace ??= new Dictionary<string, string>();
            s.Shortcuts ??= DynamicIsland.Shortcuts.Defaults();
            s.DiscordClientId ??= "";
            s.SpotifyClientId ??= "";
            s.GitHubAlerts ??= new List<string> { "ci", "pr", "review", "ownrelease" };
            s.FocusHold ??= new List<string> { "message", "download", "github" };
            s.AnimSchemes ??= new Dictionary<string, string>();
            s.WaitStyles ??= new Dictionary<string, string>();
            s.WaitSchemes ??= new Dictionary<string, string>();
            s.CustomSchemes ??= new List<ColorScheme>();
            s.Countdowns ??= new List<CountdownItem>();
            s.SeasonsOff ??= new List<string>();
            s.GameStyle ??= ""; s.GameDeco ??= "dezent";
            s.GameWorld ??= new Dictionary<string, string>();
            s.GameChange ??= new Dictionary<string, string>();
            s.GameInk ??= new Dictionary<string, string>();
            s.RingLook ??= new RingLook();
            s.RingLook.Fix();
            s.RingLooks ??= new Dictionary<string, RingLook>();
            foreach (var kind in new List<string>(s.RingLooks.Keys))
                if (s.RingLooks[kind] == null) s.RingLooks.Remove(kind); else s.RingLooks[kind].Fix();
            s.OwnDays ??= new List<OwnDay>();
            s.OwnDays.RemoveAll(o => o == null);
            s.MuslimShift = Math.Max(-1, Math.Min(1, s.MuslimShift));
            s.FreeLand ??= ""; s.FreeShown ??= "";
            s.LivePlace ??= new Dictionary<string, string>();
            s.LiveSide ??= new Dictionary<string, string>();
            s.RingHintMain ??= new List<string>();
            if (s.RingHintStyle is not ("wide" or "big" or "light")) s.RingHintStyle = "wide";
            s.LiveRank ??= new List<string>();
            foreach (var k in new Settings().LiveRank)
                if (!s.LiveRank.Contains(k)) s.LiveRank.Add(k);
            s.RecentColors ??= new List<string>();
            s.Countdowns.RemoveAll(c => c == null || string.IsNullOrWhiteSpace(c.Name));
            s.CustomSchemes.RemoveAll(c => c == null || string.IsNullOrWhiteSpace(c.Name));
            foreach (var c in s.CustomSchemes) c.Colors ??= new List<string>();
            s.Profiles ??= AppProfile.Defaults();
            ModeRules.Migrate(s);
            ModeRules.Fix(s);
#if !LINUX
            if (string.IsNullOrEmpty(s.UpdateMode)) s.UpdateMode = "self";
#endif
            if (s.AlertPriority != null && !s.AlertPriority.Contains("github"))
            {
                int oi = s.AlertPriority.IndexOf("other");
                s.AlertPriority.Insert(oi >= 0 ? oi : s.AlertPriority.Count, "github");
            }
            if (s.PagesVersion < 11)
            {
                // neue Seite „GitHub“ hinter der Übersicht (erscheint nur mit Token)
                if (!s.Pages.Contains("github"))
                {
                    int di = s.Pages.IndexOf("dashboard");
                    s.Pages.Insert(di >= 0 ? di + 1 : 0, "github");
                }
                s.PagesVersion = 11;
            }
            if (s.PagesVersion < 12)
            {
                // Das Claude-Büro wohnt in der Insel: Seite hinter GitHub bzw. der Übersicht (erscheint nur, wenn Claude Code verbunden ist),
                // das Fenster am Bildschirmrand gibt es nur noch auf Wunsch
                if (!s.Pages.Contains("office"))
                {
                    int oi = Math.Max(s.Pages.IndexOf("github"), s.Pages.IndexOf("dashboard"));
                    s.Pages.Insert(oi + 1, "office");
                }
                s.OfficeDock = "off";
                s.PagesVersion = 12;
            }
            return s;
        }

        public void Save()
        {
            try { Write(JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>
        /// Sicher speichern: erst in eine Hilfsdatei, dann austauschen (alte Fassung bleibt als .bak) –
        /// ein Absturz/Herunterfahren mitten im Schreiben zerstört so nie die Einstellungen.
        /// </summary>
        static void Write(string json)
        {
            Directory.CreateDirectory(Program.DataDir);
            var tmp = FilePath + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var w = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
            {
                w.Write(json);
                w.Flush();
                fs.Flush(true);
            }
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, FilePath + ".bak", true);
            else File.Move(tmp, FilePath);
#if LINUX
            // enthält Tokens: nur für den eigenen Benutzer lesbar
            try { File.SetUnixFileMode(FilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite); File.SetUnixFileMode(FilePath + ".bak", UnixFileMode.UserRead | UnixFileMode.UserWrite); } catch { }
#endif
        }
    }

#if !LINUX
    public static class Autostart
    {
        const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool Enabled
        {
            get
            {
                try { using var k = Registry.CurrentUser.OpenSubKey(Key); return k?.GetValue("DynamicIsland") != null; }
                catch { return false; }
            }
        }

        public static void Set(bool on)
        {
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey(Key);
                if (on) k.SetValue("DynamicIsland", "\"" + Environment.ProcessPath + "\"");
                else k.DeleteValue("DynamicIsland", false);
            }
            catch (Exception ex) { Program.Log(ex); }
        }
    }
#endif
}
