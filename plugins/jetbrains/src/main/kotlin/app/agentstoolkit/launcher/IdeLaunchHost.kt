package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import app.agentstoolkit.launcher.link.LaunchHost
import app.agentstoolkit.launcher.link.OpenOutcome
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
import kotlinx.coroutines.Deferred
import kotlinx.coroutines.delay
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
 * closes), and opening, showing and closing them on the UI thread. A tab counts as opened once its process started.
 */
class IdeLaunchHost(
    private val opener: TabOpener,
    private val closer: ProjectCloser,
    private val timing: OpenTiming = OpenTiming(),
) : LaunchHost {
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

    /** Opens the launch's tab, or joins the one it has (a request again), and answers once the tab's process started. */
    override suspend fun open(tab: AgentTab): OpenOutcome {
        val existing = tabs[tab.launch]
        if (existing != null && !existing.project.isDisposed) return settle(tab.launch, existing)
        val project = projectOf(tab.folder) ?: return OpenOutcome.FolderNotOpen
        return when (val attempt = openWhenReady(project, tab)) {
            is Attempt.Opened -> settle(tab.launch, attempt.tab)
            is Attempt.Ended -> attempt.outcome
        }
    }

    /** Tries on the UI thread until the project's terminal takes the tab (a project still opening may not yet). */
    private suspend fun openWhenReady(project: Project, tab: AgentTab): Attempt {
        repeat(timing.readyTries) { tried ->
            if (tried > 0) delay(timing.readyPoll)
            tryOpen(project, tab)?.let { return it }
        }
        return Attempt.Ended(OpenOutcome.Failed("The terminal of ${project.name} is not ready"))
    }

    /** One try: the launch's tab (opened now, or already), the end of the request, or null while the terminal is not ready. */
    private suspend fun tryOpen(project: Project, tab: AgentTab): Attempt? = try {
        onUiThread {
            val existing = tabs[tab.launch]
            when {
                project.isDisposed -> Attempt.Ended(OpenOutcome.FolderNotOpen)
                existing != null -> Attempt.Opened(existing)
                !opener.ready(project) -> null
                else -> Attempt.Opened(remember(tab.launch, project, opener.open(project, tab)))
            }
        }
    } catch (error: CancellationException) {
        throw error
    } catch (error: Exception) {
        Attempt.Ended(failed(tab, error))
    } catch (error: LinkageError) { // a terminal API this IDE does not have
        Attempt.Ended(failed(tab, error))
    }

    /** Opened once the tab's process runs; else the launch is forgotten without a report (the backend never had it). */
    private suspend fun settle(launch: String, tab: Tab): OpenOutcome {
        val problem = startProblem(tab.started, timing.startTimeout) ?: return OpenOutcome.Opened
        tabs.remove(launch, tab)
        return OpenOutcome.Failed(problem)
    }

    private fun failed(tab: AgentTab, error: Throwable): OpenOutcome {
        LOG.warn("Agents Toolkit: the terminal of launch ${tab.launch} did not open", error)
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
        LOG.info("Agents Toolkit: launch $launch " + (if (closed) "closed $name" else "could not close $name"))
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
    private fun remember(launch: String, project: Project, opened: OpenedTab): Tab {
        val tab = Tab(project, opened.content, opened.started)
        tabs[launch] = tab
        val content = opened.content ?: return tab
        val closed = Disposable { forget(launch, tab) }
        if (!Disposer.tryRegister(content, closed)) forget(launch, tab)
        return tab
    }

    /** Forgets the launch; its closing is reported when its process had started (else the backend never had it). */
    private fun forget(launch: String, tab: Tab) {
        if (tabs.remove(launch, tab) && tab.hasStarted()) closedTabs.tryEmit(launch)
    }

    private fun projectOf(folder: String): Project? =
        ProjectManager.getInstance().openProjects.firstOrNull { !it.isDisposed && TrayFolders.samePath(it.basePath, folder) }

    private fun nativePath(path: String): String = try {
        Path.of(path).toString()
    } catch (error: InvalidPathException) {
        path
    }

    private class Tab(val project: Project, val content: Content?, val started: Deferred<*>) {
        /** Whether its process started (and maybe ended since). */
        fun hasStarted(): Boolean = started.isCompleted && !started.isCancelled
    }

    /** How a try to open a tab went: the launch's tab, or the request's end. */
    private sealed interface Attempt {
        class Opened(val tab: Tab) : Attempt

        class Ended(val outcome: OpenOutcome) : Attempt
    }

    private companion object {
        const val CLOSED_TABS_BUFFER = 64
        val LOG = Logger.getInstance(IdeLaunchHost::class.java)
    }
}
