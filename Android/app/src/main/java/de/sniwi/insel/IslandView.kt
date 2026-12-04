package de.sniwi.insel

import android.annotation.SuppressLint
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RectF
import android.os.Build
import android.view.Choreographer
import android.view.GestureDetector
import android.view.KeyEvent
import android.view.MotionEvent
import android.view.View
import android.view.ViewConfiguration
import android.widget.FrameLayout
import kotlin.math.abs
import kotlin.math.max

/**
 * Die Insel: schwarze Pille, die mit Federn zwischen den Zuständen wechselt.
 *  IDLE     – kleine Pille ohne Inhalt
 *  LIVE     – breite Pille mit Live-Aktivität (Musik, Timer, Fortschritt)
 *  BANNER   – aufgeklappter Hinweis (Mitteilung, Ladekabel, Gerät, Timer abgelaufen)
 *  EXPANDED – große Island mit Seiten
 */
@SuppressLint("ViewConstructor")
class IslandView(c: Context, private val host: Host) : FrameLayout(c) {

    interface Host {
        fun windowSize(w: Int, h: Int)
        fun setFocusable(focusable: Boolean)
        fun setTouchable(touchable: Boolean)
        fun openSettings()
    }

    enum class Mode { IDLE, LIVE, BANNER, EXPANDED }

    var mode = Mode.IDLE
        private set
    private var wantExpanded = false

    val compact = CompactView(c)
    val banner = BannerView(c, this)
    val expanded = ExpandedView(c, this)

    private val sw = Spring(0f, .42f, .80f)
    private val sh = Spring(0f, .42f, .80f)
    private val sr = Spring(0f, .42f, .86f)
    private val aCompact = Spring(1f, .30f, 1f)
    private val aBanner = Spring(0f, .30f, 1f)
    private val aExpanded = Spring(0f, .34f, 1f)
    private val presence = Spring(1f, .38f, .9f)
    private val glowA = Spring(0f, .6f, 1f)
    private val springs = listOf(sw, sh, sr, aCompact, aBanner, aExpanded, presence, glowA)

    private fun dp(v: Float) = Ui.dp(context, v)
    private val margin get() = Ui.dpRaw(context, 22f)

