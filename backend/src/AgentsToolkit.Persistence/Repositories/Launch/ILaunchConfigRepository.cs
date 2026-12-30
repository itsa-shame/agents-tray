using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>
///     The launch configurations with their flags and variables, by agent and id, in order. A configuration's agent
///     must be listed in <see cref="ILaunchAgentRepository" /> by the time the unit of work commits.
/// </summary>
public interface ILaunchConfigRepository : IOrderedRepository<AgentLaunchConfig, LaunchConfigKey>;
