package de.sniwi.insel

import org.json.JSONArray
import org.json.JSONObject
import java.net.HttpURLConnection
import java.net.URL
import java.net.URLEncoder
import kotlin.concurrent.thread
import kotlin.math.abs

/** Songtext zu einem Song: mit Zeitangaben (Zeile für Zeile mitlaufend), nur als Text, instrumental oder keiner. */
class LyricsResult(
    val state: Kind,
    val lines: List<Line> = emptyList(),
    val plain: String = "",
    val netError: Boolean = false,
    val fetched: Long = System.currentTimeMillis(),
) {
    enum class Kind { LOADING, NONE, INSTRUMENTAL, PLAIN, SYNCED }
    class Line(val at: Long, val text: String)

    val hasSynced get() = state == Kind.SYNCED && lines.isNotEmpty()

    /** Zeile zur Abspielzeit (−1 vor der ersten Zeile). Etwas früher, damit man mitlesen kann. */
    fun indexAt(posMs: Long): Int {
        if (!hasSynced) return -1
        val pos = posMs + 250
        var lo = 0; var hi = lines.size - 1; var idx = -1
        while (lo <= hi) {
            val mid = (lo + hi) / 2
            if (lines[mid].at <= pos) { idx = mid; lo = mid + 1 } else hi = mid - 1
        }
        return idx
    }
}

/**
 * Songtexte aus der freien Datenbank LRCLIB (lrclib.net, ohne Konto und Schlüssel), wie Services/Lyrics.cs.
 * Gefragt wird nur, wenn Songtexte eingeschaltet sind und ein Song läuft – mit Titel, Interpret und Länge, sonst nichts.
 * Ergebnisse bleiben im Speicher (letzte 100 Songs). Alles auf dem Haupt-Thread, geladen wird im Hintergrund.
 */
object Lyrics {
    private const val API = "https://lrclib.net/api/search"
    private val cache = LinkedHashMap<String, LyricsResult>()
    private val running = HashSet<String>()
    private val loading = LyricsResult(LyricsResult.Kind.LOADING)

    private fun key(title: String, artist: String) = (simplify(title) + "|" + mainArtist(artist)).lowercase()

    /** Songtext des laufenden Songs; null = Songtexte aus oder kein Song. */
    fun current(): LyricsResult? {
        if (!Prefs.lyrics || !Media.hasMedia) return null
        return forSong(Media.title, Media.artist, Media.duration)
    }

    /** Aus dem Speicher; fehlt er, wird er im Hintergrund geholt (bis dahin LOADING). */
    fun forSong(title: String, artist: String, durationMs: Long): LyricsResult? {
        if (title.isBlank()) return null
        val k = key(title, artist)
        cache[k]?.let { r ->
            // Netzfehler: nach 10 Minuten nochmal versuchen
            if (!r.netError || System.currentTimeMillis() - r.fetched < 10 * 60_000) return r
            cache.remove(k)
        }
        if (running.add(k)) fetch(k, title, artist, durationMs)
        return loading
    }

    /** Für Demos: Songtext fest hinterlegen (LRC-Format). */
    fun put(title: String, artist: String, lrc: String) {
        store(key(title, artist), LyricsResult(LyricsResult.Kind.SYNCED, parseLrc(lrc)))
        Hub.emit(Change.LYRICS)
    }

    private fun store(k: String, r: LyricsResult) {
        running.remove(k)
        cache.remove(k)
        cache[k] = r
        while (cache.size > 100) cache.remove(cache.keys.first())
    }

    private fun fetch(k: String, title: String, artist: String, durationMs: Long) {
        thread(name = "songtext") {
            var result = LyricsResult(LyricsResult.Kind.NONE)
            try {
                var hit = search(title, artist, durationMs)
                // zweiter Versuch mit bereinigtem Titel („- Remastered 2011“, „(feat. …)“) und nur dem ersten Interpreten
                if (hit == null && (simplify(title) != title.trim() || mainArtist(artist) != artist.trim()))
                    hit = search(simplify(title), mainArtist(artist), durationMs)
                if (hit != null) {
                    val synced = str(hit, "syncedLyrics")
                    val plain = str(hit, "plainLyrics")
                    val instrumental = hit.optBoolean("instrumental", false)
                    val lines = if (synced.isNotBlank()) parseLrc(synced) else emptyList()
                    result = when {
                        lines.isNotEmpty() -> LyricsResult(LyricsResult.Kind.SYNCED, lines)
                        plain.isNotBlank() -> LyricsResult(LyricsResult.Kind.PLAIN, plain = plain.trim())
                        instrumental -> LyricsResult(LyricsResult.Kind.INSTRUMENTAL)
                        else -> result
                    }
                }
            } catch (e: java.io.IOException) {
                result = LyricsResult(LyricsResult.Kind.NONE, netError = true)
            } catch (e: Exception) {
                result = LyricsResult(LyricsResult.Kind.NONE)
            }
            val r = result
            Hub.main.post { store(k, r); Hub.emit(Change.LYRICS) }
        }
    }

