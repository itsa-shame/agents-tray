using Traika.Domain.Agents;
using Traika.Domain.Launch;

namespace Traika.Persistence.Repositories.Launch;

/// <summary>
///     The agents listed in the launch configurations, with each one's default. Removing an agent removes its
///     configurations and its subscriptions' choices.
/// </summary>
public interface ILaunchAgentRepository : IRepository<AgentLaunchDefault, AgentKind>;
