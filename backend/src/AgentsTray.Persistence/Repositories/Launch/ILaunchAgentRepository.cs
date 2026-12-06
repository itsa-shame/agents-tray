using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Persistence.Repositories.Launch;

/// <summary>
///     The agents listed in the launch configurations, with each one's default. Removing an agent removes its
///     configurations and its subscriptions' choices.
/// </summary>
public interface ILaunchAgentRepository : IRepository<AgentLaunchDefault, AgentKind>;
