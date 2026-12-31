using Traika.Domain.Launch.Methods;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchMethodRepository()
    : InMemoryRepository<LaunchMethodChoice, LaunchMethodKey>(choice => choice.Key), ILaunchMethodRepository;
