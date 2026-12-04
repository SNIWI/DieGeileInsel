package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Bitmap
import android.graphics.BitmapShader
import android.graphics.Canvas
import android.graphics.Matrix
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Shader
import android.graphics.Typeface
import android.graphics.drawable.Drawable
import android.graphics.drawable.GradientDrawable
import android.text.TextUtils
import android.util.TypedValue
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.ViewGroup
import android.widget.LinearLayout
import android.widget.TextView

/** Kleine Helfer für Oberflächen ohne XML. */
object Ui {
    /** Skalierung der Insel aus den Einstellungen */
    var k = 1f

    fun dp(c: Context, v: Float) = v * c.resources.displayMetrics.density * k
    fun dpRaw(c: Context, v: Float) = v * c.resources.displayMetrics.density

    val regular: Typeface = Typeface.create("sans-serif", Typeface.NORMAL)
    val medium: Typeface = Typeface.create("sans-serif-medium", Typeface.NORMAL)
    val bold: Typeface = Typeface.create("sans-serif", Typeface.BOLD)
    val light: Typeface = Typeface.create("sans-serif-light", Typeface.NORMAL)
    val thin: Typeface = Typeface.create("sans-serif-thin", Typeface.NORMAL)

    fun text(
        c: Context, s: CharSequence = "", size: Float = 14f, color: Int = Colors.TEXT,
        face: Typeface = regular, lines: Int = 1, gravity: Int = Gravity.START or Gravity.CENTER_VERTICAL,
    ) = TextView(c).apply {
        text = s
        setTextSize(TypedValue.COMPLEX_UNIT_PX, dp(c, size))
        setTextColor(color)
        typeface = face
        this.gravity = gravity
        includeFontPadding = false
        if (lines > 0) { maxLines = lines; ellipsize = TextUtils.TruncateAt.END }
        if (lines == 1) isSingleLine = true
        fontFeatureSettings = "tnum"
    }

    fun rounded(color: Int, radius: Float, stroke: Int = 0, strokeColor: Int = 0) = GradientDrawable().apply {
        setColor(color); cornerRadius = radius
        if (stroke > 0) setStroke(stroke, strokeColor)
    }

    fun lp(w: Int, h: Int, weight: Float = 0f) = LinearLayout.LayoutParams(w, h, weight)
    const val MATCH = ViewGroup.LayoutParams.MATCH_PARENT
    const val WRAP = ViewGroup.LayoutParams.WRAP_CONTENT

    fun row(c: Context, gravity: Int = Gravity.CENTER_VERTICAL) = LinearLayout(c).apply { orientation = LinearLayout.HORIZONTAL; this.gravity = gravity }
    fun col(c: Context, gravity: Int = Gravity.START) = LinearLayout(c).apply { orientation = LinearLayout.VERTICAL; this.gravity = gravity }
    fun space(c: Context, w: Float = 0f, h: Float = 0f) = View(c).apply { layoutParams = LinearLayout.LayoutParams(dp(c, w).toInt(), dp(c, h).toInt()) }

    /** Kachel wie in der Übersicht der Windows-Version */
    fun tile(c: Context) = col(c).apply {
        background = rounded(Colors.FILL, dp(c, 22f))
        val p = dp(c, 14f).toInt(); setPadding(p, p, p, p)
    }

    /** Stupser beim Antippen: kurz kleiner werden und zurückfedern */
    @SuppressLint("ClickableViewAccessibility")
    fun pressable(v: View, onClick: () -> Unit) {
        v.isClickable = true
        v.setOnTouchListener { view, e ->
            when (e.actionMasked) {
                MotionEvent.ACTION_DOWN -> view.animate().scaleX(.92f).scaleY(.92f).setDuration(90).start()
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> view.animate().scaleX(1f).scaleY(1f).setDuration(260)
                    .setInterpolator(android.view.animation.OvershootInterpolator(3f)).start()
            }
            false
        }
        v.setOnClickListener { Hub.vibrate(); onClick() }
    }

    fun time(ms: Long): String {
        val s = (ms / 1000).coerceAtLeast(0)
        val h = s / 3600; val m = (s % 3600) / 60; val sec = s % 60
        return if (h > 0) "%d:%02d:%02d".format(h, m, sec) else "%d:%02d".format(m, sec)
    }

    fun ago(t: Long): String {
        val d = (System.currentTimeMillis() - t) / 60000
        return when {
            d < 1 -> "jetzt"
            d < 60 -> "vor $d Min."
            d < 24 * 60 -> "vor ${d / 60} Std."
            else -> java.text.SimpleDateFormat("dd.MM.", java.util.Locale.GERMANY).format(java.util.Date(t))
        }
    }
}

