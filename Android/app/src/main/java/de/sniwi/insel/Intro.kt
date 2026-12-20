package de.sniwi.insel

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RectF
import android.graphics.Shader
import android.os.Build
import android.os.Bundle
import android.util.TypedValue
import android.view.Choreographer
import android.view.Gravity
import android.view.View
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.TextView
import kotlin.math.sin

/**
 * Einführung (Vorbild Fenster/Einfuehrung.cs, deutlich kürzer): beim ersten Start von selbst, sonst über
 * die Einstellungen. Sieben kurze Kapitel mit Animationen, nur mit Beispieldaten, jederzeit überspringbar.
 */
class IntroActivity : Activity() {
    private class Chapter(val title: String, val text: String)

    private val chapters = listOf(
        Chapter("Willkommen", "Die Geile Insel bringt die Dynamic Island auf dein Tablet – als schwarze Pille über allen Apps."),
        Chapter("Live-Aktivitäten", "Musik, Timer und Downloads laufen als kleine Pille mit. Auf der Pille wischen springt zum nächsten Titel."),
        Chapter("Hinweise", "Mitteilungen klappen kurz auf. Antworten geht direkt aus der Insel."),
        Chapter("Große Island", "Antippen öffnet die große Island mit wischbaren Seiten: Übersicht, Player, Wetter, Kalender und mehr."),
        Chapter("Songtexte und Farben", "Songtexte laufen Zeile für Zeile mit. Hinweise leuchten auf Wunsch im Farbverlauf."),
        Chapter("Countdown, Regen und Katze", "Zähl die Tage bis zum Urlaub, lass dich vor Regen warnen – und setz dir eine Katze neben die Pille."),
        Chapter("Fertig", "Erteile jetzt in der Einrichtung die Berechtigungen. Die Einführung findest du jederzeit in den Einstellungen."),
    )
    private var index = 0
    private lateinit var stage: IntroStage
    private lateinit var titleView: TextView
    private lateinit var text: TextView
    private lateinit var next: TextView
    private lateinit var dots: DotsView

    private fun dp(v: Float) = Ui.dpRaw(this, v)
    private fun dpi(v: Float) = dp(v).toInt()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        val bg = 0xFF0B0B0D.toInt()
        window.statusBarColor = bg; window.navigationBarColor = bg
        val root = FrameLayout(this).apply { setBackgroundColor(bg) }
        val col = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; gravity = Gravity.CENTER_HORIZONTAL }
        col.setPadding(dpi(24f), dpi(56f), dpi(24f), dpi(28f))
        stage = IntroStage(this)
        val sw = minOf(resources.displayMetrics.widthPixels - dpi(48f), dpi(680f))
        col.addView(stage, LinearLayout.LayoutParams(sw, 0, 1f))
        titleView = label("", 28f, Color.WHITE, Ui.bold).apply { gravity = Gravity.CENTER }
        text = label("", 16f, Colors.TEXT2, Ui.regular).apply { gravity = Gravity.CENTER; setLineSpacing(0f, 1.25f) }
        col.addView(titleView, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(22f) })
        col.addView(text, LinearLayout.LayoutParams(minOf(sw, dpi(560f)), -2).apply { topMargin = dpi(8f) })
        dots = DotsView(this, chapters.size)
        col.addView(dots, LinearLayout.LayoutParams(dpi(160f), dpi(24f)).apply { topMargin = dpi(18f) })
        next = label("Weiter", 16f, Color.WHITE, Ui.medium).apply {
            gravity = Gravity.CENTER; background = Ui.rounded(Colors.BLUE, dp(24f)); setPadding(dpi(34f), 0, dpi(34f), 0)
        }
        col.addView(next, LinearLayout.LayoutParams(-2, dpi(48f)).apply { topMargin = dpi(14f) })
        root.addView(col, FrameLayout.LayoutParams(-1, -1))
        val skip = label("Überspringen", 15f, Colors.TEXT2, Ui.medium).apply { setPadding(dpi(16f), dpi(12f), dpi(16f), dpi(12f)) }
        root.addView(skip, FrameLayout.LayoutParams(-2, -2, Gravity.TOP or Gravity.END).apply { topMargin = dpi(14f); rightMargin = dpi(8f) })
        setContentView(root)

        Ui.pressable(next) { if (index < chapters.size - 1) show(index + 1) else done() }
        skip.setOnClickListener { done() }
        dots.onPick = { show(it) }
        show(0)
    }

    private fun label(t: String, size: Float, color: Int, face: android.graphics.Typeface) = TextView(this).apply {
        text = t; setTextSize(TypedValue.COMPLEX_UNIT_SP, size); setTextColor(color); typeface = face
    }

    private fun show(i: Int) {
        index = i
        val ch = chapters[i]
        titleView.text = ch.title; text.text = ch.text
        titleView.alpha = 0f; titleView.translationY = dp(10f); titleView.animate().alpha(1f).translationY(0f).setDuration(320).start()
        text.alpha = 0f; text.animate().alpha(1f).setDuration(420).setStartDelay(80).start()
        next.text = if (i == chapters.size - 1) "Los geht’s" else "Weiter"
        dots.current = i
        stage.chapter = i
    }

    private fun done() {
        Prefs.introDone = true
        finish()
    }

    override fun onBackPressed() { if (index > 0) show(index - 1) else done() }

    override fun onResume() { super.onResume(); stage.running = true }
    override fun onPause() { stage.running = false; super.onPause() }

    companion object {
        fun start(c: Context) {
            c.startActivity(Intent(c, IntroActivity::class.java).apply { if (c !is Activity) addFlags(Intent.FLAG_ACTIVITY_NEW_TASK) })
        }
    }
}

