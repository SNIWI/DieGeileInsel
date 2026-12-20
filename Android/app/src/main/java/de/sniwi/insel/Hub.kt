package de.sniwi.insel

import android.Manifest
import android.annotation.SuppressLint
import android.app.Notification
import android.app.NotificationManager
import android.app.PendingIntent
import android.bluetooth.BluetoothClass
import android.bluetooth.BluetoothDevice
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.content.pm.PackageManager
import android.graphics.Bitmap
import android.graphics.drawable.Drawable
import android.media.RingtoneManager
import android.os.BatteryManager
import android.os.Build
import android.os.Handler
import android.os.Looper
import android.os.SystemClock
import android.os.VibrationEffect
import android.os.Vibrator

/** Was sich geändert hat, damit die Oberfläche nur das Nötige neu zeichnet. */
enum class Change { MEDIA, ALERT, PROGRESS, TIMER, BATTERY, INBOX, WEATHER, CALENDAR, SETTINGS, LYRICS, VOICE, COUNTDOWN }

/** Ein kurzer Hinweis, der in der Insel aufklappt. */
sealed class Alert {
    val id = nextId++
    open val seconds: Int get() = 4

    class Note(
        val key: String,
        val pkg: String,
        val app: String,
        val appIcon: Drawable?,
        val title: String,
        val text: String,
        val picture: Bitmap?,
        val open: PendingIntent?,
        val reply: Notification.Action?,
        val color: Int,
        val time: Long = System.currentTimeMillis(),
        /** eigenes Logo statt App-Symbol (z. B. Discord) */
        val logo: Glyph? = null,
        val logoColor: Int = 0,
    ) : Alert() {
        override val seconds get() = Prefs.notifySeconds
    }

    class Charging(val level: Int, val plugged: Boolean) : Alert() { override val seconds get() = 3 }
    class Device(val name: String, val connected: Boolean, val headphones: Boolean, var battery: Int) : Alert() { override val seconds get() = 4 }
    class TimerDone(val minutes: Int) : Alert() { override val seconds get() = 12 }
    class Info(
        val icon: Glyph, val color: Int, val title: String, val text: String,
        /** Antippen (sonst nur schließen) */
        val onTap: (() -> Unit)? = null,
        /** Leuchten im Farbverlauf statt in einer Farbe */
        val glow: IntArray? = null,
        val secs: Int = 4,
    ) : Alert() { override val seconds get() = secs }

    companion object { private var nextId = 1L }
}

/** Fortschritt aus einer Mitteilung (Download, Upload, Installation …). */
class Progress(val key: String, val app: String, val appIcon: Drawable?, val title: String, val value: Float, val indeterminate: Boolean)

/** Laufender Discord-Sprachkanal, gelesen aus der Mitteilung von Discord. */
class Voice(
    val key: String,
    val channel: String,
    val server: String,
    /** Beginn in currentTimeMillis */
    val since: Long,
    val hangup: PendingIntent?,
    val mute: PendingIntent?,
    val muteLabel: String,
    val open: PendingIntent?,
    val pkg: String,
)

/** Zentrale für den Zustand der Insel. Alles läuft auf dem Haupt-Thread. */
@SuppressLint("StaticFieldLeak")
object Hub {
    lateinit var ctx: Context
        private set
    val main = Handler(Looper.getMainLooper())
    private val listeners = mutableListOf<(Change) -> Unit>()

    fun listen(l: (Change) -> Unit) { listeners += l }
    fun unlisten(l: (Change) -> Unit) { listeners -= l }
    fun emit(c: Change) {
        if (Looper.myLooper() != Looper.getMainLooper()) { main.post { emit(c) }; return }
        listeners.toList().forEach { it(c) }
    }

    // ---------------- Hinweise ----------------

    private val queue = ArrayDeque<Alert>()
    /** Der Hinweis, der gerade gezeigt wird (oder null). */
    var alert: Alert? = null
        private set
    private val alertDone = Runnable { nextAlert() }

    fun push(a: Alert) {
        if (Prefs.hidden) return
        // gleiche Mitteilung ersetzt die alte statt sich anzustellen
        if (a is Alert.Note) {
            queue.removeAll { it is Alert.Note && it.key == a.key }
            val cur = alert
            if (cur is Alert.Note && cur.key == a.key) { show(a); return }
        }
        if (alert == null) show(a) else { queue.addLast(a); if (queue.size > 6) queue.removeFirst() }
    }

