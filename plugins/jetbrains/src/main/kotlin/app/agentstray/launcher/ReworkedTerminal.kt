package app.agentstray.launcher

import app.agentstray.launcher.link.AgentTab
import com.intellij.openapi.project.Project
import com.intellij.ui.content.Content
import java.lang.reflect.InvocationTargetException
import java.lang.reflect.Method

/**
 * The reworked terminal's tab builder, by reflection: the platform this plugin compiles against (2024.3) has none. Used
 * only where the builder can both close the tab when the process ends and keep it out of the tabs restored when the
 * project opens again (`restoreOnProjectReopen`, 2026.3 and later). Before that the reworked terminal saved every tab
 * with its command and re-ran it on the next start, so those IDEs get the classic terminal's tab instead.
 */
class ReworkedTerminal private constructor(manager: Class<*>, builder: Class<*>, tab: Class<*>) {
    private val getInstance: Method = manager.getMethod("getInstance", Project::class.java)
    private val createTabBuilder: Method = manager.getMethod("createTabBuilder")
    private val shellCommand: Method = builder.getMethod("shellCommand", List::class.java)
    private val workingDirectory: Method = builder.getMethod("workingDirectory", String::class.java)
    private val tabName: Method = builder.getMethod("tabName", String::class.java)
    private val requestFocus: Method = builder.getMethod("requestFocus", Boolean::class.javaPrimitiveType)
    private val closeOnProcessTermination: Method = builder.getMethod("closeOnProcessTermination", Boolean::class.javaPrimitiveType)
    private val restoreOnProjectReopen: Method = builder.getMethod("restoreOnProjectReopen", Boolean::class.javaPrimitiveType)
    private val createTab: Method = builder.getMethod("createTab")
    private val getContent: Method = tab.getMethod("getContent")

    /**
     * Opens the tab and returns its content (null when the tab gives none). UI thread. A failure is not followed by the
     * classic terminal: the tab may have opened, and the agent must not start twice.
     */
    fun open(project: Project, tab: AgentTab): Content? {
        try {
            var builder = createTabBuilder.invoke(getInstance.invoke(null, project))
            builder = shellCommand.invoke(builder, ArrayList(tab.command))
            builder = workingDirectory.invoke(builder, tab.folder)
            builder = tabName.invoke(builder, tab.tabTitle)
            builder = requestFocus.invoke(builder, true)
            builder = closeOnProcessTermination.invoke(builder, true)
            builder = restoreOnProjectReopen.invoke(builder, false)
            return getContent.invoke(createTab.invoke(builder)) as? Content
        } catch (error: InvocationTargetException) {
            throw IllegalStateException("The reworked terminal did not open the tab", error.cause ?: error)
        }
    }

    companion object {
        private const val PACKAGE = "com.intellij.terminal.frontend.toolwindow."

        /** This IDE's builder; null when it has none, or one without the options above (nothing was opened then). */
        fun find(): ReworkedTerminal? {
            val manager = TerminalClasses.find(PACKAGE + "TerminalToolWindowTabsManager") ?: return null
            val builder = TerminalClasses.find(PACKAGE + "TerminalToolWindowTabBuilder") ?: return null
            val tab = TerminalClasses.find(PACKAGE + "TerminalToolWindowTab") ?: return null
            return try {
                ReworkedTerminal(manager, builder, tab)
            } catch (error: NoSuchMethodException) {
                null
            } catch (error: SecurityException) {
                null
            }
        }
    }
}
