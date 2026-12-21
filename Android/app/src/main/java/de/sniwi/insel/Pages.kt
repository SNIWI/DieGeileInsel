package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.content.Intent
import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.RectF
import android.os.Build
import android.text.Editable
import android.text.InputType
import android.text.TextWatcher
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.inputmethod.EditorInfo
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale

private val DE = Locale.GERMANY

private fun Context.openSettings(section: String? = null) {
    Hub.collapse()
    val i = Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)
    if (section != null) i.putExtra("section", section)
    startActivity(i)
}

/** Hinweis mit Knopf, wenn etwas fehlt (Berechtigung, Daten). */
private fun emptyState(c: Context, glyph: Glyph, color: Int, title: String, text: String, button: String? = null, onClick: (() -> Unit)? = null): View {
    val col = Ui.col(c, Gravity.CENTER)
    val ic = ImageBox(c).apply { this.glyph = glyph; glyphColor = color; fill = Colors.alpha(color, .16f); radiusFrac = .5f }
    col.addView(ic, Ui.lp(Ui.dp(c, 48f).toInt(), Ui.dp(c, 48f).toInt()))
    col.addView(Ui.text(c, title, 17f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = Ui.dp(c, 12f).toInt() })
    col.addView(Ui.text(c, text, 14f, Colors.TEXT2, lines = 3, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = Ui.dp(c, 4f).toInt() })
    if (button != null && onClick != null) {
        val b = Ui.text(c, button, 14f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
        val p = Ui.dp(c, 18f).toInt()
        b.setPadding(p, 0, p, 0); b.background = Ui.rounded(color, Ui.dp(c, 18f))
        col.addView(b, Ui.lp(Ui.WRAP, Ui.dp(c, 36f).toInt()).apply { topMargin = Ui.dp(c, 14f).toInt() })
        Ui.pressable(b, onClick)
    }
    return col
}

// =====================================================================
// Übersicht
// =====================================================================

class HomePage(c: Context, private val ex: ExpandedView) : Page(c) {
    override val glyph = Glyph.HOME
    override val color = Colors.BLUE
    override val label = "Übersicht"

    private val clock = Ui.text(c, "", 64f, Colors.TEXT, Ui.thin)
    private val date = Ui.text(c, "", 16f, Colors.TEXT2)
    private val battery = Ui.text(c, "", 14f, Colors.TEXT2)
    private val batteryIcon = GlyphButton(c, Glyph.BOLT, Colors.GREEN, 14f)
    private val nextEvent = Ui.text(c, "", 14f, Colors.TEXT2, lines = 2)

    private val wGlyph = GlyphButton(c, Glyph.SUN, Colors.YELLOW, 30f)
    private val wTemp = Ui.text(c, "–°", 40f, Colors.TEXT, Ui.light)
    private val wText = Ui.text(c, "", 14f, Colors.TEXT)
    private val wCity = Ui.text(c, "", 13f, Colors.TEXT2)

    private val right = FrameLayout(c)
    private val mArt = ImageBox(c).apply { radiusFrac = .18f }
    private val mTitle = Ui.text(c, "", 15f, Colors.TEXT, Ui.medium)
    private val mArtist = Ui.text(c, "", 13f, Colors.TEXT2)
    private val mPlay = GlyphButton(c, Glyph.PLAY, Colors.TEXT, 22f)
    private val mPrev = GlyphButton(c, Glyph.PREV, Colors.TEXT, 18f)
    private val mNext = GlyphButton(c, Glyph.NEXT, Colors.TEXT, 18f)
    private val musicTile: LinearLayout
    private val calTile: LinearLayout
    private val calList = Ui.col(c)

    private val tick = object : Runnable {
        override fun run() { updateClock(); postDelayed(this, 60_000 - System.currentTimeMillis() % 60_000 + 50) }
    }

    init {
        val row = Ui.row(c, Gravity.TOP)
        row.setPadding(dp(22f).toInt(), dp(4f).toInt(), dp(22f).toInt(), dp(20f).toInt())

        // Uhr und Datum
        val left = Ui.col(c)
        left.addView(clock, Ui.lp(Ui.WRAP, Ui.WRAP))
        left.addView(date, Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
        val bRow = Ui.row(c)
        bRow.addView(batteryIcon, Ui.lp(dp(16f).toInt(), dp(16f).toInt()))
        bRow.addView(battery, Ui.lp(Ui.WRAP, Ui.WRAP).apply { leftMargin = dp(4f).toInt() })
        left.addView(bRow, Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(14f).toInt() })
        left.addView(nextEvent, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(8f).toInt() })
        row.addView(left, Ui.lp(0, Ui.MATCH, 1.15f))

        // Wetter
        val w = Ui.tile(c)
        w.addView(wGlyph, Ui.lp(dp(34f).toInt(), dp(34f).toInt()))
        w.addView(wTemp, Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(6f).toInt() })
        w.addView(View(c), Ui.lp(1, 0, 1f))
        w.addView(wText, Ui.lp(Ui.MATCH, Ui.WRAP))
        w.addView(wCity, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
        Ui.pressable(w) { ex.show("weather") }
        row.addView(w, Ui.lp(0, Ui.MATCH, 1f).apply { leftMargin = dp(14f).toInt() })

        // Musik oder Termine
        musicTile = Ui.tile(c).apply {
            val top = Ui.row(c)
            top.addView(mArt, Ui.lp(dp(56f).toInt(), dp(56f).toInt()))
            addView(top)
            addView(View(c), Ui.lp(1, 0, 1f))
            addView(mTitle, Ui.lp(Ui.MATCH, Ui.WRAP))
            addView(mArtist, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
            val ctl = Ui.row(c, Gravity.CENTER)
            ctl.addView(mPrev, Ui.lp(0, dp(34f).toInt(), 1f)); ctl.addView(mPlay, Ui.lp(0, dp(34f).toInt(), 1f)); ctl.addView(mNext, Ui.lp(0, dp(34f).toInt(), 1f))
            addView(ctl, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(6f).toInt() })
        }
        Ui.pressable(mPlay) { Media.playPause() }
        Ui.pressable(mPrev) { Media.previous() }
        Ui.pressable(mNext) { Media.next() }
        Ui.pressable(musicTile) { ex.show("player") }
        calTile = Ui.tile(c).apply {
            addView(Ui.text(c, "Termine", 13f, Colors.RED, Ui.medium))
            addView(calList, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(6f).toInt() })
        }
        Ui.pressable(calTile) { ex.show("calendar") }
        right.addView(musicTile, FrameLayout.LayoutParams(Ui.MATCH, Ui.MATCH))
        right.addView(calTile, FrameLayout.LayoutParams(Ui.MATCH, Ui.MATCH))
        row.addView(right, Ui.lp(0, Ui.MATCH, 1f).apply { leftMargin = dp(14f).toInt() })

        addView(row, LayoutParams(Ui.MATCH, Ui.MATCH))
        refreshAll()
    }

    private fun updateClock() {
        val now = Date()
        clock.text = SimpleDateFormat("HH:mm", DE).format(now)
        date.text = SimpleDateFormat("EEEE, d. MMMM", DE).format(now)
    }

    private fun refreshAll() {
        updateClock(); refreshBattery(); refreshWeather(); refreshMusic(); refreshCalendar()
    }

    private fun refreshBattery() {
        val l = Hub.batteryLevel
        battery.text = if (l < 0) "" else if (Hub.charging) "$l %  ·  lädt" else "$l %"
        batteryIcon.set(if (Hub.charging) Glyph.BOLT else Glyph.BATTERY, when { Hub.charging -> Colors.GREEN; l in 0..20 -> Colors.RED; else -> Colors.TEXT2 })
    }

    private fun refreshWeather() {
        if (Weather.ready) {
            wGlyph.set(Weather.glyph(Weather.code, Weather.night), Weather.color(Weather.code, Weather.night))
            wTemp.text = "${Weather.temp}°"
            wText.text = Weather.text(Weather.code)
            wCity.text = "${Weather.city}  ·  H ${Weather.high}°  T ${Weather.low}°"
        } else {
            wGlyph.set(Glyph.CLOUD, Colors.TEXT3); wTemp.text = "–°"
            wText.text = if (Weather.error.isNotEmpty()) "Kein Wetter" else "Lädt …"; wCity.text = Prefs.city
        }
    }

    private fun refreshMusic() {
        val has = Media.hasMedia
        musicTile.visibility = if (has) VISIBLE else GONE
        calTile.visibility = if (has) GONE else VISIBLE
        if (!has) return
        mArt.bitmap = Media.art
        if (Media.art == null) { mArt.glyph = Glyph.MUSIC; mArt.glyphColor = Media.accent; mArt.fill = Colors.alpha(Media.accent, .2f) }
        mTitle.text = Media.title; mArtist.text = Media.artist.ifBlank { Media.appName }
        mPlay.set(if (Media.playing) Glyph.PAUSE else Glyph.PLAY)
    }

    private fun refreshCalendar() {
        calList.removeAllViews()
        val c = context
        if (!CalendarRepo.allowed) {
            calList.addView(Ui.text(c, "Kalender in den Einstellungen erlauben", 13f, Colors.TEXT2, lines = 3))
            nextEvent.text = ""
            return
        }
        val list = CalendarRepo.events.take(3)
        if (list.isEmpty()) calList.addView(Ui.text(c, "Keine Termine", 14f, Colors.TEXT2))
        list.forEach { e ->
            val r = Ui.row(c)
            val bar = View(c).apply { background = Ui.rounded(e.color, dp(2f)) }
            r.addView(bar, Ui.lp(dp(3f).toInt(), dp(30f).toInt()))
            val col = Ui.col(c)
            col.addView(Ui.text(c, e.title, 14f, Colors.TEXT, Ui.medium))
            col.addView(Ui.text(c, whenText(e), 12f, Colors.TEXT2))
            r.addView(col, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(8f).toInt() })
            calList.addView(r, Ui.lp(Ui.MATCH, Ui.WRAP).apply { bottomMargin = dp(8f).toInt() })
        }
        nextEvent.text = CalendarRepo.next()?.let { "Als Nächstes: ${it.title}, ${whenText(it)}" } ?: ""
    }

    override fun onChange(ch: Change) {
        when (ch) {
            Change.BATTERY -> refreshBattery()
            Change.WEATHER -> refreshWeather()
            Change.MEDIA -> refreshMusic()
            Change.CALENDAR -> refreshCalendar()
            else -> {}
        }
    }

    override fun onShow() = refreshAll()
    override fun onAttachedToWindow() { super.onAttachedToWindow(); removeCallbacks(tick); post(tick) }
    override fun onDetachedFromWindow() { removeCallbacks(tick); super.onDetachedFromWindow() }
}

