package app.agentstoolkit.launcher.rpc

import org.junit.Assert.assertEquals
import org.junit.Assert.assertThrows
import org.junit.Test
import java.io.IOException

class LineDecoderTest {
    private val decoder = LineDecoder(1024)

    private fun feed(text: String) = decoder.feed(text.toByteArray(Charsets.UTF_8))

    @Test
    fun cutsLinesAtNewlines() {
        assertEquals(listOf("one", "two"), feed("one\ntwo\n"))
    }

    @Test
    fun dropsTheReturnBeforeANewline() {
        assertEquals(listOf("one", "two"), feed("one\r\ntwo\r\n"))
        assertEquals(listOf("a\rb"), feed("a\rb\n"))
    }

    @Test
    fun joinsALineSplitOverChunks() {
        assertEquals(emptyList<String>(), feed("{\"a\":"))
        assertEquals(emptyList<String>(), feed("1}\r"))
        assertEquals(listOf("{\"a\":1}"), feed("\n"))
    }

    @Test
    fun keepsTheStartOfTheNextLine() {
        assertEquals(listOf("one"), feed("one\ntw"))
        assertEquals(listOf("two", "three"), feed("o\nthree\nfou"))
        assertEquals(listOf("four"), feed("r\n"))
    }

    @Test
    fun readsACharacterSplitBetweenChunks() {
        val bytes = "Grüße 中\n".toByteArray(Charsets.UTF_8)
        val lines = bytes.map { decoder.feed(byteArrayOf(it)) }.flatten()

        assertEquals(listOf("Grüße 中"), lines)
    }

    @Test
    fun keepsEmptyLines() {
        assertEquals(listOf("", "x", ""), feed("\nx\n\r\n"))
    }

    @Test
    fun readsOnlyTheGivenLength() {
        val chunk = "one\ntwo\nthree\n".toByteArray(Charsets.UTF_8)

        assertEquals(listOf("one", "two"), decoder.feed(chunk, 8))
    }

    @Test
    fun failsALineLongerThanTheLimit() {
        val small = LineDecoder(8)
        small.feed("12345678".toByteArray())

        assertThrows(IOException::class.java) { small.feed("9".toByteArray()) }
    }

    @Test
    fun takesALineOfExactlyTheLimit() {
        val small = LineDecoder(8)

        assertEquals(listOf("12345678"), small.feed("12345678\n".toByteArray()))
    }
}
