using AgentsTray.Core.Platform;
using AgentsTray.Domain.Processes;

namespace AgentsTray.MachineHost.Local;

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
}
