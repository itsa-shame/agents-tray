package app.agentstoolkit.launcher

import com.intellij.ide.AppLifecycleListener
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.project.Project
import com.intellij.openapi.project.ProjectManagerListener
import com.intellij.openapi.startup.ProjectActivity

/** Starts the link to the Agents Toolkit app once the IDE's first window is up. */
class LauncherStartup : AppLifecycleListener {
    override fun appFrameCreated(commandLineArgs: List<String>) {
        TrayLinkService.getInstance().start()
    }
}

/** A project opened: the backend gets the new list of folders (the link, once started, reads them itself first). */
class ProjectOpened : ProjectActivity {
    override suspend fun execute(project: Project) {
        runningLink()?.host?.refreshFolders()
    }
}

/** A project closed: the backend gets the new list of folders, and the project's agent tabs are gone. */
class ProjectClosed : ProjectManagerListener {
    override fun projectClosed(project: Project) {
        runningLink()?.host?.refreshFolders(closing = project)
    }
}

/** The link's service if it exists: none before the IDE's first window, and none is made just to hear of a project. */
private fun runningLink(): TrayLinkService? =
    ApplicationManager.getApplication().getServiceIfCreated(TrayLinkService::class.java)
