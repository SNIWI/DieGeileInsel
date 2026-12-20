package de.sniwi.insel

import android.graphics.Canvas
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RectF

/**
 * Symbole als Linienzeichnungen auf einem 24er-Raster (wie Fluent/SF Symbols).
 * draw() skaliert auf die gewünschte Größe um den Mittelpunkt.
 */
enum class Glyph {
    HOME, MUSIC, WEATHER, CALENDAR, TIMER, CHECK, NOTE, BELL, PLAY, PAUSE, NEXT, PREV, BOLT, BLUETOOTH,
    HEADPHONES, GEAR, PLUS, MINUS, CLOSE, REPLY, SEND, DOWNLOAD, SUN, CLOUD, RAIN, SNOW, STORM, FOG, MOON, BATTERY, INFO, TRASH, STOP, RESET,
    QUOTE, EXPAND, COUNTDOWN, DISCORD, HANGUP, MIC, HEART, PALETTE, CAT;

    fun draw(c: Canvas, cx: Float, cy: Float, size: Float, color: Int, stroke: Float = 1.8f) {
        val p = paint
        p.color = color
        p.style = Paint.Style.STROKE
        p.strokeWidth = stroke
        p.strokeCap = Paint.Cap.ROUND
        p.strokeJoin = Paint.Join.ROUND
        c.save()
        c.translate(cx - size / 2, cy - size / 2)
        c.scale(size / 24f, size / 24f)
        when (this) {
            HOME -> { path { moveTo(4f, 10.5f); lineTo(12f, 4f); lineTo(20f, 10.5f); moveTo(6f, 9f); lineTo(6f, 20f); lineTo(18f, 20f); lineTo(18f, 9f); moveTo(10f, 20f); lineTo(10f, 14f); lineTo(14f, 14f); lineTo(14f, 20f) }.let { c.drawPath(it, p) } }
            MUSIC -> { c.drawPath(path { moveTo(9f, 18f); lineTo(9f, 5.5f); lineTo(19f, 3.5f); lineTo(19f, 16f); moveTo(9f, 9f); lineTo(19f, 7f) }, p); c.drawCircle(6.5f, 18f, 2.5f, p); c.drawCircle(16.5f, 16f, 2.5f, p) }
            WEATHER -> { c.drawCircle(9f, 9f, 3.2f, p); c.drawPath(path { moveTo(9f, 2.5f); lineTo(9f, 3.5f); moveTo(2.5f, 9f); lineTo(3.5f, 9f); moveTo(4.4f, 4.4f); lineTo(5.1f, 5.1f); moveTo(13.6f, 4.4f); lineTo(12.9f, 5.1f) }, p); cloud(c, p, 4f, 10f) }
            CALENDAR -> { c.drawRoundRect(RectF(4f, 5.5f, 20f, 20f), 3f, 3f, p); c.drawPath(path { moveTo(4f, 10f); lineTo(20f, 10f); moveTo(8.5f, 3.5f); lineTo(8.5f, 7f); moveTo(15.5f, 3.5f); lineTo(15.5f, 7f) }, p); fill(p) { c.drawCircle(8.5f, 14f, 1.1f, p); c.drawCircle(12f, 14f, 1.1f, p); c.drawCircle(15.5f, 14f, 1.1f, p); c.drawCircle(8.5f, 17f, 1.1f, p) } }
            TIMER -> { c.drawCircle(12f, 13.5f, 7.5f, p); c.drawPath(path { moveTo(12f, 13.5f); lineTo(12f, 9.5f); moveTo(10f, 3f); lineTo(14f, 3f); moveTo(18.5f, 6.5f); lineTo(19.8f, 5.2f) }, p) }
            CHECK -> { c.drawRoundRect(RectF(4f, 4f, 20f, 20f), 4f, 4f, p); c.drawPath(path { moveTo(8f, 12.3f); lineTo(11f, 15.2f); lineTo(16.5f, 9f) }, p) }
            NOTE -> { c.drawRoundRect(RectF(5f, 3.5f, 19f, 20.5f), 3f, 3f, p); c.drawPath(path { moveTo(8.5f, 8.5f); lineTo(15.5f, 8.5f); moveTo(8.5f, 12f); lineTo(15.5f, 12f); moveTo(8.5f, 15.5f); lineTo(12.5f, 15.5f) }, p) }
            BELL -> { c.drawPath(path { moveTo(6f, 16.5f); lineTo(6f, 10.5f); cubicTo(6f, 7f, 8.7f, 4.5f, 12f, 4.5f); cubicTo(15.3f, 4.5f, 18f, 7f, 18f, 10.5f); lineTo(18f, 16.5f); lineTo(19.5f, 18f); lineTo(4.5f, 18f); close(); moveTo(10f, 20.5f); lineTo(14f, 20.5f) }, p) }
            PLAY -> fill(p) { c.drawPath(path { moveTo(7.5f, 4.8f); cubicTo(7.5f, 4f, 8.3f, 3.6f, 9f, 4f); lineTo(19.2f, 11.1f); cubicTo(19.8f, 11.5f, 19.8f, 12.5f, 19.2f, 12.9f); lineTo(9f, 20f); cubicTo(8.3f, 20.4f, 7.5f, 20f, 7.5f, 19.2f); close() }, p) }
            PAUSE -> fill(p) { c.drawRoundRect(RectF(6f, 4.5f, 10f, 19.5f), 1.5f, 1.5f, p); c.drawRoundRect(RectF(14f, 4.5f, 18f, 19.5f), 1.5f, 1.5f, p) }
            NEXT -> fill(p) { c.drawPath(path { moveTo(3f, 6.5f); lineTo(11.5f, 12f); lineTo(3f, 17.5f); close(); moveTo(12f, 6.5f); lineTo(20.5f, 12f); lineTo(12f, 17.5f); close() }, p) }
            PREV -> fill(p) { c.drawPath(path { moveTo(21f, 6.5f); lineTo(12.5f, 12f); lineTo(21f, 17.5f); close(); moveTo(12f, 6.5f); lineTo(3.5f, 12f); lineTo(12f, 17.5f); close() }, p) }
            BOLT -> fill(p) { c.drawPath(path { moveTo(13.5f, 2.5f); lineTo(5f, 13.5f); lineTo(11f, 13.5f); lineTo(10f, 21.5f); lineTo(19f, 10f); lineTo(13f, 10f); close() }, p) }
            BLUETOOTH -> c.drawPath(path { moveTo(7f, 7.5f); lineTo(17f, 16.5f); lineTo(12f, 21f); lineTo(12f, 3f); lineTo(17f, 7.5f); lineTo(7f, 16.5f) }, p)
            HEADPHONES -> { c.drawPath(path { moveTo(4.5f, 15f); lineTo(4.5f, 12f); cubicTo(4.5f, 7.6f, 7.9f, 4.5f, 12f, 4.5f); cubicTo(16.1f, 4.5f, 19.5f, 7.6f, 19.5f, 12f); lineTo(19.5f, 15f) }, p); fill(p) { c.drawRoundRect(RectF(3.5f, 13f, 8f, 20f), 2f, 2f, p); c.drawRoundRect(RectF(16f, 13f, 20.5f, 20f), 2f, 2f, p) } }
            GEAR -> { c.drawCircle(12f, 12f, 3f, p); for (i in 0 until 8) { c.save(); c.rotate(i * 45f, 12f, 12f); c.drawLine(12f, 3.5f, 12f, 6f, p); c.restore() }; c.drawCircle(12f, 12f, 6.5f, p) }
            PLUS -> c.drawPath(path { moveTo(12f, 5f); lineTo(12f, 19f); moveTo(5f, 12f); lineTo(19f, 12f) }, p)
            MINUS -> c.drawLine(5f, 12f, 19f, 12f, p)
            CLOSE -> c.drawPath(path { moveTo(6.5f, 6.5f); lineTo(17.5f, 17.5f); moveTo(17.5f, 6.5f); lineTo(6.5f, 17.5f) }, p)
            REPLY -> c.drawPath(path { moveTo(10f, 5.5f); lineTo(3.5f, 11.5f); lineTo(10f, 17.5f); moveTo(3.5f, 11.5f); lineTo(13f, 11.5f); cubicTo(17.5f, 11.5f, 20.5f, 14f, 20.5f, 19f) }, p)
            SEND -> c.drawPath(path { moveTo(12f, 19.5f); lineTo(12f, 5f); moveTo(6f, 11f); lineTo(12f, 5f); lineTo(18f, 11f) }, p)
            DOWNLOAD -> c.drawPath(path { moveTo(12f, 4f); lineTo(12f, 15f); moveTo(7f, 10.5f); lineTo(12f, 15.5f); lineTo(17f, 10.5f); moveTo(5f, 19.5f); lineTo(19f, 19.5f) }, p)
            SUN -> { c.drawCircle(12f, 12f, 4f, p); for (i in 0 until 8) { c.save(); c.rotate(i * 45f, 12f, 12f); c.drawLine(12f, 2.5f, 12f, 4.5f, p); c.restore() } }
            CLOUD -> cloud(c, p, 0f, 2f)
            RAIN -> { cloud(c, p, 0f, -1f); c.drawPath(path { moveTo(8f, 18f); lineTo(7f, 21f); moveTo(12f, 18f); lineTo(11f, 21f); moveTo(16f, 18f); lineTo(15f, 21f) }, p) }
            SNOW -> { cloud(c, p, 0f, -1f); fill(p) { c.drawCircle(8f, 19.5f, 1.1f, p); c.drawCircle(12f, 21f, 1.1f, p); c.drawCircle(16f, 19.5f, 1.1f, p) } }
            STORM -> { cloud(c, p, 0f, -1f); c.drawPath(path { moveTo(12.5f, 16.5f); lineTo(10.5f, 19.5f); lineTo(13.5f, 19.5f); lineTo(11.5f, 22.5f) }, p) }
            FOG -> c.drawPath(path { moveTo(4f, 9f); lineTo(20f, 9f); moveTo(6f, 13f); lineTo(18f, 13f); moveTo(4f, 17f); lineTo(20f, 17f) }, p)
            MOON -> c.drawPath(path { moveTo(19f, 14.5f); cubicTo(15f, 16.5f, 8.5f, 13.5f, 9.5f, 5f); cubicTo(5.5f, 6.5f, 3.8f, 11f, 5.5f, 15f); cubicTo(7.5f, 19.5f, 15f, 20.5f, 19f, 14.5f); close() }, p)
            BATTERY -> { c.drawRoundRect(RectF(2.5f, 7f, 19.5f, 17f), 3f, 3f, p); c.drawLine(21.5f, 10.5f, 21.5f, 13.5f, p) }
            INFO -> { c.drawCircle(12f, 12f, 8.5f, p); c.drawLine(12f, 11f, 12f, 16.5f, p); fill(p) { c.drawCircle(12f, 7.8f, 1.2f, p) } }
            TRASH -> c.drawPath(path { moveTo(4.5f, 6.5f); lineTo(19.5f, 6.5f); moveTo(9.5f, 6.5f); lineTo(9.5f, 4f); lineTo(14.5f, 4f); lineTo(14.5f, 6.5f); moveTo(6.5f, 6.5f); lineTo(7.5f, 20f); lineTo(16.5f, 20f); lineTo(17.5f, 6.5f) }, p)
            STOP -> fill(p) { c.drawRoundRect(RectF(6f, 6f, 18f, 18f), 2.5f, 2.5f, p) }
            RESET -> { c.drawArc(RectF(4.5f, 4.5f, 19.5f, 19.5f), -60f, 300f, false, p); c.drawPath(path { moveTo(15.5f, 3.5f); lineTo(16.3f, 6f); lineTo(13.6f, 7.2f) }, p) }
            QUOTE -> { c.drawRoundRect(RectF(3.5f, 4.5f, 20.5f, 16.5f), 4f, 4f, p); c.drawPath(path { moveTo(8f, 16.5f); lineTo(7f, 20.5f); lineTo(12f, 16.5f); moveTo(7.5f, 9f); lineTo(16.5f, 9f); moveTo(7.5f, 12.5f); lineTo(13.5f, 12.5f) }, p) }
            EXPAND -> c.drawPath(path { moveTo(14f, 4f); lineTo(20f, 4f); lineTo(20f, 10f); moveTo(20f, 4f); lineTo(13.5f, 10.5f); moveTo(10f, 20f); lineTo(4f, 20f); lineTo(4f, 14f); moveTo(4f, 20f); lineTo(10.5f, 13.5f) }, p)
            COUNTDOWN -> c.drawPath(path {
                moveTo(6f, 3.5f); lineTo(18f, 3.5f); moveTo(6f, 20.5f); lineTo(18f, 20.5f)
                moveTo(7.5f, 3.5f); cubicTo(7.5f, 9f, 12f, 10f, 12f, 12f); cubicTo(12f, 14f, 7.5f, 15f, 7.5f, 20.5f)
                moveTo(16.5f, 3.5f); cubicTo(16.5f, 9f, 12f, 10f, 12f, 12f); cubicTo(12f, 14f, 16.5f, 15f, 16.5f, 20.5f)
            }, p)
            DISCORD -> fill(p) {
                val d = path {
                    moveTo(5f, 6f); cubicTo(7.5f, 4.6f, 9.5f, 4.4f, 10f, 4.6f); lineTo(10.6f, 5.8f); cubicTo(11.5f, 5.6f, 12.5f, 5.6f, 13.4f, 5.8f)
                    lineTo(14f, 4.6f); cubicTo(14.5f, 4.4f, 16.5f, 4.6f, 19f, 6f); cubicTo(21f, 9f, 21.6f, 12.5f, 21.3f, 16.4f)
                    cubicTo(19.6f, 17.7f, 17.9f, 18.4f, 16.3f, 18.8f); lineTo(15.2f, 17f); cubicTo(16f, 16.7f, 16.6f, 16.4f, 17.2f, 16f)
                    cubicTo(13.8f, 17.6f, 10.2f, 17.6f, 6.8f, 16f); cubicTo(7.4f, 16.4f, 8f, 16.7f, 8.8f, 17f); lineTo(7.7f, 18.8f)
                    cubicTo(6.1f, 18.4f, 4.4f, 17.7f, 2.7f, 16.4f); cubicTo(2.4f, 12.5f, 3f, 9f, 5f, 6f); close()
                    addOval(RectF(7f, 10.4f, 10.2f, 14f), Path.Direction.CW)
                    addOval(RectF(13.8f, 10.4f, 17f, 14f), Path.Direction.CW)
                    fillType = Path.FillType.EVEN_ODD
                }
                c.drawPath(d, p)
            }
            HANGUP -> fill(p) { c.drawPath(path { moveTo(3f, 13.5f); cubicTo(7.5f, 9f, 16.5f, 9f, 21f, 13.5f); lineTo(19.2f, 16.2f); lineTo(15.8f, 14.8f); lineTo(15.5f, 12.6f); cubicTo(13.2f, 11.9f, 10.8f, 11.9f, 8.5f, 12.6f); lineTo(8.2f, 14.8f); lineTo(4.8f, 16.2f); close() }, p) }
            MIC -> { c.drawRoundRect(RectF(9f, 3f, 15f, 14f), 3f, 3f, p); c.drawPath(path { moveTo(6f, 11f); cubicTo(6f, 18f, 18f, 18f, 18f, 11f); moveTo(12f, 17f); lineTo(12f, 21f) }, p) }
            HEART -> fill(p) { c.drawPath(path { moveTo(12f, 20f); cubicTo(5f, 15.5f, 3f, 12f, 3f, 9f); cubicTo(3f, 6.2f, 5.2f, 4.5f, 7.5f, 4.5f); cubicTo(9.5f, 4.5f, 11f, 5.6f, 12f, 7.2f); cubicTo(13f, 5.6f, 14.5f, 4.5f, 16.5f, 4.5f); cubicTo(18.8f, 4.5f, 21f, 6.2f, 21f, 9f); cubicTo(21f, 12f, 19f, 15.5f, 12f, 20f); close() }, p) }
            PALETTE -> { c.drawCircle(12f, 12f, 8.5f, p); fill(p) { c.drawCircle(8.5f, 10f, 1.4f, p); c.drawCircle(12f, 7.6f, 1.4f, p); c.drawCircle(15.5f, 10f, 1.4f, p) }; c.drawCircle(14.5f, 15f, 2f, p) }
            CAT -> { c.drawPath(path { moveTo(5f, 9f); lineTo(6f, 4f); lineTo(9.5f, 7f); cubicTo(11f, 6.6f, 13f, 6.6f, 14.5f, 7f); lineTo(18f, 4f); lineTo(19f, 9f); cubicTo(20f, 15f, 16.5f, 19f, 12f, 19f); cubicTo(7.5f, 19f, 4f, 15f, 5f, 9f); close() }, p); fill(p) { c.drawCircle(9.5f, 12f, 1.1f, p); c.drawCircle(14.5f, 12f, 1.1f, p) } }
        }
        c.restore()
    }

