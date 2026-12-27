using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Devices.Radios;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Akku: Verlauf, Zustand, Geräte und Energiemodus.</summary>
    public sealed partial class BatteryActivity
    {
        static readonly Dictionary<string, (string T, string Z)> modusKurz = new Dictionary<string, (string, string)> { ["efficiency"] = ("Effizienz", "akku"), ["balanced"] = ("Normal", "sonne"), ["performance"] = ("Leistung", "chip") };
        string layoutModus; bool layoutSparen; DateTime layoutLangsam;
        int kurveStand = -1; DateTime kurveZeit; readonly List<double> kurve = new List<double>(); string kurveVon = "";

        public override void LayoutAuf() { layoutLangsam = DateTime.MinValue; kurveStand = -1; _ = Bericht(); }
        async Task Bericht() { try { await host.Power.RefreshReportAsync(); } catch (Exception ex) { Program.Log(ex); } host.LayoutNeu(); }   // höchstens alle 6 Stunden neu gelesen

        /// <summary>Mittelwert je halbe Stunde; Zeiten ohne Messung (PC aus) fallen weg.</summary>
        void Verlauf()
        {
            var h = host.Power.History; if (h.Count == kurveStand && (DateTime.Now - kurveZeit).TotalMinutes < 5) return;
            kurveStand = h.Count; kurveZeit = DateTime.Now; kurve.Clear(); var ab = DateTime.Now.AddHours(-PowerInfo.HistoryHours); DateTime? erste = null;
            foreach (var g in h.Where(s => s.T >= ab).GroupBy(s => (int)((s.T - ab).TotalMinutes / 30)).OrderBy(g => g.Key)) { erste ??= g.Min(s => s.T); kurve.Add(g.Average(s => s.Pct)); }
            kurveVon = erste?.ToString("HH:mm") ?? "";
        }

        void Modus(string k) { host.SetPowerMode(k); lastSlow = layoutLangsam = DateTime.MinValue; }

        public override Seite Layout()
        {
            if ((DateTime.Now - layoutLangsam).TotalSeconds >= 1) { layoutLangsam = DateTime.Now; layoutModus = PowerInfo.PowerMode(); layoutSparen = PowerInfo.EnergySaverOn(); }
            var p = host.Power; bool akku = host.HasBattery && host.BatteryPct >= 0; int pct = Math.Max(0, host.BatteryPct);
            var s = new Seite("battery", "Akku", "akku");
            string unter = !akku ? "kein Akku" : host.OnAc ? pct >= 100 ? "voll" : "lädt" : p.TimeLeft is TimeSpan tl ? "noch " + LayoutHilfe.Dauer(tl) : "Akkubetrieb";
            s.Haupt = new Haupt { Z = "akku", Wert = akku ? pct / 100.0 : null, Text = akku ? pct + " %" : "Netz", Unter = unter };
            if (akku) { Verlauf(); if (kurve.Count > 1) s.Dazu(new Kurve { Werte = kurve.ToList(), Von = kurveVon, Bis = "jetzt", Text = "Akkustand" }); }

            var l = new Liste { Leer = "Kein Akku. Der PC läuft am Netz." };
            if (akku)
            {
                string watt = p.RateMw is int mw && Math.Abs(mw) >= 500 ? (Math.Abs(mw) / 1000.0).ToString("0.#", Ui.De) + " W" : "";
                if (layoutSparen) l.Zeilen.Add(new Zeile { Z = "akku", T = "Energiesparen ist an", An = true, Tipp = () => host.OpenSetup("power") });
                if (host.OnAc && pct < 100 && p.TimeToFull is TimeSpan voll) l.Zeilen.Add(new Zeile { Z = "akku", T = "Voll in " + LayoutHilfe.Dauer(voll), U = "lädt", R = watt, An = true });
                else if (watt != "") l.Zeilen.Add(new Zeile { Z = "akku", T = host.OnAc ? "Lädt mit" : "Verbrauch jetzt", R = watt });
                string u = p.CycleCount is int c ? c + " Ladezyklen" : "";
                if (p.FullMwh > 0 && p.DesignMwh > 0) u += (u == "" ? "" : " · ") + (p.FullMwh.Value / 1000.0).ToString("0.0", Ui.De) + " von " + (p.DesignMwh.Value / 1000.0).ToString("0.0", Ui.De) + " Wh";
                l.Zeilen.Add(new Zeile { Z = "herz", T = "Zustand", U = u, R = p.Health is double hl ? LayoutHilfe.Prozent(hl) : "–", W = p.Health, Fehler = p.Health is double h2 && h2 < .8 });
            }
            l.Zeilen.AddRange(AkkuGeraete.Zeilen(host));
            s.Dazu(l);

            var k = new Knoepfe();
            foreach (var (key, name, _) in PowerInfo.Modes) { var m = key; var (t, z) = modusKurz.TryGetValue(m, out var kurz) ? kurz : (name, "sonne"); k.Felder.Add(new Feld { Z = z, T = t, An = m == layoutModus, Haupt = m == layoutModus, Tipp = layoutModus == null ? null : LayoutHilfe.Und(host, () => Modus(m)) }); }
            if (layoutModus == null) k.Felder.Clear();   // Windows meldet keinen Energiemodus
            k.Felder.Add(new Feld { Z = "zahnrad", T = k.Felder.Count == 0 ? "Einstellungen" : "Mehr", Haupt = !k.Felder.Any(f => f.Haupt), Tipp = () => host.OpenSetup("power") });
            return s.Dazu(k);
        }

        public override HinweisDaten Kurz()
        {
            bool da = host.HasBattery && host.BatteryPct >= 0;
            return new HinweisDaten { Z = "akku", Wer = host.OnAc ? "Lädt" : "Akku", Text = da ? host.BatteryPct + " %" : "Netz", Wert = da ? host.BatteryPct / 100.0 : null, Akku = da, Fehler = da && !host.OnAc && host.BatteryPct <= 20 };
        }
    }

    /// <summary>Geräte mit eigenem Akku (Maus, Tastatur, Kopfhörer) als Zeilen.</summary>
    static class AkkuGeraete
    {
        public static Zeile Logi(LogiDevice l) => new Zeile { Z = l.IsKeyboard ? "tasten" : l.IsMouse ? "maus" : "kopf", T = l.Name, U = (l.Full ? "voll geladen" : l.Charging ? "lädt" : "verbunden") + (l.Asleep ? " · ruht" : ""), R = l.Percent + " %", W = l.Percent / 100.0, Fehler = !l.Charging && l.Percent <= 15 };
        public static IEnumerable<Zeile> Zeilen(IslandWindow host)
        {
            if (host.AirPodsConnected && host.AirPods?.Current is AirPodsStatus st && st.LowestBattery is int a) yield return new Zeile { Z = "kopf", T = st.Model, U = "verbunden", R = a + " %", W = a / 100.0, Fehler = a <= 20, Tipp = () => host.ShowBluetooth() };
            else if (host.StandardHeadphones is BtDev k && k.Battery is int b) yield return new Zeile { Z = "kopf", T = k.Name, U = "verbunden", R = b + " %", W = b / 100.0, Fehler = b <= 20, Tipp = () => host.ShowBluetooth() };
            foreach (var l in host.LogiDevices.ToList()) yield return Logi(l);
        }
    }

    /// <summary>Bluetooth: Funk an/aus und gekoppelte Geräte.</summary>
    public sealed partial class BluetoothActivity
    {
        static string Zeichen(uint cls, string name)
        {
            uint haupt = (cls >> 8) & 0x1F, neben = (cls >> 2) & 0x3F; string n = name?.ToLowerInvariant() ?? "";
            if (haupt == 0x04 || n.Contains("airpods") || n.Contains("buds") || n.Contains("head")) return "kopf";
            if (haupt == 0x05) return (neben & 0x10) != 0 ? "tasten" : (neben & 0x20) != 0 ? "maus" : "apps";
            return haupt == 0x02 ? "anruf" : haupt == 0x01 ? "chip" : "funk";
        }

        public override void LayoutAuf() { if (!loaded) Reload(); }

        public override Seite Layout()
        {
            bool an = radio == null || radio.State == RadioState.On; var logi = host.LogiDevices.ToList(); void Offen() => IslandWindow.Open("ms-settings:bluetooth");
            int verbunden = devices.Count(d => d.connected); var l = new Liste();
            l.Zeilen.Add(new Zeile
            {
                Z = "funk", T = "Bluetooth", U = !loaded ? "Suche Geräte …" : radio == null ? "Kein Adapter gefunden" : !an ? "aus" : verbunden == 0 ? "an · nichts verbunden" : verbunden == 1 ? "an · 1 Gerät verbunden" : "an · " + verbunden + " Geräte verbunden",
                Schalter = radio == null ? null : an, Umlegen = radio == null ? null : SchalteFunk, Tipp = radio == null ? Offen : null
            });
            int? bester = null; string besterName = null, besterZ = "kopf";
            foreach (var g in logi) { var z = AkkuGeraete.Logi(g); z.An = true; z.Tipp = Offen; l.Zeilen.Add(z); }
            foreach (var d in devices.Where(d => !logi.Any(g => string.Equals(g.Name, d.name, StringComparison.OrdinalIgnoreCase))))
            {
                int? b = d.connected ? host.BtBatteryOf(d.name) : null; string z = Zeichen(d.cls, d.name);
                if (b.HasValue && (bester == null || z == "kopf" && besterZ != "kopf")) { bester = b; besterName = d.name; besterZ = z; }
                l.Zeilen.Add(new Zeile { Z = z, T = d.name, U = d.connected ? "verbunden" : "nicht verbunden", R = b.HasValue ? b + " %" : "", W = b / 100.0, An = d.connected, Tipp = Offen });
            }
            if (bester == null && logi.Count > 0) { bester = logi[0].Percent; besterName = logi[0].Name; besterZ = logi[0].IsKeyboard ? "tasten" : "maus"; }
            if (loaded && l.Zeilen.Count == 1) l.Zeilen.Add(new Zeile { Z = "plus", T = "Noch keine Geräte gekoppelt", Tipp = () => IslandWindow.Open("ms-settings-connectabledevices:devicediscovery") });

            var h = !an ? new Haupt { Z = "funk", Text = "Aus", Unter = "Bluetooth" } : bester.HasValue ? new Haupt { Z = besterZ, Wert = bester / 100.0, Text = bester + " %", Unter = LayoutHilfe.Kurz(besterName, 12) } : new Haupt { Z = "funk", Text = verbunden.ToString(), Unter = "verbunden" };
            return new Seite("bluetooth", "Bluetooth", "funk") { Haupt = h }.Dazu(l, new Knoepfe(new Feld { Z = "plus", T = "Hinzufügen", Haupt = true, Tipp = () => IslandWindow.Open("ms-settings-connectabledevices:devicediscovery") }, new Feld { Z = "funk", T = "Neu suchen", Tipp = Reload }, new Feld { Z = "zahnrad", T = "Einstellungen", Tipp = Offen }));
        }
        public override HinweisDaten Kurz() { int n = devices.Count(d => d.connected); return new HinweisDaten { Z = "funk", Wer = "Bluetooth", Text = n > 0 ? n + " verbunden" : "" }; }
    }

    /// <summary>AirPods: Akku links, rechts, Case, Geräuschkontrolle und Schalter.</summary>
    public sealed partial class AirPodsActivity
    {
        static RingTeil Hoerer(string t, int? b, bool laedt) => new RingTeil { T = t, W = (b ?? 0) / 100.0, Text = b.HasValue ? b + " %" : "–", Warnt = !laedt && b <= 20 };

        public override Seite Layout()
        {
            shownKey = Key();   // sonst meldet Changed() bei jedem Funkpaket eine Änderung
            var st = St; var eng = host.AirPods; var aap = eng?.Aap; var c = host.Settings; bool live = c.AirPodsEnabled && aap != null && aap.Connected;
            var can = aap?.Model != null ? aap.Can : PodModels.Of(st?.Model); bool full = live && aap.Full;
            int? tief = st?.LowestBattery;
            var s = new Seite("bluetooth", st?.Model ?? "AirPods", "kopf") { Haupt = new Haupt { Z = "kopf", Wert = tief / 100.0, Text = tief.HasValue ? tief + " %" : "–", Unter = st == null ? "nicht da" : st.InEarCount > 0 ? "im Ohr" : st.AnyPodInCase ? "im Case" : "nicht im Ohr" } };
            if (st != null)
            {
                bool laedt = st.Left.Charging || st.Right.Charging;
                s.Dazu(st.IsHeadphones ? new Ringe(Hoerer("Akku", st.Left.Battery ?? st.Right.Battery, laedt))
                    : new Ringe(Hoerer("Links", st.Left.Battery, st.Left.Charging), Hoerer("Rechts", st.Right.Battery, st.Right.Charging), st.CaseBattery == null ? null : Hoerer("Case", st.CaseBattery, st.CaseCharging)));
            }
            if (live)
            {
                var k = new Knoepfe();
                foreach (var (t, m) in PodModels.Modes(can))
                { var modus = m; var z = m == PodMode.Off ? "ton" : m == PodMode.Anc ? "kopf" : m == PodMode.Transparency ? "welt" : "funke"; bool an = aap.ListeningMode == modus; k.Felder.Add(new Feld { Z = z, T = t, An = an, Haupt = an, Tipp = LayoutHilfe.Und(host, () => _ = aap.SetListeningModeAsync(modus)) }); }
                if (k.Felder.Count > 0) { if (!k.Felder.Any(f => f.Haupt)) k.Felder[0].Haupt = true; s.Dazu(k); }
            }

            var l = new Liste();
            if (!c.AirPodsEnabled) l.Zeilen.Add(new Zeile { Z = "kopf", T = "AirPods-Funktionen", U = "Akku und Ohr-Erkennung", Schalter = false, Umlegen = () => Uebernimm(() => c.AirPodsEnabled = true) });
            else if (st == null) l.Zeilen.Add(new Zeile { Z = "kopf", T = "Öffne das Case neben dem PC", U = StateText(st, eng) });
            else l.Zeilen.Add(new Zeile { Z = "kopf", T = StateText(st, eng), An = true });
            if (!live && c.AirPodsEnabled && aap != null && aap.State == AapLink.LinkState.Busy) l.Zeilen.Add(new Zeile { Z = "link", T = "Verbindung übernehmen", U = "wair-pods hält sie gerade", Tipp = LayoutHilfe.Und(host, () => aap.SetTakeOver(true)) });
            if (st != null && !host.AirPodsConnected) l.Zeilen.Add(new Zeile { Z = "link", T = "Mit diesem PC verbinden", Tipp = Connect });
            if (c.AirPodsEnabled)
            {
                if (full && can.HasFlag(PodCan.Personal)) l.Zeilen.Add(new Zeile { Z = "ton", T = "Lautstärke anpassen", U = "je nach Umgebung", Schalter = aap.IsOn(AapLink.PersonalId) == true, Umlegen = () => Uebernimm(() => _ = aap.SetOnAsync(AapLink.PersonalId, aap.IsOn(AapLink.PersonalId) != true)) });
                if (full && can.HasFlag(PodCan.OneBud)) l.Zeilen.Add(new Zeile { Z = "kopf", T = "ANC auch mit einem AirPod", Schalter = aap.IsOn(AapLink.OneBudId) == true, Umlegen = () => Uebernimm(() => _ = aap.SetOnAsync(AapLink.OneBudId, aap.IsOn(AapLink.OneBudId) != true)) });
                if (live && aap.Shared) l.Zeilen.Add(new Zeile { Z = "link", T = "wair-pods öffnen", U = "Mikrofon, Mixer und Bedienung", Tipp = () => WairPods.Show() });
                if (full && can.HasFlag(PodCan.Talk)) l.Zeilen.Add(new Zeile { Z = "chat", T = "Konversation", U = "leiser, wenn du sprichst", Schalter = aap.Conversation == true, Umlegen = () => Uebernimm(() => _ = aap.SetConversationAsync(aap.Conversation != true)) });
                l.Zeilen.Add(new Zeile { Z = "ton", T = "Auto-Ton", U = "Ton folgt dem Ohr", Schalter = c.AirPodsAutoSwitch, Umlegen = () => Uebernimm(() => c.AirPodsAutoSwitch = !c.AirPodsAutoSwitch) });
                l.Zeilen.Add(new Zeile { Z = "akku", T = "Akku-Karte", U = "beim Öffnen des Case", Schalter = c.AirPodsPopup, Umlegen = () => Uebernimm(() => c.AirPodsPopup = !c.AirPodsPopup) });
                l.Zeilen.Add(new Zeile { Z = "glocke", T = "Warnung", U = "bei wenig Akku", Schalter = c.AirPodsLowBattery, Umlegen = () => Uebernimm(() => c.AirPodsLowBattery = !c.AirPodsLowBattery) });
            }
            if (live)
            {
                l.Zeilen.Add(new Zeile { Z = "ton", T = "Ton auf die AirPods", Tipp = TonHierher }); l.Zeilen.Add(new Zeile { Z = "funk", T = "Andere Geräte", Tipp = () => host.ShowBluetooth(true) }); l.Zeilen.Add(new Zeile { Z = "zahnrad", T = "Alle Einstellungen", Tipp = () => host.OpenSetup("airpods") });
                return s.Dazu(l);
            }
            return s.Dazu(l, new Knoepfe(new Feld { Z = "ton", T = "Ton hierher", Haupt = true, Tipp = TonHierher }, new Feld { Z = "funk", T = "Geräte", Tipp = () => host.ShowBluetooth(true) }, new Feld { Z = "zahnrad", T = "Mehr", Tipp = () => host.OpenSetup("airpods") }));
        }

        public override HinweisDaten Kurz() { var st = St; int? t = st?.LowestBattery; return new HinweisDaten { Z = "kopf", Wer = st?.Model ?? "AirPods", Text = t.HasValue ? t + " %" : "–", Wert = t / 100.0, Akku = t.HasValue, Fehler = t <= 20 }; }
    }

    /// <summary>Normale Bluetooth-Kopfhörer.</summary>
    public sealed partial class HeadphonesActivity
    {
        public override Seite Layout()
        {
            var d = Dev; int? b = d?.Battery; bool hier = IsOutput(d), stumm = host.Audio.Muted == true; double v = host.Audio.Volume ?? 0;
            var s = new Seite("bluetooth", d?.Name ?? "Kopfhörer", "kopf") { Haupt = new Haupt { Z = "kopf", Wert = b / 100.0, Text = b.HasValue ? b + " %" : "–", Unter = d == null ? "nicht da" : "Kopfhörer" } };
            var l = new Liste(new Zeile { Z = "kopf", T = d == null ? "Nicht verbunden" : hier ? "Ton läuft hier" : "Ton läuft woanders", U = d == null ? "" : "verbunden", R = b.HasValue ? b + " %" : "", W = b / 100.0, An = hier, Fehler = b <= 20, Tipp = d == null || hier ? null : Hole(d) });
            var r = new Regler(new Schieber { Z = "ton", T = "Lautstärke", W = stumm ? 0 : v, Text = stumm ? "stumm" : LayoutHilfe.Prozent(v), Schreibe = LayoutHilfe.Prozent, Setze = f => host.Audio.SetVolume((float)f), Tipp = LayoutHilfe.Und(host, host.Audio.ToggleMute) });
            var k = new Knoepfe(); if (d != null && !hier) k.Felder.Add(new Feld { Z = "ton", T = "Ton hierher", Tipp = Hole(d) });
            k.Felder.Add(new Feld { Z = "funk", T = "Geräte", Tipp = () => host.ShowBluetooth(true) }); k.Felder.Add(new Feld { Z = "zahnrad", T = "Einstellungen", Tipp = () => IslandWindow.Open("ms-settings:bluetooth") }); k.Felder[0].Haupt = true;
            return s.Dazu(l, r, k);
        }
        Action Hole(BtDev d) => async () => { try { await MakeOutputAsync(d.Name); } catch (Exception ex) { Program.Log(ex); } host.LayoutNeu(); };
        public override HinweisDaten Kurz() { var d = Dev; int? b = d?.Battery; return new HinweisDaten { Z = "kopf", Wer = d?.Name ?? "Kopfhörer", Text = b.HasValue ? b + " %" : "", Wert = b / 100.0, Akku = b.HasValue, Fehler = b <= 20 }; }
    }

    /// <summary>Systemmonitor: vier Ringe, der angetippte bekommt den Verlauf.</summary>
    public sealed partial class SystemActivity
    {
        string gewaehlt = "cpu"; DateTime layoutSeit = DateTime.MaxValue;   // erst nach einigen Sekunden steht fest, dass sich etwas nicht messen lässt
        public override void LayoutAuf() { layoutSeit = DateTime.Now; host.SysMon.WantDetails(); }

        public override Seite Layout()
        {
            var m = host.SysMon; m.WantDetails();   // hält GPU, Platte und Netz am Laufen, solange die Seite offen ist
            Action Zeige(string k) => LayoutHilfe.Und(host, () => gewaehlt = k);
            var ringe = new Ringe(
                new RingTeil { T = "Prozessor", W = LayoutHilfe.Klemm(m.Cpu), Text = Pct(m.Cpu), Warnt = m.Cpu >= .9, Tipp = Zeige("cpu") },
                new RingTeil { T = "Speicher", W = LayoutHilfe.Klemm(m.Ram), Text = m.RamUsedGb > 0 ? m.RamUsedGb.ToString("0.0", Ui.De) + " GB" : Pct(m.Ram), Warnt = m.Ram >= .9, Tipp = Zeige("ram") },
                new RingTeil { T = "Grafik", W = LayoutHilfe.Klemm(m.Gpu ?? 0), Text = m.Gpu is double g ? Pct(g) : "–", Tipp = Zeige("gpu") },
                new RingTeil { T = "Platte", W = LayoutHilfe.Klemm(m.Disk ?? 0), Text = m.Disk is double d ? Pct(d) : "–", Tipp = Zeige("disk") });
            var (name, reihe) = gewaehlt switch { "ram" => ("Speicher", m.RamHist), "gpu" => ("Grafik", m.GpuHist), "disk" => ("Platte", m.DiskHist), _ => ("Prozessor", m.CpuHist) };
            var roh = m.Snapshot(reihe); int n = Math.Min(60, roh.Length);
            var kurve = new Kurve { Text = name, Von = n >= 60 ? "vor 1 Min." : "vor " + n + " Sek.", Bis = "jetzt", Werte = roh.Skip(roh.Length - n).Select(v => Math.Round(LayoutHilfe.Klemm(v) * 100)).ToList() };
            var lauf = TimeSpan.FromMilliseconds(Environment.TickCount64);
            var l = new Liste(new Zeile { Z = "welt", T = "↓ " + SystemMonitor.Rate(m.Down), U = "Netzwerk", R = "↑ " + SystemMonitor.Rate(m.Up) },
                new Zeile { Z = "chip", T = "Speicher", U = m.RamTotalGb > 0 ? m.RamUsedGb.ToString("0.0", Ui.De) + " von " + m.RamTotalGb.ToString("0", Ui.De) + " GB" : "", R = Pct(m.Ram), Fehler = m.Ram >= .9 },
                new Zeile { Z = "ordner", T = "Platte", U = m.Disk == null ? (DateTime.Now - layoutSeit).TotalSeconds > 6 ? "nicht messbar" : "wird gemessen …" : SystemMonitor.Rate(m.DiskBytes), R = m.Disk is double dd ? Pct(dd) : "–" },
                new Zeile { Z = "uhr", T = "Laufzeit", U = "seit " + (DateTime.Now - lauf).ToString("ddd HH:mm", Ui.De), R = lauf.TotalDays >= 1 ? (int)lauf.TotalDays + " T " + lauf.Hours + " Std." : lauf.Hours + " Std. " + lauf.Minutes + " Min." });
            return new Seite("system", "System", "chip") { Haupt = new Haupt { Z = "chip", Wert = LayoutHilfe.Klemm(m.Cpu), Text = Pct(m.Cpu), Unter = "Prozessor" }, Alles = () => host.LayoutKlassisch() }
                .Dazu(ringe, n > 1 ? kurve : l, new Knoepfe(new Feld { Z = "chip", T = TaskManagerName.Replace(" öffnen", ""), Haupt = true, Tipp = () => IslandWindow.Open(TaskManager) }, new Feld { Z = "zahnrad", T = "Einstellungen", Tipp = () => host.OpenSetup("system") }));
        }
        public override HinweisDaten Kurz() { var m = host.SysMon; return new HinweisDaten { Z = "chip", Wer = "System", Text = Pct(m.Cpu), Wert = LayoutHilfe.Klemm(m.Cpu), Fehler = m.Cpu >= .9 }; }
    }
}
