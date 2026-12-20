package de.sniwi.insel

import android.annotation.SuppressLint
import android.app.RemoteInput
import android.content.Context
import android.content.Intent
import android.os.Bundle
import android.text.InputType
import android.view.Gravity
import android.view.KeyEvent
import android.view.inputmethod.EditorInfo
import android.view.inputmethod.InputMethodManager
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout

/** Aufgeklappter Hinweis: Mitteilung mit Antworten, Ladekabel, Gerät, Timer. */
@SuppressLint("ViewConstructor")
class BannerView(c: Context, private val island: IslandView) : LinearLayout(c) {
    private fun dp(v: Float) = Ui.dp(context, v)

    var alert: Alert? = null
        private set
    var replying = false
        private set
    var glowColor = Colors.GREEN
        private set
    /** Leuchten im Farbverlauf (Einstellung oder Hinweis selbst); null = eine Farbe */
    var glowColors: IntArray? = null
        private set

    private val icon = ImageBox(c)
    private val header = Ui.text(c, "", 12f, Colors.TEXT2)
    private val time = Ui.text(c, "", 12f, Colors.TEXT3)
    private val title = Ui.text(c, "", 15f, Colors.TEXT, Ui.medium)
    private val body = Ui.text(c, "", 14f, Colors.TEXT2, lines = 2)
    private val ring = RingView(c).apply { thickness = 3.2f; labelSize = 12f }
    private val replyBtn = Ui.text(c, "Antworten", 13f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val actionBtn = Ui.text(c, "", 13f, Colors.TEXT, Ui.medium, gravity = Gravity.CENTER)
    private val right = FrameLayout(c)

    private val replyRow = Ui.row(c)
    private val input = EditText(c)
    private val send = GlyphButton(c, Glyph.SEND, Colors.TEXT, 18f, Colors.BLUE).apply { stroke = 2.4f }

    init {
        orientation = VERTICAL
        val top = Ui.row(c)
        val textCol = Ui.col(c)
        val headRow = Ui.row(c)
        headRow.addView(header, Ui.lp(0, Ui.WRAP, 1f))
        headRow.addView(time, Ui.lp(Ui.WRAP, Ui.WRAP))
        textCol.addView(headRow, Ui.lp(Ui.MATCH, Ui.WRAP))
        textCol.addView(title, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(3f).toInt() })
        textCol.addView(body, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(2f).toInt() })

        top.addView(icon, Ui.lp(dp(44f).toInt(), dp(44f).toInt()))
        top.addView(textCol, Ui.lp(0, Ui.WRAP, 1f).apply { leftMargin = dp(12f).toInt(); rightMargin = dp(10f).toInt() })
        right.addView(ring, FrameLayout.LayoutParams(dp(38f).toInt(), dp(38f).toInt(), Gravity.CENTER))
        val bp = dp(14f).toInt()
        replyBtn.setPadding(bp, 0, bp, 0); replyBtn.background = Ui.rounded(Colors.FILL2, dp(16f))
        actionBtn.setPadding(bp, 0, bp, 0); actionBtn.background = Ui.rounded(Colors.FILL2, dp(16f))
        right.addView(replyBtn, FrameLayout.LayoutParams(Ui.WRAP, dp(32f).toInt(), Gravity.CENTER))
        right.addView(actionBtn, FrameLayout.LayoutParams(Ui.WRAP, dp(32f).toInt(), Gravity.CENTER))
        top.addView(right, Ui.lp(Ui.WRAP, Ui.MATCH))
        addView(top, Ui.lp(Ui.MATCH, dp(86f).toInt() - 2 * dp(14f).toInt()))

