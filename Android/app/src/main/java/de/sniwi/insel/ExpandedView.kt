package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Paint
import android.view.Choreographer
import android.view.MotionEvent
import android.view.VelocityTracker
import android.view.View
import android.view.ViewConfiguration
import android.view.ViewGroup
import android.widget.FrameLayout
import android.widget.LinearLayout
import kotlin.math.abs
import kotlin.math.roundToInt

/** Eine Seite der großen Island. */
abstract class Page(c: Context) : FrameLayout(c) {
    abstract val glyph: Glyph
    abstract val color: Int
    abstract val label: String
    open fun onChange(ch: Change) {}
    open fun onShow() {}
    protected fun dp(v: Float) = Ui.dp(context, v)
}

/** Große Island: Symbolleiste oben, darunter die wischbaren Seiten. */
@SuppressLint("ViewConstructor")
class ExpandedView(c: Context, val island: IslandView) : LinearLayout(c) {
    private val tabs = TabBar(c)
    private val pager = Pager(c)
    private var pages: List<Pair<String, Page>> = emptyList()
    private var builtFor = ""

    init {
        orientation = VERTICAL
        addView(tabs, Ui.lp(Ui.MATCH, Ui.dp(c, 46f).toInt()))
        addView(pager, Ui.lp(Ui.MATCH, 0, 1f))
        build()
    }

    private fun build() {
        // Sprachkanal: eigene Seite ganz vorn, nur solange einer läuft
        val ids = (if (Hub.voice != null) listOf("voice") else emptyList()) + Prefs.pages
        val key = ids.joinToString(",") + "|" + Ui.k
        if (key == builtFor) return
        val currentId = pages.getOrNull(pager.current)?.first
        builtFor = key
        pager.removeAllViews()
        pages = ids.mapNotNull { id -> create(id)?.let { id to it } }
        if (pages.isEmpty()) pages = listOf("home" to HomePage(context, this))
        pages.forEach { pager.addView(it.second) }
        val keep = pages.indexOfFirst { it.first == currentId }.coerceAtLeast(0)
        pager.go(keep, false)
        tabs.invalidate()
    }

    private fun create(id: String): Page? = when (id) {
        "home" -> HomePage(context, this)
        "player" -> PlayerPage(context)
        "weather" -> WeatherPage(context)
        "calendar" -> CalendarPage(context)
        "timer" -> TimerPage(context)
        "todo" -> TodoPage(context)
        "notes" -> NotesPage(context)
        "inbox" -> InboxPage(context)
        "countdown" -> CountdownPage(context)
        "voice" -> VoicePage(context)
        else -> null
    }

    fun show(id: String, animate: Boolean = true) {
        build()
        val i = pages.indexOfFirst { it.first == id }.takeIf { it >= 0 } ?: 0
        pager.go(i, animate)
    }

    fun onOpen() {
        build()
        Weather.refresh()
        CalendarRepo.refresh()
        pages.getOrNull(pager.current)?.second?.onShow()
    }

    fun onChange(ch: Change) {
        if (ch == Change.SETTINGS || ch == Change.VOICE) build()
        pages.forEach { it.second.onChange(ch) }
    }

    private fun onPageSelected(i: Int) {
        pages.getOrNull(i)?.second?.onShow()
        // Tastatur schließen, wenn man die Seite wechselt
        findFocus()?.let { f ->
            context.getSystemService(android.view.inputmethod.InputMethodManager::class.java)?.hideSoftInputFromWindow(f.windowToken, 0)
            f.clearFocus()
        }
    }

    // ---------------- Symbolleiste ----------------

    private inner class TabBar(c: Context) : View(c) {
        private val p = Paint(Paint.ANTI_ALIAS_FLAG)
        private val step get() = Ui.dp(context, 42f)

        private fun x0() = width / 2f - (pages.size - 1) * step / 2f

        override fun onDraw(c: Canvas) {
            val cy = height / 2f + Ui.dp(context, 4f)
            val pos = pager.position
            // Markierung gleitet mit dem Wischen mit
            val hx = x0() + pos * step
            p.color = Colors.FILL2
            c.drawCircle(hx, cy, Ui.dp(context, 17f), p)
            pages.forEachIndexed { i, (_, page) ->
                val d = abs(pos - i).coerceAtMost(1f)
                val col = Colors.mix(page.color, Colors.alpha(page.color, .55f), d)
                page.glyph.draw(c, x0() + i * step, cy, Ui.dp(context, 19f), col, 1.8f)
            }
            Glyph.GEAR.draw(c, width - Ui.dp(context, 34f), cy, Ui.dp(context, 18f), Colors.TEXT3, 1.6f)
        }

        @SuppressLint("ClickableViewAccessibility")
        override fun onTouchEvent(e: MotionEvent): Boolean {
            if (e.actionMasked == MotionEvent.ACTION_UP) {
                if (e.x > width - Ui.dp(context, 56f)) { Hub.vibrate(); island.openSettings(); return true }
                val i = ((e.x - x0()) / step).roundToInt()
                if (i in pages.indices && abs(e.x - (x0() + i * step)) < step / 2) { Hub.vibrate(); pager.go(i, true) }
            }
            return true
        }
    }

