using AgentsToolkit.Core.Paths;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Subscriptions.Folders;

/// <summary>
///     Deletes subscription folders. What a new folder starts with and a sync with the master are
///     <see cref="Sync.SubscriptionSync" />'s.
/// </summary>
public static class FolderSeed
{
    /// <summary>
    ///     Deletes the folder of the agent's subscription <paramref name="accountId" />; the main subscription's (the
    ///     agent's own) is never one (<see cref="ArgumentException" />).
    /// </summary>
    public static void DeleteFolderOf(AppPaths app, AgentKind agent, string accountId)
    {
        Delete(app.HomesDirOf(agent), app.FolderFor(agent, accountId));
    }

    /// <summary>
    ///     Deletes a subscription folder (login, sessions, history): only a direct child of <paramref name="parentDir" />;
    ///     a folder that is a link loses the link only. Nothing to delete is fine; a failure throws IOException.
    /// </summary>
    public static void Delete(string parentDir, string home)
    {
        var folder = new DirectoryInfo(home);
        var parent = Path.GetFullPath(parentDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(Path.GetDirectoryName(folder.FullName.TrimEnd(Path.DirectorySeparatorChar)), parent,
                StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Not a subscription folder of the app: {folder.FullName}", nameof(home));

        if (!folder.Exists) return;

        if (folder.LinkTarget is not null)
        {
            folder.Delete();
            return;
        }

        // .NET deletes links inside the tree without following them.
        folder.Delete(true);
    }
}
