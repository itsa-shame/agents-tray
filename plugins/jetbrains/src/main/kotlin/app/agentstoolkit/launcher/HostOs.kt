package app.agentstoolkit.launcher

import java.util.Locale

/** The OS family as the tray's backend tells them apart: where its data folder and channel are, whether paths ignore case. */
enum class HostOs {
    WINDOWS,
    MAC,

    /** Linux and any other Unix. */
    LINUX;

    /** Whether two paths that differ only in case name the same folder (Windows and macOS file systems by default). */
    val ignoresPathCase: Boolean get() = this != LINUX

    companion object {
        /** The OS this IDE runs on. */
        fun current(): HostOs = of(System.getProperty("os.name"))

        /** The family of a Java `os.name` ("Windows 11", "Mac OS X", "Linux"). */
        fun of(osName: String?): HostOs {
            val name = osName.orEmpty().lowercase(Locale.ROOT)
            return when {
                name.startsWith("windows") -> WINDOWS
                name.startsWith("mac") -> MAC
                else -> LINUX
            }
        }
    }
}
