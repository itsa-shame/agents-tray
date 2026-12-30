using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Launch;

namespace AgentsToolkit.Persistence.Repositories.Launch;

/// <summary>hidden_folders, by folder.</summary>
internal sealed class HiddenFolderRepository(AppDbContext context)
    : EntityRepository<HiddenFolder, string, HiddenFolderEntity>(context), IHiddenFolderRepository
{
    protected override object[] KeyValues(string key)
    {
        return [key];
    }

    protected override string KeyOf(HiddenFolder item)
    {
        return item.Folder;
    }

    protected override HiddenFolder? ToItem(HiddenFolderEntity entity)
    {
        return entity.ToHiddenFolder();
    }

    protected override HiddenFolderEntity ToEntity(HiddenFolder item)
    {
        return HiddenFolderEntity.From(item);
    }
}
