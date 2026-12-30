package app.agentstoolkit.launcher

import java.nio.file.Files
import java.nio.file.Path
import java.util.Locale

/** The tray's data folder and this IDE's launch method code, as the tray's backend spells them. */
object TrayFolders {
    /** Set by the tray when it starts the IDE with a data folder of its own (tests, portable installs). */
    const val DATA_VARIABLE = "AGENTS_TOOLKIT_DATA"

    private const val FOLDER = "AgentsToolkit"

    /** The folder's name until 0.13.0: one an older version made is used while there is no new one. */
    const val OLD_FOLDER = "AgentsTray"

    /** product-info.json's productCode -> the tray's code (LaunchAppIds.JetBrains in the backend). */
    private val PRODUCTS = mapOf(
        "RD" to "rider", "IU" to "idea", "IC" to "idea", "IE" to "idea",
        "WS" to "webstorm", "PY" to "pycharm", "PC" to "pycharm", "PE" to "pycharm",
        "CL" to "clion", "GO" to "goland", "PS" to "phpstorm", "RM" to "rubymine",
        "RR" to "rustrover", "DB" to "datagrip", "DS" to "dataspell", "QA" to "aqua",
    )

    /** The tray's code of an IDE product ("RD" -> "rider"); an unknown product gets "jetbrains-" and its code. */
    fun appId(productCode: String?): String {
        val code = productCode.orEmpty().trim().uppercase(Locale.ROOT)
        return PRODUCTS[code] ?: ("jetbrains-" + code.lowercase(Locale.ROOT))
    }

    /** The tray's data folder for this IDE's process. */
    fun dataFolder(): Path = dataFolder(HostOs.current(), System::getenv, System.getProperty("user.home"))

    /**
     * AGENTS_TOOLKIT_DATA when the tray set it, else its place per OS (the backend's AppPaths): %LOCALAPPDATA%\AgentsToolkit,
     * ~/Library/Application Support/AgentsToolkit, $XDG_DATA_HOME/AgentsToolkit (an absolute one) or ~/.local/share/AgentsToolkit.
     */
    fun dataFolder(
        os: HostOs,
        environment: (String) -> String?,
        home: String,
        exists: (Path) -> Boolean = { Files.isDirectory(it) },
    ): Path {
        val set = environment(DATA_VARIABLE)
        if (!set.isNullOrEmpty()) return Path.of(set)

        val user = Path.of(home)
        val place = when (os) {
            HostOs.WINDOWS -> {
                val local = environment("LOCALAPPDATA")
                if (!local.isNullOrEmpty()) Path.of(local) else user.resolve("AppData").resolve("Local")
            }
            HostOs.MAC -> user.resolve("Library").resolve("Application Support")
            HostOs.LINUX -> {
                // The XDG spec ignores a relative value; on Unix an absolute path starts with "/".
                val xdg = environment("XDG_DATA_HOME")
                if (!xdg.isNullOrEmpty() && xdg.startsWith("/")) Path.of(xdg) else user.resolve(".local").resolve("share")
            }
        }
        val folder = place.resolve(FOLDER)
        val old = place.resolve(OLD_FOLDER)
        return if (!exists(folder) && exists(old)) old else folder
    }

    /** Whether two folders are the same one: normalized, without trailing separators, case aside on Windows and macOS. */
    fun samePath(a: String?, b: String?, os: HostOs = HostOs.current()): Boolean {
        if (a == null || b == null) return false
        val left = normalize(a)
        val right = normalize(b)
        return if (os.ignoresPathCase) left.equals(right, ignoreCase = true) else left == right
    }

    private fun normalize(path: String): String {
        val text = try {
            Path.of(path).toAbsolutePath().normalize().toString()
        } catch (error: RuntimeException) {
            path // not a path here (InvalidPathException): compared as written
        }
        var end = text.length
        while (end > 1 && (text[end - 1] == '/' || text[end - 1] == '\\')) end--
        return text.substring(0, end)
    }
}