    private fun show(a: Alert) {
        alert = a
        main.removeCallbacks(alertDone)
        main.postDelayed(alertDone, a.seconds * 1000L)
        if (Prefs.haptics && (a is Alert.TimerDone)) vibrate(true)
        emit(Change.ALERT)
    }

    /** Hinweis länger stehen lassen, z. B. während geantwortet wird. */
    fun holdAlert(hold: Boolean) {
        main.removeCallbacks(alertDone)
        if (!hold && alert != null) main.postDelayed(alertDone, 2500)
    }

    fun dismissAlert() { nextAlert() }

    private fun nextAlert() {
        main.removeCallbacks(alertDone)
        val n = queue.removeFirstOrNull()
        if (n != null) show(n) else { alert = null; emit(Change.ALERT) }
    }

    // ---------------- Verlauf der Mitteilungen ----------------

    val inbox = ArrayDeque<Alert.Note>()

    fun addToInbox(n: Alert.Note) {
        inbox.removeAll { it.key == n.key }
        inbox.addFirst(n)
        while (inbox.size > 40) inbox.removeLast()
        emit(Change.INBOX)
    }

    fun removeFromInbox(key: String) {
        if (inbox.removeAll { it.key == key }) emit(Change.INBOX)
    }

    // ---------------- Fortschritt ----------------

    val progress = LinkedHashMap<String, Progress>()

    fun setProgress(p: Progress?, key: String) {
        if (p == null) { if (progress.remove(key) != null) emit(Change.PROGRESS) }
        else { progress[key] = p; emit(Change.PROGRESS) }
    }

    // ---------------- Discord-Sprachkanal ----------------

    var voice: Voice? = null
        private set
    private val voiceDemoEnd = Runnable { if (voice?.key == "demo") setVoice(null) }

    fun setVoice(v: Voice?) {
        val had = voice != null
        voice = v
        main.removeCallbacks(voiceDemoEnd)
        if (v?.key == "demo") main.postDelayed(voiceDemoEnd, 40_000)
        if (v != null || had) emit(Change.VOICE)
    }

    fun clearVoice(key: String) { if (voice?.key == key) setVoice(null) }

    // ---------------- Katze (Demo) ----------------

    /** Katze kurz zeigen, auch wenn sie in den Einstellungen aus ist */
    var catDemoUntil = 0L
    val catsVisible get() = Prefs.cats || SystemClock.elapsedRealtime() < catDemoUntil

    fun demoCat() {
        catDemoUntil = SystemClock.elapsedRealtime() + 20_000
        emit(Change.SETTINGS)
        main.postDelayed({ emit(Change.SETTINGS) }, 20_100)
    }

    // ---------------- Minutentakt: Countdown, Regenwarnung ----------------

    private val minuteTick = object : Runnable {
        override fun run() {
            runCatching { Countdowns.tick() }
            runCatching { Weather.rainTick() }
            main.postDelayed(this, 60_000)
        }
    }

    fun startTicks() {
        main.removeCallbacks(minuteTick)
        main.postDelayed(minuteTick, 8_000)
    }

    fun stopTicks() { main.removeCallbacks(minuteTick) }

    // ---------------- Akku ----------------

    var batteryLevel = -1
        private set
    var charging = false
        private set

    // ---------------- Timer ----------------

    /** Ende des Timers in elapsedRealtime, 0 = aus */
    var timerEnd = 0L
        private set
    var timerPausedLeft = 0L
        private set
    var timerTotal = 0L
        private set
    private val timerTick = object : Runnable {
        override fun run() {
            if (timerEnd == 0L) return
            if (SystemClock.elapsedRealtime() >= timerEnd) { finishTimer(); return }
            emit(Change.TIMER)
            main.postDelayed(this, 250)
        }
    }

    val timerRunning get() = timerEnd != 0L
    val timerActive get() = timerEnd != 0L || timerPausedLeft > 0
    val timerLeft: Long get() = when {
        timerEnd != 0L -> (timerEnd - SystemClock.elapsedRealtime()).coerceAtLeast(0)
        else -> timerPausedLeft
    }

