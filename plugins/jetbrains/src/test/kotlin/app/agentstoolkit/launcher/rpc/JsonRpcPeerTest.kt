package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.async
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.withTimeout
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonNull
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.int
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import kotlinx.serialization.json.put
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Assert.fail
import org.junit.Test
import kotlin.time.Duration.Companion.milliseconds
import kotlin.time.Duration.Companion.seconds

class JsonRpcPeerTest {
    /** A handler answering `echo` with its params, `fail` by throwing, and recording notifications. */
    private class TestHandler(private val onRequest: (suspend (String, JsonElement?) -> RpcReply)? = null) : RpcHandler {
        val notifications = Channel<Pair<String, JsonElement?>>(Channel.UNLIMITED)

        override suspend fun request(method: String, params: JsonElement?): RpcReply {
            onRequest?.let { return it(method, params) }
            return when (method) {
                "echo" -> RpcReply(params ?: JsonNull)
                "invalid" -> throw RpcException.invalidParams("x must be a string")
                "refuse" -> throw RpcException(RpcException.REFUSED, "Not now", "failed")
                "crash" -> throw IllegalStateException("secret details")
                else -> throw RpcException.methodNotFound(method)
            }
        }

        override suspend fun notification(method: String, params: JsonElement?) {
            notifications.send(method to params)
        }
    }

    private fun CoroutineScope.peerWithRawEnd(handler: RpcHandler = TestHandler()): Pair<JsonRpcPeer, RawEnd> {
        val (mine, theirs) = MemoryTransport.pair()
        return JsonRpcPeer(mine, this, handler).start() to RawEnd(theirs, this)
    }

    @Test
    fun requestsCountIdsUpFromOneAndGetTheirResult() = blocking {
        val (peer, raw) = peerWithRawEnd()

        val first = async { peer.request("area.first", buildJsonObject { put("a", 1) }, 5.seconds) }
        val sent = raw.message()
        assertEquals("2.0", sent["jsonrpc"]!!.jsonPrimitive.content)
        assertEquals(1, sent["id"]!!.jsonPrimitive.int)
        assertEquals("area.first", sent["method"]!!.jsonPrimitive.content)
        assertEquals(buildJsonObject { put("a", 1) }, sent["params"])
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"ok\":true}}\n")
        assertEquals(buildJsonObject { put("ok", true) }, first.await())