    companion object {
        private val paint = Paint(Paint.ANTI_ALIAS_FLAG)
        private inline fun path(b: Path.() -> Unit) = Path().apply(b)
        private inline fun fill(p: Paint, b: () -> Unit) {
            p.style = Paint.Style.FILL; b(); p.style = Paint.Style.STROKE
        }
        private fun cloud(c: Canvas, p: Paint, dx: Float, dy: Float) {
            c.drawPath(path {
                moveTo(7f + dx, 18f + dy)
                cubicTo(4.2f + dx, 18f + dy, 3f + dx, 15.8f + dy, 3.5f + dx, 13.8f + dy)
                cubicTo(4f + dx, 12f + dy, 5.6f + dx, 11.2f + dy, 7f + dx, 11.4f + dy)
                cubicTo(7.6f + dx, 8.4f + dy, 10f + dx, 7f + dy, 12.4f + dx, 7f + dy)
                cubicTo(15.6f + dx, 7f + dy, 17.6f + dx, 9.4f + dy, 17.6f + dx, 12f + dy)
                cubicTo(19.6f + dx, 12f + dy, 21f + dx, 13.6f + dy, 21f + dx, 15.2f + dy)
                cubicTo(21f + dx, 16.8f + dy, 19.8f + dx, 18f + dy, 18f + dx, 18f + dy)
                close()
            }, p)
        }
    }
}
