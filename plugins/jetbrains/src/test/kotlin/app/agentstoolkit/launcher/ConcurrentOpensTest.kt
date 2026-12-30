package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import app.agentstoolkit.launcher.link.OpenOutcome
import app.agentstoolkit.launcher.rpc.blocking
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.util.Disposer
import com.intellij.testFramework.fixtures.BasePlatformTestCase
import com.intellij.ui.content.ContentFactory
import com.intellij.ui.content.ContentManager
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Deferred
import kotlinx.coroutines.async
import kotlinx.coroutines.awaitAll
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.withTimeout
import kotlinx.coroutines.withTimeoutOrNull
import kotlin.time.Duration.Companion.milliseconds

/**
 * Several `ide.open` at once for one project, as when the IDE starts with launches waiting: each launch gets a tab of its
 * own, each request is answered only once its own tab's process started (or with why not), and a project that is still
 * setting up its tool windows is waited for. Through the stand-in terminal, in the light test project.
 */
class ConcurrentOpensTest : BasePlatformTestCase() {
    private val launches = listOf("0123456789abcdef0123456789abcdef", "1123456789abcdef0123456789abcdef", "2123456789abcdef0123456789abcdef")
    private lateinit var contents: ContentManager
    private lateinit var terminal: FakeTerminal

    override fun runInDispatchThread() = false

    override fun setUp() {
        super.setUp()
        ApplicationManager.getApplication().invokeAndWait {
            contents = ContentFactory.getInstance().createContentManager(true, project)
            Disposer.register(testRootDisposable, contents)
        }
        terminal = FakeTerminal(contents)
    }

    fun testOpensEachOfSeveralLaunchesAskedForAtOnceInATabOfItsOwn() = blocking {
        val host = host()

        val outcomes = launches.map { async { host.open(tab(it)) } }.awaitAll()

        assertEquals(List(3) { OpenOutcome.Opened }, outcomes)
        assertEquals(launches.toSet(), terminal.opened.map { it.second.launch }.toSet())
        assertEquals(3, terminal.opened.size)
        assertEquals(launches, host.launches())
        ApplicationManager.getApplication().invokeAndWait { assertEquals(3, contents.contentCount) }
    }

    fun testAnswersEachOnlyOnceItsOwnTabsProcessStarted() = blocking {
        terminal.startsAtOnce = false
        val host = host()

        val answers = launches.map { async { host.open(tab(it)) } }
        awaitOpened(3)
        delay(50)
        assertTrue("none answered before its process started", answers.none { it.isCompleted })

        for (index in launches.indices.reversed()) {
            terminal.starts.getValue(launches[index]).complete(Unit)
            assertEquals(OpenOutcome.Opened, answers[index].await())
            assertTrue("only that one answered", answers.take(index).none { it.isCompleted })
        }
    }

    fun testOpensALaunchAskedForTwiceAtOnceOnlyOnce() = blocking {
        terminal.startsAtOnce = false
        val host = host()

        val answers = List(2) { async { host.open(tab(launches[0])) } }
        awaitOpened(1)
        delay(50)
        terminal.starts.getValue(launches[0]).complete(Unit)

        assertEquals(List(2) { OpenOutcome.Opened }, answers.awaitAll())
        assertEquals(1, terminal.opened.size)
    }

    fun testSaysWhenATabsProcessDidNotStartInTime() = blocking {
        terminal.startsAtOnce = false
        val host = host(OpenTiming(startTimeout = 200.milliseconds))
        val closed = closedLaunch(host)

        val outcome = host.open(tab(launches[0]))
        ApplicationManager.getApplication().invokeAndWait { contents.removeContent(contents.contents.single(), true) }

        assertTrue(outcome.toString(), (outcome as OpenOutcome.Failed).message.contains("did not start"))
        assertFalse(host.runs(launches[0]))
        assertEmpty(host.launches())
        assertNull("a tab the backend never had is not reported", withTimeoutOrNull(200) { closed.await() })
    }

    fun testSaysWhyATabsProcessCouldNotStart() = blocking {
        terminal.startsAtOnce = false
        val host = host()

        val answer = async { host.open(tab(launches[0])) }
        awaitOpened(1)
        terminal.starts.getValue(launches[0]).completeExceptionally(IllegalStateException("no pseudo terminal"))

        assertEquals(OpenOutcome.Failed("no pseudo terminal"), answer.await())
        assertFalse(host.runs(launches[0]))
    }

    fun testATabClosedBeforeItsProcessStartedDidNotOpen() = blocking {
        terminal.startsAtOnce = false
        val host = host()
        val closed = closedLaunch(host)

        val answer = async { host.open(tab(launches[0])) }
        awaitOpened(1)
        ApplicationManager.getApplication().invokeAndWait { contents.removeContent(contents.contents.single(), true) }

        assertTrue((answer.await() as OpenOutcome.Failed).message.contains("closed before"))
        assertFalse(host.runs(launches[0]))
        assertNull("a tab the backend never had is not reported", withTimeoutOrNull(200) { closed.await() })
    }

    fun testWaitsUntilTheProjectsTerminalTakesTabs() = blocking {
        terminal.notReadyFor.set(3)
        val host = host(OpenTiming(readyPoll = 10.milliseconds))

        val outcomes = launches.map { async { host.open(tab(it)) } }.awaitAll()

        assertEquals(List(3) { OpenOutcome.Opened }, outcomes)
        assertEquals(3, terminal.opened.size)
        assertEquals(0, terminal.notReadyFor.get())
    }

    fun testGivesUpOnATerminalThatNeverTakesTabs() = blocking {
        terminal.notReadyFor.set(Int.MAX_VALUE)
        val host = host(OpenTiming(readyTries = 3, readyPoll = 10.milliseconds))

        val outcome = host.open(tab(launches[0]))

        assertTrue(outcome.toString(), (outcome as OpenOutcome.Failed).message.contains("not ready"))
        assertEmpty(terminal.opened)
        assertFalse(host.runs(launches[0]))
    }

    private fun host(timing: OpenTiming = OpenTiming()) = IdeLaunchHost(terminal, { true }, timing)

    private fun tab(launch: String) =
        AgentTab(launch, project.basePath!!, "Claude", listOf("/opt/agents-toolkit/agents-toolkit-cli", "run", "--launch", launch))

    /** Waits until the stand-in terminal opened [count] tabs. */
    private suspend fun awaitOpened(count: Int) = withTimeout(5_000) {
        while (terminal.opened.size < count) delay(10)
    }

    /** The first launch the host reports closed, listening from now on. */
    private fun CoroutineScope.closedLaunch(host: IdeLaunchHost): Deferred<String> =
        async(start = CoroutineStart.UNDISPATCHED) { host.tabClosed.first() }
}
