using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchConfigRepository()
    : InMemoryRepository<AgentLaunchConfig, LaunchConfigKey>(config => config.Key), ILaunchConfigRepository;
