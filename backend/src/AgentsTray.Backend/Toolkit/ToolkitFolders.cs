using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Memory.Connection;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Subscriptions.Folders;
using AgentsTray.Core.Services.Toolkit.Files;
using AgentsTray.Core.Services.Toolkit.Local;
using AgentsTray.Core.Services.Toolkit.Models;

namespace AgentsTray.Backend.Toolkit;

/// <summary>
///     This computer's subscriptions' folders as the toolkit takes them: each read and written through its agent's
///     stores, named <c>local/&lt;subscription&gt;</c> in the ledger. A folder that is not there (an agent never used)
///     is left out, as the shared memory leaves it; the shared memory's own MCP server is never one of its entries.
/// </summary>
internal sealed class ToolkitFolders(AppState state, IAgentsService agents, HostOs os)
{
    public const string Machine = "local";

    public static string IdOf(string accountId)
    {
        return $"{Machine}/{accountId}";
    }

    /// <summary>The connected subscriptions' folders, and <paramref name="joining" />'s when it is to join.</summary>
    public IReadOnlyList<LocalToolkitFolder> Connected(string? joining = null)
    {
        var folders = new List<LocalToolkitFolder>();
        foreach (var agent in agents.All)
        foreach (var folder in SubscriptionFolders.For(state.Accounts, agent.Kind, agent.Subscriptions.MainFolder,
                     state.Paths))
        {
            if (state.Accounts.Find(folder.AccountId) is not { } account ||
                !(account.SharedToolkit || account.Id == joining) || !Directory.Exists(folder.Path))
                continue;

            var id = IdOf(account.Id);
            folders.Add(new LocalToolkitFolder(id, folder.Path, agent.Portable, os, IsReserved,
                label => ToolkitBackups.FolderOf(state.Paths.SyncBackupsDir, label, id)));
        }

        return folders;
    }

    /// <summary>What a watch of the folders follows.</summary>
    public static IReadOnlyList<string> Watched(IReadOnlyList<LocalToolkitFolder> folders)
    {
        return folders.SelectMany(folder => folder.Watched()).Distinct(StringComparer.Ordinal).ToList();
    }

    private static bool IsReserved(PortableItem item)
    {
        return item is PortableServer { Name: MemoryLink.ServerName };
    }
}
