using AgentsTray.Domain.Config.Machines;
using AgentsTray.Persistence.Repositories.Machines;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryFolderMappingRepository()
    : InMemoryRepository<FolderMapping, FolderMappingKey>(mapping => mapping.Key), IFolderMappingRepository;
