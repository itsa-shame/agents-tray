using System.IO.Pipes;
using System.Text;
using AgentsToolkit.Cli.Relay;

namespace AgentsToolkit.Cli.Tests.Relay;

/// <summary>The relay's copying between ssh's stdin/stdout and the backend's channel, over pipes of this process.</summary>
public sealed class ByteRelayTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Bytes_go_both_ways_unchanged_and_the_input_s_end_ends_the_relay()
    {
        using var input = new Pipe();
        using var output = new Pipe();
        using var toBackend = new Pipe();
        using var fromBackend = new Pipe();
        await using var backend = new Duplex(fromBackend.Reader, toBackend.Writer);

        var relay = ByteRelay.RunAsync(input.Reader, output.Writer, backend, CancellationToken.None);
        await input.Writer.WriteAsync(Line("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"hello\"}"));
        Assert.Equal("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"hello\"}\n", await ReadAsync(toBackend.Reader));
        await fromBackend.Writer.WriteAsync(Line("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}"));
        Assert.Equal("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}\n", await ReadAsync(output.Reader));

        input.Writer.Dispose();
        Assert.Equal(RelayEnd.Input, await relay.WaitAsync(Timeout));
    }

    [Fact]
    public async Task The_backend_closing_its_channel_ends_the_relay()
    {
        using var input = new Pipe();
        using var output = new Pipe();
        using var toBackend = new Pipe();
        using var fromBackend = new Pipe();
        await using var backend = new Duplex(fromBackend.Reader, toBackend.Writer);

        var relay = ByteRelay.RunAsync(input.Reader, output.Writer, backend, CancellationToken.None);
        fromBackend.Writer.Dispose();

        Assert.Equal(RelayEnd.Backend, await relay.WaitAsync(Timeout));
    }

    private static byte[] Line(string text)
    {
        return Encoding.UTF8.GetBytes(text + "\n");
    }

    private static async Task<string> ReadAsync(Stream stream)
    {
        var buffer = new byte[1024];
        var read = await stream.ReadAsync(buffer).AsTask().WaitAsync(Timeout);
        return Encoding.UTF8.GetString(buffer, 0, read);
    }

    /// <summary>An anonymous pipe of this process: what is written to <see cref="Writer" /> is read from <see cref="Reader" />.</summary>
    private sealed class Pipe : IDisposable
    {
        public Stream Writer { get; }

        public Stream Reader { get; }

        public Pipe()
        {
            var server = new AnonymousPipeServerStream(PipeDirection.Out);
            Writer = server;
            Reader = new AnonymousPipeClientStream(PipeDirection.In, server.ClientSafePipeHandle);
        }

        public void Dispose()
        {
            Writer.Dispose();
            Reader.Dispose();
        }
    }

    /// <summary>The backend's channel as one stream over two pipes.</summary>
    private sealed class Duplex(Stream read, Stream write) : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
            write.Flush();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return read.Read(buffer, offset, count);
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return read.ReadAsync(buffer, cancellationToken);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            write.Write(buffer, offset, count);
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            return write.WriteAsync(buffer, cancellationToken);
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
