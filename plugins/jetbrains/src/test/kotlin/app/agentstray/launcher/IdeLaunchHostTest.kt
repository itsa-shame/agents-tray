package app.agentstray.launcher

import app.agentstray.launcher.link.AgentTab
import app.agentstray.launcher.link.OpenOutcome
import app.agentstray.launcher.rpc.blocking
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.Disposer
import com.intellij.testFramework.fixtures.BasePlatformTestCase
import com.intellij.ui.content.Content
import com.intellij.ui.content.ContentFactory
import com.intellij.ui.content.ContentManager
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.async
import kotlinx.coroutines.flow.first
import java.nio.file.Path
import java.util.concurrent.CopyOnWriteArrayList
import javax.swing.JPanel

/**
 * The IDE's side of the link in a running IDE with the light test project open: folders, opening, showing and closing
 * tabs, through a stand-in terminal (bare contents in a content manager) and a stand-in for closing project windows.
 * The test methods run off the UI thread, so the host's work on it can run.
 */
class IdeLaunchHostTest : BasePlatformTestCase() {
    private val launch = "0123456789abcdef0123456789abcdef"
    private val opened = CopyOnWriteArrayList<Pair<Project, AgentTab>>()
    private val closedProjects = CopyOnWriteArrayList<Project>()
    private var failure: RuntimeException? = null
    private var giveContent = true
    private lateinit var contents: ContentManager
    private lateinit var host: IdeLaunchHost

    override fun runInDispatchThread() = false

    override fun setUp() {
        super.setUp()
        ApplicationManager.getApplication().invokeAndWait {
            contents = ContentFactory.getInstance().createContentManager(true, project)
            Disposer.register(testRootDisposable, contents)
        }
        host = IdeLaunchHost(::openTab, { project -> closedProjects += project; true })
    }

    fun testReportsTheOpenProjectsFolders() {
        host.refreshFolders()

        assertTrue(host.folders.value.contains(Path.of(project.basePath!!).toString()))
        assertFalse("the OS's own separators", host.folders.value.any { HostOs.current() == HostOs.WINDOWS && it.contains('/') })
    }

    fun testLeavesOutAProjectThatCloses() {
        host.refreshFolders(closing = project)

        assertFalse(host.folders.value.contains(Path.of(project.basePath!!).toString()))
    }

    fun testOpensTheAgentsTabInTheFoldersProject() = blocking {
        val outcome = host.open(tab(project.basePath!!))

        assertEquals(OpenOutcome.Opened, outcome)
        assertEquals(1, opened.size)
        assertSame(project, opened[0].first)
        assertEquals(launch, opened[0].second.launch)
        assertTrue(host.runs(launch))
        assertEquals(listOf(launch), host.launches())
    }

    fun testOpensALaunchOnlyOnce() = blocking {
        host.open(tab(project.basePath!!))

        assertEquals(OpenOutcome.Opened, host.open(tab(project.basePath!!)))
        assertEquals(1, opened.size)
    }

    fun testFindsTheFolderInAnySpellingOnThisOs() = blocking {
        var folder = project.basePath!! + "/"
        if (HostOs.current().ignoresPathCase) folder = folder.uppercase()

        assertEquals(OpenOutcome.Opened, host.open(tab(folder)))
        assertSame(project, opened[0].first)
    }

    fun testSaysWhenNoProjectHasTheFolder() = blocking {
        val outcome = host.open(tab(project.basePath + "-elsewhere"))

        assertEquals(OpenOutcome.FolderNotOpen, outcome)
        assertEmpty(opened)
        assertFalse(host.runs(launch))
    }

    fun testSaysWhyTheTerminalDidNotOpen() = blocking {
        failure = IllegalStateException("no terminal")

        val outcome = host.open(tab(project.basePath!!))

        assertEquals(OpenOutcome.Failed("no terminal"), outcome)
        assertFalse(host.runs(launch))
    }

    fun testReportsATabThatClosed() = blocking {
        host.open(tab(project.basePath!!))
        val closed = async(start = CoroutineStart.UNDISPATCHED) { host.tabClosed.first() }

        ApplicationManager.getApplication().invokeAndWait { contents.removeContent(contents.contents.single(), true) }

        assertEquals(launch, closed.await())
        assertFalse(host.runs(launch))
        assertEmpty(host.launches())
    }

    fun testForgetsTheTabsOfAProjectThatCloses() = blocking {
        giveContent = false
        host.open(tab(project.basePath!!))
        val closed = async(start = CoroutineStart.UNDISPATCHED) { host.tabClosed.first() }

        host.refreshFolders(closing = project)

        assertEquals(launch, closed.await())
        assertFalse(host.runs(launch))
    }

    fun testShowsTheTabOfALaunchItRuns() = blocking {
        host.open(tab(project.basePath!!))
        lateinit var other: Content
        ApplicationManager.getApplication().invokeAndWait {
            other = ContentFactory.getInstance().createContent(JPanel(), "other", false)
            contents.addContent(other)
            contents.setSelectedContent(other)
        }

        assertTrue(host.focus(launch))
        assertFalse(host.focus(launch.reversed()))
        ApplicationManager.getApplication().invokeAndWait {
            assertEquals("Claude", contents.selectedContent?.displayName)
        }
    }

    fun testClosesTheWindowOfALaunchsProject() = blocking {
        host.open(tab(project.basePath!!))

        host.close(launch)
        host.close(launch.reversed())

        assertEquals(listOf(project), closedProjects)
    }

    private fun tab(folder: String) = AgentTab(launch, folder, "Claude", listOf("/opt/agents-tray/agents-tray-cli", "run"))

    private fun openTab(project: Project, tab: AgentTab): Content? {
        assertTrue("on the UI thread", ApplicationManager.getApplication().isDispatchThread)
        opened += project to tab
        failure?.let { throw it }
        if (!giveContent) return null
        val content = ContentFactory.getInstance().createContent(JPanel(), tab.tabTitle, false)
        contents.addContent(content)
        return content
    }
}
