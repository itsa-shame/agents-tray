using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using AgentsTray.Sandbox.Helpers;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Sandbox.Emulators.Tools;

/// <summary>
///     Plays ai-memory, the shared memory's store, as the tray drives it (Core's MemorySetup and MemoryServer; the
///     harness puts it in the sandbox's data folder as the installed <c>memory/&lt;version&gt;/ai-memory</c>, with the
///     marker the installer writes): <c>--data-dir &lt;dir&gt; init</c> makes the data folder's layout, its token and a
///     configuration with the store's default port; <c>--data-dir &lt;dir&gt; serve --transport http --bind
///     127.0.0.1:&lt;port&gt;</c> listens there until it is ended, answers <c>GET /healthz</c> and refuses every other
///     route as a request without the token. No page is stored and no agent is wired.
/// </summary>
public sealed class MemoryStoreEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "ai-memory";

    public const string Version = "3.7.5";

    /// <summary>The store's own default port, which its <c>init</c> writes.</summary>
    public const int DefaultPort = 49374;

    private readonly ILogger _logger = context.Logs.CreateLogger<MemoryStoreEmulator>();

    public async Task<int> RunAsync()
    {
        var args = context.Args.ToArray();
        if (args is ["--version"])
        {
            Console.Out.Write($"ai-memory {Version}\n");
            Console.Out.Flush();
            return 0;
        }

        if (Arguments.ValueAfter(args, "--data-dir") is not { Length: > 0 } dataDir)
            return Fail("error: the stand-in runs only with --data-dir (the tray's own data folder)");

        if (args is [.., "init"]) return Init(dataDir);
        if (Arguments.Has(args, "serve") && Arguments.ValueAfter(args, "--transport") == "http" &&
            Port(Arguments.ValueAfter(args, "--bind")) is { } port)
            return await ServeAsync(dataDir, port);

        return Fail($"error: unrecognized subcommand '{string.Join(' ', args)}' (not played by the stand-in)");
    }

    /// <summary>The layout, the token and the configuration the real <c>init</c> leaves.</summary>
    private int Init(string dataDir)
    {
        foreach (var folder in new[] { "wiki", "raw", "db", "models", "auth-tokens" })
            Directory.CreateDirectory(Path.Combine(dataDir, folder));
        var token = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        File.WriteAllText(Path.Combine(dataDir, "auth-tokens", "default"), token + "\n");
        File.WriteAllText(Path.Combine(dataDir, "config.toml"), ConfigText());
        _logger.LogInformation("ai-memory (emulated): init complete in {DataDir}", dataDir);
        return 0;
    }

    public static string ConfigText()
    {
        return "# ai-memory configuration (the sandbox's stand-in).\n" +
               "language = \"en\"\n\n" +
               $"bind = \"127.0.0.1:{DefaultPort.ToString(CultureInfo.InvariantCulture)}\"\n\n" +
               "# backfill_on_start = true\n\n" +
               "[auth]\n" +
               "bearer_token_file = \"auth-tokens/default\"\n";
    }

    private async Task<int> ServeAsync(string dataDir, int port)
    {
        if (!File.Exists(Path.Combine(dataDir, "config.toml")))
            return Fail($"error: {dataDir} is not initialised (run init first)");

        using var listener = new TcpListener(IPAddress.Loopback, port);
        try
        {
            listener.Start();
        }
        catch (SocketException error)
        {
            return Fail($"error: could not bind 127.0.0.1:{port}: {error.Message}");
        }

        _logger.LogInformation("ai-memory (emulated): MCP HTTP server ready local_addr=127.0.0.1:{Port}", port);
        while (true)
        {
            using var client = await listener.AcceptTcpClientAsync();
            try
            {
                await AnswerAsync(client);
            }
            catch (IOException)
            {
                // The caller went away mid-request.
            }
        }
    }

    private static async Task AnswerAsync(TcpClient client)
    {
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, true);
        var request = await reader.ReadLineAsync() ?? "";
        while (await reader.ReadLineAsync() is { Length: > 0 })
        {
            // The headers: not needed.
        }

        var (status, body) = request.StartsWith("GET /healthz ", StringComparison.Ordinal)
            ? ("200 OK", "{\"status\":\"ok\"}")
            : ("401 Unauthorized", "{\"error\":\"auth required\"}");
        var head = $"HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head + body));
    }

    private static int? Port(string? bind)
    {
        const string loopback = "127.0.0.1:";
        return bind is not null && bind.StartsWith(loopback, StringComparison.Ordinal) &&
               int.TryParse(bind[loopback.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var port) &&
               port is > 0 and <= IPEndPoint.MaxPort
            ? port
            : null;
    }

    private int Fail(string message)
    {
        _logger.LogError("{Message}", message);
        return 1;
    }
}
