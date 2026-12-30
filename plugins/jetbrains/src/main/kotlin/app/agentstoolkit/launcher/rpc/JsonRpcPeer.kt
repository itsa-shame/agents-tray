package app.agentstoolkit.launcher.rpc

import com.intellij.openapi.diagnostic.Logger
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.launch
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withTimeoutOrNull
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.longOrNull
import kotlinx.serialization.json.put
import java.io.IOException
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.atomic.AtomicLong
import kotlin.time.Duration

/** Serves the other end's requests and notifications. */
interface RpcHandler {
    /** The answer to a request; throws [RpcException] to answer an error. */
    suspend fun request(method: String, params: JsonElement?): RpcReply

    /** A notification; it gets no answer. */
    suspend fun notification(method: String, params: JsonElement?) {}
}

/** An answer, and what to do once it is sent ([afterSent] runs in the peer's outer scope: the connection may end first). */
class RpcReply(val result: JsonElement, val afterSent: (suspend () -> Unit)? = null)

/**
 * One end of a JSON-RPC 2.0 connection on the backend's channel (docs/protocol/README.md, "Messages"): one message per
 * line, requests both ways. Its own requests get integer ids counting up from 1 and wait for their answer up to a time;
 * the other end's requests are served at once, each in a coroutine of its own, and answered with their id. Writes go out
 * one whole line at a time. When the stream ends or fails, every request still waiting fails with [RpcClosedException].
 *
 * @param parent   the scope the peer's reading and serving run in (as a child job of its own)
 * @param afterScope where [RpcReply.afterSent] runs: work that must go on when the connection ends
 */
