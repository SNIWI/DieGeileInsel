package de.sniwi.insel

import android.app.Notification
import android.content.Context
import android.graphics.Canvas
import android.graphics.ColorFilter
import android.graphics.Paint
import android.graphics.PixelFormat
import android.graphics.drawable.Drawable
import android.os.SystemClock
import android.service.notification.StatusBarNotification
import android.view.Gravity
import android.view.View
import android.widget.TextView

/**
 * Discord unter Android: Es gibt keine Schnittstelle wie Discord-RPC am PC. Alles kommt aus den Mitteilungen:
 * normale Nachrichten (mit Antworten, wenn Discord die Aktion anbietet) und die laufende Mitteilung
 * während eines Sprachkanals oder Anrufs (Kanalname, Beginn, Auflegen). Teilnehmer, Sprechanzeige und
 * Stummschalten der anderen gibt Android nicht her.
 */
object Discord {
    const val BLURPLE = 0xFF5865F2.toInt()
    const val GREEN = 0xFF23A55A.toInt()
    val packages = setOf("com.discord", "com.discord.canary", "com.discord.ptb")

    fun isDiscord(pkg: String) = pkg in packages

    private val hangupWords = listOf("disconnect", "trennen", "verlassen", "leave", "auflegen", "hang up", "beenden", "end call")
    private val muteWords = listOf("mute", "stumm", "mikro")
    private val voiceWords = listOf("voice", "sprach", "anruf", "call", "verbunden", "connected", "stage", "bühne", "kanal", "channel")

    /** Ist die Mitteilung die laufende Anzeige eines Sprachkanals? Dann die Daten dazu, sonst null. */
    fun voiceOf(sbn: StatusBarNotification, n: Notification): Voice? {
        val ongoing = n.flags and Notification.FLAG_ONGOING_EVENT != 0 || n.flags and Notification.FLAG_FOREGROUND_SERVICE != 0
        val isCall = n.category == Notification.CATEGORY_CALL
        if (!ongoing && !isCall) return null
        val actions = n.actions ?: emptyArray()
        fun find(words: List<String>) = actions.firstOrNull { a -> val t = a.title?.toString()?.lowercase() ?: ""; words.any { t.contains(it) } }
        val hangup = find(hangupWords)
        val mute = find(muteWords)
        val title = NotifyListener.titleOf(n)
        val text = NotifyListener.textOf(n)
        val all = (title + " " + text).lowercase()
        val voiceish = voiceWords.any { all.contains(it) }
        if (hangup == null && !voiceish && !isCall) return null
        // Kanal und Server: Ist der Titel nur „Sprachverbindung“ o. ä., steht der Kanal im Text („Allgemein / Server“)
        val generic = voiceWords.any { title.lowercase().contains(it) } || title.isBlank()
        val main = if (generic && text.isNotBlank()) text else title
        val rest = if (generic) "" else text
        val parts = main.split(" / ", " | ", " · ", " - ").map { it.trim() }.filter { it.isNotEmpty() }
        val channel = parts.firstOrNull() ?: "Sprachkanal"
        val server = (parts.drop(1).joinToString(" · ")).ifBlank { rest }
        val now = System.currentTimeMillis()
        val since = if (n.`when` in (now - 24 * 3600_000L)..now) n.`when` else now
        return Voice(sbn.key, channel, server, since, hangup?.actionIntent, mute?.actionIntent, mute?.title?.toString() ?: "", n.contentIntent, sbn.packageName)
    }

    fun duration(v: Voice): String = Ui.time(System.currentTimeMillis() - v.since)

    /** Demo-Sprachkanal (40 Sekunden). */
    fun demoVoice() = Voice("demo", "Allgemein", "Spieleabend", System.currentTimeMillis() - 754_000, null, null, "", null, "com.discord")

    /** Demo-Nachricht mit Discord-Logo. */
    fun demoNote(c: Context) = Alert.Note(
        "demo-dc" + SystemClock.elapsedRealtime(), "com.discord", "Discord", null,
        "Mika · #allgemein", "Wer ist heute Abend beim Spieleabend dabei? 🎮", null, null, null, BLURPLE,
        logo = Glyph.DISCORD, logoColor = BLURPLE,
    )
}

