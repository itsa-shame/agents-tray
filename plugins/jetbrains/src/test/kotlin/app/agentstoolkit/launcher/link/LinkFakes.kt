package app.agentstoolkit.launcher.link

import app.agentstoolkit.launcher.rpc.JsonRpcPeer
import app.agentstoolkit.launcher.rpc.MemoryTransport
import app.agentstoolkit.launcher.rpc.RecordingTransport
import app.agentstoolkit.launcher.rpc.RpcException
import app.agentstoolkit.launcher.rpc.RpcHandler
import app.agentstoolkit.launcher.rpc.RpcReply
import app.agentstoolkit.launcher.rpc.RpcTransport
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.flow.MutableSharedFlow
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.withTimeout
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.put
import java.util.concurrent.CopyOnWriteArrayList
import kotlin.time.Duration.Companion.seconds

/** The IDE as a test sets it up: its folders, the launches it runs, what opening does; it records what it is asked. */
class FakeHost : LaunchHost {
    override val folders = MutableStateFlow(listOf<String>())
    override val tabClosed = MutableSharedFlow<String>(extraBufferCapacity = 16)
    val running: MutableSet<String> = java.util.concurrent.ConcurrentHashMap.newKeySet()
    val opened = CopyOnWriteArrayList<AgentTab>()
    val focused = CopyOnWriteArrayList<String>()
    val closed = CopyOnWriteArrayList<String>()
    /** How an open goes; it may wait (a tab whose process has not started yet). */
    var openOutcome: suspend (AgentTab) -> OpenOutcome = { OpenOutcome.Opened }
    var onClose: suspend (String) -> Unit = {}

    override fun launches(): List<String> = running.sorted()

    override fun runs(launch: String): Boolean = launch in running

    override suspend fun open(tab: AgentTab): OpenOutcome {
        opened += tab
        val outcome = openOutcome(tab)
        if (outcome == OpenOutcome.Opened) running += tab.launch
        return outcome
    }

    override suspend fun focus(launch: String): Boolean {
        focused += launch
        return launch in running
    }

    override suspend fun close(launch: String) {
        onClose(launch)
        closed += launch
    }
}

/**
 * The backend's side of the channel: answers `ide.attach` as [attach] says, records notifications, and asks the helper
 * through [peer]. Each connection the link makes is one of [connections], handed out by [connect].
 */
class FakeBackend(private val scope: CoroutineScope) {
    /** The answer to an attach: its result, or throw [RpcException]. */
    var attach: (JsonObject) -> JsonElement = { buildJsonObject { put("protocol", 1); put("pid", 1); put("build", "test") } }
    val attaches = Channel<JsonObject>(Channel.UNLIMITED)
    val notifications = Channel<Pair<String, JsonObject>>(Channel.UNLIMITED)
    val connectAttempts = java.util.concurrent.atomic.AtomicInteger()

    /** Connections the link gets in order; null: no backend this time. Empty: no backend. */
    val connections = Channel<Boolean>(Channel.UNLIMITED)

    /** The helper's end of the last connection, logging what the helper wrote. */
    @Volatile
    var helperEnd: RecordingTransport? = null

    @Volatile
    lateinit var peer: JsonRpcPeer

    suspend fun connect(): RpcTransport? {
        connectAttempts.incrementAndGet()
        val available = connections.tryReceive().getOrNull() ?: false
        if (!available) return null
        val (helper, backend) = MemoryTransport.pair()
        peer = JsonRpcPeer(backend, scope, Handler()).start()
        return RecordingTransport(helper).also { helperEnd = it }
    }

    suspend fun nextAttach(): JsonObject = withTimeout(5_000) { attaches.receive() }

    suspend fun nextNotification(): Pair<String, JsonObject> = withTimeout(5_000) { notifications.receive() }

    suspend fun ask(method: String, params: JsonObject): JsonObject = peer.request(method, params, 5.seconds).jsonObject

    private inner class Handler : RpcHandler {
        override suspend fun request(method: String, params: JsonElement?): RpcReply {
            if (method != TrayLink.ATTACH) throw RpcException.methodNotFound(method)
            val values = params!!.jsonObject
            attaches.send(values)
            return RpcReply(attach(values))
        }

        override suspend fun notification(method: String, params: JsonElement?) {
            notifications.send(method to params!!.jsonObject)
        }
    }
}
