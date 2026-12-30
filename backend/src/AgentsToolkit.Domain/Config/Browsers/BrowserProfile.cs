using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Domain.Config.Browsers;

/// <summary>A browser the tray opens a subscription's profile in: the two Claude in Chrome supports.</summary>
public enum BrowserKind
{
    Chrome,
    Edge
}

/// <summary>The browsers and their stored codes.</summary>
public static class BrowserKinds
{
    public static IReadOnlyList<BrowserKind> All { get; } = Enum.GetValues<BrowserKind>();

    public static string Code(BrowserKind browser)
    {
        return browser.ToString().ToLowerInvariant();
    }

    public static BrowserKind? Parse(string? code)
    {
        var wanted = code?.Trim().ToLowerInvariant();
        return All.Where(browser => Code(browser) == wanted).Select(browser => (BrowserKind?)browser).FirstOrDefault();
    }

    public static string DisplayName(BrowserKind browser)
    {
        return browser switch
        {
            BrowserKind.Edge => "Microsoft Edge",
            _ => "Google Chrome"
        };
    }
}

/// <summary>
///     A browser profile: the browser and the profile's folder under its user data folder (<c>Default</c>,
///     <c>Profile 2</c>, …), as <c>--profile-directory</c> takes it.
/// </summary>
public sealed record BrowserProfile(BrowserKind Browser, string Folder)
{
    /// <summary>Longer folder names are not taken (the browser makes short ones).</summary>
    public const int MaxFolderLength = 100;

    /// <summary>
    ///     A profile folder's name: one path segment, no separators or control characters, not <c>.</c> or <c>..</c>; it
    ///     goes on the browser's command line and into the store.
    /// </summary>
    public static bool IsFolder(string? folder)
    {
        return !string.IsNullOrWhiteSpace(folder) && folder.Length <= MaxFolderLength && folder.Trim() == folder &&
               folder is not ("." or "..") && !folder.Any(c => char.IsControl(c) || c is '/' or '\\' or ':' or '"');
    }
}

/// <summary>
///     A subscription's browser profile, by the subscription (its machine, null = this computer, and its id): one entry
///     of <see cref="BrowserProfiles" />, which keys it by <see cref="Key" />.
/// </summary>
public sealed record SubscriptionBrowser(string AccountId, BrowserProfile Profile)
{
    public string? MachineId { get; init; }

    public string Key => SubscriptionKeys.Of(MachineId, AccountId);

    /// <summary>The entry of a key (<see cref="SubscriptionKeys" />); null when it is not one.</summary>
    public static SubscriptionBrowser? Of(string key, BrowserProfile profile)
    {
        return SubscriptionKeys.Split(key) is { } split
            ? new SubscriptionBrowser(split.AccountId, profile) { MachineId = split.MachineId }
            : null;
    }
}
