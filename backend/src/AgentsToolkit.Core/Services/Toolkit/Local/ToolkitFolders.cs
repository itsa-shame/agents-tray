using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Core.Services.Toolkit.Local;

/// <summary>
///     A machine's subscriptions' folders as the toolkit takes them: each read and written through its agent's stores,
///     named <c>&lt;machine&gt;/&lt;subscription&gt;</c> in the ledger (<c>local/work</c> on the computer that keeps
///     the toolkit). A folder that is not there (an agent never used) is left out, as the shared memory leaves it; the
///     shared memory's own MCP server is never one of its entries, nor are the tray's own server and the skill about it,
///     which go by the subscriptions' tokens. Backups go to the machine's own sync backups.
/// </summary>
/// <param name="machine">The machine's part of the folders' ids.</param>
public sealed class ToolkitFolders(AppState state, IAgentsService agents, HostOs os, string machine = ToolkitFolders.Local)
{
    /// <summary>The machine part of the ids of the folders of the computer that keeps the toolkit.</summary>
    public const string Local = "local";

    public string IdOf(string accountId)
    {
        return $"{machine}/{accountId}";
    }

    /// <summary>The connected subscriptions' folders, and <paramref name="joining" />'s when it is to join.</summary>
    public IReadOnlyList<LocalToolkitFolder> Connected(string? joining = null)
    {
        return Folders(account => account.SharedToolkit || account.Id == joining);
    }

    /// <summary>One subscription's folder, connected or not; null when it is not there.</summary>
    public LocalToolkitFolder? Of(string accountId)
    {
        return Folders(account => account.Id == accountId).FirstOrDefault();
    }

    /// <summary>What a watch of the folders follows.</summary>
    public static IReadOnlyList<string> Watched(IReadOnlyList<LocalToolkitFolder> folders)
    {
        return folders.SelectMany(folder => folder.Watched()).Distinct(StringComparer.Ordinal).ToList();
    }

    private List<LocalToolkitFolder> Folders(Func<Domain.Accounts.Account, bool> taken)
    {
        var folders = new List<LocalToolkitFolder>();
        foreach (var agent in agents.All)
        foreach (var folder in SubscriptionFolders.For(state.Accounts, agent.Kind, agent.Subscriptions.MainFolder,
                     state.Paths))
        {
            if (state.Accounts.Find(folder.AccountId) is not { } account || !taken(account) ||
                !Directory.Exists(folder.Path))
                continue;

            var id = IdOf(account.Id);
            folders.Add(new LocalToolkitFolder(id, folder.Path, agent.Portable, os, IsReserved,
                label => ToolkitBackups.FolderOf(state.Paths.SyncBackupsDir, label, id)));
        }

        return folders;
    }

    private static bool IsReserved(PortableItem item)
    {
        return item is PortableServer { Name: MemoryLink.ServerName or ToolsServer.Name } ||
               (item is PortableSkill { Name: ToolsSkill.Name } skill && ToolsSkill.IsOwn(skill.ManifestText));
    }
}
