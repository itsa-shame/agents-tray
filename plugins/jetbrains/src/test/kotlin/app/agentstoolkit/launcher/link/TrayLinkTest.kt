package app.agentstoolkit.launcher.link

import app.agentstoolkit.launcher.rpc.RpcException
import app.agentstoolkit.launcher.rpc.blocking
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Job
import kotlinx.coroutines.async
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.withTimeout
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.boolean
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.int
import kotlinx.serialization.json.jsonArray
import kotlinx.serialization.json.jsonPrimitive
import kotlinx.serialization.json.long
import kotlinx.serialization.json.put
import kotlinx.serialization.json.putJsonArray
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import java.nio.file.Path
import kotlin.time.Duration.Companion.milliseconds

class TrayLinkTest {
    private val launch = "0123456789abcdef0123456789abcdef"
    private val folder = Path.of("site").toAbsolutePath().toString()
    private val cli = Path.of("agents-toolkit", "agents-toolkit-cli").toAbsolutePath().toString()
    private val info = AttachInfo("idea", 4242, "2.0.0", "2024.3.7")

    private fun CoroutineScope.link(host: FakeHost, backend: FakeBackend): Job =
        TrayLink(this, backend::connect, host, info, retryDelay = 20.milliseconds, attachTimeout = 2_000.milliseconds).start()

    @Test
    fun attachesWithWhoItIsItsFoldersAndItsLaunches() = blocking {
        val host = FakeHost().apply {
            folders.value = listOf(folder)
            running += launch
        }
        val backend = FakeBackend(this).apply { connections.trySend(true) }

        link(host, backend)
        val attach = backend.nextAttach()

        assertEquals(1, attach["protocol"]!!.jsonPrimitive.int)
        assertEquals("idea", attach["app"]!!.jsonPrimitive.content)
        assertEquals(4242L, attach["pid"]!!.jsonPrimitive.long)
        assertEquals("2.0.0", attach["plugin"]!!.jsonPrimitive.content)
        assertEquals("2024.3.7", attach["ide"]!!.jsonPrimitive.content)
        assertEquals(listOf(JsonPrimitive(folder)), attach["folders"]!!.jsonArray.toList())
        assertEquals(listOf(JsonPrimitive(launch)), attach["launches"]!!.jsonArray.toList())
    }

    @Test
    fun triesAgainQuietlyWhileThereIsNoBackend() = blocking {
        val host = FakeHost()
        val backend = FakeBackend(this)
        link(host, backend)

        withTimeout(5_000) { while (backend.connectAttempts.get() < 3) delay(10) }
        backend.connections.trySend(true)

        backend.nextAttach()
        assertTrue(backend.connectAttempts.get() >= 4)
    }

    @Test
    fun connectsAndAttachesAgainWhenTheConnectionEnds() = blocking {
        val host = FakeHost()
        val backend = FakeBackend(this).apply { connections.trySend(true) }
        link(host, backend)
        backend.nextAttach()
        host.running += launch

        backend.connections.trySend(true)
        backend.peer.close() // the backend went (an update, the tray quit)

        val again = backend.nextAttach()
        assertEquals("the launches it still runs", listOf(JsonPrimitive(launch)), again["launches"]!!.jsonArray.toList())
    }

    @Test
    fun stopsForGoodWhenTheBackendRefusesTheProtocol() = blocking {
        val host = FakeHost()
        val backend = FakeBackend(this).apply {
            attach = { throw RpcException(RpcException.REFUSED, "Protocol 1 is not spoken", RpcException.KIND_INVALID_ARGUMENT) }
            repeat(3) { connections.trySend(true) }
        }

        val job = link(host, backend)
        backend.nextAttach()

        withTimeout(5_000) { job.join() }
        delay(100)
        assertEquals("no second try until the IDE restarts", 1, backend.connectAttempts.get())
    }

    @Test
    fun triesAgainWhenTheAttachFailsOtherwise() = blocking {
        val host = FakeHost()
        var calls = 0
        val backend = FakeBackend(this).apply {
            attach = {
                if (++calls == 1) throw RpcException(RpcException.REFUSED, "Busy", "failed")
                buildJsonObject { put("protocol", 1) }
            }
            repeat(2) { connections.trySend(true) }
        }

        link(host, backend)

        backend.nextAttach()
        backend.nextAttach()
    }

