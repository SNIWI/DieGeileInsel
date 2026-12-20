package de.sniwi.insel

import android.content.Context
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.RadialGradient
import android.graphics.RectF
import android.graphics.Shader
import android.view.View

/**
 * Farbschemata wie in der Windows-Version (Effekte/Farbschemata.cs): fertige Verläufe mit gleichen Farben
 * und Namen, dazu eigene Verläufe aus den Einstellungen. Schlüssel: gemini, rainbow … oder c:Name; leer = wie bisher.
 */
object Schemes {
    class Scheme(val key: String, val name: String, val colors: IntArray)

    private fun h(s: String) = Color.parseColor(s)

    val builtIn = listOf(
        Scheme("gemini", "Gemini", intArrayOf(h("#4F9CFF"), h("#C07BFF"))),
        Scheme("rainbow", "Regenbogen", intArrayOf(h("#FF453A"), h("#FF9F0A"), h("#FFD60A"), h("#30D158"), h("#64D2FF"), h("#5E5CE6"), h("#BF5AF2"))),
        Scheme("sunset", "Sonnenuntergang", intArrayOf(h("#FF9F0A"), h("#FF375F"), h("#BF5AF2"))),
        Scheme("ocean", "Ozean", intArrayOf(h("#30D5C8"), h("#0A84FF"), h("#5E5CE6"))),
        Scheme("forest", "Wald", intArrayOf(h("#A8E063"), h("#30D158"), h("#00C7BE"))),
        Scheme("aurora", "Polarlicht", intArrayOf(h("#00FFA3"), h("#00C2FF"), h("#7B61FF"))),
        Scheme("neon", "Neon", intArrayOf(h("#FF2D95"), h("#7A5CFF"), h("#00E5FF"))),
        Scheme("fire", "Feuer", intArrayOf(h("#FFD60A"), h("#FF9F0A"), h("#FF453A"))),
        Scheme("ice", "Eis", intArrayOf(h("#E0F7FF"), h("#64D2FF"), h("#0A84FF"))),
        Scheme("pastel", "Pastell", intArrayOf(h("#FFB3C7"), h("#C9B6FF"), h("#A6E3FF"), h("#B8F2C8"))),
        Scheme("galaxy", "Galaxie", intArrayOf(h("#5B3CC4"), h("#9B59F5"), h("#FF6AC1"))),
        Scheme("sakura", "Kirschblüte", intArrayOf(h("#FFD1E3"), h("#FF8FB8"), h("#E85D9F"))),
        Scheme("gold", "Gold", intArrayOf(h("#FFE29A"), h("#FFC23D"), h("#D4920F"))),
        Scheme("mint", "Minze", intArrayOf(h("#B6F5D8"), h("#4BE3AC"), h("#00B894"))),
        Scheme("lava", "Lava", intArrayOf(h("#FF6B00"), h("#FF2E2E"), h("#B3001B"))),
        Scheme("autumn", "Herbst", intArrayOf(h("#FFB347"), h("#E8743B"), h("#A0522D"))),
        Scheme("midnight", "Mitternacht", intArrayOf(h("#4361EE"), h("#3A0CA3"), h("#7209B7"))),
        Scheme("candy", "Bonbon", intArrayOf(h("#FF7EB3"), h("#FFD86F"), h("#7AF0FF"))),
        Scheme("synth", "Synthwave", intArrayOf(h("#F72585"), h("#FF9E00"), h("#4CC9F0"))),
    )

    /** Schnellwahl im Farbwähler (wie Windows) */
    val quick = listOf("#FF453A", "#FF9F0A", "#FFD60A", "#30D158", "#64D2FF", "#0A84FF", "#5E5CE6", "#BF5AF2", "#FF375F", "#F5F5F7")

    /** Fertige und eigene Verläufe (eigene nur mit mindestens zwei gültigen Farben). */
    fun all(): List<Scheme> = builtIn + Prefs.customSchemes.mapNotNull { c ->
        val cols = parse(c.colors)
        if (cols.size >= 2) Scheme("c:" + c.name, c.name, cols) else null
    }

