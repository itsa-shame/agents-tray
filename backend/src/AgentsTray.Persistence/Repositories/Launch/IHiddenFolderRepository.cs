using AgentsTray.Domain.Config;

namespace AgentsTray.Persistence.Repositories.Launch;

/// <summary>The folders left out of "New agent in", by folder.</summary>
public interface IHiddenFolderRepository : IRepository<HiddenFolder, string>;
