package app.agentstoolkit.launcher.link

import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.StateFlow

/** An agent's tab to open: the launch, the folder (an open project's), the tab's title and the command it runs. */
data class AgentTab(val launch: String, val folder: String, val title: String, val command: List<String>) {
    /** The tab's title: the tray's, else a plain one. */
    val tabTitle: String get() = title.ifBlank { "Agent" }
}

/** How an `ide.open` went. */
sealed interface OpenOutcome {
    /** The tab exists (it opened now, or ran already). */
    data object Opened : OpenOutcome

    /** No open project has the folder (any more). */
    data object FolderNotOpen : OpenOutcome

    /** The IDE could not open the terminal. */
    data class Failed(val message: String) : OpenOutcome
}

/** What the link needs from the IDE: its folders, the agents' tabs, and opening, showing and closing them. */
interface LaunchHost {
    /** The open projects' base paths; a new list whenever a project opens or closes. */
    val folders: StateFlow<List<String>>

    /** The launch of every agent tab that closes (its process ended, the user closed it, its project closed). */
    val tabClosed: Flow<String>

    /** The launches whose tabs are open. */
    fun launches(): List<String>

    /** Whether launch [launch]'s tab is open here. */
    fun runs(launch: String): Boolean

    /** Opens the tab of a checked request (its launch an id, its command the tray's CLI). */
    suspend fun open(tab: AgentTab): OpenOutcome

    /** Shows the launch's tab and brings its window forward; false for a launch whose tab is not open here. */
    suspend fun focus(launch: String): Boolean

    /** Closes the window of the launch's project, its tabs with it. */
    suspend fun close(launch: String)
}

/** Who this helper is, for `ide.attach`. */
data class AttachInfo(val app: String, val pid: Long, val plugin: String, val ide: String)
