using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     What a fake server is and how it behaves (<c>server.json</c>, written by the harness and read again by every
///     stand-in call, so a test changes it while the app runs): its address and host key, whether it can be reached, its
///     setup logins, the facts its probe prints, an install found there, steps that fail, are cut or are slow, the build
///     its backend answers with, and which backend serves its relay. docs/testing/harness/remote.md describes each key.
/// </summary>
public sealed record ServerScenario
{
    public string Id { get; init; } = "s1";

    public string Address { get; init; } = "203.0.113.10";

    public int Port { get; init; } = 22;

    public ScenarioHostKey HostKey { get; init; } = ScenarioHostKey.Default;

    public ServerReach Connection { get; init; } = ServerReach.Up;

    public IReadOnlyList<ScenarioLogin> Logins { get; init; } = [];

    public ScenarioOs Os { get; init; } = new();

    /// <summary>The packages the probe names missing (setup installs them).</summary>
    public IReadOnlyList<string> MissingPackages { get; init; } = ["tmux", "git"];

    /// <summary>An install record on the server before any setup (null: none).</summary>
    public JsonObject? Existing { get; init; }

    /// <summary>An account named like the service user that no record names (setup refuses it).</summary>
    public bool ServiceUserTaken { get; init; }

    /// <summary>Per step (the product's names: probe, prepare, packages, serviceUser, linger, helper, upload, agent, record, clean): how it misbehaves.</summary>
    public IReadOnlyDictionary<string, ScenarioStep> Steps { get; init; } = new Dictionary<string, ScenarioStep>();

    /// <summary>The build the server's backend answers hello with; null: the build uploaded by setup.</summary>
    public string? Build { get; init; }

    public BackendChoice Backend { get; init; } = BackendChoice.Auto;

    /// <summary>The folder holding this build's CLI and backend, which a real server backend runs from (macOS, Linux).</summary>
    public string? ServerPart { get; init; }

    /// <summary>The git the server runs (the history exchange's receive-pack and upload-pack, the played copies).</summary>
    public string? Git { get; init; }

    /// <summary>Mutagen's sessions to this server do no cycle while set: both sides can be changed into a conflict.</summary>
    public bool HoldSync { get; init; }

    /// <summary>Mutagen fails to end a session of this server.</summary>
    public bool KeepSessions { get; init; }

    /// <summary>The agents' versions setup's installers put on the server, by command name.</summary>
    public IReadOnlyDictionary<string, string> Agents { get; init; } = new Dictionary<string, string>();

    /// <summary>A played backend's usage of the server's subscriptions (a SessionsSnapshot's <c>usage</c>, by subscription key).</summary>
    public JsonObject? Usage { get; init; }

    /// <summary>
    ///     A played backend's finished sessions (<c>sessions.history</c>): RecentSession objects as the protocol writes them
    ///     (sessionId, title, cwd: a server path, lastActivity, agent). A real backend reads its agents' own files instead.
    /// </summary>
    public JsonArray? History { get; init; }

    /// <summary>The service user's account name.</summary>
    public const string ServiceUser = "agents-toolkit";

    /// <summary>The scenario of a file; a missing or unreadable file is a server that does not exist.</summary>
    /// <exception cref="InvalidDataException">The file is not a scenario.</exception>
    public static ServerScenario Read(string file)
    {
        JsonObject json;
        try
        {
            json = JsonNode.Parse(File.ReadAllText(file)) as JsonObject ??
                   throw new InvalidDataException($"{file} is not a JSON object.");
        }
        catch (System.Text.Json.JsonException error)
        {
            throw new InvalidDataException($"{file}: {error.Message}", error);
        }

        return ScenarioJson.Scenario(json);
    }

    /// <summary>The setup login of this user; null when the server has no such login.</summary>
    public ScenarioLogin? LoginOf(string user)
    {
        return Logins.FirstOrDefault(login => login.User == user);
    }

    public ScenarioStep StepOf(string step)
    {
        return Steps.TryGetValue(step, out var found) ? found : ScenarioStep.Plain;
    }
}
