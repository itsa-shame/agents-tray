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
///     127.0.0.1:&lt;port&gt;</c> listens there until it is ended, answers <c>GET /healthz</c>, the pages' JSON API with
///     the token (<see cref="MemoryStoreApi" />) and refuses every request without it; <c>hook … --check-capture</c> names no project for a folder;
///     <c>write-page</c> keeps the page as a file while the store listens. No agent is wired.
/// </summary>
public sealed class MemoryStoreEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "ai-memory";

    public const string Version = "3.7.5";

    private const string ContentLength = "Content-Length:";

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
        if (Arguments.Has(args, "hook") && Arguments.Has(args, "--check-capture")) return CheckCapture();
        if (Arguments.Has(args, "write-page")) return WritePage(dataDir, args);
        if (args is [.., "reset", "--confirm"]) return Reset(dataDir);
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

    /// <summary>Where a page is kept: <c>wiki/&lt;workspace&gt;/&lt;project&gt;/&lt;path&gt;</c> of the data folder.</summary>
    public static string PageFile(string dataDir, string workspace, string project, string path)
    {
        return Path.Combine([dataDir, "wiki", workspace, project, .. path.Split('/')]);
    }

    /// <summary>The page's text as the stand-in keeps it: the title, the kind and the tags above the body.</summary>
    public static string PageText(string title, string kind, IEnumerable<string> tags, string body)
    {
        return $"---\ntitle: {title}\nkind: {kind}\ntags: [{string.Join(", ", tags)}]\n---\n\n{body}";
    }

    /// <summary>
    ///     <c>hook … --check-capture</c>: how the store sees the folder it is run in. The stand-in reads no marker and
    ///     no remote, so the scope names no project and the tray takes the folder's name.
    /// </summary>
    private int CheckCapture()
    {
        context.Input.ReadToEnd();
        Console.Out.Write("{\"capture\":true,\"scope\":{\"workspace\":\"default\",\"project\":null,\"identity\":null}}\n");
        Console.Out.Flush();
        return 0;
    }

    /// <summary>
    ///     <c>write-page --workspace W --project P --path X --kind K --tag T… --title N --body -</c>: the page from the
    ///     input, kept as a file. As the real program, it writes through the running store and fails without one.
    /// </summary>
    private int WritePage(string dataDir, string[] args)
    {
        var workspace = Arguments.ValueAfter(args, "--workspace") ?? "default";
        if (Arguments.ValueAfter(args, "--project") is not { Length: > 0 } project ||
            Arguments.ValueAfter(args, "--path") is not { Length: > 0 } path || path.Split('/').Contains("..") ||
            Arguments.ValueAfter(args, "--body") != "-")
            return Fail("error: write-page needs --project, --path and --body - (the stand-in reads the body from the input)");

        if (!Answers(dataDir)) return Fail("Error: writing page via server\nCaused by: connection refused");

        var tags = args.Select((arg, index) => (arg, index)).Where(pair => pair.arg == "--tag" && pair.index + 1 < args.Length)
            .Select(pair => args[pair.index + 1]);
        var file = PageFile(dataDir, workspace, project, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, PageText(Arguments.ValueAfter(args, "--title") ?? "", Arguments.ValueAfter(args, "--kind") ?? "fact",
            tags, context.Input.ReadToEnd()));
        _logger.LogInformation("ai-memory (emulated): wrote {Project}/{Path}", project, path);
        return 0;
    }

    /// <summary>
    ///     <c>reset --confirm</c>: the pages, the index and the raw data removed, their folders left. As the real
    ///     program on Windows, it fails while the store runs: its files are in use then.
    /// </summary>
    private int Reset(string dataDir)
    {
        if (Answers(dataDir))
            return Fail("Error: removing db\nCaused by: The process cannot access the file because it is being used by another process.");

        foreach (var folder in new[] { "wiki", "db", "raw" })
        {
            var path = Path.Combine(dataDir, folder);
            if (Directory.Exists(path)) Directory.Delete(path, true);
            Directory.CreateDirectory(path);
        }

        _logger.LogInformation("ai-memory (emulated): reset {DataDir}", dataDir);
        return 0;
    }

    /// <summary>Whether a store listens on the port the data folder's configuration binds.</summary>
    private static bool Answers(string dataDir)
    {
        var config = Path.Combine(dataDir, "config.toml");
        var bind = File.Exists(config)
            ? File.ReadLines(config).FirstOrDefault(line => line.StartsWith("bind = \"", StringComparison.Ordinal))
            : null;
        if (Port(bind?["bind = \"".Length..].TrimEnd('"')) is not { } port) return false;

        try
        {
            using var client = new TcpClient();
            client.Connect(IPAddress.Loopback, port);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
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
                await AnswerAsync(client, dataDir);
            }
            catch (IOException)
            {
                // The caller went away mid-request.
            }
        }
    }

    private static async Task AnswerAsync(TcpClient client, string dataDir)
    {
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.Latin1, false, 1024, true);
        var request = await reader.ReadLineAsync() ?? "";
        var token = File.ReadAllText(Path.Combine(dataDir, "auth-tokens", "default")).Trim();
        var known = false;
        var length = 0;
        while (await reader.ReadLineAsync() is { Length: > 0 } header)
        {
            known |= header.Equals($"Authorization: Bearer {token}", StringComparison.OrdinalIgnoreCase);
            if (header.StartsWith(ContentLength, StringComparison.OrdinalIgnoreCase))
                length = int.Parse(header[ContentLength.Length..], CultureInfo.InvariantCulture);
        }

        // Latin-1 keeps a byte per character, so the length counts and the bytes come back as they were.
        var posted = new char[length];
        // An empty read would wait for more bytes, and none come after a GET.
        if (length > 0) await reader.ReadBlockAsync(posted);
        var (status, answer) = Reply(request, known, dataDir, Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(posted)));
        var body = Encoding.UTF8.GetBytes(answer);
        var head = $"HTTP/1.1 {status}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
        await stream.WriteAsync(body);
    }

    /// <param name="known">The request carries the store's token.</param>
    private static (string Status, string Body) Reply(string request, bool known, string dataDir, string posted)
    {
        if (request.StartsWith("GET /healthz ", StringComparison.Ordinal)) return ("200 OK", "{\"status\":\"ok\"}");

        if (!known) return ("401 Unauthorized", "{\"error\":\"auth required\"}");

        if (request.StartsWith("POST /mcp ", StringComparison.Ordinal)) return ("200 OK", MemoryStoreApi.Write(dataDir, posted));

        return request.Split(' ') is ["GET", var target, ..] &&
               MemoryStoreApi.Answer(dataDir, target.Split('?')[0]) is { } answer
            ? ("200 OK", answer)
            : ("404 Not Found", "");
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
