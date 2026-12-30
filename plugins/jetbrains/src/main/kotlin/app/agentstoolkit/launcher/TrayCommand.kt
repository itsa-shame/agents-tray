package app.agentstoolkit.launcher

import java.nio.file.Path
import java.util.Locale

/**
 * What the tray may ask the plugin to run (docs/protocol/ide-helpers.md, `ide.open`): its own CLI, by an absolute path,
 * with `run`, for a launch id. Nothing else, so a message on the channel cannot make the IDE run another program.
 */
object TrayCommand {
    private val CLI_NAMES = setOf("agents-toolkit-cli", "agents-toolkit-cli.exe")
    private val LAUNCH_ID = Regex("[0-9a-f]{32}")

    /** Whether [value] is a launch id: 32 lower-case hex digits. */
    fun isLaunchId(value: String?): Boolean = value != null && LAUNCH_ID.matches(value)

    /** Whether [command] runs the tray's CLI (an absolute path, any case of its name) with `run`. */
    fun isTrayRun(command: List<String>): Boolean {
        if (command.size < 2 || command[1] != "run") return false
        return try {
            val program = Path.of(command[0])
            val name = program.fileName
            program.isAbsolute && name != null && name.toString().lowercase(Locale.ROOT) in CLI_NAMES
        } catch (error: RuntimeException) {
            false // not a path on this OS (InvalidPathException)
        }
    }
}
