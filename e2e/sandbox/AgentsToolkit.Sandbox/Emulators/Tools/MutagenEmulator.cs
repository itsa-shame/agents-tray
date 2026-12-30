using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Mutagen;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays Mutagen 0.18's CLI as the tray drives it (Core's MutagenCli and MutagenDaemon; the harness puts it in the
///     sandbox's data folder as the installed <c>mutagen/0.18.1/mutagen</c>, with the marker the installer writes):
///     <c>daemon run</c> (<see cref="MutagenDaemonLoop" />), <c>daemon stop</c>, and <c>sync create / list / flush / pause
///     / resume / terminate</c> over <see cref="MutagenStore" />. Every command but <c>daemon run</c> fails as Mutagen's
///     does while no daemon answers. The daemon copies files on this disk between the folder and the fake server's copy:
///     no ssh, no agent install.
/// </summary>
public sealed class MutagenEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "mutagen";

    private static readonly TimeSpan FlushLimit = TimeSpan.FromSeconds(55);

    private readonly ILogger _logger = context.Logs.CreateLogger<MutagenEmulator>();

    public async Task<int> RunAsync()
    {
        var args = context.Args.ToArray();
        if (MutagenStore.FromEnvironment() is not { } store)
        {
            _logger.LogError("Error: MUTAGEN_DATA_DIRECTORY is not set (the stand-in runs only with the tray's own data folder)");
            return 1;
        }

        if (args is ["daemon", "run"]) return await new MutagenDaemonLoop(store, _logger).RunAsync();
        if (args is ["version"]) return Print("0.18.1");
        if (!store.DaemonRuns())
        {
            _logger.LogError("Error: unable to connect to daemon: connection refused (is the daemon running?)");
            return 1;
        }

        return args switch
        {
            ["daemon", "stop"] => await StopAsync(store),
            ["sync", "list", "--template", var template] => List(store, template),
            ["sync", "create", .. var rest] => Create(store, rest),
            ["sync", "flush", var name] => await FlushAsync(store, name),
            ["sync", "pause", var name] => Change(store, name, "pause", session => session with { Paused = true }),
            ["sync", "resume", var name] => Change(store, name, "resume", session => session with { Paused = false }),
            ["sync", "terminate", var name] => Terminate(store, name),
            _ => Unknown(args)
        };
    }

    private static async Task<int> StopAsync(MutagenStore store)
    {
        await File.WriteAllTextAsync(store.StopFile, "stop");
        for (var i = 0; i < 40 && store.DaemonRuns(); i++) await Task.Delay(125);
        return 0;
    }

    private static int List(MutagenStore store, string template)
    {
        var sessions = store.List();
        return Print(template.Contains("len", StringComparison.Ordinal)
            ? sessions.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : MutagenListJson.Of(sessions));
    }

    /// <summary><c>sync create --name n [--label k=v]… --mode two-way-safe --ignore-vcs … --configuration-file f alpha host:path</c>.</summary>
    private int Create(MutagenStore store, IReadOnlyList<string> rest)
    {
        var name = Arguments.ValueAfter(rest, "--name");
        var positional = Positionals(rest);
        if (name is null || positional.Count != 2 || positional[1].IndexOf(':') <= 0)
            return Fail("Error: unable to create synchronization session: invalid arguments");
        if (store.Find(name) is not null) return Fail($"Error: unable to create synchronization session: a session named {name} exists");

        var beta = positional[1];
        var host = beta[..beta.IndexOf(':')];
        var server = SyncServers.Resolve(host, _logger);
        if (server is null || server.Scenario().Connection != Storage.Servers.Models.ServerReach.Up)
            return Fail($"Error: unable to create synchronization session: unable to connect to beta: unable to connect to {host}");

        var labels = rest.Select((word, i) => (word, i)).Where(pair => pair.word == "--label" && pair.i + 1 < rest.Count)
            .Select(pair => rest[pair.i + 1].Split('=', 2)).Where(pair => pair.Length == 2)
            .ToDictionary(pair => pair[0], pair => pair[1], StringComparer.Ordinal);
        var session = new SyncSession(name, "sync_" + Guid.NewGuid().ToString("N")[..20], Path.GetFullPath(positional[0]), host,
            beta[(beta.IndexOf(':') + 1)..]) { Labels = labels, Ignores = Ignores(Arguments.ValueAfter(rest, "--configuration-file")) };
        store.Save(session);
        server.Record(new JsonObject { ["program"] = Name, ["kind"] = "create", ["name"] = name, ["path"] = session.BetaPath });
        return Print($"Created session {session.Identifier}");
    }

    private async Task<int> FlushAsync(MutagenStore store, string name)
    {
        var asked = store.Update(name, session => session with { FlushesAsked = session.FlushesAsked + 1 });
        if (asked is null) return Fail($"Error: unable to locate requested sessions: {name}");

        var deadline = DateTime.UtcNow + FlushLimit;
        while (DateTime.UtcNow < deadline)
        {
            var now = store.Find(name);
            if (now is null || now.Paused) return Fail("Error: unable to flush session: session is paused");
            if (!now.BetaConnected) return Fail("Error: unable to flush session: session is not connected");
            if (now.FlushesDone >= asked.FlushesAsked) return 0;
            await Task.Delay(100);
        }

        return Fail("Error: unable to flush session: flush timed out");
    }

    private int Change(MutagenStore store, string name, string verb, Func<SyncSession, SyncSession> change)
    {
        return store.Update(name, change) is null ? Fail($"Error: unable to {verb} session: unable to locate requested sessions") : 0;
    }

    private int Terminate(MutagenStore store, string name)
    {
        if (store.Find(name) is not { } session) return Fail("Error: unable to terminate session: unable to locate requested sessions");
        if (SyncServers.Resolve(session.BetaHost, _logger)?.Scenario().KeepSessions == true)
            return Fail("Error: unable to terminate session: unable to stop synchronization");

        store.Remove(session.Name);
        return 0;
    }

    /// <summary>The configuration file's <c>paths:</c> list (each a JSON-quoted pattern, as the tray writes it).</summary>
    public static IReadOnlyList<string> Ignores(string? file)
    {
        if (file is null || !File.Exists(file)) return [];

        return File.ReadAllLines(file).Select(line => line.Trim()).Where(line => line.StartsWith("- ", StringComparison.Ordinal))
            .Select(line => line[2..].Trim()).Select(value => value.StartsWith('"')
                ? JsonNode.Parse(value)!.GetValue<string>()
                : value).ToList();
    }

    private static List<string> Positionals(IReadOnlyList<string> rest)
    {
        string[] withValue = ["--name", "--label", "--mode", "--configuration-file"];
        var positional = new List<string>();
        for (var i = 0; i < rest.Count; i++)
        {
            if (withValue.Contains(rest[i])) i++;
            else if (!rest[i].StartsWith("--", StringComparison.Ordinal)) positional.Add(rest[i]);
        }

        return positional;
    }

    private static int Print(string text)
    {
        Console.Out.Write(text + "\n");
        Console.Out.Flush();
        return 0;
    }

    private int Fail(string message)
    {
        _logger.LogError("{Message}", message);
        return 1;
    }

    private int Unknown(IReadOnlyList<string> args)
    {
        return Fail($"Error: unknown command \"{string.Join(' ', args)}\" (not played by the stand-in)");
    }
}