/** Punkte für die Kapitel; antippen springt hin. */
private class DotsView(c: Context, val count: Int) : View(c) {
    var current = 0; set(v) { field = v; invalidate() }
    var onPick: ((Int) -> Unit)? = null
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val step get() = width / count.toFloat()
    override fun onDraw(c: Canvas) {
        val r = Ui.dpRaw(context, 3.5f)
        for (i in 0 until count) {
            p.color = if (i == current) Color.WHITE else Colors.TEXT3
            val cx = step * (i + .5f)
            if (i == current) c.drawRoundRect(cx - r * 2.4f, height / 2f - r, cx + r * 2.4f, height / 2f + r, r, r, p)
            else c.drawCircle(cx, height / 2f, r, p)
        }
    }
    @android.annotation.SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: android.view.MotionEvent): Boolean {
        if (e.actionMasked == android.view.MotionEvent.ACTION_UP) onPick?.invoke((e.x / step).toInt().coerceIn(0, count - 1))
        return true
    }
}

/**
 * Bühne der Einführung: ein angedeuteter Bildschirm mit der Insel oben. Jedes Kapitel ist ein kleines Drehbuch
 * aus Szenen; zwischen den Szenen federt die Insel wie die echte (gleiche Federn).
 */
private class IntroStage(c: Context) : FrameLayout(c) {
    var chapter = -1
        set(v) { field = v; t0 = System.nanoTime(); scene = ""; kick() }
    var running = false
        set(v) { field = v; if (v) kick() }

    private class Scene(val id: String, val w: Float, val h: Float, val glow: IntArray? = null, val glowColor: Int = 0)

    private var t0 = System.nanoTime()
    private var scene = ""
    private var cur: Scene = Scene("dot", 0f, 0f)
    private val sw = Spring(0f, .46f, .72f)
    private val sh = Spring(0f, .46f, .74f)
    private val fade = Spring(0f, .3f, 1f)
    private val glowA = Spring(0f, .6f, 1f)
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val glowPaint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val island = RectF()
    private val r = RectF()
    private val screen = RectF()
    private val cat = CatView(c).apply { look = Cats.look("orange") }

    init {
        setWillNotDraw(false)
        clipChildren = false
        addView(cat, LayoutParams(0, 0))
        cat.visibility = INVISIBLE
    }

    /** Einheit: 1/720 der Bühnenbreite */
    private val u get() = width / 720f

    private val rainbow get() = Schemes.colors("rainbow")!!

