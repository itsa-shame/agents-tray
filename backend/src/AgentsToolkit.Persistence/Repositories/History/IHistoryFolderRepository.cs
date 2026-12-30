using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Persistence.Repositories.History;

/// <summary>The session history's pinned and hidden project folders, by folder, in pin order.</summary>
public interface IHistoryFolderRepository : IOrderedRepository<HistoryFolder, string>;
