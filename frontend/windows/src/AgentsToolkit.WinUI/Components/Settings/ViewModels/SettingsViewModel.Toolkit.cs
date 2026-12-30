using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     Settings › Agents › Shared toolkit: the page's view model lives in <see cref="Toolkit" />; this part names the
///     toolkit's folders for it ("work (Claude)", on a server "work (Codex) · build-box").
/// </summary>
public sealed partial class SettingsViewModel
{
    private bool _toolkitMarked;

    /// <summary>
    ///     The tree's dot while the toolkit's conflicts wait: on the Toolkit page, and on Agents while that section is
    ///     closed, so the dot is not hidden with the page.
    /// </summary>
    private bool IsMarked(SettingsPageId page, bool isExpanded)
    {
        return _toolkitMarked && (page == SettingsPageId.Toolkit || (page == SettingsPageId.Agents && !isExpanded));
    }

    private void OnToolkitChanged(string? property)
    {
        if (property != nameof(ToolkitViewModel.HasConflicts) || _toolkitMarked == Toolkit.HasConflicts) return;

        _toolkitMarked = Toolkit.HasConflicts;
        UpdateNav();
    }

    /// <summary>The name of a toolkit folder ("&lt;machine&gt;/&lt;subscription&gt;"); the id itself when it is not known.</summary>
    private string ToolkitFolderName(string folderId)
    {
        if (folderId.Split('/', 2) is not [var machine, var accountId]) return folderId;
        var machineId = machine == MachineIds.Local ? null : machine;
        if (_tiles.FirstOrDefault(tile => tile.Id == accountId && tile.MachineId == machineId) is not { } tile)
            return folderId;
        var agent = AgentKinds.DisplayName(tile.Agent);
        if (machineId is null) return Texts.Fill(T.ToolkitFolderName, tile.Name, agent);
        var server = _allMachines.FirstOrDefault(known => known.Id == machineId)?.Name ?? machineId;
        return Texts.Fill(T.ToolkitFolderOnServer, tile.Name, agent, server);
    }
}