internal fun whenText(e: CalendarRepo.Event): String {
    val day = dayLabel(e.begin)
    if (e.allDay) return "$day, ganztägig"
    val f = SimpleDateFormat("HH:mm", DE)
    return "$day, ${f.format(Date(e.begin))}–${f.format(Date(e.end))}"
}

internal fun dayLabel(t: Long): String {
    val cal = java.util.Calendar.getInstance()
    val today = cal.get(java.util.Calendar.DAY_OF_YEAR) to cal.get(java.util.Calendar.YEAR)
    cal.timeInMillis = t
    val d = cal.get(java.util.Calendar.DAY_OF_YEAR) to cal.get(java.util.Calendar.YEAR)
    return when {
        d == today -> "Heute"
        d.second == today.second && d.first == today.first + 1 -> "Morgen"
        else -> SimpleDateFormat("EEEE", DE).format(Date(t))
    }
}

// =====================================================================
// Player
// =====================================================================

/** Cover mit Leuchten in seiner Farbe. */
private class GlowArt(c: Context) : View(c) {
    private val box = RectF()
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val img = ImageBox(c).apply { radiusFrac = .14f }
    var playing = false; set(v) { field = v; invalidate() }

    init { setLayerType(LAYER_TYPE_NONE, null) }

    override fun onDraw(c: Canvas) {
        val s = minOf(width, height) * .86f
        box.set((width - s) / 2, (height - s) / 2, (width + s) / 2, (height + s) / 2)
        if (Prefs.glow && Build.VERSION.SDK_INT >= 28) {
            p.color = Colors.alpha(Media.accent, .9f)
            p.setShadowLayer(Ui.dp(context, if (playing) 26f else 12f), 0f, Ui.dp(context, if (playing) 6f else 2f), Colors.alpha(Media.accent, if (playing) .55f else .25f))
            c.drawRoundRect(box, s * .14f, s * .14f, p)
        }
        img.bitmap = Media.art
        img.glyph = if (Media.art == null) Glyph.MUSIC else null
        img.glyphColor = Media.accent; img.fill = Colors.FILL2
        img.layout(0, 0, s.toInt(), s.toInt())
        c.save(); c.translate(box.left, box.top); img.draw(c); c.restore()
    }
}

