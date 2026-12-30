using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Persistence.Entities.Machines;
using AgentsToolkit.Persistence.Entities.Settings;

namespace AgentsToolkit.Persistence.Repositories.Settings;

/// <summary>browser_profiles, by subscription key (machine and id).</summary>
internal sealed class BrowserProfileRepository(AppDbContext context)
    : EntityRepository<SubscriptionBrowser, string, BrowserProfileEntity>(context), IBrowserProfileRepository
{
    protected override object[] KeyValues(string key)
    {
        var split = SubscriptionKeys.Split(key) ?? throw new ArgumentException($"Not a subscription key: {key}", nameof(key));
        return [MachineColumn.Of(split.MachineId), split.AccountId];
    }

    protected override string KeyOf(SubscriptionBrowser item)
    {
        return item.Key;
    }

    protected override SubscriptionBrowser? ToItem(BrowserProfileEntity entity)
    {
        return entity.ToSubscriptionBrowser();
    }

    protected override BrowserProfileEntity ToEntity(SubscriptionBrowser item)
    {
        return BrowserProfileEntity.From(item);
    }
}
