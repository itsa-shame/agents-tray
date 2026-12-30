package app.agentstoolkit.launcher

import org.jetbrains.plugins.terminal.TerminalToolWindowManager

/**
 * Finds the terminal plugin's classes by name: from this plugin's loader, else the terminal plugin's own (its content
 * modules, such as the reworked terminal's frontend, may have loaders of their own), else the thread's.
 */
object TerminalClasses {
    /** The class; null when no loader has it (this IDE's terminal has no such API). */
    fun find(name: String): Class<*>? {
        val loaders = listOf(
            TerminalClasses::class.java.classLoader,
            TerminalToolWindowManager::class.java.classLoader,
            Thread.currentThread().contextClassLoader,
        )
        for (loader in loaders) {
            if (loader == null) continue
            try {
                return Class.forName(name, true, loader)
            } catch (error: ClassNotFoundException) {
                // try the next loader
            } catch (error: LinkageError) {
                // try the next loader
            }
        }
        return null
    }
}
