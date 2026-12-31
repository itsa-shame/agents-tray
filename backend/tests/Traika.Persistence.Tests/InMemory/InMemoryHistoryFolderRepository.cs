using Traika.Domain.Config;
using Traika.Persistence.Repositories.History;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryHistoryFolderRepository()
    : InMemoryRepository<HistoryFolder, string>(folder => folder.Folder), IHistoryFolderRepository;
