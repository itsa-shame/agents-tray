using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>A setup's request, read and checked before its first step.</summary>
/// <param name="Machine">The machine it stores once the check passed (its id kept when the server was stored before).</param>
/// <param name="KeyLine">The public key's line for the service user's authorized_keys.</param>
/// <param name="Agents">The agents' CLIs to install, each once.</param>
/// <param name="AgentsSudo">The service user's sudoers rule also lets it run anything as root without a password.</param>
public sealed record SetUpPlan(Machine Machine, string KeyLine, IReadOnlyList<AgentKind> Agents, bool AgentsSudo = false);
