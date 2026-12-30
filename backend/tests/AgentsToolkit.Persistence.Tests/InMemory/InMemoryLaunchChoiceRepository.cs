using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchChoiceRepository()
    : InMemoryRepository<LaunchConfigChoice, LaunchConfigChoiceKey>(choice => choice.Key), ILaunchChoiceRepository;
