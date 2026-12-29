using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace DynamicIsland
{
    /// <summary>
    /// Befehle der lokalen Schnittstelle (Services/LocalApi.cs): Pillen von Skripten, Seiten, Fokus, Ablage und die Test-Befehle.
    /// Beschreibung: docs/ERWEITERUNGEN.md und docs/SPEZIFIKATION.md, Abschnitt 9.
    /// </summary>
    public partial class IslandWindow
    {
        void OnApi(string path, NameValueCollection q, string body)
        {
            if (path.StartsWith("/test")) { TestRoute(path, q); return; }
            if (path.StartsWith("/claude-limits")) { Claude.HandleLimits(body); return; }   // Statuszeile: Nutzungs-Limits
            if (path.StartsWith("/logitech")) { ShowLogitech(); return; }                       // Akku von Maus & Tastatur zeigen
            if (path.StartsWith("/focus")) { if (q["on"] == "0" || (q["on"] == null && FocusOn)) StopFocus(true); else StartFocus(int.TryParse(q["min"], out var am) ? am : -1); return; }   // Fokus an/aus: ?on=1&min=50
            if (path.StartsWith("/mode")) { if (q["on"] == "0") StopFocus(true); else if (q["name"] is string mn && ModeRules.Find(Settings, mn) is { } mo) StartMode(mo.Key, int.TryParse(q["min"], out var mm) ? mm : -1); else ToggleFocus(); return; }   // Modus: ?name=Lernen&min=50, ?on=0 beendet, ohne Namen der letzte
            if (path.StartsWith("/shelf"))   // Ablage: ?add=Pfad (mehrfach), ?text=…, ?clear=1, sonst Seite öffnen
            {
                if (q["clear"] == "1") Shelf.Clear();
                var adds = q.GetValues("add");
                if (adds != null) Shelf.AddFiles(adds);
                if (q["text"] != null) Shelf.AddText(q["text"]);
                if (q["open"] != "0") ShowShelf(); else { var sa = activities.OfType<ShelfActivity>().FirstOrDefault(); if (sa != null) Rebuild(sa); }
                return;
            }
            if (path.StartsWith("/demo"))                                                       // Demo-Modus für Aufnahmen: Medien (Titel, Cover) ausblenden
            {
                Demo = q["on"] != "0";
                foreach (var mid in new[] { mediaAct?.Id, spotifyAct?.Id }) if (mid != null) { if (Demo) hidden.Add(mid); else hidden.Remove(mid); }
                pageCache.Clear();
                Relayout();
                return;
            }
            if (path.StartsWith("/page"))                                                       // Seite öffnen (?key=weather|calendar|…|close) oder wischen (?dir=1|-1)
            {
                if (q["dir"] != null && int.TryParse(q["dir"], out int dir)) SwipePage(Math.Sign(dir));
                else if (q["key"] == "close") Collapse();
                else OpenPage(q["key"] ?? "dashboard");
                return;
            }
            if (path.StartsWith("/player") && q["app"] != null) { PickPlayerByName(q["app"]); return; }   // Player wechseln (?app=chrome|spotify|…)
            if (path.StartsWith("/settings")) { OpenSetup(q["page"]); if (q["q"] != null) setupWin?.Search(q["q"]); return; }   // Einstellungen öffnen (?page=…&q=Suche)
            if (path.StartsWith("/claude")) { Claude.Handle(body, q); return; }
            ShowRoute(path, q);
        }

        /// <summary>/test?event=… – Vorführungen und Bilder zum Prüfen; keine braucht echte Daten.</summary>
        void TestRoute(string path, NameValueCollection q)
        {
            if (q["event"] == "snap" && q["path"] is string snapPath) { SnapIsland(snapPath, q["bg"] == "none"); return; }   // nur die Island als Bild speichern (Tests, ohne Bildschirmfoto)
            if (q["event"] == "laptop")   // Laptop-Hinweise vorführen: kind=crit|mode|saver|saveroff|monitor|monoff|plane|planeoff|bt|btoff|page
            {
                switch (q["kind"]) { case "crit": ShowBatteryCritical(true); break; case "mode": ShowPowerModeAlert("performance", "efficiency"); break; case "saver": ShowEnergySaverAlert(true); break; case "saveroff": ShowEnergySaverAlert(false); break; case "monitor": ShowMonitorAlert(true); break; case "monoff": ShowMonitorAlert(false, null, 1); break; case "plane": ShowAirplaneAlert(true); break; case "planeoff": ShowAirplaneAlert(false); break; case "bt": ShowBluetoothRadioAlert(true); break; case "btoff": ShowBluetoothRadioAlert(false); break; default: ShowBattery(); break; }
                return;
            }
            if (q["event"] == "battery") { PreviewBatteryGlow(int.TryParse(q["pct"], out var bp) ? Math.Max(0, Math.Min(100, bp)) : 50); return; }   // Licht nach Akkustand vorführen
            if (q["event"] == "kraefte")   // die vier Kräfte und ihr Schwur nacheinander (erneut = stoppen); ?kind=quellteich|steilflug|felshuelle|donnerschlag|schwur nur einen, dazu ?snap=Datei&at=ms
            {
                if (q["kind"] == null) { PlayChampions(); return; }
                ShowLight(q["kind"], Ui.Teal);
                if (q["snap"] != null) { var rt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["at"], out var rat) ? rat : 900) }; rt.Tick += (s, e) => { rt.Stop(); SnapIsland(q["snap"], q["bg"] == "none"); }; rt.Start(); }
                return;
            }
            if (q["event"] == "lights") { PlayFreeLights(); return; }   // die fünf freien Lichter nacheinander (erneut = stoppen)
            if (q["event"] == "tour") { PlayAllAnimations(); return; }   // alle Animationen nacheinander (erneut = stoppen)
            if (q["event"] == "pro") { if (q["on"] == "1") { Settings.DesignPro = true; ApplySettings(); } else if (q["on"] == "0") { Settings.DesignPro = false; ApplySettings(); } else TestDesignPro(); return; }   // Design „Pro“ testen bzw. an/aus
            if (q["event"] == "stopall") { StopAllTestAnimations(); return; }   // alle Test-Animationen stoppen
            if (q["event"] == "companion")   // Begleiter vorführen: ?example=1 legt „Wüste“ an, ?costume=… zieht den Katzen Kostüme an, ?pack=Wueste|& (leer = Katzen), ?mode=always|expanded, ?side=left|right
            {
                if (q["example"] == "1") Companions.WriteExample();
                if (q["pack"] != null) Settings.CompanionPack = q["pack"];
                if (q["mode"] != null) Settings.CatsMode = q["mode"];
                if (q["side"] != null) Settings.CatsSide = q["side"] is "left" or "right" ? q["side"] : "";   // ?side=left|right (leer = noch nicht gewählt)
                if (int.TryParse(q["cats"], out var wantCats))   // ?cats=3 legt Beispiel-Katzen an (Test-Instanz ohne Katzen)
                    while (Settings.Cats.Count < Math.Min(4, wantCats))
                    {
                        var br = CatStyle.Breeds[Settings.Cats.Count % CatStyle.Breeds.Length];
                        Settings.Cats.Add(new CatConfig { Name = CatStyle.Names[Settings.Cats.Count], Breed = br.Key });
                    }
                if (q["costume"] != null)   // ?costume=desertcloak,desertsuit,goggles – reihum an die Katzen
                {
                    var cs = q["costume"].Split(',');
                    for (int ci = 0; ci < Settings.Cats.Count; ci++) Settings.Cats[ci].Accessory = cs[ci % cs.Length];
                }
                ApplySettings();
                return;
            }
            if (q["event"] == "stack") { if (q["side"] == "1") Settings.AlertStackSide = true; else if (q["side"] == "0") Settings.AlertStackSide = false; StackDemo(); return; }   // mehrere Hinweise gleichzeitig vorführen
            if (q["event"] == "net") { bool up = q["on"] != "0"; System.Threading.Tasks.Task.Run(() => NetworkSignal(up)); return; }   // Netzwerk weg/da, wie Windows es meldet: aus einem Hintergrund-Thread (?on=0|1)
            if (q["event"] == "clip") { if (q["marked"] == "1") ShowCopied("Kopiert", "Geschützt", null, null); else CopiedText(q["text"] ?? "Beispieltext"); return; }   // Kopier-Hinweis ohne echte Zwischenablage (?text=…, ?marked=1 wie vom Passwort-Manager)
            if (ToolsTest(path, q)) return;   // neue Werkzeuge (Werkzeuge.cs)
            if (q["event"] == "lyrics") { LyricsDemo(q["off"] != "1", q["open"]); return; }   // Songtext vorführen: Beispielsong ohne echte Musik (?open=home Startseite, ?open=none nichts öffnen, ?off=1 beenden)
            if (q["event"] == "github") { if (q["page"] == "1") { GitHub.FillDemo(); ShowGitHub(); } else GitHubDemo(q["fail"] == "1"); return; }   // GitHub: Lauf mit Ring und Ergebnis (?fail=1 rot), ?page=1 Seite mit Beispieldaten
            if (q["event"] == "ghalert")   // einzelner GitHub-Hinweis: kind=pr|review|comment|release
            {
                var k = q["kind"] ?? "pr";
                OnGitHubEvent(new GhEvent
                {
                    Kind = k, Key = "demo-" + k, Url = "https://github.com", Tone = k == "pr" ? "ok" : "info",
                    Title = k == "pr" ? "PR gemergt · #12" : k == "review" ? "Review angefragt · #41" : k == "comment" ? "3 neue Kommentare · insel" : "Release veröffentlicht · insel",
                    Subtitle = k == "pr" ? "insel · Systemmonitor als Seite" : k == "review" ? "tool · Dark Mode · von freund" : k == "comment" ? "Island flackert" : "v2.3.0",
                });
                return;
            }
            if (q["event"] == "system") { if (q["high"] == "1") OnSystemHigh("cpu", 0.94); else ShowSystem(); return; }   // Systemmonitor (?high=1: Warnung)
            if (q["event"] == "focus")   // Fokus: ?min=25 (0 = ohne Ende), ?stop=1 beenden, ?msg=3 Beispiel-Nachrichten schicken
            {
                if (q["stop"] == "1") { StopFocus(true); return; }
                if (int.TryParse(q["msg"], out var nm))
                {
                    for (int i = 0; i < nm; i++)
                    {
                        int n = i;
                        Alert("msg", 5, g => { g.Banner = true; g.Category = "message"; g.Glyph = ""; g.Accent = Ui.Green; g.Title = new[] { "Lena", "Max", "Team" }[n % 3]; g.Subtitle = new[] { "Kommst du später?", "Hab dir was geschickt", "Stand-up in 5 min" }[n % 3]; });
                    }
                    Alert("dl-done", 5, g => { g.Banner = true; g.Glyph = ""; g.Accent = Ui.Green; g.Title = "Download fertig"; g.Subtitle = "bericht.pdf"; });
                    return;
                }
                StartFocus(int.TryParse(q["min"], out var fm) ? fm : -1);
                if (focusAct != null && q["open"] == "1") Expand(focusAct);
                return;
            }
            if (q["event"] == "update") { ShowUpdateAlert(q["v"] ?? "9.9.9", true); return; }   // Update-Hinweis vorführen (ohne Download)
            if (q["event"] == "fluid") { FluidDemo(q["what"]); return; }   // Apple-Gesten vorführen: pull, pullsoft, swipe, swipeslow, interrupt, wiggle
            if (q["event"] == "appledesign") { RunAppleDesignTest(null); return; }   // Apple Design Test (Ergebnis in apple-design-test.txt im Datenordner)
            if (q["event"] == "style") { TestAnimStyle(q["clean"] != "0"); return; }   // Beispiel im Clean- (?clean=1) bzw. Standard-Stil (?clean=0)
            if (q["event"] == "play")   // einzelne Animation für Aufnahmen: what=bounce|claude|message|device|charge|full|wifi
            {
                switch (q["what"]) { case "bounce": Bounce(); break; case "claude": PreviewAlert("claude"); break; case "message": PreviewAlert("message"); break; case "device": PreviewAlert("device"); break; case "charge": ShowChargingAlert(true, 78); break; case "full": ShowBatteryFullAlert(Settings.BatteryFullAt); break; case "wifi": ShowWifiAlert("Mein WLAN"); break; }
                return;
            }
            if (q["event"] == "record" && q["file"] != null)   // Island als GIF aufnehmen (?file=…&secs=5&scale=1.25&fps=20&w=860) – fertig, wenn Datei.txt daneben liegt
            {
                double secs = double.TryParse(q["secs"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rs) ? rs : 5;
                double sc = double.TryParse(q["scale"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var rsc) ? rsc : 1.25;
                int fps = int.TryParse(q["fps"], out var rf) ? rf : 20;
                string file = q["file"];
                // Ausschnitt: 860 px breit um die Island (am Bildschirmrand bündig), Höhe ?h= DIP
                int pxw = int.TryParse(q["w"], out var qw) ? Math.Max(200, Math.Min(1600, qw)) : 860;   // ?w= Breite in Pixeln (seitliche Hinweise)
                double rw = pxw / sc, rh = double.TryParse(q["h"], out var qh) ? qh : 300;
                if (Height < TallH) { Height = TallH; UpdateLayout(); }   // kleines Fenster (Sparsam.cs): erst voll hoch, sonst fehlt unten etwas
                double pcx = pill.TranslatePoint(new Point(pill.ActualWidth / 2, 0), rootGrid).X;
                double dx = double.TryParse(q["dx"], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var qx) ? qx : 0;   // ?dx= Ausschnitt nach rechts schieben (Kreise)
                double rx = Math.Max(0, Math.Min(rootGrid.ActualWidth - rw, pcx + dx - rw / 2));
                var rec = new GifRecorder(rootGrid, sc, new Rect(rx, 0, Math.Min(rw, rootGrid.ActualWidth), rh), dc =>
                {
                    if (seasonWin == null || !seasonWin.IsVisible) return;   // Schnee, Lichter und Feuerwerk liegen in einem eigenen Fenster
                    var size = new Size(seasonWin.Width, seasonWin.Height);
                    dc.DrawRectangle(new VisualBrush(seasonWin.Layer) { Stretch = Stretch.None, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(size), ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(new Point(seasonWin.Left - Left - rx, seasonWin.Top - Top), size) },
                                     null, new Rect(new Point(seasonWin.Left - Left - rx, seasonWin.Top - Top), size));
                });
                rec.Start(secs, file, fps, pxw, msg => { try { System.IO.File.WriteAllText(file + ".txt", msg); } catch { } });
                return;
            }
            if (q["event"] == "set")   // Modi für Aufnahmen umschalten (?notch=0|1&autohide=0|1&corner=center|left|right&clean=0|1&pro=0|1&pagescale=0.6…1)
            {
                if (q["notch"] != null) Settings.NotchMode = q["notch"] == "1";
                if (q["autohide"] != null) Settings.AutoHide = q["autohide"] == "1";
                if (q["corner"] != null) Settings.NotchCorner = q["corner"];
                if (q["clean"] != null) Settings.CleanAnim = q["clean"] == "1";
                if (q["hop"] is "off" or "soft" or "clear") Settings.HopMode = q["hop"];
                if (q["pro"] != null) Settings.DesignPro = q["pro"] == "1";
                if (double.TryParse(q["pagescale"], NumberStyles.Float, CultureInfo.InvariantCulture, out var ps)) Settings.PageScale = ps;
                ApplySettings();
                return;
            }
            if (q["event"] == "strom") { testAc = q["ac"] switch { "1" => true, "0" => false, _ => (bool?)null }; PollPower(); return; }   // Netzteil vortäuschen: ?ac=1 an, 0 ab, ohne = wie echt
            if (q["event"] == "hold") { testHold = q["on"] != "0"; if (!testHold && expandedAct != null) collapseTimer.Start(); return; }   // Seite offen lassen, zum Fotografieren
            if (q["event"] == "weather") { Weather.FillDemo(); return; }   // erfundenes Wetter für Bilder
            if (q["event"] == "layout" && q["path"] != null) { LayoutDump(q["page"], q["tipp"], q["path"]); return; }   // Seite als Text für die Zelda-Layouts prüfen (ZeldaLayout.cs)
            if (q["event"] == "islandsnap" && q["snap"] != null)   // Island als Bild (?expand=1 große Island, ?timer=1 Beispiel-Timer, ?at=ms)
            {
                if (q["expand"] == "1") Expand(dashboard);
                if (q["timer"] == "1") Add(new TimerActivity(TimeSpan.FromMinutes(24) + TimeSpan.FromSeconds(40), "Fokus", Ui.Orange) { Host = this, Id = "demo-snap-timer" });
                var it = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["at"], out var iat) ? iat : 1200) };
                it.Tick += (s, e) => { it.Stop(); SnapIsland(q["snap"]); };
                it.Start();
                return;
            }
            if (q["event"] == "setsnap" && q["snap"] != null)   // Einstellungsseite öffnen und als Bild speichern (?page=…&snap=Datei)
            {
                OpenSetup(q["page"]);
                if (q["open"] != null) setupWin?.OpenSections(q["open"]);   // ?open=anim-charge,… klappt Zeilen auf
                var st = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                st.Tick += (s, e) => { st.Stop(); setupWin?.Snap(q["snap"]); };
                st.Start();
                return;
            }
            if (q["event"] == "glow")   // Licht-Effekt direkt vorführen (?style=orbit|halo|shine|ring, ?hop=1 hüpft dazu, ?snap=Datei&at=ms speichert ein Bild zu diesem Zeitpunkt)
            {
                if (q["alert"] != null) TestEvent(q["alert"], EventColor(q["alert"], Ui.Blue));   // ?alert=claude|message …: Hinweis dazu auslösen
                if (q["end"] != null || q["kind"] != null || q["power"] != null)   // ?end=back|once|close|off&kind=comet|line|thread|trace|squares|sparks|double&speed=slow|fast&a=%23FF0000&b=…: Licht am Rand umstellen
                {
                    Settings.LightEach = false;
                    Settings.Light = new LightLook { End = q["end"] ?? "back", Kind = q["kind"] ?? "", Speed = q["speed"] ?? "normal", A = q["a"] ?? "", B = q["b"] ?? "", Power = q["power"] ?? "normal" };
                }
                if (q["style"] != "none") Glow(Ui.Blue, q["style"] ?? "orbit", null, q["why"]);   // &why=message|ask|done|error: Licht für diesen Anlass
                if (q["hop"] == "1") Bounce();
                if (q["snap"] != null) { var st = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(int.TryParse(q["at"], out var at) ? at : 300) }; st.Tick += (s, e) => { st.Stop(); SnapIsland(q["snap"]); }; st.Start(); }   // ein Bild nach ?at= ms (Bild dauert ~1 s, darum nur eins)
                return;
            }
            if (q["event"] == "msg") { ShowMessage(q["app"] ?? "WhatsApp", q["title"] ?? "Luca", q["body"] ?? "Kommst du heute noch?", null, null); return; }   // echte Nachricht vorführen (Verlauf, App-Farbe)
            if (q["event"] == "song") { PlayerUi.TestChange = q["dir"] == "-1" ? -1 : 1; return; }   // Songwechsel-Animation im Player vorführen
            if (q["event"] == "pause") { PlayerUi.TestToggle = true; return; }   // Play/Pause-Animation im offenen Player vorführen (2,5 s)
            if (q["event"] == "usb") { ShowDeviceAlert("usb-in", "", "USB-Stick", "E: · 16,5 GB von 28,9 GB belegt", 0.57, Ui.Accent, null, battery: false, free: "12,4 GB"); return; }   // USB-Stick-Meldung vorführen
            if (q["event"] == "fg")                               // Zurückspringen prüfen: Fenster mit diesem Titel nach vorn holen
            {
                var fh = AppActivator.FindWindow(q["title"] ?? "", null);
                if (fh != IntPtr.Zero) AiNative.ForceForeground(fh);
                return;
            }
            if (q["event"] == "replyprobe")                       // prüfen, ob unsichtbares Antworten ginge (sendet nichts) → replyprobe.txt
            {
                string pa = q["app"] ?? "WhatsApp", ps = q["sender"] ?? "";
                System.Threading.Tasks.Task.Run(() =>
                {
                    var pr = BackgroundReply.Check(pa, null, ps);
                    try { System.IO.File.WriteAllText(System.IO.Path.Combine(Program.DataDir, "replyprobe.txt"), pa + " / " + ps + ": " + pr + "\nletzter Versuch: " + lastBgProbe); } catch { }
                });
                return;
            }
            if (q["event"] == "shot")   // Bildschirmfoto-Vorschau vorführen (?path=Bild, sonst Bildschirm)
            {
                var img = q["path"] != null ? LoadShot(q["path"]) : ScreenOcr.CapturePrimary();
                if (img != null && img.CanFreeze && !img.IsFrozen) img.Freeze();
                ShowScreenshot(img, q["path"]);
                return;
            }
            if (RingsTest(q["event"], q)) return;   // Ringe.cs
            if (ExtrasTest(q["event"], q)) return;   // countdown, rain, phone (Extras.cs)
            if (SchemeTestRoute(q["event"], q)) return;   // Farbschemata: scheme, aiwait (Farben.cs)
            if (q["event"] == "site") { TestSiteLogo(q["title"] ?? ""); return; }   // Webseiten-Logo für einen Fenstertitel prüfen (speichert site-logo.png)
            { var tk = q["event"] ?? "message"; TestEvent(tk, EventColor(tk, Ui.Blue)); return; }   // Ereignis-Animation vorführen (?event=claude|timer|download|copy|message|device)
        }

        /// <summary>/show und /hide: eigene Pillen von Skripten und Erweiterungen.</summary>
        void ShowRoute(string path, NameValueCollection q)
        {
            string id = "api-" + (q["id"] ?? "1");
            if (path.StartsWith("/hide"))
            {
                var a = activities.FirstOrDefault(x => x.Id == id);
                if (a != null) { a.Finished = true; Relayout(); }
                return;
            }
            if (!path.StartsWith("/show")) return;

            var g = activities.FirstOrDefault(x => x.Id == id) as GenericActivity;
            bool isNew = g == null;
            if (isNew) g = new GenericActivity { Id = id, Priority = 55 };
            g.Title = q["title"];
            g.Subtitle = q["sub"];
            g.LeftText = q["left"] ?? q["title"];
            g.RightText = q["right"];
            g.Detail = q["detail"];
            if (q["icon"] != null)
            {
                try { g.Glyph = char.ConvertFromUtf32(Convert.ToInt32(q["icon"], 16)); g.GlyphFont = Ui.IconFont; } catch { }
            }
            if (q["emoji"] != null) { g.Glyph = q["emoji"]; g.GlyphFont = Ui.EmojiFont; }
            if (q["image"] != null)   // Bild statt Symbol (Pfad zu PNG/JPG auf diesem PC)
            {
                var src = ShelfActivity.Thumb(q["image"], 96);
                g.IconFactory = src == null ? null : (Func<double, FrameworkElement>)(size => new Border
                {
                    Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.24), ClipToBounds = true,
                    Background = new ImageBrush(src) { Stretch = Stretch.UniformToFill }
                });
            }
            // Knöpfe: ?btn=E768&btn=E769 (Symbol als Hex-Code), Druck wird als Ereignis „button“ gemeldet
            string apiId = q["id"] ?? "1";
            g.Buttons.Clear();
            var btns = q.GetValues("btn");
            if (btns != null)
                for (int bi = 0; bi < Math.Min(btns.Length, 3); bi++)
                {
                    int idx = bi;
                    string glyph = "";
                    try { glyph = char.ConvertFromUtf32(Convert.ToInt32(btns[bi].Split(':')[0], 16)); } catch { }
                    g.Buttons.Add(new ActionButton(glyph, Ui.Br(Color.FromArgb(70, 255, 255, 255)), () => api.Broadcast("button", new { type = "button", id = apiId, index = idx })));
                }
            // Antippen: als Ereignis „tap“ melden; mit ?open=https://… zusätzlich die Webseite öffnen (nur http/https)
            string openTarget = q["open"];
            if (openTarget != null && !(Uri.TryCreate(openTarget, UriKind.Absolute, out var ou) && (ou.Scheme == Uri.UriSchemeHttp || ou.Scheme == Uri.UriSchemeHttps))) openTarget = null;
            g.TapAction = () =>
            {
                api.Broadcast("tap", new { type = "tap", id = apiId });
                if (string.IsNullOrWhiteSpace(openTarget)) return false;
                Open(openTarget);
                return true;
            };
            if (q["color"] != null)
            {
                try
                {
                    var c = q["color"].StartsWith("#") ? q["color"] : "#" + q["color"];
                    g.Accent = (Color)ColorConverter.ConvertFromString(c);
                }
                catch { }
            }
            if (q["progress"] != null && double.TryParse(q["progress"], NumberStyles.Float, CultureInfo.InvariantCulture, out var p))
                g.Progress = Math.Max(0, Math.Min(1, p));
            g.Banner = q["banner"] == "1";
            g.CompactW = q["width"] != null && double.TryParse(q["width"], NumberStyles.Float, CultureInfo.InvariantCulture, out var wv) ? wv : 250;
            if (q["seconds"] != null && double.TryParse(q["seconds"], NumberStyles.Float, CultureInfo.InvariantCulture, out var sec) && sec > 0)
            {
                g.IsAlert = true;
                g.Expandable = false;
                g.ExpiresAt = DateTime.Now.AddSeconds(sec);
            }
            if (isNew) Add(g);
            else Rebuild(g);
            if (q["glow"] != null) Glow(g.Accent, q["glow"]);   // ?glow=orbit / halo / shine / ring: Licht-Effekt dazu
        }
    }
}