/** Rundes Logo als Drawable: Symbol auf farbigem Kreis (z. B. Discord-Abzeichen am Profilbild). */
class GlyphDrawable(private val glyph: Glyph, private val fill: Int, private val tint: Int = Colors.TEXT) : Drawable() {
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    override fun draw(c: Canvas) {
        val b = bounds
        val s = minOf(b.width(), b.height()).toFloat()
        p.color = fill
        c.drawCircle(b.exactCenterX(), b.exactCenterY(), s / 2, p)
        glyph.draw(c, b.exactCenterX(), b.exactCenterY(), s * .62f, tint, s / 14f)
    }
    override fun setAlpha(alpha: Int) { p.alpha = alpha }
    override fun setColorFilter(colorFilter: ColorFilter?) { p.colorFilter = colorFilter }
    @Deprecated("Deprecated in Java")
    override fun getOpacity() = PixelFormat.TRANSLUCENT
}

// =====================================================================
// Seite „Sprachkanal“ (erscheint nur, solange ein Kanal läuft)
// =====================================================================

class VoicePage(c: Context) : Page(c) {
    override val glyph = Glyph.DISCORD
    override val color = Discord.BLURPLE
    override val label = "Discord"

    private val logo = ImageBox(c).apply { drawable = GlyphDrawable(Glyph.DISCORD, Discord.BLURPLE); radiusFrac = .5f }
    private val state = Ui.text(c, "Sprachverbindung", 13f, Discord.GREEN, Ui.medium)
    private val channel = Ui.text(c, "", 24f, Colors.TEXT, Ui.medium)
    private val server = Ui.text(c, "", 15f, Colors.TEXT2)
    private val time = Ui.text(c, "", 34f, Colors.TEXT, Ui.light)
    private val hangup = Ui.text(c, "Auflegen", 15f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val mute = Ui.text(c, "Stumm", 15f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val open = Ui.text(c, "Discord öffnen", 15f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val note = Ui.text(c, "Teilnehmer zeigt Android nicht an.", 12f, Colors.TEXT3)

    private val tick = object : Runnable {
        override fun run() { updateTime(); if (isAttachedToWindow) postDelayed(this, 1000) }
    }

    init {
        val row = Ui.row(c, Gravity.CENTER_VERTICAL)
        row.setPadding(dp(30f).toInt(), 0, dp(30f).toInt(), dp(18f).toInt())
        row.addView(logo, Ui.lp(dp(96f).toInt(), dp(96f).toInt()))
        val col = Ui.col(c)
        col.addView(state)
        col.addView(channel, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(4f).toInt() })
        col.addView(server, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
        col.addView(time, Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(8f).toInt() })
        val btns = Ui.row(c)
        listOf(hangup, mute, open).forEach { b ->
            b.setPadding(dp(16f).toInt(), 0, dp(16f).toInt(), 0)
            btns.addView(b, Ui.lp(Ui.WRAP, dp(40f).toInt()).apply { rightMargin = dp(8f).toInt() })
        }
        hangup.background = Ui.rounded(Colors.RED, dp(20f))
        mute.background = Ui.rounded(Colors.FILL2, dp(20f))
        open.background = Ui.rounded(Colors.FILL2, dp(20f))
        col.addView(btns, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(12f).toInt() })
        col.addView(note, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(8f).toInt() })
        row.addView(col, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(26f).toInt() })
        addView(row, LayoutParams(Ui.MATCH, Ui.MATCH))

        Ui.pressable(hangup) {
            val v = Hub.voice ?: return@pressable
            if (v.key == "demo") Hub.setVoice(null)
            else if (v.hangup != null) { if (!Hub.launch(v.hangup)) runCatching { v.hangup.send() } }
        }
        Ui.pressable(mute) {
            val v = Hub.voice ?: return@pressable
            v.mute?.let { if (!Hub.launch(it)) runCatching { it.send() } }
        }
        Ui.pressable(open) {
            val v = Hub.voice ?: return@pressable
            if (!Hub.launch(v.open)) Hub.launchApp(v.pkg)
            Hub.collapse()
        }
        refresh()
    }

    private fun refresh() {
        val v = Hub.voice
        channel.text = v?.channel ?: "Kein Sprachkanal"
        server.text = v?.server ?: ""
        server.visibility = if (v?.server.isNullOrBlank()) View.GONE else View.VISIBLE
        hangup.visibility = if (v != null && (v.hangup != null || v.key == "demo")) View.VISIBLE else View.GONE
        mute.visibility = if (v?.mute != null) View.VISIBLE else View.GONE
        if (v != null && v.muteLabel.isNotBlank()) (mute as TextView).text = v.muteLabel
        updateTime()
    }

    private fun updateTime() { time.text = Hub.voice?.let { Discord.duration(it) } ?: "" }

    override fun onChange(ch: Change) { if (ch == Change.VOICE) refresh() }
    override fun onShow() = refresh()
    override fun onAttachedToWindow() { super.onAttachedToWindow(); removeCallbacks(tick); post(tick) }
    override fun onDetachedFromWindow() { removeCallbacks(tick); super.onDetachedFromWindow() }
}
