using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.ServerSide;
using AgentsToolkit.Sandbox.Services.Tmux;
using AgentsToolkit.Sandbox.Storage.Servers;

namespace AgentsToolkit.Sandbox.Services.ServerSetup;

/// <summary>
///     The root helper on a fake server (Core's agents-toolkit-remote.sh), through a setup login's wrapper or the service
///     user's sudoers rule: <c>update &lt;token&gt;</c> (packages ensured, the build <c>current</c> names recorded, state
///     installed) and <c>clean &lt;token&gt; [sign-ins] [transcripts] [projects]</c> (sessions stopped, the server part,
///     the agents, the helper, linger and the packages it added removed; the data kinds ticked deleted; with all three the
///     account and the record go, else the record stays as <c>cleaned</c>).
/// </summary>
public sealed class HelperSteps(ServerSession session)
{
    private static readonly IReadOnlyDictionary<string, string[]> DataKinds = new Dictionary<string, string[]>
    {
        ["sign-ins"] = [".claude/.credentials.json", ".claude.json", ".codex/auth.json", ".gemini/antigravity-cli"],
        ["transcripts"] = [".claude/projects", ".claude/sessions", ".codex/sessions", ".gemini/tmp"],
        ["projects"] = ["projects"]
    };

    private static readonly string[] ServerPart = [".local/lib/agents-toolkit", ".local/bin", ".local/share/claude"];

    /// <summary>
    ///     What a call of the helper is recorded with (<c>calls.jsonl</c>): its command, and for a clean the data kinds it
    ///     names — the token is left out.
    /// </summary>
    public static JsonObject Call(IReadOnlyList<string> words)
    {
        var call = new JsonObject { ["words"] = words.Count > 0 ? words[0] : "" };
        if (words is ["clean", _, ..]) call["kinds"] = new JsonArray(words.Skip(2).Select(kind => (JsonNode?)kind).ToArray());
        return call;
    }

    /// <summary>The helper's exit code.</summary>
    public int Run(IReadOnlyList<string> words)
    {
        return words.ToArray() switch
        {
            ["update", _] => Update(),
            ["clean", _, .. var kinds] => Clean(kinds),
            _ => Usage()
        };
    }

    private int Update()
    {
        var state = session.State();
        if (state.Record is null)
        {
            session.Error("agents-toolkit: no install record of the tray here");
            return 3;
        }

        if (state.Build is not { } build)
        {
            session.Error($"agents-toolkit: no server part under {ServerPaths.Home(session.Server)}");
            return 4;
        }

        var missing = session.Scenario.MissingPackages.Except(state.Packages).ToList();
        session.Update(now => now with
        {
            Packages = [.. now.Packages, .. missing],
            Record = now.Record! with
            {
                Build = build, State = "installed", PackagesAdded = [.. now.Record.PackagesAdded, .. missing],
                UpdatedAt = InstallRecordText.Now()
            }
        });
        session.Print("agents-tray-build: " + build);
        return 0;
    }

    private int Clean(IReadOnlyList<string> kinds)
    {
        var state = session.State();
        var everything = DataKinds.Keys.All(kinds.Contains);
        var stopped = TmuxStore.For(session.Server).KillAll();
        if (stopped > 0) session.Print($"stopped {stopped} sessions of {ServerScenario.ServiceUser}");

        var home = session.Server.Home;
        foreach (var part in ServerPart.Concat(kinds.SelectMany(kind => DataKinds.GetValueOrDefault(kind, []))))
            Delete(Path.Combine(home, part.Replace('/', Path.DirectorySeparatorChar)));

        var added = state.Record?.PackagesAdded ?? [];
        var removeUser = everything && state.Record is { UserCreated: true };
        if (removeUser) Delete(home);
        session.Update(now => now with
        {
            Helper = false,
            Linger = false,
            Build = null,
            Agents = new Dictionary<string, string>(),
            Packages = now.Packages.Except(added).ToList(),
            ServiceUser = now.ServiceUser && !removeUser,
            Record = everything || now.Record is null ? null : now.Record with
            {
                Build = "", State = "cleaned", PackagesAdded = [], LingerSet = false, UpdatedAt = InstallRecordText.Now()
            }
        });
        session.Print(removeUser ? $"removed the account {ServerScenario.ServiceUser}" :
            "kept the install record: the account and the data left are this install's");
        return 0;
    }

    private int Usage()
    {
        session.Error("agents-toolkit-remote: usage: update <token> | clean <token> [sign-ins] [transcripts] [projects]");
        return 2;
    }

    private static void Delete(string path)
    {
        if (Directory.Exists(path))
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(path, true);
        }
        else if (File.Exists(path) || new FileInfo(path).LinkTarget is not null)
        {
            File.Delete(path);
        }
    }
}
