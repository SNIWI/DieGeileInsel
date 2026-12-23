using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;

namespace DynamicIsland
{
    /// <summary>
    /// Leiht sich die Zwischenablage, um Text in eine andere App einzufügen, und legt danach zurück, was vorher darin lag:
    /// Text, formatierten Text, Bild oder Dateien. Wirft nie Fehler. Nur im Oberflächen-Thread benutzen.
    /// </summary>
    public sealed class ClipLoan
    {
        [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();

        readonly Action mine;
        DataObject before;
        string text;
        bool saved, changed;
        uint number;

        /// <param name="mine">Wird vor und nach jeder eigenen Änderung gerufen, damit die Island sie nicht als „Kopiert“ meldet.</param>
        public ClipLoan(Action mine = null) => this.mine = mine;

        /// <summary>Text hineinlegen; beim ersten Mal vorher sichern, was darin liegt.</summary>
        public bool Put(string s)
        {
            if (!saved)
            {
                saved = true;
                try { before = Copy(Clipboard.GetDataObject()); } catch (Exception) { }
            }
            uint start = GetClipboardSequenceNumber();
            bool ok = Change(() => Clipboard.SetText(s ?? ""));
            number = GetClipboardSequenceNumber();
            changed |= ok || number != start;
            text = s ?? "";
            return ok;
        }

        /// <summary>Den alten Inhalt zurücklegen. War nichts darin, ist sie danach wieder leer. Hat inzwischen jemand etwas Neues kopiert, bleibt das.</summary>
        public void GiveBack()
        {
            if (!changed) return;
            changed = false;
            if (GetClipboardSequenceNumber() != number && !Mine()) { before = null; return; }
            var d = before;
            before = null;
            if (d == null) Change(Clipboard.Clear); else Change(() => Clipboard.SetDataObject(d, true));
        }

        bool Mine()
        {
            try { return Clipboard.ContainsText() && Clipboard.GetText() == text; } catch (Exception) { return false; }
        }

        bool Change(Action act)
        {
            for (int i = 0; ; i++)
            {
                mine?.Invoke();
                try { act(); mine?.Invoke(); return true; }
                catch (Exception ex)   // eine andere App hält sie gerade fest
                {
                    if (i == 2) { Program.Log(ex); return false; }
                    System.Threading.Thread.Sleep(40);
                }
            }
        }

        // =====================================================================
        //  Was gesichert wird
        // =====================================================================
        const string DropEffect = "Preferred DropEffect", Png = "PNG";
        /// <summary>Damit markieren Passwort-Manager Geheimes (siehe <see cref="ClipGuard"/>). Muss beim Zurücklegen dranbleiben.</summary>
        static readonly string[] Marks = { "ExcludeClipboardContentFromMonitorProcessing", "Clipboard Viewer Ignore", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard" };

        /// <summary>
        /// Eigene Kopie eines Inhalts, die auch dann noch gilt, wenn die Zwischenablage längst etwas anderes enthält:
        /// Text, RTF, HTML, Bild, Dateien (mit „Ausschneiden“ oder „Kopieren“) und die Markierung „geheim“. null = leer oder nichts davon.
        /// </summary>
        public static DataObject Copy(IDataObject from)
        {
            if (from == null) return null;
            var to = new DataObject();
            bool any = false;

            bool Has(string format) { try { return from.GetDataPresent(format, false); } catch (Exception) { return false; } }
            object Get(string format, bool convert = false)
            {
                try { return from.GetDataPresent(format, convert) ? from.GetData(format, convert) : null; }
                catch (Exception) { return null; }   // ein kaputtes Format soll die anderen nicht mitreißen
            }
            bool Set(string format, object data, bool convert = false)
            {
                if (data is MemoryStream m) data = m.Length > 0 ? new MemoryStream(m.ToArray()) : null;
                if (data == null || data is string s && s.Length == 0) return false;
                to.SetData(format, data, convert);
                return any = true;
            }

            Set(DataFormats.UnicodeText, Get(DataFormats.UnicodeText, true) as string, true);
            foreach (var f in new[] { DataFormats.Rtf, DataFormats.Html }) if (Get(f) is object o && (o is string || o is MemoryStream)) Set(f, o);

            if (Get(DataFormats.FileDrop, true) is string[] files && files.Length > 0 && Set(DataFormats.FileDrop, files.Clone(), true))
                Set(DropEffect, Get(DropEffect) as MemoryStream);   // sonst würde aus „Ausschneiden“ „Kopieren“

            // Tabellenprogramme malen das Bild erst beim Abholen und melden sich bei großen Bereichen mit einem Fenster
            if (!Has("XML Spreadsheet") && !Has("Biff8"))
            {
                Set(Png, Get(Png) as MemoryStream);                 // nur hier überlebt Durchsichtigkeit
                if (!Set(DataFormats.Dib, Get(DataFormats.Dib) as MemoryStream) && Get(DataFormats.Bitmap, true) is BitmapSource img)
                {
                    if (img.CanFreeze) img.Freeze();
                    Set(DataFormats.Bitmap, img, true);
                }
            }
            if (!any) return null;
            foreach (var f in Marks)
            {
                bool marked;
                try { marked = from.GetDataPresent(f, false); } catch (Exception) { marked = true; }
                if (marked && !Set(f, Get(f) as MemoryStream)) Set(f, new MemoryStream(new byte[4]));   // nicht lesbar: lieber geheim
            }
            return to;
        }
    }
}
