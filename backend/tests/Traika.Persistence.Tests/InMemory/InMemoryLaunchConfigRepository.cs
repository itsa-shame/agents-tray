using Traika.Domain.Launch;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchConfigRepository()
    : InMemoryRepository<AgentLaunchConfig, LaunchConfigKey>(config => config.Key), ILaunchConfigRepository;
