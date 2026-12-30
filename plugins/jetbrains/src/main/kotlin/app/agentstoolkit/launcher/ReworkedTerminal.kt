package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.openapi.project.Project
import com.intellij.ui.content.Content
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Deferred
import java.lang.reflect.InvocationTargetException
import java.lang.reflect.Method

/**
 * The reworked terminal's tab builder, by reflection: the platform this plugin compiles against (2024.3) has none. Used
 * only where the builder can both close the tab when the process ends and keep it out of the tabs restored when the
 * project opens again (`restoreOnProjectReopen`, 2026.3 and later). Before that the reworked terminal saved every tab
 * with its command and re-ran it on the next start, so those IDEs get the classic terminal's tab instead.
 *
 * The builder starts a tab's session only when the tab is first shown, unless told otherwise
 * (`deferSessionStartUntilUiShown`): of several tabs opened at once, each taking the focus from the one before, one that
 * never got on screen would never start its agent. Its session starts at once here (80x20, resized when shown).
 */
class ReworkedTerminal internal constructor(manager: Class<*>, builder: Class<*>, tab: Class<*>) {
    private val getInstance: Method = manager.getMethod("getInstance", Project::class.java)
    private val createTabBuilder: Method = manager.getMethod("createTabBuilder")
    private val shellCommand: Method = builder.getMethod("shellCommand", List::class.java)
    private val workingDirectory: Method = builder.getMethod("workingDirectory", String::class.java)
    private val tabName: Method = builder.getMethod("tabName", String::class.java)
    private val requestFocus: Method = builder.getMethod("requestFocus", Boolean::class.javaPrimitiveType)
    private val deferSessionStart: Method = builder.getMethod("deferSessionStartUntilUiShown", Boolean::class.javaPrimitiveType)
    private val closeOnProcessTermination: Method = builder.getMethod("closeOnProcessTermination", Boolean::class.javaPrimitiveType)
    private val restoreOnProjectReopen: Method = builder.getMethod("restoreOnProjectReopen", Boolean::class.javaPrimitiveType)
    private val createTab: Method = builder.getMethod("createTab")
    private val getContent: Method = tab.getMethod("getContent")
    private val getView: Method = tab.getMethod("getView")
    private val getSessionDeferred: Method = getView.returnType.getMethod("getSessionDeferred")

    /**
     * Opens the tab: its content (null when the tab gives none) and its session, which completes once the process runs.
     * UI thread. A failure is not followed by the classic terminal: the tab may have opened, and the agent must not start
     * twice.
     */
    fun open(project: Project, tab: AgentTab): OpenedTab {
        val options = listOf(
            shellCommand to ArrayList(tab.command),
            workingDirectory to tab.folder,
            tabName to tab.tabTitle,
            requestFocus to true,
            deferSessionStart to false,
            closeOnProcessTermination to true,
            restoreOnProjectReopen to false,
        )
        try {
            val start = createTabBuilder.invoke(getInstance.invoke(null, project))
            val builder = options.fold(start) { built, (option, value) -> option.invoke(built, value) }
            val created = createTab.invoke(builder)
            return OpenedTab(getContent.invoke(created) as? Content, sessionOf(created))
        } catch (error: InvocationTargetException) {
            throw IllegalStateException("The reworked terminal did not open the tab", error.cause ?: error)
        }
    }

    /** The tab's session: cancelled when the tab closes before its process started; one it cannot read counts as started. */
    private fun sessionOf(created: Any): Deferred<*> =
        getSessionDeferred.invoke(getView.invoke(created)) as? Deferred<*> ?: CompletableDeferred(Unit)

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
