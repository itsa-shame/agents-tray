using Traika.Domain.Launch;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryLaunchChoiceRepository()
    : InMemoryRepository<LaunchConfigChoice, LaunchConfigChoiceKey>(choice => choice.Key), ILaunchChoiceRepository;
