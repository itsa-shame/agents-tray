using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AgentsTray.Core.IO;

/// <summary>
///     Standard output and error without .NET's terminal setup on macOS and Linux: there System.Console's first write
///     reads
///     terminfo and sends the terminal's keypad_xmit (<c>ESC[?1h ESC=</c>) ahead of the text, and never takes it back, so
///     the lines an installer printed through the CLI started with escape sequences. Commands that only print lines write
///     to the raw descriptors instead; the interactive ones (run, switch) keep System.Console.
/// </summary>
public static class PlainConsole
{
    private const int StandardOutput = 1;
    private const int StandardError = 2;

    /// <summary>
    ///     Points Console.Out and Console.Error at the raw descriptors. Nothing on Windows (no terminfo there) or for a
    ///     descriptor that cannot be used.
    /// </summary>
    public static void Use()
    {
        if (OperatingSystem.IsWindows()) return;

        if (Writer(StandardOutput) is { } output) Console.SetOut(output);

        if (Writer(StandardError) is { } error) Console.SetError(error);
    }

    /// <summary>
    ///     A UTF-8 writer (no BOM) that flushes every write and, like System.Console, ignores a reader that has gone (a
    ///     closed pipe).
    /// </summary>
    public static TextWriter Over(Stream stream)
    {
        return TextWriter.Synchronized(new StreamWriter(new ReaderGoneTolerantStream(stream), new UTF8Encoding(false))
            { AutoFlush = true });
    }

    private static TextWriter? Writer(int descriptor)
    {
        try
        {
            return Over(new FileStream(new SafeFileHandle(descriptor, false), FileAccess.Write, 0));
        }
        catch (Exception error) when (error is IOException or ArgumentException or UnauthorizedAccessException
                                          or NotSupportedException)
        {
            // A closed or unusual descriptor: System.Console copes with those, so it stays.
            return null;
        }
    }

    /// <summary>Writes through to the inner stream; a write or flush that fails because the reader has gone is dropped.</summary>
    private sealed class ReaderGoneTolerantStream(Stream inner) : Stream
    {
        private bool _gone;

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            Write(buffer.AsSpan(offset, count));
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (_gone) return;

            try
            {
                inner.Write(buffer);
            }
            catch (IOException)
            {
                _gone = true;
            }
        }

        public override void Flush()
        {
            if (_gone) return;

            try
            {
                inner.Flush();
            }
            catch (IOException)
            {
                _gone = true;
            }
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) inner.Dispose();

            base.Dispose(disposing);
        }
    }
}