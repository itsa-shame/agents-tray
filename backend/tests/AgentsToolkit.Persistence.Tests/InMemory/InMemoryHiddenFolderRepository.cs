using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Repositories.Launch;

namespace AgentsToolkit.Persistence.Tests.InMemory;

internal sealed class InMemoryHiddenFolderRepository()
    : InMemoryRepository<HiddenFolder, string>(folder => folder.Folder), IHiddenFolderRepository;