/** Spulleiste: links gespielt, rechts verbleibend; ziehen zum Spulen. */
internal class SeekBarView(c: Context) : View(c) {
    var value = 0f; set(v) { if (!dragging) { field = v; invalidate() } }
    var color = Colors.GREEN
    var track = Colors.FILL2
    var onSeek: ((Float) -> Unit)? = null
    private var dragging = false
    private var dragValue = 0f
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val r = RectF()

    override fun onDraw(c: Canvas) {
        val v = if (dragging) dragValue else value
        val th = Ui.dp(context, if (dragging) 8f else 5f)
        val cy = height / 2f
        r.set(0f, cy - th / 2, width.toFloat(), cy + th / 2)
        p.color = track; c.drawRoundRect(r, th / 2, th / 2, p)
        r.right = width * v.coerceIn(0f, 1f)
        p.color = color; c.drawRoundRect(r, th / 2, th / 2, p)
    }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN -> { dragging = true; parent.requestDisallowInterceptTouchEvent(true) }
            MotionEvent.ACTION_UP -> { dragging = false; value = dragValue; onSeek?.invoke(dragValue) }
            MotionEvent.ACTION_CANCEL -> { dragging = false }
        }
        dragValue = (e.x / width).coerceIn(0f, 1f)
        invalidate()
        return true
    }
}

class PlayerPage(c: Context) : Page(c) {
    override val glyph = Glyph.MUSIC
    override val color = Colors.GREEN
    override val label = "Player"

    private val content = Ui.row(c)
    private val art = GlowArt(c)
    private val title = Ui.text(c, "", 22f, Colors.TEXT, Ui.medium)
    private val artist = Ui.text(c, "", 16f, Colors.TEXT2)
    private val appIcon = ImageBox(c).apply { radiusFrac = .25f }
    private val appName = Ui.text(c, "", 13f, Colors.GREEN, Ui.medium)
    private val seek = SeekBarView(c)
    private val tLeft = Ui.text(c, "", 12f, Colors.TEXT2)
    private val tRight = Ui.text(c, "", 12f, Colors.TEXT2, gravity = Gravity.END)
    private val prev = GlyphButton(c, Glyph.PREV, Colors.TEXT, 26f)
    private val play = GlyphButton(c, Glyph.PLAY, Colors.TEXT, 34f)
    private val next = GlyphButton(c, Glyph.NEXT, Colors.TEXT, 26f)
    private val empty = FrameLayout(c)
    private var lastSong = -1
    // Songtext statt Cover (links), dazu Knöpfe „Songtext“ und „Großer Player“
    private val left = FrameLayout(c)
    private val lyrics = LyricView(c, big = false)
    private val lyricsBtn = GlyphButton(c, Glyph.QUOTE, Colors.TEXT2, 17f)
    private val bigBtn = GlyphButton(c, Glyph.EXPAND, Colors.TEXT2, 16f)

    private val tick = object : Runnable {
        override fun run() {
            updateTime()
            if (Media.playing && isAttachedToWindow) postDelayed(this, 500)
        }
    }

