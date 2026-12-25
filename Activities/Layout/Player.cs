using System;
using System.Collections.Generic;
using System.Linq;
using DynamicIsland.Zelda;

namespace DynamicIsland
{
    /// <summary>Player für Browser, VLC, Spotify-App … als Daten für die Zelda-Layouts.</summary>
    public sealed partial class MediaActivity
    {
        MusikDaten Lied()
        {
            var dauer = m.Duration; var jetzt = m.Position < TimeSpan.Zero ? TimeSpan.Zero : m.Position > dauer && dauer > TimeSpan.Zero ? dauer : m.Position;
            bool zeit = dauer > TimeSpan.Zero;   // Livestream und Radio haben keine Länge
            return new MusikDaten
            {
                Titel = m.Title ?? "", Wer = m.Artist ?? "", Spielt = m.Playing, Bild = LayoutHilfe.Fertig(m.Art),
                Zeit = zeit ? LayoutHilfe.Zeit(jetzt) : "", Laenge = zeit ? LayoutHilfe.Zeit(dauer) : "", Pos = zeit ? LayoutHilfe.Klemm(jetzt.TotalSeconds / dauer.TotalSeconds) : 0,
                Pause = LayoutHilfe.Und(Host, m.PlayPause), Zurueck = LayoutHilfe.Und(Host, () => { player?.Hint(-1); m.Previous(); }), Weiter = LayoutHilfe.Und(Host, () => { player?.Hint(1); m.Next(); }),
                Springe = zeit ? LayoutHilfe.Und(Host, f => m.Seek(LayoutHilfe.Klemm(f))) : null
            };
        }

        public override Seite Layout()
        {
            var l = Lied(); bool zeit = l.Laenge != "";
            var s = new Seite("player", "Player", "musik") { Haupt = new Haupt { Z = "musik", Wert = zeit ? l.Pos : null, Text = zeit ? l.Zeit : l.Spielt ? "läuft" : "Pause", Unter = zeit ? "von " + l.Laenge : LayoutHilfe.Kurz(m.AppName, 12) } };
            if (!m.HasSession && string.IsNullOrWhiteSpace(m.Title))
                return s.Dazu(new Liste { Leer = "Gerade spielt nichts" }, SwitchSource == null ? null : new Knoepfe(new Feld { Z = "musik", T = "Player wählen", Haupt = true, Tipp = SwitchSource }));
            var text = Host?.MediaLyric();
            s.Dazu(new PlayerTeil
            {
                M = l, Welle = LayoutHilfe.Welle(m.Title + m.Artist), Zeile = text == null ? null : text.Length > 0 ? text : "♪",
                Mischen = m.CanShuffle ? LayoutHilfe.Und(Host, m.ToggleShuffle) : null, MischtAn = m.Shuffle, Wiederholen = m.CanRepeat ? LayoutHilfe.Und(Host, m.CycleRepeat) : null, WiederholtAn = m.Repeat != 0
            });
            var knoepfe = new Knoepfe();
            if (OpenBig != null) knoepfe.Felder.Add(new Feld { Z = "plus", T = "Großer Player", Tipp = OpenBig });
            knoepfe.Felder.Add(new Feld { Z = LayoutHilfe.AppZeichen(m.AppName, "link"), T = string.IsNullOrEmpty(m.AppName) ? "App öffnen" : LayoutHilfe.Kurz(m.AppName, 14), Tipp = m.OpenApp });
            if (SwitchSource != null) knoepfe.Felder.Add(new Feld { Z = "musik", T = "Wechseln", Tipp = SwitchSource });
            knoepfe.Felder[0].Haupt = true;
            return s.Dazu(knoepfe);
        }

        public override HinweisDaten Kurz()
        {
            var l = Lied(); var text = Host != null && Host.Settings.LyricsPill ? Host.MediaLyric() : null;
            return new HinweisDaten { Z = "musik", Wer = string.IsNullOrEmpty(text) ? l.Titel : text, Text = l.Zeit != "" ? l.Zeit : l.Wer, Wert = l.Laenge != "" ? l.Pos : null, Bild = l.Bild, Farbe = m.Accent, App = m.AppName ?? "" };
        }
    }

    /// <summary>Spotify-Player mit den nächsten Liedern.</summary>
    public sealed partial class SpotifyActivity
    {
        List<SpotifyTrack> danach; string danachZu; bool danachLaedt;

