package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import java.io.IOException

/** Opens connections to the backend's channel. */
object Connector {
    /**
     * A connection to [endpoint]; null when nothing answers there now: no backend (the tray is not running), the pipe's
     * instances all busy, the socket refusing.
     */
    suspend fun connect(endpoint: Endpoint): RpcTransport? = withContext(Dispatchers.IO) {
        try {
            when (endpoint) {
                is Endpoint.Pipe -> PipeTransport.open(endpoint.path)
                is Endpoint.UnixSocket -> UnixSocketTransport.open(endpoint.path)
            }
        } catch (error: IOException) {
            null
        } catch (error: UnsupportedOperationException) {
            null // no Unix domain sockets on this system
        }
    }
}
