package app.agentstray.launcher

import app.agentstray.launcher.link.AgentTab
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import com.intellij.ui.content.Content
import org.jetbrains.plugins.terminal.LocalTerminalDirectRunner
import org.jetbrains.plugins.terminal.TerminalTabState
import org.jetbrains.plugins.terminal.TerminalToolWindowManager

/**
 * The classic terminal's tab (every IDE from 2024.3 on has it): a session of a [OneShotTerminalRunner], so the tab is not
 * restored when the project opens again, closed by a termination callback when the process ends. UI thread.
 */
object ClassicTerminal {
    /** Opens the tab and returns its content; null when it cannot be found in the tool window (no callback then). */
    fun open(project: Project, tab: AgentTab): Content? {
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
        if (content != null) closeWhenDone(project, manager, content)
        return content
    }

    private fun closeWhenDone(project: Project, manager: TerminalToolWindowManager, content: Content) {
        val widget = TerminalToolWindowManager.findWidgetByContent(content) ?: return
        widget.addTerminationCallback({
            ApplicationManager.getApplication().invokeLater {
                if (!project.isDisposed && content.manager != null) manager.closeTab(content)
            }
        }, content)
    }
}

/**
 * The classic terminal's local runner for an agent's tab. Its sessions are not persistent: the terminal leaves them out
 * of the tabs it saves (TerminalArrangementManager), so it does not re-create them, re-running the agent, when the
 * project opens again.
 */
class OneShotTerminalRunner(project: Project) : LocalTerminalDirectRunner(project) {
    override fun isTerminalSessionPersistent(): Boolean = false
}
