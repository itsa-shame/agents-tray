package app.agentstoolkit.launcher.rpc

import java.io.IOException

/**
 * Cuts a byte stream into the channel's lines: UTF-8, each ending in `\n`, a `\r` before it dropped. Lines may arrive
 * in any chunks (a line split over several, several lines in one); a character split between chunks reads whole, as
 * lines are decoded only once complete. A line longer than [maxBytes] fails the stream.
 */
class LineDecoder(private val maxBytes: Int) {
    private var buffer = ByteArray(INITIAL_CAPACITY)
    private var size = 0

    /** The lines that [length] bytes of [chunk] complete, in order; the start of the next line is kept. */
    fun feed(chunk: ByteArray, length: Int = chunk.size): List<String> {
        val lines = ArrayList<String>()
        var start = 0
        for (index in 0 until length) {
            if (chunk[index] != NEWLINE) continue
            append(chunk, start, index - start)
            lines += takeLine()
            start = index + 1
        }
        append(chunk, start, length - start)
        return lines
    }

    private fun append(bytes: ByteArray, offset: Int, count: Int) {
        if (count == 0) return
        if (size.toLong() + count > maxBytes) throw IOException("A line is longer than $maxBytes bytes")
        if (size + count > buffer.size) buffer = buffer.copyOf(maxOf(buffer.size * 2, size + count))
        System.arraycopy(bytes, offset, buffer, size, count)
        size += count
    }

    private fun takeLine(): String {
        val end = if (size > 0 && buffer[size - 1] == RETURN) size - 1 else size
        val line = String(buffer, 0, end, Charsets.UTF_8)
        size = 0
        return line
    }

    private companion object {
        const val INITIAL_CAPACITY = 4096
        const val NEWLINE = '\n'.code.toByte()
        const val RETURN = '\r'.code.toByte()
    }
}
