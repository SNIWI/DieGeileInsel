package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.PorterDuff
import android.graphics.PorterDuffXfermode
import android.graphics.Shader
import android.os.SystemClock
import android.text.Layout
import android.text.StaticLayout
import android.text.TextPaint
import android.view.Choreographer
import android.view.MotionEvent
import android.view.View
import android.view.ViewConfiguration
import kotlin.math.abs

/**
 * Songtext über die volle Breite (wie LyricStage in Fenster/GrosserPlayer.cs): aktuelle Zeile groß und weiß,
 * kommende halb durchsichtig, vergangene noch blasser; oben und unten blendet der Text weich aus.
 * Beim Zeilenwechsel rollt alles federnd weiter. Ziehen blättert (nach 4 s geht es zurück), Antippen springt zur Zeile.
 * Holt sich Song, Text und Abspielzeit selbst aus Media und Lyrics – läuft also auch nach dem Spulen richtig mit.
 */
class LyricView(c: Context, private val big: Boolean) : View(c) {
    private fun px(v: Float) = if (big) Ui.dpRaw(context, v) else Ui.dp(context, v)

    private val mainPaint = TextPaint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.WHITE; typeface = Ui.bold; textSize = px(if (big) 30f else 17f) }
    private val smallPaint = TextPaint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.WHITE; typeface = Ui.medium; textSize = px(if (big) 21f else 13f) }
    private val msgPaint = TextPaint(Paint.ANTI_ALIAS_FLAG).apply { color = Colors.alpha(Color.WHITE, .55f); typeface = Ui.medium; textSize = px(if (big) 20f else 14f); textAlign = Paint.Align.CENTER }
    private val fadePaint = Paint().apply { xfermode = PorterDuffXfermode(PorterDuff.Mode.DST_IN) }

    private var songKey = ""
    private var res: LyricsResult? = null
    private var message: String? = null
    private val layouts = ArrayList<StaticLayout>()
    private val small = ArrayList<Boolean>()
    private var tops = FloatArray(0)
    private var builtWidth = 0
    private var cur = -2

    // Federn: Rollen und je Zeile Deckkraft/Größe
    private val scroll = Spring(0f, .62f, .78f)
    private var alphas = FloatArray(0)
    private var scales = FloatArray(0)
    private var alphaT = FloatArray(0)
    private var scaleT = FloatArray(0)
    private var manual = 0f
    private var manualUntil = 0L
    private var fadeIn = 1f

    var onSeek: ((Long) -> Unit)? = { Media.seekTo(it) }

    private val poll = object : Runnable {
        override fun run() {
            if (isShown) pull()
            postDelayed(this, 200)
        }
    }

    override fun onAttachedToWindow() { super.onAttachedToWindow(); removeCallbacks(poll); post(poll) }
    override fun onDetachedFromWindow() { removeCallbacks(poll); running = false; super.onDetachedFromWindow() }

    /** Song, Zustand und Zeit aus Media/Lyrics lesen. */
    fun pull() {
        val r = Lyrics.current()
        val key = if (Media.hasMedia) Media.songId.toString() + Media.title else ""
        val msg = when {
            !Media.hasMedia -> "Nichts wird abgespielt"
            !Prefs.lyrics -> "Songtexte sind ausgeschaltet"
            r == null -> "Kein Songtext gefunden"
            r.state == LyricsResult.Kind.LOADING -> "Songtext wird geladen …"
            r.state == LyricsResult.Kind.NONE -> if (r.netError) "Kein Netz für Songtexte" else "Kein Songtext gefunden"
            r.state == LyricsResult.Kind.INSTRUMENTAL -> "Instrumental ♪"
            else -> null
        }
        if (key != songKey || r !== res || msg != message) show(key, r, msg)
        tick(Media.positionNow)
    }

    private fun show(key: String, r: LyricsResult?, msg: String?) {
        val newSong = key != songKey
        songKey = key; res = r; message = msg
        cur = -2; manual = 0f
        builtWidth = 0
        rebuild()
        if (newSong) fadeIn = 0f
        scroll.snap(0f)
        kick()
        invalidate()
    }

    private fun rebuild() {
        layouts.clear(); small.clear()
        val w = width - paddingLeft - paddingRight
        builtWidth = width
        if (w <= 0) return
        val r = res
        if (message != null || r == null) { tops = FloatArray(0); return }
        if (r.state == LyricsResult.Kind.PLAIN) {
            layouts += layout(r.plain, smallPaint, w, 1.35f); small += true
        } else {
            for (l in r.lines) {
                val gap = l.text.isEmpty()
                val bg = l.text.length > 2 && l.text.startsWith("(") && l.text.endsWith(")")
                layouts += layout(if (gap) "• • •" else l.text, if (gap || bg) smallPaint else mainPaint, w, 1.08f)
                small += gap || bg
            }
        }
        tops = FloatArray(layouts.size)
        var y = 0f
        for (i in layouts.indices) {
            tops[i] = y
            y += layouts[i].height + px(if (small[i]) 10f else if (big) 18f else 10f)
        }
        alphas = FloatArray(layouts.size) { .5f }; alphaT = FloatArray(layouts.size) { .5f }
        scales = FloatArray(layouts.size) { .94f }; scaleT = FloatArray(layouts.size) { .94f }
    }

    @Suppress("DEPRECATION")
    private fun layout(t: String, p: TextPaint, w: Int, spacing: Float): StaticLayout =
        if (android.os.Build.VERSION.SDK_INT >= 23)
            StaticLayout.Builder.obtain(t, 0, t.length, p, w).setAlignment(Layout.Alignment.ALIGN_NORMAL).setLineSpacing(0f, spacing).setIncludePad(false).build()
        else StaticLayout(t, p, w, Layout.Alignment.ALIGN_NORMAL, spacing, 0f, false)

    private fun target(): Float {
        if (tops.isEmpty() || res?.hasSynced != true) return 0f
        val i = cur.coerceAtLeast(0).coerceAtMost(tops.size - 1)
        return tops[i] - height * (if (big) .34f else .30f)
    }

    /** Abspielzeit → aktuelle Zeile hervorheben und hinrollen. */
    fun tick(pos: Long) {
        val r = res ?: return
        if (!r.hasSynced || layouts.isEmpty()) return
        val idx = r.indexAt(pos)
        val now = SystemClock.uptimeMillis()
        val back = manual != 0f && now > manualUntil
        if (idx == cur && !back) return
        val first = cur == -2
        cur = idx
        // nach dem Blättern weich zurückrollen: Versatz in die Feder übernehmen
        if (back) { scroll.value -= manual; manual = 0f }
        val browsing = manual != 0f && now < manualUntil
        for (i in layouts.indices) {
            var op = if (i == cur) 1f else if (i < cur) .28f else maxOf(.32f, .6f - (i - cur - 1) * .07f)
            if (small[i] && i != cur) op *= .8f
            alphaT[i] = op
            scaleT[i] = if (i == cur) 1f else .94f
            if (first) { alphas[i] = op; scales[i] = scaleT[i] }
        }
        scroll.scale = px(100f)
        if (!browsing) {
            scroll.target = target()
            if (first) scroll.snap(scroll.target)
        }
        kick()
    }

    // ---------------- Zeichnen ----------------

    override fun onSizeChanged(w: Int, h: Int, ow: Int, oh: Int) {
        super.onSizeChanged(w, h, ow, oh)
        if (w != builtWidth) { val c = cur; rebuild(); cur = -2; if (c != -2) tick(Media.positionNow) }
    }

    override fun onDraw(c: Canvas) {
        val msg = message
        if (msg != null || res == null) {
            c.drawText(msg ?: "", width / 2f, height / 2f - (msgPaint.descent() + msgPaint.ascent()) / 2, msgPaint)
            return
        }
        if (layouts.isEmpty()) { if (width > 0 && builtWidth != width) { rebuild(); invalidate() }; return }
        val save = c.saveLayer(0f, 0f, width.toFloat(), height.toFloat(), null)
        val offset = scroll.value - manual
        val left = paddingLeft.toFloat()
        val listAlpha = fadeIn
        for (i in layouts.indices) {
            val l = layouts[i]
            val y = tops[i] - offset
            if (y + l.height < -px(40f) || y > height + px(40f)) continue
            val p = if (small[i]) smallPaint else mainPaint
            val a = if (res?.hasSynced == true) alphas[i] else .9f
            p.alpha = (255 * a * listAlpha).toInt().coerceIn(0, 255)
            c.save()
            c.translate(left, y)
            val s = if (res?.hasSynced == true) scales[i] else 1f
            if (s != 1f) c.scale(s, s, 0f, l.height / 2f)
            l.draw(c)
            c.restore()
        }
        // oben und unten weich ausblenden
        fadePaint.shader = LinearGradient(0f, 0f, 0f, height.toFloat(),
            intArrayOf(Color.TRANSPARENT, Color.BLACK, Color.BLACK, Color.TRANSPARENT),
            floatArrayOf(0f, .14f, .76f, 1f), Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, width.toFloat(), height.toFloat(), fadePaint)
        c.restoreToCount(save)
    }

    // ---------------- Animation ----------------

    private var running = false
    private var last = 0L
    private val frame = object : Choreographer.FrameCallback {
        override fun doFrame(t: Long) {
            val dt = if (last == 0L) 1 / 60f else ((t - last) / 1e9f).coerceIn(.001f, .05f)
            last = t
            scroll.step(dt)
            var moving = !scroll.atRest
            val k = (dt * 7f).coerceAtMost(1f)
            for (i in alphas.indices) {
                alphas[i] += (alphaT[i] - alphas[i]) * k
                // Größe federt leicht über (aktuelle Zeile „ploppt“)
                scales[i] += (scaleT[i] - scales[i]) * (k * 1.2f).coerceAtMost(1f)
                if (abs(alphaT[i] - alphas[i]) > .004f || abs(scaleT[i] - scales[i]) > .001f) moving = true
            }
            if (fadeIn < 1f) { fadeIn = (fadeIn + dt * 2.2f).coerceAtMost(1f); moving = true }
            invalidate()
            if (moving && isAttachedToWindow) Choreographer.getInstance().postFrameCallback(this) else { running = false; last = 0 }
        }
    }

    private fun kick() {
        if (running || !isAttachedToWindow) return
        running = true; last = 0
        Choreographer.getInstance().postFrameCallback(frame)
    }

    // ---------------- Berührung ----------------

    private val slop = ViewConfiguration.get(c).scaledTouchSlop
    private var downY = 0f
    private var downManual = 0f
    private var dragged = false

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (layouts.isEmpty()) return false
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN -> { downY = e.y; downManual = manual; dragged = false }
            MotionEvent.ACTION_MOVE -> {
                val dy = e.y - downY
                if (!dragged && abs(dy) > slop) { dragged = true; parent?.requestDisallowInterceptTouchEvent(true) }
                if (dragged) {
                    manual = downManual + dy
                    // nur innerhalb des Textes blättern, nicht ins Leere
                    val total = tops.lastOrNull()?.plus(layouts.last().height) ?: 0f
                    val base = scroll.value
                    manual = manual.coerceIn(base - total, base + height * .5f)
                    manualUntil = SystemClock.uptimeMillis() + if (res?.hasSynced == true) 4000 else Long.MAX_VALUE / 4
                    invalidate()
                }
            }
            MotionEvent.ACTION_UP -> {
                if (!dragged) tapAt(e.y)
                else if (res?.hasSynced == true) postDelayed({ kick() }, 4100)
            }
        }
        return true
    }

    private fun tapAt(y: Float) {
        val r = res ?: return
        if (!r.hasSynced) return
        val yy = y + scroll.value - manual
        for (i in layouts.indices) {
            if (yy >= tops[i] && yy <= tops[i] + layouts[i].height + px(10f)) {
                manual = 0f; manualUntil = 0
                Hub.vibrate()
                onSeek?.invoke(r.lines[i].at)
                return
            }
        }
    }
}
