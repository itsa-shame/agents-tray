using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Versions;

namespace AgentsToolkit.Core.Services.ServerSetup.Records;

/// <summary>
///     What a server part found by the probe is to this tray (docs/remote-agents/PLAN.md, decision 20): this install's
///     (current, older, newer, cut short) or not (another install's, a record that does not read).
/// </summary>
public static class ExistingInstalls
{
    /// <param name="record">The record as read; null when it does not read.</param>
    /// <param name="owner">This tray install's id.</param>
    /// <param name="build">This tray's build (<c>&lt;Version&gt;+&lt;commit&gt;</c>).</param>
    public static ExistingInstall Of(InstallRecord? record, string owner, string build)
    {
        if (record is null) return new ExistingInstall(ExistingInstallKind.Broken);

        var found = new ExistingInstall(KindOf(record, owner, build))
        {
            Build = record.Build.Length == 0 ? null : record.Build,
            UserCreated = record.UserCreated,
            PackagesAdded = record.PackagesAdded
        };
        return found;
    }

    private static ExistingInstallKind KindOf(InstallRecord record, string owner, string build)
    {
        if (record.Owner != owner) return ExistingInstallKind.Foreign;
        if (record.Build.Length == 0 || record.State == InstallRecord.Installing) return ExistingInstallKind.Incomplete;
        if (record.Build == build) return ExistingInstallKind.Current;

        return IsNewer(record.Build, build) ? ExistingInstallKind.Newer : ExistingInstallKind.Older;
    }

    /// <summary>
    ///     Whether the server's build is of a newer version than this tray's; the same version of another commit is not
    ///     (the tray puts its own build there), nor a build whose version does not read.
    /// </summary>
    private static bool IsNewer(string theirs, string ours)
    {
        return SemanticVersion.Parse(VersionOf(theirs)) is { } their && SemanticVersion.Parse(VersionOf(ours)) is { } our &&
               their.CompareTo(our) > 0;
    }

    private static string VersionOf(string build)
    {
        var plus = build.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? build : build[..plus];
    }
}
