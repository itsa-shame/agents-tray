using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Persistence.Repositories.Machines;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryFolderMappingRepository()
    : InMemoryRepository<FolderMapping, FolderMappingKey>(mapping => mapping.Key), IFolderMappingRepository;
