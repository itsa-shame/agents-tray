using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>
///     The agents listed in the launch configurations, with each one's default. Removing an agent removes its
///     configurations and its subscriptions' choices.
/// </summary>
public interface ILaunchAgentRepository : IRepository<AgentLaunchDefault, AgentKind>;
