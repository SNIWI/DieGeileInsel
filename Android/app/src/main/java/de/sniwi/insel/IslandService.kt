package de.sniwi.insel

import android.annotation.SuppressLint
import android.app.Notification
import android.app.PendingIntent
import android.app.Service
import android.content.Intent
import android.content.pm.ServiceInfo
import android.content.res.Configuration
import android.graphics.PixelFormat
import android.os.Build
import android.os.IBinder
import android.view.Gravity
import android.view.WindowManager

/** Hält die Insel als Überlagerung oben auf dem Bildschirm. */
class IslandService : Service(), IslandView.Host {

    private lateinit var wm: WindowManager
    private var view: IslandView? = null
    private val lp = WindowManager.LayoutParams(
        1, 1,
        WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY,
        WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE or
            WindowManager.LayoutParams.FLAG_LAYOUT_NO_LIMITS or
            WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN or
            WindowManager.LayoutParams.FLAG_WATCH_OUTSIDE_TOUCH or
            WindowManager.LayoutParams.FLAG_NOT_TOUCH_MODAL or
            WindowManager.LayoutParams.FLAG_HARDWARE_ACCELERATED,
        PixelFormat.TRANSLUCENT
    ).apply {
        gravity = Gravity.TOP or Gravity.CENTER_HORIZONTAL
        title = "Die Geile Insel"
        if (Build.VERSION.SDK_INT >= 28) layoutInDisplayCutoutMode = WindowManager.LayoutParams.LAYOUT_IN_DISPLAY_CUTOUT_MODE_SHORT_EDGES
        softInputMode = WindowManager.LayoutParams.SOFT_INPUT_ADJUST_NOTHING
    }

    private var builtScale = 0
    private val prefsListener: () -> Unit = {
        position(); updateNotification()
        // Schriften und Abstände hängen an der Größe: Insel neu aufbauen
        if (Prefs.scale != builtScale) { Hub.main.removeCallbacks(rebuildLater); Hub.main.postDelayed(rebuildLater, 350) }
    }

    private fun createView() {
        builtScale = Prefs.scale
        Ui.k = Prefs.scale / 100f
        val v = IslandView(this, this)
        view = v
        runCatching { wm.addView(v, lp) }.onFailure { stopSelf() }
    }

    private val rebuildLater = Runnable { rebuild() }

    private fun rebuild() {
        if (Prefs.scale == builtScale) return
        view?.let { runCatching { wm.removeView(it) } }
        view = null
        createView()
    }

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onCreate() {
        super.onCreate()
        running = true
        wm = getSystemService(WindowManager::class.java)
        goForeground()
        if (!InselApp.canOverlay(this)) { stopSelf(); return }
        position(apply = false)
        createView()
        Prefs.onChange(prefsListener)
        Weather.refresh()
        CalendarRepo.refresh()
        NotifyListener.instance?.let { Media.refresh() }
        Hub.startTicks()
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        when (intent?.action) {
            ACTION_TOGGLE -> Prefs.hidden = !Prefs.hidden
        }
        return START_STICKY
    }

    override fun onDestroy() {
        running = false
        Hub.stopTicks()
        Hub.main.removeCallbacks(rebuildLater)
        Prefs.removeOnChange(prefsListener)
        view?.let { runCatching { wm.removeView(it) } }
        view = null
        super.onDestroy()
    }

    override fun onConfigurationChanged(newConfig: Configuration) {
        super.onConfigurationChanged(newConfig)
        position()
        view?.onConfigChanged()
    }

    // ---------------- Fenster ----------------

    private fun statusBarHeight(): Int {
        val id = resources.getIdentifier("status_bar_height", "dimen", "android")
        return if (id > 0) resources.getDimensionPixelSize(id) else 0
    }

    private fun position(apply: Boolean = true) {
        val margin = Ui.dpRaw(this, 22f)
        lp.y = (statusBarHeight() + Ui.dpRaw(this, Prefs.offsetY.toFloat()) - margin).toInt()
        if (apply) view?.let { runCatching { wm.updateViewLayout(it, lp) } }
    }

    override fun windowSize(w: Int, h: Int) {
        if (lp.width == w && lp.height == h) return
        lp.width = w; lp.height = h
        view?.let { runCatching { wm.updateViewLayout(it, lp) } }
    }

    override fun setFocusable(focusable: Boolean) {
        val f = WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE
        val n = if (focusable) lp.flags and f.inv() else lp.flags or f
        if (n == lp.flags) return
        lp.flags = n
        view?.let { runCatching { wm.updateViewLayout(it, lp) } }
        if (focusable) view?.requestFocus()
    }

    override fun setTouchable(touchable: Boolean) {
        val f = WindowManager.LayoutParams.FLAG_NOT_TOUCHABLE
        val n = if (touchable) lp.flags and f.inv() else lp.flags or f
        if (n == lp.flags) return
        lp.flags = n
        view?.let { runCatching { wm.updateViewLayout(it, lp) } }
    }

    override fun openSettings() {
        startActivity(Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
    }

    // ---------------- Mitteilung des Dienstes ----------------

    private fun buildNotification(): Notification {
        val open = PendingIntent.getActivity(this, 0, Intent(this, MainActivity::class.java), PendingIntent.FLAG_IMMUTABLE)
        val toggle = PendingIntent.getService(this, 1, Intent(this, IslandService::class.java).setAction(ACTION_TOGGLE), PendingIntent.FLAG_IMMUTABLE)
        return Notification.Builder(this, InselApp.CH_SERVICE)
            .setSmallIcon(R.drawable.ic_tile)
            .setContentTitle(if (Prefs.hidden) "Insel ist ausgeblendet" else "Insel ist aktiv")
            .setContentText("Antippen für Einstellungen")
            .setContentIntent(open)
            .setOngoing(true)
            .setShowWhen(false)
            .addAction(Notification.Action.Builder(null, if (Prefs.hidden) "Einblenden" else "Ausblenden", toggle).build())
            .build()
    }

    @SuppressLint("InlinedApi")
    private fun goForeground() {
        val n = buildNotification()
        if (Build.VERSION.SDK_INT >= 34) startForeground(NOTIF_ID, n, ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE)
        else startForeground(NOTIF_ID, n)
    }

    private var lastHidden: Boolean? = null
    private fun updateNotification() {
        if (lastHidden == Prefs.hidden) return
        lastHidden = Prefs.hidden
        runCatching { getSystemService(android.app.NotificationManager::class.java).notify(NOTIF_ID, buildNotification()) }
        IslandTile.refresh(this)
    }

    companion object {
        const val ACTION_TOGGLE = "de.sniwi.insel.TOGGLE"
        private const val NOTIF_ID = 1
        var running = false
            private set
    }
}