        input.apply {
            hint = "Nachricht"
            setHintTextColor(Colors.TEXT3); setTextColor(Colors.TEXT)
            textSize = 15f * Ui.k
            background = Ui.rounded(Colors.FILL2, dp(18f))
            setPadding(dp(14f).toInt(), 0, dp(14f).toInt(), 0)
            inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES or InputType.TYPE_TEXT_FLAG_AUTO_CORRECT
            imeOptions = EditorInfo.IME_ACTION_SEND
            isSingleLine = true
            setOnEditorActionListener { _, id, ev ->
                if (id == EditorInfo.IME_ACTION_SEND || ev?.keyCode == KeyEvent.KEYCODE_ENTER) { sendReply(); true } else false
            }
        }
        replyRow.addView(input, Ui.lp(0, dp(38f).toInt(), 1f))
        replyRow.addView(send, Ui.lp(dp(38f).toInt(), dp(38f).toInt()).apply { leftMargin = dp(8f).toInt() })
        replyRow.visibility = GONE
        addView(replyRow, Ui.lp(Ui.MATCH, Ui.WRAP).apply { topMargin = dp(16f).toInt() })

        val p = dp(14f).toInt()
        setPadding(dp(16f).toInt(), p, dp(16f).toInt(), p)

        Ui.pressable(replyBtn) { startReply() }
        Ui.pressable(send) { sendReply() }
        Ui.pressable(actionBtn) { onAction() }
        setOnClickListener { onTap() }
    }

    fun bind(a: Alert) {
        if (alert?.id != a.id && replying) stopReply(silent = true)
        alert = a
        refresh()
    }

    fun refresh() {
        val a = alert ?: return
        icon.bitmap = null; icon.drawable = null; icon.glyph = null; icon.badge = null; icon.fill = 0
        ring.visibility = GONE; replyBtn.visibility = GONE; actionBtn.visibility = GONE
        body.visibility = VISIBLE; header.visibility = VISIBLE
        header.setTextColor(Colors.TEXT2)
        time.text = ""
        glowColors = (a as? Alert.Info)?.glow ?: Schemes.colors(Prefs.glowScheme)
        when (a) {
            is Alert.Note -> {
                header.text = a.app
                time.text = Ui.ago(a.time)
                title.text = a.title.ifBlank { a.app }
                body.text = a.text
                val logo = a.logo
                if (a.picture != null) { icon.bitmap = a.picture; icon.radiusFrac = .5f; icon.badge = if (logo != null) GlyphDrawable(logo, a.logoColor) else a.appIcon }
                else if (logo != null) { icon.drawable = GlyphDrawable(logo, a.logoColor); icon.radiusFrac = .5f }
                else { icon.drawable = a.appIcon; icon.radiusFrac = .22f }
                replyBtn.visibility = if (a.reply != null && !replying) VISIBLE else GONE
                glowColor = if (logo != null) a.logoColor else if (a.color != 0) a.color or 0xFF000000.toInt() else Colors.BLUE
                if (logo != null) header.setTextColor(Colors.mix(a.logoColor, Colors.TEXT, .3f))
            }
            is Alert.Charging -> {
                header.visibility = GONE; body.visibility = GONE
                title.text = if (a.plugged) "Lädt" else "Ladekabel getrennt"
                icon.glyph = Glyph.BOLT; icon.glyphColor = if (a.plugged) Colors.GREEN else Colors.TEXT2; icon.radiusFrac = .5f
                icon.fill = Colors.alpha(if (a.plugged) Colors.GREEN else Colors.TEXT2, .18f)
                ring.visibility = if (a.level >= 0) VISIBLE else GONE
                ring.value = a.level / 100f; ring.label = "${a.level}"
                ring.color = when { a.level <= 20 -> Colors.RED; a.level <= 40 -> Colors.YELLOW; else -> Colors.GREEN }
                glowColor = ring.color
            }
            is Alert.Device -> {
                header.text = if (a.connected) "Verbunden" else "Getrennt"
                title.text = a.name; body.visibility = GONE
                icon.glyph = if (a.headphones) Glyph.HEADPHONES else Glyph.BLUETOOTH
                icon.glyphColor = if (a.connected) Colors.BLUE else Colors.TEXT2; icon.radiusFrac = .5f
                icon.fill = Colors.alpha(icon.glyphColor, .18f)
                if (a.connected && a.battery >= 0) {
                    ring.visibility = VISIBLE; ring.value = a.battery / 100f; ring.label = "${a.battery}"
                    ring.color = when { a.battery <= 20 -> Colors.RED; a.battery <= 40 -> Colors.YELLOW; else -> Colors.GREEN }
                }
                glowColor = Colors.BLUE
            }
            is Alert.TimerDone -> {
                header.text = "Timer"; title.text = "Abgelaufen"
                body.text = if (a.minutes > 0) "${a.minutes} Min. sind um" else "Die Zeit ist um"
                icon.glyph = Glyph.TIMER; icon.glyphColor = Colors.ORANGE; icon.fill = Colors.alpha(Colors.ORANGE, .18f); icon.radiusFrac = .5f
                actionBtn.text = "Nochmal"; actionBtn.visibility = VISIBLE
                glowColor = Colors.ORANGE
            }
            is Alert.Info -> {
                header.text = a.title; title.text = a.text; body.visibility = GONE
                icon.glyph = a.icon; icon.glyphColor = a.color; icon.fill = Colors.alpha(a.color, .18f); icon.radiusFrac = .5f
                glowColor = a.color
            }
        }
        // Größen passend zu IslandView.bannerSize(): klein 60, mittel 76, Mitteilung 86 dp
        val small = a is Alert.Charging || a is Alert.Device
        val note = a is Alert.Note
        val rowH = when { small -> 40f; note -> 58f; else -> 48f }
        val iconSize = dp(when { small -> 32f; note -> 44f; else -> 40f }).toInt()
        icon.layoutParams = icon.layoutParams.apply { width = iconSize; height = iconSize }
        ring.layoutParams = (ring.layoutParams as FrameLayout.LayoutParams).apply { val s = dp(if (small) 34f else 38f).toInt(); width = s; height = s }
        val pv = dp(if (small) 10f else 14f).toInt()
        setPadding(dp(16f).toInt(), pv, dp(16f).toInt(), pv)
        (getChildAt(0).layoutParams as LayoutParams).height = dp(rowH).toInt()
        requestLayout()
    }

    private fun onTap() {
        when (val a = alert) {
            is Alert.Note -> {
                if (replying) return
                if (!Hub.launch(a.open)) Hub.launchApp(a.pkg)
                Hub.dismissAlert()
            }
            is Alert.Info -> { val t = a.onTap; Hub.dismissAlert(); t?.invoke() }
            else -> Hub.dismissAlert()
        }
    }

    private fun onAction() {
        if (alert is Alert.TimerDone) {
            Hub.startTimer(Prefs.lastTimerMinutes * 60_000L)
            Hub.dismissAlert()
        }
    }

    // ---------------- Antworten ----------------

    private fun startReply() {
        replying = true
        replyRow.visibility = VISIBLE
        replyBtn.visibility = GONE
        input.setText("")
        island.onReplyChanged()
        input.postDelayed({
            input.requestFocus()
            context.getSystemService(InputMethodManager::class.java)?.showSoftInput(input, InputMethodManager.SHOW_IMPLICIT)
        }, 150)
    }

    fun stopReply(silent: Boolean = false) {
        if (!replying) return
        replying = false
        context.getSystemService(InputMethodManager::class.java)?.hideSoftInputFromWindow(input.windowToken, 0)
        input.clearFocus()
        replyRow.visibility = GONE
        if (!silent) { refresh(); island.onReplyChanged() }
    }

    private fun sendReply() {
        val a = alert as? Alert.Note ?: return
        val action = a.reply ?: return
        val text = input.text.toString().trim()
        if (text.isEmpty()) return
        val ok = runCatching {
            val i = Intent()
            val b = Bundle()
            action.remoteInputs.forEach { b.putCharSequence(it.resultKey, text) }
            RemoteInput.addResultsToIntent(action.remoteInputs, i, b)
            action.actionIntent.send(context, 0, i)
        }.isSuccess
        stopReply()
        Hub.dismissAlert()
        if (ok) Hub.push(Alert.Info(Glyph.SEND, Colors.GREEN, a.app, "Gesendet"))
        else Hub.push(Alert.Info(Glyph.INFO, Colors.RED, a.app, "Senden ging nicht"))
    }
}
