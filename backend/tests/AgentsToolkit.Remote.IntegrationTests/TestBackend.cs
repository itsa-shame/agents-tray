using AgentsToolkit.MachineHost.Runners;
using System.Collections.Concurrent;
using AgentsToolkit.Backend;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Backend.Rpc;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Client;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     A desktop backend of this build in this process, on a scratch data folder and channel, served as the tray app
///     serves it, and a client of it (the C# client, as the Windows app talks to it): the tests drive setups through the
///     backend's API, the CLI of this build answers ssh's askpass questions from that channel. Nothing touches the
///     user's own data folder or SSH files: the user's SSH files and key folder are scratch ones, and the askpass CLI
///     gets a scratch home. No terminal window ever opens: what the backend would start is kept in <see cref="Terminals" />.
/// </summary>
internal sealed class TestBackend : IAsyncDisposable
{
    public RemoteBackend Client { get; }

    /// <summary>The key folder the backend lists (<c>machines.publicKeys</c>) and makes pairs in.</summary>
    public string KeyFolder { get; }

    public string DataDir { get; }

    /// <summary>Every progress notification the client heard, in order.</summary>
    public IReadOnlyList<MachineProgress> Progress => [.. _progress];

    /// <summary>Every terminal the backend would have opened, in order (none was).</summary>
    public IReadOnlyList<ProcessStartSpec> Terminals => [.. _terminals];

    /// <summary>The tray's SSH configuration in the scratch data folder.</summary>
    public string SshConfig => Path.Combine(DataDir, "ssh", "config");

    /// <summary>The scratch home every process of the tray here runs on (its data folder under it, as on Windows).</summary>
    public string Home { get; }

    /// <summary>The local backend's runners (the local runners of servers' sessions among them).</summary>
    internal AgentsToolkit.MachineHost.Runners.RunnerRegistry Runners => _backend.Runners;

    /// <summary>What the servers may have: the user's answer, which the tests give themselves.</summary>
    internal ServerAccess Access => _backend.ServerAccess!;

    /// <summary>
    ///     What the tray's CLI needs to find this backend's data folder and channel: the scratch home as the user's
    ///     profile, so <c>%LOCALAPPDATA%\AgentsToolkit</c> is <see cref="DataDir" />.
    /// </summary>
    public IReadOnlyDictionary<string, string?> CliEnvironment => new Dictionary<string, string?>(StringComparer.Ordinal)
    {
        ["USERPROFILE"] = Home, ["HOME"] = Home, ["LOCALAPPDATA"] = Path.Combine(Home, "AppData", "Local"),
        ["XDG_DATA_HOME"] = Path.Combine(Home, ".local", "share"), ["TERM"] = "xterm-256color",
        ["AGENTS_TOOLKIT_ASKPASS"] = null, ["AGENTS_TOOLKIT_ACCOUNT"] = null
    };

    public static string Cli =>
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "agents-toolkit-cli.exe" : "agents-toolkit-cli");

    private readonly LocalBackend _backend;
    private readonly ConcurrentQueue<MachineProgress> _progress = new();
    private readonly BackendServer _server;
    private readonly Task _serving;
    private readonly ConcurrentQueue<ProcessStartSpec> _terminals;
    private bool _disposed;

    private TestBackend(RemoteBackend client, LocalBackend backend, BackendServer server, Task serving,
        string keyFolder, string dataDir, ConcurrentQueue<ProcessStartSpec> terminals, string home)
    {
        Home = home;
        Client = client;
        _backend = backend;
        _server = server;
        _serving = serving;
        _terminals = terminals;
        KeyFolder = keyFolder;
        DataDir = dataDir;
        client.Machines.Progress += (_, progress) => _progress.Enqueue(progress);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;

        _disposed = true;
        await Client.DisposeAsync();
        await _server.DisposeAsync();
        await _serving;
        await _backend.DisposeAsync();
    }

    /// <param name="local">The test's scratch folder.</param>
    /// <param name="archives">The folder of the server archives (the backend's <c>server/</c>).</param>
    /// <param name="channel">
    ///     The channel's folder in the data folder: a backend started again in this process takes another one (the
    ///     first one's pipe may linger a while on Windows).
    /// </param>
    /// <param name="memoryArchives">A folder holding the shared memory store's archives; null: it is never enabled here.</param>
    public static async Task<TestBackend> StartAsync(TempDir local, string archives, ILoggerFactory loggers,
        string channel = "backend", string? memoryArchives = null)
    {
        var home = local.Combine("home");
        // Where the tray's CLI started on this home looks: %LOCALAPPDATA%\AgentsToolkit, its backend channel in backend\.
        var dataDir = Path.Combine(home, "AppData", "Local", "AgentsToolkit");
        var instance = Path.Combine(dataDir, channel);
        Directory.CreateDirectory(Path.Combine(home, "AppData", "Local"));
        Directory.CreateDirectory(Path.Combine(home, ".ssh"));
        var user = new SshUserFiles(Path.Combine(home, ".ssh", "config"), Path.Combine(home, ".ssh", "known_hosts"));
        await File.WriteAllTextAsync(user.Config, "");
        var terminals = new ConcurrentQueue<ProcessStartSpec>();
        var options = new BackendOptions(Host.Current, Cli)
        {
            StartProcess = spec =>
            {
                terminals.Enqueue(spec);
                return null;
            },
            DataDir = dataDir,
            InstanceDir = instance,
            SshUserFiles = user,
            SshKeyFolder = local.Combine("keys"),
            ServerArchives = archives,
            MemoryArchives = memoryArchives,
            // The agents' folders of the scratch home: this backend writes into them (the shared memory's entries),
            // and must never reach the ones of whoever runs the tests.
            Agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, home),
                new CodexPaths(Path.Combine(home, ".codex")), new AntigravityPaths(Path.Combine(home, ".gemini"))),
            SetupEnvironment = new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["USERPROFILE"] = home, ["HOME"] = home, ["XDG_DATA_HOME"] = Path.Combine(home, ".local", "share")
            }
        };
        var backend = BackendFactory.Open(options, loggers);
        var listener = LocalTransports.For(instance, BackendProtocol.SocketName).Listen();
        var server = new BackendServer(backend, listener, loggers.CreateLogger<BackendServer>());
        var serving = server.RunAsync();
        var client = await RemoteBackend.ConnectAsync(new BackendClientOptions(instance, "integration tests"),
            loggers.CreateLogger<TestBackend>());
        return new TestBackend(client, backend, server, serving, options.SshKeyFolder, options.DataDir, terminals, home);
    }

    /// <summary>The steps of a run, in the order they were reported, each once.</summary>
    public IReadOnlyList<SetupStep> StepsOf(string run, StepState state)
    {
        return Progress.Where(item => item.Run == run && item.State == state).Select(item => item.Step).Distinct().ToList();
    }

    /// <summary>A run's output lines of one step.</summary>
    public string OutputOf(string run, SetupStep step)
    {
        return string.Join("\n", Progress.Where(item => item.Run == run && item.Step == step && item.Output is not null)
            .Select(item => item.Output));
    }
}
