package app.agentstoolkit.launcher.link

import app.agentstoolkit.launcher.TrayCommand
import app.agentstoolkit.launcher.rpc.JsonRpcPeer
import app.agentstoolkit.launcher.rpc.RpcException
import app.agentstoolkit.launcher.rpc.RpcHandler
import app.agentstoolkit.launcher.rpc.RpcReply
import app.agentstoolkit.launcher.rpc.RpcTransport
import com.intellij.openapi.diagnostic.Logger
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineName
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.CoroutineStart
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.delay
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.serialization.json.JsonArray
import kotlinx.serialization.json.JsonElement
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.intOrNull
import kotlinx.serialization.json.put
import kotlinx.serialization.json.putJsonArray
import java.io.IOException
import kotlin.time.Duration
import kotlin.time.Duration.Companion.seconds

/**
 * The plugin's connection to the tray's backend (docs/protocol/ide-helpers.md): connects to its channel, says
 * `ide.attach` with this IDE's folders and running launches, then reports folders that open or close (`ide.folders`)
 * and agent tabs that close (`ide.tabClosed`), and serves the backend's `ide.open`, `ide.focus` and `ide.close`. Without
 * a backend, or when it goes, it tries again every [retryDelay], quietly; a backend that refuses this helper's protocol
 * is logged once and not tried again until the IDE restarts.
 *
 * @param connect a new connection to the backend; null when there is none now
 */
