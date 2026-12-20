package de.sniwi.insel

import android.content.Context
import android.content.SharedPreferences
import org.json.JSONArray
import org.json.JSONObject

/** Alle Einstellungen an einem Ort, gespeichert in SharedPreferences. */
object Prefs {
    private lateinit var sp: SharedPreferences
    private val listeners = mutableListOf<() -> Unit>()

    fun init(c: Context) {
        sp = c.getSharedPreferences("insel", Context.MODE_PRIVATE)
        migrate()
    }

    /** Neue Seiten in gespeicherte Listen einfügen, ohne die Auswahl des Nutzers zu überschreiben. */
    private fun migrate() {
        if (sp.getInt("pagesVersion", 1) < 2) {
            if (sp.contains("pages")) {
                val l = pages.toMutableList()
                if ("countdown" !in l) {
                    val at = l.indexOf("timer")
                    l.add(if (at >= 0) at + 1 else l.size, "countdown")
                }
                sp.edit().putString("pages", l.joinToString(",")).apply()
            }
            sp.edit().putInt("pagesVersion", 2).apply()
        }
    }

    fun onChange(l: () -> Unit) { listeners += l }
    fun removeOnChange(l: () -> Unit) { listeners -= l }
    private fun changed() = listeners.toList().forEach { it() }

    private fun b(k: String, d: Boolean) = sp.getBoolean(k, d)
    private fun setB(k: String, v: Boolean) { sp.edit().putBoolean(k, v).apply(); changed() }
    private fun i(k: String, d: Int) = sp.getInt(k, d)
    private fun setI(k: String, v: Int) { sp.edit().putInt(k, v).apply(); changed() }
    private fun s(k: String, d: String) = sp.getString(k, d) ?: d
    private fun setS(k: String, v: String) { sp.edit().putString(k, v).apply(); changed() }

    /** Insel eingeschaltet */
    var enabled: Boolean get() = b("enabled", true); set(v) = setB("enabled", v)
    /** kurzzeitig ausgeblendet (Kachel, Mitteilung) */
    var hidden: Boolean get() = b("hidden", false); set(v) = setB("hidden", v)
    /** Abstand vom oberen Rand in dp */
    var offsetY: Int get() = i("offsetY", 10); set(v) = setI("offsetY", v)
    /** Größe in Prozent (80–140) */
    var scale: Int get() = i("scale", 100); set(v) = setI("scale", v)
    /** kleine Pille ohne Aktivität zeigen */
    var showIdle: Boolean get() = b("showIdle", true); set(v) = setB("showIdle", v)
    /** Breite der großen Island in Prozent der Bildschirmbreite */
    var expandedWidth: Int get() = i("expandedWidth", 60); set(v) = setI("expandedWidth", v)

    var notifications: Boolean get() = b("notifications", true); set(v) = setB("notifications", v)
    var notifyPreview: Boolean get() = b("notifyPreview", true); set(v) = setB("notifyPreview", v)
    var notifySeconds: Int get() = i("notifySeconds", 5); set(v) = setI("notifySeconds", v)
    var music: Boolean get() = b("music", true); set(v) = setB("music", v)
    var charging: Boolean get() = b("charging", true); set(v) = setB("charging", v)
    var bluetooth: Boolean get() = b("bluetooth", true); set(v) = setB("bluetooth", v)
    var progress: Boolean get() = b("progress", true); set(v) = setB("progress", v)
    var haptics: Boolean get() = b("haptics", true); set(v) = setB("haptics", v)
    var glow: Boolean get() = b("glow", true); set(v) = setB("glow", v)

    var city: String get() = s("city", "Berlin"); set(v) = setS("city", v)

    /** Apps, deren Mitteilungen nicht in der Insel erscheinen */
    var mutedApps: Set<String>
        get() = sp.getStringSet("mutedApps", emptySet()) ?: emptySet()
        set(v) { sp.edit().putStringSet("mutedApps", v).apply(); changed() }

    /** Reihenfolge und Auswahl der Seiten in der großen Island */
    var pages: List<String>
        get() = s("pages", "home,player,weather,calendar,timer,countdown,todo,notes,inbox").split(',').filter { it.isNotBlank() }
        set(v) = setS("pages", v.joinToString(","))

    // --- Version 2.5 ---

