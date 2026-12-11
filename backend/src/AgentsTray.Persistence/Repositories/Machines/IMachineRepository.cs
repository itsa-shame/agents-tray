using AgentsTray.Domain.Config.Machines;

namespace AgentsTray.Persistence.Repositories.Machines;

/// <summary>The servers, by id, in the order they were added. Removing one removes its folder mappings.</summary>
public interface IMachineRepository : IOrderedRepository<Machine, string>;
