using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DataObject = System.Windows.DataObject;
using ComData = System.Runtime.InteropServices.ComTypes.IDataObject;

namespace DynamicIsland.Pruefung
{
    /// <summary>
    /// Prüfungen für „Chat öffnen“ (Services/BueroFensterwahl.cs), die geliehene Zwischenablage (Services/Zwischenablage.cs, ohne die echte anzufassen)
    /// und die Karte beim Präsentieren (Services/BueroTexte.cs). Alle Texte sind erfunden.
    /// </summary>
    static partial class Pruefung
    {
        // ---------------- Welches Fenster gehört zu welchem Chat ----------------
        static void OfficeWindowPick()
        {
            // Fenster heißen hier wie ihr Titel; andere Chats als „Name|Ordner“
            void P(string what, string want, string name, string project, string[] windows, params string[] others)
            {
                var (fit, id) = OfficeWindows.Pick(windows.Select((t, i) => (t, i + ":" + t)), name, project, others.Select(o => (o.Split('|')[0], o.Split('|').Last())));
                Same(what, want, fit == OfficeFit.None ? "keins" : (fit == OfficeFit.Sure ? "sicher " : "geraten ") + id);
            }
            const string Mine = "Gutscheine im Warenkorb";

            P("Titel mit Claude-Zeichen", "sicher 1:✳ Gutscheine im Warenkorb", Mine, "laden", new[] { "Posteingang", "✳ Gutscheine im Warenkorb", "✳ Etwas anderes" });
            P("arbeitet gerade (Punktmuster)", "sicher 0:⠐ Gutscheine im Warenkorb", Mine, "laden", new[] { "⠐ Gutscheine im Warenkorb" });
            P("Groß und klein, mit Programmname", "sicher 0:✳ gutscheine im warenkorb - Claude", Mine, "laden", new[] { "✳ gutscheine im warenkorb - Claude" });
            P("Fenster mit Adminrechten", "sicher 0:Administrator: ✳ Gutscheine im Warenkorb", Mine, "laden", new[] { "Administrator: ✳ Gutscheine im Warenkorb" });
            P("genau der Titel, ohne Zeichen", "sicher 0:Gutscheine im Warenkorb", Mine, "laden", new[] { "Gutscheine im Warenkorb" });
            P("gekürzter Chat-Titel", "sicher 0:✳ Gutscheine im Warenkorb auch für Stammkunden", "Gutscheine im Warenkorb auch für …", "laden", new[] { "✳ Gutscheine im Warenkorb auch für Stammkunden" });

            P("zwei Fenster mit demselben Titel", "geraten 0:✳ Gutscheine im Warenkorb", Mine, "laden", new[] { "✳ Gutscheine im Warenkorb", "✳ Gutscheine im Warenkorb" });
            P("Titel ist nur ein Stück eines längeren", "geraten 0:✳ Gutscheine im Warenkorb drucken", Mine, "laden", new[] { "✳ Gutscheine im Warenkorb drucken" });
            P("anderer Chat heißt länger: gehört ihm", "geraten 1:Claude", Mine, "laden", new[] { "✳ Gutscheine im Warenkorb drucken", "Claude" }, "Gutscheine im Warenkorb drucken|laden");
            P("anderer Chat heißt kürzer: bleibt meins", "sicher 0:✳ Gutscheine im Warenkorb", Mine, "laden", new[] { "✳ Gutscheine im Warenkorb" }, "Warenkorb|laden");
            P("Dokument mit dem Namen", "geraten 0:Gutscheine im Warenkorb – Word", Mine, "laden", new[] { "Gutscheine im Warenkorb – Word" });
            P("Claude im Browser", "geraten 0:Gutscheine im Warenkorb | Claude - Google Chrome", Mine, "laden", new[] { "Gutscheine im Warenkorb | Claude - Google Chrome" });
            P("fremde Webseite mit dem Namen kommt nicht infrage", "keins", Mine, "laden", new[] { "Gutscheine im Warenkorb – Hilfe - Google Chrome", "laden · GitHub - Mozilla Firefox" });

            foreach (var general in new[] { "Website", "Claude Code", "Test", "API", "Neuer Chat" }) P("zu kurz oder allgemein: " + general, "geraten 0:✳ " + general, general, "laden", new[] { "✳ " + general });
            P("gleichnamige Chats: der erste", "geraten 0:✳ Steuererklärung", "Steuererklärung", "papiere", new[] { "✳ Steuererklärung" }, "Steuererklärung 2|papiere");
            P("gleichnamige Chats: der zweite", "geraten 0:✳ Steuererklärung", "Steuererklärung 2", "papiere", new[] { "✳ Steuererklärung" }, "Steuererklärung|papiere");
            P("Nummer gehört zum Titel", "sicher 1:✳ Steuererklärung 2", "Steuererklärung 2", "papiere", new[] { "✳ Steuererklärung", "✳ Steuererklärung 2" }, "Steuererklärung|papiere");

            P("nur der Ordner, sonst niemand darin", "sicher 0:✳ rezeptbuch", Mine, "rezeptbuch", new[] { "✳ rezeptbuch" }, "Anderes Thema|laden");
            P("zwei Chats teilen den Ordner", "geraten 0:✳ rezeptbuch", Mine, "rezeptbuch", new[] { "✳ rezeptbuch" }, "Anderes Thema|rezeptbuch");
            P("Chat ohne Titel heißt wie sein Ordner", "sicher 0:✳ rezeptbuch", "rezeptbuch", "rezeptbuch", new[] { "✳ rezeptbuch" });
            P("zwei ohne Titel im selben Ordner", "geraten 0:✳ rezeptbuch", "rezeptbuch", "rezeptbuch", new[] { "✳ rezeptbuch", "✳ rezeptbuch" }, "rezeptbuch 2|rezeptbuch");
            P("Editor mit dem Ordner", "geraten 0:kuchen.md - rezeptbuch - Visual Studio Code", Mine, "rezeptbuch", new[] { "kuchen.md - rezeptbuch - Visual Studio Code" });
            P("Claude-Fenster vor Editor und Explorer", "geraten 2:Claude", Mine, "rezeptbuch", new[] { "rezeptbuch", "CLAUDE.md - rezeptbuch - Visual Studio Code", "Claude" });
            P("irgendein Claude-Fenster", "geraten 1:✳ Claude Code", Mine, "laden", new[] { "Posteingang", "✳ Claude Code", "Claude" });
            P("lieber eins, das keinem anderen gehört", "geraten 1:Claude", Mine, "laden", new[] { "✳ Rechnungen drucken", "Claude" }, "Rechnungen drucken|laden");
            P("nichts passt", "keins", Mine, "laden", new[] { "Posteingang", "Claudette singt - YouTube - Mozilla Firefox", "" });
            P("keine Fenster", "keins", Mine, "laden", new string[0]);
            Ok("ohne alles kein Absturz", OfficeWindows.Pick<int>(null, null, null, null).Fit == OfficeFit.None && OfficeWindows.Pick(new[] { ((string)null, 1), ("✳ x", 2) }, "", "", new[] { ((string)null, (string)null) }).Fit == OfficeFit.Guess);
        }