    /** Songtexte von LRCLIB im Player */
    var lyrics: Boolean get() = b("lyrics", true); set(v) = setB("lyrics", v)
    /** Player zeigt den Songtext statt des Covers (merkt sich die letzte Wahl) */
    var playerLyrics: Boolean get() = b("playerLyrics", false); set(v) { sp.edit().putBoolean("playerLyrics", v).apply() }
    /** Farbverlauf für das Leuchten bei Hinweisen; leer = wie bisher (Farbe der App) */
    var glowScheme: String get() = s("glowScheme", ""); set(v) = setS("glowScheme", v)
    /** Farbverlauf für einen feinen Rand um die Pille; leer = kein Rand */
    var rimScheme: String get() = s("rimScheme", ""); set(v) = setS("rimScheme", v)
    /** Regenwarnung bis 30 Minuten vorher */
    var rainAlert: Boolean get() = b("rainAlert", true); set(v) = setB("rainAlert", v)
    /** Countdown als kleine Pille */
    var countdownPill: Boolean get() = b("countdownPill", false); set(v) = setB("countdownPill", v)
    /** Tag, an dem der Hinweis „Heute ist es so weit“ schon kam (yyyy-MM-dd) */
    var countdownShown: String get() = s("countdownShown", ""); set(v) { sp.edit().putString("countdownShown", v).apply() }
    /** Katze neben der Pille */
    var cats: Boolean get() = b("cats", false); set(v) = setB("cats", v)
    var catLook: String get() = s("catLook", "orange"); set(v) = setS("catLook", v)
    /** Laufender Discord-Sprachkanal als Pille */
    var discordVoice: Boolean get() = b("discordVoice", true); set(v) = setB("discordVoice", v)
    /** Einführung schon gesehen */
    var introDone: Boolean get() = b("introDone", false); set(v) { sp.edit().putBoolean("introDone", v).apply() }

    data class Scheme(val name: String, val colors: List<String>)

    /** Eigene Farbverläufe (2–5 Farben als Hex) */
    var customSchemes: List<Scheme>
        get() = runCatching {
            val a = JSONArray(s("customSchemes", "[]"))
            (0 until a.length()).map { i ->
                val o = a.getJSONObject(i)
                val cols = o.getJSONArray("c")
                Scheme(o.getString("n"), (0 until cols.length()).map { cols.getString(it) })
            }
        }.getOrDefault(emptyList())
        set(v) {
            val a = JSONArray()
            v.forEach { sc -> a.put(JSONObject().put("n", sc.name).put("c", JSONArray(sc.colors))) }
            setS("customSchemes", a.toString())
        }

    /** Zuletzt im Farbwähler benutzte Farben (höchstens 8) */
    var recentColors: List<String>
        get() = s("recentColors", "").split(',').filter { it.isNotBlank() }
        set(v) { sp.edit().putString("recentColors", v.take(8).joinToString(",")).apply() }

    data class Countdown(val name: String, val date: String)

    /** Countdowns: Name und Datum (yyyy-MM-dd) */
    var countdowns: List<Countdown>
        get() = runCatching {
            val a = JSONArray(s("countdowns", "[]"))
            (0 until a.length()).map { a.getJSONObject(it).let { o -> Countdown(o.getString("n"), o.getString("d")) } }
        }.getOrDefault(emptyList())
        set(v) {
            val a = JSONArray()
            v.forEach { a.put(JSONObject().put("n", it.name).put("d", it.date)) }
            setS("countdowns", a.toString())
        }

    // --- Daten der Seiten ---

    data class Todo(val text: String, val done: Boolean)

    var todos: List<Todo>
        get() = runCatching {
            val a = JSONArray(s("todos", "[]"))
            (0 until a.length()).map { a.getJSONObject(it).let { o -> Todo(o.getString("t"), o.optBoolean("d")) } }
        }.getOrDefault(emptyList())
        set(v) {
            val a = JSONArray()
            v.forEach { a.put(JSONObject().put("t", it.text).put("d", it.done)) }
            sp.edit().putString("todos", a.toString()).apply()
        }

    var note: String get() = s("note", ""); set(v) { sp.edit().putString("note", v).apply() }

    var lastTimerMinutes: Int get() = i("lastTimer", 5); set(v) { sp.edit().putInt("lastTimer", v).apply() }

    var weatherCache: String get() = s("weatherCache", ""); set(v) { sp.edit().putString("weatherCache", v).apply() }
}
