package de.sniwi.insel

import android.annotation.SuppressLint
import android.app.Dialog
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.RectF
import android.graphics.Shader
import android.graphics.Typeface
import android.graphics.drawable.ColorDrawable
import android.text.Editable
import android.text.InputType
import android.text.TextWatcher
import android.util.TypedValue
import android.view.Gravity
import android.view.MotionEvent
import android.view.View
import android.view.Window
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.TextView

/**
 * Freier Farbwähler wie Fenster/Farbwaehler.cs: Farbfeld (Sättigung/Helligkeit), Regenbogen-Regler (Farbton),
 * Hex-Feld, Schnellwahl und zuletzt benutzte Farben. Öffnet als Dialog in den Einstellungen.
 */
object ColorPicker {
    fun show(c: Context, current: String?, onPick: (String) -> Unit, onRemove: (() -> Unit)? = null) {
        val d = Dialog(c)
        d.requestWindowFeature(Window.FEATURE_NO_TITLE)
        val dp = { v: Float -> Ui.dpRaw(c, v) }
        val hsv = FloatArray(3)
        Color.colorToHSV(Schemes.parseHex(current ?: "") ?: Colors.BLUE, hsv)

        val root = LinearLayout(c).apply {
            orientation = LinearLayout.VERTICAL
            background = Ui.rounded(Colors.FILL2, dp(20f), 1, Colors.alpha(Color.WHITE, .1f))
            val pad = dp(18f).toInt(); setPadding(pad, pad, pad, pad)
        }
        fun label(t: String, size: Float, color: Int, face: Typeface = Ui.regular) = TextView(c).apply {
            text = t; setTextSize(TypedValue.COMPLEX_UNIT_SP, size); setTextColor(color); typeface = face
        }
        root.addView(label("Farbe wählen", 17f, Color.WHITE, Ui.medium))

        val field = SvField(c, hsv)
        val hue = HueBar(c, hsv)
        val swatch = SwatchView(c, null, Color.HSVToColor(hsv)).apply { round = true }
        val hex = EditText(c).apply {
            setTextColor(Color.WHITE); typeface = Typeface.MONOSPACE; textSize = 15f
            background = Ui.rounded(Colors.alpha(Color.WHITE, .09f), dp(10f)); setPadding(dp(10f).toInt(), 0, dp(10f).toInt(), 0)
            isSingleLine = true; inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_CHARACTERS
        }
        var busy = false
        fun paint(fromHex: Boolean = false) {
            busy = true
            val col = Color.HSVToColor(hsv)
            swatch.single = col; swatch.invalidate()
            field.invalidate(); hue.invalidate()
            if (!fromHex) hex.setText(Schemes.hex(col))
            busy = false
        }
        field.onChange = { paint() }
        hue.onChange = { paint() }
        hex.addTextChangedListener(object : TextWatcher {
            override fun beforeTextChanged(s: CharSequence?, a: Int, b: Int, n: Int) {}
            override fun onTextChanged(s: CharSequence?, a: Int, b: Int, n: Int) {}
            override fun afterTextChanged(s: Editable?) {
                if (busy) return
                Schemes.parseHex(s?.toString() ?: "")?.let { Color.colorToHSV(it, hsv); paint(true) }
            }
        })

        root.addView(field, LinearLayout.LayoutParams(-1, dp(160f).toInt()).apply { topMargin = dp(12f).toInt() })
        root.addView(hue, LinearLayout.LayoutParams(-1, dp(28f).toInt()).apply { topMargin = dp(12f).toInt() })
        val hexRow = LinearLayout(c).apply { gravity = Gravity.CENTER_VERTICAL }
        hexRow.addView(swatch, LinearLayout.LayoutParams(dp(34f).toInt(), dp(34f).toInt()))
        hexRow.addView(hex, LinearLayout.LayoutParams(dp(120f).toInt(), dp(40f).toInt()).apply { leftMargin = dp(10f).toInt() })
        root.addView(hexRow, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dp(8f).toInt() })

