using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
namespace DynamicIsland
{
    /// <summary>Freie Tage an der Island: Ring ab 15 Uhr am Vortag, ein Hinweis um 18 Uhr und die Seite (Rechnung in Services/FreieTage.cs).</summary>
    public partial class IslandWindow
    {
        public readonly SchoolHolidays School = new SchoolHolidays();
        DateTime freeDemoAt, freeDemoUntil;
        string freeDemoLand;
        bool FreeDemo => DateTime.Now < freeDemoUntil;
        DateTime FreeNow => FreeDemo ? freeDemoAt : DateTime.Now;

        public DateTime FreeToday => FreeNow.Date;
        public string FreeLand => FreeDemo ? freeDemoLand : FreeDays.Known(Settings.FreeLand) ? Settings.FreeLand : "";
        public string FreeState => FreeLand + FreeToday.ToString("yyyyMMdd") + Settings.FreeBridge + Settings.FreeSchool + freeVersion;
        int freeVersion;

        /// <summary>Erfundene Ferien nur in der Vorführung.</summary>
        IEnumerable<FreeEntry> FreeSchoolList => FreeDemo
            ? new[] { new FreeEntry { From = new DateTime(2026, 12, 24), To = new DateTime(2027, 1, 8), Name = "Weihnachtsferien", Kind = FreeKind.School } }
            : Settings.FreeSchool ? School.For(FreeLand) : null;

        public List<FreeEntry> FreeList => FreeDays.Coming(FreeToday, FreeLand, Settings.FreeBridge, FreeSchoolList);

        string freeNewsKey;
        FreeNews freeNews;

        /// <summary>Alle zwei Sekunden aus ExtrasTick.</summary>
        void FreeTick()
        {
            string land = FreeLand;
            if (land != "" && Settings.FreeSchool && !FreeDemo) _ = School.TickAsync(land);

            string key = land + FreeToday.ToString("yyyyMMdd");
            if (key != freeNewsKey) { freeNewsKey = key; freeNews = FreeDays.Tomorrow(FreeToday, land); }
            var news = Settings.FreeRing || FreeDemo ? freeNews : null;

            var ring = activities.OfType<FreeRingActivity>().FirstOrDefault();
            bool want = news != null && FreeNow.Hour >= 15;
            if (ring != null && (!want || ring.News != news)) { End(ring); ring = null; }
            if (want && ring == null) Add(new FreeRingActivity(this, news));

            if (news == null || FreeDemo || FreeNow.Hour < 18 || fsHidden || IntroRunning || expandedAct != null) return;
            string today = FreeToday.ToString("yyyy-MM-dd");
            if (Settings.FreeShown == today) return;
            if (!AtPc) return;
            Settings.FreeShown = today;
            Settings.Save();
            FreeAlert(news);
        }

        void FreeAlert(FreeNews news) => Alert("free-tomorrow", 9, g =>
        {
            g.Banner = true;
            g.Glyph = FreeDaysActivity.Glyph; g.Accent = FreeDaysActivity.Tint;
            g.Title = news.Title; g.Subtitle = news.Sub;
            g.CompactW = 360;
            g.TapAction = () => { ShowFreeDays(); return true; };
        });

        public void ShowFreeDays()
        {
            var a = activities.OfType<FreeDaysActivity>().FirstOrDefault() ?? new FreeDaysActivity(this) { Host = this };
            if (activities.Contains(a)) Rebuild(a); else Add(a);
            Expand(a);
        }

        /// <summary>/test?event=free: at=2026-12-24T18:00, land=BY, alert=1 Hinweis, page=1 Seite, secs=20 · off=1 beendet die Vorführung</summary>
        bool FreeTest(string evt, NameValueCollection q)
        {
            if (evt != "free") return false;
            if (q["off"] == "1") { freeDemoUntil = DateTime.MinValue; FreeTick(); return true; }
            if (!DateTime.TryParse(q["at"], CultureInfo.InvariantCulture, DateTimeStyles.None, out freeDemoAt)) freeDemoAt = new DateTime(2026, 12, 24, 18, 0, 0);
            freeDemoLand = FreeDays.Known(q["land"]) ? q["land"] : "BY";
            freeDemoUntil = DateTime.Now.AddSeconds(int.TryParse(q["secs"], out var n) ? n : 20);
            hintMute = DateTime.Now.AddMilliseconds(300);
            FreeTick();
            if (q["alert"] == "1" && freeNews != null) FreeAlert(freeNews);
            if (q["page"] == "1") ShowFreeDays();
            return true;
        }

        /// <summary>Nach dem Einspielen einer Sicherung: alles neu anwenden, auch die Tastenkürzel.</summary>
        public void SettingsReplaced()
        {
            ApplySettings();
            RegisterHotkeys();
            RefreshCatsIfChanged();
            OfficeChanged();
            if (Settings.DiscordEnabled) Discord.Restart(); else Discord.Stop();
            if (Settings.TeamsEnabled) Teams.Restart(); else Teams.Stop();
        }
    }
}
