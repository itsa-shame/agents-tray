package app.agentstoolkit.launcher.rpc

import app.agentstoolkit.launcher.HostOs
import kotlinx.coroutines.async
import kotlinx.coroutines.delay
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeTrue
import org.junit.Before
import org.junit.Test
import java.nio.file.Files
import java.nio.file.Path
import java.util.UUID
import java.util.concurrent.TimeUnit

/**
 * The named pipe transport against a real pipe server (Windows only): a throwaway server in Windows PowerShell (.NET's
 * NamedPipeServerStream). The server reads first and answers only then, so a client whose write waited for its own
 * pending read (a handle opened for synchronous I/O) would hang here and fail on the deadline.
 */
class PipeTransportTest {
    private lateinit var folder: Path
    private var server: Process? = null

    @Before
    fun setUp() {
        assumeTrue("named pipes are Windows'", HostOs.current() == HostOs.WINDOWS)
        folder = Files.createTempDirectory("at-pipe")
    }

    @After
    fun tearDown() {
        server?.destroyForcibly()?.waitFor(5, TimeUnit.SECONDS)
        if (::folder.isInitialized) folder.toFile().deleteRecursively()
    }

    @Test
    fun writesWhileItsReadWaitsAndReadsUntilThePipeEnds() = blocking(30_000) {
        val name = "AgentsToolkit-test-" + UUID.randomUUID()
        server = startServer(name)
        val transport = connect(Endpoint.Pipe("\\\\.\\pipe\\$name"))
        val raw = RawEnd(transport, this)

        val reading = async { raw.line() } // the read waits from here on: the server says nothing yet
        delay(200)
        raw.send("ping\n")

        assertEquals("echo:ping", reading.await())
        assertEquals("a line in two writes", "split-line", raw.line())
        raw.send("second\n")
        assertEquals("bye:second", raw.line())
        assertTrue("the server's end ends the stream", raw.ended())
        transport.close()
        assertTrue(server!!.waitFor(10, TimeUnit.SECONDS))
    }

    @Test
    fun findsNoBackendWhereNoPipeIs() = blocking {
        assertNull(Connector.connect(Endpoint.Pipe("\\\\.\\pipe\\AgentsToolkit-test-none-" + UUID.randomUUID())))
    }

    /** Connects as soon as the server's pipe exists. */
    private suspend fun connect(endpoint: Endpoint): RpcTransport {
        repeat(200) {
            Connector.connect(endpoint)?.let { return it }
            check(server!!.isAlive) { "the pipe server ended: " + server!!.inputStream.bufferedReader().readText() }
            delay(100)
        }
        error("no pipe $endpoint")
    }

    private fun startServer(name: String): Process {
        val script = folder.resolve("server.ps1")
        Files.writeString(script, SERVER)
        return ProcessBuilder("powershell.exe", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass",
            "-File", script.toString(), "-Name", name)
            .redirectErrorStream(true)
            .start()
    }

    private companion object {
        val SERVER = """
            param([string]${'$'}Name)
            ${'$'}ErrorActionPreference = 'Stop'
            ${'$'}pipe = New-Object System.IO.Pipes.NamedPipeServerStream(${'$'}Name, [System.IO.Pipes.PipeDirection]::InOut, 1,
                [System.IO.Pipes.PipeTransmissionMode]::Byte, [System.IO.Pipes.PipeOptions]::Asynchronous)
            ${'$'}pipe.WaitForConnection()
            ${'$'}utf8 = New-Object System.Text.UTF8Encoding(${'$'}false)
            ${'$'}reader = New-Object System.IO.StreamReader(${'$'}pipe, ${'$'}utf8)
            ${'$'}writer = New-Object System.IO.StreamWriter(${'$'}pipe, ${'$'}utf8)
            ${'$'}writer.AutoFlush = ${'$'}true
            ${'$'}line = ${'$'}reader.ReadLine()
            ${'$'}writer.Write("echo:" + ${'$'}line + "`n")
            ${'$'}writer.Write("split-")
            Start-Sleep -Milliseconds 100
            ${'$'}writer.Write("line`r`n")
            ${'$'}line = ${'$'}reader.ReadLine()
            ${'$'}writer.Write("bye:" + ${'$'}line + "`n")
            ${'$'}pipe.WaitForPipeDrain()
            ${'$'}pipe.Dispose()
        """.trimIndent()
    }
}
