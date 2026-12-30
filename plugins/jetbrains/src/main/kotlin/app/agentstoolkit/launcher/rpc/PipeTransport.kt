package app.agentstoolkit.launcher.rpc

import kotlinx.coroutines.suspendCancellableCoroutine
import java.nio.ByteBuffer
import java.nio.channels.AsynchronousFileChannel
import java.nio.channels.CompletionHandler
import java.nio.file.Path
import java.nio.file.StandardOpenOption
import kotlin.coroutines.resume
import kotlin.coroutines.resumeWithException

/**
 * A Windows named pipe opened for overlapped I/O through the JDK's AsynchronousFileChannel. A handle opened for
 * synchronous I/O (RandomAccessFile, FileChannel) runs one operation at a time, so a pending read would hold every write;
 * overlapped reads and writes run at the same time. The position the channel asks for is ignored by pipes. When the
 * backend ends the connection, a read fails ("The pipe has been ended"), which ends the peer's stream.
 */
class PipeTransport private constructor(private val channel: AsynchronousFileChannel) : RpcTransport {
    override suspend fun read(buffer: ByteArray): Int = await { handler -> channel.read(ByteBuffer.wrap(buffer), 0L, null, handler) }

    override suspend fun write(bytes: ByteArray) {
        val data = ByteBuffer.wrap(bytes)
        while (data.hasRemaining()) await { handler -> channel.write(data, 0L, null, handler) }
    }

    override fun close() {
        try {
            channel.close()
        } catch (error: java.io.IOException) {
            // closed already
        }
    }

    private suspend fun await(start: (CompletionHandler<Int, Any?>) -> Unit): Int = suspendCancellableCoroutine { continuation ->
        continuation.invokeOnCancellation { close() }
        start(object : CompletionHandler<Int, Any?> {
            override fun completed(result: Int, attachment: Any?) = continuation.resume(result)

            override fun failed(error: Throwable, attachment: Any?) = continuation.resumeWithException(error)
        })
    }

    companion object {
        /** Opens the pipe at [path] (`\\.\pipe\<name>`); fails when no server has it, or all its instances are busy. */
        fun open(path: String): PipeTransport =
            PipeTransport(AsynchronousFileChannel.open(Path.of(path), StandardOpenOption.READ, StandardOpenOption.WRITE))
    }
}