    /** Drehbuch: welche Szene zu welcher Zeit (t in Sekunden seit Kapitelbeginn). */
    private fun script(ch: Int, t: Float): Scene = when (ch) {
        0 -> if (t < .5f) Scene("dot", 40f, 34f) else Scene("idle", 124f, 34f, glowColor = Colors.BLUE)
        1 -> when ((t % 9.5f)) {
            in 0f..3.2f -> Scene("music", 250f, 34f, glowColor = Colors.ORANGE)
            in 3.2f..6.4f -> Scene("timer", 220f, 34f)
            else -> Scene("download", 220f, 34f)
        }
        2 -> when (t % 9f) {
            in 0f..0.6f -> Scene("idle", 124f, 34f)
            in 0.6f..2.8f -> Scene("note", 520f, 86f, glowColor = Colors.GREEN)
            in 2.8f..5.6f -> Scene("reply", 520f, 150f, glowColor = Colors.GREEN)
            in 5.6f..7.6f -> Scene("sent", 420f, 76f, glowColor = Colors.GREEN)
            else -> Scene("idle", 124f, 34f)
        }
        3 -> if (t % 10f < .8f) Scene("idle", 124f, 34f) else Scene("big", 620f, 300f)
        4 -> when (t % 10f) {
            in 0f..4.5f -> Scene("glow", 420f, 76f, glow = Schemes.builtIn[((t % 10f) / 1.5f).toInt() % Schemes.builtIn.size].colors)
            else -> Scene("lyrics", 620f, 300f)
        }
        5 -> when (t % 9f) {
            in 0f..4.2f -> Scene("countdown", 240f, 34f)
            in 4.2f..7.2f -> Scene("rain", 420f, 76f, glowColor = Colors.TEAL)
            else -> Scene("countdown", 240f, 34f)
        }
        else -> Scene("idle", 124f, 34f, glow = rainbow)
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
        val cs = (40 * u).toInt()
        val top = (screen.top + 18 * u + 34 * u + 2 * u).toInt()
        cat.layout(width / 2, top - cs, width / 2 + cs, top)
    }

    private val frame = object : Choreographer.FrameCallback {
        var last = 0L
        override fun doFrame(now: Long) {
            val dt = if (last == 0L) 1 / 60f else ((now - last) / 1e9f).coerceIn(.001f, .05f)
            last = now
            val t = (System.nanoTime() - t0) / 1e9f
            val s = script(chapter.coerceAtLeast(0), t)
            if (s.id != scene || (s.glow != null && cur.glow !== s.glow)) {
                if (s.id != scene) { fade.snap(0f); fade.target = 1f }
                scene = s.id; cur = s
                val opening = s.h > sh.target + 1
                sw.damping = if (opening) .70f else .86f; sh.damping = if (opening) .72f else .88f
                sw.target = s.w; sh.target = s.h
                glowA.target = if (s.glow != null || s.glowColor != 0) 1f else 0f
                if (s.id == "idle" && chapter == 0) { sw.velocity += 600f }
            }
            sw.step(dt); sh.step(dt); fade.step(dt); glowA.step(dt)
            // Katze nur im Kapitel 5
            cat.visibility = if (chapter == 5 && width > 0) VISIBLE else INVISIBLE
            cat.translationX = sw.value * u / 2 + 8 * u
            invalidate()
            if (running && isAttachedToWindow) Choreographer.getInstance().postFrameCallback(this) else last = 0
        }
    }
    private var posted = false
    private fun kick() {
        if (!running || posted) return
        posted = true
        post { posted = false; frame.last = 0; Choreographer.getInstance().removeFrameCallback(frame); Choreographer.getInstance().postFrameCallback(frame) }
    }