    init {
        content.setPadding(dp(26f).toInt(), 0, dp(30f).toInt(), dp(16f).toInt())
        left.addView(art, LayoutParams(Ui.MATCH, Ui.MATCH))
        left.addView(lyrics, LayoutParams(Ui.MATCH, Ui.MATCH))
        content.addView(left, Ui.lp(dp(190f).toInt(), dp(220f).toInt()))
        val col = Ui.col(c)
        col.addView(title, Ui.lp(Ui.MATCH, Ui.WRAP))
        col.addView(artist, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(3f).toInt() })
        val appRow = Ui.row(c)
        appRow.addView(appIcon, Ui.lp(dp(16f).toInt(), dp(16f).toInt()))
        appRow.addView(appName, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(6f).toInt() })
        appRow.addView(lyricsBtn, Ui.lp(dp(34f).toInt(), dp(30f).toInt()))
        appRow.addView(bigBtn, Ui.lp(dp(34f).toInt(), dp(30f).toInt()))
        Ui.pressable(lyricsBtn) { Prefs.playerLyrics = !Prefs.playerLyrics; applyLyricsMode(true) }
        Ui.pressable(bigBtn) { BigPlayerActivity.open(context) }
        col.addView(appRow, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(8f).toInt() })
        col.addView(seek, Ui.lp(Ui.MATCH, dp(24f).toInt()).apply { topMargin = dp(12f).toInt() })
        val times = Ui.row(c)
        times.addView(tLeft, Ui.lp(0, Ui.WRAP, 1f)); times.addView(tRight, Ui.lp(0, Ui.WRAP, 1f))
        col.addView(times, Ui.lp(Ui.MATCH, Ui.WRAP))
        val ctl = Ui.row(c, Gravity.CENTER)
        ctl.addView(prev, Ui.lp(dp(64f).toInt(), dp(52f).toInt()))
        ctl.addView(play, Ui.lp(dp(80f).toInt(), dp(56f).toInt()))
        ctl.addView(next, Ui.lp(dp(64f).toInt(), dp(52f).toInt()))
        col.addView(ctl, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(6f).toInt() })
        content.addView(col, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(26f).toInt() })
        addView(content, LayoutParams(Ui.MATCH, Ui.MATCH))
        addView(empty, LayoutParams(Ui.MATCH, Ui.MATCH))

        Ui.pressable(play) { Media.playPause() }
        Ui.pressable(prev) { Media.previous(); nudge(-1) }
        Ui.pressable(next) { Media.next(); nudge(1) }
        Ui.pressable(art) { Media.open(); Hub.collapse() }
        seek.onSeek = { v -> if (Media.duration > 0) Media.seekTo((v * Media.duration).toLong()) }
        applyLyricsMode(false)
        refresh()
    }

    /** Links Cover oder Songtext; mit Songtext wird die linke Seite breiter. */
    private fun applyLyricsMode(animate: Boolean) {
        val on = Prefs.playerLyrics && Prefs.lyrics
        lyricsBtn.set(Glyph.QUOTE, if (on) Media.accent else Colors.TEXT2)
        lyricsBtn.visibility = if (Prefs.lyrics) VISIBLE else GONE
        left.layoutParams = (left.layoutParams as LinearLayout.LayoutParams).apply { width = dp(if (on) 270f else 190f).toInt() }
        if (animate) {
            val show = if (on) lyrics else art
            val hide = if (on) art else lyrics
            show.alpha = 0f; show.visibility = VISIBLE
            show.animate().alpha(1f).setDuration(260).start()
            hide.animate().alpha(0f).setDuration(160).withEndAction { hide.visibility = INVISIBLE }.start()
        } else {
            lyrics.visibility = if (on) VISIBLE else INVISIBLE; lyrics.alpha = 1f
            art.visibility = if (on) INVISIBLE else VISIBLE; art.alpha = 1f
        }
    }

    private fun nudge(dir: Int) {
        art.animate().translationX(dp(14f) * dir).setDuration(110).withEndAction {
            art.animate().translationX(0f).setDuration(380).setInterpolator(android.view.animation.OvershootInterpolator(1.4f)).start()
        }.start()
    }

    private fun refresh() {
        val has = Media.hasMedia
        content.visibility = if (has) VISIBLE else GONE
        empty.visibility = if (has) GONE else VISIBLE
        if (!has) {
            empty.removeAllViews()
            val granted = InselApp.hasNotificationAccess(context)
            empty.addView(
                if (granted) emptyState(context, Glyph.MUSIC, Colors.GREEN, "Nichts wird abgespielt", "Starte Musik in Spotify, YouTube Music oder einer anderen App.")
                else emptyState(context, Glyph.MUSIC, Colors.GREEN, "Mitteilungszugriff fehlt", "Damit die Insel Musik sieht, braucht sie Zugriff auf Mitteilungen.", "Erlauben") { context.openSettings("notifications") },
                LayoutParams(Ui.MATCH, Ui.MATCH)
            )
            return
        }
        if (lastSong != Media.songId) {
            if (lastSong != -1) {
                // Titel gleitet beim Songwechsel in Richtung Weiter/Zurück
                title.translationX = dp(24f) * Media.lastSkip; title.alpha = 0f
                title.animate().translationX(0f).alpha(1f).setDuration(320).start()
                artist.alpha = 0f; artist.animate().alpha(1f).setDuration(420).start()
            }
            lastSong = Media.songId
        }
        title.text = Media.title
        artist.text = Media.artist
        appIcon.drawable = Media.appIcon
        appName.text = Media.appName
        appName.setTextColor(Media.accent)
        seek.color = Media.accent
        lyricsBtn.set(Glyph.QUOTE, if (Prefs.playerLyrics && Prefs.lyrics) Media.accent else Colors.TEXT2)
        play.set(if (Media.playing) Glyph.PAUSE else Glyph.PLAY)
        art.playing = Media.playing
        art.invalidate()
        updateTime()
        removeCallbacks(tick); if (Media.playing) post(tick)
    }

    private fun updateTime() {
        val d = Media.duration
        val pos = Media.positionNow
        seek.visibility = if (d > 0) VISIBLE else INVISIBLE
        seek.value = if (d > 0) pos / d.toFloat() else 0f
        tLeft.text = if (d > 0) Ui.time(pos) else if (Media.playing) "Livestream" else ""
        tRight.text = if (d > 0) "-" + Ui.time(d - pos) else ""
    }

    override fun onChange(ch: Change) {
        if (ch == Change.MEDIA) refresh()
        if (ch == Change.SETTINGS) applyLyricsMode(false)
    }
    override fun onShow() = refresh()
    override fun onDetachedFromWindow() { removeCallbacks(tick); super.onDetachedFromWindow() }
}

