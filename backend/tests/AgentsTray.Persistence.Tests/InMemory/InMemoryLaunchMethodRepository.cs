using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchMethodRepository()
    : InMemoryRepository<LaunchMethodChoice, LaunchMethodKey>(choice => choice.Key), ILaunchMethodRepository;
