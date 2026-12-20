package de.sniwi.insel

import android.app.Notification
import android.content.ComponentName
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.drawable.Icon
import android.os.Build
import android.service.notification.NotificationListenerService
import android.service.notification.StatusBarNotification

/** Liest Mitteilungen und Mediensitzungen aller Apps. */
class NotifyListener : NotificationListenerService() {

    override fun onListenerConnected() {
        instance = this
        Media.attach(this, ComponentName(this, NotifyListener::class.java))
        runCatching { activeNotifications?.forEach { handle(it, posted = false) } }
    }

    override fun onListenerDisconnected() {
        instance = null
        Media.detach()
    }

    override fun onNotificationPosted(sbn: StatusBarNotification) = handle(sbn, posted = true)

    override fun onNotificationRemoved(sbn: StatusBarNotification) {
        Hub.clearVoice(sbn.key)
        Hub.setProgress(null, sbn.key)
        Hub.removeFromInbox(sbn.key)
    }

    private fun handle(sbn: StatusBarNotification, posted: Boolean) {
        if (sbn.packageName == packageName) return
        val n = sbn.notification ?: return
        val ex = n.extras ?: return

        // Musik läuft über die Mediensitzung, nicht über die Mitteilung
        if (ex.containsKey(Notification.EXTRA_MEDIA_SESSION)) { Media.refresh(); return }
        val template = ex.getString(Notification.EXTRA_TEMPLATE) ?: ""
        if (template.contains("MediaStyle")) return

        // Discord: laufender Sprachkanal aus der dauerhaften Mitteilung
        if (Discord.isDiscord(sbn.packageName)) {
            val v = Discord.voiceOf(sbn, n)
            if (v != null) { if (Prefs.discordVoice) Hub.setVoice(v) else Hub.clearVoice(sbn.key); return }
            Hub.clearVoice(sbn.key)
        }

        // Fortschritt (Downloads, Uploads, Installationen)
        val max = ex.getInt(Notification.EXTRA_PROGRESS_MAX, 0)
        val indet = ex.getBoolean(Notification.EXTRA_PROGRESS_INDETERMINATE, false)
        if (max > 0 || indet) {
            if (Prefs.progress) {
                val p = ex.getInt(Notification.EXTRA_PROGRESS, 0)
                Hub.setProgress(
                    Progress(sbn.key, Apps.label(sbn.packageName), appIcon(sbn), titleOf(n), if (max > 0) p / max.toFloat() else 0f, indet),
                    sbn.key
                )
            }
            return
        } else Hub.setProgress(null, sbn.key)

        if (!posted) return
        if (n.flags and Notification.FLAG_GROUP_SUMMARY != 0) return
        if (n.flags and Notification.FLAG_ONGOING_EVENT != 0) return
        if (n.flags and Notification.FLAG_FOREGROUND_SERVICE != 0) return
        if (n.category == Notification.CATEGORY_TRANSPORT || n.category == Notification.CATEGORY_SERVICE ||
            n.category == Notification.CATEGORY_PROGRESS || n.category == Notification.CATEGORY_SYSTEM) return
        if (!Prefs.notifications || sbn.packageName in Prefs.mutedApps) return

        val title = titleOf(n)
        val text = textOf(n)
        if (title.isBlank() && text.isBlank()) return
        // Android schickt dieselbe Mitteilung oft mehrfach (nur Uhrzeit geändert): nur echte Neuigkeiten zeigen
        val sig = sbn.key + "|" + title + "|" + text
        if (sig == lastSig) return
        lastSig = sig
        if (n.flags and Notification.FLAG_ONLY_ALERT_ONCE != 0 && Hub.inbox.any { it.key == sbn.key }) {
            // nur still im Verlauf aktualisieren
            Hub.addToInbox(note(sbn, n, title, text)); return
        }

        val note = note(sbn, n, title, text)
        Hub.addToInbox(note)
        Hub.push(note)
    }

    private var lastSig = ""

    private fun note(sbn: StatusBarNotification, n: Notification, title: String, text: String): Alert.Note {
        val reply = n.actions?.firstOrNull { a -> a.remoteInputs?.any { it.allowFreeFormInput } == true }
        val pic = n.getLargeIcon()?.let { iconBitmap(it) }
        return Alert.Note(
            key = sbn.key,
            pkg = sbn.packageName,
            app = Apps.label(sbn.packageName),
            appIcon = appIcon(sbn),
            title = title,
            text = if (Prefs.notifyPreview) text else "Neue Mitteilung",
            picture = pic,
            open = n.contentIntent,
            reply = reply,
            color = n.color,
            logo = if (Discord.isDiscord(sbn.packageName)) Glyph.DISCORD else null,
            logoColor = Discord.BLURPLE,
        )
    }

    private fun appIcon(sbn: StatusBarNotification) =
        runCatching { packageManager.getApplicationIcon(sbn.packageName) }.getOrNull()

    private fun iconBitmap(i: Icon): Bitmap? = runCatching {
        val d = i.loadDrawable(this) ?: return null
        val s = 96
        val b = Bitmap.createBitmap(s, s, Bitmap.Config.ARGB_8888)
        d.setBounds(0, 0, s, s); d.draw(Canvas(b)); b
    }.getOrNull()

    companion object {
        var instance: NotifyListener? = null
            private set

        fun titleOf(n: Notification): String {
            val ex = n.extras
            return (ex.getCharSequence(Notification.EXTRA_CONVERSATION_TITLE)
                ?: ex.getCharSequence(Notification.EXTRA_TITLE_BIG)
                ?: ex.getCharSequence(Notification.EXTRA_TITLE))?.toString()?.trim() ?: ""
        }

        fun textOf(n: Notification): String {
            val ex = n.extras
            // Chats: letzte Nachricht mit Absender
            if (Build.VERSION.SDK_INT >= 24) {
                val msgs = ex.getParcelableArray(Notification.EXTRA_MESSAGES)
                if (!msgs.isNullOrEmpty()) {
                    val last = msgs.last() as? android.os.Bundle
                    val t = last?.getCharSequence("text")?.toString()
                    val who = last?.getCharSequence("sender")?.toString()
                    val conv = ex.getCharSequence(Notification.EXTRA_CONVERSATION_TITLE)
                    if (t != null) return if (conv != null && who != null) "$who: $t" else t
                }
            }
            return (ex.getCharSequence(Notification.EXTRA_BIG_TEXT)
                ?: ex.getCharSequence(Notification.EXTRA_TEXT)
                ?: ex.getCharSequence(Notification.EXTRA_SUB_TEXT))?.toString()?.trim() ?: ""
        }
    }
}
