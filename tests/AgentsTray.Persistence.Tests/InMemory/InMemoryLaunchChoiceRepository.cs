using AgentsTray.Domain.Launch;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchChoiceRepository()
    : InMemoryRepository<LaunchConfigChoice, LaunchConfigChoiceKey>(choice => choice.Key), ILaunchChoiceRepository;
