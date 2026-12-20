package de.sniwi.insel

import android.content.Context
import android.content.Intent
import android.graphics.drawable.GradientDrawable
import android.os.SystemClock
import android.view.Gravity
import android.view.View
import android.widget.LinearLayout
import java.time.LocalDate
import java.time.format.DateTimeFormatter
import java.time.temporal.ChronoUnit
import java.util.Locale

/** Gemeinsame Rechnung für Countdowns (wie Activities/CountdownActivity.cs): Datum lesen, Tage zählen, Texte. */
object Countdowns {
    const val TINT = Colors.PINK
    private val DE = Locale.GERMANY
    private val fmt = DateTimeFormatter.ofPattern("EEE, d. MMMM yyyy", DE)

    /** Beispiele der Demo (nur im Speicher, nie gespeichert) */
    var demo: List<Prefs.Countdown>? = null
    var demoUntil = 0L
    val demoActive get() = demo != null && SystemClock.elapsedRealtime() < demoUntil

    fun dateOf(c: Prefs.Countdown): LocalDate? = runCatching { LocalDate.parse(c.date) }.getOrNull()

    fun daysLeft(c: Prefs.Countdown): Int = dateOf(c)?.let { ChronoUnit.DAYS.between(LocalDate.now(), it).toInt() } ?: Int.MIN_VALUE

    /** Kommende (und heutige) Countdowns, der nächste zuerst. */
    fun upcoming(): List<Prefs.Countdown> {
        val src = demo?.takeIf { SystemClock.elapsedRealtime() < demoUntil } ?: Prefs.countdowns
        return src.filter { daysLeft(it) >= 0 }.sortedBy { daysLeft(it) }
    }

    fun daysText(d: Int) = when (d) { 0 -> "Heute"; 1 -> "Morgen"; else -> "$d Tage" }

    fun dateText(c: Prefs.Countdown): String = dateOf(c)?.format(fmt) ?: ""

    private var lastKey = ""

    /** Jede Minute: Hinweis „Heute ist es so weit“ einmal am Tag, Pille nach Mitternacht neu zeichnen. */
    fun tick() {
        val key = LocalDate.now().toString() + upcoming().joinToString("|") { it.name + "@" + it.date }
        if (key != lastKey) { lastKey = key; Hub.emit(Change.COUNTDOWN) }
        val today = LocalDate.now().toString()
        if (Prefs.countdownShown == today) return
        val due = Prefs.countdowns.firstOrNull { daysLeft(it) == 0 } ?: return
        Prefs.countdownShown = today
        alert(due.name)
    }

    fun alert(name: String) {
        Hub.push(Alert.Info(
            Glyph.COUNTDOWN, TINT, "Heute ist es so weit", "$name 🎉",
            onTap = { IslandHandle.open("countdown") },
            glow = Schemes.colors("rainbow"), secs = 8,
        ))
    }

    /** Demo: drei ausgedachte Countdowns für 40 Sekunden. */
    fun startDemo() {
        val now = LocalDate.now()
        demo = listOf(
            Prefs.Countdown("Konzert", now.toString()),
            Prefs.Countdown("Geburtstag Lena", now.plusDays(3).toString()),
            Prefs.Countdown("Urlaub am Meer", now.plusDays(12).toString()),
            Prefs.Countdown("Silvester", LocalDate.of(now.year, 12, 31).let { if (it.isBefore(now)) it.plusYears(1) else it }.toString()),
        )
        demoUntil = SystemClock.elapsedRealtime() + 40_000
        Hub.emit(Change.COUNTDOWN)
        Hub.main.postDelayed({ Hub.emit(Change.COUNTDOWN) }, 40_100)
    }
}

// =====================================================================
// Seite „Countdown“: Karten mit großer Tageszahl
// =====================================================================

class CountdownPage(c: Context) : Page(c) {
    override val glyph = Glyph.COUNTDOWN
    override val color = Countdowns.TINT
    override val label = "Countdown"
    private var shownKey = ""

    init { refresh() }

    private fun openSetup() {
        Hub.collapse()
        context.startActivity(Intent(context, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK).putExtra("section", "countdown"))
    }

