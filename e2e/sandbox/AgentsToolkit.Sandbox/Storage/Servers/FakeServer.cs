using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     One fake server of a sandbox (<c>&lt;sandbox&gt;/s/&lt;n&gt;/</c>, short names: a Unix socket's path is limited to
///     104 bytes on macOS and a real server backend's socket lies deep in the server's home): its scenario
///     (<c>server.json</c>, the harness's), its state (<c>state.json</c>, the stand-ins'), the service user's home
///     (<c>h/</c>), the server side's own sandbox file, the tmux stand-in's sessions, its programs (<c>bin/</c>) and the log
///     of every call a stand-in played for it (<c>calls.jsonl</c>), which the specs read.
/// </summary>
public sealed class FakeServer(string root)
{
    public string Root { get; } = root;

    public string ScenarioFile => Path.Combine(Root, "server.json");

    public string StateFile => Path.Combine(Root, "state.json");

    public string CallsFile => Path.Combine(Root, "calls.jsonl");

    /// <summary>The service user's home: where ssh starts its commands.</summary>
    public string Home => Path.Combine(Root, "h");

    /// <summary>The server side's sandbox file: its processes count as the server's, never as this computer's agents.</summary>
    public string SandboxFile => Path.Combine(Root, "sandbox.json");

    /// <summary>The server's programs first on its PATH: tmux (the stand-in), git.</summary>
    public string Bin => Path.Combine(Root, "bin");

    public string TmuxDir => Path.Combine(Root, "tmux");

    /// <summary>The variable that tells a process of the server side which fake server it runs on.</summary>
    public const string Variable = "AGENTS_TOOLKIT_FAKE_SERVER";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <exception cref="InvalidDataException">The scenario does not read.</exception>
    public ServerScenario Scenario()
    {
        return ServerScenario.Read(ScenarioFile);
    }

    /// <summary>The state as the stand-ins left it; before any change, what the scenario says the server holds.</summary>
    public ServerState State(string selfOwner)
    {
        if (File.Exists(StateFile))
            return JsonSerializer.Deserialize<ServerState>(SharedFile.ReadAllText(StateFile), Json) ?? new ServerState();

        var scenario = Scenario();
        var record = scenario.Existing is { } existing ? InstallRecordText.FromScenario(existing, selfOwner) : null;
        return new ServerState
        {
            Record = record,
            ServiceUser = scenario.ServiceUserTaken || record is { UserCreated: true },
            Linger = record is { LingerSet: true },
            Helper = record is { State: "installed" },
            Build = record is { Build.Length: > 0 } ? record.Build : null
        };
    }

    /// <summary>The state changed under the lock, so two stand-ins never lose each other's change; the new state.</summary>
    public ServerState Update(string selfOwner, Func<ServerState, ServerState> change)
    {
        using var held = FileLock.For(StateFile);
        var next = change(State(selfOwner));
        SharedFile.WriteAllTextAtomic(StateFile, JsonSerializer.Serialize(next, Json));
        return next;
    }

    /// <summary>A call a stand-in played, appended to <c>calls.jsonl</c> with the time.</summary>
    public void Record(JsonObject call)
    {
        call["time"] = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        using var held = FileLock.For(CallsFile);
        JsonLines.Append(CallsFile, call);
    }

    /// <summary>A path of the server's file system: the service user's home's own paths are the fake home's.</summary>
    public string OnDisk(string serverPath)
    {
        return ServerPaths.OnDisk(this, serverPath);
    }
}
