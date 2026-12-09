package app.agentstray.launcher

import com.intellij.testFramework.fixtures.BasePlatformTestCase

/** What the terminal side can be checked for without a terminal window: which API opens tabs, and their persistence. */
class TerminalTest : BasePlatformTestCase() {
    fun testClassicTabsAreNotKeptForTheNextStart() {
        assertFalse(OneShotTerminalRunner(project).isTerminalSessionPersistent())
    }

    fun testThePlatformBuiltAgainstOpensClassicTabs() {
        // 2024.3 has no reworked builder; the classic manager's session is the only way there.
        assertNull(ReworkedTerminal.find())
    }
}
