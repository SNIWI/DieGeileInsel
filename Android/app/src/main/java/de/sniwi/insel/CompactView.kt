package de.sniwi.insel

import android.content.Context
import android.graphics.BitmapShader
import android.graphics.Canvas
import android.graphics.Matrix
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Shader
import android.os.SystemClock
import android.view.View
import kotlin.math.sin

/** Inhalt der kleinen Pille: links ein Bild, rechts eine Anzeige – wie bei der Dynamic Island. */
class CompactView(c: Context) : View(c) {
    enum class Kind { NONE, TIMER, VOICE, MUSIC, PROGRESS, COUNTDOWN }

    var kind = Kind.NONE
        private set
    private var progress: Progress? = null
    private var countdown: Prefs.Countdown? = null

    private val p = Paint(Paint.ANTI_ALIAS_FLAG or Paint.FILTER_BITMAP_FLAG)
    private val logo = GlyphDrawable(Glyph.DISCORD, Discord.BLURPLE)
    private val r = RectF()
    private fun dp(v: Float) = Ui.dp(context, v)

    // Ausschlag der Balken: weich zwischen Spielen und Pause
    private val level = Spring(0f, .5f, 1f)
    private var lastT = 0L

    fun refresh() {
        progress = Hub.progress.values.lastOrNull()
        countdown = if (Prefs.countdownPill || Countdowns.demoActive) Countdowns.upcoming().firstOrNull() else null
        kind = when {
            Hub.timerActive -> Kind.TIMER
            Hub.voice != null -> Kind.VOICE
            Prefs.music && Media.hasMedia && (Media.playing || pausedRecently()) -> Kind.MUSIC
            progress != null -> Kind.PROGRESS
            countdown != null -> Kind.COUNTDOWN
            else -> Kind.NONE
        }
        level.target = if (kind == Kind.MUSIC && Media.playing) 1f else 0f
        invalidate()
    }

    // Nach dem Pausieren bleibt die Musik-Pille noch eine Weile stehen
    private var pausedAt = 0L
    private val pauseCheck = Runnable { (parent as? IslandView)?.update() }
    private fun pausedRecently(): Boolean {
        if (Media.playing) { pausedAt = 0; return true }
        if (pausedAt == 0L) pausedAt = SystemClock.elapsedRealtime()
        val left = 60_000 - (SystemClock.elapsedRealtime() - pausedAt)
        removeCallbacks(pauseCheck)
        if (left > 0) postDelayed(pauseCheck, left + 300)
        return left > 0
    }

    fun preferredWidth(): Float = when (kind) {
        Kind.MUSIC -> dp(250f)
        Kind.TIMER -> dp(220f)
        Kind.PROGRESS -> dp(220f)
        Kind.VOICE -> dp(230f)
        Kind.COUNTDOWN -> dp(240f)
        Kind.NONE -> dp(124f)
    }

