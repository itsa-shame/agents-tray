package app.agentstoolkit.launcher.rpc

/**
 * A connected byte stream to the other end of a JSON-RPC connection. One read and one write may run at the same time:
 * the peer reads all the time and writes whenever it has something to say.
 */
interface RpcTransport {
    /** Reads into [buffer] from its start; the number of bytes read, or -1 at the end of the stream. */
    suspend fun read(buffer: ByteArray): Int

    /** Writes all of [bytes]. */
    suspend fun write(bytes: ByteArray)

    /** Ends the connection; a read or write in progress fails or ends. Calling it again does nothing. */
    fun close()
}
