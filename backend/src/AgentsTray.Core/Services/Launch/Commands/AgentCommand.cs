using AgentsTray.Core.Services.Sessions.Codex;
using AgentsTray.Domain;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Configurations;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Launch.Commands;

/// <summary>The agent process the CLI launcher starts inside the terminal.</summary>
public static class AgentCommand
{
    /// <summary>
    ///     What Antigravity reads as an SSH session, so it keeps the login in a file in its folder instead of the
    ///     one keyring entry every agy of the user shares: a loopback "client port server port" as sshd sets it.
    /// </summary>
    public const string SshVariable = AgentLaunchNames.SshVariable;

    public const string SshValue = AgentLaunchNames.SshValue;

    /// <summary>Codex's sign-in without a browser on its machine: a code to type in a browser elsewhere (a server's).</summary>
    public const string DeviceAuthFlag = "--device-auth";

    /// <summary>Antigravity's flag for its folder (~/.gemini by default); not in its help, but parsed.</summary>
    public const string GeminiDirFlag = AgentLaunchNames.GeminiDirFlag;

    /// <param name="executable">The agent's executable (a native binary, or an npm .cmd shim on Windows).</param>
    /// <param name="accountId">The subscription.</param>
    /// <param name="token">The subscription's token (Claude, non-main subscriptions only).</param>
    /// <param name="resumeSessionId">The session (Codex thread, Antigravity conversation) to resume.</param>
    /// <param name="signIn">
    ///     Sign in instead: <c>claude auth login</c>, <c>codex login</c>; Antigravity has no such command and asks on
    ///     start.
    /// </param>
    /// <param name="accountFolder">
    ///     The folder of a subscription in a folder of its own: Claude's CLAUDE_CONFIG_DIR, Codex's CODEX_HOME;
    ///     Antigravity's --gemini_dir, with the login kept in a file there (<see cref="SshVariable" />). Null = the agent's
    ///     own.
    /// </param>
    /// <param name="config">The launch configuration whose flags and variables the agent gets (none for a sign-in).</param>
    /// <param name="deviceAuth">Codex's sign-in through its remote flow (<c>--device-auth</c>: a code typed in a browser elsewhere).</param>
    public static ProcessStartSpec For(AgentKind kind, string executable, string folder, string accountId,
        string? token, string? resumeSessionId,
        bool signIn = false, string? accountFolder = null, LaunchConfig? config = null, bool deviceAuth = false)
    {
        var spec = Plain(kind, executable, folder, accountId, token, resumeSessionId, signIn, accountFolder, deviceAuth);
        return config is null || signIn ? spec : WithConfig(kind, spec, config, resumeSessionId);
    }

    /// <summary>
    ///     The configuration's flags where each agent takes them (Codex's after <c>resume</c> and before the session id, the
    ///     others' after the tray's own) and its variables under the tray's own, which win.
    /// </summary>
    private static ProcessStartSpec WithConfig(AgentKind kind, ProcessStartSpec spec, LaunchConfig config,
        string? resumeSessionId)
    {
        var flags = LaunchConfigRules.Arguments(kind, config);
        IReadOnlyList<string> arguments = (kind, resumeSessionId) switch
        {
            (AgentKind.Codex, { } id) => ["resume", .. flags, id],
            _ => [.. spec.Arguments, .. flags]
        };
        var environment =
            new Dictionary<string, string?>(LaunchConfigRules.Environment(config), StringComparer.OrdinalIgnoreCase);
        foreach (var (name, value) in spec.Environment) environment[name] = value;

        return spec with { Arguments = arguments, Environment = environment };
    }

    private static ProcessStartSpec Plain(AgentKind kind, string executable, string folder, string accountId,
        string? token, string? resumeSessionId,
        bool signIn, string? accountFolder, bool deviceAuth)
    {
        if (resumeSessionId is not null && !Ids.IsSessionId(resumeSessionId))
            throw new ArgumentException("The session id is not valid.", nameof(resumeSessionId));

        if (accountFolder is not null && !Path.IsPathFullyQualified(accountFolder))
            throw new ArgumentException($"Not a full path: {accountFolder}", nameof(accountFolder));

        if (kind == AgentKind.Claude)
            return ClaudeCommand.For(executable, folder, accountId, token, resumeSessionId, accountFolder, signIn);

        // The ids are checked above, so nothing here needs quoting even when an npm .cmd shim re-parses the line.
        string[] session = (kind, resumeSessionId) switch
        {
            (AgentKind.Codex, null) when signIn => deviceAuth ? ["login", DeviceAuthFlag] : ["login"],
            (_, null) => [],
            (AgentKind.Codex, _) => ["resume", resumeSessionId],
            _ => ["--conversation", resumeSessionId]
        };
        return (kind, accountFolder) switch
        {
            (_, null) => new ProcessStartSpec(executable, session, ProcessStartSpec.NoEnvironment, folder),
            (AgentKind.Codex, _) => new ProcessStartSpec(executable, session,
                new Dictionary<string, string?> { [CodexSessionScanner.HomeVariable] = accountFolder }, folder),
            _ => new ProcessStartSpec(executable, [$"{GeminiDirFlag}={accountFolder}", .. session],
                new Dictionary<string, string?> { [SshVariable] = SshValue }, folder)
        };
    }
}