// =====================================================================
// Wetter
// =====================================================================

class WeatherPage(c: Context) : Page(c) {
    override val glyph = Glyph.WEATHER
    override val color = Colors.YELLOW
    override val label = "Wetter"

    init { refresh() }

    private fun refresh() {
        removeAllViews()
        val c = context
        if (!Weather.ready) {
            addView(
                if (Weather.error.isNotEmpty()) emptyState(c, Glyph.CLOUD, Colors.BLUE, "Kein Wetter", Weather.error, "Ort ändern") { c.openSettings("weather") }
                else emptyState(c, Glyph.CLOUD, Colors.BLUE, "Wetter lädt …", Prefs.city),
                LayoutParams(Ui.MATCH, Ui.MATCH)
            )
            return
        }
        val row = Ui.row(c, Gravity.TOP)
        row.setPadding(dp(26f).toInt(), dp(2f).toInt(), dp(22f).toInt(), dp(18f).toInt())

        val left = Ui.col(c)
        left.addView(Ui.text(c, Weather.city, 16f, Colors.TEXT2, Ui.medium))
        val tr = Ui.row(c)
        tr.addView(Ui.text(c, "${Weather.temp}°", 60f, Colors.TEXT, Ui.thin))
        tr.addView(GlyphButton(c, Weather.glyph(Weather.code, Weather.night), Weather.color(Weather.code, Weather.night), 34f), Ui.lp(dp(46f).toInt(), dp(46f).toInt()).apply { leftMargin = dp(8f).toInt() })
        left.addView(tr)
        left.addView(Ui.text(c, Weather.text(Weather.code), 16f, Colors.TEXT))
        left.addView(Ui.text(c, "H ${Weather.high}°   T ${Weather.low}°", 14f, Colors.TEXT2), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(4f).toInt() })
        left.addView(Ui.text(c, "Gefühlt ${Weather.feels}°  ·  Wind ${Weather.wind} km/h  ·  Regen ${Weather.rain} %", 13f, Colors.TEXT3, lines = 2), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(10f).toInt() })
        row.addView(left, Ui.lp(0, Ui.MATCH, 1f))

        val right = Ui.col(c)
        val hours = Ui.tile(c).apply { orientation = LinearLayout.HORIZONTAL; setPadding(dp(8f).toInt(), dp(10f).toInt(), dp(8f).toInt(), dp(10f).toInt()) }
        Weather.hours.forEach { h ->
            val col = Ui.col(c, Gravity.CENTER_HORIZONTAL)
            col.addView(Ui.text(c, h.label, 12f, Colors.TEXT2, gravity = Gravity.CENTER))
            col.addView(GlyphButton(c, Weather.glyph(h.code, h.night), Weather.color(h.code, h.night), 20f), Ui.lp(dp(28f).toInt(), dp(28f).toInt()).apply { topMargin = dp(4f).toInt() })
            col.addView(Ui.text(c, "${h.temp}°", 14f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(4f).toInt() })
            hours.addView(col, Ui.lp(0, Ui.WRAP, 1f))
        }
        right.addView(hours, Ui.lp(Ui.MATCH, Ui.WRAP))
        val days = Ui.tile(c).apply { orientation = LinearLayout.HORIZONTAL; setPadding(dp(8f).toInt(), dp(10f).toInt(), dp(8f).toInt(), dp(10f).toInt()) }
        Weather.days.forEach { d ->
            val col = Ui.col(c, Gravity.CENTER_HORIZONTAL)
            col.addView(Ui.text(c, d.weekday, 12f, Colors.TEXT2, gravity = Gravity.CENTER))
            col.addView(GlyphButton(c, Weather.glyph(d.code), Weather.color(d.code), 20f), Ui.lp(dp(28f).toInt(), dp(28f).toInt()).apply { topMargin = dp(4f).toInt() })
            col.addView(Ui.text(c, "${d.max}°", 14f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(4f).toInt() })
            col.addView(Ui.text(c, "${d.min}°", 12f, Colors.TEXT2, gravity = Gravity.CENTER))
            days.addView(col, Ui.lp(0, Ui.WRAP, 1f))
        }
        right.addView(days, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(10f).toInt() })
        row.addView(right, Ui.lp(0, Ui.WRAP, 1.7f).apply { leftMargin = dp(18f).toInt() })
        addView(row, LayoutParams(Ui.MATCH, Ui.MATCH))
    }

    override fun onChange(ch: Change) { if (ch == Change.WEATHER) refresh() }
    override fun onShow() { Weather.refresh() }
}

// =====================================================================
// Kalender
// =====================================================================

class CalendarPage(c: Context) : Page(c) {
    override val glyph = Glyph.CALENDAR
    override val color = Colors.RED
    override val label = "Kalender"

    init { refresh() }

