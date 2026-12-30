using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>The folders left out of "New agent in", by folder.</summary>
public interface IHiddenFolderRepository : IRepository<HiddenFolder, string>;
