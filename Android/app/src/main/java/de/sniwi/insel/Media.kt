package de.sniwi.insel

import android.content.ComponentName
import android.content.Context
import android.graphics.Bitmap
import android.graphics.Color
import android.graphics.drawable.Drawable
import android.media.MediaMetadata
import android.media.session.MediaController
import android.media.session.MediaSessionManager
import android.media.session.PlaybackState
import android.os.SystemClock

/**
 * Beobachtet die Mediensitzungen aller Apps (Spotify, YouTube, Browser …).
 * Geht nur mit Mitteilungszugriff, darum startet es aus dem NotifyListener.
 */
object Media {
    var controller: MediaController? = null
        private set
    var title = ""; private set
    var artist = ""; private set
    var album = ""; private set
    var art: Bitmap? = null; private set
    var accent = Color.rgb(48, 209, 88); private set
    var appName = ""; private set
    var appIcon: Drawable? = null; private set
    var playing = false; private set
    var duration = 0L; private set
    private var position = 0L
    private var positionAt = 0L
    private var speed = 1f
    /** Richtung des letzten Songwechsels für die Animation: 1 weiter, -1 zurück */
    var lastSkip = 1; private set
    var songId = 0; private set

    /** Beispielsong für Demos und Einführung (ohne echte Mediensitzung) */
    var demo = false; private set
    private val demoEnd = Runnable { stopDemo() }

    val hasMedia get() = (controller != null || demo) && title.isNotEmpty()

    val positionNow: Long get() {
        if (!playing) return position
        val p = position + ((SystemClock.elapsedRealtime() - positionAt) * speed).toLong()
        return if (duration > 0) p.coerceIn(0, duration) else p
    }

    private var msm: MediaSessionManager? = null
    private var component: ComponentName? = null
    private val sessionsListener = MediaSessionManager.OnActiveSessionsChangedListener { list -> pick(list ?: emptyList()) }
    private val callback = object : MediaController.Callback() {
        override fun onMetadataChanged(metadata: MediaMetadata?) = read()
        override fun onPlaybackStateChanged(state: PlaybackState?) {
            read()
            // spielt eine andere Sitzung jetzt? dann zu ihr wechseln
            refresh()
        }
        override fun onSessionDestroyed() = refresh()
    }

    fun attach(c: Context, listener: ComponentName) {
        component = listener
        msm = c.getSystemService(MediaSessionManager::class.java)
        runCatching {
            msm?.addOnActiveSessionsChangedListener(sessionsListener, listener, Hub.main)
            refresh()
        }
    }

    fun detach() {
        runCatching { msm?.removeOnActiveSessionsChangedListener(sessionsListener) }
        controller?.unregisterCallback(callback)
        controller = null
        clear()
    }

    fun refresh() {
        val m = msm ?: return
        val list = runCatching { m.getActiveSessions(component) }.getOrNull() ?: return
        pick(list)
    }

    private fun pick(list: List<MediaController>) {
        if (demo && list.none { it.playbackState?.state == PlaybackState.STATE_PLAYING }) return
        if (demo) endDemoQuietly()
        // spielende Sitzung zuerst, sonst die aktuelle behalten, sonst die erste
        val playingOne = list.firstOrNull { it.playbackState?.state == PlaybackState.STATE_PLAYING }
        val keep = list.firstOrNull { it.sessionToken == controller?.sessionToken }
        val next = playingOne ?: keep ?: list.firstOrNull()
        if (next?.sessionToken != controller?.sessionToken) {
            controller?.unregisterCallback(callback)
            controller = next
            next?.registerCallback(callback, Hub.main)
            appIcon = next?.let { runCatching { Hub.ctx.packageManager.getApplicationIcon(it.packageName) }.getOrNull() }
            appName = next?.let { Apps.label(it.packageName) } ?: ""
        }
        read()
    }

    /** Beispielsong mit Songtext starten (läuft 90 Sekunden oder bis echte Musik spielt). */
    fun startDemo() {
        demo = true
        title = Lyrics.DEMO_TITLE; artist = Lyrics.DEMO_ARTIST; album = "Beispiele"
        val a = Schemes.demoArt()
        art = a; accent = Colors.accentOf(a)
        appName = "Beispiel"; appIcon = null
        playing = true; duration = 62_000
        position = 0; positionAt = SystemClock.elapsedRealtime(); speed = 1f
        songId++; lastSkip = 1
        Lyrics.put(title, artist, Lyrics.DEMO_LRC)
        Hub.main.removeCallbacks(demoEnd); Hub.main.postDelayed(demoEnd, 90_000)
        Hub.emit(Change.MEDIA)
    }

