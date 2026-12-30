package app.agentstoolkit.launcher

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import java.nio.file.Path

class TrayFoldersTest {
    private val home = "/home/user"
    private val windowsHome = "C:\\Users\\user"
    private val none: (String) -> String? = { null }

    @Test
    fun namesTheIdesAsTheTraysBackendDoes() {
        val expected = mapOf(
            "RD" to "rider", "IU" to "idea", "IC" to "idea", "IE" to "idea", "WS" to "webstorm", "PY" to "pycharm",
            "PC" to "pycharm", "PE" to "pycharm", "CL" to "clion", "GO" to "goland", "PS" to "phpstorm",
            "RM" to "rubymine", "RR" to "rustrover", "DB" to "datagrip", "DS" to "dataspell", "QA" to "aqua",
        )

        expected.forEach { (code, app) -> assertEquals(code, app, TrayFolders.appId(code)) }
    }

    @Test
    fun readsTheProductCodeLoosely() {
        assertEquals("rider", TrayFolders.appId(" rd "))
        assertEquals("webstorm", TrayFolders.appId("ws"))
    }

    @Test
    fun namesAnUnknownIdeByItsCode() {
        assertEquals("jetbrains-xy", TrayFolders.appId("XY"))
        assertEquals("jetbrains-", TrayFolders.appId(null))
        assertEquals("jetbrains-", TrayFolders.appId(""))
    }

    @Test
    fun takesTheTraysVariableOnEveryOs() {
        val environment = mapOf(TrayFolders.DATA_VARIABLE to "/data/tray", "LOCALAPPDATA" to "C:\\Local", "XDG_DATA_HOME" to "/xdg")

        for (os in HostOs.entries) assertEquals(os.name, Path.of("/data/tray"), TrayFolders.dataFolder(os, environment::get, home))
    }

    @Test
    fun ignoresAnEmptyTraysVariable() {
        val environment = mapOf(TrayFolders.DATA_VARIABLE to "")

        assertEquals(Path.of(home, ".local", "share", "AgentsToolkit"), TrayFolders.dataFolder(HostOs.LINUX, environment::get, home))
    }

    @Test
    fun putsItInLocalAppDataOnWindows() {
        val environment = mapOf("LOCALAPPDATA" to "D:\\Profiles\\user\\AppData\\Local")

        assertEquals(Path.of("D:\\Profiles\\user\\AppData\\Local").resolve("AgentsToolkit"),
            TrayFolders.dataFolder(HostOs.WINDOWS, environment::get, windowsHome))
    }

    @Test
    fun findsLocalAppDataUnderTheProfileWhenWindowsDoesNotSayIt() {
        assertEquals(Path.of(windowsHome).resolve("AppData").resolve("Local").resolve("AgentsToolkit"),
            TrayFolders.dataFolder(HostOs.WINDOWS, none, windowsHome))
    }

    @Test
    fun putsItInApplicationSupportOnMacOs() {
        val environment = mapOf("XDG_DATA_HOME" to "/xdg", "LOCALAPPDATA" to "/local")

        assertEquals(Path.of("/Users/user", "Library", "Application Support", "AgentsToolkit"),
            TrayFolders.dataFolder(HostOs.MAC, environment::get, "/Users/user"))
    }

    @Test
    fun putsItInXdgDataHomeOnLinux() {
        val environment = mapOf("XDG_DATA_HOME" to "/home/user/.data")

        assertEquals(Path.of("/home/user/.data").resolve("AgentsToolkit"), TrayFolders.dataFolder(HostOs.LINUX, environment::get, home))
    }

    @Test
    fun ignoresARelativeXdgDataHome() {
        val environment = mapOf("XDG_DATA_HOME" to "relative/data")

        assertEquals(Path.of(home, ".local", "share", "AgentsToolkit"), TrayFolders.dataFolder(HostOs.LINUX, environment::get, home))
    }

    @Test
    fun putsItInLocalShareOnLinuxWithoutXdg() {
        assertEquals(Path.of(home, ".local", "share", "AgentsToolkit"), TrayFolders.dataFolder(HostOs.LINUX, none, home))
    }

    @Test
    fun tellsTheOsFamilies() {
        assertEquals(HostOs.WINDOWS, HostOs.of("Windows 11"))
        assertEquals(HostOs.WINDOWS, HostOs.of("Windows Server 2025"))
        assertEquals(HostOs.MAC, HostOs.of("Mac OS X"))
        assertEquals(HostOs.LINUX, HostOs.of("Linux"))
        assertEquals(HostOs.LINUX, HostOs.of("FreeBSD"))
        assertEquals(HostOs.LINUX, HostOs.of(null))
    }

    @Test
    fun comparesWindowsPathsWithoutCase() {
        assertTrue(TrayFolders.samePath("C:\\Users\\user\\Projects\\Site", "c:\\users\\USER\\projects\\site", HostOs.WINDOWS))
        assertFalse(TrayFolders.samePath("C:\\Users\\user\\Projects\\Site", "C:\\Users\\user\\Projects\\Site2", HostOs.WINDOWS))
    }

    @Test
    fun comparesMacOsPathsWithoutCase() {
        assertTrue(TrayFolders.samePath("/Users/user/Projects/Site", "/users/user/projects/site", HostOs.MAC))
    }

    @Test
    fun comparesLinuxPathsWithCase() {
        assertTrue(TrayFolders.samePath("/home/user/Projects/site", "/home/user/Projects/site", HostOs.LINUX))
        assertFalse(TrayFolders.samePath("/home/user/Projects/Site", "/home/user/projects/site", HostOs.LINUX))
    }

    @Test
    fun ignoresTrailingSeparators() {
        assertTrue(TrayFolders.samePath("C:\\Users\\user\\Projects\\site\\", "C:\\Users\\user\\Projects\\site", HostOs.WINDOWS))
        assertTrue(TrayFolders.samePath("C:\\Users\\user\\Projects\\site", "C:\\Users\\user\\Projects\\site\\\\", HostOs.WINDOWS))
        assertTrue(TrayFolders.samePath("/home/user/Projects/site/", "/home/user/Projects/site", HostOs.LINUX))
        assertTrue(TrayFolders.samePath("/home/user/Projects/site//", "/home/user/Projects/site", HostOs.MAC))
    }

    @Test
    fun normalizesDotSegments() {
        assertTrue(TrayFolders.samePath("/home/user/./Projects/../Projects/site", "/home/user/Projects/site", HostOs.LINUX))
    }

    @Test
    fun knowsNoFolderForAMissingPath() {
        assertFalse(TrayFolders.samePath(null, "/home/user", HostOs.LINUX))
        assertFalse(TrayFolders.samePath("/home/user", null, HostOs.LINUX))
        assertFalse(TrayFolders.samePath(null, null, HostOs.WINDOWS))
    }
}
