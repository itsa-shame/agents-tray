package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.async
import org.junit.After
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assume.assumeTrue
import org.junit.Before
import org.junit.Test
import java.io.IOException
import java.net.StandardProtocolFamily
import java.net.UnixDomainSocketAddress
import java.nio.ByteBuffer
import java.nio.channels.ServerSocketChannel
import java.nio.channels.SocketChannel
import java.nio.file.Files
import java.nio.file.Path
import kotlin.concurrent.thread

/** The Unix domain socket transport against a server in this JVM (macOS, Linux, and Windows 10 and later). */
class UnixSocketTransportTest {
    private lateinit var folder: Path
    private lateinit var socket: Path

    @Before
    fun setUp() {
        folder = Files.createTempDirectory("at-sock")
        socket = folder.resolve("backend.sock")
    }

    @After
    fun tearDown() {
        Files.deleteIfExists(socket)
        Files.deleteIfExists(folder)
    }

    @Test
    fun writesWhileItsReadWaitsAndReadsUntilTheEnd() = blocking {
        val server = listen()
        // The server is silent until it got the client's line: a client whose write waits for its read would hang.
        val serving = thread(name = "test socket server") {
            server.accept().use { client ->
                val line = readLine(client)
                write(client, "pong:$line\r")
                Thread.sleep(50)
                write(client, "\nunsolicited\n")
            }
            server.close()
        }

        val transport = Connector.connect(Endpoint.UnixSocket(socket)) ?: error("no connection")
        val raw = RawEnd(transport, this)
        val reading = async { raw.line() } // the read waits from here on
        raw.send("ping\n")

        assertEquals("pong:ping", reading.await())
        assertEquals("unsolicited", raw.line())
        assertEquals(true, raw.ended())
        transport.close()
        serving.join(5_000)
    }

    @Test
    fun findsNoBackendWhereNothingListens() = blocking {
        assertNull(Connector.connect(Endpoint.UnixSocket(socket)))
    }

    private fun listen(): ServerSocketChannel = try {
        ServerSocketChannel.open(StandardProtocolFamily.UNIX).bind(UnixDomainSocketAddress.of(socket))
    } catch (error: UnsupportedOperationException) {
        assumeTrue("no Unix domain sockets here", false)
        throw error
    } catch (error: IOException) {
        assumeTrue("no Unix domain sockets here: $error", false)
        throw error
    }

    private fun readLine(channel: SocketChannel): String {
        val out = StringBuilder()
        val one = ByteBuffer.allocate(1)
        while (true) {
            one.clear()
            if (channel.read(one) < 0) return out.toString()
            val c = one.array()[0].toInt().toChar()
            if (c == '\n') return out.toString()
            out.append(c)
        }
    }

    private fun write(channel: SocketChannel, text: String) {
        val data = ByteBuffer.wrap(text.toByteArray(Charsets.UTF_8))
        while (data.hasRemaining()) channel.write(data)
    }
}
