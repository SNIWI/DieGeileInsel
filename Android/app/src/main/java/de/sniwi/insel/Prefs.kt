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
        get() = s("pages", "home,player,weather,calendar,timer,todo,notes,inbox").split(',').filter { it.isNotBlank() }
        set(v) = setS("pages", v.joinToString(","))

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