    private fun refresh() {
        removeAllViews()
        val c = context
        if (!CalendarRepo.allowed) {
            addView(emptyState(c, Glyph.CALENDAR, Colors.RED, "Kalender", "Erlaube den Zugriff, damit die Insel deine Termine zeigt.", "Erlauben") { c.openSettings("calendar") }, LayoutParams(Ui.MATCH, Ui.MATCH))
            return
        }
        if (CalendarRepo.events.isEmpty()) {
            addView(emptyState(c, Glyph.CALENDAR, Colors.RED, "Keine Termine", "Heute und in den nächsten zwei Tagen ist nichts eingetragen."), LayoutParams(Ui.MATCH, Ui.MATCH))
            return
        }
        val scroll = ScrollView(c).apply { isVerticalScrollBarEnabled = false; overScrollMode = OVER_SCROLL_NEVER }
        val list = Ui.col(c)
        list.setPadding(dp(26f).toInt(), 0, dp(26f).toInt(), dp(16f).toInt())
        var lastDay = ""
        CalendarRepo.events.forEach { e ->
            val day = dayLabel(e.begin)
            if (day != lastDay) {
                lastDay = day
                list.addView(Ui.text(c, day, 13f, Colors.RED, Ui.medium), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(8f).toInt(); bottomMargin = dp(6f).toInt() })
            }
            val r = Ui.row(c)
            r.background = Ui.rounded(Colors.FILL, dp(14f))
            r.setPadding(dp(12f).toInt(), dp(10f).toInt(), dp(12f).toInt(), dp(10f).toInt())
            r.addView(View(c).apply { background = Ui.rounded(e.color, dp(2f)) }, Ui.lp(dp(4f).toInt(), dp(34f).toInt()))
            val col = Ui.col(c)
            col.addView(Ui.text(c, e.title, 15f, Colors.TEXT, Ui.medium))
            val sub = if (e.allDay) "Ganztägig" else SimpleDateFormat("HH:mm", DE).let { f -> "${f.format(Date(e.begin))}–${f.format(Date(e.end))}" }
            col.addView(Ui.text(c, if (e.location.isNotBlank()) "$sub  ·  ${e.location}" else sub, 13f, Colors.TEXT2))
            r.addView(col, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(10f).toInt() })
            list.addView(r, Ui.lp(Ui.MATCH, Ui.WRAP).apply { bottomMargin = dp(6f).toInt() })
        }
        scroll.addView(list)
        addView(scroll, LayoutParams(Ui.MATCH, Ui.MATCH))
    }

    override fun onChange(ch: Change) { if (ch == Change.CALENDAR) refresh() }
    override fun onShow() = CalendarRepo.refresh()
}

// =====================================================================
// Timer
// =====================================================================

class TimerPage(c: Context) : Page(c) {
    override val glyph = Glyph.TIMER
    override val color = Colors.ORANGE
    override val label = "Timer"