        fun dots(title: String, cols: List<String>) {
            if (cols.isEmpty()) return
            root.addView(label(title, 12f, Colors.TEXT2), LinearLayout.LayoutParams(-1, -2).apply { topMargin = dp(12f).toInt() })
            val row = LinearLayout(c)
            cols.mapNotNull { Schemes.parseHex(it) }.forEach { col ->
                val v = SwatchView(c, null, col).apply { round = true }
                v.setOnClickListener { Color.colorToHSV(col, hsv); paint() }
                row.addView(v, LinearLayout.LayoutParams(dp(28f).toInt(), dp(28f).toInt()).apply { rightMargin = dp(6f).toInt() })
            }
            root.addView(row, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dp(6f).toInt() })
        }
        dots("Schnell", Schemes.quick)
        dots("Zuletzt benutzt", Prefs.recentColors)

        val buttons = LinearLayout(c).apply { gravity = Gravity.END }
        fun button(t: String, filled: Boolean, onClick: () -> Unit) = label(t, 14f, if (filled) Color.WHITE else Colors.BLUE, Ui.medium).apply {
            gravity = Gravity.CENTER; setPadding(dp(14f).toInt(), 0, dp(14f).toInt(), 0)
            background = Ui.rounded(if (filled) Colors.BLUE else Colors.alpha(Color.WHITE, .09f), dp(12f))
            setOnClickListener { onClick() }
            buttons.addView(this, LinearLayout.LayoutParams(-2, dp(38f).toInt()).apply { leftMargin = dp(8f).toInt() })
        }
        if (onRemove != null) button("Entfernen", false) { d.dismiss(); onRemove() }
        button("Abbrechen", false) { d.dismiss() }
        button("Übernehmen", true) {
            val hx = Schemes.hex(Color.HSVToColor(hsv))
            Schemes.remember(hx)
            d.dismiss()
            onPick(hx)
        }
        root.addView(buttons, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dp(16f).toInt() })

        paint()
        d.setContentView(root)
        d.window?.setBackgroundDrawable(ColorDrawable(Color.TRANSPARENT))
        d.window?.setLayout(minOf(dp(360f).toInt(), c.resources.displayMetrics.widthPixels - dp(32f).toInt()), -2)
        d.show()
    }
}

/** Farbfeld: waagrecht Sättigung, senkrecht Helligkeit. */
private class SvField(c: Context, val hsv: FloatArray) : View(c) {
    var onChange: (() -> Unit)? = null
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val r = RectF()
    override fun onDraw(c: Canvas) {
        val rad = Ui.dpRaw(context, 12f)
        r.set(0f, 0f, width.toFloat(), height.toFloat())
        p.shader = null; p.style = Paint.Style.FILL
        p.color = Color.HSVToColor(floatArrayOf(hsv[0], 1f, 1f)); c.drawRoundRect(r, rad, rad, p)
        p.shader = LinearGradient(0f, 0f, width.toFloat(), 0f, Color.WHITE, Color.TRANSPARENT, Shader.TileMode.CLAMP); c.drawRoundRect(r, rad, rad, p)
        p.shader = LinearGradient(0f, 0f, 0f, height.toFloat(), Color.TRANSPARENT, Color.BLACK, Shader.TileMode.CLAMP); c.drawRoundRect(r, rad, rad, p)
        p.shader = null
        knob(c, p, hsv[1] * width, (1 - hsv[2]) * height, Color.HSVToColor(hsv), context)
    }
    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        parent?.requestDisallowInterceptTouchEvent(true)
        hsv[1] = (e.x / width).coerceIn(0f, 1f)
        hsv[2] = 1 - (e.y / height).coerceIn(0f, 1f)
        onChange?.invoke()
        return true
    }
}

/** Regenbogen-Regler für den Farbton. */
private class HueBar(c: Context, val hsv: FloatArray) : View(c) {
    var onChange: (() -> Unit)? = null
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val r = RectF()
    override fun onDraw(c: Canvas) {
        val th = Ui.dpRaw(context, 14f)
        r.set(0f, height / 2f - th / 2, width.toFloat(), height / 2f + th / 2)
        p.shader = LinearGradient(0f, 0f, width.toFloat(), 0f,
            intArrayOf(Color.RED, Color.YELLOW, Color.GREEN, Color.CYAN, Color.BLUE, Color.MAGENTA, Color.RED), null, Shader.TileMode.CLAMP)
        p.style = Paint.Style.FILL
        c.drawRoundRect(r, th / 2, th / 2, p)
        p.shader = null
        knob(c, p, hsv[0] / 360f * width, height / 2f, Color.HSVToColor(floatArrayOf(hsv[0], 1f, 1f)), context)
    }
    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        parent?.requestDisallowInterceptTouchEvent(true)
        hsv[0] = ((e.x / width).coerceIn(0f, 1f) * 360f).coerceAtMost(359.9f)
        onChange?.invoke()
        return true
    }
}

private fun knob(c: Canvas, p: Paint, x: Float, y: Float, fill: Int, ctx: Context) {
    val rr = Ui.dpRaw(ctx, 9f)
    p.style = Paint.Style.FILL; p.color = fill; c.drawCircle(x, y, rr, p)
    p.style = Paint.Style.STROKE; p.strokeWidth = Ui.dpRaw(ctx, 3f); p.color = Color.WHITE; c.drawCircle(x, y, rr, p)
    p.style = Paint.Style.FILL
}
