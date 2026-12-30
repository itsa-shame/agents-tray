using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Persistence.Repositories.Machines;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryMachineRepository()
    : InMemoryRepository<Machine, string>(machine => machine.Id), IMachineRepository;
