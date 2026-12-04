package de.sniwi.insel

import android.Manifest
import android.app.Activity
import android.content.Intent
import android.content.pm.PackageManager
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.RectF
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.os.PowerManager
import android.provider.Settings
import android.util.TypedValue
import android.view.Gravity
import android.view.View
import android.view.ViewGroup
import android.view.inputmethod.EditorInfo
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.SeekBar
import android.widget.Switch
import android.widget.TextView

/** Einstellungen und Einrichtung – wie das Einstellungsfenster der Windows-Version. */
class MainActivity : Activity() {

    private lateinit var root: LinearLayout
    private lateinit var scroll: ScrollView
    private val sections = HashMap<String, View>()
    private val refreshers = mutableListOf<() -> Unit>()
    private val hubListeners = mutableListOf<(Change) -> Unit>()

    private fun dp(v: Float) = Ui.dpRaw(this, v)
    private fun dpi(v: Float) = dp(v).toInt()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        window.statusBarColor = BG; window.navigationBarColor = BG
        scroll = ScrollView(this).apply { setBackgroundColor(BG); isFillViewport = true }
        val outer = FrameLayout(this)
        root = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        outer.addView(root, FrameLayout.LayoutParams(minOf(dpi(760f), resources.displayMetrics.widthPixels), ViewGroup.LayoutParams.WRAP_CONTENT, Gravity.CENTER_HORIZONTAL))
        root.setPadding(dpi(20f), dpi(28f), dpi(20f), dpi(40f))
        scroll.addView(outer)
        setContentView(scroll)
        build()
        handleSection(intent)
    }

    override fun onDestroy() {
        hubListeners.forEach { Hub.unlisten(it) }
        super.onDestroy()
    }

    override fun onNewIntent(intent: Intent) {
        super.onNewIntent(intent)
        handleSection(intent)
    }

    private fun handleSection(i: Intent?) {
        val s = i?.getStringExtra("section") ?: return
        scroll.post { sections[s]?.let { scroll.smoothScrollTo(0, it.top - dpi(12f)) } }
    }

    override fun onResume() {
        super.onResume()
        refreshers.forEach { it() }
        InselApp.syncService(this)
        CalendarRepo.refresh(force = true)
    }

    override fun onRequestPermissionsResult(requestCode: Int, permissions: Array<out String>, grantResults: IntArray) {
        super.onRequestPermissionsResult(requestCode, permissions, grantResults)
        refreshers.forEach { it() }
        CalendarRepo.refresh(force = true)
    }

    // =====================================================================

    private fun build() {
        // Kopf mit Vorschau
        val head = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL; gravity = Gravity.CENTER_HORIZONTAL }
        head.addView(PillPreview(), LinearLayout.LayoutParams(dpi(220f), dpi(70f)))
        head.addView(label("Die Geile Insel", 28f, Color.WHITE, Ui.bold).apply { gravity = Gravity.CENTER }, LinearLayout.LayoutParams(-2, -2).apply { topMargin = dpi(8f) })
        head.addView(label("Dynamic Island für dein Tablet  ·  Version ${BuildConfig.VERSION_NAME}", 14f, Colors.TEXT2).apply { gravity = Gravity.CENTER })
        root.addView(head, LinearLayout.LayoutParams(-1, -2).apply { bottomMargin = dpi(20f) })

        card(null) {
            switch("Insel anzeigen", "Schwarze Pille oben auf dem Bildschirm", { Prefs.enabled }) { Prefs.enabled = it; if (it) Prefs.hidden = false; InselApp.syncService(this@MainActivity) }
        }

        // ---------- Einrichtung ----------
        section("setup", "Einrichtung")
        card("notifications") {
            permission("Über anderen Apps anzeigen", "Nötig, damit die Insel immer sichtbar ist", { InselApp.canOverlay(this@MainActivity) }) {
                startActivity(Intent(Settings.ACTION_MANAGE_OVERLAY_PERMISSION, Uri.parse("package:$packageName")))
            }
            divider()
            permission("Zugriff auf Mitteilungen", "Für Musik, Mitteilungen, Antworten und Downloads", { InselApp.hasNotificationAccess(this@MainActivity) }) {
                val i = if (Build.VERSION.SDK_INT >= 30)
                    Intent(Settings.ACTION_NOTIFICATION_LISTENER_DETAIL_SETTINGS).putExtra(
                        Settings.EXTRA_NOTIFICATION_LISTENER_COMPONENT_NAME,
                        android.content.ComponentName(this@MainActivity, NotifyListener::class.java).flattenToString()
                    )
                else Intent(Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS)
                runCatching { startActivity(i) }.onFailure { startActivity(Intent(Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS)) }
            }
            if (Build.VERSION.SDK_INT >= 33) {
                hint("Ist der Schalter ausgegraut? Bei Apps, die nicht aus dem Play Store kommen, sperrt Android ihn. Dann: App-Info öffnen → oben rechts ⋮ → „Eingeschränkte Einstellungen zulassen“ und danach hier erneut versuchen.")
                link("App-Info öffnen") {
                    startActivity(Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.parse("package:$packageName")))
                }
            }
            if (Build.VERSION.SDK_INT >= 33) {
                divider()
                permission("Mitteilung des Dienstes", "Android zeigt sonst nicht an, dass die Insel läuft", { granted(Manifest.permission.POST_NOTIFICATIONS) }) {
                    requestPermissions(arrayOf(Manifest.permission.POST_NOTIFICATIONS), 1)
                }
            }
            divider()
            permission("Im Hintergrund weiterlaufen", "Akku-Optimierung für die Insel ausschalten", { ignoringBattery() }) {
                runCatching {
                    startActivity(Intent(Settings.ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS, Uri.parse("package:$packageName")))
                }.onFailure { startActivity(Intent(Settings.ACTION_IGNORE_BATTERY_OPTIMIZATION_SETTINGS)) }
            }
        }
        card("calendar") {
            permission("Kalender", "Termine in der Übersicht und auf der Seite Kalender", { granted(Manifest.permission.READ_CALENDAR) }) {
                requestPermissions(arrayOf(Manifest.permission.READ_CALENDAR), 2)
            }
            if (Build.VERSION.SDK_INT >= 31) {
                divider()
                permission("Bluetooth-Geräte", "Name von Kopfhörern und Geräten beim Verbinden", { granted(Manifest.permission.BLUETOOTH_CONNECT) }) {
                    requestPermissions(arrayOf(Manifest.permission.BLUETOOTH_CONNECT), 3)
                }
            }
        }

        // ---------- Aussehen ----------
        section("look", "Aussehen")
        card(null) {
            slider("Größe", 80, 140, { Prefs.scale }, { "$it %" }) { Prefs.scale = it }
            divider()
            slider("Abstand nach oben", -40, 120, { Prefs.offsetY }, { "$it dp" }) { Prefs.offsetY = it }
            hint("Negative Werte schieben die Insel in den Statusbalken. Dort fängt Android aber Berührungen ab.")
            divider()
            slider("Breite der großen Island", 40, 95, { Prefs.expandedWidth }, { "$it %" }) { Prefs.expandedWidth = it }
            divider()
            switch("Ruhende Pille zeigen", "Ohne Aktivität eine kleine Pille anzeigen", { Prefs.showIdle }) { Prefs.showIdle = it }
            divider()
            switch("Leuchten", "Farbiges Leuchten bei Musik und Hinweisen", { Prefs.glow }) { Prefs.glow = it }
            divider()
            switch("Haptik", "Kurzes Vibrieren beim Antippen", { Prefs.haptics }) { Prefs.haptics = it }
        }

        // ---------- Aktivitäten ----------
        section("alerts", "Live-Aktivitäten und Hinweise")
        card(null) {
            switch("Musik", "Cover und Balken in der Pille, Player in der Island", { Prefs.music }) { Prefs.music = it }
            divider()
            switch("Mitteilungen", "Neue Mitteilungen kurz aufklappen", { Prefs.notifications }) { Prefs.notifications = it }
            divider()
            switch("Inhalt zeigen", "Text der Mitteilung anzeigen (aus: nur App und Absender)", { Prefs.notifyPreview }) { Prefs.notifyPreview = it }
            divider()
            slider("Anzeigedauer", 2, 12, { Prefs.notifySeconds }, { "$it s" }) { Prefs.notifySeconds = it }
            divider()
            switch("Ladekabel", "Hinweis beim Ein- und Ausstecken mit Akkustand", { Prefs.charging }) { Prefs.charging = it }
            divider()
            switch("Bluetooth", "Kopfhörer und Geräte beim Verbinden", { Prefs.bluetooth }) { Prefs.bluetooth = it }
            divider()
            switch("Downloads und Fortschritt", "Fortschritt aus Mitteilungen als Ring in der Pille", { Prefs.progress }) { Prefs.progress = it }
        }
        card(null) {
            title("Apps stummschalten")
            hint("Apps, von denen zuletzt Mitteilungen kamen. Ausgeschaltete Apps erscheinen nicht mehr in der Insel.")
            val holder = LinearLayout(this@MainActivity).apply { orientation = LinearLayout.VERTICAL }
            addView(holder)
            val fill = {
                holder.removeAllViews()
                val pkgs = (Hub.inbox.map { it.pkg } + Prefs.mutedApps).distinct()
                if (pkgs.isEmpty()) holder.addView(label("Noch keine Mitteilungen empfangen.", 14f, Colors.TEXT3).apply { setPadding(0, dpi(8f), 0, dpi(4f)) })
                pkgs.forEach { pkg ->
                    holder.addView(switchRow(Apps.label(pkg), null, { pkg !in Prefs.mutedApps }) { on ->
                        Prefs.mutedApps = if (on) Prefs.mutedApps - pkg else Prefs.mutedApps + pkg
                    })
                }
            }
            refreshers += fill
        }

        // ---------- Seiten ----------
        section("pages", "Seiten der großen Island")
        card(null) {
            val all = listOf(
                "home" to "Übersicht", "player" to "Player", "weather" to "Wetter", "calendar" to "Kalender",
                "timer" to "Timer", "todo" to "To Do", "notes" to "Notiz", "inbox" to "Mitteilungen",
            )
            all.forEachIndexed { i, (id, name) ->
                if (i > 0) divider()
                switch(name, null, { id in Prefs.pages }) { on ->
                    val cur = Prefs.pages
                    Prefs.pages = all.map { it.first }.filter { if (it == id) on else it in cur }
                }
            }
        }

        // ---------- Wetter ----------
        section("weather", "Wetter")
        card(null) {
            title("Ort")
            val row = LinearLayout(this@MainActivity).apply { gravity = Gravity.CENTER_VERTICAL }
            val edit = EditText(this@MainActivity).apply {
                setText(Prefs.city); setTextColor(Color.WHITE); setHintTextColor(Colors.TEXT3); hint = "z. B. Berlin"
                isSingleLine = true; imeOptions = EditorInfo.IME_ACTION_DONE
                background = Ui.rounded(Colors.FILL2, dp(12f)); setPadding(dpi(14f), 0, dpi(14f), 0)
            }
            val status = label("", 13f, Colors.TEXT2)
            val apply = {
                val t = edit.text.toString().trim()
                if (t.isNotEmpty()) { Prefs.city = t; Weather.refresh(force = true); status.text = "Lädt …" }
            }
            edit.setOnEditorActionListener { _, _, _ -> apply(); true }
            row.addView(edit, LinearLayout.LayoutParams(0, dpi(44f), 1f))
            row.addView(button("Übernehmen", Colors.BLUE) { apply() }, LinearLayout.LayoutParams(-2, dpi(44f)).apply { leftMargin = dpi(10f) })
            addView(row, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(8f) })
            addView(status, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(8f) })
            val l: (Change) -> Unit = { ch ->
                if (ch == Change.WEATHER) status.text = if (Weather.error.isNotEmpty()) Weather.error
                else if (Weather.ready) "${Weather.city}: ${Weather.temp}°, ${Weather.text(Weather.code)}" else ""
            }
            Hub.listen(l); hubListeners += l; l(Change.WEATHER)
        }

        // ---------- Demos ----------
        section("demo", "Ausprobieren")
        card(null) {
            hint("Zeigt die Animationen, ohne auf echte Ereignisse zu warten.")
            val grid = LinearLayout(this@MainActivity).apply { orientation = LinearLayout.VERTICAL }
            val demos = listOf<Pair<String, () -> Unit>>(
                "Mitteilung" to {
                    Hub.push(Alert.Note("demo" + System.nanoTime(), packageName, "Nachrichten", applicationInfo.loadIcon(packageManager),
                        "Lena", "Kommst du heute Abend auch? Wir treffen uns um acht 🎉", null, null, null, Colors.GREEN))
                },
                "Ladekabel" to { Hub.push(Alert.Charging(Hub.batteryLevel.coerceAtLeast(0), true)) },
                "Kopfhörer" to { Hub.push(Alert.Device("AirPods Pro", true, true, 84)) },
                "Timer 10 s" to { Hub.startTimer(10_000) },
                "Info" to { Hub.push(Alert.Info(Glyph.INFO, Colors.PURPLE, "Die Geile Insel", "Alles eingerichtet")) },
                "Große Island" to { Hub.collapse(); moveTaskToBack(true); Hub.main.postDelayed({ IslandHandle.expand() }, 400) },
            )
            demos.chunked(3).forEach { line ->
                val r = LinearLayout(this@MainActivity)
                line.forEach { (n, f) ->
                    r.addView(button(n, Colors.FILL2) { if (!IslandService.running) InselApp.syncService(this@MainActivity); f() },
                        LinearLayout.LayoutParams(0, dpi(44f), 1f).apply { setMargins(dpi(4f), dpi(4f), dpi(4f), dpi(4f)) })
                }
                grid.addView(r)
            }
            addView(grid, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(6f) })
        }

        root.addView(label("Bedienung: Pille antippen öffnet die große Island, gedrückt halten öffnet die Übersicht. " +
            "Bei Musik wischt man auf der Pille zum nächsten oder vorigen Titel. In der Island wechselt Wischen die Seiten; " +
            "nach oben wischen, daneben tippen oder Zurück schließt sie.", 13f, Colors.TEXT3).apply { setLineSpacing(0f, 1.25f) },
            LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(18f) })
        root.addView(label("github.com/SNIWI/DieGeileInsel", 13f, Colors.BLUE).apply {
            setOnClickListener { runCatching { startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://github.com/SNIWI/DieGeileInsel"))) } }
        }, LinearLayout.LayoutParams(-2, -2).apply { topMargin = dpi(10f) })
    }

    // =====================================================================
    // Bausteine

    private fun granted(p: String) = checkSelfPermission(p) == PackageManager.PERMISSION_GRANTED
    private fun ignoringBattery() = getSystemService(PowerManager::class.java)?.isIgnoringBatteryOptimizations(packageName) == true

    private fun label(t: String, size: Float, color: Int, face: android.graphics.Typeface = Ui.regular) = TextView(this).apply {
        text = t; setTextSize(TypedValue.COMPLEX_UNIT_SP, size); setTextColor(color); typeface = face
    }

    private fun section(key: String, t: String) {
        val v = label(t.uppercase(), 13f, Colors.TEXT2, Ui.medium).apply { letterSpacing = .06f }
        sections[key] = v
        root.addView(v, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(22f); bottomMargin = dpi(8f); leftMargin = dpi(6f) })
    }

    private fun card(key: String?, body: LinearLayout.() -> Unit) {
        val c = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            background = Ui.rounded(Colors.FILL, dp(20f))
            setPadding(dpi(18f), dpi(10f), dpi(18f), dpi(10f))
        }
        c.body()
        if (key != null) sections[key] = c
        root.addView(c, LinearLayout.LayoutParams(-1, -2).apply { bottomMargin = dpi(12f) })
    }

    private fun LinearLayout.title(t: String) = addView(label(t, 16f, Color.WHITE, Ui.medium), LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(8f) })
    private fun LinearLayout.hint(t: String) = addView(label(t, 13f, Colors.TEXT2).apply { setLineSpacing(0f, 1.2f) }, LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(4f); bottomMargin = dpi(6f) })
    private fun LinearLayout.divider() = addView(View(this@MainActivity).apply { setBackgroundColor(Colors.FILL2) }, LinearLayout.LayoutParams(-1, 1).apply { topMargin = dpi(4f); bottomMargin = dpi(4f) })
    private fun LinearLayout.link(t: String, onClick: () -> Unit) = addView(label(t, 14f, Colors.BLUE, Ui.medium).apply {
        setPadding(0, dpi(4f), 0, dpi(10f)); setOnClickListener { onClick() }
    })

    private fun button(t: String, color: Int, onClick: () -> Unit) = label(t, 14f, Color.WHITE, Ui.medium).apply {
        gravity = Gravity.CENTER; setPadding(dpi(16f), 0, dpi(16f), 0)
        background = Ui.rounded(color, dp(14f))
        setOnClickListener { onClick() }
    }

    private fun switchRow(t: String, sub: String?, get: () -> Boolean, set: (Boolean) -> Unit): View {
        val row = LinearLayout(this).apply { gravity = Gravity.CENTER_VERTICAL; setPadding(0, dpi(8f), 0, dpi(8f)) }
        val col = LinearLayout(this).apply { orientation = LinearLayout.VERTICAL }
        col.addView(label(t, 16f, Color.WHITE))
        if (sub != null) col.addView(label(sub, 13f, Colors.TEXT2), LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(2f) })
        row.addView(col, LinearLayout.LayoutParams(0, -2, 1f))
        val sw = Switch(this).apply { isChecked = get() }
        sw.setOnCheckedChangeListener { _, on -> set(on) }
        row.addView(sw)
        row.setOnClickListener { sw.toggle() }
        refreshers += { if (sw.isChecked != get()) sw.isChecked = get() }
        return row
    }

    private fun LinearLayout.switch(t: String, sub: String?, get: () -> Boolean, set: (Boolean) -> Unit) = addView(switchRow(t, sub, get, set))

    private fun LinearLayout.permission(t: String, sub: String, ok: () -> Boolean, ask: () -> Unit) {
        val row = LinearLayout(this@MainActivity).apply { gravity = Gravity.CENTER_VERTICAL; setPadding(0, dpi(10f), 0, dpi(10f)) }
        val col = LinearLayout(this@MainActivity).apply { orientation = LinearLayout.VERTICAL }
        col.addView(label(t, 16f, Color.WHITE))
        col.addView(label(sub, 13f, Colors.TEXT2), LinearLayout.LayoutParams(-1, -2).apply { topMargin = dpi(2f) })
        row.addView(col, LinearLayout.LayoutParams(0, -2, 1f))
        val state = button("Erlauben", Colors.BLUE) { ask() }
        row.addView(state, LinearLayout.LayoutParams(-2, dpi(38f)).apply { leftMargin = dpi(12f) })
        val upd = {
            val good = ok()
            state.text = if (good) "✓  Erlaubt" else "Erlauben"
            state.background = Ui.rounded(if (good) Colors.alpha(Colors.GREEN, .18f) else Colors.BLUE, dp(14f))
            state.setTextColor(if (good) Colors.GREEN else Color.WHITE)
        }
        refreshers += upd; upd()
        addView(row)
    }

    private fun LinearLayout.slider(t: String, min: Int, max: Int, get: () -> Int, fmt: (Int) -> String, set: (Int) -> Unit) {
        val head = LinearLayout(this@MainActivity).apply { gravity = Gravity.CENTER_VERTICAL; setPadding(0, dpi(8f), 0, 0) }
        head.addView(label(t, 16f, Color.WHITE), LinearLayout.LayoutParams(0, -2, 1f))
        val value = label(fmt(get()), 14f, Colors.TEXT2)
        head.addView(value)
        addView(head)
        val sb = SeekBar(this@MainActivity).apply {
            this.max = max - min; progress = get() - min
            setOnSeekBarChangeListener(object : SeekBar.OnSeekBarChangeListener {
                override fun onProgressChanged(s: SeekBar?, p: Int, fromUser: Boolean) { value.text = fmt(p + min); if (fromUser) set(p + min) }
                override fun onStartTrackingTouch(s: SeekBar?) {}
                override fun onStopTrackingTouch(s: SeekBar?) {}
            })
        }
        addView(sb, LinearLayout.LayoutParams(-1, dpi(40f)))
    }

    /** Kleine Vorschau der Insel im Kopf der Einstellungen. */
    private inner class PillPreview : View(this@MainActivity) {
        private val p = Paint(Paint.ANTI_ALIAS_FLAG)
        private val r = RectF()
        override fun onDraw(c: Canvas) {
            val h = dp(38f); val w = dp(180f)
            r.set((width - w) / 2, (height - h) / 2, (width + w) / 2, (height + h) / 2)
            p.color = Color.BLACK
            if (Build.VERSION.SDK_INT >= 28) p.setShadowLayer(dp(14f), 0f, dp(2f), Colors.alpha(Colors.GREEN, .5f))
            c.drawRoundRect(r, h / 2, h / 2, p)
            p.clearShadowLayer()
            p.color = Colors.GREEN
            val t = System.currentTimeMillis() / 1000f
            for (i in 0 until 5) {
                val bh = dp(4f) + dp(12f) * (kotlin.math.sin(t * (5 + i) + i * 1.7f) * .5f + .5f).toFloat()
                val x = r.right - dp(18f) - (4 - i) * dp(5.5f)
                c.drawRoundRect(RectF(x, r.centerY() - bh / 2, x + dp(3f), r.centerY() + bh / 2), dp(1.5f), dp(1.5f), p)
            }
            p.color = Colors.alpha(Colors.GREEN, .3f)
            c.drawRoundRect(RectF(r.left + dp(7f), r.top + dp(6f), r.left + dp(7f) + h - dp(12f), r.bottom - dp(6f)), dp(7f), dp(7f), p)
            Glyph.MUSIC.draw(c, r.left + dp(7f) + (h - dp(12f)) / 2, r.centerY(), dp(15f), Colors.GREEN)
            postInvalidateOnAnimation()
        }
    }

    companion object {
        private const val BG = 0xFF0B0B0D.toInt()
    }
}

/** Zugriff auf die laufende Insel für die Demo „Große Island“. */
object IslandHandle {
    var view: IslandView? = null
    fun expand() { view?.expand("home") }
}