    private fun refresh() {
        val list = Countdowns.upcoming().take(4)
        val key = java.time.LocalDate.now().toString() + list.joinToString("|") { it.name + "@" + it.date }
        if (key == shownKey && childCount > 0) return
        shownKey = key
        removeAllViews()
        val c = context
        val col = Ui.col(c)
        col.setPadding(dp(26f).toInt(), 0, dp(26f).toInt(), dp(16f).toInt())
        val head = Ui.row(c)
        head.addView(Ui.text(c, "Countdown", 19f, Colors.TEXT, Ui.medium), Ui.lp(0, Ui.WRAP, 1f))
        val plus = GlyphButton(c, Glyph.PLUS, Colors.TEXT, 16f, Colors.FILL2).apply { stroke = 2.2f }
        Ui.pressable(plus) { openSetup() }
        head.addView(plus, Ui.lp(dp(32f).toInt(), dp(32f).toInt()))
        col.addView(head, Ui.lp(Ui.MATCH, Ui.WRAP))
        if (list.isEmpty()) {
            col.addView(emptyCountdown(c), Ui.lp(Ui.MATCH, 0, 1f))
            addView(col, LayoutParams(Ui.MATCH, Ui.MATCH))
            return
        }
        val two = list.size > 2
        val grid = Ui.col(c)
        val rows = if (two) list.chunked(2) else list.map { listOf(it) }
        rows.forEach { line ->
            val r = Ui.row(c)
            line.forEach { item -> r.addView(card(item, two), Ui.lp(0, Ui.MATCH, 1f).apply { setMargins(dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt()) }) }
            if (two && line.size == 1) r.addView(View(c), Ui.lp(0, Ui.MATCH, 1f).apply { setMargins(dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt(), dp(4f).toInt()) })
            grid.addView(r, Ui.lp(Ui.MATCH, 0, 1f))
        }
        col.addView(grid, Ui.lp(Ui.MATCH, 0, 1f).apply { topMargin = dp(6f).toInt() })
        addView(col, LayoutParams(Ui.MATCH, Ui.MATCH))
    }

    private fun emptyCountdown(c: Context): View {
        val v = Ui.col(c, Gravity.CENTER)
        val ic = ImageBox(c).apply { glyph = Glyph.COUNTDOWN; glyphColor = Colors.TEXT3; fill = Colors.FILL; radiusFrac = .5f }
        v.addView(ic, Ui.lp(dp(48f).toInt(), dp(48f).toInt()))
        v.addView(Ui.text(c, "Noch keine Countdowns", 15f, Colors.TEXT2, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP).apply { topMargin = dp(10f).toInt() })
        val b = Ui.text(c, "Hinzufügen", 13f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
        b.setPadding(dp(16f).toInt(), 0, dp(16f).toInt(), 0); b.background = Ui.rounded(Colors.FILL2, dp(16f))
        Ui.pressable(b) { openSetup() }
        v.addView(b, Ui.lp(Ui.WRAP, dp(32f).toInt()).apply { topMargin = dp(12f).toInt() })
        return v
    }

    private fun card(item: Prefs.Countdown, small: Boolean): View {
        val c = context
        val d = Countdowns.daysLeft(item)
        val today = d == 0
        val r = Ui.row(c)
        r.background = Ui.rounded(Colors.FILL, dp(16f))
        r.setPadding(dp(8f).toInt(), dp(6f).toInt(), dp(10f).toInt(), dp(6f).toInt())
        val badge = Ui.col(c, Gravity.CENTER)
        badge.background = GradientDrawable(GradientDrawable.Orientation.TL_BR, intArrayOf(Countdowns.TINT, Colors.ORANGE)).apply { cornerRadius = dp(12f) }
        badge.addView(Ui.text(c, if (today) "🎉" else d.toString(), if (small) 24f else 30f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP))
        badge.addView(Ui.text(c, if (today) "Heute" else if (d == 1) "Tag" else "Tage", 11f, Colors.alpha(Colors.TEXT, .8f), gravity = Gravity.CENTER), Ui.lp(Ui.WRAP, Ui.WRAP))
        r.addView(badge, Ui.lp(dp(if (small) 58f else 66f).toInt(), Ui.MATCH))
        val texts = Ui.col(c)
        texts.addView(Ui.text(c, item.name, if (small) 14f else 16f, Colors.TEXT, Ui.medium), Ui.lp(Ui.MATCH, Ui.WRAP))
        texts.addView(Ui.text(c, Countdowns.dateText(item), if (small) 11f else 12f, Colors.TEXT2), Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })
        r.addView(texts, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(11f).toInt() })
        return r
    }

    override fun onChange(ch: Change) { if (ch == Change.COUNTDOWN || ch == Change.SETTINGS) refresh() }
    override fun onShow() = refresh()
}

