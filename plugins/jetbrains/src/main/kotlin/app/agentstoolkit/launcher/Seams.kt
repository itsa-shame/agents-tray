package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AgentTab
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.application.ModalityState
import com.intellij.openapi.project.Project
import kotlinx.coroutines.CompletableDeferred

/** Opens an agent's tab in a project's window: the IDE's terminal ([TerminalOpener]), or a test's. UI thread. */
fun interface TabOpener {
    /**
     * Opens the tab running the command, its process started at once (not when the tab is first shown): the tab's
     * content and the start of its process.
     */
    fun open(project: Project, tab: AgentTab): OpenedTab

    /** Whether the project's terminal can take a tab now; false while the project's tool windows are being set up. */
    fun ready(project: Project): Boolean = true
}

/** Closes a project's window: the platform's ([ProjectWindows]), or a test's. UI thread. */
fun interface ProjectCloser {
    /** Closes the project, its tabs with it; false when the user or a listener kept it open. */
    fun close(project: Project): Boolean
}

/**
 * Runs [action] on the UI thread through Application.invokeLater (which holds the write-intent lock that closing a
 * project needs, from 2024.3 to 2026.3) and returns its result or throws its failure.
 */
internal suspend fun <T> onUiThread(modality: ModalityState = ModalityState.nonModal(), action: () -> T): T {
    val result = CompletableDeferred<T>()
    ApplicationManager.getApplication().invokeLater({
        try {
            result.complete(action())
        } catch (error: Throwable) {
            result.completeExceptionally(error)
        }
    }, modality)
    return result.await()
}
