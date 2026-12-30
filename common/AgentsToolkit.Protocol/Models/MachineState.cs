using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     What a machine publishes of its own database (<see cref="MachineProtocol" />): its subscriptions (never their
///     tokens), its launch configurations and its version choices. The rest of a machine's settings stays with it.
/// </summary>
public sealed record MachineState(
    IReadOnlyList<Account> Accounts,
    LaunchConfigs LaunchConfigs,
    AgentVersionPrefs Versions);