    override fun onDraw(c: Canvas) {
        val w = width.toFloat(); val h = height.toFloat()
        if (w <= 0f) return
        // angedeuteter Bildschirm mit Hintergrundbild
        screen.set(0f, 0f, w, h)
        p.shader = LinearGradient(0f, 0f, w, h, intArrayOf(0xFF1B2A4A.toInt(), 0xFF3A1F5C.toInt(), 0xFF0E3B43.toInt()), null, Shader.TileMode.CLAMP)
        c.drawRoundRect(screen, 28 * u, 28 * u, p)
        p.shader = null
        // ein paar angedeutete App-Symbole
        p.color = Colors.alpha(Color.WHITE, .08f)
        for (row in 0 until 2) for (i in 0 until 6) {
            val x = w * (.14f + i * .145f); val y = h * (.62f + row * .2f)
            r.set(x - 26 * u, y - 26 * u, x + 26 * u, y + 26 * u); c.drawRoundRect(r, 13 * u, 13 * u, p)
        }

        val iw = sw.value.coerceAtLeast(0f) * u; val ih = sh.value.coerceAtLeast(1f) * u
        val top = 18 * u
        island.set(w / 2 - iw / 2, top, w / 2 + iw / 2, top + ih)
        val rad = minOf(ih / 2, if (ih > 60 * u) 36 * u else ih / 2)
        if (cur.id == "dot" && fade.value > .5f) { p.color = Color.BLACK; c.drawCircle(w / 2, top + 17 * u, 6 * u, p); return }

        // Leuchten
        val g = glowA.value
        if (g > .02f && Build.VERSION.SDK_INT >= 28) {
            val cols = cur.glow
            glowPaint.color = Color.BLACK
            if (cols != null) {
                val n = 12; val extra = 30 * u; val step = (island.width() + 2 * extra) / n
                for (i in 0 until n) {
                    c.save()
                    c.clipRect(island.left - extra + i * step, island.top - extra, island.left - extra + (i + 1) * step + 1, island.bottom + extra)
                    glowPaint.setShadowLayer(18 * u, 0f, 2 * u, Colors.alpha(Schemes.sample(cols, (i + .5f) / n), .65f * g))
                    c.drawRoundRect(island, rad, rad, glowPaint)
                    c.restore()
                }
            } else {
                val pulse = .45f + .15f * sin((System.nanoTime() - t0) / 1e9f * 3f)
                glowPaint.setShadowLayer(18 * u, 0f, 2 * u, Colors.alpha(cur.glowColor, pulse * g))
                c.drawRoundRect(island, rad, rad, glowPaint)
            }
        }
        p.color = Color.BLACK
        c.drawRoundRect(island, rad, rad, p)

        // Inhalt
        c.save()
        val clip = Path().apply { addRoundRect(island, rad, rad, Path.Direction.CW) }
        c.clipPath(clip)
        val a = fade.value.coerceIn(0f, 1f)
        drawContent(c, cur.id, a, (System.nanoTime() - t0) / 1e9f)
        c.restore()
        if (cur.glow != null && cur.id == "idle") {
            // Kapitel „Fertig“: Rand im Verlauf
            p.style = Paint.Style.STROKE; p.strokeWidth = 2 * u
            p.shader = Schemes.gradient(cur.glow!!, island.left, 0f, island.right, 0f)
            c.drawRoundRect(island, rad, rad, p)
            p.shader = null; p.style = Paint.Style.FILL
        }
    }

    private fun text(c: Canvas, s: String, x: Float, y: Float, size: Float, color: Int, face: android.graphics.Typeface = Ui.medium, align: Paint.Align = Paint.Align.LEFT) {
        p.shader = null; p.style = Paint.Style.FILL
        p.color = color; p.textSize = size * u; p.typeface = face; p.textAlign = align
        c.drawText(s, x, y - (p.descent() + p.ascent()) / 2, p)
        p.textAlign = Paint.Align.LEFT
    }

