using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.History;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryHistoryFolderRepository()
    : InMemoryRepository<HistoryFolder, string>(folder => folder.Folder), IHistoryFolderRepository;