    // ---------------- Seiten mit Wischen ----------------

    private inner class Pager(c: Context) : ViewGroup(c) {
        var current = 0
        private val offset = Spring(0f, .38f, .88f)
        val position get() = if (width == 0) current.toFloat() else offset.value / width
        private val slop = ViewConfiguration.get(c).scaledTouchSlop
        private var downX = 0f; private var downY = 0f; private var dragStart = 0f
        private var dragging = false
        private var vt: VelocityTracker? = null

        init { clipChildren = true }

        override fun onMeasure(wms: Int, hms: Int) {
            val w = MeasureSpec.getSize(wms); val h = MeasureSpec.getSize(hms)
            setMeasuredDimension(w, h)
            for (i in 0 until childCount) getChildAt(i).measure(MeasureSpec.makeMeasureSpec(w, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h, MeasureSpec.EXACTLY))
        }

        override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
            val w = r - l
            if (changed) offset.snap(current * w.toFloat())
            for (i in 0 until childCount) getChildAt(i).layout(i * w, 0, i * w + w, b - t)
            scrollTo(offset.value.toInt(), 0)
        }

        fun go(i: Int, animate: Boolean) {
            val idx = i.coerceIn(0, (childCount - 1).coerceAtLeast(0))
            val changed = idx != current
            current = idx
            offset.scale = width.toFloat().coerceAtLeast(1f)
            offset.target = idx * width.toFloat()
            if (!animate || width == 0) { offset.snap(offset.target); apply() } else kick()
            if (changed) onPageSelected(idx)
        }

        private fun apply() {
            scrollTo(offset.value.toInt(), 0)
            // Nachbarseiten blenden beim Wischen leicht aus
            for (i in 0 until childCount) {
                val d = abs(position - i).coerceAtMost(1f)
                getChildAt(i).alpha = 1f - d * .7f
            }
            tabs.invalidate()
        }

        private var running = false
        private var last = 0L
        private val frame = object : Choreographer.FrameCallback {
            override fun doFrame(t: Long) {
                val dt = if (last == 0L) 1 / 60f else ((t - last) / 1e9f).coerceIn(.001f, .05f)
                last = t
                offset.step(dt); apply()
                if (offset.atRest || dragging) { running = false; last = 0 } else Choreographer.getInstance().postFrameCallback(this)
            }
        }
        private fun kick() { if (!running) { running = true; last = 0; Choreographer.getInstance().postFrameCallback(frame) } }

        override fun onInterceptTouchEvent(e: MotionEvent): Boolean {
            when (e.actionMasked) {
                MotionEvent.ACTION_DOWN -> {
                    downX = e.x; downY = e.y; dragging = false
                    vt?.recycle(); vt = VelocityTracker.obtain(); vt?.addMovement(e)
                    if (!offset.atRest) { dragging = true; dragStart = offset.value }
                }
                MotionEvent.ACTION_MOVE -> {
                    vt?.addMovement(e)
                    val dx = e.x - downX; val dy = e.y - downY
                    if (abs(dx) > slop && abs(dx) > abs(dy) * 1.2f) {
                        dragging = true; dragStart = offset.value; downX = e.x
                        parent.requestDisallowInterceptTouchEvent(true)
                    }
                }
            }
            return dragging
        }

        @SuppressLint("ClickableViewAccessibility")
        override fun onTouchEvent(e: MotionEvent): Boolean {
            vt?.addMovement(e)
            when (e.actionMasked) {
                MotionEvent.ACTION_DOWN -> return true
                MotionEvent.ACTION_MOVE -> {
                    if (!dragging) return true
                    var o = dragStart - (e.x - downX)
                    val max = (childCount - 1) * width.toFloat()
                    // Gummiband am Rand
                    if (o < 0) o *= .35f else if (o > max) o = max + (o - max) * .35f
                    offset.snap(o); apply()
                }
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> {
                    if (!dragging) return true
                    dragging = false
                    vt?.computeCurrentVelocity(1000)
                    val v = vt?.xVelocity ?: 0f
                    var target = (offset.value / width).roundToInt()
                    if (abs(v) > Ui.dpRaw(context, 400f)) target = if (v < 0) kotlin.math.ceil(offset.value / width).toInt() else kotlin.math.floor(offset.value / width).toInt()
                    offset.velocity = -v
                    go(target, true)
                    vt?.recycle(); vt = null
                }
            }
            return true
        }
    }
}