    fun startTimer(ms: Long) {
        timerTotal = ms
        timerPausedLeft = 0
        timerEnd = SystemClock.elapsedRealtime() + ms
        main.removeCallbacks(timerTick); main.post(timerTick)
        emit(Change.TIMER)
    }

    fun pauseTimer() {
        if (timerEnd == 0L) return
        timerPausedLeft = timerLeft; timerEnd = 0; emit(Change.TIMER)
    }

    fun resumeTimer() {
        if (timerPausedLeft <= 0) return
        timerEnd = SystemClock.elapsedRealtime() + timerPausedLeft; timerPausedLeft = 0
        main.removeCallbacks(timerTick); main.post(timerTick); emit(Change.TIMER)
    }

    fun addTimer(ms: Long) {
        when {
            timerEnd != 0L -> { timerEnd += ms; timerTotal += ms }
            timerPausedLeft > 0 -> { timerPausedLeft += ms; timerTotal += ms }
            else -> { startTimer(ms); return }
        }
        emit(Change.TIMER)
    }

    fun stopTimer() {
        timerEnd = 0; timerPausedLeft = 0; timerTotal = 0
        main.removeCallbacks(timerTick); emit(Change.TIMER)
    }

    private fun finishTimer() {
        val minutes = (timerTotal / 60000).toInt()
        stopTimer()
        push(Alert.TimerDone(minutes))
        runCatching {
            val uri = RingtoneManager.getDefaultUri(RingtoneManager.TYPE_ALARM)
                ?: RingtoneManager.getDefaultUri(RingtoneManager.TYPE_NOTIFICATION)
            RingtoneManager.getRingtone(ctx, uri)?.let { r ->
                r.play(); main.postDelayed({ runCatching { r.stop() } }, 6000)
            }
        }
        // Falls die Insel ausgeblendet ist, zusätzlich eine normale Mitteilung
        if (Prefs.hidden) runCatching {
            val nm = ctx.getSystemService(NotificationManager::class.java)
            nm.notify(7, Notification.Builder(ctx, InselApp.CH_TIMER)
                .setSmallIcon(R.drawable.ic_tile).setContentTitle("Timer abgelaufen")
                .setContentText(if (minutes > 0) "$minutes Minuten sind um" else "Die Zeit ist um")
                .setAutoCancel(true).build())
        }
    }

    // ---------------- Apps öffnen ----------------

    /** Von der Insel gesetzt: große Island schließen (z. B. nachdem eine App geöffnet wurde). */
    var onCollapse: (() -> Unit)? = null
    fun collapse() { onCollapse?.invoke() }

    /** Öffnet das Ziel einer Mitteilung. Ab Android 14 muss der Absender das Starten aus dem Hintergrund erlauben. */
    fun launch(pi: PendingIntent?): Boolean {
        if (pi == null) return false
        return runCatching {
            if (Build.VERSION.SDK_INT >= 34) {
                val o = android.app.ActivityOptions.makeBasic()
                    .setPendingIntentBackgroundActivityStartMode(android.app.ActivityOptions.MODE_BACKGROUND_ACTIVITY_START_ALLOWED)
                pi.send(ctx, 0, null, null, null, null, o.toBundle())
            } else pi.send()
        }.isSuccess
    }

