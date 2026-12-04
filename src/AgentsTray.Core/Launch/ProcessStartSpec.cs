using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Launch;

/// <summary>
///     A process to start. Arguments are passed one by one (ProcessStartInfo.ArgumentList quotes them);
///     an environment value of null removes the variable.
/// </summary>
public sealed record ProcessStartSpec(
    string FileName,
    IReadOnlyList<string> Arguments,
    IReadOnlyDictionary<string, string?> Environment,
    string? WorkingDirectory)
{
    public static readonly IReadOnlyDictionary<string, string?> NoEnvironment = new Dictionary<string, string?>();

    public static ProcessStartSpec Of(string fileName, params string[] arguments)
    {
        return new ProcessStartSpec(fileName, arguments, NoEnvironment, null);
    }
}

/// <summary>
///     Start an agent in <paramref name="Folder" />, optionally resuming a session. The subscription
///     (<paramref name="AccountId" />) matters for Claude and Codex; Antigravity uses its own login.
/// </summary>
/// <param name="SignIn">
///     Run the agent's sign-in instead (Codex: <c>codex login</c>; Antigravity: <c>agy</c>, which asks
///     itself).
/// </param>
/// <param name="ConfigId">
///     The agent's launch configuration (flags, variables) the CLI looks up in the settings; null =
///     none.
/// </param>
public sealed record LaunchRequest(
    string Folder,
    string AccountId,
    string? ResumeSessionId,
    AgentKind Agent = AgentKind.Claude,
    bool SignIn = false,
    string? ConfigId = null);