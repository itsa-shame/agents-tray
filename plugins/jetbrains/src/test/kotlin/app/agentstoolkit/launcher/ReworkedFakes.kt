package app.agentstoolkit.launcher

import com.intellij.openapi.project.Project
import com.intellij.ui.content.Content
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Deferred
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.CopyOnWriteArrayList

/**
 * Stand-ins for the reworked terminal's classes (2026.3 and later; the platform the tests run on has none), with the
 * methods [ReworkedTerminal] looks up by name. Every builder made is kept in [builders].
 */
class FakeTabsManager {
    fun createTabBuilder(): FakeTabBuilder = FakeTabBuilder().also { builders += it }

    companion object {
        val builders = CopyOnWriteArrayList<FakeTabBuilder>()

        @JvmStatic
        @Suppress("UNUSED_PARAMETER")
        fun getInstance(project: Project): FakeTabsManager = FakeTabsManager()
    }
}

/** A tab builder that records its options; its tab's session completes when the test says. */
class FakeTabBuilder {
    val options = ConcurrentHashMap<String, Any>()
    val session = CompletableDeferred<String>()

    fun shellCommand(command: List<String>) = option("shellCommand", command)

    fun workingDirectory(folder: String) = option("workingDirectory", folder)

    fun tabName(name: String) = option("tabName", name)

    fun requestFocus(value: Boolean) = option("requestFocus", value)

    fun deferSessionStartUntilUiShown(value: Boolean) = option("deferSessionStartUntilUiShown", value)

    fun closeOnProcessTermination(value: Boolean) = option("closeOnProcessTermination", value)

    fun restoreOnProjectReopen(value: Boolean) = option("restoreOnProjectReopen", value)

    fun createTab(): FakeTab = FakeTab(FakeTerminalView(session))

    private fun option(name: String, value: Any): FakeTabBuilder {
        options[name] = value
        return this
    }
}

/** A builder from before `deferSessionStartUntilUiShown`: its tabs would start only when first shown. */
@Suppress("UNUSED_PARAMETER")
class OlderFakeTabBuilder {
    fun shellCommand(command: List<String>) = this

    fun workingDirectory(folder: String) = this

    fun tabName(name: String) = this

    fun requestFocus(value: Boolean) = this

    fun closeOnProcessTermination(value: Boolean) = this

    fun restoreOnProjectReopen(value: Boolean) = this

    fun createTab(): FakeTab = FakeTab(FakeTerminalView(CompletableDeferred()))
}

class FakeTab(val view: FakeTerminalView) {
    val content: Content? = null
}

class FakeTerminalView(val sessionDeferred: Deferred<String>)
