package app.agentstray.launcher

import app.agentstray.launcher.link.AgentTab
import com.intellij.openapi.diagnostic.Logger
import com.intellij.openapi.project.Project
import com.intellij.ui.content.Content

/**
 * The agents' tabs in the terminal tool window. A tab runs the command directly (no shell), in its folder, focused,
 * closes when the process ends, and is never kept for the IDE's next start (a restart must not start the agent again):
 * the reworked terminal's builder where it can promise that ([ReworkedTerminal], 2026.3 and later), else the classic
 * terminal's session ([ClassicTerminal]).
 */
object TerminalOpener : TabOpener {
    private val LOG = Logger.getInstance(TerminalOpener::class.java)

    override fun open(project: Project, tab: AgentTab): Content? {
        val reworked = ReworkedTerminal.find()
        // Never both: a reworked tab without content still runs the agent.
        val content = if (reworked != null) reworked.open(project, tab) else ClassicTerminal.open(project, tab)
        LOG.info("Agents Tray: launch ${tab.launch} runs in ${project.name} (" + (if (reworked != null) "reworked" else "classic") + " terminal)")
        return content
    }
}
