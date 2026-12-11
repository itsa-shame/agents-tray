using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Sessions;
using AgentsTray.Sandbox.Services.Tmux;
using AgentsTray.Sandbox.Services.Tmux.Models;
using AgentsTray.Sandbox.Storage.Servers;
using AgentsTray.Sandbox.Storage.Servers.Models;

namespace AgentsTray.Sandbox.Services.ServerBackend;

/// <summary>
///     A played server backend's sessions: the agents running in the tmux stand-in's sessions (each a launch's, with the
///     agent's own session id and state where Claude's session file gives them), the subscriptions' usage the scenario
///     names, the agents setup installed; a stop ends the session's tmux session, as the server's runner and tmux do.
/// </summary>
public sealed class PlayedSessions(FakeServer server, ServerScenario scenario, ServerState state)
{
    public SessionsSnapshot Scan(SessionsQuery query)
    {
        var now = DateTimeOffset.UtcNow;
        var installed = state.Agents.Keys.Select(Kind).OfType<AgentKind>().Distinct().ToList();
        return new SessionsSnapshot(Sessions().ToList(), null, Usage(now), null, [], [], query.Detailed, now)
        {
            Installed = installed,
            SignedIn = installed
        };
    }

    public SessionStopOutcome Stop(SessionStop stop)
    {
        var store = TmuxStore.For(server);
        var session = store.List().FirstOrDefault(found => found.ProgramPid == stop.Pid);
        return session is not null && store.Kill(session.Name)
            ? new SessionStopOutcome.Stopped(1, 1)
            : new SessionStopOutcome.NotRunning();
    }

    private IEnumerable<ActiveSession> Sessions()
    {
        foreach (var session in TmuxStore.For(server).List().Where(found => found.ProgramPid > 0 && TmuxStore.Alive(found.ProgramPid)))
        {
            var claude = ClaudeFile(session.ProgramPid);
            var status = claude?["status"]?.GetValue<string>() switch
            {
                "busy" => SessionStatus.Busy,
                "idle" => SessionStatus.Idle,
                _ => SessionStatus.Idle
            };
            yield return new ActiveSession(session.ProgramPid, claude?["sessionId"]?.GetValue<string>() ?? session.Name, "",
                status, session.Folder, session.Account ?? "main", null, null, null, null,
                DateTimeOffset.Parse(session.Created, CultureInfo.InvariantCulture), null)
            {
                Agent = Kind(session.Agent) ?? AgentKind.Claude,
                Launch = session.Name
            };
        }
    }

    /// <summary>The scenario's usage: <c>{"&lt;subscription&gt;": {"fiveHour": 42, "weekly": 17, "plan": "max"}}</c>.</summary>
    private Dictionary<string, AccountUsage> Usage(DateTimeOffset now)
    {
        var usage = new Dictionary<string, AccountUsage>(StringComparer.Ordinal);
        if (scenario.Usage is null) return usage;

        foreach (var (id, value) in scenario.Usage)
        {
            if (value is not JsonObject limits) continue;

            usage[id] = AccountUsage.Of(id, Window(limits, "fiveHour", now.AddHours(3)), Window(limits, "weekly", now.AddDays(4)), now)
                with { Plan = limits["plan"]?.GetValue<string>() };
        }

        return usage;
    }

    private static WindowState? Window(JsonObject limits, string name, DateTimeOffset resets)
    {
        return limits[name] is JsonValue percent ? new WindowState(percent.GetValue<double>(), resets, false) : null;
    }

    private JsonObject? ClaudeFile(int pid)
    {
        var file = Path.Combine(server.Home, ".claude", "sessions", pid.ToString(CultureInfo.InvariantCulture) + ".json");
        try
        {
            return File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file)) as JsonObject : null;
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            return null;
        }
    }

    private static AgentKind? Kind(string? code)
    {
        return code == "agy" ? AgentKind.Antigravity : AgentKinds.Parse(code);
    }
}
