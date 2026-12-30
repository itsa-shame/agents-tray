package app.agentstoolkit.launcher

import com.intellij.ui.content.Content
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.Deferred
import kotlinx.coroutines.currentCoroutineContext
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.withTimeoutOrNull
import kotlin.time.Duration
import kotlin.time.Duration.Companion.milliseconds
import kotlin.time.Duration.Companion.seconds

/**
 * A tab the terminal opened: its content (null when the terminal gives none) and [started], which completes once the
 * tab's process runs, fails with the reason when the process cannot start, and is cancelled when the tab closes first.
 */
class OpenedTab(val content: Content?, val started: Deferred<*>)

/**
 * How long an `ide.open` waits, within the backend's 30 s: for the project's terminal to take tabs (right after the
 * project opened its tool windows may not be set up yet), [readyTries] tries [readyPoll] apart, where the time a modal
 * dialog holds the UI thread does not count; then up to [startTimeout] for the tab's process to start.
 */
data class OpenTiming(
    val readyTries: Int = 40,
    val readyPoll: Duration = 250.milliseconds,
    val startTimeout: Duration = 15.seconds,
)

/** Waits up to [timeout] for a tab's process: null once it runs, else why it did not start. */
internal suspend fun startProblem(started: Deferred<*>, timeout: Duration): String? {
    withTimeoutOrNull(timeout) { started.join() } ?: return "The terminal did not start the agent within $timeout"
    return try {
        started.await() // completed: returns or throws at once
        null
    } catch (error: CancellationException) {
        currentCoroutineContext().ensureActive() // the request itself was cancelled: that goes on
        "The agent's tab closed before the agent started"
    } catch (error: Exception) {
        error.message ?: error.javaClass.simpleName
    }
}
