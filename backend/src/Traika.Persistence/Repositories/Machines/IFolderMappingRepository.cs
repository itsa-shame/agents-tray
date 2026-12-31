using Traika.Domain.Config.Machines;

namespace Traika.Persistence.Repositories.Machines;

/// <summary>
///     The folder mappings, by machine and local folder. A mapping's machine must be in
///     <see cref="IMachineRepository" /> by the time the unit of work commits.
/// </summary>
public interface IFolderMappingRepository : IRepository<FolderMapping, FolderMappingKey>;
