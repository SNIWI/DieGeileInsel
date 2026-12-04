package de.sniwi.insel

import android.Manifest
import android.content.ContentUris
import android.content.pm.PackageManager
import android.provider.CalendarContract
import java.util.Calendar
import kotlin.concurrent.thread

/** Termine aus dem Android-Kalender (Google, Exchange, alle synchronisierten Konten). */
object CalendarRepo {
    class Event(val title: String, val begin: Long, val end: Long, val allDay: Boolean, val color: Int, val location: String)

    var events: List<Event> = emptyList(); private set
    var allowed = false; private set
    private var loadedAt = 0L

    fun refresh(force: Boolean = false) {
        allowed = Hub.ctx.checkSelfPermission(Manifest.permission.READ_CALENDAR) == PackageManager.PERMISSION_GRANTED
        if (!allowed) { events = emptyList(); Hub.emit(Change.CALENDAR); return }
        if (!force && System.currentTimeMillis() - loadedAt < 5 * 60_000) return
        loadedAt = System.currentTimeMillis()
        thread(name = "kalender") {
            val list = runCatching { load() }.getOrDefault(emptyList())
            Hub.main.post { events = list; Hub.emit(Change.CALENDAR) }
        }
    }

    private fun load(): List<Event> {
        val start = Calendar.getInstance().apply { set(Calendar.HOUR_OF_DAY, 0); set(Calendar.MINUTE, 0); set(Calendar.SECOND, 0) }.timeInMillis
        val end = start + 3 * 24 * 3600_000L
        val uri = CalendarContract.Instances.CONTENT_URI.buildUpon().also {
            ContentUris.appendId(it, start); ContentUris.appendId(it, end)
        }.build()
        val proj = arrayOf(
            CalendarContract.Instances.TITLE, CalendarContract.Instances.BEGIN, CalendarContract.Instances.END,
            CalendarContract.Instances.ALL_DAY, CalendarContract.Instances.DISPLAY_COLOR, CalendarContract.Instances.EVENT_LOCATION,
        )
        val out = mutableListOf<Event>()
        Hub.ctx.contentResolver.query(uri, proj, null, null, CalendarContract.Instances.BEGIN + " ASC")?.use { c ->
            while (c.moveToNext()) {
                val allDay = c.getInt(3) == 1
                var b = c.getLong(1); var e = c.getLong(2)
                if (allDay) {
                    // ganztägige Termine stehen in UTC
                    val tz = java.util.TimeZone.getDefault()
                    b -= tz.getOffset(b); e -= tz.getOffset(e)
                }
                if (e < System.currentTimeMillis()) continue
                out += Event(c.getString(0) ?: "(Ohne Titel)", b, e, allDay, c.getInt(4) or 0xFF000000.toInt(), c.getString(5) ?: "")
            }
        }
        return out
    }

    /** Nächster Termin, der noch nicht vorbei ist (ganztägige nur, wenn nichts anderes da ist). */
    fun next(): Event? = events.firstOrNull { !it.allDay } ?: events.firstOrNull()
}
