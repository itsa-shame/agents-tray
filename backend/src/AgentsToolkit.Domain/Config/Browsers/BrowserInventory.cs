using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Domain.Config.Browsers;

/// <summary>A profile of an installed browser as its <c>Local State</c> lists it.</summary>
/// <param name="Folder">The profile's folder (<c>--profile-directory</c>).</param>
/// <param name="Name">The name the browser shows for it.</param>
/// <param name="HasClaudeExtension">Claude in Chrome is installed in it (its sign-in cannot be read).</param>
public sealed record BrowserProfileInfo(string Folder, string Name, bool HasClaudeExtension);

/// <summary>A browser found on this computer and its profiles, the default one first.</summary>
public sealed record InstalledBrowser(BrowserKind Browser, IReadOnlyList<BrowserProfileInfo> Profiles)
{
    public bool Equals(InstalledBrowser? other)
    {
        return other is not null && Browser == other.Browser && Profiles.SequenceEqual(other.Profiles);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Browser, Profiles.Count);
    }
}

/// <summary>The browsers found on this computer (<c>browsers.list</c>); none when neither is installed.</summary>
public sealed record BrowserInventory(IReadOnlyList<InstalledBrowser> Browsers)
{
    public static readonly BrowserInventory None = new([]);

    public bool Equals(BrowserInventory? other)
    {
        return other is not null && Browsers.SequenceEqual(other.Browsers);
    }

    public override int GetHashCode()
    {
        return Browsers.Count;
    }
}

/// <summary>
///     A new profile made for a subscription (<c>browsers.create</c>): the profile the browser was started with, or null
///     when it could not start (<see cref="Outcome" /> says why).
/// </summary>
public sealed record NewBrowserProfile(BrowserProfile? Profile, LaunchOutcome Outcome);