    @Test
    fun reportsFoldersThatOpenOrCloseOnceAttached() = blocking {
        val host = FakeHost().apply { folders.value = listOf(folder) }
        val backend = FakeBackend(this).apply { connections.trySend(true) }
        link(host, backend)
        backend.nextAttach()

        host.folders.value = listOf(folder, "$folder-2")
        val (method, params) = backend.nextNotification()
        host.folders.value = emptyList()
        val (_, emptied) = backend.nextNotification()

        assertEquals(TrayLink.FOLDERS, method)
        assertEquals(listOf(JsonPrimitive(folder), JsonPrimitive("$folder-2")), params["folders"]!!.jsonArray.toList())
        assertEquals(0, emptied["folders"]!!.jsonArray.size)
    }

    @Test
    fun reportsTabsThatClose() = blocking {
        val host = FakeHost()
        val backend = FakeBackend(this).apply { connections.trySend(true) }
        link(host, backend)
        backend.nextAttach()

        host.tabClosed.emit(launch)

        val (method, params) = backend.nextNotification()
        assertEquals(TrayLink.TAB_CLOSED, method)
        assertEquals(launch, params["launch"]!!.jsonPrimitive.content)
    }

    @Test
    fun opensTheTabOfAnAgentWhoseCommandIsTheTraysCli() = blocking {
        val (host, backend) = attached()

        val answer = backend.ask(TrayLink.OPEN, open(launch, listOf(cli, "run", "--cwd", folder, "--launch", launch)))

        assertEquals(true, answer["opened"]!!.jsonPrimitive.boolean)
        assertEquals(listOf(AgentTab(launch, folder, "Claude", listOf(cli, "run", "--cwd", folder, "--launch", launch))), host.opened)
    }

    @Test
    fun servesSeveralOpensAtOnceAndAnswersEachWhenItsTabOpened() = blocking {
        val (host, backend) = attached()
        val ids = listOf(launch, launch.reversed(), "22222222222222222222222222222222")
        val tabsOpened = ids.associateWith { CompletableDeferred<Unit>() }
        host.openOutcome = { tab -> tabsOpened.getValue(tab.launch).await(); OpenOutcome.Opened }

        val answers = ids.map { id -> async { backend.ask(TrayLink.OPEN, open(id, listOf(cli, "run", "--launch", id))) } }
        withTimeout(5_000) { while (host.opened.size < ids.size) delay(10) }
        assertTrue("none answered before its tab opened", answers.none { it.isCompleted })

        for (index in ids.indices.reversed()) {
            tabsOpened.getValue(ids[index]).complete(Unit)
            assertEquals(true, answers[index].await()["opened"]!!.jsonPrimitive.boolean)
            assertTrue("only that one answered", answers.take(index).none { it.isCompleted })
        }
        assertEquals(ids.toSet(), host.opened.map { it.launch }.toSet())
    }

    @Test
    fun refusesWhatIsNotTheTraysCliWithRun() = blocking {
        val (host, backend) = attached()
        val shell = Path.of("bin", "sh").toAbsolutePath().toString()

        for (command in listOf(listOf(shell, "-c", "echo"), listOf("agents-toolkit-cli", "run"), listOf(cli, "status"), listOf(cli))) {
            val answer = backend.ask(TrayLink.OPEN, open(launch, command))
            assertFalse(answer["opened"]!!.jsonPrimitive.boolean)
            assertEquals(TrayLink.REFUSED, answer["reason"]!!.jsonPrimitive.content)
        }
        val badId = backend.ask(TrayLink.OPEN, open("../not-an-id", listOf(cli, "run")))
        assertEquals(TrayLink.REFUSED, badId["reason"]!!.jsonPrimitive.content)
        assertEquals("nothing reached the IDE", 0, host.opened.size)
    }

