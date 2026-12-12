using AgentsTray.Domain.Config.Machines;
using AgentsTray.Persistence.Entities.Machines;

namespace AgentsTray.Persistence.Repositories.Machines;

/// <summary>folder_mappings, by machine and local folder.</summary>
internal sealed class FolderMappingRepository(AppDbContext context)
    : EntityRepository<FolderMapping, FolderMappingKey, FolderMappingEntity>(context), IFolderMappingRepository
{
    protected override object[] KeyValues(FolderMappingKey key)
    {
        return [key.MachineId, key.LocalFolder];
    }

    protected override FolderMappingKey KeyOf(FolderMapping item)
    {
        return item.Key;
    }

    protected override FolderMapping? ToItem(FolderMappingEntity entity)
    {
        return entity.ToFolderMapping();
    }

    protected override FolderMappingEntity ToEntity(FolderMapping item)
    {
        return FolderMappingEntity.From(item);
    }
}