        // ---------------- Geliehene Zwischenablage ----------------
        /// <summary>Gibt ein DataObject nur über die Windows-Schnittstelle heraus, so wie es die echte Zwischenablage tut.</summary>
        sealed class LikeWindows : ComData
        {
            readonly ComData d;
            public LikeWindows(DataObject o) => d = o;
            public void GetData(ref FORMATETC f, out STGMEDIUM m) => d.GetData(ref f, out m);
            public void GetDataHere(ref FORMATETC f, ref STGMEDIUM m) => d.GetDataHere(ref f, ref m);
            public int QueryGetData(ref FORMATETC f) => d.QueryGetData(ref f);
            public int GetCanonicalFormatEtc(ref FORMATETC i, out FORMATETC o) => d.GetCanonicalFormatEtc(ref i, out o);
            public void SetData(ref FORMATETC f, ref STGMEDIUM m, bool release) => d.SetData(ref f, ref m, release);
            public IEnumFORMATETC EnumFormatEtc(DATADIR dir) => d.EnumFormatEtc(dir);
            public int DAdvise(ref FORMATETC f, ADVF a, IAdviseSink s, out int c) => d.DAdvise(ref f, a, s, out c);
            public void DUnadvise(int c) => d.DUnadvise(c);
            public int EnumDAdvise(out IEnumSTATDATA e) => d.EnumDAdvise(out e);
        }

