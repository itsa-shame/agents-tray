using AgentsTray.Domain.Config;
using AgentsTray.Persistence.Repositories.Launch;

namespace AgentsTray.Persistence.Tests.InMemory;

internal sealed class InMemoryHiddenFolderRepository()
    : InMemoryRepository<HiddenFolder, string>(folder => folder.Folder), IHiddenFolderRepository;