    private val ring = RingView(c).apply { color = Colors.ORANGE; thickness = 7f; labelSize = 34f }
    private val presets = listOf(1, 3, 5, 10, 15, 20, 30, 45, 60)
    private val chips = mutableListOf<TextView>()
    private val start = Ui.text(c, "Start", 16f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val stop = Ui.text(c, "Stopp", 16f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val plus = Ui.text(c, "+1 Min", 16f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)

    init {
        val row = Ui.row(c)
        row.setPadding(dp(30f).toInt(), 0, dp(30f).toInt(), dp(18f).toInt())
        row.addView(ring, Ui.lp(dp(190f).toInt(), dp(190f).toInt()))
        val col = Ui.col(c)
        val grid = Ui.col(c)
        presets.chunked(3).forEach { line ->
            val r = Ui.row(c)
            line.forEach { m ->
                val t = Ui.text(c, if (m < 60) "$m Min" else "1 Std", 15f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
                chips += t
                Ui.pressable(t) { Prefs.lastTimerMinutes = m; if (Hub.timerActive) Hub.startTimer(m * 60_000L); refresh() }
                r.addView(t, Ui.lp(0, dp(40f).toInt(), 1f).apply { setMargins(dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt()) })
            }
            grid.addView(r, Ui.lp(Ui.MATCH, Ui.WRAP))
        }
        col.addView(grid, Ui.lp(Ui.MATCH, Ui.WRAP))
        val btns = Ui.row(c)
        listOf(start, plus, stop).forEach { b ->
            btns.addView(b, Ui.lp(0, dp(44f).toInt(), 1f).apply { setMargins(dp(4f).toInt(), dp(10f).toInt(), dp(4f).toInt(), 0) })
        }
        col.addView(btns, Ui.lp(Ui.MATCH, Ui.WRAP))
        row.addView(col, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(30f).toInt() })
        addView(row, LayoutParams(Ui.MATCH, Ui.MATCH))

        Ui.pressable(start) {
            when {
                Hub.timerRunning -> Hub.pauseTimer()
                Hub.timerActive -> Hub.resumeTimer()
                else -> Hub.startTimer(Prefs.lastTimerMinutes * 60_000L)
            }
        }
        Ui.pressable(plus) { Hub.addTimer(60_000) }
        Ui.pressable(stop) { Hub.stopTimer() }
        refresh()
    }

    private fun refresh() {
        val active = Hub.timerActive
        val sel = Prefs.lastTimerMinutes
        chips.forEachIndexed { i, t ->
            val on = presets[i] == sel
            t.background = Ui.rounded(if (on) Colors.alpha(Colors.ORANGE, .25f) else Colors.FILL, dp(20f))
            t.setTextColor(if (on) Colors.ORANGE else Colors.TEXT)
        }
        if (active) {
            ring.label = Ui.time(Hub.timerLeft)
            ring.value = if (Hub.timerTotal > 0) Hub.timerLeft / Hub.timerTotal.toFloat() else 0f
            ring.color = if (Hub.timerRunning) Colors.ORANGE else Colors.TEXT2
        } else {
            ring.label = Ui.time(sel * 60_000L); ring.value = 1f; ring.color = Colors.ORANGE
        }
        start.text = when { Hub.timerRunning -> "Pause"; active -> "Weiter"; else -> "Start" }
        start.background = Ui.rounded(if (Hub.timerRunning) Colors.alpha(Colors.ORANGE, .3f) else Colors.alpha(Colors.GREEN, .3f), dp(22f))
        start.setTextColor(if (Hub.timerRunning) Colors.ORANGE else Colors.GREEN)
        plus.background = Ui.rounded(Colors.FILL2, dp(22f))
        stop.background = Ui.rounded(Colors.FILL2, dp(22f))
        stop.alpha = if (active) 1f else .4f
        stop.isEnabled = active
    }

    override fun onChange(ch: Change) { if (ch == Change.TIMER) refresh() }
    override fun onShow() = refresh()
}

// =====================================================================
// To Do
// =====================================================================

class TodoPage(c: Context) : Page(c) {
    override val glyph = Glyph.CHECK
    override val color = Colors.BLUE
    override val label = "To Do"

    private val list = Ui.col(c)
    private val input = EditText(c)

    init {
        val col = Ui.col(c)
        col.setPadding(dp(26f).toInt(), 0, dp(26f).toInt(), dp(14f).toInt())
        val top = Ui.row(c)
        input.apply {
            hint = "Neue Aufgabe"
            setHintTextColor(Colors.TEXT3); setTextColor(Colors.TEXT)
            textSize = 15f * Ui.k
            background = Ui.rounded(Colors.FILL, dp(18f))
            setPadding(dp(14f).toInt(), 0, dp(14f).toInt(), 0)
            isSingleLine = true
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES
            imeOptions = EditorInfo.IME_ACTION_DONE
            setOnEditorActionListener { _, _, _ -> add(); true }
        }
        top.addView(input, Ui.lp(0, dp(38f).toInt(), 1f))
        val addBtn = GlyphButton(c, Glyph.PLUS, Colors.TEXT, 18f, Colors.BLUE).apply { stroke = 2.4f }
        Ui.pressable(addBtn) { add() }
        top.addView(addBtn, Ui.lp(dp(38f).toInt(), dp(38f).toInt()).apply { leftMargin = dp(8f).toInt() })
        val clear = GlyphButton(c, Glyph.TRASH, Colors.TEXT2, 18f, Colors.FILL)
        Ui.pressable(clear) { Prefs.todos = Prefs.todos.filter { !it.done }; refresh() }
        top.addView(clear, Ui.lp(dp(38f).toInt(), dp(38f).toInt()).apply { leftMargin = dp(8f).toInt() })
        col.addView(top, Ui.lp(Ui.MATCH, Ui.WRAP))
        val scroll = ScrollView(c).apply { isVerticalScrollBarEnabled = false; overScrollMode = OVER_SCROLL_NEVER }
        scroll.addView(list)
        col.addView(scroll, Ui.lp(Ui.MATCH, 0, 1f).apply { topMargin = dp(10f).toInt() })
        addView(col, LayoutParams(Ui.MATCH, Ui.MATCH))
        refresh()
    }

    private fun add() {
        val t = input.text.toString().trim()
        if (t.isEmpty()) return
        Prefs.todos = listOf(Prefs.Todo(t, false)) + Prefs.todos
        input.setText("")
        refresh()
    }

    private fun refresh() {
        list.removeAllViews()
        val c = context
        val items = Prefs.todos
        if (items.isEmpty()) {
            list.addView(Ui.text(c, "Nichts zu tun. Schreib oben eine Aufgabe hinein.", 14f, Colors.TEXT2, lines = 2), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(16f).toInt() })
            return
        }
        items.sortedBy { it.done }.forEach { item ->
            val r = Ui.row(c)
            r.setPadding(0, dp(8f).toInt(), 0, dp(8f).toInt())
            val check = object : View(c) {
                val p = Paint(Paint.ANTI_ALIAS_FLAG)
                override fun onDraw(cv: Canvas) {
                    val rad = minOf(width, height) / 2f - dp(1.5f)
                    if (item.done) {
                        p.style = Paint.Style.FILL; p.color = Colors.BLUE; cv.drawCircle(width / 2f, height / 2f, rad, p)
                        val path = android.graphics.Path().apply {
                            moveTo(width * .3f, height * .52f); lineTo(width * .45f, height * .66f); lineTo(width * .72f, height * .36f)
                        }
                        p.style = Paint.Style.STROKE; p.strokeWidth = dp(2f); p.color = Colors.TEXT; p.strokeCap = Paint.Cap.ROUND
                        cv.drawPath(path, p)
                    } else {
                        p.style = Paint.Style.STROKE; p.strokeWidth = dp(1.6f); p.color = Colors.TEXT3; cv.drawCircle(width / 2f, height / 2f, rad, p)
                    }
                }
            }
            r.addView(check, Ui.lp(dp(24f).toInt(), dp(24f).toInt()))
            val t = Ui.text(c, item.text, 15f, if (item.done) Colors.TEXT3 else Colors.TEXT, lines = 2)
            if (item.done) t.paintFlags = t.paintFlags or Paint.STRIKE_THRU_TEXT_FLAG
            r.addView(t, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(12f).toInt() })
            r.setOnClickListener {
                Hub.vibrate()
                Prefs.todos = Prefs.todos.map { if (it === item || it == item) it.copy(done = !it.done) else it }
                refresh()
            }
            r.setOnLongClickListener {
                Hub.vibrate()
                val l = Prefs.todos.toMutableList(); l.remove(item); Prefs.todos = l; refresh(); true
            }
            list.addView(r, Ui.lp(Ui.MATCH, Ui.WRAP))
        }
        list.addView(Ui.text(c, "Antippen hakt ab, gedrückt halten löscht", 12f, Colors.TEXT3), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(8f).toInt() })
    }

    override fun onShow() = refresh()
}

