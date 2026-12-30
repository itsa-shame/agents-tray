using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>What this machine's side is wired for (<see cref="LocalMachineServices" />).</summary>
/// <param name="Os">The OS it runs on.</param>
/// <param name="CliPath">The CLI its terminals' commands, status lines and subscriptions name.</param>
public sealed record LocalMachineOptions(HostOs Os, string CliPath)
{
    /// <summary>
    ///     The variables the commands of this machine's terminals carry: a server's PATH (the tray's
    ///     <c>~/.local/bin</c> first, as its host set it); nothing on a desktop.
    /// </summary>
    public IReadOnlyDictionary<string, string?> TerminalEnvironment { get; init; } = ProcessStartSpec.NoEnvironment;

    /// <summary>
    ///     The machine reaches the shared memory's store of another computer (a server): it keeps the store's build as a
    ///     client, the link and the routes (<see cref="LocalMachineMemory" />), and its subscriptions' folders follow
    ///     that link. False on the computer that runs the store.
    /// </summary>
    public bool MemoryClient { get; init; }

    /// <summary>
    ///     What its agents may do with other agents: what some token allows on the user's computer, where each call's own
    ///     token is checked before; on a server what the computer that links it told it.
    /// </summary>
    public Func<AppConfig, AgentSessions> AgentsMay { get; init; } = static config => config.AgentTokens.Allowed;
}
