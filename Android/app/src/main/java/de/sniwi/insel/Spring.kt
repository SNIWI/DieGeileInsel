package de.sniwi.insel

import kotlin.math.abs
import kotlin.math.PI

/**
 * Feder wie bei SwiftUI: Dauer (response) und Dämpfung (dampingFraction).
 * Wird pro Bild mit step() weitergerechnet und lässt sich jederzeit umlenken.
 */
class Spring(initial: Float, var response: Float = 0.42f, var damping: Float = 0.78f) {
    var value = initial
    var velocity = 0f
    var target = initial

    val atRest get() = abs(target - value) < 0.0015f * scale && abs(velocity) < 0.01f * scale
    /** Größenordnung, damit „in Ruhe“ für Pixel und für 0..1 gleich gut passt */
    var scale = 1f

    fun snap(v: Float) { value = v; target = v; velocity = 0f }

    fun step(dt: Float) {
        if (atRest) { value = target; velocity = 0f; return }
        val k = (2 * PI / response).let { it * it }.toFloat()
        val c = (4 * PI * damping / response).toFloat()
        // kleine Teilschritte halten die Feder bei hohen Steifigkeiten stabil
        val t = dt.coerceAtMost(0.05f)
        val n = 4
        val h = t / n
        repeat(n) {
            val a = -k * (value - target) - c * velocity
            velocity += a * h
            value += velocity * h
        }
    }
}

/** Weiche Übergänge für Werte zwischen 0 und 1. */
object Ease {
    fun out(t: Float) = 1 - (1 - t).let { it * it * it }
    fun inOut(t: Float) = if (t < .5f) 4 * t * t * t else 1 - (-2 * t + 2).let { it * it * it } / 2
    fun clamp(t: Float) = t.coerceIn(0f, 1f)
}
