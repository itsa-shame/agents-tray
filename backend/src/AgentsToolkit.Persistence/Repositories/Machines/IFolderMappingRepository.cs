using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Persistence.Repositories.Machines;

/// <summary>
///     The folder mappings, by machine and local folder. A mapping's machine must be in
///     <see cref="IMachineRepository" /> by the time the unit of work commits.
/// </summary>
public interface IFolderMappingRepository : IRepository<FolderMapping, FolderMappingKey>;