/** Symbol-Knopf: Glyph, auf Wunsch mit rundem Hintergrund. */
class GlyphButton(c: Context, var glyph: Glyph, var color: Int = Colors.TEXT, var sizeDp: Float = 22f, var bg: Int = 0) : View(c) {
    var stroke = 1.8f
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    override fun onDraw(c: Canvas) {
        if (bg != 0) { p.color = bg; c.drawCircle(width / 2f, height / 2f, minOf(width, height) / 2f, p) }
        glyph.draw(c, width / 2f, height / 2f, Ui.dp(context, sizeDp), color, stroke)
    }
    fun set(g: Glyph, col: Int = color) { glyph = g; color = col; invalidate() }
}

/** Rundes oder abgerundetes Bild (Cover, App-Symbol, Bild aus der Mitteilung). */
class ImageBox(c: Context) : View(c) {
    var bitmap: Bitmap? = null; set(v) { field = v; shader = null; invalidate() }
    var drawable: Drawable? = null; set(v) { field = v; invalidate() }
    var glyph: Glyph? = null; set(v) { field = v; invalidate() }
    var glyphColor = Colors.TEXT
    var fill = 0
    var radiusFrac = .22f   // 0.5 = Kreis
    var badge: Drawable? = null; set(v) { field = v; invalidate() }
    private var shader: BitmapShader? = null
    private val p = Paint(Paint.ANTI_ALIAS_FLAG or Paint.FILTER_BITMAP_FLAG)
    private val r = RectF()

    override fun onDraw(c: Canvas) {
        val s = minOf(width, height).toFloat()
        val left = (width - s) / 2; val top = (height - s) / 2
        r.set(left, top, left + s, top + s)
        val rad = s * radiusFrac
        val b = bitmap
        if (b != null && !b.isRecycled) {
            if (shader == null) shader = BitmapShader(b, Shader.TileMode.CLAMP, Shader.TileMode.CLAMP)
            val m = Matrix()
            val sc = maxOf(s / b.width, s / b.height)
            m.setScale(sc, sc); m.postTranslate(left + (s - b.width * sc) / 2, top + (s - b.height * sc) / 2)
            shader!!.setLocalMatrix(m)
            p.shader = shader; c.drawRoundRect(r, rad, rad, p); p.shader = null
        } else if (glyph != null) {
            if (fill != 0) { p.color = fill; c.drawRoundRect(r, rad, rad, p) }
            glyph!!.draw(c, width / 2f, height / 2f, s * .55f, glyphColor, 2f)
        } else drawable?.let { d ->
            if (fill != 0) { p.color = fill; c.drawRoundRect(r, rad, rad, p) }
            d.setBounds(r.left.toInt(), r.top.toInt(), r.right.toInt(), r.bottom.toInt()); d.draw(c)
        }
        badge?.let { d ->
            val bs = s * .42f
            d.setBounds((r.right - bs * .8f).toInt(), (r.bottom - bs * .8f).toInt(), (r.right + bs * .2f).toInt(), (r.bottom + bs * .2f).toInt())
            d.draw(c)
        }
    }
}

/** Ring mit Fortschritt (Akku, Download, Timer). */
class RingView(c: Context) : View(c) {
    var value = 0f; set(v) { field = v; invalidate() }
    var color = Colors.GREEN; set(v) { field = v; invalidate() }
    var label: String? = null; set(v) { field = v; invalidate() }
    var thickness = 3f
    var labelSize = 11f
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val r = RectF()
    override fun onDraw(c: Canvas) {
        val t = Ui.dp(context, thickness)
        val s = minOf(width, height) - t
        r.set((width - s) / 2, (height - s) / 2, (width + s) / 2, (height + s) / 2)
        p.style = Paint.Style.STROKE; p.strokeWidth = t; p.strokeCap = Paint.Cap.ROUND
        p.color = Colors.alpha(color, .25f); c.drawOval(r, p)
        p.color = color; c.drawArc(r, -90f, 360f * value.coerceIn(0f, 1f), false, p)
        label?.let {
            p.style = Paint.Style.FILL; p.textAlign = Paint.Align.CENTER; p.typeface = Ui.medium
            p.textSize = Ui.dp(context, labelSize); p.color = color
            c.drawText(it, width / 2f, height / 2f - (p.descent() + p.ascent()) / 2, p)
        }
    }
}