    /** Farben eines Schemas; null = einfarbig bzw. aus (leer, unbekannt oder gelöscht). */
    fun colors(key: String): IntArray? {
        if (key.isEmpty()) return null
        if (key.startsWith("c:")) {
            val c = Prefs.customSchemes.firstOrNull { it.name == key.substring(2) } ?: return null
            return parse(c.colors).takeIf { it.size >= 2 }
        }
        return builtIn.firstOrNull { it.key == key }?.colors
    }

    fun name(key: String, empty: String = "Wie bisher"): String =
        if (colors(key) == null) empty else all().firstOrNull { it.key == key }?.name ?: empty

    fun parseHex(s: String): Int? {
        var t = s.trim()
        if (!t.startsWith("#")) t = "#$t"
        if (t.length != 7) return null
        return runCatching { Color.parseColor(t) }.getOrNull()
    }

    fun parse(hex: List<String>): IntArray = hex.mapNotNull { parseHex(it) }.toIntArray()

    fun hex(c: Int) = String.format("#%06X", 0xFFFFFF and c)

    /** Farbe an der Stelle t (0..1) im Verlauf. */
    fun sample(cols: IntArray, t: Float): Int {
        if (cols.size == 1) return cols[0]
        val x = t.coerceIn(0f, 1f) * (cols.size - 1)
        val i = x.toInt().coerceAtMost(cols.size - 2)
        return Colors.mix(cols[i], cols[i + 1], x - i)
    }

    fun gradient(cols: IntArray, x0: Float, y0: Float, x1: Float, y1: Float): Shader =
        if (cols.size == 1) LinearGradient(x0, y0, x1, y1, cols[0], cols[0], Shader.TileMode.CLAMP)
        else LinearGradient(x0, y0, x1, y1, cols, null, Shader.TileMode.CLAMP)

    /** Farbe im Farbwähler merken (Schnellwahl-Farben nicht). */
    fun remember(hx: String) {
        if (quick.any { it.equals(hx, true) }) return
        Prefs.recentColors = listOf(hx) + Prefs.recentColors.filter { !it.equals(hx, true) }
    }

    /** Ausgedachtes Cover für Demos: Farbverlauf mit hellem Kreis. */
    fun demoArt(cols: IntArray = builtIn[2].colors): Bitmap {
        val s = 256
        val b = Bitmap.createBitmap(s, s, Bitmap.Config.ARGB_8888)
        val c = Canvas(b)
        val p = Paint(Paint.ANTI_ALIAS_FLAG)
        p.shader = LinearGradient(0f, 0f, s.toFloat(), s.toFloat(), cols, null, Shader.TileMode.CLAMP)
        c.drawRect(0f, 0f, s.toFloat(), s.toFloat(), p)
        p.shader = RadialGradient(s * .62f, s * .38f, s * .34f, Colors.alpha(Color.WHITE, .85f), Colors.alpha(Color.WHITE, 0f), Shader.TileMode.CLAMP)
        c.drawCircle(s * .62f, s * .38f, s * .34f, p)
        p.shader = null; p.color = Colors.alpha(Color.BLACK, .25f)
        c.drawRect(0f, s * .72f, s.toFloat(), s.toFloat(), p)
        return b
    }
}

/** Kleines Farbmuster: Pille mit dem Verlauf (oder einer Farbe), optional mit Ring für „ausgewählt“. */
class SwatchView(c: Context, var colors: IntArray?, var single: Int = Colors.FILL2) : View(c) {
    var selected = false; set(v) { field = v; invalidate() }
    var round = false
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val r = RectF()
    override fun onDraw(c: Canvas) {
        val inset = if (selected) Ui.dpRaw(context, 3.5f) else Ui.dpRaw(context, 1f)
        r.set(inset, inset, width - inset, height - inset)
        val rad = if (round) r.width() / 2 else r.height() / 2
        val cols = colors
        if (cols != null) p.shader = Schemes.gradient(cols, r.left, 0f, r.right, 0f) else { p.shader = null; p.color = single }
        p.style = Paint.Style.FILL
        c.drawRoundRect(r, rad, rad, p)
        p.shader = null
        if (selected) {
            p.style = Paint.Style.STROKE; p.strokeWidth = Ui.dpRaw(context, 2f); p.color = Color.WHITE
            val o = Ui.dpRaw(context, 1f)
            r.set(o, o, width - o, height - o)
            c.drawRoundRect(r, if (round) r.width() / 2 else r.height() / 2, if (round) r.width() / 2 else r.height() / 2, p)
        }
    }
}
