package de.sniwi.insel

import org.json.JSONObject
import java.net.HttpURLConnection
import java.net.URL
import java.net.URLEncoder
import kotlin.concurrent.thread

/** Wetter von Open-Meteo (ohne Schlüssel), wie in der Windows-Version. */
object Weather {
    class Day(val weekday: String, val code: Int, val max: Int, val min: Int)
    class Hour(val label: String, val code: Int, val temp: Int, val night: Boolean)

    var city = ""; private set
    var temp = 0; private set
    var feels = 0; private set
    var code = -1; private set
    var night = false; private set
    var high = 0; private set
    var low = 0; private set
    var wind = 0; private set
    var rain = 0; private set
    var hours: List<Hour> = emptyList(); private set
    var days: List<Day> = emptyList(); private set
    var loadedAt = 0L; private set
    var error = ""; private set
    var lat = Double.NaN; private set
    var lon = Double.NaN; private set
    private var loading = false

    val ready get() = code >= 0

    init {
        runCatching { if (Prefs.weatherCache.isNotEmpty()) parse(JSONObject(Prefs.weatherCache)) }
    }

    /** Lädt neu, wenn die Daten älter als 20 Minuten sind (oder force). */
    fun refresh(force: Boolean = false) {
        if (loading) return
        if (!force && System.currentTimeMillis() - loadedAt < 20 * 60_000 && city == Prefs.city) return
        loading = true
        val wanted = Prefs.city
        thread(name = "wetter") {
            try {
                val geo = JSONObject(get("https://geocoding-api.open-meteo.com/v1/search?count=1&language=de&name=" + URLEncoder.encode(wanted, "UTF-8")))
                val r = geo.optJSONArray("results")?.optJSONObject(0) ?: throw Exception("Ort „$wanted“ nicht gefunden")
                val lat = r.getDouble("latitude"); val lon = r.getDouble("longitude")
                val url = "https://api.open-meteo.com/v1/forecast?latitude=$lat&longitude=$lon" +
                    "&current=temperature_2m,apparent_temperature,weather_code,is_day,wind_speed_10m" +
                    "&hourly=temperature_2m,weather_code,is_day&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
                    "&timezone=auto&forecast_days=7"
                val j = JSONObject(get(url)).put("_city", r.optString("name", wanted))
                Hub.main.post {
                    runCatching { parse(j); Prefs.weatherCache = j.toString(); error = "" }
                    loading = false
                    Hub.emit(Change.WEATHER)
                }
            } catch (e: Exception) {
                Hub.main.post { error = e.message ?: "Kein Netz"; loading = false; Hub.emit(Change.WEATHER) }
            }
        }
    }

    private fun get(u: String): String {
        val c = URL(u).openConnection() as HttpURLConnection
        c.connectTimeout = 8000; c.readTimeout = 8000
        c.setRequestProperty("User-Agent", "DieGeileInsel")
        return c.inputStream.bufferedReader().use { it.readText() }
    }

    private fun parse(j: JSONObject) {
        city = j.optString("_city")
        lat = j.optDouble("latitude", Double.NaN)
        lon = j.optDouble("longitude", Double.NaN)
        val cur = j.getJSONObject("current")
        temp = Math.round(cur.getDouble("temperature_2m")).toInt()
        feels = Math.round(cur.getDouble("apparent_temperature")).toInt()
        code = cur.getInt("weather_code")
        night = cur.optInt("is_day", 1) == 0
        wind = Math.round(cur.optDouble("wind_speed_10m", 0.0)).toInt()
        val d = j.getJSONObject("daily")
        val dc = d.getJSONArray("weather_code"); val dmax = d.getJSONArray("temperature_2m_max"); val dmin = d.getJSONArray("temperature_2m_min")
        val dt = d.getJSONArray("time"); val pp = d.optJSONArray("precipitation_probability_max")
        high = Math.round(dmax.getDouble(0)).toInt(); low = Math.round(dmin.getDouble(0)).toInt()
        rain = pp?.optInt(0, 0) ?: 0
        val names = arrayOf("So", "Mo", "Di", "Mi", "Do", "Fr", "Sa")
        days = (0 until dc.length()).map { i ->
            val date = java.time.LocalDate.parse(dt.getString(i))
            Day(if (i == 0) "Heute" else names[date.dayOfWeek.value % 7], dc.getInt(i), Math.round(dmax.getDouble(i)).toInt(), Math.round(dmin.getDouble(i)).toInt())
        }
        val h = j.getJSONObject("hourly")
        val ht = h.getJSONArray("time"); val hc = h.getJSONArray("weather_code"); val htemp = h.getJSONArray("temperature_2m"); val hd = h.getJSONArray("is_day")
        val nowKey = cur.getString("time").substring(0, 13)
        var start = 0
        for (i in 0 until ht.length()) if (ht.getString(i).substring(0, 13) == nowKey) { start = i; break }
        hours = (start until minOf(start + 8, ht.length())).map { i ->
            Hour(if (i == start) "Jetzt" else ht.getString(i).substring(11, 13), hc.getInt(i), Math.round(htemp.getDouble(i)).toInt(), hd.getInt(i) == 0)
        }
        loadedAt = System.currentTimeMillis()
    }

    // ---------------- Regenwarnung (wie RainSoon in Services/Weather.cs) ----------------

