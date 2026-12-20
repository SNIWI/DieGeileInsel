package de.sniwi.insel

import android.app.Activity
import android.content.Context
import android.content.Intent
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Rect
import android.graphics.RectF
import android.graphics.Shader
import android.os.Build
import android.os.Bundle
import android.os.SystemClock
import android.view.Gravity
import android.view.KeyEvent
import android.view.View
import android.view.WindowInsets
import android.view.WindowInsetsController
import android.view.WindowManager
import android.widget.FrameLayout
import android.widget.LinearLayout
import kotlin.math.sin

/**
 * Großer Player (wie Fenster/GrosserPlayer.cs): stark verschwommenes Cover als Hintergrund, kleines Cover und Titel oben,
 * großer Songtext über die volle Breite, unten Zeit und Zurück/Pause/Weiter. Keine Lautstärke.
 * Schließt mit X oder Zurück – nicht von selbst.
 */
class BigPlayerActivity : Activity() {
    private lateinit var bg: BlurBackground
    private lateinit var art: ImageBox
    private lateinit var titleView: android.widget.TextView
    private lateinit var artist: android.widget.TextView
    private lateinit var lyrics: LyricView
    private lateinit var seek: SeekBarView
    private lateinit var tLeft: android.widget.TextView
    private lateinit var tRight: android.widget.TextView
    private lateinit var play: GlyphButton
    private var lastSong = -1

    private fun dp(v: Float) = Ui.dpRaw(this, v)
    private fun dpi(v: Float) = dp(v).toInt()

    private val onHub: (Change) -> Unit = { ch -> if (ch == Change.MEDIA) refresh() }
    private val tick = object : Runnable {
        override fun run() { updateTime(); bg.postDelayed(this, 500) }
    }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        window.statusBarColor = Color.BLACK; window.navigationBarColor = Color.BLACK
        val root = FrameLayout(this)
        bg = BlurBackground(this)
        root.addView(bg, FrameLayout.LayoutParams(-1, -1))

        val col = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        val side = dpi(28f)
        col.setPadding(side, dpi(30f), side, dpi(24f))

