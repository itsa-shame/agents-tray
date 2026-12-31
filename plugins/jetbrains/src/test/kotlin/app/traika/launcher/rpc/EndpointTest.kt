package app.traika.launcher.rpc

import app.traika.launcher.HostOs
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNotEquals
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.nio.file.Path

class EndpointTest {
    /** The contract's vector (docs/protocol/ide-helpers.md), the backend's NamedPipeTransport.NameFor. */
    @Test
    fun namesThePipeAsTheBackendDoes() {
        assertEquals("Traika-fc823f837b4b4801", Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\Traika\\backend"))
    }

    @Test
    fun namesThePipeTheSameForEverySpellingOfThePath() {
        val vector = "Traika-fc823f837b4b4801"

        assertEquals(vector, Endpoint.pipeName("c:\\users\\USER\\appdata\\local\\traika\\BACKEND"))
        assertEquals(vector, Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\Traika\\backend\\"))
    }

    @Test
    fun namesOtherFoldersOtherwise() {
        assertNotEquals(Endpoint.pipeName("C:\\Users\\user\\AppData\\Local\\Traika\\backend"),
            Endpoint.pipeName("D:\\Portable\\Traika\\backend"))
    }

    @Test
    fun keepsTheRootsSeparator() {
        assertNotEquals(Endpoint.pipeName("C:"), Endpoint.pipeName("C:\\"))
    }

    @Test
    fun usesThePipeOfTheDataFoldersBackendFolderOnWindows() {
        assumeTrue("Windows paths", HostOs.current() == HostOs.WINDOWS)

        val endpoint = Endpoint.of(Path.of("C:\\Users\\user\\AppData\\Local\\Traika"), HostOs.WINDOWS)

        assertEquals(Endpoint.Pipe("\\\\.\\pipe\\Traika-fc823f837b4b4801"), endpoint)
    }

    @Test
    fun usesTheBackendsSocketFileOnMacOsAndLinux() {
        val data = Path.of("/home/user/.local/share/Traika")

        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.LINUX))
        assertEquals(Endpoint.UnixSocket(data.resolve("backend").resolve("backend.sock")), Endpoint.of(data, HostOs.MAC))
    }
}
