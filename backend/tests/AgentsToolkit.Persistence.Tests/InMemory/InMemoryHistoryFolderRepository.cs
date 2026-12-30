using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.History;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryHistoryFolderRepository()
    : InMemoryRepository<HistoryFolder, string>(folder => folder.Folder), IHistoryFolderRepository;
