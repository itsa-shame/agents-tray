package app.agentstoolkit.launcher

import app.agentstoolkit.launcher.link.AttachInfo
import app.agentstoolkit.launcher.link.TrayLink
import app.agentstoolkit.launcher.rpc.Connector
import app.agentstoolkit.launcher.rpc.Endpoint
import com.intellij.openapi.application.ApplicationInfo
import com.intellij.openapi.application.ApplicationManager
import com.intellij.openapi.components.Service
import com.intellij.openapi.diagnostic.Logger
import kotlinx.coroutines.CoroutineScope
import java.util.Properties
import java.util.concurrent.atomic.AtomicBoolean

/**
 * The plugin's link to the Agents Toolkit app, for the whole IDE: its [host] (folders, agents' tabs) and the connection to
 * the backend, which runs in the service's scope (cancelled when the IDE exits or the plugin unloads).
 */
@Service(Service.Level.APP)
class TrayLinkService(private val scope: CoroutineScope) {
    val host = IdeLaunchHost(TerminalOpener, ProjectWindows)
    private val started = AtomicBoolean()

    /** Starts connecting to the backend; a second call does nothing. */
    fun start() {
        if (!started.compareAndSet(false, true)) return
        host.refreshFolders()
        val endpoint = Endpoint.of(TrayFolders.dataFolder(), HostOs.current())
        val app = ApplicationInfo.getInstance()
        val info = AttachInfo(TrayFolders.appId(app.build.productCode), ProcessHandle.current().pid(), PLUGIN_VERSION, app.fullVersion)
        LOG.info("Agents Toolkit: connecting to $endpoint as ${info.app} (plugin $PLUGIN_VERSION)")
        TrayLink(scope, { Connector.connect(endpoint) }, host, info).start()
    }

    companion object {
        /** This plugin's version (gradle.properties, written into plugin.properties by the build). */
        val PLUGIN_VERSION: String by lazy {
            TrayLinkService::class.java.getResourceAsStream("plugin.properties")?.use { stream ->
                Properties().apply { load(stream) }.getProperty("version")
            } ?: "unknown"
        }

        private val LOG = Logger.getInstance(TrayLinkService::class.java)

        fun getInstance(): TrayLinkService = ApplicationManager.getApplication().getService(TrayLinkService::class.java)
    }
}
