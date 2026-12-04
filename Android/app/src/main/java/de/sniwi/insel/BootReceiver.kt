package de.sniwi.insel

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent

/** Startet die Insel nach dem Neustart und nach einem Update. */
class BootReceiver : BroadcastReceiver() {
    override fun onReceive(c: Context, i: Intent) {
        runCatching { InselApp.syncService(c) }
    }
}
