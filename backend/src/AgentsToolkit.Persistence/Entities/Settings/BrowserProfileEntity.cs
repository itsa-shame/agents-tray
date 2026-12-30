using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Entities.Settings;

/// <summary>
///     browser_profiles: the browser profile chosen for a subscription, by machine and subscription. No foreign key to
///     accounts: like a tile's look, the choice outlives its subscription.
/// </summary>
internal sealed class BrowserProfileEntity
{
    public string MachineId { get; set; } = Domain.Config.Machines.MachineIds.Local;

    public required string AccountId { get; set; }

    /// <summary><see cref="BrowserKinds.Code" />.</summary>
    public required string Browser { get; set; }

    /// <summary>The profile's folder under the browser's user data folder.</summary>
    public required string Folder { get; set; }

    /// <summary>The entry; null for a bad machine or subscription id, an unknown browser or a folder that is not a profile's.</summary>
    public SubscriptionBrowser? ToSubscriptionBrowser()
    {
        return Ids.IsAccountId(AccountId) && MachineColumn.TryRead(MachineId, out var machine) &&
               BrowserKinds.Parse(Browser) is { } browser && BrowserProfile.IsFolder(Folder)
            ? new SubscriptionBrowser(AccountId, new BrowserProfile(browser, Folder)) { MachineId = machine }
            : null;
    }

    public static BrowserProfileEntity From(SubscriptionBrowser entry)
    {
        return new BrowserProfileEntity
        {
            MachineId = MachineColumn.Of(entry.MachineId),
            AccountId = entry.AccountId,
            Browser = BrowserKinds.Code(entry.Profile.Browser),
            Folder = entry.Profile.Folder
        };
    }
}