    private fun str(o: JSONObject, k: String): String = if (o.isNull(k)) "" else o.optString(k, "")

    /** Sucht bei LRCLIB und nimmt den Treffer, dessen Länge am besten passt (mit Zeitangaben bevorzugt). */
    private fun search(title: String, artist: String, durationMs: Long): JSONObject? {
        var url = API + "?track_name=" + URLEncoder.encode(title.trim(), "UTF-8")
        if (artist.isNotBlank()) url += "&artist_name=" + URLEncoder.encode(artist.trim(), "UTF-8")
        val c = URL(url).openConnection() as HttpURLConnection
        c.connectTimeout = 10_000; c.readTimeout = 12_000
        // nur der Name der App, keine persönlichen Daten
        c.setRequestProperty("User-Agent", "DieGeileInsel")
        try {
            if (c.responseCode != 200) return null
            val list = JSONArray(c.inputStream.bufferedReader().use { it.readText() })
            val want = durationMs / 1000.0
            var best: JSONObject? = null
            var bestScore = Double.MAX_VALUE
            for (i in 0 until list.length()) {
                val n = list.optJSONObject(i) ?: continue
                val d = n.optDouble("duration", 0.0).let { if (it.isNaN()) 0.0 else it }
                val diff = if (want > 0 && d > 0) abs(d - want) else 0.0
                if (want > 0 && d > 0 && diff > 8) continue   // andere Fassung (Live, Edit …)
                val synced = str(n, "syncedLyrics").isNotBlank()
                val plain = str(n, "plainLyrics").isNotBlank()
                val score = diff + if (synced) 0.0 else if (plain) 20.0 else 40.0
                if (score < bestScore) { bestScore = score; best = n }
            }
            return best
        } finally {
            c.disconnect()
        }
    }

    private val tag = Regex("""^\[(\d{1,3}):(\d{1,2}(?:[.:]\d{1,3})?)]""")

    /** LRC-Text („[01:23.45] Zeile“, auch mehrere Zeitmarken pro Zeile) in sortierte Zeilen. */
    fun parseLrc(lrc: String): List<LyricsResult.Line> {
        val out = ArrayList<LyricsResult.Line>()
        for (raw in lrc.replace("\r", "").split('\n')) {
            var rest = raw.trim()
            val times = ArrayList<Long>()
            while (true) {
                val m = tag.find(rest) ?: break
                val min = m.groupValues[1].toLong()
                val sec = m.groupValues[2].replace(':', '.').toDoubleOrNull() ?: 0.0
                times += min * 60_000 + (sec * 1000).toLong()
                rest = rest.substring(m.value.length)
            }
            times.forEach { out += LyricsResult.Line(it, rest.trim()) }
        }
        out.sortBy { it.at }
        return out
    }

    private val noise = Regex(
        """\s*[(\[][^)\]]*(remaster|live|version|edit|mix|feat\.|ft\.|mono|stereo|deluxe|bonus|explicit|official|video|audio|lyrics?)[^)\]]*[)\]]""" +
            """|\s+-\s+[^-]*(remaster|live|version|edit|mix|mono|stereo|deluxe|bonus)[^-]*$""",
        RegexOption.IGNORE_CASE
    )

    /** „Song - Remastered 2011 (feat. X)“ → „Song“ */
    fun simplify(title: String): String {
        val t = noise.replace(title, "").trim()
        return t.ifEmpty { title.trim() }
    }

    /** „A, B & C feat. D“ → „A“ */
    fun mainArtist(artist: String): String {
        var a = artist
        for (sep in listOf(", ", " & ", " feat. ", " ft. ", " x ", " und ", "; ")) {
            val i = a.indexOf(sep, ignoreCase = true)
            if (i > 0) a = a.substring(0, i)
        }
        return a.trim()
    }

    // ---------------- Beispielsong für Demos und Einführung ----------------

    const val DEMO_TITLE = "Sommerregen"
    const val DEMO_ARTIST = "Die Beispielband"

    /** Ausgedachter Text, nur für die Vorführung. */
    val DEMO_LRC = """
        [00:00.50]
        [00:03.00]Die Straße glänzt im Abendlicht
        [00:07.00]und irgendwo ruft jemand meinen Namen
        [00:11.00]Wir laufen los, wir warten nicht
        [00:15.00](wir warten nicht)
        [00:18.00]Der Sommerregen tanzt auf unsren Rahmen
        [00:23.00]
        [00:26.00]Halt die Insel fest, sie leuchtet hell
        [00:30.00]jede Zeile läuft mit, ganz genau
        [00:34.00]Spul zurück, sie findet dich schnell
        [00:38.00]und der Himmel wird wieder blau
        [00:43.00]
        [00:46.00]Oh-oh, Sommerregen
        [00:50.00]alles fängt von vorne an
        [00:54.00]Oh-oh, Sommerregen
        [00:58.00]bis zum letzten Ton
    """.trimIndent()
}