class TrayLink(
    private val scope: CoroutineScope,
    private val connect: suspend () -> RpcTransport?,
    private val host: LaunchHost,
    private val info: AttachInfo,
    private val retryDelay: Duration = RETRY_DELAY,
    private val attachTimeout: Duration = ATTACH_TIMEOUT,
) {
    /** Starts connecting on Dispatchers.IO. */
    fun start(): Job = scope.launch(Dispatchers.IO + CoroutineName("Agents Toolkit link")) { run() }

    /** Connects, attaches and serves, again and again, until the backend refuses the protocol or the scope ends. */
    suspend fun run() {
        while (currentCoroutineContext().isActive) {
            val transport = try {
                connect()
            } catch (error: CancellationException) {
                throw error
            } catch (error: Exception) {
                LOG.debug("Agents Toolkit: no connection to the backend", error)
                null
            }
            if (transport != null && session(transport) == Session.REFUSED) return
            delay(retryDelay)
        }
    }

    private enum class Session { REFUSED, ENDED }

    /** One connection: attach, then serve until it ends. */
    private suspend fun session(transport: RpcTransport): Session = coroutineScope {
        val peer = JsonRpcPeer(transport, this, Handler(), afterScope = scope).start()
        try {
            serve(peer)
        } finally {
            peer.close()
        }
    }

    private suspend fun serve(peer: JsonRpcPeer): Session = coroutineScope {
        val attached = CompletableDeferred<Unit>()
        // Listening before the attach: a tab that closes meanwhile is reported once the backend knows this helper.
        val tabs = launch(start = CoroutineStart.UNDISPATCHED) {
            host.tabClosed.collect { launch ->
                attached.await()
                notifyQuietly(peer, TAB_CLOSED, buildJsonObject { put("launch", launch) })
            }
        }

        val attachedFolders = host.folders.value
        val outcome = attach(peer, attachedFolders)
        if (outcome != Attach.OK) {
            tabs.cancel()
            return@coroutineScope if (outcome == Attach.REFUSED) Session.REFUSED else Session.ENDED
        }
        attached.complete(Unit)
        LOG.info("Agents Toolkit: attached to the backend as ${info.app}")

        val folders = launch {
            var sent = attachedFolders
            host.folders.collect { now ->
                if (now != sent) {
                    sent = now
                    notifyQuietly(peer, FOLDERS, foldersParams(now))
                }
            }
        }
        peer.awaitClosed()
        tabs.cancel()
        folders.cancel()
        LOG.info("Agents Toolkit: the backend's connection ended")
        Session.ENDED
    }

    private enum class Attach { OK, REFUSED, FAILED }

    private suspend fun attach(peer: JsonRpcPeer, folders: List<String>): Attach {
        val params = buildJsonObject {
            put("protocol", PROTOCOL)
            put("app", info.app)
            put("pid", info.pid)
            put("plugin", info.plugin)
            put("ide", info.ide)
            putJsonArray("folders") { folders.forEach { add(JsonPrimitive(it)) } }
            putJsonArray("launches") { host.launches().forEach { add(JsonPrimitive(it)) } }
        }
        return try {
            val welcome = peer.request(ATTACH, params, attachTimeout)
            val protocol = ((welcome as? JsonObject)?.get("protocol") as? JsonPrimitive)?.intOrNull
            if (protocol == PROTOCOL) {
                Attach.OK
            } else {
                LOG.warn("Agents Toolkit: the backend speaks IDE helper protocol $protocol, this plugin $PROTOCOL; not trying again until the IDE restarts")
                Attach.REFUSED
            }
        } catch (error: RpcException) {
            if (error.kind == RpcException.KIND_INVALID_ARGUMENT) {
                LOG.warn("Agents Toolkit: the backend refused IDE helper protocol $PROTOCOL (${error.message}); not trying again until the IDE restarts")
                Attach.REFUSED
            } else {
                LOG.info("Agents Toolkit: the backend did not take the attach: ${error.message}")
                Attach.FAILED
            }
        } catch (error: IOException) {
            Attach.FAILED // closed or no answer in time: the next connection tries again
        }
    }

    private suspend fun notifyQuietly(peer: JsonRpcPeer, method: String, params: JsonElement) {
        try {
            peer.notify(method, params)
        } catch (error: IOException) {
            // the connection ended: the next attach says it all again
        }
    }

    private fun foldersParams(folders: List<String>) = buildJsonObject {
        putJsonArray("folders") { folders.forEach { add(JsonPrimitive(it)) } }
    }

    private inner class Handler : RpcHandler {
        override suspend fun request(method: String, params: JsonElement?): RpcReply = when (method) {
            OPEN -> RpcReply(open(params.asObject()))
            FOCUS -> RpcReply(buildJsonObject { put("shown", host.focus(params.asObject().string("launch"))) })
            CLOSE -> close(params.asObject().string("launch"))
            else -> throw RpcException.methodNotFound(method)
        }
    }

    private suspend fun open(params: JsonObject): JsonObject {
        val tab = AgentTab(params.string("launch"), params.string("folder"), params.string("title"), params.strings("command"))
        if (!TrayCommand.isLaunchId(tab.launch)) return notOpened(REFUSED, "The launch is not an id")
        if (!TrayCommand.isTrayRun(tab.command)) {
            LOG.warn("Agents Toolkit: refused launch ${tab.launch}: its command is not the tray's CLI with run")
            return notOpened(REFUSED, "The command is not the tray's CLI with run")
        }
        val outcome = try {
            host.open(tab)
        } catch (error: CancellationException) {
            throw error
        } catch (error: Exception) {
            OpenOutcome.Failed(error.message ?: error.javaClass.simpleName)
        }
        return when (outcome) {
            OpenOutcome.Opened -> buildJsonObject { put("opened", true) }
            OpenOutcome.FolderNotOpen -> notOpened(FOLDER_NOT_OPEN, "${tab.folder} is not open in this IDE")
            is OpenOutcome.Failed -> {
                LOG.warn("Agents Toolkit: launch ${tab.launch} did not open: ${outcome.message}")
                notOpened(FAILED, outcome.message)
            }
        }
    }

    /** Answers first (`closing`), then closes the window: the answer must not wait for the IDE's closing. */
    private fun close(launch: String): RpcReply =
        if (host.runs(launch)) {
            RpcReply(buildJsonObject { put("closing", true) }) { host.close(launch) }
        } else {
            RpcReply(buildJsonObject { put("closing", false) })
        }

    private fun notOpened(reason: String, message: String) = buildJsonObject {
        put("opened", false)
        put("reason", reason)
        put("message", message)
    }

    companion object {
        /** The contract's version (`ide.attach` `protocol`). */
        const val PROTOCOL = 1

        val RETRY_DELAY = 2.seconds
        val ATTACH_TIMEOUT = 10.seconds

        const val ATTACH = "ide.attach"
        const val FOLDERS = "ide.folders"
        const val TAB_CLOSED = "ide.tabClosed"
        const val OPEN = "ide.open"
        const val FOCUS = "ide.focus"
        const val CLOSE = "ide.close"

        const val FOLDER_NOT_OPEN = "folderNotOpen"
        const val REFUSED = "refused"
        const val FAILED = "failed"

        private val LOG = Logger.getInstance(TrayLink::class.java)
    }
}

private fun JsonElement?.asObject(): JsonObject = this as? JsonObject ?: throw RpcException.invalidParams("params must be an object")

private fun JsonObject.string(name: String): String =
    (this[name] as? JsonPrimitive)?.takeIf { it.isString }?.content ?: throw RpcException.invalidParams("$name must be a string")

private fun JsonObject.strings(name: String): List<String> =
    (this[name] as? JsonArray)?.map { (it as? JsonPrimitive)?.takeIf { part -> part.isString }?.content ?: throw RpcException.invalidParams("$name must hold strings") }
        ?: throw RpcException.invalidParams("$name must be an array")
