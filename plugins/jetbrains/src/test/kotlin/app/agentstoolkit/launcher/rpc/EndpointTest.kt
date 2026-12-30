package app.agentstoolkit.launcher.rpc

import app.agentstoolkit.launcher.HostOs
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.nio.file.Path

class EndpointTest {
    /** The contract's vector (docs/protocol/ide-helpers.md), the backend's NamedPipeTransport.NameFor. */
    @Test
    fun namesThePipeAsTheBackendDoes() {
        assertEquals("AgentsToolkit-515a30192c7c1ccc", Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend"))
    }

    @Test
    fun namesThePipeTheSameForEverySpellingOfThePath() {
        val vector = "AgentsToolkit-515a30192c7c1ccc"

        assertEquals(vector, Endpoint.pipeName("c:\\users\\USER\\appdata\\local\\agentstoolkit\\BACKEND"))
        assertEquals(vector, Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend\\"))
    }

    @Test
    fun namesOtherFoldersOtherwise() {
        assertNotEquals(Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsToolkit\\backend"),
            Endpoint.pipeName("D:\\Portable\\AgentsToolkit\\backend"))
    }

    @Test
    fun keepsTheRootsSeparator() {
        assertNotEquals(Endpoint.pipeName("C:"), Endpoint.pipeName("C:\\"))
    }

    @Test
    fun usesThePipeOfTheDataFoldersBackendFolderOnWindows() {
        assumeTrue("Windows paths", HostOs.current() == HostOs.WINDOWS)

        val endpoint = Endpoint.of(Path.of("C:\\Users\\user\\AppData\\Local\\AgentsToolkit"), HostOs.WINDOWS)

        assertEquals(Endpoint.Pipe("\\\\.\\pipe\\AgentsToolkit-515a30192c7c1ccc"), endpoint)
    }

    @Test
    fun usesTheBackendsSocketFileOnMacOsAndLinux() {
        val data = Path.of("/home/user/.local/share/AgentsToolkit")

        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.LINUX))
        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.MAC))
    }
}
