using Traika.Domain.Config;
using Traika.Persistence.Repositories.Launch;

namespace Traika.Persistence.Tests.InMemory;

internal sealed class InMemoryHiddenFolderRepository()
    : InMemoryRepository<HiddenFolder, string>(folder => folder.Folder), IHiddenFolderRepository;
