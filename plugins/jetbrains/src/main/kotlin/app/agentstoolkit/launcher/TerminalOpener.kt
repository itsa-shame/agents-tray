package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.openapi.diagnostic.Logger
import com.intellij.openapi.project.Project
import com.intellij.openapi.wm.ToolWindowManager
import org.jetbrains.plugins.terminal.TerminalToolWindowFactory

/**
 * The agents' tabs in the terminal tool window. A tab runs the command directly (no shell), in its folder, focused,
 * starts its process at once (not when the tab is first shown, which a tab opened behind another would wait for),
 * closes when the process ends, and is never kept for the IDE's next start (a restart must not start the agent again):
 * the reworked terminal's builder where it can promise that ([ReworkedTerminal], 2026.3 and later), else the classic
 * terminal's session ([ClassicTerminal]).
 */
object TerminalOpener : TabOpener {
    private val LOG = Logger.getInstance(TerminalOpener::class.java)

    /** Both terminals add their tabs to the terminal tool window, which a project that is still opening may not have yet. */
    override fun ready(project: Project): Boolean =
        ToolWindowManager.getInstance(project).getToolWindow(TerminalToolWindowFactory.TOOL_WINDOW_ID) != null

    override fun open(project: Project, tab: AgentTab): OpenedTab {
        val reworked = ReworkedTerminal.find()
        // Never both: a reworked tab without content still runs the agent.
        val opened = if (reworked != null) reworked.open(project, tab) else ClassicTerminal.open(project, tab)
        LOG.info("Agents Toolkit: launch ${tab.launch} runs in ${project.name} (" + (if (reworked != null) "reworked" else "classic") + " terminal)")
        return opened
    }
}