    override fun onDraw(c: Canvas) {
        val h = height.toFloat()
        val cy = h / 2
        val now = SystemClock.uptimeMillis()
        val dt = if (lastT == 0L) 0.016f else ((now - lastT) / 1000f).coerceIn(0f, .05f)
        lastT = now
        level.step(dt)
        var animating = !level.atRest

        when (kind) {
            Kind.MUSIC -> {
                // Cover links
                val s = h - dp(10f)
                r.set(dp(6f), (h - s) / 2, dp(6f) + s, (h + s) / 2)
                val art = Media.art
                if (art != null && !art.isRecycled) {
                    val sh = BitmapShader(art, Shader.TileMode.CLAMP, Shader.TileMode.CLAMP)
                    val m = Matrix(); val sc = maxOf(s / art.width, s / art.height)
                    m.setScale(sc, sc); m.postTranslate(r.left + (s - art.width * sc) / 2, r.top + (s - art.height * sc) / 2)
                    sh.setLocalMatrix(m); p.shader = sh
                    c.drawRoundRect(r, dp(7f), dp(7f), p); p.shader = null
                } else {
                    p.color = Colors.alpha(Media.accent, .25f); c.drawRoundRect(r, dp(7f), dp(7f), p)
                    Glyph.MUSIC.draw(c, r.centerX(), r.centerY(), s * .6f, Media.accent)
                }
                // Balken rechts in der Farbe des Covers
                val bars = 5
                val bw = dp(2.6f); val gap = dp(2.4f)
                val right = width - dp(14f)
                val maxH = h * .48f
                p.color = Media.accent
                val t = now / 1000f
                for (i in 0 until bars) {
                    val x = right - (bars - i) * (bw + gap) + gap
                    val wave = (sin(t * (5.1f + i * 1.3f) + i * 1.7f) * .5f + .5f) * (sin(t * (2.3f + i * .7f) + i) * .3f + .7f)
                    val bh = dp(3f) + (maxH - dp(3f)) * wave * level.value
                    r.set(x, cy - bh / 2, x + bw, cy + bh / 2)
                    c.drawRoundRect(r, bw / 2, bw / 2, p)
                }
                if (Media.playing) animating = true
            }
            Kind.TIMER -> {
                val color = if (Hub.timerRunning) Colors.ORANGE else Colors.TEXT2
                Glyph.TIMER.draw(c, dp(22f), cy, dp(18f), color, 2f)
                p.color = color; p.typeface = Ui.medium; p.textSize = dp(15f); p.textAlign = Paint.Align.RIGHT
                p.isFakeBoldText = false
                c.drawText(Ui.time(Hub.timerLeft), width - dp(16f), cy - (p.descent() + p.ascent()) / 2, p)
            }
            Kind.PROGRESS -> {
                val pr = progress ?: return
                val s = h - dp(12f)
                pr.appIcon?.let { d -> d.setBounds(dp(8f).toInt(), ((h - s) / 2).toInt(), (dp(8f) + s).toInt(), ((h + s) / 2).toInt()); d.draw(c) }
                    ?: Glyph.DOWNLOAD.draw(c, dp(20f), cy, dp(18f), Colors.BLUE, 2f)
                val rs = h - dp(14f)
                r.set(width - dp(12f) - rs, cy - rs / 2, width - dp(12f), cy + rs / 2)
                p.style = Paint.Style.STROKE; p.strokeWidth = dp(2.6f); p.strokeCap = Paint.Cap.ROUND
                p.color = Colors.alpha(Colors.BLUE, .25f); c.drawOval(r, p)
                p.color = Colors.BLUE
                if (pr.indeterminate) {
                    val a = (now % 1200) / 1200f * 360f
                    c.drawArc(r, a, 90f, false, p); animating = true
                } else c.drawArc(r, -90f, 360f * pr.value, false, p)
                p.style = Paint.Style.FILL
                if (!pr.indeterminate) {
                    p.typeface = Ui.medium; p.textSize = dp(13f); p.textAlign = Paint.Align.RIGHT; p.color = Colors.BLUE
                    c.drawText("${(pr.value * 100).toInt()} %", r.left - dp(8f), cy - (p.descent() + p.ascent()) / 2, p)
                }
            }
            Kind.VOICE -> {
                val v = Hub.voice ?: return
                val s = h - dp(12f)
                logo.setBounds(dp(8f).toInt(), ((h - s) / 2).toInt(), (dp(8f) + s).toInt(), ((h + s) / 2).toInt()); logo.draw(c)
                // grüner Punkt für „verbunden“, dann die Dauer
                p.color = Discord.GREEN
                c.drawCircle(dp(8f) + s + dp(10f), cy, dp(3.5f), p)
                p.typeface = Ui.medium; p.textSize = dp(13f); p.textAlign = Paint.Align.LEFT; p.color = Colors.TEXT
                val name = android.text.TextUtils.ellipsize(v.channel, android.text.TextPaint(p), width - dp(8f) - s - dp(20f) - dp(70f), android.text.TextUtils.TruncateAt.END).toString()
                c.drawText(name, dp(8f) + s + dp(18f), cy - (p.descent() + p.ascent()) / 2, p)
                p.textAlign = Paint.Align.RIGHT; p.color = Discord.GREEN
                c.drawText(Discord.duration(v), width - dp(14f), cy - (p.descent() + p.ascent()) / 2, p)
                postInvalidateDelayed(1000)
            }
            Kind.COUNTDOWN -> {
                val cd = countdown ?: return
                Glyph.COUNTDOWN.draw(c, dp(22f), cy, dp(17f), Countdowns.TINT, 2f)
                p.typeface = Ui.medium; p.textSize = dp(13f)
                val right = Countdowns.daysText(Countdowns.daysLeft(cd))
                p.textAlign = Paint.Align.RIGHT; p.color = Countdowns.TINT
                val rw = p.measureText(right)
                c.drawText(right, width - dp(15f), cy - (p.descent() + p.ascent()) / 2, p)
                p.textAlign = Paint.Align.LEFT; p.color = Colors.TEXT
                val name = android.text.TextUtils.ellipsize(cd.name, android.text.TextPaint(p), width - dp(38f) - rw - dp(24f), android.text.TextUtils.TruncateAt.END).toString()
                c.drawText(name, dp(38f), cy - (p.descent() + p.ascent()) / 2, p)
            }
            Kind.NONE -> {}
        }
        if (animating && alpha > 0f && visibility == VISIBLE) postInvalidateOnAnimation() else lastT = 0
    }
}
