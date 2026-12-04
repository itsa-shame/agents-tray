using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchConfigRepository()
    : InMemoryRepository<AgentLaunchConfig, LaunchConfigKey>(config => config.Key), ILaunchConfigRepository;
