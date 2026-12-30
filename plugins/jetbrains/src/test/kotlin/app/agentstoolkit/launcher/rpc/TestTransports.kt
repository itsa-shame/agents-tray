package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.cancelChildren
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.channels.ClosedSendChannelException
import kotlinx.coroutines.launch
import kotlinx.coroutines.runBlocking
import kotlinx.coroutines.withTimeout
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.jsonObject
import java.io.IOException
import java.util.concurrent.CopyOnWriteArrayList

/**
 * Runs a test body with a deadline (a hang, a deadlock, fails the test instead of the build), then cancels what it left
 * running: readers, peers. Returns Unit whatever the body's last value: JUnit runs only void test methods.
 */
fun blocking(timeoutMillis: Long = 15_000, block: suspend CoroutineScope.() -> Unit) = runBlocking {
    withTimeout(timeoutMillis) {
        coroutineScope {
            block()
            coroutineContext.cancelChildren()
        }
    }
}

/** One end of an in-memory connection: what one end writes, the other reads, in the same chunks. */
class MemoryTransport private constructor(
    private val inbox: Channel<ByteArray>,
    private val outbox: Channel<ByteArray>,
) : RpcTransport {
    private var rest: ByteArray? = null
    private var restAt = 0

    override suspend fun read(buffer: ByteArray): Int {
        val chunk = rest ?: inbox.receiveCatching().getOrNull() ?: return -1
        val count = minOf(buffer.size, chunk.size - restAt)
        System.arraycopy(chunk, restAt, buffer, 0, count)
        restAt += count
        if (restAt == chunk.size) {
            rest = null
            restAt = 0
        } else {
            rest = chunk
        }
        return count
    }

    override suspend fun write(bytes: ByteArray) {
        try {
            outbox.send(bytes.copyOf())
        } catch (error: ClosedSendChannelException) {
            throw IOException("closed", error)
        }
    }

    /** Ends both directions: the other end reads the end of the stream, and its writes fail. */
    override fun close() {
        inbox.close()
        outbox.close()
    }

    companion object {
        fun pair(): Pair<MemoryTransport, MemoryTransport> {
            val one = Channel<ByteArray>(Channel.UNLIMITED)
            val two = Channel<ByteArray>(Channel.UNLIMITED)
            return MemoryTransport(one, two) to MemoryTransport(two, one)
        }
    }
}

/** The other end, spoken by hand: raw bytes out, whole lines in. */
class RawEnd(private val transport: RpcTransport, scope: CoroutineScope) {
    private val lines = Channel<String>(Channel.UNLIMITED)

    init {
        scope.launch {
            val decoder = LineDecoder(JsonRpcPeer.MAX_LINE_BYTES)
            val buffer = ByteArray(4096)
            while (true) {
                val count = try {
                    transport.read(buffer)
                } catch (error: IOException) {
                    -1
                }
                if (count < 0) break
                decoder.feed(buffer, count).forEach { lines.send(it) }
            }
            lines.close()
        }
    }

    suspend fun send(text: String) = transport.write(text.toByteArray(Charsets.UTF_8))

    suspend fun sendChunks(vararg chunks: String) = chunks.forEach { send(it) }

    /** The next line, within 5 s. */
    suspend fun line(): String = withTimeout(5_000) { lines.receive() }

    suspend fun message(): JsonObject = Json.parseToJsonElement(line()).jsonObject

    /** Whether the stream ended (no more lines). */
    suspend fun ended(): Boolean = withTimeout(5_000) { lines.receiveCatching().isClosed }

    fun close() = transport.close()
}

/** A transport that logs each whole line it writes, in [events] with what tests add. */
class RecordingTransport(private val delegate: RpcTransport) : RpcTransport by delegate {
    val events = CopyOnWriteArrayList<String>()

    override suspend fun write(bytes: ByteArray) {
        delegate.write(bytes)
        events += "wrote " + String(bytes, Charsets.UTF_8).trim()
    }
}