    fun stopDemo() {
        if (!demo) return
        endDemoQuietly()
        title = ""; artist = ""; art = null; playing = false; duration = 0
        Hub.emit(Change.MEDIA)
        refresh()
    }

    private fun endDemoQuietly() {
        demo = false
        Hub.main.removeCallbacks(demoEnd)
        // echte Sitzung neu einlesen
        val c = controller
        controller = null
        c?.unregisterCallback(callback)
    }

    private fun clear() {
        title = ""; artist = ""; album = ""; art = null; playing = false; duration = 0
        Hub.emit(Change.MEDIA)
    }

    private fun read() {
        if (demo) return
        val c = controller ?: return clear()
        val md = c.metadata
        val st = c.playbackState
        val newTitle = md?.getString(MediaMetadata.METADATA_KEY_TITLE)
            ?: md?.getString(MediaMetadata.METADATA_KEY_DISPLAY_TITLE) ?: ""
        val newArtist = md?.getString(MediaMetadata.METADATA_KEY_ARTIST)
            ?: md?.getString(MediaMetadata.METADATA_KEY_ALBUM_ARTIST)
            ?: md?.getString(MediaMetadata.METADATA_KEY_DISPLAY_SUBTITLE) ?: ""
        if (newTitle != title || newArtist != artist) {
            songId++
            val newArt = md?.getBitmap(MediaMetadata.METADATA_KEY_ALBUM_ART)
                ?: md?.getBitmap(MediaMetadata.METADATA_KEY_ART)
                ?: md?.getBitmap(MediaMetadata.METADATA_KEY_DISPLAY_ICON)
            art = newArt
            accent = newArt?.let { Colors.accentOf(it) } ?: Color.rgb(48, 209, 88)
        } else if (art == null) {
            md?.getBitmap(MediaMetadata.METADATA_KEY_ALBUM_ART)?.let { art = it; accent = Colors.accentOf(it) }
        }
        title = newTitle
        artist = newArtist
        album = md?.getString(MediaMetadata.METADATA_KEY_ALBUM) ?: ""
        duration = md?.getLong(MediaMetadata.METADATA_KEY_DURATION)?.coerceAtLeast(0) ?: 0
        playing = st?.state == PlaybackState.STATE_PLAYING || st?.state == PlaybackState.STATE_BUFFERING
        if (st != null) {
            position = st.position.coerceAtLeast(0)
            positionAt = if (st.lastPositionUpdateTime > 0) st.lastPositionUpdateTime else SystemClock.elapsedRealtime()
            speed = if (st.playbackSpeed == 0f) 1f else st.playbackSpeed
        }
        Hub.emit(Change.MEDIA)
    }

    // --- Steuerung ---
    fun playPause() {
        if (demo) { position = positionNow; positionAt = SystemClock.elapsedRealtime(); playing = !playing; Hub.emit(Change.MEDIA); return }
        val t = controller?.transportControls ?: return
        if (playing) t.pause() else t.play()
        Hub.vibrate()
    }
    fun next() { if (demo) { seekTo(0); return }; lastSkip = 1; controller?.transportControls?.skipToNext(); Hub.vibrate() }
    fun previous() {
        if (demo) { seekTo(0); return }
        lastSkip = -1
        // wie bei Apple: nach 3 Sekunden springt „Zurück“ zum Liedanfang
        if (positionNow > 3000) controller?.transportControls?.seekTo(0)
        else controller?.transportControls?.skipToPrevious()
        Hub.vibrate()
    }
    fun seekTo(ms: Long) {
        if (demo) { position = ms.coerceIn(0, duration); positionAt = SystemClock.elapsedRealtime(); Hub.emit(Change.MEDIA); return }
        controller?.transportControls?.seekTo(ms)
    }
    fun open() {
        if (demo) return
        val c = controller ?: return
        if (!Hub.launch(c.sessionActivity)) Hub.launchApp(c.packageName)
    }
}
