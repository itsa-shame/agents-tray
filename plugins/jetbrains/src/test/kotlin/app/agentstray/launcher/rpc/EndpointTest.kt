package app.agentstray.launcher.rpc

import app.agentstray.launcher.HostOs
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.nio.file.Path

class EndpointTest {
    /** The contract's vector (docs/protocol/ide-helpers.md), the backend's NamedPipeTransport.NameFor. */
    @Test
    fun namesThePipeAsTheBackendDoes() {
        assertEquals("AgentsTray-d7a08559b0909364", Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsTray\\backend"))
    }

    @Test
    fun namesThePipeTheSameForEverySpellingOfThePath() {
        val vector = "AgentsTray-d7a08559b0909364"

        assertEquals(vector, Endpoint.pipeName("c:\\users\\USER\\appdata\\local\\agentstray\\BACKEND"))
        assertEquals(vector, Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsTray\\backend\\"))
    }

    @Test
    fun namesOtherFoldersOtherwise() {
        assertNotEquals(Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\AgentsTray\\backend"),
            Endpoint.pipeName("D:\\Portable\\AgentsTray\\backend"))
    }

    @Test
    fun keepsTheRootsSeparator() {
        assertNotEquals(Endpoint.pipeName("C:"), Endpoint.pipeName("C:\\"))
    }

    @Test
    fun usesThePipeOfTheDataFoldersBackendFolderOnWindows() {
        assumeTrue("Windows paths", HostOs.current() == HostOs.WINDOWS)

        val endpoint = Endpoint.of(Path.of("C:\\Users\\user\\AppData\\Local\\AgentsTray"), HostOs.WINDOWS)

        assertEquals(Endpoint.Pipe("\\\\.\\pipe\\AgentsTray-d7a08559b0909364"), endpoint)
    }

    @Test
    fun usesTheBackendsSocketFileOnMacOsAndLinux() {
        val data = Path.of("/home/user/.local/share/AgentsTray")

        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.LINUX))
        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.MAC))
    }
}
