package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.testFramework.fixtures.BasePlatformTestCase

/**
 * What the terminal side can be checked for without a terminal window: which API opens tabs, their persistence, and how
 * a reworked tab is built (through stand-ins for the reworked terminal's classes).
 */
class TerminalTest : BasePlatformTestCase() {
    private val tab = AgentTab("0123456789abcdef0123456789abcdef", "/projects/site", "Claude", listOf("/opt/agents-toolkit/agents-toolkit-cli", "run"))

    override fun setUp() {
        super.setUp()
        FakeTabsManager.builders.clear()
    }

    fun testClassicTabsAreNotKeptForTheNextStart() {
        assertFalse(OneShotTerminalRunner(project).isTerminalSessionPersistent())
    }

    fun testThePlatformBuiltAgainstOpensClassicTabs() {
        // 2024.3 has no reworked builder; the classic manager's session is the only way there.
        assertNull(ReworkedTerminal.find())
    }

    fun testReworkedTabsStartAtOnceAndAreNeverRestored() {
        val terminal = ReworkedTerminal(FakeTabsManager::class.java, FakeTabBuilder::class.java, FakeTab::class.java)

        terminal.open(project, tab)

        val options = FakeTabsManager.builders.single().options
        assertEquals("started now, not when the tab is first shown", false, options["deferSessionStartUntilUiShown"])
        assertEquals(false, options["restoreOnProjectReopen"])
        assertEquals(true, options["closeOnProcessTermination"])
        assertEquals(true, options["requestFocus"])
        assertEquals(tab.command, options["shellCommand"])
        assertEquals(tab.folder, options["workingDirectory"])
        assertEquals("Claude", options["tabName"])
    }

    fun testAReworkedTabsStartIsItsSession() {
        val terminal = ReworkedTerminal(FakeTabsManager::class.java, FakeTabBuilder::class.java, FakeTab::class.java)

        val opened = terminal.open(project, tab)

        val session = FakeTabsManager.builders.single().session
        assertSame(session, opened.started)
        assertNull(opened.content)
    }

    fun testABuilderThatCannotStartTabsAtOnceIsNotUsed() {
        // Inline, no lambda: JUnit 3 would take a lambda's method named test...$lambda$0 for a test.
        val error = runCatching {
            ReworkedTerminal(FakeTabsManager::class.java, OlderFakeTabBuilder::class.java, FakeTab::class.java)
        }.exceptionOrNull()

        assertTrue("find() then gives the classic terminal: $error", error is NoSuchMethodException)
    }
}
