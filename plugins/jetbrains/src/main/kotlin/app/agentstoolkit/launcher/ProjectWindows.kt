package app.agentstoolkit.launcher

import com.intellij.ide.RecentProjectsManager
import com.intellij.openapi.project.Project
import com.intellij.openapi.project.ProjectManager
import com.intellij.openapi.wm.WindowManager
import com.intellij.openapi.wm.impl.welcomeScreen.WelcomeFrame

/**
 * Closes a project's window the way File | Close Project does (2024.3 and later): the project frame closes, not the
 * IDE, and the welcome screen shows when no project stays open. Its terminal tabs close with it without asking: the
 * terminal asks about running processes only when a tab is closed on its own. Runs from Application.invokeLater, which
 * holds the write-intent lock that closing a project needs.
 */
object ProjectWindows : ProjectCloser {
    override fun close(project: Project): Boolean {
        if (project.isDisposed) return true

        // The next new window opens where this one was, as after the platform's own Close Project.
        WindowManager.getInstance().updateDefaultFrameInfoOnProjectClose(project)
        val closed = ProjectManager.getInstance().closeAndDispose(project)
        // An explicit close: the IDE's next start does not reopen the project.
        RecentProjectsManager.getInstance().updateLastProjectPath()
        WelcomeFrame.showIfNoProjectOpened()
        return closed
    }
}
