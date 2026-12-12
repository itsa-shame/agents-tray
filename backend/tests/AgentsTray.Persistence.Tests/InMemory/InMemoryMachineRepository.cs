using AgentsTray.Domain.Config.Machines;
using AgentsTray.Persistence.Repositories.Machines;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryMachineRepository()
    : InMemoryRepository<Machine, string>(machine => machine.Id), IMachineRepository;
