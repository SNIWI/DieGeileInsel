package de.sniwi.insel

import android.graphics.Bitmap
import android.graphics.Color

/** Farben der Insel (wie bei Windows: Systemfarben von Apple). */
object Colors {
    const val GREEN = 0xFF30D158.toInt()
    const val BLUE = 0xFF0A84FF.toInt()
    const val ORANGE = 0xFFFF9F0A.toInt()
    const val RED = 0xFFFF453A.toInt()
    const val YELLOW = 0xFFFFD60A.toInt()
    const val PURPLE = 0xFFBF5AF2.toInt()
    const val TEAL = 0xFF64D2FF.toInt()
    const val PINK = 0xFFFF375F.toInt()
    const val TEXT = 0xFFFFFFFF.toInt()
    const val TEXT2 = 0xFF98989F.toInt()
    const val TEXT3 = 0xFF636366.toInt()
    const val FILL = 0xFF1C1C1E.toInt()
    const val FILL2 = 0xFF2C2C2E.toInt()

    fun alpha(c: Int, a: Float) = Color.argb((Color.alpha(c) * a).toInt().coerceIn(0, 255), Color.red(c), Color.green(c), Color.blue(c))

    fun mix(a: Int, b: Int, t: Float): Int {
        val u = t.coerceIn(0f, 1f)
        return Color.argb(
            (Color.alpha(a) + (Color.alpha(b) - Color.alpha(a)) * u).toInt(),
            (Color.red(a) + (Color.red(b) - Color.red(a)) * u).toInt(),
            (Color.green(a) + (Color.green(b) - Color.green(a)) * u).toInt(),
            (Color.blue(a) + (Color.blue(b) - Color.blue(a)) * u).toInt(),
        )
    }

    /** Kräftigste, häufige Farbe des Covers, aufgehellt für schwarzen Grund. */
    fun accentOf(b: Bitmap): Int = runCatching {
        val s = Bitmap.createScaledBitmap(b, 24, 24, true)
        val hsv = FloatArray(3)
        val bins = FloatArray(36)
        val sumS = FloatArray(36)
        val sumV = FloatArray(36)
        for (y in 0 until 24) for (x in 0 until 24) {
            Color.colorToHSV(s.getPixel(x, y), hsv)
            if (hsv[2] < 0.18f || hsv[1] < 0.22f) continue
            val i = (hsv[0] / 10f).toInt().coerceIn(0, 35)
            val w = hsv[1] * hsv[2]
            bins[i] += w; sumS[i] += hsv[1] * w; sumV[i] += hsv[2] * w
        }
        var best = -1; var bw = 0f
        for (i in 0 until 36) { val w = bins[i] + 0.5f * (bins[(i + 35) % 36] + bins[(i + 1) % 36]); if (w > bw) { bw = w; best = i } }
        if (best < 0 || bins[best] <= 0f) return GREEN
        val h = best * 10f + 5f
        val sat = (sumS[best] / bins[best]).coerceIn(0.45f, 0.85f)
        val v = (sumV[best] / bins[best]).coerceAtLeast(0.85f)
        Color.HSVToColor(floatArrayOf(h, sat, v))
    }.getOrDefault(GREEN)
}
