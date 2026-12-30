using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Settings;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>hotkeys, by action.</summary>
internal sealed class HotkeyRepository(AppDbContext context)
    : EntityRepository<HotkeyBinding, HotkeyAction, HotkeyEntity>(context), IHotkeyRepository
{
    protected override object[] KeyValues(HotkeyAction key)
    {
        return [Hotkeys.Code(key)];
    }

    protected override HotkeyAction KeyOf(HotkeyBinding item)
    {
        return item.Action;
    }

    protected override HotkeyBinding? ToItem(HotkeyEntity entity)
    {
        return entity.ToHotkeyBinding();
    }

    protected override HotkeyEntity ToEntity(HotkeyBinding item)
    {
        return HotkeyEntity.From(item);
    }
}