        // ---------- Kopf: kleines Cover, Titel, X ----------
        val head = LinearLayout(this).apply { gravity = Gravity.CENTER_VERTICAL }
        art = ImageBox(this).apply { radiusFrac = .16f }
        head.addView(art, LinearLayout.LayoutParams(dpi(58f), dpi(58f)))
        val texts = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        titleView = label("", 19f, Color.WHITE, Ui.bold)
        artist = label("", 15f, Colors.alpha(Color.WHITE, .7f), Ui.regular)
        texts.addView(titleView); texts.addView(artist, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(2f) })
        head.addView(texts, LinearLayout.LayoutParams(0, -2, 1f).apply { leftMargin = dpi(14f); rightMargin = dpi(10f) })
        val close = GlyphButton(this, Glyph.CLOSE, Color.WHITE, 16f, Colors.alpha(Color.WHITE, .16f)).apply { stroke = 2.2f }
        close.setOnClickListener { Hub.vibrate(); finish() }
        head.addView(close, LinearLayout.LayoutParams(dpi(38f), dpi(38f)))
        col.addView(head, LinearLayout.LayoutParams(-1, -2))

        // ---------- Songtext ----------
        lyrics = LyricView(this, big = true)
        col.addView(lyrics, LinearLayout.LayoutParams(-1, 0, 1f).apply { topMargin = dpi(14f); bottomMargin = dpi(10f) })

        // ---------- Unten: Zeit und Steuerung ----------
        seek = SeekBarView(this).apply { color = Color.WHITE; track = Colors.alpha(Color.WHITE, .22f) }
        seek.onSeek = { v -> if (Media.duration > 0) Media.seekTo((v * Media.duration).toLong()) }
        col.addView(seek, LinearLayout.LayoutParams(-1, dpi(26f)))
        val times = LinearLayout(this)
        tLeft = label("", 12f, Colors.alpha(Color.WHITE, .7f), Ui.medium)
        tRight = label("", 12f, Colors.alpha(Color.WHITE, .7f), Ui.medium).apply { gravity = Gravity.END }
        times.addView(tLeft, LinearLayout.LayoutParams(0, -2, 1f)); times.addView(tRight, LinearLayout.LayoutParams(0, -2, 1f))
        col.addView(times, LinearLayout.LayoutParams(-1, -2))
        val ctl = LinearLayout(this).apply { gravity = Gravity.CENTER }
        val prev = GlyphButton(this, Glyph.PREV, Color.WHITE, 30f)
        play = GlyphButton(this, Glyph.PLAY, Color.WHITE, 40f)
        val next = GlyphButton(this, Glyph.NEXT, Color.WHITE, 30f)
        listOf(prev, play, next).forEach { b -> ctl.addView(b, LinearLayout.LayoutParams(dpi(if (b === play) 96f else 76f), dpi(64f))) }
        Ui.pressable(prev) { Media.previous() }
        Ui.pressable(play) { Media.playPause() }
        Ui.pressable(next) { Media.next() }
        col.addView(ctl, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(4f) })

        root.addView(col, FrameLayout.LayoutParams(-1, -1))
        setContentView(root)
        immersive()
        refresh()
    }

    @Suppress("DEPRECATION")
    private fun immersive() {
        if (Build.VERSION.SDK_INT >= 30) {
            window.insetsController?.let {
                it.hide(WindowInsets.Type.statusBars() or WindowInsets.Type.navigationBars())
                it.systemBarsBehavior = WindowInsetsController.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
            }
        } else {
            window.decorView.systemUiVisibility = View.SYSTEM_UI_FLAG_FULLSCREEN or View.SYSTEM_UI_FLAG_HIDE_NAVIGATION or
                View.SYSTEM_UI_FLAG_IMMERSIVE_STICKY or View.SYSTEM_UI_FLAG_LAYOUT_STABLE
        }
    }

    private fun label(t: String, size: Float, color: Int, face: android.graphics.Typeface) = android.widget.TextView(this).apply {
        text = t; setTextSize(android.util.TypedValue.COMPLEX_UNIT_SP, size); setTextColor(color); typeface = face
        isSingleLine = true; ellipsize = android.text.TextUtils.TruncateAt.END; includeFontPadding = false
        fontFeatureSettings = "tnum"
    }

    override fun onResume() {
        super.onResume()
        Hub.listen(onHub)
        bg.running = true
        bg.removeCallbacks(tick); bg.post(tick)
        refresh()
    }

    override fun onPause() {
        Hub.unlisten(onHub)
        bg.running = false
        bg.removeCallbacks(tick)
        super.onPause()
    }

    override fun onKeyUp(keyCode: Int, event: KeyEvent?): Boolean {
        if (keyCode == KeyEvent.KEYCODE_SPACE) { Media.playPause(); return true }
        return super.onKeyUp(keyCode, event)
    }

    private fun refresh() {
        if (!Media.hasMedia) {
            titleView.text = "Nichts wird abgespielt"; artist.text = "Starte Musik in einer App"
            art.bitmap = null; art.glyph = Glyph.MUSIC; art.glyphColor = Colors.GREEN; art.fill = Colors.alpha(Color.WHITE, .12f)
            bg.setArt(null, Colors.GREEN)
            play.set(Glyph.PLAY)
            updateTime()
            return
        }
        if (lastSong != Media.songId) {
            lastSong = Media.songId
            bg.setArt(Media.art, Media.accent)
            if (lastSong != -1) { titleView.alpha = 0f; titleView.animate().alpha(1f).setDuration(350).start() }
        }
        titleView.text = Media.title
        artist.text = Media.artist.ifBlank { Media.appName }
        art.bitmap = Media.art
        art.glyph = if (Media.art == null) Glyph.MUSIC else null
        art.glyphColor = Media.accent; art.fill = Colors.alpha(Color.WHITE, .12f)
        play.set(if (Media.playing) Glyph.PAUSE else Glyph.PLAY)
        updateTime()
    }

    private fun updateTime() {
        val d = Media.duration
        val pos = Media.positionNow
        seek.visibility = if (d > 0) View.VISIBLE else View.INVISIBLE
        seek.value = if (d > 0) pos / d.toFloat() else 0f
        tLeft.text = if (d > 0) Ui.time(pos) else if (Media.playing) "Livestream" else ""
        tRight.text = if (d > 0) "-" + Ui.time(d - pos) else ""
    }

    companion object {
        fun open(c: Context) {
            Hub.collapse()
            c.startActivity(Intent(c, BigPlayerActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
        }
    }
}

/**
 * Hintergrund des großen Players: das Cover klein gerechnet, weichgezeichnet und groß gezogen
 * (kostet so kaum Rechenzeit), bewegt sich langsam. Ohne Cover ein Verlauf aus der Akzentfarbe.
 */
class BlurBackground(c: Context) : View(c) {
    private var blurred: Bitmap? = null
    private var accent = Colors.GREEN
    private val p = Paint(Paint.FILTER_BITMAP_FLAG or Paint.ANTI_ALIAS_FLAG)
    private val shade = Paint()
    private val src = Rect()
    private val dst = RectF()
    private val start = SystemClock.uptimeMillis()
    var running = false
        set(v) { field = v; if (v) invalidate() }

    fun setArt(b: Bitmap?, acc: Int) {
        accent = acc
        blurred = b?.takeIf { !it.isRecycled }?.let { runCatching { blur(it) }.getOrNull() }
        invalidate()
    }

    override fun onDraw(c: Canvas) {
        val w = width.toFloat(); val h = height.toFloat()
        val t = (SystemClock.uptimeMillis() - start) / 1000f
        val b = blurred
        if (b != null) {
            // langsam atmen und wandern
            val s = 1.25f + .06f * sin(t * .21f)
            val side = maxOf(w, h) * s
            val dx = (w - side) / 2 + w * .05f * sin(t * .13f)
            val dy = (h - side) / 2 + h * .05f * sin(t * .17f + 1f)
            src.set(0, 0, b.width, b.height)
            dst.set(dx, dy, dx + side, dy + side)
            c.drawBitmap(b, src, dst, p)
        } else {
            p.shader = LinearGradient(0f, 0f, w, h, intArrayOf(Colors.mix(accent, Color.BLACK, .35f), Colors.mix(accent, Colors.PURPLE, .5f), Colors.mix(accent, Color.BLACK, .7f)), null, Shader.TileMode.CLAMP)
            c.drawRect(0f, 0f, w, h, p)
            p.shader = null
        }
        // abdunkeln, oben und unten etwas mehr – damit Schrift und Knöpfe auf jedem Cover lesbar bleiben
        shade.shader = LinearGradient(0f, 0f, 0f, h,
            intArrayOf(Colors.alpha(Color.BLACK, .55f), Colors.alpha(Color.BLACK, .30f), Colors.alpha(Color.BLACK, .35f), Colors.alpha(Color.BLACK, .70f)),
            floatArrayOf(0f, .25f, .65f, 1f), Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, w, h, shade)
        if (running) postInvalidateDelayed(40)
    }

    companion object {
        /** Klein rechnen und mehrfach weichzeichnen (Kastenfilter). */
        fun blur(src: Bitmap): Bitmap {
            val n = 40
            val small = Bitmap.createScaledBitmap(src, n, n, true)
            val px = IntArray(n * n)
            small.getPixels(px, 0, n, 0, 0, n, n)
            val tmp = IntArray(n * n)
            repeat(3) {
                box(px, tmp, n, 3, true)
                box(tmp, px, n, 3, false)
            }
            val out = Bitmap.createBitmap(n, n, Bitmap.Config.ARGB_8888)
            out.setPixels(px, 0, n, 0, 0, n, n)
            return out
        }

        private fun box(inp: IntArray, out: IntArray, n: Int, r: Int, horizontal: Boolean) {
            for (a in 0 until n) for (b in 0 until n) {
                var rr = 0; var gg = 0; var bb = 0; var cnt = 0
                for (k in -r..r) {
                    val i = (b + k).coerceIn(0, n - 1)
                    val v = if (horizontal) inp[a * n + i] else inp[i * n + a]
                    rr += (v shr 16) and 0xFF; gg += (v shr 8) and 0xFF; bb += v and 0xFF; cnt++
                }
                val idx = if (horizontal) a * n + b else b * n + a
                out[idx] = (0xFF shl 24) or ((rr / cnt) shl 16) or ((gg / cnt) shl 8) or (bb / cnt)
            }
        }
    }
}
