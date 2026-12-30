package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.openapi.Disposable
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Disposer
import com.intellij.terminal.ui.TerminalWidget
import com.intellij.ui.content.Content
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Deferred
import org.jetbrains.plugins.terminal.LocalTerminalDirectRunner
import org.jetbrains.plugins.terminal.ShellStartupOptions
import org.jetbrains.plugins.terminal.TerminalTabState
import org.jetbrains.plugins.terminal.TerminalToolWindowManager

/**
 * The classic terminal's tab (every IDE from 2024.3 on has it): a session of a [OneShotTerminalRunner], so the tab is not
 * restored when the project opens again and its process starts at once, closed by a termination callback when the
 * process ends. UI thread.
 */
object ClassicTerminal {
    /**
     * Opens the tab: its content and the start of its process (the widget's connection to it). A tab that cannot be
     * found in the tool window has neither: its process starts anyway, so it counts as started.
     */
    fun open(project: Project, tab: AgentTab): OpenedTab {
        val manager = TerminalToolWindowManager.getInstance(project)
        val runner = OneShotTerminalRunner(project)
        val state = TerminalTabState().apply {
            myTabName = tab.tabTitle
            myWorkingDirectory = tab.folder
            myShellCommand = ArrayList(tab.command) // the terminal's own copy: it may edit the list
        }
        manager.createNewSession(runner, state)

        val content = manager.toolWindow?.contentManager?.contentsRecursively
            ?.firstOrNull { TerminalToolWindowManager.getRunnerByContent(it) === runner }
        val widget = content?.let { TerminalToolWindowManager.findWidgetByContent(it) }
        if (content == null || widget == null) return OpenedTab(content, CompletableDeferred(Unit))
        closeWhenDone(project, manager, content, widget)
        return OpenedTab(content, startOf(widget, content))
    }

    private fun closeWhenDone(project: Project, manager: TerminalToolWindowManager, content: Content, widget: TerminalWidget) {
        widget.addTerminationCallback({
            ApplicationManager.getApplication().invokeLater {
                if (!project.isDisposed && content.manager != null) manager.closeTab(content)
            }
        }, content)
    }

    /** Completes once the widget is connected to the started process; cancelled when the tab closes before. */
    private fun startOf(widget: TerminalWidget, content: Content): Deferred<Unit> {
        val started = CompletableDeferred<Unit>()
        widget.ttyConnectorAccessor.executeWithTtyConnector { started.complete(Unit) }
        if (!Disposer.tryRegister(content, Disposable { started.cancel() })) started.cancel()
        return started
    }
}

/**
 * The classic terminal's local runner for an agent's tab. Its sessions are not persistent: the terminal leaves them out
 * of the tabs it saves (TerminalArrangementManager), so it does not re-create them, re-running the agent, when the
 * project opens again. Its sessions start at once: the classic terminal starts a new tab's session only when the tab is
 * first shown, and of several tabs opened at once, each taking the focus from the one before, one that never got on
 * screen would never start its agent (the terminal waits up to 2 s for the tab's size, then takes 80x24).
 */
class OneShotTerminalRunner(project: Project) : LocalTerminalDirectRunner(project) {
    override fun isTerminalSessionPersistent(): Boolean = false

    override fun startShellTerminalWidget(
        parent: Disposable,
        startupOptions: ShellStartupOptions,
        deferSessionStartUntilUiShown: Boolean,
    ): TerminalWidget = super.startShellTerminalWidget(parent, startupOptions, false)
}
