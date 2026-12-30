using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Protocol.Models;

/// <summary>
///     A connected server's own settings as the local backend publishes them (<see cref="PublishedState.Servers" />): what
///     lives in the server's database (docs/remote-agents/PLAN.md, decision 4) and a client needs for that server's
///     subscriptions and installs: its launch configurations (each stamped with the machine) and its version choices.
///     How the server's tiles look, where they launch and which subscription is the default are the local user's choices,
///     in this computer's settings.
/// </summary>
public sealed record ServerSettings(string MachineId, LaunchConfigs LaunchConfigs, AgentVersionPrefs Versions);
