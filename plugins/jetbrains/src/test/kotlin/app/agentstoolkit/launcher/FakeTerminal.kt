package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.openapi.Disposable
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Disposer
import com.intellij.ui.content.Content
import com.intellij.ui.content.ContentFactory
import com.intellij.ui.content.ContentManager
import kotlinx.coroutines.CompletableDeferred
import org.junit.Assert.assertTrue
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.CopyOnWriteArrayList
import java.util.concurrent.atomic.AtomicInteger
import javax.swing.JPanel

/**
 * A stand-in for the IDE's terminal: each tab is a bare content in [contents], and its process starts at once, or only
 * when the test completes its start in [starts] ([startsAtOnce] false). Like the real terminals, a tab that closes before
 * its process started cancels its start. It records what it opened, on the UI thread only.
 */
class FakeTerminal(private val contents: ContentManager) : TabOpener {
    val opened = CopyOnWriteArrayList<Pair<Project, AgentTab>>()

    /** The start of each opened tab's process, by launch. */
    val starts = ConcurrentHashMap<String, CompletableDeferred<Unit>>()

    /** How many more times the terminal says that it cannot take tabs yet (a project still setting up its windows). */
    val notReadyFor = AtomicInteger()

    @Volatile
    var startsAtOnce = true

    @Volatile
    var giveContent = true

    @Volatile
    var failure: RuntimeException? = null

    override fun ready(project: Project): Boolean = notReadyFor.getAndUpdate { maxOf(it - 1, 0) } == 0

    override fun open(project: Project, tab: AgentTab): OpenedTab {
        assertTrue("on the UI thread", ApplicationManager.getApplication().isDispatchThread)
        opened += project to tab
        failure?.let { throw it }
        val started = CompletableDeferred<Unit>()
        if (startsAtOnce) started.complete(Unit)
        starts[tab.launch] = started
        return OpenedTab(if (giveContent) contentOf(tab, started) else null, started)
    }

    /** The tab as a content titled with the tab's title; closing it before the process started cancels the start. */
    private fun contentOf(tab: AgentTab, started: CompletableDeferred<Unit>): Content {
        val content = ContentFactory.getInstance().createContent(JPanel(), tab.tabTitle, false)
        Disposer.register(content, Disposable { started.cancel() })
        contents.addContent(content)
        return content
    }
}
