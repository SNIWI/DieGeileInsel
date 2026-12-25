using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland
{
    public sealed class WeatherHour { public DateTime Time; public double Temp; public int Code; public bool Day; public int Rain; }
    public sealed class WeatherDay { public DateTime Date; public DateTime? Sunrise, Sunset; public double Max, Min; public int Code; public int Rain; }

    /// <summary>
    /// Wetter von Open-Meteo (kostenlos, ohne Konto/Schlüssel).
    /// Ort: der in den Einstellungen eingetragene, sonst der Windows-Standort.
    /// </summary>
    public sealed class WeatherService
    {
        static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        readonly Settings settings;

        public WeatherService(Settings s) => settings = s;

        public bool HasData { get; private set; }
        public string Place { get; private set; } = "";
        public double Temp, Feels, Wind;
        public int Code, Humidity;
        public bool IsDay = true;
        public readonly List<WeatherHour> Hours = new List<WeatherHour>();
        public readonly List<WeatherDay> Days = new List<WeatherDay>();
        /// <summary>Alle Stunden der nächsten 7 Tage (Tagesansicht der Wetter-Seite).</summary>
        public readonly List<WeatherHour> AllHours = new List<WeatherHour>();
        public DateTime LastUpdate { get; private set; }
        public string Error { get; private set; } = "";
        public event Action Changed;

        bool busy;
        string lastCity;
        double lat, lon;
        bool havePos;
        int fails;
        DateTime retryAt;

        /// <summary>Letzte Abfrage scheiterte (kein Internet o. Ä.).</summary>
        public bool Offline => fails > 0;
        /// <summary>Netzwerk ist wieder da: nicht auf die nächste Wartezeit warten.</summary>
        public void NetworkBack() { retryAt = DateTime.MinValue; }
        void Failed(Exception ex)
        {
            retryAt = DateTime.Now.AddMinutes(Math.Min(15, 1 << Math.Min(4, fails)));   // 1, 2, 4, 8, dann alle 15 Minuten
            fails++;
            Program.Log(ex);
        }

        public async Task RefreshAsync(bool force = false)
        {
            if (busy || !settings.WeatherEnabled) return;
            if (!force && (HasData && (DateTime.Now - LastUpdate).TotalMinutes < 15 || DateTime.Now < retryAt)) return;
            busy = true;
            try
            {
                if (!await EnsureLocationAsync()) { Changed?.Invoke(); return; }
                string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString(Inv) + "&longitude=" + lon.ToString(Inv) +
                             "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m,relative_humidity_2m" +
                             "&hourly=temperature_2m,weather_code,is_day,precipitation_probability" +
                             "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,sunrise,sunset" +
                             "&timezone=auto&forecast_days=7";
                var j = JsonNode.Parse(await http.GetStringAsync(url));
                var cur = j["current"];
                Temp = D(cur["temperature_2m"]);
                Feels = D(cur["apparent_temperature"]);
                Wind = D(cur["wind_speed_10m"]);
                Humidity = (int)D(cur["relative_humidity_2m"]);
                Code = (int)D(cur["weather_code"]);
                IsDay = D(cur["is_day"]) > 0.5;

                Hours.Clear();
                AllHours.Clear();
                var h = j["hourly"];
                var ht = h["time"].AsArray();
                var now = DateTime.Now;
                for (int i = 0; i < ht.Count; i++)
                {
                    var t = DateTime.Parse(ht[i].GetValue<string>(), Inv);
                    var wh = new WeatherHour
                    {
                        Time = t,
                        Temp = D(h["temperature_2m"][i]),
                        Code = (int)D(h["weather_code"][i]),
                        Day = D(h["is_day"][i]) > 0.5,
                        Rain = (int)D(h["precipitation_probability"][i])
                    };
                    AllHours.Add(wh);                                     // alle Stunden (für die Tagesansicht)
                    if (t >= now.AddMinutes(-30) && Hours.Count < 12) Hours.Add(wh);   // die nächsten 12
                }

                Days.Clear();
                var d = j["daily"];
                var dt = d["time"].AsArray();
                for (int i = 0; i < dt.Count; i++)
                    Days.Add(new WeatherDay
                    {
                        Date = DateTime.Parse(dt[i].GetValue<string>(), Inv),
                        Sunrise = Sun(d["sunrise"]?[i]), Sunset = Sun(d["sunset"]?[i]),
                        Max = D(d["temperature_2m_max"][i]),
                        Min = D(d["temperature_2m_min"][i]),
                        Code = (int)D(d["weather_code"][i]),
                        Rain = (int)D(d["precipitation_probability_max"][i])
                    });

                HasData = true;
                Error = "";
                fails = 0;
                LastUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                Error = "Wetter konnte nicht geladen werden.";
                Failed(ex);
            }
            finally
            {
                busy = false;
                Changed?.Invoke();
            }
        }

        /// <summary>Erfundenes Wetter für Bilder und Tests (/test?event=weather): wolkiger Morgen, Schauer am Mittag, klarer Abend.</summary>
        public void FillDemo()
        {
            int[] codes = { 2, 3, 61, 61, 95, 3, 1, 0 };
            var start = DateTime.Today.AddHours(DateTime.Now.Hour);
            Hours.Clear(); AllHours.Clear(); Days.Clear();
            for (int i = -start.Hour; i < 168; i++)
            {
                var t = start.AddHours(i);
                int k = ((i % 8) + 8) % 8;
                var h = new WeatherHour { Time = t, Temp = 6 + 5 * Math.Sin((t.Hour - 9) / 24.0 * 2 * Math.PI), Code = codes[k], Day = t.Hour >= 8 && t.Hour < 17, Rain = k is >= 2 and <= 4 ? 70 : 10 };
                AllHours.Add(h);
                if (i >= 0 && Hours.Count < 12) Hours.Add(h);
            }
            for (int i = 0; i < 7; i++) Days.Add(new WeatherDay { Date = DateTime.Today.AddDays(i), Sunrise = DateTime.Today.AddDays(i).AddHours(8.2), Sunset = DateTime.Today.AddDays(i).AddHours(16.05), Max = 9 + i % 3, Min = 1 + i % 4, Code = codes[i], Rain = i is 2 or 3 or 4 ? 70 : 10 });
            Temp = 8; Feels = 5; Wind = 14; Humidity = 71; Code = codes[0]; IsDay = Hours[0].Day; Place = "Musterstadt";
            HasData = true; Error = ""; fails = 0; LastUpdate = DateTime.Now;
            Changed?.Invoke();
        }

        static DateTime? Sun(JsonNode n) => n != null && DateTime.TryParse(n.GetValue<string>(), Inv, DateTimeStyles.None, out var t) ? t : (DateTime?)null;
        static double D(JsonNode n)
        {
            if (n == null) return 0;
            try { return n.GetValue<double>(); } catch { }
            try { return n.GetValue<int>(); } catch { }
            return 0;
        }

        /// <summary>
        /// Regen oder Gewitter in den nächsten 30 Minuten? Fragt Open-Meteo in 15-Minuten-Schritten.
        /// null = jetzt schon nass, nichts in Sicht oder kein Ort; sonst Minuten bis zum Beginn und ob es gewittert.
        /// </summary>
        public async Task<(int Minutes, bool Thunder)?> RainSoonAsync()
        {
            if (!settings.WeatherEnabled) return null;
            try
            {
                if (!await EnsureLocationAsync()) return null;
                string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString(Inv) + "&longitude=" + lon.ToString(Inv) +
                             "&minutely_15=precipitation,weather_code&forecast_minutely_15=4&timezone=auto";
                var j = JsonNode.Parse(await http.GetStringAsync(url));
                fails = 0;
                var m = j?["minutely_15"];
                var times = m?["time"]?.AsArray();
                var rain = m?["precipitation"]?.AsArray();
                var codes = m?["weather_code"]?.AsArray();
                if (times == null || rain == null) return null;
                var steps = new List<(DateTime T, double Mm, int Code)>();
                for (int i = 0; i < times.Count; i++)
                    if (DateTime.TryParse((string)times[i], Inv, DateTimeStyles.None, out var t))
                        steps.Add((t, (double?)rain[i] ?? 0, codes != null && i < codes.Count ? (int?)codes[i] ?? 0 : 0));
                return RainSoon(steps, DateTime.Now);
            }
            catch (Exception ex) { Failed(ex); return null; }
        }

        /// <summary>Auswertung (auch für die Test-Route): Schritt mit „jetzt“ trocken, ein späterer innerhalb 30 Minuten nass.</summary>
        public static (int Minutes, bool Thunder)? RainSoon(List<(DateTime T, double Mm, int Code)> steps, DateTime now)
        {
            static bool Wet((DateTime T, double Mm, int Code) s) => s.Mm >= 0.1 || s.Code >= 51;
            var cur = steps.FindLast(s => s.T <= now);
            if (cur.T != default && Wet(cur)) return null;   // regnet schon
            foreach (var s in steps)
            {
                if (s.T <= now) continue;
                double min = (s.T - now).TotalMinutes;
                if (min > 30) break;
                if (Wet(s)) return ((int)Math.Max(1, Math.Round(min / 5) * 5), s.Code >= 95);
            }
            return null;
        }

        async Task<bool> EnsureLocationAsync()
        {
            string city = (settings.WeatherCity ?? "").Trim();
            if (city.Length > 0)
            {
                if (havePos && city == lastCity) return true;
                try
                {
                    var g = JsonNode.Parse(await http.GetStringAsync(
                        "https://geocoding-api.open-meteo.com/v1/search?count=1&language=de&name=" + Uri.EscapeDataString(city)));
                    var r = g["results"]?.AsArray();
                    if (r == null || r.Count == 0) { Error = "Ort „" + city + "“ nicht gefunden."; havePos = false; return false; }
                    lat = D(r[0]["latitude"]);
                    lon = D(r[0]["longitude"]);
                    Place = r[0]["name"]?.GetValue<string>() ?? city;
                    lastCity = city;
                    havePos = true;
                    return true;
                }
                catch (Exception ex) { Program.Log(ex); Error = "Ort konnte nicht gesucht werden."; return false; }
            }

            // kein Ort eingetragen → Windows-Standort, aber nur wenn ausdrücklich erlaubt
            // (die Standort-Abfrage beim Start konnte die Island kurz blockieren / ein Windows-Fenster öffnen)
            lastCity = null;
            if (!settings.WeatherUseLocation)
            {
                Error = "Noch kein Ort eingestellt";
                return false;
            }
            if (havePos && Place == "Dein Standort") return true;
#if LINUX
            // Standort über GeoClue (freedesktop), sonst Hinweis auf die Stadt
            var geo = await LinuxLocation.GetAsync();
            if (geo == null)
            {
                Error = "Standort nicht verfügbar";
                return false;
            }
            (lat, lon) = geo.Value;
            Place = "Dein Standort";
            havePos = true;
            return true;
#else
            try
            {
                var job = Task.Run(async () =>
                {
                    var access = await Windows.Devices.Geolocation.Geolocator.RequestAccessAsync();
                    if (access != Windows.Devices.Geolocation.GeolocationAccessStatus.Allowed) return ((double, double)?)null;
                    var pos = await new Windows.Devices.Geolocation.Geolocator().GetGeopositionAsync(TimeSpan.FromMinutes(30), TimeSpan.FromSeconds(10));
                    return (pos.Coordinate.Point.Position.Latitude, pos.Coordinate.Point.Position.Longitude);
                });
                if (await Task.WhenAny(job, Task.Delay(15000)) != job || job.Result == null)
                {
                    Error = "Standort nicht verfügbar";
                    return false;
                }
                (lat, lon) = job.Result.Value;
                Place = "Dein Standort";
                havePos = true;
                return true;
            }
            catch (Exception ex)
            {
                Program.Log(ex);
                Error = "Noch kein Ort eingestellt";
                return false;
            }
#endif
        }

        // ---- Wettercodes (WMO) → Text + Symbol ----
        public static string Text(int code)
        {
            switch (code)
            {
                case 0: return "Klar";
                case 1: return "Überwiegend klar";
                case 2: return "Teilweise bewölkt";
                case 3: return "Bedeckt";
                case 45: case 48: return "Nebel";
                case 51: case 53: case 55: case 56: case 57: return "Nieselregen";
                case 61: case 63: case 65: return "Regen";
                case 66: case 67: return "Eisregen";
                case 71: case 73: case 75: case 77: return "Schnee";
                case 80: case 81: case 82: return "Regenschauer";
                case 85: case 86: return "Schneeschauer";
                case 95: case 96: case 99: return "Gewitter";
            }
            return "–";
        }

        public static string Emoji(int code, bool day = true)
        {
            switch (code)
            {
                case 0: return day ? "☀️" : "🌙";
                case 1: return day ? "🌤️" : "🌙";
                case 2: return "⛅";
                case 3: return "☁️";
                case 45: case 48: return "🌫️";
                case 51: case 53: case 55: case 56: case 57: case 80: case 81: case 82: return "🌦️";
                case 61: case 63: case 65: case 66: case 67: return "🌧️";
                case 71: case 73: case 75: case 77: case 85: case 86: return "🌨️";
                case 95: case 96: case 99: return "⛈️";
            }
            return "🌡️";
        }

        public static string Deg(double t) { double r = Math.Round(t); if (r == 0) r = 0; return r.ToString("0", CultureInfo.InvariantCulture) + "°"; }   // nie „-0°“
    }
}