// =====================================================================
// Notiz
// =====================================================================

class NotesPage(c: Context) : Page(c) {
    override val glyph = Glyph.NOTE
    override val color = Colors.YELLOW
    override val label = "Notiz"

    private val edit = EditText(c)
    private val save = Runnable { Prefs.note = edit.text.toString() }

    init {
        edit.apply {
            setText(Prefs.note)
            hint = "Schnell etwas aufschreiben …"
            setHintTextColor(Colors.TEXT3); setTextColor(Colors.TEXT)
            textSize = 16f * Ui.k
            gravity = Gravity.TOP or Gravity.START
            background = Ui.rounded(Colors.FILL, dp(22f))
            val p = dp(16f).toInt(); setPadding(p, p, p, p)
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_MULTI_LINE or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES
            addTextChangedListener(object : TextWatcher {
                override fun beforeTextChanged(s: CharSequence?, a: Int, b: Int, cnt: Int) {}
                override fun onTextChanged(s: CharSequence?, a: Int, b: Int, cnt: Int) {}
                override fun afterTextChanged(s: Editable?) { removeCallbacks(save); postDelayed(save, 600) }
            })
        }
        val lp = LayoutParams(Ui.MATCH, Ui.MATCH).apply { setMargins(dp(26f).toInt(), 0, dp(26f).toInt(), dp(18f).toInt()) }
        addView(edit, lp)
    }

    override fun onDetachedFromWindow() { removeCallbacks(save); Prefs.note = edit.text.toString(); super.onDetachedFromWindow() }
}

// =====================================================================
// Mitteilungen
// =====================================================================

class InboxPage(c: Context) : Page(c) {
    override val glyph = Glyph.BELL
    override val color = Colors.PURPLE
    override val label = "Mitteilungen"

    init { refresh() }

    private fun refresh() {
        removeAllViews()
        val c = context
        if (!InselApp.hasNotificationAccess(c)) {
            addView(emptyState(c, Glyph.BELL, Colors.PURPLE, "Mitteilungszugriff fehlt", "Erlaube den Zugriff, damit Mitteilungen in der Insel erscheinen.", "Erlauben") { c.openSettings("notifications") }, LayoutParams(Ui.MATCH, Ui.MATCH))
            return
        }
        if (Hub.inbox.isEmpty()) {
            addView(emptyState(c, Glyph.BELL, Colors.PURPLE, "Keine Mitteilungen", "Neue Mitteilungen erscheinen hier und kurz in der Insel."), LayoutParams(Ui.MATCH, Ui.MATCH))
            return
        }
        val col = Ui.col(c)
        col.setPadding(dp(26f).toInt(), 0, dp(26f).toInt(), 0)
        val head = Ui.row(c)
        head.addView(Ui.text(c, "Verlauf", 13f, Colors.PURPLE, Ui.medium), Ui.lp(0, Ui.WRAP, 1f))
        val clear = Ui.text(c, "Alle löschen", 13f, Colors.TEXT2, Ui.medium)
        Ui.pressable(clear) { Hub.inbox.clear(); refresh() }
        head.addView(clear)
        col.addView(head, Ui.lp(Ui.MATCH, Ui.WRAP).apply { bottomMargin = dp(6f).toInt() })
        val scroll = ScrollView(c).apply { isVerticalScrollBarEnabled = false; overScrollMode = OVER_SCROLL_NEVER }
        val list = Ui.col(c)
        list.setPadding(0, 0, 0, dp(14f).toInt())
        Hub.inbox.forEach { n ->
            val r = Ui.row(c, Gravity.TOP)
            r.background = Ui.rounded(Colors.FILL, dp(16f))
            r.setPadding(dp(12f).toInt(), dp(10f).toInt(), dp(12f).toInt(), dp(10f).toInt())
            val ic = ImageBox(c).apply {
                val logo = n.logo
                if (n.picture != null) { bitmap = n.picture; radiusFrac = .5f; badge = if (logo != null) GlyphDrawable(logo, n.logoColor) else n.appIcon }
                else if (logo != null) { drawable = GlyphDrawable(logo, n.logoColor); radiusFrac = .5f }
                else drawable = n.appIcon
            }
            r.addView(ic, Ui.lp(dp(36f).toInt(), dp(36f).toInt()))
            val tc = Ui.col(c)
            val hr = Ui.row(c)
            hr.addView(Ui.text(c, n.app, 12f, Colors.TEXT2), Ui.lp(0, Ui.WRAP, 1f))
            hr.addView(Ui.text(c, Ui.ago(n.time), 12f, Colors.TEXT3))
            tc.addView(hr, Ui.lp(Ui.MATCH, Ui.WRAP))
            tc.addView(Ui.text(c, n.title, 14f, Colors.TEXT, Ui.medium), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
            if (n.text.isNotBlank()) tc.addView(Ui.text(c, n.text, 13f, Colors.TEXT2, lines = 2))
            r.addView(tc, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(10f).toInt() })
            r.setOnClickListener {
                Hub.vibrate()
                if (!Hub.launch(n.open)) Hub.launchApp(n.pkg)
                Hub.removeFromInbox(n.key)
                Hub.collapse()
            }
            list.addView(r, Ui.lp(Ui.MATCH, Ui.WRAP).apply { bottomMargin = dp(6f).toInt() })
        }
        scroll.addView(list)
        col.addView(scroll, Ui.lp(Ui.MATCH, 0, 1f))
        addView(col, LayoutParams(Ui.MATCH, Ui.MATCH))
    }

    override fun onChange(ch: Change) { if (ch == Change.INBOX) refresh() }
    override fun onShow() = refresh()
}
