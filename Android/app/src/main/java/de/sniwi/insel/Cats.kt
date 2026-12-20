package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RectF
import android.os.SystemClock
import android.view.MotionEvent
import android.view.View
import kotlin.math.sin
import kotlin.random.Random

/** Aussehen einer Katze (wie die Vorlagen in Activities/Cats.cs). */
class CatLook(val key: String, val name: String, val fur: Int, val eyes: Int, val mark: Int = 0)

object Cats {
    val looks = listOf(
        CatLook("orange", "Getigert", 0xFFE8893A.toInt(), 0xFF30D158.toInt(), 0xFFB0561C.toInt()),
        CatLook("black", "Schwarz", 0xFF1C1C1E.toInt(), 0xFFFFD60A.toInt()),
        CatLook("grey", "Grau", 0xFF9A9AA0.toInt(), 0xFFFFD60A.toInt(), 0xFF55555B.toInt()),
        CatLook("white", "Weiß", 0xFFF2F2F7.toInt(), 0xFF64D2FF.toInt()),
        CatLook("siam", "Siam", 0xFFEFE3CF.toInt(), 0xFF64D2FF.toInt(), 0xFF5B3A29.toInt()),
        CatLook("cream", "Creme", 0xFFE9D3A8.toInt(), 0xFF30D158.toInt(), 0xFFCFAF78.toInt()),
    )

    fun look(key: String) = looks.firstOrNull { it.key == key } ?: looks[0]
}

/**
 * Kleine gezeichnete Katze neben der Pille (Vorbild Activities/Cats.cs, stark vereinfacht):
 * blinzelt, wedelt mit dem Schwanz, wippt bei Musik mit, schläft nach einer Weile ein und
 * schnurrt beim Antippen (Herz). Gezeichnet auf einer 30×30-Fläche.
 */
class CatView(c: Context) : View(c) {
    private val p = Paint(Paint.ANTI_ALIAS_FLAG)
    private val path = Path()
    private val r = RectF()
    private val start = SystemClock.uptimeMillis()
    private var lastActive = SystemClock.uptimeMillis()
    private var nextBlink = start + 2500
    private var blinkUntil = 0L
    private var petUntil = 0L
    var look = Cats.look(Prefs.catLook)
    /** Blick nach links (Katze sitzt rechts neben der Pille) */
    var faceLeft = true

    fun pet() {
        petUntil = SystemClock.uptimeMillis() + 1600
        lastActive = SystemClock.uptimeMillis()
        Hub.vibrate()
        invalidate()
    }