    private fun drawContent(c: Canvas, id: String, a: Float, t: Float) {
        val L = island.left; val T = island.top; val W = island.width(); val H = island.height()
        val cy = T + H / 2
        fun al(col: Int) = Colors.alpha(col, a)
        when (id) {
            "music" -> {
                val s = H - 10 * u
                r.set(L + 6 * u, T + 5 * u, L + 6 * u + s, T + 5 * u + s)
                p.shader = Schemes.gradient(Schemes.builtIn[2].colors, r.left, r.top, r.right, r.bottom); p.alpha = (255 * a).toInt()
                c.drawRoundRect(r, 7 * u, 7 * u, p); p.shader = null
                p.color = al(Colors.ORANGE)
                for (i in 0 until 5) {
                    val x = L + W - 14 * u - (5 - i) * 5 * u
                    val wave = (sin(t * (5.1f + i * 1.3f) + i * 1.7f) * .5f + .5f)
                    val bh = 3 * u + 13 * u * wave
                    r.set(x, cy - bh / 2, x + 2.6f * u, cy + bh / 2); c.drawRoundRect(r, 1.3f * u, 1.3f * u, p)
                }
            }
            "timer" -> {
                Glyph.TIMER.draw(c, L + 22 * u, cy, 18 * u, al(Colors.ORANGE), 2 * u)
                val left = (300 - ((t % 9.5f) - 3.2f)).toLong().coerceAtLeast(0)
                text(c, "%d:%02d".format(left / 60, left % 60), L + W - 16 * u, cy, 15f, al(Colors.ORANGE), align = Paint.Align.RIGHT)
            }
            "download" -> {
                Glyph.DOWNLOAD.draw(c, L + 20 * u, cy, 18 * u, al(Colors.BLUE), 2 * u)
                val v = (((t % 9.5f) - 6.4f) / 3f).coerceIn(0f, 1f)
                val rs = H - 14 * u
                r.set(L + W - 12 * u - rs, cy - rs / 2, L + W - 12 * u, cy + rs / 2)
                p.style = Paint.Style.STROKE; p.strokeWidth = 2.6f * u; p.strokeCap = Paint.Cap.ROUND
                p.color = al(Colors.alpha(Colors.BLUE, .25f)); c.drawOval(r, p)
                p.color = al(Colors.BLUE); c.drawArc(r, -90f, 360f * v, false, p)
                p.style = Paint.Style.FILL
                text(c, "${(v * 100).toInt()} %", r.left - 8 * u, cy, 13f, al(Colors.BLUE), align = Paint.Align.RIGHT)
            }
            "note", "reply" -> {
                val ic = 44 * u
                r.set(L + 16 * u, T + 14 * u, L + 16 * u + ic, T + 14 * u + ic)
                p.color = al(Colors.GREEN); c.drawOval(r, p)
                Glyph.QUOTE.draw(c, r.centerX(), r.centerY(), ic * .55f, al(Color.WHITE), 2 * u)
                text(c, "Nachrichten", r.right + 12 * u, T + 22 * u, 12f, al(Colors.TEXT2), Ui.regular)
                text(c, "Lena", r.right + 12 * u, T + 40 * u, 15f, al(Color.WHITE))
                text(c, "Kommst du heute Abend auch? 🎉", r.right + 12 * u, T + 58 * u, 14f, al(Colors.TEXT2), Ui.regular)
                if (id == "note") {
                    r.set(L + W - 120 * u, T + 27 * u, L + W - 16 * u, T + 59 * u)
                    p.color = al(Colors.FILL2); c.drawRoundRect(r, 16 * u, 16 * u, p)
                    text(c, "Antworten", r.centerX(), r.centerY(), 13f, al(Color.WHITE), align = Paint.Align.CENTER)
                } else {
                    r.set(L + 16 * u, T + 96 * u, L + W - 62 * u, T + 134 * u)
                    p.color = al(Colors.FILL2); c.drawRoundRect(r, 19 * u, 19 * u, p)
                    val msg = "Bin dabei! Bis später 👋"
                    val n = (((t % 9f) - 3.1f) * 9).toInt().coerceIn(0, msg.length)
                    text(c, msg.take(n), r.left + 14 * u, r.centerY(), 15f, al(Color.WHITE), Ui.regular)
                    r.set(L + W - 54 * u, T + 96 * u, L + W - 16 * u, T + 134 * u)
                    p.color = al(Colors.BLUE); c.drawOval(r, p)
                    Glyph.SEND.draw(c, r.centerX(), r.centerY(), 18 * u, al(Color.WHITE), 2.4f * u)
                }
            }
            "sent" -> {
                r.set(L + 16 * u, cy - 20 * u, L + 56 * u, cy + 20 * u)
                p.color = al(Colors.alpha(Colors.GREEN, .2f)); c.drawOval(r, p)
                Glyph.SEND.draw(c, r.centerX(), r.centerY(), 20 * u, al(Colors.GREEN), 2 * u)
                text(c, "Nachrichten", r.right + 12 * u, cy - 9 * u, 12f, al(Colors.TEXT2), Ui.regular)
                text(c, "Gesendet", r.right + 12 * u, cy + 10 * u, 15f, al(Color.WHITE))
            }
            "big" -> {
                val glyphs = listOf(Glyph.HOME, Glyph.MUSIC, Glyph.WEATHER, Glyph.CALENDAR, Glyph.TIMER, Glyph.COUNTDOWN, Glyph.CHECK)
                val cols = listOf(Colors.BLUE, Colors.GREEN, Colors.YELLOW, Colors.RED, Colors.ORANGE, Colors.PINK, Colors.BLUE)
                val step = 42 * u
                val x0 = L + W / 2 - (glyphs.size - 1) * step / 2
                val sel = ((t % 10f - .8f) / 1.3f).toInt().coerceIn(0, glyphs.size - 1)
                p.color = al(Colors.FILL2); c.drawCircle(x0 + sel * step, T + 27 * u, 17 * u, p)
                glyphs.forEachIndexed { i, gl -> gl.draw(c, x0 + i * step, T + 27 * u, 19 * u, al(if (i == sel) cols[i] else Colors.alpha(cols[i], .55f)), 1.8f * u) }
                text(c, "09:41", L + 26 * u, T + 110 * u, 60f, al(Color.WHITE), Ui.thin)
                text(c, "Sonntag, 20. Dezember", L + 28 * u, T + 152 * u, 15f, al(Colors.TEXT2), Ui.regular)
                // Kacheln: Wetter und Musik (ausgedacht)
                r.set(L + W * .47f, T + 62 * u, L + W * .72f, T + H - 20 * u)
                p.color = al(Colors.FILL); c.drawRoundRect(r, 20 * u, 20 * u, p)
                Glyph.SUN.draw(c, r.left + 30 * u, r.top + 30 * u, 28 * u, al(Colors.YELLOW), 2 * u)
                text(c, "21°", r.left + 16 * u, r.top + 82 * u, 36f, al(Color.WHITE), Ui.light)
                text(c, "Sonnig", r.left + 16 * u, r.bottom - 22 * u, 13f, al(Colors.TEXT2), Ui.regular)
                r.set(L + W * .74f, T + 62 * u, L + W - 22 * u, T + H - 20 * u)
                p.color = al(Colors.FILL); c.drawRoundRect(r, 20 * u, 20 * u, p)
                val art = RectF(r.left + 14 * u, r.top + 14 * u, r.left + 66 * u, r.top + 66 * u)
                p.shader = Schemes.gradient(Schemes.builtIn[2].colors, art.left, art.top, art.right, art.bottom); p.alpha = (255 * a).toInt()
                c.drawRoundRect(art, 10 * u, 10 * u, p); p.shader = null
                text(c, Lyrics.DEMO_TITLE, r.left + 14 * u, r.bottom - 40 * u, 14f, al(Color.WHITE))
                text(c, Lyrics.DEMO_ARTIST, r.left + 14 * u, r.bottom - 22 * u, 12f, al(Colors.TEXT2), Ui.regular)
            }
            "lyrics" -> {
                val lines = Lyrics.parseLrc(Lyrics.DEMO_LRC).map { it.text }.filter { it.isNotEmpty() }
                val k = ((t % 10f) - 4.5f) / 1.4f
                val cur = k.toInt().coerceIn(0, lines.size - 1)
                val frac = (k - k.toInt()).coerceIn(0f, 1f)
                val ease = 1 - (1 - (frac * 3).coerceAtMost(1f)).let { it * it * it }
                val lineH = 46 * u
                for (i in 0 until lines.size) {
                    val y = T + 110 * u + (i - cur + 1 - ease) * lineH
                    if (y < T - lineH || y > T + H + lineH) continue
                    val isCur = i == cur
                    text(c, lines[i], L + 30 * u, y, if (isCur) 27f else 24f, al(Colors.alpha(Color.WHITE, if (isCur) 1f else if (i < cur) .28f else .5f)), Ui.bold)
                }
            }
            "glow" -> {
                val sc = cur.glow ?: rainbow
                val name = Schemes.builtIn.firstOrNull { it.colors === sc }?.name ?: "Farbverlauf"
                r.set(L + 16 * u, cy - 20 * u, L + 56 * u, cy + 20 * u)
                p.shader = Schemes.gradient(sc, r.left, r.top, r.right, r.bottom); p.alpha = (255 * a).toInt()
                c.drawOval(r, p); p.shader = null
                Glyph.PALETTE.draw(c, r.centerX(), r.centerY(), 22 * u, al(Color.WHITE), 2 * u)
                text(c, "Leuchten im Farbverlauf", r.right + 12 * u, cy - 9 * u, 12f, al(Colors.TEXT2), Ui.regular)
                text(c, name, r.right + 12 * u, cy + 10 * u, 15f, al(Color.WHITE))
            }
            "countdown" -> {
                Glyph.COUNTDOWN.draw(c, L + 22 * u, cy, 17 * u, al(Countdowns.TINT), 2 * u)
                text(c, "Urlaub am Meer", L + 38 * u, cy, 13f, al(Color.WHITE))
                text(c, "12 Tage", L + W - 15 * u, cy, 13f, al(Countdowns.TINT), align = Paint.Align.RIGHT)
            }
            "rain" -> {
                r.set(L + 16 * u, cy - 20 * u, L + 56 * u, cy + 20 * u)
                p.color = al(Colors.alpha(Colors.TEAL, .2f)); c.drawOval(r, p)
                Glyph.RAIN.draw(c, r.centerX(), r.centerY(), 22 * u, al(Colors.TEAL), 2 * u)
                text(c, "Regenwarnung · Berlin", r.right + 12 * u, cy - 9 * u, 12f, al(Colors.TEXT2), Ui.regular)
                text(c, "Regen in etwa 15 Minuten", r.right + 12 * u, cy + 10 * u, 15f, al(Color.WHITE))
            }
        }
    }
}
