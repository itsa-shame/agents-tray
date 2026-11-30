using System.Text;
using AgentsTray.Core.IO;

namespace AgentsTray.Core.Tests.IO;

public class PlainConsoleTests
{
    [Fact]
    public void Writes_utf8_without_a_bom_and_flushes_every_line()
    {
        using var stream = new MemoryStream();
        var writer = PlainConsole.Over(stream);

        writer.WriteLine("Status line already set in /home/user/.claude/settings.json");
        var first = stream.ToArray();
        writer.Write("ё");

        Assert.Equal("Status line already set in /home/user/.claude/settings.json" + Environment.NewLine,
            Encoding.UTF8.GetString(first));
        Assert.Equal(0x53, first[0]); // no BOM, no escape sequence before the text
        Assert.Equal(new byte[] { 0xD1, 0x91 }, stream.ToArray()[first.Length..]);
    }

    [Fact]
    public void A_reader_that_has_gone_is_ignored_from_then_on()
    {
        var stream = new ClosedPipe();
        var writer = PlainConsole.Over(stream);

        writer.WriteLine("first");
        writer.WriteLine("second");
        writer.Flush();

        Assert.Equal(1, stream.Writes);
    }

    /// <summary>A pipe whose reader has gone: every write fails as EPIPE does.</summary>
    private sealed class ClosedPipe : Stream
    {
        public int Writes { get; private set; }

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => 0;

        public override long Position { get; set; }

        public override void Write(byte[] buffer, int offset, int count)
        {
            Write(buffer.AsSpan(offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Writes++;
            throw new IOException("Broken pipe");
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }
    }
}