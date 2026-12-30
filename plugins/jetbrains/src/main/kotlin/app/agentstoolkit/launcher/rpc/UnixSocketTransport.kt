package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.runInterruptible
import java.io.IOException
import java.net.StandardProtocolFamily
import java.net.UnixDomainSocketAddress
import java.nio.ByteBuffer
import java.nio.channels.SocketChannel
import java.nio.file.Path

/**
 * A Unix domain socket (macOS, Linux; Windows 10 and later have them too). A blocking SocketChannel reads on one thread
 * while another writes; each runs on Dispatchers.IO, and cancelling one closes the channel.
 */
class UnixSocketTransport private constructor(private val channel: SocketChannel) : RpcTransport {
    override suspend fun read(buffer: ByteArray): Int = runInterruptible(Dispatchers.IO) {
        channel.read(ByteBuffer.wrap(buffer))
    }

    override suspend fun write(bytes: ByteArray) = runInterruptible(Dispatchers.IO) {
        val data = ByteBuffer.wrap(bytes)
        while (data.hasRemaining()) channel.write(data)
    }

    override fun close() {
        try {
            channel.close()
        } catch (error: IOException) {
            // closed already
        }
    }

    companion object {
        /** Connects to the socket file at [path]; fails when nothing listens there. */
        fun open(path: Path): UnixSocketTransport {
            val channel = SocketChannel.open(StandardProtocolFamily.UNIX)
            try {
                channel.connect(UnixDomainSocketAddress.of(path))
            } catch (error: IOException) {
                channel.close()
                throw error
            }
            return UnixSocketTransport(channel)
        }
    }
}
