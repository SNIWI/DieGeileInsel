using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace DynamicIsland
{
    /// <summary>Inhalt einer Sicherungsdatei.</summary>
    public sealed class BackupFile
    {
        public string App { get; set; } = Backup.AppName;
        public int Format { get; set; } = 1;
        public string Version { get; set; } = "";
        public DateTime At { get; set; }
        /// <summary>Genauer Stand für „Rückgängig“ auf diesem PC (siehe Snapshot), keine Datei zum Weitergeben.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Exact { get; set; }
        public Dictionary<string, JsonElement> Settings { get; set; } = new Dictionary<string, JsonElement>();
        /// <summary>Katzenfotos: Dateiname → Base64.</summary>
        public Dictionary<string, string> Photos { get; set; } = new Dictionary<string, string>();
    }

    /// <summary>
    /// Einstellungen in eine Datei speichern und auf einem anderen PC laden. Es kommt nur hinein, was hier in einer Gruppe steht:
    /// neue Felder bleiben draußen, bis jemand sie bewusst einträgt (die automatische Prüfung meldet vergessene).
    /// </summary>
    public static class Backup
    {
        public const string AppName = "DieGeileInsel";
        public const string DaysKey = "days";

        public sealed class Group
        {
            public string Key, Title;
            public string[] Names;
        }

        static string[] L(string names) => names.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

        public static readonly Group[] Groups =
        {
            new Group { Key = "look", Title = "Aussehen und Farben", Names = L(@"
                Scale PageScale PageWide LayoutVersion NavIconsColor PageFont PageStyle PageLooks DesignPro CleanAnim HopMode IslandFixedCenter IdlePill PeekLevel PeekDelay PeekLine MapRim
                HideInFullscreen AutoHide HideWithActivities HideDelay NotchMode NotchShape NotchCorner NotchHoverOpen FollowNewMonitor
                Material GlassTint AccentColor AccentScheme SpotifyColor RecentColors CustomSchemes IslandRim AppColors
                Clock24 ClockSeconds ClockDate ClockStyle ClockSize ClockBattery IdlePlayer IdlePlayerMinutes
                Lyrics LyricsHome LyricsPill LyricsHomeSize PointerFx SeasonsOn SeasonsOff SeasonStrength GameStyle GameDark GamePro GameWorld GameChange GameDeco GameInk PlainColors PlainAnims LayoutMap LayoutFill LayoutCell ShrineEnd LayoutPlayer LayoutAnims RingLook RingLooks") },
            new Group { Key = "alerts", Title = "Hinweise und Animationen", Names = L(@"
                ShowVolume ShowClipboard ShowCapsLock ShowBluetooth ShowPrivacy ShowScreenshots ShowDownloads ShowWifiName ShowPowerMode ShowMonitors ShowRadios ShowBatteryTime
                DoneAnimation AnimEvents AnimModes GlowStyle GlowStyles AlertSize AlertMotion AlertPriority AlertStack AlertStackSide
                AnimColors AnimSchemes WaitStyles WaitSchemes IconMotion LaptopAnimParts LaptopPlace OrbitLook OrbitEnd Light LightEach Lights
                ChargeAnim ChargeAnimParts ChargeAnimSpeed ChargeColor ChargeScheme ChargePlace
                BatteryFullAlert BatteryFullAt BatteryCritical BatteryGlow BatteryLow BatteryHigh FeatureVersion
                MirrorNotifications ReplyApps ReplyAutoSend ReplyBackground ReplyReturn CalendarRemind CalendarSpeak CalendarAtStart TodoReminders TodoSpeak
                LogitechEnabled LogitechWarnAt AirPodsPopup AirPodsLowBattery AirPodsModeHint ClaudeLimitWarn GitHubAlerts GitHubCiPill SysWarn RainAlert
                FocusHold FocusWithPomodoro FocusMinutes Modes ModesVersion LastMode HintLog FreeRing") },
            new Group { Key = "pages", Title = "Seiten, Ringe und Tastenkürzel", Names = L(@"
                DashboardTiles TilesVersion Pages WidgetPages PagesVersion Hotkeys Shortcuts DashPlayer KeepPlayer LastTimerSeconds WorldClocks
                Countdowns CountdownPill CountdownSoonDays RingMax RingSide RingHints RingHintStyle RingHintMain LiveRank LivePlace LiveSide
                WeatherEnabled CalendarEnabled CalendarWithWeather TodoShowAll ClipHistory MessageHistory ShelfDrop ShakeShelf DropTools
                AiEnabled GeminiModel AiProvider AiModelFor AiTranslateTo AiMiddleClickOcr ClaudeEnabled OfficeOnPermission OfficeOnTap OfficeDock OfficeSize OfficeFold OfficeOpenOnAsk OfficeQueue SeasonOffice
                DiscordEnabled TeamsEnabled GitHubEnabled AirPodsEnabled AirPodsAutoPause AirPodsAutoResume AirPodsAutoSwitch AirPodsSwitchCommunications AirPodsRssi AirPodsAap AirPodsTakeOver
                TerminalShell PrompterSpeed PrompterVoice PrompterSize ProfilesOn Profiles AppBubbles FreeLand FreeSchool FreeBridge") },
            new Group { Key = "cats", Title = "Katzen und Begleiter", Names = L(@"
                ShowCats CatsMode CatsSide CatsStayVisible CatsCurl CatsWalk CatsVibe CatsMoodAuto Cats CompanionPack SeasonCats CatTree") },
            new Group { Key = DaysKey, Title = "Meine Tage", Names = L("OwnDays OwnDaySoon FeastsChristian FeastsMuslim FeastsJewish MuslimShift") },
        };

        /// <summary>Kommt nie in die Datei: Zugänge, Adressen, Standort, Namen, Verläufe und was nur für diesen PC gilt.</summary>
        public static readonly string[] Never = L(@"
            GeminiKeyProtected AiKeysProtected TodoClientId TodoRefresh TodoListId CalendarUrls WeatherCity WeatherUseLocation
            DiscordClientId DiscordClientSecretEnc DiscordClientSecret DiscordClientSecretOld DiscordAccessTokenEnc DiscordAccessToken DiscordAccessTokenOld DiscordRefreshTokenEnc DiscordRefreshToken DiscordRefreshTokenOld DiscordTokenExpires
            TeamsTokenEnc TeamsToken TeamsTokenOld SpotifyClientId SpotifyAccessTokenEnc SpotifyAccessToken SpotifyAccessTokenOld SpotifyRefreshTokenEnc SpotifyRefreshToken SpotifyRefreshTokenOld SpotifyTokenExpires
            GitHubTokenEnc GitHubToken LastFmOn LastFmKey LastFmUser LastFmSecretEnc LastFmSecret LastFmSessionEnc LastFmSession
            SeenApps SeenDevices DeviceColors AirPodsNameFilter AirPodsImported AirPodsOffered AirPodsOwnModel PosX PosY MonitorName MonitorId IntroSeen Extensions ExtensionsSeen
            ObsidianEnabled ObsidianVault ObsidianTarget ObsidianFolder ObsidianNote ObsidianTime PhoneShare PrompterText
            ModePeople MapMarks OwnDayShown CountdownShown FreeShown DoneDay DoneCount UpdateCheck UpdateMode UpdateLastCheck UpdateSnoozed UpdateSkipped Unknown");

        const int PhotoMax = 4 * 1024 * 1024;
        static readonly string[] PhotoTypes = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
        static PropertyInfo Prop(string name) => typeof(Settings).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        // ---------------- Speichern ----------------
        public static string Export(Settings s, bool ownDays, string version, DateTime now)
        {
            var f = new BackupFile { Version = version, At = now };
            foreach (var g in Groups.Where(g => ownDays || g.Key != DaysKey))
                foreach (var name in g.Names)
                {
                    var p = Prop(name);
                    if (p == null) continue;   // gibt es auf dieser Plattform nicht
                    var value = p.GetValue(s);   // auch leere Werte: „keine eigene Farbe“ ist eine Einstellung
                    f.Settings[name] = name == "Cats" && value != null ? PackCats((List<CatConfig>)value, f.Photos)
                        : JsonDocument.Parse(HidePaths(JsonSerializer.Serialize(value, p.PropertyType), Home)).RootElement.Clone();
                }
            return JsonSerializer.Serialize(f, new JsonSerializerOptions { WriteIndented = true });
        }

        // ---------------- Pfade im Benutzerordner (enthalten den Windows-Namen) ----------------
        const string HomeVar = "%USERPROFILE%";
        static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        static string InJson(string text) => JsonEncodedText.Encode(text).ToString();

        /// <summary>JSON-Text: „C:\Users\Name\…“ wird zu „%USERPROFILE%\…“ (auch mit Schrägstrichen).</summary>
        public static string HidePaths(string json, string home)
        {
            home = home?.TrimEnd('\\', '/');
            if (string.IsNullOrEmpty(home)) return json;
            foreach (var h in new[] { home, home.Replace('\\', '/') })
                json = Regex.Replace(json, Regex.Escape(InJson(h)) + @"(?=[\\/""])", HomeVar, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return json;
        }

        /// <summary>Gegenstück beim Laden: der Benutzerordner dieses PCs.</summary>
        public static string ShowPaths(string json, string home) =>
            string.IsNullOrEmpty(home) ? json : json.Replace(HomeVar, InJson(home.TrimEnd('\\', '/')), StringComparison.OrdinalIgnoreCase);

        // ---------------- Rückgängig ----------------
        /// <summary>Der genaue Stand aller Bereiche, nur für diesen PC: Pfade, Fotos jeder Größe und leere Werte bleiben, wie sie sind.</summary>
        public static string Snapshot(Settings s, string version, DateTime now)
        {
            var f = new BackupFile { Version = version, At = now, Exact = true };
            foreach (var name in Groups.SelectMany(g => g.Names))
                if (Prop(name) is PropertyInfo p) f.Settings[name] = JsonSerializer.SerializeToElement(p.GetValue(s), p.PropertyType);
            return JsonSerializer.Serialize(f, new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Genauen Stand zurückholen: erst alles lesen, dann setzen – bei einem Lesefehler ändert sich nichts.</summary>
        public static void Restore(BackupFile f, Settings target)
        {
            var values = new List<(PropertyInfo Prop, object Value)>();
            foreach (var name in Groups.SelectMany(g => g.Names))
                if (Prop(name) is PropertyInfo p && p.CanWrite && f.Settings.TryGetValue(name, out var el))
                    values.Add((p, JsonSerializer.Deserialize(el.GetRawText(), p.PropertyType)));
            foreach (var (p, v) in values) p.SetValue(target, v);
        }

        /// <summary>Fotos wandern mit, der Pfad (mit dem Windows-Namen darin) nicht.</summary>
        static JsonElement PackCats(List<CatConfig> cats, Dictionary<string, string> photos)
        {
            var list = JsonSerializer.SerializeToNode(cats).AsArray();
            foreach (var c in list)
            {
                if (c == null) continue;
                string path = (string)c["PhotoPath"], keep = "";
                try
                {
                    if (!string.IsNullOrEmpty(path) && File.Exists(path) && new FileInfo(path).Length <= PhotoMax)
                    {
                        keep = "foto" + (photos.Count + 1) + Path.GetExtension(path).ToLowerInvariant();
                        photos[keep] = Convert.ToBase64String(File.ReadAllBytes(path));
                    }
                }
                catch (Exception ex) { Program.Log(ex); keep = ""; }
                c["PhotoPath"] = keep;
                if (keep == "") c["UsePhoto"] = false;
            }
            return JsonSerializer.SerializeToElement(list);
        }

        // ---------------- Laden ----------------
        /// <summary>Datei lesen; null, wenn es keine Sicherung der Island ist.</summary>
        public static BackupFile Read(string json, out string error)
        {
            error = "Das ist keine Sicherung der Geilen Insel.";
            try
            {
                var f = JsonSerializer.Deserialize<BackupFile>(json);
                if (f?.App != AppName || f.Settings == null || f.Settings.Count == 0 || !json.Contains("\"App\"")) return null;
                if (f.Format > 1) { error = "Die Sicherung stammt aus einer neueren Version. Bitte zuerst die Island aktualisieren."; return null; }
                f.Photos ??= new Dictionary<string, string>();
                error = null;
                return f;
            }
            catch (JsonException) { return null; }
        }

        public static bool Has(BackupFile f, string group) => Groups.First(g => g.Key == group).Names.Any(f.Settings.ContainsKey);

        /// <summary>Ausgewählte Bereiche übernehmen. Unlesbare Werte werden übersprungen. Liefert die Zahl der übernommenen Felder.</summary>
        public static int Apply(BackupFile f, Settings target, ICollection<string> groups, string photoDir)
        {
            // erst in frische Einstellungen, dann wie beim Laden anheben: So passt auch eine ältere Sicherung
            var fresh = new Settings();
            var names = new List<string>();
            var empty = new List<string>();
            foreach (var g in Groups)
                foreach (var name in g.Names)
                {
                    var p = Prop(name);
                    if (p == null || !p.CanWrite || !f.Settings.TryGetValue(name, out var el)) continue;
                    try
                    {
                        var v = JsonSerializer.Deserialize(ShowPaths(el.GetRawText(), Home), p.PropertyType);
                        if (v == null) { if (groups.Contains(g.Key)) empty.Add(name); continue; }
                        p.SetValue(fresh, v);
                        if (groups.Contains(g.Key)) names.Add(name);
                    }
                    catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException) { }
                }
            fresh.Cats?.RemoveAll(c => c == null);
            Settings.Fix(fresh);
            names.AddRange(empty.Where(n => Prop(n).GetValue(fresh) == null));   // leer zählt nur, wo leer erlaubt ist (z. B. ChargeColor = Grün)
            fresh.Scale = Math.Max(0.6, Math.Min(2, fresh.Scale));
            fresh.PageScale = Math.Max(0.5, Math.Min(1.5, fresh.PageScale));
            fresh.HideDelay = Math.Max(0.5, Math.Min(600, fresh.HideDelay));
            if (names.Contains("Cats")) UnpackCats(fresh.Cats, f.Photos, photoDir);
            foreach (var name in names)
            {
                var p = Prop(name);
                p.SetValue(target, p.GetValue(fresh));
            }
            ModeRules.Fix(target);   // hängt die Personen wieder an ihre Modi
            return names.Count;
        }

        static void UnpackCats(List<CatConfig> cats, Dictionary<string, string> photos, string dir)
        {
            foreach (var c in cats)
            {
                string name = c.PhotoPath ?? "", ext = Path.GetExtension(name).ToLowerInvariant();
                c.PhotoPath = "";
                if (name == "") continue;
                try
                {
                    if (photos.TryGetValue(name, out var data) && Array.IndexOf(PhotoTypes, ext) >= 0 && data.Length <= PhotoMax * 4L / 3 + 4)
                    {
                        Directory.CreateDirectory(dir);
                        var dest = Path.Combine(dir, Guid.NewGuid().ToString("N") + ext);
                        File.WriteAllBytes(dest, Convert.FromBase64String(data));
                        c.PhotoPath = dest;
                    }
                }
                catch (Exception ex) { Program.Log(ex); }
                if (c.PhotoPath == "") c.UsePhoto = false;
            }
        }
    }
}
