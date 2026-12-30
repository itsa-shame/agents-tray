using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Core.Services.Toolkit.Models;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     The names the history keeps with a change (docs/toolkit-history/PLAN.md, T2): a folder's subscription, and its
///     server, as the settings name them now.
/// </summary>
internal static class ToolkitLabels
{
    /// <summary>The names of <c>local/&lt;subscription&gt;</c> or <c>&lt;server&gt;/&lt;subscription&gt;</c>; null when unknown.</summary>
    public static FolderLabel? Of(AppState state, string folderId)
    {
        var slash = folderId.IndexOf('/');
        if (slash <= 0) return null;

        var (machine, accountId) = (folderId[..slash], folderId[(slash + 1)..]);
        var local = machine == ToolkitFolders.Local;
        var account = state.Accounts.Accounts.FirstOrDefault(account =>
            account.Id == accountId && (local ? account.IsLocal : account.MachineId == machine));
        if (account is null) return null;

        return new FolderLabel(account.Name, local ? null : state.Config.Machines.Find(machine)?.Name ?? machine);
    }
}