        /// <summary>Eine App, deren Formate beim Abholen streiken.</summary>
        sealed class Broken : System.Windows.IDataObject
        {
            public object GetData(string f) => throw new COMException("belegt");
            public object GetData(Type f) => throw new COMException("belegt");
            public object GetData(string f, bool c) => f == DataFormats.UnicodeText ? "Text geht" : throw new COMException("belegt");
            public bool GetDataPresent(string f) => true;
            public bool GetDataPresent(Type f) => true;
            public bool GetDataPresent(string f, bool c) => f.StartsWith("Clipboard") || f.StartsWith("Exclude") ? throw new COMException("belegt") : f != "XML Spreadsheet" && f != "Biff8";
            public string[] GetFormats() => throw new COMException("belegt");
            public string[] GetFormats(bool c) => throw new COMException("belegt");
            public void SetData(object d) { }
            public void SetData(string f, object d) { }
            public void SetData(Type f, object d) { }
            public void SetData(string f, object d, bool c) { }
        }

        static void ClipLoans()
        {
            Exception wrong = null;
            var t = new Thread(() => { try { ClipLoansSta(); } catch (Exception ex) { wrong = ex; } });   // wie im Oberflächen-Thread
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            Ok("läuft durch", wrong == null, wrong);
        }

        static void ClipLoansSta()
        {
            byte[] Bytes(object o) => o is MemoryStream m ? m.ToArray() : null;
            bool Equal(object o, params byte[] want) => Bytes(o) is byte[] b && b.Length >= want.Length && b.Take(want.Length).SequenceEqual(want);
            DataObject Text(string s) { var o = new DataObject(); o.SetData(DataFormats.UnicodeText, s, true); return o; }
            const string rtf = @"{\rtf1\ansi {\b fett} normal}", html = "Version:0.9\r\nStartHTML:0000000097\r\n<html><body><b>fett</b> größer</body></html>";
            byte[] dib = new byte[40 + 16], png = { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3 };
            BitConverter.GetBytes(40).CopyTo(dib, 0); BitConverter.GetBytes(2).CopyTo(dib, 4); BitConverter.GetBytes(2).CopyTo(dib, 8); dib[12] = 1; dib[14] = 32; dib[41] = 200;
            string[] files = { Path.Combine(dir, "a.txt"), Path.Combine(dir, "Ordner mit Ü", "b.png") };

            // Jeder Inhalt einmal direkt und einmal über die Windows-Schnittstelle, wie er aus der Zwischenablage käme – und danach noch einmal so zurück
            foreach (bool windows in new[] { false, true })
            {
                string how = windows ? " (wie aus Windows)" : "";
                System.Windows.IDataObject Out(DataObject o) => windows ? new DataObject(new LikeWindows(o)) : o;
                System.Windows.IDataObject Round(DataObject o) { var c = ClipLoan.Copy(Out(o)); return c == null ? null : Out(c); }

                var a = Round(Text("Grüße\r\nzweite Zeile €"));
                Same("Text" + how, "Grüße\r\nzweite Zeile €", a.GetData(DataFormats.UnicodeText) as string);
                Ok("nur Text: kein Bild, keine Dateien, nicht geheim" + how, !a.GetDataPresent(DataFormats.Bitmap) && !a.GetDataPresent(DataFormats.Dib) && !a.GetDataPresent(DataFormats.FileDrop) && !ClipGuard.Marked(a));

                var o1 = Text("fett normal"); o1.SetData(DataFormats.Rtf, rtf); o1.SetData(DataFormats.Html, html);
                a = Round(o1);
                Ok("formatierter Text" + how, a.GetData(DataFormats.UnicodeText) as string == "fett normal" && a.GetData(DataFormats.Rtf) as string == rtf && a.GetData(DataFormats.Html) as string == html, a.GetData(DataFormats.Html));

                var o2 = new DataObject(); o2.SetData(DataFormats.Dib, new MemoryStream(dib), false); o2.SetData("PNG", new MemoryStream(png), false);
                a = Round(o2);
                Ok("Bild mit Durchsichtigkeit" + how, Equal(a.GetData(DataFormats.Dib, false), dib) && Equal(a.GetData("PNG"), png) && !a.GetDataPresent(DataFormats.UnicodeText));

                foreach (byte effect in new byte[] { 2, 5 })
                {
                    var o3 = new DataObject(); o3.SetData(DataFormats.FileDrop, files, true); o3.SetData("Preferred DropEffect", new MemoryStream(new byte[] { effect, 0, 0, 0 }));
                    a = Round(o3);
                    Ok((effect == 2 ? "Dateien ausschneiden bleibt Ausschneiden" : "Dateien kopieren bleibt Kopieren") + how, a.GetData(DataFormats.FileDrop) is string[] f && f.SequenceEqual(files) && Equal(a.GetData("Preferred DropEffect"), effect, 0, 0, 0));
                }

                foreach (var mark in new[] { "ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore", "CanIncludeInClipboardHistory" })
                {
                    var o4 = Text("Sommer2026"); o4.SetData(mark, new MemoryStream(new byte[4]));
                    a = Round(o4);
                    Ok("Passwort bleibt geheim: " + mark + how, ClipGuard.Marked(a) && a.GetData(DataFormats.UnicodeText) as string == "Sommer2026");
                }
                var o5 = Text("darf"); o5.SetData("CanIncludeInClipboardHistory", new MemoryStream(BitConverter.GetBytes(1)));
                Ok("darf in den Verlauf: bleibt so" + how, !ClipGuard.Marked(Round(o5)));

                var o6 = Text("A\tB"); o6.SetData("XML Spreadsheet", new MemoryStream(new byte[] { 1 })); o6.SetData(DataFormats.Dib, new MemoryStream(dib), false);
                a = Round(o6);
                Ok("Tabelle: ohne gemaltes Bild" + how, a.GetData(DataFormats.UnicodeText) as string == "A\tB" && !a.GetDataPresent(DataFormats.Dib));
                Ok("leer bleibt leer" + how, Round(new DataObject()) == null);
                var o7 = new DataObject(); o7.SetData("Eigenes Format einer App", new MemoryStream(new byte[] { 1, 2 })); o7.SetData("Clipboard Viewer Ignore", new MemoryStream(new byte[4]));
                Ok("nur Unbekanntes: nichts zurückzulegen" + how, Round(o7) == null);
            }
            Ok("gar kein Inhalt", ClipLoan.Copy(null) == null);

            var px = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null, new byte[] { 0, 0, 255, 255, 255, 0, 0, 255 }, 8);
            var o8 = new DataObject(); o8.SetData(DataFormats.Bitmap, px, true);
            Ok("Bild einer WPF-App", ClipLoan.Copy(o8)?.GetData(DataFormats.Bitmap) is BitmapSource img && img.PixelWidth == 2 && img.IsFrozen);
            var stream = new MemoryStream(png); var o9 = new DataObject(); o9.SetData("PNG", stream, false);
            var copy = ClipLoan.Copy(o9); stream.Dispose();
            Ok("eigene Kopie: gilt auch, wenn das Original weg ist", Equal(copy.GetData("PNG"), png));