    private val bgPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.BLACK }
    private val glowPaint = Paint(Paint.ANTI_ALIAS_FLAG)
    private val rect = RectF()
    private val clip = Path()

    init {
        setWillNotDraw(false)
        clipChildren = false
        addView(compact); addView(banner); addView(expanded)
        banner.visibility = INVISIBLE; expanded.visibility = INVISIBLE
        isFocusableInTouchMode = true
        val t = target(Mode.IDLE)
        sw.snap(t[0]); sh.snap(t[1]); sr.snap(t[2])
        listOf(sw, sh, sr).forEach { it.scale = dp(100f) }
    }

    // ---------------- Größen ----------------

    private val screenW get() = resources.displayMetrics.widthPixels.toFloat()

    val expandedW get() = (screenW * Prefs.expandedWidth / 100f).coerceIn(dp(560f).coerceAtMost(screenW - dp(16f)), screenW - dp(16f))
    val expandedH get() = dp(318f)

    private fun bannerSize(): Pair<Float, Float> {
        val maxW = screenW - dp(24f)
        return when (val a = Hub.alert) {
            is Alert.Note -> Pair(dp(520f).coerceAtMost(maxW), if (banner.replying) dp(150f) else dp(86f))
            is Alert.TimerDone -> Pair(dp(420f).coerceAtMost(maxW), dp(76f))
            is Alert.Info -> Pair(dp(420f).coerceAtMost(maxW), dp(76f))
            else -> { a; Pair(dp(360f).coerceAtMost(maxW), dp(60f)) }
        }
    }

    /** Breite, Höhe, Radius für einen Zustand */
    private fun target(m: Mode): FloatArray = when (m) {
        Mode.IDLE -> floatArrayOf(dp(124f), dp(34f), dp(17f))
        Mode.LIVE -> floatArrayOf(compact.preferredWidth(), dp(34f), dp(17f))
        Mode.BANNER -> bannerSize().let { floatArrayOf(it.first, it.second, dp(if (it.second > dp(70f)) 34f else 30f)) }
        Mode.EXPANDED -> floatArrayOf(expandedW, expandedH, dp(40f))
    }

    // ---------------- Zustand ----------------

    /** Aus dem Zustand des Hubs neu bestimmen. */
    fun update(animate: Boolean = true) {
        Ui.k = Prefs.scale / 100f
        compact.refresh()
        val newMode = when {
            wantExpanded -> Mode.EXPANDED
            Hub.alert != null -> Mode.BANNER
            compact.kind != CompactView.Kind.NONE -> Mode.LIVE
            else -> Mode.IDLE
        }
        val old = mode
        mode = newMode
        if (newMode == Mode.BANNER) Hub.alert?.let { banner.bind(it) }
        if (newMode != Mode.BANNER && banner.replying) banner.stopReply()

        val t = target(newMode)
        sw.target = t[0]; sh.target = t[1]; sr.target = t[2]
        aCompact.target = if (newMode == Mode.IDLE || newMode == Mode.LIVE) 1f else 0f
        aBanner.target = if (newMode == Mode.BANNER) 1f else 0f
        aExpanded.target = if (newMode == Mode.EXPANDED) 1f else 0f
        val idleHidden = newMode == Mode.IDLE && !Prefs.showIdle
        presence.target = if (Prefs.hidden || idleHidden) 0f else 1f
        glowA.target = if (Prefs.glow && ((newMode == Mode.LIVE && compact.kind == CompactView.Kind.MUSIC && Media.playing) || newMode == Mode.BANNER)) 1f else 0f

        // Federn wie bei Apple: Aufklappen etwas lebhafter, Zuklappen ruhig
        val opening = t[1] > sh.value + 1
        sw.damping = if (opening) .72f else .86f
        sh.damping = if (opening) .74f else .88f
        sw.response = if (opening) .46f else .40f
        sh.response = sw.response

        if (!animate) springs.forEach { it.snap(it.target) }
        host.setFocusable(newMode == Mode.EXPANDED || banner.replying)
        host.setTouchable(presence.target > 0f)
        if (newMode == Mode.EXPANDED && old != Mode.EXPANDED) expanded.onOpen()
        layoutChildrenNow()
        resizeWindow(settled = false)
        kick()
    }

    /** Kleiner Hüpfer, z. B. beim Songwechsel. */
    fun bounce(strength: Float = 1f) {
        if (mode != Mode.LIVE && mode != Mode.IDLE) return
        sw.velocity += dp(260f) * strength
        sh.velocity += dp(60f) * strength
        kick()
    }

    fun expand(page: String? = null) {
        wantExpanded = true
        if (page != null) expanded.show(page, animate = false)
        else expanded.show(defaultPage(), animate = false)
        Hub.vibrate()
        update()
    }

    fun collapse() {
        if (!wantExpanded) return
        wantExpanded = false
        clearFocusDeep()
        update()
    }

    private fun clearFocusDeep() {
        findFocus()?.let { f ->
            val imm = context.getSystemService(android.view.inputmethod.InputMethodManager::class.java)
            imm?.hideSoftInputFromWindow(f.windowToken, 0)
            f.clearFocus()
        }
    }

    private fun defaultPage(): String = when (compact.kind) {
        CompactView.Kind.MUSIC -> "player"
        CompactView.Kind.TIMER -> "timer"
        else -> "home"
    }

    /** Antworten braucht Tastatur: Fenster fokussierbar machen */
    fun onReplyChanged() {
        host.setFocusable(mode == Mode.EXPANDED || banner.replying)
        Hub.holdAlert(banner.replying)
        update()
    }

    // ---------------- Fenster ----------------

    private var lastWin = 0 to 0

    private fun resizeWindow(settled: Boolean) {
        val w: Float; val h: Float
        if (settled) { w = sw.target; h = sh.target }
        else { w = max(sw.value, sw.target); h = max(sh.value, sh.target) }
        // Federn schwingen etwas über: Platz dafür lassen
        var ww = (w * 1.04f + 2 * margin).toInt()
        var wh = (h * 1.04f + 2 * margin).toInt()
        // während der Animation nur wachsen, schrumpfen erst, wenn alles steht
        if (!settled) { ww = max(ww, lastWin.first); wh = max(wh, lastWin.second) }
        if (ww to wh != lastWin) {
            lastWin = ww to wh
            host.windowSize(ww, wh)
        }
    }

    // ---------------- Animation ----------------

    private var running = false
    private var lastFrame = 0L
    private val frame = object : Choreographer.FrameCallback {
        override fun doFrame(t: Long) {
            val dt = if (lastFrame == 0L) 1 / 60f else ((t - lastFrame) / 1e9f).coerceIn(0.001f, 0.05f)
            lastFrame = t
            springs.forEach { it.step(dt) }
            applyAlphas()
            invalidate()
            if (springs.all { it.atRest }) {
                running = false; lastFrame = 0
                resizeWindow(settled = true)
            } else Choreographer.getInstance().postFrameCallback(this)
        }
    }

    private fun kick() {
        if (running) return
        running = true; lastFrame = 0
        Choreographer.getInstance().postFrameCallback(frame)
    }

    private fun applyAlphas() {
        fun set(v: View, a: Float, s0: Float) {
            val av = Ease.clamp(a)
            v.alpha = av
            val s = s0 + (1 - s0) * av
            v.scaleX = s; v.scaleY = s
            v.visibility = if (av < 0.02f) INVISIBLE else VISIBLE
        }
        val p = Ease.clamp(presence.value)
        set(compact, aCompact.value * p, .85f)
        set(banner, aBanner.value * aBanner.value, .9f)
        set(expanded, aExpanded.value * aExpanded.value, .92f)
    }

    // ---------------- Layout und Zeichnen ----------------

    private fun layoutChildrenNow() { requestLayout() }

    override fun onMeasure(wms: Int, hms: Int) {
        super.onMeasure(wms, hms)
        fun m(v: View, w: Float, h: Float) = v.measure(MeasureSpec.makeMeasureSpec(w.toInt(), MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(h.toInt(), MeasureSpec.EXACTLY))
        val live = target(if (compact.kind == CompactView.Kind.NONE) Mode.IDLE else Mode.LIVE)
        m(compact, live[0], live[1])
        val b = bannerSize(); m(banner, b.first, b.second)
        m(expanded, expandedW, expandedH)
    }

    override fun onLayout(changed: Boolean, l: Int, t: Int, r: Int, b: Int) {
        val cx = (r - l) / 2
        val top = margin.toInt()
        for (v in listOf(compact, banner, expanded)) {
            val w = v.measuredWidth
            v.layout(cx - w / 2, top, cx - w / 2 + w, top + v.measuredHeight)
            v.pivotX = w / 2f; v.pivotY = 0f
        }
    }

    override fun dispatchDraw(c: Canvas) {
        val p = Ease.clamp(presence.value)
        if (p <= 0.01f) return
        val w = sw.value * (0.6f + 0.4f * p)
        val h = sh.value * (0.6f + 0.4f * p)
        val cx = width / 2f
        val top = margin
        rect.set(cx - w / 2, top, cx + w / 2, top + h)
        val r = sr.value.coerceAtMost(h / 2)

        // Leuchten in der Farbe des Covers bzw. der App
        val g = glowA.value
        if (g > 0.02f && Build.VERSION.SDK_INT >= 28) {
            val col = when (mode) {
                Mode.BANNER -> banner.glowColor
                else -> Media.accent
            }
            glowPaint.color = Color.BLACK
            glowPaint.setShadowLayer(dp(16f), 0f, dp(2f), Colors.alpha(col, .55f * g * p))
            c.drawRoundRect(rect, r, r, glowPaint)
        }
        bgPaint.alpha = (255 * p).toInt()
        c.drawRoundRect(rect, r, r, bgPaint)

        c.save()
        clip.reset(); clip.addRoundRect(rect, r, r, Path.Direction.CW)
        c.clipPath(clip)
        super.dispatchDraw(c)
        c.restore()
    }

    // ---------------- Berührungen ----------------

    private val slop = ViewConfiguration.get(c).scaledTouchSlop
    private var downX = 0f
    private var downY = 0f
    private var dragging = false

    private val gestures = GestureDetector(c, object : GestureDetector.SimpleOnGestureListener() {
        override fun onDown(e: MotionEvent) = true
        override fun onSingleTapUp(e: MotionEvent): Boolean {
            when (mode) {
                Mode.IDLE, Mode.LIVE -> expand()
                else -> {}
            }
            return true
        }
        override fun onLongPress(e: MotionEvent) {
            if (mode == Mode.IDLE || mode == Mode.LIVE) {
                Hub.vibrate(); expand("home")
            }
        }
        override fun onFling(e1: MotionEvent?, e2: MotionEvent, vx: Float, vy: Float): Boolean {
            if (mode != Mode.IDLE && mode != Mode.LIVE) return false
            if (abs(vx) > abs(vy) && compact.kind == CompactView.Kind.MUSIC) {
                if (vx < 0) Media.next() else Media.previous()
                bounce(if (vx < 0) 1f else -1f)
                return true
            }
            if (vy > 0) { expand(); return true }
            return false
        }
    })

    private fun insideIsland(x: Float, y: Float): Boolean {
        val cx = width / 2f
        return abs(x - cx) <= sw.value / 2 + dp(6f) && y >= margin - dp(6f) && y <= margin + sh.value + dp(6f)
    }

    override fun onInterceptTouchEvent(e: MotionEvent): Boolean {
        when (mode) {
            Mode.IDLE, Mode.LIVE -> return true
            else -> {}
        }
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN -> { downX = e.x; downY = e.y; dragging = false }
            MotionEvent.ACTION_MOVE -> {
                val dy = e.y - downY; val dx = e.x - downX
                // nach oben wischen schließt; in der großen Island nur über der Symbolleiste
                val allowed = mode == Mode.BANNER && !banner.replying ||
                    mode == Mode.EXPANDED && downY < margin + dp(52f)
                if (allowed && -dy > slop * 2 && abs(dy) > abs(dx) * 1.3f) { dragging = true; return true }
            }
        }
        return false
    }

    override fun dispatchTouchEvent(e: MotionEvent): Boolean {
        // Tippen irgendwo außerhalb des Fensters schließt die große Island
        if (e.actionMasked == MotionEvent.ACTION_OUTSIDE) {
            if (mode == Mode.EXPANDED && !banner.replying) collapse()
            return false
        }
        return super.dispatchTouchEvent(e)
    }

    @SuppressLint("ClickableViewAccessibility")
    override fun onTouchEvent(e: MotionEvent): Boolean {
        if (e.actionMasked == MotionEvent.ACTION_DOWN && !insideIsland(e.x, e.y)) {
            // Tippen neben die Insel im eigenen Fenster wirkt wie Tippen nach außen
            if (mode == Mode.EXPANDED) collapse()
            return false
        }
        if (dragging) {
            if (e.actionMasked == MotionEvent.ACTION_UP || e.actionMasked == MotionEvent.ACTION_CANCEL) {
                dragging = false
                when (mode) {
                    Mode.BANNER -> Hub.dismissAlert()
                    Mode.EXPANDED -> collapse()
                    else -> {}
                }
            }
            return true
        }
        if (mode == Mode.IDLE || mode == Mode.LIVE) return gestures.onTouchEvent(e)
        return true
    }

    override fun dispatchKeyEvent(e: KeyEvent): Boolean {
        if (e.keyCode == KeyEvent.KEYCODE_BACK && e.action == KeyEvent.ACTION_UP) {
            when {
                banner.replying -> banner.stopReply()
                mode == Mode.EXPANDED -> collapse()
                else -> return super.dispatchKeyEvent(e)
            }
            return true
        }
        return super.dispatchKeyEvent(e)
    }

    // ---------------- Hub ----------------

    private var lastSong = -1
    private val onHub: (Change) -> Unit = { ch ->
        when (ch) {
            Change.MEDIA -> {
                if (lastSong != -1 && Media.songId != lastSong && mode == Mode.LIVE) bounce(.6f)
                lastSong = Media.songId
                update(); expanded.onChange(ch)
            }
            Change.ALERT, Change.TIMER, Change.PROGRESS, Change.SETTINGS -> {
                if (ch == Change.TIMER) {
                    // nur neu einteilen, wenn sich der Zustand ändert, nicht bei jedem Takt
                    val k = compact.kind
                    compact.refresh()
                    if (k != compact.kind) update() else compact.invalidate()
                } else update()
                expanded.onChange(ch)
                if (mode == Mode.BANNER) banner.refresh()
            }
            else -> expanded.onChange(ch)
        }
    }

    override fun onAttachedToWindow() {
        super.onAttachedToWindow()
        Hub.listen(onHub)
        Hub.onCollapse = { collapse() }
        IslandHandle.view = this
        post { update(animate = false) }
    }

    override fun onDetachedFromWindow() {
        Hub.unlisten(onHub)
        Hub.onCollapse = null
        if (IslandHandle.view === this) IslandHandle.view = null
        super.onDetachedFromWindow()
    }

    fun onConfigChanged() { update() }

    fun openSettings() { collapse(); host.openSettings() }
}