        /// <summary>Die nächsten Lieder holen: beim Öffnen und einmal je Lied, nicht dauernd.</summary>
        async void LadeDanach()
        {
            if (danachLaedt || !sp.Connected || sp.Track == null) return;
            danachLaedt = true; danachZu = sp.Track.Id;
            try { danach = await sp.QueueAsync(3); } catch (Exception ex) { Program.Log(ex); }
            danachLaedt = false; host.LayoutNeu();
        }
        async void SpringeZu(int stelle) { try { await sp.SkipToAsync(stelle); } catch (Exception ex) { Program.Log(ex); } host.LayoutNeu(); }
        void OeffneApp() { if (GeilerPlayer.Connected) GeilerPlayer.Open(); else IslandWindow.Open(sp.Track?.Uri ?? "spotify:"); }

        public override void LayoutAuf() => LadeDanach();

        MusikDaten Lied()
        {
            var t = sp.Track; var dauer = sp.Duration; var jetzt = sp.Position; bool zeit = dauer > TimeSpan.Zero;
            return new MusikDaten
            {
                Titel = t?.Title ?? "Nichts läuft", Wer = t?.Artist ?? "", Album = t?.Album ?? "", Spielt = IsPlaying, Bild = LayoutHilfe.Netzbild(t?.ArtUrl, host),
                Zeit = zeit ? LayoutHilfe.Zeit(jetzt) : "", Laenge = zeit ? LayoutHilfe.Zeit(dauer) : "", Pos = zeit ? LayoutHilfe.Klemm(jetzt.TotalSeconds / dauer.TotalSeconds) : 0,
                Pause = LayoutHilfe.Und(host, sp.PlayPause), Zurueck = LayoutHilfe.Und(host, () => { player?.Hint(-1); sp.Previous(); }), Weiter = LayoutHilfe.Und(host, () => { player?.Hint(1); sp.Next(); }),
                Springe = zeit ? LayoutHilfe.Und(host, f => sp.Seek(LayoutHilfe.Klemm(f))) : null
            };
        }

        public override Seite Layout()
        {
            var t = sp.Track; var l = Lied(); bool zeit = l.Laenge != "";
            var s = new Seite("player", "Player", "musik") { Haupt = new Haupt { Z = "musik", Wert = zeit ? l.Pos : null, Text = zeit ? l.Zeit : "Pause", Unter = zeit ? "von " + l.Laenge : "Spotify" } };
            if (!sp.Connected)
                return s.Dazu(new Liste { Leer = "Spotify ist noch nicht verbunden" }, new Knoepfe(new Feld { Z = "link", T = "Verbinden", Haupt = true, Tipp = () => host.OpenSetup("spotify") }, new Feld { Z = "musik", T = "Wechseln", Tipp = host.ShowPlayerSources }));
            if (t != null && t.Id != danachZu) LadeDanach();

            // Songtext: zuerst vom Geilen Player, sonst nach der Spotify-Zeit (wie in der gewohnten Ansicht)
            var text = GeilerPlayer.LyricFor(t?.Id);
            if (text == null && t != null) { text = host.LyricLine(t.Title, t.Artist, sp.Duration, sp.Position); if (text == "") text = "♪"; }
            s.Dazu(new PlayerTeil
            {
                M = l, Welle = LayoutHilfe.Welle(l.Titel + l.Wer), Zeile = text, Danach = danach != null && danach.Count > 0 && danachZu == t?.Id ? danach[0].Title : null,
                Mischen = LayoutHilfe.Und(host, sp.ToggleShuffle), MischtAn = sp.Shuffle, Wiederholen = LayoutHilfe.Und(host, sp.CycleRepeat), WiederholtAn = sp.Repeat != "off"
            });
            var liste = new Liste();
            if (danach != null && danachZu == t?.Id)
                for (int i = 0; i < danach.Count && i < 3; i++)
                {
                    int n = i; var d = danach[i];
                    liste.Zeilen.Add(new Zeile { Z = "musik", T = d.Title, U = i == 0 ? "als Nächstes" : d.Artist, R = d.DurationMs > 0 ? LayoutHilfe.Zeit(TimeSpan.FromMilliseconds(d.DurationMs)) : "", Bild = LayoutHilfe.Netzbild(d.ArtUrl, host), Tipp = () => SpringeZu(n) });
                }
            liste.Zeilen.Add(new Zeile { Z = "ton", T = sp.Device?.Name ?? "Gerät wählen", U = sp.Device != null ? "spielt hier" : "", R = "ändern", Tipp = host.ShowSpotifyDevices });
            liste.Zeilen.Add(new Zeile { Z = "text", T = "Als Nächstes", R = "alle", Tipp = host.ShowSpotifyQueue });
            liste.Zeilen.Add(new Zeile { Z = "musik", T = "Player wechseln", Tipp = host.ShowPlayerSources });
            liste.Zeilen.Add(new Zeile { Z = "link", T = GeilerPlayer.Connected ? "Im Geilen Player öffnen" : "In Spotify öffnen", Tipp = OeffneApp });
            return s.Dazu(liste, new Knoepfe(new Feld { Z = "plus", T = "Groß", Haupt = true, Tipp = () => host.ShowBigPlayer() }, new Feld { Z = "herz", T = "Gefällt mir", An = sp.Liked, Tipp = LayoutHilfe.Und(host, sp.ToggleLike) }, new Feld { Z = "apps", T = "Playlists", Tipp = host.ShowSpotifyPlaylists }));
        }

