using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Persistence.Entities.Machines;
using AgentsTray.Persistence.Entities.Settings;

namespace AgentsTray.Persistence.Repositories.Settings;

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
