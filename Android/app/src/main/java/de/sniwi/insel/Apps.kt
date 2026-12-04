package de.sniwi.insel

/** Namen von Apps, zwischengespeichert. */
object Apps {
    private val cache = HashMap<String, String>()

    @Suppress("DEPRECATION")
    fun label(pkg: String): String = cache.getOrPut(pkg) {
        runCatching {
            val pm = Hub.ctx.packageManager
            pm.getApplicationLabel(pm.getApplicationInfo(pkg, 0)).toString()
        }.getOrDefault(pkg)
    }
}
