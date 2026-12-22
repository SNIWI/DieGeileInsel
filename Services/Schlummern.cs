using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DynamicIsland
{
    /// <summary>Ein Hinweis, der später noch einmal kommt.</summary>
    public sealed class SnoozedHint
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Category { get; set; } = "other";
        public string Title { get; set; } = "";
        public string Sub { get; set; } = "";
        /// <summary>Wann der Hinweis zuerst kam.</summary>
        public DateTime At { get; set; }
        public DateTime Due { get; set; }
        /// <summary>Beginn des Termins, damit „in 15 Minuten“ später noch stimmt.</summary>
        public DateTime? EventAt { get; set; }
        /// <summary>Aussehen und Aktionen des Originals; nach einem Neustart leer.</summary>
        [JsonIgnore] public object Source { get; set; }
    }

    /// <summary>Regeln und Speicher fürs Schlummern. Die Datei ist verschlüsselt, weil Nachrichten darin stehen können.</summary>
    public static class Snooze
    {
        /// <summary>Ab so vielen Minuten vorher steht der Hinweis als Ring neben der Island.</summary>
        public const int RingMinutes = 10;
        static readonly string[] Kinds = { "message", "reminder", "download", "github", "claude" };

        static string FilePath => Path.Combine(Program.DataDir, "geschlummert.dat");

        /// <summary>Darf dieser Hinweis schlummern? Nicht: Anrufe, Regler, Kopieren, Rückfragen von Claude und die Regenwarnung.</summary>
        public static bool Allowed(string id, string category, string rawCategory = null) =>
            Array.IndexOf(Kinds, category) >= 0 && id != "claude-wait" && rawCategory != "claudewait" && id != "rain-soon" && id != "reply";

        /// <summary>Zeitpunkt zu „10“, „60“ (Minuten) oder „morgen“ (9 Uhr; nachts vor 5 Uhr ist damit derselbe Tag gemeint).</summary>
        public static DateTime Due(string choice, DateTime now) => choice switch
        {
            "60" => now.AddHours(1),
            "morgen" => now.Date.AddDays(now.Hour < 5 ? 0 : 1).AddHours(9),
            _ => now.AddMinutes(10)
        };

        /// <summary>Untertitel beim Wiederkommen: Termine neu gerechnet, sonst mit der ersten Uhrzeit.</summary>
        public static string SubText(SnoozedHint h, DateTime now)
        {
            if (h.EventAt is DateTime e)
            {
                int m = (int)Math.Round((e - now).TotalMinutes);
                string when = m > 0 && m < 60 ? "in " + m + (m == 1 ? " Minute" : " Minuten")
                    : m == 0 ? "beginnt jetzt"
                    : m < 0 && m > -60 ? "seit " + -m + (m == -1 ? " Minute" : " Minuten")
                    : e.Date == now.Date ? (m > 0 ? "heute um " : "war heute um ") + e.ToString("HH:mm")
                    : (m > 0 ? "am " : "war am ") + e.ToString("dd.MM.") + " um " + e.ToString("HH:mm");
                string sub = h.Sub ?? "";
                if (when.EndsWith(e.ToString("HH:mm"))) sub = sub.Replace(" · " + e.ToString("HH:mm"), "");   // Uhrzeit nicht doppelt
                int dot = sub.IndexOf(" · ", StringComparison.Ordinal);   // Uhrzeit und Ort bleiben stehen
                return dot >= 0 ? when + sub.Substring(dot) : when;
            }
            string from = "von " + (h.At.Date == now.Date ? "" : h.At.Date == now.Date.AddDays(-1) ? "gestern " : h.At.ToString("dd.MM. ")) + h.At.ToString("HH:mm");
            return string.IsNullOrWhiteSpace(h.Sub) ? from : h.Sub + " · " + from;
        }

        /// <summary>„14:40“, „morgen 9:00“ – wann er wiederkommt.</summary>
        public static string DueText(DateTime due, DateTime now) =>
            due <= now ? "gleich" : due.Date == now.Date ? due.ToString("HH:mm") : due.Date == now.Date.AddDays(1) ? "morgen " + due.ToString("H:mm") : due.ToString("dd.MM. H:mm");

        public static void Save(List<SnoozedHint> list)
        {
            try
            {
                if (list.Count == 0) { if (File.Exists(FilePath)) File.Delete(FilePath); return; }
                var enc = Secret.Protect(JsonSerializer.Serialize(list));
                if (string.IsNullOrEmpty(enc)) return;   // nie im Klartext
                Directory.CreateDirectory(Program.DataDir);
                File.WriteAllText(FilePath + ".tmp", enc);
                File.Move(FilePath + ".tmp", FilePath, true);
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        public static List<SnoozedHint> Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return new List<SnoozedHint>();
                var json = Secret.Unprotect(File.ReadAllText(FilePath));
                var list = string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<List<SnoozedHint>>(json);
                return list?.Where(h => h != null && !string.IsNullOrWhiteSpace(h.Title)).ToList() ?? new List<SnoozedHint>();
            }
            catch (Exception ex) { Program.Log(ex); return new List<SnoozedHint>(); }
        }
    }
}
