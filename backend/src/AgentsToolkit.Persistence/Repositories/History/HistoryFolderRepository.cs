using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.History;

namespace AgentsToolkit.Persistence.Repositories.History;

/// <summary>history_folders, by folder, in order.</summary>
internal sealed class HistoryFolderRepository(AppDbContext context)
    : OrderedEntityRepository<HistoryFolder, string, HistoryFolderEntity>(context), IHistoryFolderRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(HistoryFolder item)
    {
        return item.Folder;
    }

    protected override HistoryFolder? ToItem(HistoryFolderEntity entity)
    {
        return entity.ToHistoryFolder();
    }

    protected override HistoryFolderEntity ToEntity(HistoryFolder item)
    {
        return HistoryFolderEntity.From(item);
    }
}
