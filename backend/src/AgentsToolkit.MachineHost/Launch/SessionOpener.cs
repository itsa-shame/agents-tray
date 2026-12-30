using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     How a machine opens an agent's session (<see cref="OpenedSessions" />): a desktop in the launch method's terminal, a
///     server in the tray's tmux with no terminal attached (<see cref="TmuxSessions" />).
/// </summary>
public delegate Task<LaunchOutcome> SessionOpener(LaunchRequest request);