class JsonRpcPeer(
    private val transport: RpcTransport,
    parent: CoroutineScope,
    private val handler: RpcHandler,
    private val afterScope: CoroutineScope = parent,
    private val maxLineBytes: Int = MAX_LINE_BYTES,
) {
    private val job = SupervisorJob(parent.coroutineContext[Job])
    private val scope = CoroutineScope(parent.coroutineContext + job)
    private val ids = AtomicLong()
    private val pending = ConcurrentHashMap<Long, CompletableDeferred<JsonElement>>()
    private val writing = Mutex()
    private val ended = CompletableDeferred<Unit>()

    /** Whether the connection is still open. */
    val isOpen: Boolean get() = !ended.isCompleted

    /** Starts reading; returns this peer. */
    fun start(): JsonRpcPeer {
        scope.launch { readLoop() }
        return this
    }

    /** Waits until the connection ended. */
    suspend fun awaitClosed() = ended.await()

    /**
     * Sends a request and waits up to [timeout] for its answer: its `result` (JsonNull for `null`), else
     * [RpcException] for an error answer, [RpcTimeoutException], or [RpcClosedException].
     */
    suspend fun request(method: String, params: JsonElement?, timeout: Duration): JsonElement {
        val id = ids.incrementAndGet()
        val answer = CompletableDeferred<JsonElement>()
        pending[id] = answer
        try {
            if (!isOpen) throw RpcClosedException("The connection is closed")
            send(buildJsonObject {
                put("jsonrpc", VERSION)
                put("id", id)
                put("method", method)
                if (params != null) put("params", params)
            })
            return withTimeoutOrNull(timeout) { answer.await() } ?: throw RpcTimeoutException(method, timeout)
        } finally {
            pending.remove(id)
        }
    }

    /** Sends a notification (no answer comes). */
    suspend fun notify(method: String, params: JsonElement?) {
        send(buildJsonObject {
            put("jsonrpc", VERSION)
            put("method", method)
            if (params != null) put("params", params)
        })
    }

    /** Ends the connection: the transport closes, waiting requests fail, serving stops. */
    fun close(cause: Throwable? = null) {
        if (!ended.complete(Unit)) return
        transport.close()
        val error = RpcClosedException("The connection ended", cause)
        pending.values.forEach { it.completeExceptionally(error) }
        job.cancel()
    }

    private suspend fun readLoop() {
        val decoder = LineDecoder(maxLineBytes)
        val buffer = ByteArray(READ_BUFFER_BYTES)
        var cause: Throwable? = null
        try {
            while (true) {
                val count = transport.read(buffer)
                if (count < 0) break
                for (line in decoder.feed(buffer, count)) receive(line)
            }
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            cause = error
            LOG.debug("Agents Toolkit: the connection's stream ended", error)
        } finally {
            close(cause)
        }
    }

    private fun receive(line: String) {
        if (line.isBlank()) return
        val message = try {
            Json.parseToJsonElement(line)
        } catch (error: IllegalArgumentException) { // SerializationException
            answerError(JsonNull, RpcException(RpcException.PARSE_ERROR, "The line is not JSON"))
            return
        }
        if (message !is JsonObject) {
            answerError(JsonNull, RpcException(RpcException.INVALID_REQUEST, "The message is not an object"))
            return
        }

        val id = message["id"]
        val method = (message["method"] as? JsonPrimitive)?.takeIf { it.isString }?.content
        when {
            method != null && id != null && id !is JsonNull -> scope.launch { serve(id, method, message["params"]) }
            method != null -> scope.launch { notification(method, message["params"]) }
            "result" in message || "error" in message -> settle(id, message)
            else -> answerError(id ?: JsonNull, RpcException(RpcException.INVALID_REQUEST, "The message is not a request"))
        }
    }

    /** An answer to one of this end's requests; one for no request still waiting (late, or unknown) is dropped. */
    private fun settle(id: JsonElement?, message: JsonObject) {
        val number = (id as? JsonPrimitive)?.longOrNull ?: return
        val answer = pending[number] ?: return
        val error = message["error"] as? JsonObject
        if (error == null) {
            answer.complete(message["result"] ?: JsonNull)
            return
        }
        val code = (error["code"] as? JsonPrimitive)?.intOrNull ?: RpcException.INTERNAL_ERROR
        val text = (error["message"] as? JsonPrimitive)?.content ?: "error $code"
        val kind = ((error["data"] as? JsonObject)?.get("kind") as? JsonPrimitive)?.content
        answer.completeExceptionally(RpcException(code, text, kind))
    }

    private suspend fun serve(id: JsonElement, method: String, params: JsonElement?) {
        val reply = try {
            handler.request(method, params)
        } catch (error: CancellationException) {
            throw error
        } catch (error: RpcException) {
            sendQuietly(errorMessage(id, error))
            return
        } catch (error: Exception) {
            LOG.warn("Agents Toolkit: $method failed", error)
            sendQuietly(errorMessage(id, RpcException(RpcException.INTERNAL_ERROR, error.javaClass.simpleName)))
            return
        }
        if (!sendQuietly(buildJsonObject {
                put("jsonrpc", VERSION)
                put("id", id)
                put("result", reply.result)
            })) return
        val after = reply.afterSent ?: return
        afterScope.launch {
            try {
                after()
            } catch (error: CancellationException) {
                throw error
            } catch (error: Exception) {
                LOG.warn("Agents Toolkit: the work after answering $method failed", error)
            }
        }
    }

    private suspend fun notification(method: String, params: JsonElement?) {
        try {
            handler.notification(method, params)
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            LOG.warn("Agents Toolkit: the notification $method failed", error)
        }
    }

    private fun answerError(id: JsonElement, error: RpcException) {
        scope.launch { sendQuietly(errorMessage(id, error)) }
    }

    private fun errorMessage(id: JsonElement, error: RpcException): JsonObject = buildJsonObject {
        put("jsonrpc", VERSION)
        put("id", id)
        put("error", buildJsonObject {
            put("code", error.code)
            put("message", error.message ?: "error ${error.code}")
            if (error.kind != null) put("data", buildJsonObject { put("kind", error.kind) })
        })
    }

    /** Sends a message; false when the connection is gone (it is closed then). */
    private suspend fun sendQuietly(message: JsonObject): Boolean = try {
        send(message)
        true
    } catch (error: IOException) {
        false
    }

    private suspend fun send(message: JsonObject) {
        if (!isOpen) throw RpcClosedException("The connection is closed")
        val bytes = (message.toString() + "\n").toByteArray(Charsets.UTF_8)
        try {
            writing.withLock { transport.write(bytes) }
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            close(error)
            throw RpcClosedException("The connection ended while writing", error)
        }
    }

    companion object {
        /** The channel's longest line (docs/protocol/README.md). */
        const val MAX_LINE_BYTES = 32 * 1024 * 1024

        private const val VERSION = "2.0"
        private const val READ_BUFFER_BYTES = 64 * 1024
        private val LOG = Logger.getInstance(JsonRpcPeer::class.java)
    }
}
