using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace DynamicIsland.Linux
{
    public sealed class WeatherHour { public DateTime Time; public double Temp; public int Code; public bool Day; public int Rain; }
    public sealed class WeatherDay { public DateTime Date; public double Max, Min; public int Code; public int Rain; }

    /// <summary>
    /// Wetter von Open-Meteo (kostenlos, ohne Konto/Schlüssel).
    /// Ort: der in den Einstellungen eingetragene, aus den Einstellungen.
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

        public async Task RefreshAsync(bool force = false)
        {
            if (busy || !settings.WeatherEnabled) return;
            if (!force && HasData && (DateTime.Now - LastUpdate).TotalMinutes < 15) return;
            busy = true;
            try
            {
                if (!await EnsureLocationAsync()) { Changed?.Invoke(); return; }
                string url = "https://api.open-meteo.com/v1/forecast?latitude=" + lat.ToString(Inv) + "&longitude=" + lon.ToString(Inv) +
                             "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m,relative_humidity_2m" +
                             "&hourly=temperature_2m,weather_code,is_day,precipitation_probability" +
                             "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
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
                        Max = D(d["temperature_2m_max"][i]),
                        Min = D(d["temperature_2m_min"][i]),
                        Code = (int)D(d["weather_code"][i]),
                        Rain = (int)D(d["precipitation_probability_max"][i])
                    });

                HasData = true;
                Error = "";
                LastUpdate = DateTime.Now;
            }
            catch (Exception ex)
            {
                Error = "Wetter konnte nicht geladen werden.";
                Program.Log(ex);
            }
            finally
            {
                busy = false;
                Changed?.Invoke();
            }
        }

        static double D(JsonNode n)
        {
            if (n == null) return 0;
            try { return n.GetValue<double>(); } catch { }
            try { return n.GetValue<int>(); } catch { }
            return 0;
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

            lastCity = null;
            havePos = false;
            Error = "Trage in den Einstellungen deine Stadt ein.";
            return false;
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


        public static string Deg(double t) { double r = Math.Round(t); if (r == 0) r = 0; return r.ToString("0", CultureInfo.InvariantCulture) + "°"; }   // nie „-0°“
    }
}
