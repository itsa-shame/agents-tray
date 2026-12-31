using Traika.Domain.Config.Machines;
using Traika.Persistence.Repositories.Machines;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryFolderMappingRepository()
    : InMemoryRepository<FolderMapping, FolderMappingKey>(mapping => mapping.Key), IFolderMappingRepository;
