package de.sniwi.insel

import android.content.ComponentName
import android.content.Context
import android.service.quicksettings.Tile
import android.service.quicksettings.TileService

/** Schnelleinstellung: Insel ein- und ausblenden. */
class IslandTile : TileService() {
    override fun onStartListening() = update()

    override fun onClick() {
        if (!Prefs.enabled || !IslandService.running) {
            Prefs.enabled = true; Prefs.hidden = false
            InselApp.syncService(this)
        } else Prefs.hidden = !Prefs.hidden
        update()
    }

    private fun update() {
        val t = qsTile ?: return
        val on = Prefs.enabled && !Prefs.hidden && InselApp.canOverlay(this)
        t.state = if (on) Tile.STATE_ACTIVE else Tile.STATE_INACTIVE
        t.label = "Insel"
        t.updateTile()
    }

    companion object {
        fun refresh(c: Context) = runCatching { requestListeningState(c, ComponentName(c, IslandTile::class.java)) }
    }
}
