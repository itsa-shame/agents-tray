using Traika.Domain.Config.Machines;
using Traika.Persistence.Repositories.Machines;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryMachineRepository()
    : InMemoryRepository<Machine, string>(machine => machine.Id), IMachineRepository;
