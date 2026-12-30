using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>
///     The subscriptions' own launch configurations, by agent and subscription. A choice's agent must be listed in
///     <see cref="ILaunchAgentRepository" /> by the time the unit of work commits.
/// </summary>
public interface ILaunchChoiceRepository : IRepository<LaunchConfigChoice, LaunchConfigChoiceKey>;
