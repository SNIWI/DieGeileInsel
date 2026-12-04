package de.sniwi.insel

import android.app.Application
import android.app.NotificationChannel
import android.app.NotificationManager
import android.content.Context
import android.content.Intent
import android.os.Build
import android.provider.Settings

class InselApp : Application() {
    override fun onCreate() {
        super.onCreate()
        app = this
        Prefs.init(this)
        Hub.init(this)
        val nm = getSystemService(NotificationManager::class.java)
        nm.createNotificationChannel(
            NotificationChannel(CH_SERVICE, "Insel läuft", NotificationManager.IMPORTANCE_MIN).apply {
                description = "Dauerhafte Mitteilung, damit Android die Insel nicht beendet"
                setShowBadge(false)
            }
        )
        nm.createNotificationChannel(
            NotificationChannel(CH_TIMER, "Timer", NotificationManager.IMPORTANCE_HIGH).apply {
                description = "Meldet, wenn ein Timer der Insel abgelaufen ist"
            }
        )
    }

    companion object {
        const val CH_SERVICE = "insel_dienst"
        const val CH_TIMER = "insel_timer"
        lateinit var app: InselApp
            private set

        fun canOverlay(c: Context) = Settings.canDrawOverlays(c)

        fun hasNotificationAccess(c: Context): Boolean {
            val flat = Settings.Secure.getString(c.contentResolver, "enabled_notification_listeners") ?: return false
            return flat.split(':').any { it.startsWith(c.packageName + "/") }
        }

        /** Startet oder stoppt den Inseldienst passend zur Einstellung. */
        fun syncService(c: Context) {
            val i = Intent(c, IslandService::class.java)
            if (Prefs.enabled && canOverlay(c)) {
                if (Build.VERSION.SDK_INT >= 26) c.startForegroundService(i) else c.startService(i)
            } else {
                c.stopService(i)
            }
        }
    }
}