    /** Etwas ist passiert (Hinweis, Musik): aufwachen. */
    fun wake() { lastActive = SystemClock.uptimeMillis(); invalidate() }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (e.actionMasked == MotionEvent.ACTION_UP) pet()
        return true
    }

    override fun onDraw(c: Canvas) {
        val now = SystemClock.uptimeMillis()
        val t = (now - start) / 1000f
        if (Media.playing) lastActive = now
        val asleep = now - lastActive > 45_000 && now > petUntil
        val petting = now < petUntil
        if (!asleep && now > nextBlink) { blinkUntil = now + 140; nextBlink = now + 2500 + Random.nextLong(3500) }
        val blink = now < blinkUntil

        val s = minOf(width, height) / 30f
        c.save()
        c.translate((width - 30 * s) / 2, (height - 30 * s) / 2)
        c.scale(s, s)
        if (!faceLeft) { c.scale(-1f, 1f, 15f, 15f) }
        if (asleep) drawSleeping(c, t) else drawSitting(c, t, blink, petting)
        c.restore()

        if (alpha > 0f && visibility == VISIBLE && isAttachedToWindow) postInvalidateDelayed(if (asleep) 120 else 50)
    }

    private fun drawSitting(c: Canvas, t: Float, blink: Boolean, petting: Boolean) {
        val fur = look.fur
        val bob = if (Media.playing) sin(t * 6.3f) * .7f else if (petting) sin(t * 18f) * .4f else 0f
        // Schwanz
        val sway = sin(t * 2.4f) * 2.2f
        p.style = Paint.Style.STROKE; p.strokeCap = Paint.Cap.ROUND; p.strokeWidth = 2.6f; p.color = fur
        path.reset(); path.moveTo(21f, 27f); path.cubicTo(28f, 27f, 28.5f, 19f, 25.5f + sway, 14.5f)
        c.drawPath(path, p)
        p.style = Paint.Style.FILL
        // Körper und Pfoten
        r.set(9f, 14f, 23f, 29f); c.drawOval(r, p)
        if (look.mark != 0) { p.color = Colors.alpha(look.mark, .8f); r.set(14f, 17f, 21f, 19f); c.drawOval(r, p); r.set(15f, 21f, 22f, 23f); c.drawOval(r, p) }
        p.color = Colors.mix(fur, Color.WHITE, .12f)
        r.set(11f, 26.5f, 15f, 29.3f); c.drawOval(r, p)
        r.set(16f, 26.5f, 20f, 29.3f); c.drawOval(r, p)
        // Kopf
        c.save(); c.translate(0f, bob); c.rotate(bob * 3f, 13f, 11f)
        p.color = fur
        path.reset(); path.moveTo(7.6f, 8.5f); path.lineTo(8.2f, 2.4f); path.lineTo(12f, 5.6f); path.close()
        path.moveTo(14f, 5.6f); path.lineTo(17.8f, 2.4f); path.lineTo(18.4f, 8.5f); path.close()
        c.drawPath(path, p)
        r.set(7f, 5f, 19f, 16.5f); c.drawOval(r, p)
        p.color = 0xFFFF8FA3.toInt()
        path.reset(); path.moveTo(8.9f, 7.2f); path.lineTo(9.2f, 4.3f); path.lineTo(11f, 5.9f); path.close()
        path.moveTo(15f, 5.9f); path.lineTo(16.8f, 4.3f); path.lineTo(17.1f, 7.2f); path.close()
        c.drawPath(path, p)
        if (look.mark != 0) {
            p.color = Colors.alpha(look.mark, .85f)
            r.set(12.2f, 5.4f, 13.8f, 8.4f); c.drawOval(r, p)
            r.set(10f, 6f, 11.2f, 8.2f); c.drawOval(r, p)
            r.set(14.8f, 6f, 16f, 8.2f); c.drawOval(r, p)
        }
        // Augen
        val dark = Colors.mix(fur, Color.BLACK, .75f)
        if (blink || petting) {
            p.style = Paint.Style.STROKE; p.strokeWidth = .9f; p.color = dark
            if (petting) {
                // glückliche Augen ^ ^
                path.reset(); path.moveTo(9.6f, 11.6f); path.lineTo(10.8f, 10.3f); path.lineTo(12f, 11.6f)
                path.moveTo(14f, 11.6f); path.lineTo(15.2f, 10.3f); path.lineTo(16.4f, 11.6f)
                c.drawPath(path, p)
            } else { c.drawLine(9.7f, 11.2f, 11.9f, 11.2f, p); c.drawLine(14.1f, 11.2f, 16.3f, 11.2f, p) }
            p.style = Paint.Style.FILL
        } else {
            p.color = look.eyes
            r.set(9.6f, 9.6f, 12f, 12.6f); c.drawOval(r, p)
            r.set(14f, 9.6f, 16.4f, 12.6f); c.drawOval(r, p)
            p.color = Color.BLACK
            val gaze = if (faceLeft) -.25f else .25f
            r.set(10.5f + gaze, 9.9f, 11.1f + gaze, 12.3f); c.drawOval(r, p)
            r.set(14.9f + gaze, 9.9f, 15.5f + gaze, 12.3f); c.drawOval(r, p)
        }
        // Nase und Mund
        p.color = 0xFFFF8FA3.toInt()
        path.reset(); path.moveTo(12.3f, 13f); path.lineTo(13.7f, 13f); path.lineTo(13f, 13.8f); path.close(); c.drawPath(path, p)
        p.style = Paint.Style.STROKE; p.strokeWidth = .6f; p.color = dark
        path.reset(); path.moveTo(13f, 13.8f); path.quadTo(12.4f, 14.7f, 11.7f, 14.3f); path.moveTo(13f, 13.8f); path.quadTo(13.6f, 14.7f, 14.3f, 14.3f)
        c.drawPath(path, p)
        p.style = Paint.Style.FILL
        c.restore()
        // Herz beim Streicheln
        if (petting) {
            val k = 1f - (petUntil - SystemClock.uptimeMillis()) / 1600f
            Glyph.HEART.draw(c, 21f, 6f - k * 6f, 6f, Colors.alpha(Colors.PINK, (1f - k).coerceIn(0f, 1f)))
        }
        // Note bei Musik
        if (Media.playing) {
            val k = (t % 2.4f) / 2.4f
            Glyph.MUSIC.draw(c, 22f + k * 3f, 7f - k * 6f, 5f, Colors.alpha(Media.accent, (1f - k) * .9f), 1.4f)
        }
    }

    private fun drawSleeping(c: Canvas, t: Float) {
        val fur = look.fur
        val breath = sin(t * 1.6f) * .35f
        p.style = Paint.Style.FILL; p.color = fur
        // eingerollter Körper
        r.set(6f, 18.5f - breath, 26f, 29f); c.drawOval(r, p)
        if (look.mark != 0) { p.color = Colors.alpha(look.mark, .8f); r.set(14f, 20f - breath, 20f, 22f - breath); c.drawOval(r, p) }
        // Schwanz um den Körper
        p.style = Paint.Style.STROKE; p.strokeWidth = 2.4f; p.strokeCap = Paint.Cap.ROUND; p.color = Colors.mix(fur, Color.BLACK, .08f)
        path.reset(); path.moveTo(25f, 25f); path.cubicTo(26f, 30f, 12f, 30.5f, 8f, 28f)
        c.drawPath(path, p)
        p.style = Paint.Style.FILL; p.color = fur
        // Kopf vorne auf den Pfoten
        path.reset(); path.moveTo(5.2f, 18.5f); path.lineTo(5.8f, 14.2f); path.lineTo(8.6f, 16.4f); path.close()
        path.moveTo(10.6f, 16.2f); path.lineTo(13.4f, 14f); path.lineTo(13.8f, 18.3f); path.close()
        c.drawPath(path, p)
        r.set(4.5f, 15.5f, 14.5f, 25f); c.drawOval(r, p)
        val dark = Colors.mix(fur, Color.BLACK, .75f)
        p.style = Paint.Style.STROKE; p.strokeWidth = .8f; p.color = dark
        path.reset(); path.moveTo(6.4f, 20f); path.quadTo(7.3f, 20.9f, 8.2f, 20f); path.moveTo(10.2f, 20f); path.quadTo(11.1f, 20.9f, 12f, 20f)
        c.drawPath(path, p)
        p.style = Paint.Style.FILL
        // „z“ steigt auf
        val k = (t % 3f) / 3f
        p.color = Colors.alpha(Color.WHITE, (1f - k) * .8f); p.textSize = 5f + k * 2f; p.typeface = Ui.medium
        c.drawText("z", 15f + k * 4f, 13f - k * 8f, p)
    }
}