            var rest = ClipLoan.Copy(new Broken());
            Ok("streikende Formate reißen den Text nicht mit, im Zweifel geheim", rest?.GetData(DataFormats.UnicodeText) as string == "Text geht" && ClipGuard.Marked(rest));
            new ClipLoan().GiveBack();   // nichts geliehen: fasst die echte Zwischenablage nicht an
        }

        // ---------------- Karte beim Präsentieren ----------------
        static void OfficeCardPoints()
        {
            void P(string what, string want, string answer)
            {
                var pts = OfficeBook.Points(answer);
                Same(what, want, string.Join("|", pts));
                Ok(what + ": Karte passt auf die Seite", CardHeight(pts) <= 103, CardHeight(pts));
            }

            // Gebaut wie echte Antworten: Ergebnis vorn, Einschränkung dahinter, dann Abschnitte mit Stichwörtern
            P("Ergebnis, dann was noch fehlt", "Der Entwurf vom Rezeptbuch ist fertig|Am Laden habe ich dafür noch nichts geändert",
                "Der Entwurf vom Rezeptbuch ist fertig, als Seite zum Anklicken und als Bild. Am Laden habe ich dafür noch nichts geändert. Eine einfache Liste gab es schon.\n\n**Im Entwurf kannst du:**\n- mit der Maus über die Zutaten gehen und lesen, was sie kosten\n- Rezepte anklicken, dann klappen sie auf\n- die Reihenfolge wechseln (oben, unten) und Fotos ausblenden\n\n## Drei Entscheidungen\n\n❓ **Q1 – Wo steht die Suche?**\n➡️ Oben, als schmaler Streifen.\n\nPassen alle drei Empfehlungen?");
            P("Stichwörter mit „Es …“ dahinter bleiben weg", "Das Rezeptbuch mit Suche ist in den Laden eingebaut|Die Anleitung ist als Webseite fertig",
                "Das Rezeptbuch mit Suche ist in den Laden eingebaut, und die Anleitung ist als Webseite fertig. Mit echten Kunden habe ich die Suche noch nicht getestet, nur mit erfundenen. Dein laufender Laden ist noch der alte von gestern Abend, und hochgeladen ist nichts.\n\n## Das Rezeptbuch\n- **Ort:** Es steht am linken Rand, sobald Rezepte da sind.\n- **Viele Rezepte:** Ab dem zehnten kommt eine zweite Spalte dazu.\n\n## Das musst du selbst machen\n1. **Laden neu starten:** Beende ihn und starte ihn neu.");
            P("Verweis auf den Satz davor fällt weg", "Beide Zeichnungen sind fertig|In die Kasse und auf GitHub ist noch nichts eingebaut",
                "Beide Zeichnungen sind fertig und im Browser in zwei Tabs offen. In die Kasse und auf GitHub ist davon noch nichts eingebaut.\n\n## Rezeptbuch\n- **Räume:** Kuchen stehen links.");
            P("Stichwort mit Aussage", "Viele Rezepte: Ab dem zehnten kommt eine Spalte dazu|Tempo: gleich schnell", "- **Viele Rezepte:** Ab dem zehnten kommt eine Spalte dazu.\n- **Tempo:** gleich schnell.");
            P("Stichwort fällt weg, wenn die Aussage allein genügt", "Die Umstellung ist durch|Die Seite lädt jetzt doppelt so schnell", "Die Umstellung ist durch.\n\n- **Leistung beim Blättern und Suchen in der Liste:** Die Seite lädt jetzt doppelt so schnell.");
            P("Stichwort mit langer Aussage", "Viele Rezepte: Ab dem zehnten kommt eine zweite Spalte dazu, unten wird die Seite breiter", "- **Viele Rezepte:** Ab dem zehnten kommt eine zweite Spalte dazu, unten wird die Seite breiter.\n- **Leistung:** Es war kein Unterschied messbar.");
            P("Stichwort sagt schon alles", "Zwei Fehler behoben|Tests: Alle 48 laufen fehlerfrei, im Protokoll kam nichts dazu", "- **Zwei Fehler behoben:** Ging jemand beim Laden zurück, blieb die Seite leer. Außerdem fehlte ein Knopf.\n- **Tests:** Alle 48 laufen fehlerfrei, im Protokoll kam nichts dazu.");
            P("Stichwort mit Unterpunkten", "Die Umstellung ist durch|Datenbank: Tabellen umbenannt|Oberfläche: Neue Knöpfe", "Die Umstellung ist durch.\n\n- Datenbank\n  - Tabellen umbenannt\n  - Index neu gebaut\n- Oberfläche\n  - Neue Knöpfe");

            P("fett gesetztes Stichwort ohne Aussage", "Die Rezepte sind sortiert|Auf dem Handy habe ich sie noch nicht getestet", "Die Rezepte sind sortiert, und die Suche findet jetzt auch Zutaten. Auf dem Handy habe ich sie noch nicht getestet.\n\n## Was neu ist\n- **Viele Rezepte**");
            P("fett gesetzte Punkte mit Aussage bleiben", "Bilder verkleinert|Zwei Fehler behoben", "- **Bilder verkleinert**\n- **Zwei Fehler behoben**");

            // Einschränkungen bekommen auf der Karte ein „!“ statt eines Hakens
            foreach (var s in new[] { "Auf dem Handy habe ich sie noch nicht getestet", "Am Laden habe ich dafür noch nichts geändert", "Committet ist nichts", "Zwei Tests schlagen fehl", "Not tested on macOS" }) Ok("Einschränkung: " + s, OfficeCaveat.In(s));
            foreach (var s in new[] { "Die Rezepte sind sortiert", "Kein Test ist fehlgeschlagen", "48 passed, 0 failed", "Tests laufen durch", "Die Suche braucht kein Internet mehr", null }) Ok("keine Einschränkung: " + s, !OfficeCaveat.In(s));

            // Kürzen: nur an Stellen, hinter denen nichts Wesentliches fehlt
            P("Einschränkung fällt nie weg", "Die Rezepte sind jetzt nach Kategorien sortiert, aber die Bilder fehlen noch", "Fertig! Die Rezepte sind jetzt nach Kategorien sortiert, aber die Bilder fehlen noch.");
            P("Bedingung auch nicht", "Anbieter A ist am günstigsten, wenn du unter 100 Bestellungen im Monat bleibst", "Anbieter A ist am günstigsten, wenn du unter 100 Bestellungen im Monat bleibst. Darüber lohnt sich B.");
            P("beginnt mit „Wenn“", "Wenn der Server neu startet, bleiben die Sitzungen jetzt erhalten", "Wenn der Server neu startet, bleiben die Sitzungen jetzt erhalten. Vorher musste sich jeder neu anmelden.");
            P("langer Satz: Anfang und Ende, Mitte weg", "Ich habe die komplette Preisberechnung … neu geschrieben|Die Tests laufen durch",
                "Ich habe die komplette Preisberechnung in der Datei `src/preise/berechnung.ts` für alle drei Länder mit den neuen Steuersätzen und den Rabatten für Stammkunden von Grund auf neu geschrieben und dabei gleich die alten Tests ersetzt. Die Tests laufen durch.");
            P("zwei Aussagen in einem Satz", "Der Warenkorb rechnet jetzt auch mit Gutscheinen|Auf dem Handy habe ich das noch nicht getestet", "Der Warenkorb rechnet jetzt auch mit Gutscheinen, und die Summe unten stimmt wieder. Der Fehler lag in der Rundung. Auf dem Handy habe ich das noch nicht getestet.\n\nSoll ich es veröffentlichen?");

            // Andere Bauarten
            P("nur Fließtext", "Ich konnte den Fehler nicht finden|Die Protokolle enden um 14:03 Uhr", "Ich konnte den Fehler nicht finden. Die Protokolle enden um 14:03 Uhr, und danach startet der Dienst neu. Vermutlich fehlt Speicher.");
            P("nur Liste", "Kopfzeile verkleinert|Bilder laden erst beim Scrollen|Alte Farben entfernt", "- Kopfzeile verkleinert\n- Bilder laden erst beim Scrollen\n- Schriften und Abstände an das neue Logo angepasst\n- Alte Farben entfernt");
            P("Satz mit Doppelpunkt vor der Liste", "Ich habe zwei Fehler behoben|Beim Speichern ging der letzte Buchstabe verloren", "Ich habe zwei Fehler behoben:\n\n1. Beim Speichern ging der letzte Buchstabe verloren.\n2. Das Fenster öffnete sich manchmal doppelt.");
            P("„Hier ist …“ kündigt nur an", "Neue Filter für Größe und Farbe|Sortierung nach Preis", "Hier ist die Übersicht der Änderungen:\n\n- Neue Filter für Größe und Farbe\n- Sortierung nach Preis");
            P("Tabelle und Code", "Anbieter A ist am günstigsten", "## Vergleich\n\n| Anbieter | Preis |\n|---|---|\n| A | 3 |\n\nAnbieter A ist am günstigsten.\n\n```js\nconst preis = 3;\n```");
            P("nur Überschrift und Tabelle", "Preise der drei Anbieter", "## Preise der drei Anbieter\n\n| Anbieter | Preis |\n|---|---|\n| A | 3 |");
            P("Frage am Ende zählt nicht", "Die Vorschau ist fertig", "Die Vorschau ist fertig.\n\nSoll ich sie veröffentlichen?");
            P("Angebot am Ende auch nicht", "Die Vorschau ist fertig", "Die Vorschau ist fertig. Du kannst mit „Passt“ oder „Erst ändern“ antworten. Sag Bescheid, wenn ich weitermachen soll.");
            P("Datei am Anfang ist kein Bruchstück", "Alle Tests laufen durch|datum.ts liest jetzt auch amerikanische Angaben", "**Alle Tests laufen durch.** Der letzte Fehler steckte im Datum.\n\n- `src/zeit/datum.ts` liest jetzt auch amerikanische Angaben");

            // Englisch
            P("englisch mit Liste", "I fixed the login bug that kicked users out after five minutes|Tests: All 48 tests pass", "I fixed the login bug that kicked users out after five minutes. The session token was refreshed too late, so the server rejected it.\n\n- **Token refresh:** Runs one minute earlier now.\n- **Tests:** All 48 tests pass.\n\nLet me know if you want me to deploy it.");
            P("englischer Fließtext mit Einschränkung", "The build is green again|I haven't tested the release job yet", "The build is green again. The failure came from a missing variable, which I added to the workflow. I haven't tested the release job yet.");
            P("englische Einleitung", "Faster startup: the app now loads plugins lazily|Smaller download: removed two unused libraries", "Done. Here's what changed:\n\n1. **Faster startup** – the app now loads plugins lazily, so the window appears in under a second.\n2. **Smaller download** – removed two unused libraries.");

            // Beliebige Zusammenstellungen: nie zu hoch, nie leer, kein Rest von Markdown
            string[] parts = { "Die Suche ist jetzt schneller.", "Ich habe die Preise in `a/b/preise.ts` geändert, weil der alte Rabatt falsch war.", "**Ort:** Es steht rechts.", "- **Viele Rezepte:** Ab dem zehnten kommt eine Spalte dazu", "- den Platz wechseln", "## Noch offen", "## Ergebnis", "Soll ich weitermachen?", "| a | b |", "```\ncode\n```", "1. Alle Tests laufen durch (842 Stück), im Protokoll steht nichts", "The tests pass, but the docs are old.", "Kam jemand beim Weggehen zurück, blieben alle stehen.", "\n", "  - tiefer eingerückt", "WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW" };
            var z = new Random(7);
            string bad = "";
            for (int i = 0; i < 1500 && bad == ""; i++)
            {
                var text = string.Join(z.Next(2) == 0 ? "\n" : "\n\n", Enumerable.Range(0, 1 + z.Next(7)).Select(_ => parts[z.Next(parts.Length)]));
                var pts = OfficeBook.Points(text);
                if (pts.Count is < 1 or > 3 || CardHeight(pts) > 103 || pts.Any(p => p.Length < 8 || p.Contains("**") || p.Contains('`') || p.EndsWith(":"))) bad = text.Replace("\n", "⏎") + " → " + string.Join("|", pts);
            }
            Same("1500 zufällige Antworten", "", bad);
        }

        static int CardHeight(List<string> points) => PixelCards.Card(new OfficePerson { Id = "karte", Name = "Chat", State = OfficeState.Queued, Done = points }, 1e6, -1).H;
    }
}