    fun launchApp(pkg: String) {
        ctx.packageManager.getLaunchIntentForPackage(pkg)?.let {
            it.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK); runCatching { ctx.startActivity(it) }
        }
    }

    // ---------------- Haptik ----------------

    fun vibrate(strong: Boolean = false) {
        if (!Prefs.haptics) return
        runCatching {
            val v = ctx.getSystemService(Vibrator::class.java) ?: return
            if (strong) v.vibrate(VibrationEffect.createWaveform(longArrayOf(0, 120, 120, 120, 120, 240), -1))
            else v.vibrate(VibrationEffect.createOneShot(12, 120))
        }
    }

    // ---------------- Start ----------------

    fun init(c: Context) {
        ctx = c.applicationContext
        val f = IntentFilter().apply {
            addAction(Intent.ACTION_BATTERY_CHANGED)
            addAction(Intent.ACTION_POWER_CONNECTED)
            addAction(Intent.ACTION_POWER_DISCONNECTED)
            addAction(BluetoothDevice.ACTION_ACL_CONNECTED)
            addAction(BluetoothDevice.ACTION_ACL_DISCONNECTED)
            addAction(ACTION_BT_BATTERY)
        }
        val r = object : BroadcastReceiver() {
            override fun onReceive(context: Context, i: Intent) = onBroadcast(i)
        }
        if (Build.VERSION.SDK_INT >= 33) ctx.registerReceiver(r, f, Context.RECEIVER_EXPORTED)
        else ctx.registerReceiver(r, f)
        Prefs.onChange { emit(Change.SETTINGS) }
    }

    private const val ACTION_BT_BATTERY = "android.bluetooth.device.action.BATTERY_LEVEL_CHANGED"
    private const val EXTRA_BT_BATTERY = "android.bluetooth.device.extra.BATTERY_LEVEL"
    private var lastPlugAlert = 0L
    private val btBattery = HashMap<String, Int>()

    private fun onBroadcast(i: Intent) {
        when (i.action) {
            Intent.ACTION_BATTERY_CHANGED -> {
                val level = i.getIntExtra(BatteryManager.EXTRA_LEVEL, -1)
                val scale = i.getIntExtra(BatteryManager.EXTRA_SCALE, 100).coerceAtLeast(1)
                val status = i.getIntExtra(BatteryManager.EXTRA_STATUS, -1)
                batteryLevel = if (level >= 0) level * 100 / scale else -1
                charging = status == BatteryManager.BATTERY_STATUS_CHARGING || status == BatteryManager.BATTERY_STATUS_FULL
                emit(Change.BATTERY)
            }
            Intent.ACTION_POWER_CONNECTED, Intent.ACTION_POWER_DISCONNECTED -> {
                val plugged = i.action == Intent.ACTION_POWER_CONNECTED
                charging = plugged
                // Akkustand kommt kurz danach; kleine Pause, damit die Zahl stimmt
                if (Prefs.charging && SystemClock.elapsedRealtime() - lastPlugAlert > 1500) {
                    lastPlugAlert = SystemClock.elapsedRealtime()
                    main.postDelayed({ push(Alert.Charging(batteryLevel, plugged)) }, 250)
                }
            }
            BluetoothDevice.ACTION_ACL_CONNECTED, BluetoothDevice.ACTION_ACL_DISCONNECTED -> {
                if (!Prefs.bluetooth) return
                val d = deviceOf(i) ?: return
                val (name, phones) = describe(d) ?: return
                val connected = i.action == BluetoothDevice.ACTION_ACL_CONNECTED
                // Akkustand des Geräts kommt oft erst einen Moment später
                val a = Alert.Device(name, connected, phones, btBattery[d.address] ?: -1)
                push(a)
            }
            ACTION_BT_BATTERY -> {
                val d = deviceOf(i) ?: return
                val lvl = i.getIntExtra(EXTRA_BT_BATTERY, -1)
                if (lvl < 0) return
                btBattery[d.address] = lvl
                val cur = alert
                if (cur is Alert.Device && cur.connected && cur.battery != lvl) { cur.battery = lvl; emit(Change.ALERT) }
            }
        }
    }

    @Suppress("DEPRECATION")
    private fun deviceOf(i: Intent): BluetoothDevice? =
        if (Build.VERSION.SDK_INT >= 33) i.getParcelableExtra(BluetoothDevice.EXTRA_DEVICE, BluetoothDevice::class.java)
        else i.getParcelableExtra(BluetoothDevice.EXTRA_DEVICE)

    @SuppressLint("MissingPermission")
    private fun describe(d: BluetoothDevice): Pair<String, Boolean>? {
        if (Build.VERSION.SDK_INT >= 31 &&
            ctx.checkSelfPermission(Manifest.permission.BLUETOOTH_CONNECT) != PackageManager.PERMISSION_GRANTED
        ) return Pair("Bluetooth-Gerät", false)
        return runCatching {
            val name = (if (Build.VERSION.SDK_INT >= 30) d.alias else null) ?: d.name ?: return null
            val major = d.bluetoothClass?.majorDeviceClass
            Pair(name, major == BluetoothClass.Device.Major.AUDIO_VIDEO)
        }.getOrNull()
    }
}
