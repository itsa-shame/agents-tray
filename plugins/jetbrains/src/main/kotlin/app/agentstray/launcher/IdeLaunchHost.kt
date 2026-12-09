package app.agentstray.launcher

import app.agentstray.launcher.link.AgentTab
import app.agentstray.launcher.link.LaunchHost
import app.agentstray.launcher.link.OpenOutcome
import com.intellij.ide.impl.ProjectUtil
import com.intellij.openapi.Disposable
import com.intellij.openapi.application.ModalityState
import com.intellij.openapi.diagnostic.Logger
import com.intellij.openapi.project.Project
import com.intellij.openapi.project.ProjectManager
import com.intellij.openapi.util.Disposer
import com.intellij.openapi.wm.ToolWindowManager
import com.intellij.ui.content.Content
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asSharedFlow
import kotlinx.coroutines.flow.asStateFlow
import org.jetbrains.plugins.terminal.TerminalToolWindowFactory
import java.nio.file.InvalidPathException
import java.nio.file.Path
import java.util.concurrent.ConcurrentHashMap

/**
 * The IDE's side of the link: the open projects' folders, the agents' tabs (launch -> project and tab, until the tab
 * closes), and opening, showing and closing them on the UI thread.
 */
class IdeLaunchHost(private val opener: TabOpener, private val closer: ProjectCloser) : LaunchHost {
    private val openFolders = MutableStateFlow(emptyList<String>())
    private val closedTabs = MutableSharedFlow<String>(extraBufferCapacity = CLOSED_TABS_BUFFER)
    private val tabs = ConcurrentHashMap<String, Tab>()

    override val folders: StateFlow<List<String>> = openFolders.asStateFlow()
    override val tabClosed: Flow<String> = closedTabs.asSharedFlow()

    /**
     * Reads the open projects again, their base paths in the OS's own form (the IDE spells them with "/" on Windows too);
     * [closing] is left out (it may still be listed while it closes), and its tabs are forgotten.
     */
    fun refreshFolders(closing: Project? = null) {
        val open = ProjectManager.getInstance().openProjects.filter { it !== closing && !it.isDisposed }
        openFolders.value = open.mapNotNull { project -> project.basePath?.let(::nativePath) }.distinct()
        if (closing != null) tabs.forEach { (launch, tab) -> if (tab.project === closing) forget(launch, tab) }
    }

    override fun launches(): List<String> = tabs.keys.sorted()

    override fun runs(launch: String): Boolean = tabs[launch]?.project?.isDisposed == false

    override suspend fun open(tab: AgentTab): OpenOutcome {
        if (runs(tab.launch)) return OpenOutcome.Opened
        val project = projectOf(tab.folder) ?: return OpenOutcome.FolderNotOpen
        return try {
            onUiThread {
                when {
                    project.isDisposed -> OpenOutcome.FolderNotOpen
                    runs(tab.launch) -> OpenOutcome.Opened
                    else -> {
                        remember(tab.launch, project, opener.open(project, tab))
                        OpenOutcome.Opened
                    }
                }
            }
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            failed(tab, error)
        } catch (error: LinkageError) { // a terminal API this IDE does not have
            failed(tab, error)
        }
    }

    private fun failed(tab: AgentTab, error: Throwable): OpenOutcome {
        LOG.warn("Agents Tray: the terminal of launch ${tab.launch} did not open", error)
        return OpenOutcome.Failed(error.message ?: error.javaClass.simpleName)
    }

    override suspend fun focus(launch: String): Boolean {
        val tab = tabs[launch] ?: return false
        if (tab.project.isDisposed) return false
        // Any modality: showing a tab is harmless under a dialog, and the backend waits 3 s only.
        return onUiThread(ModalityState.any()) { show(tab) }
    }

    override suspend fun close(launch: String) {
        val tab = tabs[launch] ?: return
        if (tab.project.isDisposed) return
        val name = tab.project.name
        val closed = onUiThread { closer.close(tab.project) }
        LOG.info("Agents Tray: launch $launch " + (if (closed) "closed $name" else "could not close $name"))
    }

    private fun show(tab: Tab): Boolean {
        if (tab.project.isDisposed) return false
        ProjectUtil.focusProjectWindow(tab.project, true)
        if (tab.content != null) {
            val manager = tab.content.manager ?: return false // the tab is closing
            manager.setSelectedContent(tab.content, true)
        }
        ToolWindowManager.getInstance(tab.project).getToolWindow(TerminalToolWindowFactory.TOOL_WINDOW_ID)?.activate(null)
        return true
    }

    /** Keeps the launch until its tab is disposed (closed); a tab without content is kept until its project closes. */
    private fun remember(launch: String, project: Project, content: Content?) {
        val tab = Tab(project, content)
        tabs[launch] = tab
        if (content == null) return
        val closed = Disposable { forget(launch, tab) }
        if (!Disposer.tryRegister(content, closed)) forget(launch, tab)
    }

    private fun forget(launch: String, tab: Tab) {
        if (tabs.remove(launch, tab)) closedTabs.tryEmit(launch)
    }

    private fun projectOf(folder: String): Project? =
        ProjectManager.getInstance().openProjects.firstOrNull { !it.isDisposed && TrayFolders.samePath(it.basePath, folder) }

    private fun nativePath(path: String): String = try {
        Path.of(path).toString()
    } catch (error: InvalidPathException) {
        path
    }

    private class Tab(val project: Project, val content: Content?)

    private companion object {
        const val CLOSED_TABS_BUFFER = 64
        val LOG = Logger.getInstance(IdeLaunchHost::class.java)
    }
}