    @Test
    fun saysWhenTheFolderIsNotOpenHere() = blocking {
        val (host, backend) = attached()
        host.openOutcome = { OpenOutcome.FolderNotOpen }

        val answer = backend.ask(TrayLink.OPEN, open(launch, listOf(cli, "run")))

        assertFalse(answer["opened"]!!.jsonPrimitive.boolean)
        assertEquals(TrayLink.FOLDER_NOT_OPEN, answer["reason"]!!.jsonPrimitive.content)
        assertTrue(answer["message"]!!.jsonPrimitive.content.contains(folder))
    }

    @Test
    fun saysWhenTheTerminalFailed() = blocking {
        val (host, backend) = attached()
        host.openOutcome = { OpenOutcome.Failed("no terminal plugin") }
        val failed = backend.ask(TrayLink.OPEN, open(launch, listOf(cli, "run")))
        host.openOutcome = { throw IllegalStateException("broken") }
        val thrown = backend.ask(TrayLink.OPEN, open(launch.reversed(), listOf(cli, "run")))

        assertEquals(TrayLink.FAILED, failed["reason"]!!.jsonPrimitive.content)
        assertEquals("no terminal plugin", failed["message"]!!.jsonPrimitive.content)
        assertEquals(TrayLink.FAILED, thrown["reason"]!!.jsonPrimitive.content)
        assertEquals("broken", thrown["message"]!!.jsonPrimitive.content)
    }

    @Test
    fun answersAnInvalidParamsErrorToAnOpenWithoutItsParameters() = blocking {
        val (_, backend) = attached()

        val error = runCatching { backend.ask(TrayLink.OPEN, buildJsonObject { put("launch", launch) }) }.exceptionOrNull()

        assertEquals(RpcException.INVALID_PARAMS, (error as RpcException).code)
    }

    @Test
    fun showsTheTabOfALaunchItRuns() = blocking {
        val (host, backend) = attached()
        host.running += launch

        val shown = backend.ask(TrayLink.FOCUS, buildJsonObject { put("launch", launch) })
        val other = backend.ask(TrayLink.FOCUS, buildJsonObject { put("launch", launch.reversed()) })

        assertEquals(true, shown["shown"]!!.jsonPrimitive.boolean)
        assertEquals(false, other["shown"]!!.jsonPrimitive.boolean)
    }

    @Test
    fun answersACloseBeforeItClosesTheWindow() = blocking {
        val (host, backend) = attached()
        host.running += launch
        val closed = kotlinx.coroutines.CompletableDeferred<Unit>()
        host.onClose = {
            backend.helperEnd!!.events += "closing the window"
            closed.complete(Unit)
        }

        val answer = backend.ask(TrayLink.CLOSE, buildJsonObject { put("launch", launch) })
        closed.await()

        assertEquals(true, answer["closing"]!!.jsonPrimitive.boolean)
        val events = backend.helperEnd!!.events
        val answered = events.indexOfFirst { it.contains("\"closing\":true") }
        assertTrue("answered at all: $events", answered >= 0)
        assertTrue("answered first: $events", answered < events.indexOf("closing the window"))
        assertEquals(listOf(launch), host.closed)
    }

    @Test
    fun saysItIsNotClosingALaunchItDoesNotRun() = blocking {
        val (host, backend) = attached()

        val answer = backend.ask(TrayLink.CLOSE, buildJsonObject { put("launch", launch) })

        assertEquals(false, answer["closing"]!!.jsonPrimitive.boolean)
        delay(50)
        assertEquals(0, host.closed.size)
    }

    @Test
    fun answersMethodNotFoundToWhatItDoesNotServe() = blocking {
        val (_, backend) = attached()

        val error = runCatching { backend.ask("ide.unknown", buildJsonObject {}) }.exceptionOrNull()

        assertEquals(RpcException.METHOD_NOT_FOUND, (error as RpcException).code)
    }

    private suspend fun CoroutineScope.attached(): Pair<FakeHost, FakeBackend> {
        val host = FakeHost().apply { folders.value = listOf(folder) }
        val backend = FakeBackend(this).apply { connections.trySend(true) }
        link(host, backend)
        backend.nextAttach()
        return host to backend
    }

    private fun open(launch: String, command: List<String>): JsonObject = buildJsonObject {
        put("launch", launch)
        put("folder", folder)
        put("title", "Claude")
        putJsonArray("command") { command.forEach { add(JsonPrimitive(it)) } }
    }
}