        public override HinweisDaten Kurz()
        {
            var t = sp.Track; var l = Lied();
            var text = host.Settings.LyricsPill && t != null ? host.LyricLine(t.Title, t.Artist, sp.Duration, sp.Position) : null;
            return new HinweisDaten { Z = "musik", Wer = string.IsNullOrEmpty(text) ? l.Titel : text, Text = l.Zeit != "" ? l.Zeit : l.Wer, Wert = l.Laenge != "" ? l.Pos : null, Bild = l.Bild, Farbe = accent, App = "Spotify" };
        }
    }

    /// <summary>Geräte, Playlists und Warteschlange von Spotify.</summary>
    public sealed partial class SpotifyListActivity
    {
        static string GeraetZeichen(string art) => (art ?? "").ToLowerInvariant() switch { "smartphone" => "anruf", "speaker" => "ton", "tv" => "bild", "tablet" => "bild", _ => "chip" };

        async void Danach(Func<System.Threading.Tasks.Task> a) { try { await a(); } catch (Exception ex) { Program.Log(ex); } host.ShowPlayer(); }

        public override Seite Layout()
        {
            bool laedt = Devices ? devices == null : Queue ? queue == null : playlists == null;
            var l = new Liste { Leer = !sp.Connected ? "Spotify ist noch nicht verbunden" : laedt ? "Wird geladen …" : Devices ? "Kein Gerät gefunden. Öffne Spotify auf einem Gerät" : Queue ? "Danach kommt nichts mehr" : "Noch keine Playlists" };
            if (Devices && devices != null) foreach (var d in devices) { var g = d; l.Zeilen.Add(new Zeile { Z = GeraetZeichen(g.Type), T = g.Name, U = g.Active ? "spielt hier" : "", An = g.Active, Tipp = () => Danach(async () => { if (!g.Active && g.Id != null) await sp.TransferAsync(g.Id); }) }); }
            else if (Queue && queue != null) for (int i = 0; i < queue.Count; i++) { int n = i; var q = queue[i]; l.Zeilen.Add(new Zeile { Z = "musik", T = q.Title, U = q.Artist, R = q.DurationMs > 0 ? LayoutHilfe.Zeit(TimeSpan.FromMilliseconds(q.DurationMs)) : "", Bild = LayoutHilfe.Netzbild(q.ArtUrl, host), Tipp = () => Danach(() => sp.SkipToAsync(n)) }); }
            else if (!Devices && !Queue && playlists != null) foreach (var p in playlists) { var pl = p; l.Zeilen.Add(new Zeile { Z = "musik", T = pl.Name, U = pl.Tracks + " Titel", Bild = LayoutHilfe.Netzbild(pl.ImageUrl, host), Tipp = () => Danach(async () => { if (pl.Uri != null) await sp.PlayContextAsync(pl.Uri); }) }); }
            var s = new Seite("player", Devices ? "Abspielen auf" : Queue ? "Als Nächstes" : "Playlists", "musik") { Haupt = new Haupt { Z = Devices ? "ton" : "musik", Text = laedt ? "…" : Count.ToString(), Unter = Devices ? (Count == 1 ? "Gerät" : "Geräte") : Queue ? (Count == 1 ? "Lied" : "Lieder") : Count == 1 ? "Playlist" : "Playlists" } };
            var k = new Knoepfe(new Feld { Z = "zurueck", T = "Zum Player", Haupt = true, Tipp = host.ShowPlayer });
            if (!sp.Connected) { k.Felder[0].Haupt = false; k.Felder.Insert(0, new Feld { Z = "link", T = "Verbinden", Haupt = true, Tipp = () => host.OpenSetup("spotify") }); }
            return s.Dazu(l, k);
        }

        public override HinweisDaten Kurz() => new HinweisDaten { Z = Devices ? "ton" : "musik", Wer = Devices ? "Spotify-Geräte" : Queue ? "Als Nächstes" : "Playlists", Text = Count > 0 ? Count.ToString() : "", Farbe = SpotifyActivity.Green };
    }
}