        val second = async { peer.request("area.second", null, 5.seconds) }
        val again = raw.message()
        assertEquals(2, again["id"]!!.jsonPrimitive.int)
        assertFalse("no params, none sent", "params" in again)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":null}\n")
        assertEquals(JsonNull, second.await())
        cancelAll(peer)
    }

    @Test
    fun readsAnswersSplitOverChunksMergedInOneAndEndingInCrLf() = blocking {
        val (peer, raw) = peerWithRawEnd()
        val one = async { peer.request("a", null, 5.seconds) }
        val two = async { peer.request("b", null, 5.seconds) }
        val three = async { peer.request("c", null, 5.seconds) }
        repeat(3) { raw.line() }

        raw.sendChunks("{\"jsonrpc\":\"2.0\",", "\"id\":1,\"res", "ult\":\"one\"}\r", "\n")
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":\"two\"}\r\n{\"jsonrpc\":\"2.0\",\"id\":3,\"result\":\"three\"}\n")

        assertEquals(JsonPrimitive("one"), one.await())
        assertEquals(JsonPrimitive("two"), two.await())
        assertEquals(JsonPrimitive("three"), three.await())
        cancelAll(peer)
    }

    @Test
    fun answersTheOtherEndsRequestsWithTheirOwnIds() = blocking {
        val (peer, raw) = peerWithRawEnd()

        raw.send("{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"echo\",\"params\":{\"x\":\"y\"}}\n")
        val numbered = raw.message()
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":\"abc\",\"method\":\"echo\",\"params\":[1]}\n")
        val named = raw.message()

        assertEquals(JsonPrimitive(7), numbered["id"])
        assertEquals(buildJsonObject { put("x", "y") }, numbered["result"])
        assertEquals(JsonPrimitive("abc"), named["id"])
        assertEquals("[1]", named["result"].toString())
        cancelAll(peer)
    }

    @Test
    fun requestsGoBothWaysOnOneConnectionAtOnce() = blocking {
        val (left, right) = MemoryTransport.pair()
        lateinit var a: JsonRpcPeer
        lateinit var b: JsonRpcPeer
        // B, while serving A's request, asks A something: A must go on reading while it waits for its own answer.
        a = JsonRpcPeer(left, this, TestHandler { method, _ -> RpcReply(JsonPrimitive("a:$method")) }).start()
        b = JsonRpcPeer(right, this, TestHandler { method, _ ->
            val nested = b.request("inner", null, 5.seconds)
            RpcReply(JsonPrimitive("b:$method+${nested.jsonPrimitive.content}"))
        }).start()

        val fromA = async { a.request("outer", null, 5.seconds) }
        val fromB = async { b.request("side", null, 5.seconds) }

        assertEquals(JsonPrimitive("b:outer+a:inner"), fromA.await())
        assertEquals(JsonPrimitive("a:side"), fromB.await())
        cancelAll(a, b)
    }

    @Test
    fun anErrorAnswerThrowsWithItsCodeMessageAndKind() = blocking {
        val (peer, raw) = peerWithRawEnd()
        val call = async { runCatching { peer.request("ide.attach", null, 5.seconds) } }
        raw.line()

        raw.send("{\"jsonrpc\":\"2.0\",\"id\":1,\"error\":{\"code\":-32000,\"message\":\"Protocol 1 is not spoken\",\"data\":{\"kind\":\"invalidArgument\"}}}\n")

        val error = call.await().exceptionOrNull() as RpcException
        assertEquals(RpcException.REFUSED, error.code)
        assertEquals("Protocol 1 is not spoken", error.message)
        assertEquals("invalidArgument", error.kind)
        cancelAll(peer)
    }

    @Test
    fun answersErrorsForWhatItCannotServe() = blocking {
        val (peer, raw) = peerWithRawEnd()

        raw.send("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"no.such\"}\n")
        assertError(raw.message(), JsonPrimitive(1), RpcException.METHOD_NOT_FOUND)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"invalid\"}\n")
        assertError(raw.message(), JsonPrimitive(2), RpcException.INVALID_PARAMS)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"refuse\"}\n")
        val refused = raw.message()
        assertError(refused, JsonPrimitive(3), RpcException.REFUSED)
        assertEquals("failed", refused["error"]!!.jsonObject["data"]!!.jsonObject["kind"]!!.jsonPrimitive.content)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":4,\"method\":\"crash\"}\n")
        val crashed = raw.message()
        assertError(crashed, JsonPrimitive(4), RpcException.INTERNAL_ERROR)
        assertEquals("only the exception's type", "IllegalStateException",
            crashed["error"]!!.jsonObject["message"]!!.jsonPrimitive.content)
        cancelAll(peer)
    }

    @Test
    fun answersParseAndRequestErrorsWithANullId() = blocking {
        val (peer, raw) = peerWithRawEnd()

        raw.send("this is not json\n")
        assertError(raw.message(), JsonNull, RpcException.PARSE_ERROR)
        raw.send("[1, 2]\n")
        assertError(raw.message(), JsonNull, RpcException.INVALID_REQUEST)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":5}\n")
        assertError(raw.message(), JsonPrimitive(5), RpcException.INVALID_REQUEST)
        assertTrue("the connection stays", peer.isOpen)
        cancelAll(peer)
    }

    @Test
    fun notificationsGoBothWays() = blocking {
        val handler = TestHandler()
        val (peer, raw) = peerWithRawEnd(handler)

        peer.notify("ide.folders", buildJsonObject { put("n", 1) })
        val sent = raw.message()
        raw.send("{\"jsonrpc\":\"2.0\",\"method\":\"state.changed\",\"params\":{\"m\":2}}\n")

        assertFalse("a notification has no id", "id" in sent)
        assertEquals("ide.folders", sent["method"]!!.jsonPrimitive.content)
        val (method, params) = withTimeout(5_000) { handler.notifications.receive() }
        assertEquals("state.changed", method)
        assertEquals(buildJsonObject { put("m", 2) }, params)
        cancelAll(peer)
    }

    @Test
    fun aRequestWithoutAnAnswerTimesOutAndALateAnswerIsDropped() = blocking {
        val (peer, raw) = peerWithRawEnd()

        val call = async { runCatching { peer.request("slow", null, 150.milliseconds) } }
        raw.line()
        assertTrue(call.await().exceptionOrNull() is RpcTimeoutException)

        raw.send("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":\"late\"}\n")
        val next = async { peer.request("next", null, 5.seconds) }
        assertEquals(2, raw.message()["id"]!!.jsonPrimitive.int)
        raw.send("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":\"on time\"}\n")
        assertEquals(JsonPrimitive("on time"), next.await())
        cancelAll(peer)
    }

    @Test
    fun waitingRequestsFailWhenTheConnectionEnds() = blocking {
        val (peer, raw) = peerWithRawEnd()
        val call = async { runCatching { peer.request("never", null, 5.seconds) } }
        raw.line()

        raw.close()

        assertTrue(call.await().exceptionOrNull() is RpcClosedException)
        peer.awaitClosed()
        assertFalse(peer.isOpen)
        assertTrue(runCatching { peer.request("after", null, 1.seconds) }.exceptionOrNull() is RpcClosedException)
    }

    @Test
    fun closingEndsTheOtherEndsStream() = blocking {
        val (peer, raw) = peerWithRawEnd()

        peer.close()

        assertTrue(raw.ended())
    }

    @Test
    fun runsTheWorkAfterAnAnswerOnlyOnceTheAnswerIsWritten() = blocking {
        val (mine, theirs) = MemoryTransport.pair()
        val recording = RecordingTransport(mine)
        val done = CompletableDeferred<Unit>()
        val handler = TestHandler { _, _ ->
            RpcReply(buildJsonObject { put("closing", true) }) {
                recording.events += "after"
                done.complete(Unit)
            }
        }
        val peer = JsonRpcPeer(recording, this, handler).start()
        val raw = RawEnd(theirs, this)

        raw.send("{\"jsonrpc\":\"2.0\",\"id\":9,\"method\":\"ide.close\",\"params\":{\"launch\":\"x\"}}\n")
        raw.line()
        done.await()

        assertEquals(listOf("wrote {\"jsonrpc\":\"2.0\",\"id\":9,\"result\":{\"closing\":true}}", "after"), recording.events)
        cancelAll(peer)
    }

    @Test
    fun aLineLongerThanTheLimitEndsTheConnection() = blocking {
        val (mine, theirs) = MemoryTransport.pair()
        val peer = JsonRpcPeer(mine, this, TestHandler(), maxLineBytes = 64).start()
        val raw = RawEnd(theirs, this)

        raw.send("x".repeat(100))

        peer.awaitClosed()
        assertTrue(raw.ended())
    }

    private fun assertError(message: JsonObject, id: JsonElement, code: Int) {
        assertEquals(id, message["id"])
        val error = message["error"]?.jsonObject ?: return fail("no error in $message")
        assertEquals(code, error["code"]!!.jsonPrimitive.int)
    }

    private fun cancelAll(vararg peers: JsonRpcPeer) = peers.forEach { it.close() }
}