    class Step(val t: java.time.LocalDateTime, val mm: Double, val code: Int)

    private var rainChecked = 0L
    private var rainWarned = 0L
    private var rainBusy = false

    /** Jede Minute aufgerufen: fragt höchstens alle 15 Minuten nach, warnt höchstens alle 2 Stunden. */
    fun rainTick() {
        if (!Prefs.rainAlert || rainBusy || lat.isNaN() || lon.isNaN()) return
        val now = System.currentTimeMillis()
        if (now - rainChecked < 15 * 60_000L || now - rainWarned < 2 * 3600_000L) return
        rainBusy = true
        rainChecked = now
        val la = lat; val lo = lon
        thread(name = "regen") {
            val r = runCatching {
                val url = "https://api.open-meteo.com/v1/forecast?latitude=$la&longitude=$lo" +
                    "&minutely_15=precipitation,weather_code&forecast_minutely_15=4&timezone=auto"
                val m = JSONObject(get(url)).getJSONObject("minutely_15")
                val times = m.getJSONArray("time"); val rain = m.getJSONArray("precipitation"); val codes = m.optJSONArray("weather_code")
                val steps = (0 until times.length()).mapNotNull { i ->
                    runCatching {
                        Step(java.time.LocalDateTime.parse(times.getString(i)), rain.optDouble(i, 0.0).let { if (it.isNaN()) 0.0 else it }, codes?.optInt(i, 0) ?: 0)
                    }.getOrNull()
                }
                rainSoon(steps, java.time.LocalDateTime.now())
            }.getOrNull()
            Hub.main.post {
                rainBusy = false
                if (r != null) { rainWarned = System.currentTimeMillis(); rainAlert(r.first, r.second) }
            }
        }
    }

    /** Auswertung: Schritt mit „jetzt“ trocken, ein späterer innerhalb von 30 Minuten nass. Ergebnis: Minuten, Gewitter. */
    fun rainSoon(steps: List<Step>, now: java.time.LocalDateTime): Pair<Int, Boolean>? {
        fun wet(s: Step) = s.mm >= 0.1 || s.code >= 51
        val cur = steps.lastOrNull { !it.t.isAfter(now) }
        if (cur != null && wet(cur)) return null   // regnet schon
        for (s in steps) {
            if (!s.t.isAfter(now)) continue
            val min = java.time.Duration.between(now, s.t).seconds / 60.0
            if (min > 30) break
            if (wet(s)) return Pair(maxOf(1, (Math.round(min / 5) * 5).toInt()), s.code >= 95)
        }
        return null
    }

    fun rainAlert(minutes: Int, thunder: Boolean) {
        val what = if (thunder) "Gewitter" else "Regen"
        Hub.push(Alert.Info(
            if (thunder) Glyph.STORM else Glyph.RAIN, if (thunder) Colors.YELLOW else Colors.TEAL,
            if (city.isNotEmpty()) "Regenwarnung · $city" else "Regenwarnung",
            "$what in etwa $minutes Minuten",
            onTap = { IslandHandle.open("weather") }, secs = 8,
        ))
    }

    /** Demo: ausgedachte Vorhersage, in 15 Minuten nass. */
    fun rainDemo() {
        val now = java.time.LocalDateTime.now()
        val steps = listOf(Step(now.minusMinutes(5), 0.0, 3), Step(now.plusMinutes(10), 0.0, 3), Step(now.plusMinutes(15), 0.8, 61), Step(now.plusMinutes(25), 1.2, 63))
        rainSoon(steps, now)?.let { rainAlert(it.first, it.second) }
    }

    fun glyph(code: Int, night: Boolean = false): Glyph = when (code) {
        0, 1 -> if (night) Glyph.MOON else Glyph.SUN
        2 -> Glyph.WEATHER
        3 -> Glyph.CLOUD
        45, 48 -> Glyph.FOG
        in 51..67, in 80..82 -> Glyph.RAIN
        in 71..77, 85, 86 -> Glyph.SNOW
        in 95..99 -> Glyph.STORM
        else -> Glyph.CLOUD
    }

    fun color(code: Int, night: Boolean = false): Int = when (code) {
        0, 1 -> if (night) Colors.TEAL else Colors.YELLOW
        2 -> Colors.YELLOW
        in 51..67, in 80..82, in 95..99 -> Colors.BLUE
        in 71..77, 85, 86 -> Colors.TEXT
        else -> Colors.TEXT2
    }

    fun text(code: Int): String = when (code) {
        0 -> "Klar"; 1 -> "Überwiegend klar"; 2 -> "Teilweise bewölkt"; 3 -> "Bedeckt"
        45, 48 -> "Nebel"; in 51..55 -> "Nieselregen"; 56, 57 -> "Gefrierender Niesel"
        61 -> "Leichter Regen"; 63 -> "Regen"; 65 -> "Starker Regen"; 66, 67 -> "Gefrierender Regen"
        71 -> "Leichter Schnee"; 73 -> "Schnee"; 75 -> "Starker Schnee"; 77 -> "Schneegriesel"
        80, 81 -> "Regenschauer"; 82 -> "Heftige Schauer"; 85, 86 -> "Schneeschauer"
        95 -> "Gewitter"; 96, 99 -> "Gewitter mit Hagel"
        else -> "–"
    }
}
