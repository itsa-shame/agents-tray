package app.agentstoolkit.launcher

import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import java.nio.file.Path

class TrayCommandTest {
    private val cli = Path.of(System.getProperty("java.io.tmpdir"), "agents-toolkit", "agents-toolkit-cli").toAbsolutePath().toString()
    private val id = "0123456789abcdef0123456789abcdef"

    @Test
    fun runsTheTraysCliByItsAbsolutePath() {
        val windowsName = Path.of(cli).resolveSibling("AGENTS-TOOLKIT-CLI.EXE").toString()

        assertTrue(TrayCommand.isTrayRun(listOf(cli, "run")))
        assertTrue(TrayCommand.isTrayRun(listOf(cli, "run", "--cwd", "/x", "--launch", id)))
        assertTrue(TrayCommand.isTrayRun(listOf(windowsName, "run")))
    }

    @Test
    fun runsNothingElse() {
        val shell = Path.of(cli).resolveSibling("sh").toString()

        assertFalse(TrayCommand.isTrayRun(emptyList()))
        assertFalse(TrayCommand.isTrayRun(listOf(cli)))
        assertFalse(TrayCommand.isTrayRun(listOf(cli, "status")))
        assertFalse(TrayCommand.isTrayRun(listOf(cli, "RUN")))
        assertFalse(TrayCommand.isTrayRun(listOf("agents-toolkit-cli", "run")))
        assertFalse(TrayCommand.isTrayRun(listOf("bin/agents-toolkit-cli", "run")))
        assertFalse(TrayCommand.isTrayRun(listOf(shell, "run")))
        assertFalse(TrayCommand.isTrayRun(listOf(shell, "-c", "$cli run")))
        assertFalse(TrayCommand.isTrayRun(listOf("$cli.bak", "run")))
        assertFalse(TrayCommand.isTrayRun(listOf("\u0000", "run")))
    }

    @Test
    fun knowsALaunchId() {
        assertTrue(TrayCommand.isLaunchId(id))
        assertFalse(TrayCommand.isLaunchId(null))
        assertFalse(TrayCommand.isLaunchId(""))
        assertFalse(TrayCommand.isLaunchId(id.uppercase()))
        assertFalse(TrayCommand.isLaunchId(id.substring(1)))
        assertFalse(TrayCommand.isLaunchId(id + "0"))
        assertFalse(TrayCommand.isLaunchId("../../0123456789abcdef0123456789ab"))
    }
}
