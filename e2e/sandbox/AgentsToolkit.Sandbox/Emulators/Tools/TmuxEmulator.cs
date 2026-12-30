using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Helpers;
using AgentsToolkit.Sandbox.Services.Tmux;
using AgentsToolkit.Sandbox.Services.Tmux.Models;
using AgentsToolkit.Sandbox.Storage.Servers;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Emulators.Tools;

/// <summary>
///     Plays tmux on a fake server (<see cref="TmuxHost" /> puts it on the server's PATH): the commands the tray's
///     <c>attach</c> runs (<c>has-session</c>, <c>list-sessions</c>, <c>new-session</c>, <c>attach-session</c>,
///     <c>source-file</c>) and those a test uses to look and act (<c>capture-pane -p</c>, <c>send-keys</c>,
///     <c>detach-client</c>, <c>kill-session</c>, <c>kill-server</c>), over <see cref="TmuxStore" />; and, with
///     <see cref="TmuxSessionHost.Switch" />, a session's host. <c>-S</c>, <c>-f</c>, <c>-L</c> and <c>-u</c> are taken
///     and ignored: the fake server has one tmux.
/// </summary>
public sealed class TmuxEmulator(EmulatorContext context) : IEmulator
{
    public const string Name = "tmux";

    private readonly ILogger _logger = context.Logs.CreateLogger<TmuxEmulator>();

    public async Task<int> RunAsync()
    {
        var args = context.Args;
        if (args is [TmuxSessionHost.Switch, var folder, var name])
            return await new TmuxSessionHost(new TmuxStore(folder), name, _logger).RunAsync();

        if (FakeServers.Current() is not { } server)
        {
            _logger.LogError("tmux (emulated): not on a fake server ({Variable} is not set)", FakeServer.Variable);
            return 1;
        }

        var words = WithoutGlobalOptions(args);
        server.Record(new JsonObject { ["program"] = Name, ["kind"] = words.Count > 0 ? words[0] : "", ["args"] = Arguments.ToJson(words) });
        var store = TmuxStore.For(server);
        return words switch
        {
            ["has-session", "-t", var target] => store.Find(Target(target)) is null ? Missing(Target(target)) : 0,
            ["list-sessions" or "ls", ..] => List(store),
            ["new-session" or "new", .. var rest] => await NewAsync(server, store, rest),
            ["attach-session" or "attach", "-t", var target] => await AttachAsync(store, Target(target)),
            ["kill-session", "-t", var target] => store.Kill(Target(target)) ? 0 : Missing(Target(target)),
            ["kill-server"] => store.KillAll() >= 0 ? 0 : 1,
            ["send-keys", "-t", var target, .. var keys] => Type(store, Target(target), keys),
            ["capture-pane", "-p", "-t", var target] => Capture(store, Target(target)),
            ["detach-client", "-s", var target] => Detach(store, Target(target)),
            ["source-file", _] => 0,
            _ => Unknown(words)
        };
    }

    private static List<string> WithoutGlobalOptions(IReadOnlyList<string> args)
    {
        var words = args.ToList();
        while (words.Count > 0 && words[0].StartsWith('-'))
        {
            var takesValue = words[0] is "-S" or "-f" or "-L";
            words.RemoveRange(0, takesValue && words.Count > 1 ? 2 : 1);
        }

        return words;
    }

    /// <summary>A target as tmux reads an exact one (<c>=name</c>).</summary>
    private static string Target(string target)
    {
        return target.TrimStart('=');
    }

    private int List(TmuxStore store)
    {
        var sessions = store.List();
        if (sessions.Count == 0)
        {
            _logger.LogError("no server running on {Folder}", store.Folder);
            return 1;
        }

        foreach (var session in sessions) Console.Out.Write($"{session.Name}: 1 windows (created {session.Created})\n");
        return 0;
    }

    /// <summary><c>new-session [-d] -s name [-c folder] -- program…</c>: the program runs in the folder; attached unless -d.</summary>
    private async Task<int> NewAsync(FakeServer server, TmuxStore store, IReadOnlyList<string> rest)
    {
        var name = Arguments.ValueAfter(rest, "-s") ?? Guid.NewGuid().ToString("N")[..8];
        var folder = Arguments.ValueAfter(rest, "-c") ?? server.Home;
        var dash = rest.ToList().IndexOf("--");
        var program = dash >= 0 ? rest.Skip(dash + 1).ToList() : [];
        if (program.Count == 0 || store.Find(name) is not null)
        {
            _logger.LogError(program.Count == 0 ? "tmux (emulated): new-session needs a program after --" : $"duplicate session: {name}");
            return 1;
        }

        var environment = Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .ToDictionary(key => key, key => Environment.GetEnvironmentVariable(key), StringComparer.Ordinal);
        store.New(name, folder, new TmuxStart(program[0], program.Skip(1).ToList(), server.OnDisk(folder), environment),
            TmuxHost.Executable(server), null, null, environment);
        return rest.Contains("-d") ? 0 : await AttachAsync(store, name);
    }

    private static async Task<int> AttachAsync(TmuxStore store, string name)
    {
        if (store.Find(name) is null)
        {
            await Console.Error.WriteAsync($"can't find session: {name}\n");
            return 1;
        }

        await using var output = Console.OpenStandardOutput();
        await using var input = Console.OpenStandardInput();
        await new TmuxClient(store, name).RunAsync(output, input, CancellationToken.None);
        return 0;
    }

    /// <summary><c>send-keys</c>: each word typed, <c>Enter</c> as a line end.</summary>
    private int Type(TmuxStore store, string name, IReadOnlyList<string> keys)
    {
        if (store.Find(name) is null) return Missing(name);

        store.Type(name, string.Concat(keys.Select(key => key is "Enter" or "C-m" ? "\n" : key)));
        return 0;
    }

    private int Capture(TmuxStore store, string name)
    {
        if (store.Find(name) is null) return Missing(name);

        Console.Out.Write(store.Screen(name));
        return 0;
    }

    private int Detach(TmuxStore store, string name)
    {
        if (store.Find(name) is null) return Missing(name);

        store.Detach(name);
        return 0;
    }

    private int Missing(string name)
    {
        _logger.LogError("can't find session: {Name}", name);
        return 1;
    }

    private int Unknown(IReadOnlyList<string> words)
    {
        _logger.LogError("tmux (emulated): unknown command: {Command}", string.Join(' ', words));
        return 1;
    }
}
