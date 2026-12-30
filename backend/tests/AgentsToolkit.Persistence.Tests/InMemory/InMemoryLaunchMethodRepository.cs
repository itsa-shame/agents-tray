using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchMethodRepository()
    : InMemoryRepository<LaunchMethodChoice, LaunchMethodKey>(choice => choice.Key), ILaunchMethodRepository;
