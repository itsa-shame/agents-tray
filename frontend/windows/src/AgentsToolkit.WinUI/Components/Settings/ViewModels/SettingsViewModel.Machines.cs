using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings' machines (docs/remote-agents/ui.md): the Machines page (<see cref="Machines" />) with the pages
///     under it (<see cref="FolderSync" />: the servers' folders; <see cref="Mutagen" />: the tool that keeps their
///     files in step), and the machine
///     select the Subscriptions and Installations pages show once a server is stored ("This computer (host)", then each
///     server by its name). A server's subscriptions and installs live there (decision 4): those pages ask the backend
///     about the machine shown; while it is not connected they say why.
/// </summary>
public sealed partial class SettingsViewModel
{
    private IReadOnlyList<Machine> _allMachines = [];
    private IReadOnlyList<SelectOption> _machineOptions = [];
    private IReadOnlyList<Machine> _servers = [];

    /// <summary>Settings › Machines.</summary>
    public MachinesViewModel Machines { get; }

    /// <summary>Settings › Machines › Folder sync.</summary>
    public FolderSyncViewModel FolderSync { get; }

    /// <summary>Settings › Machines › Mutagen.</summary>
    public MutagenViewModel Mutagen { get; }

    /// <summary>Settings › Agents › Memory: the shared memory's switch and store (docs/shared-memory/PLAN.md).</summary>
    public MemoryViewModel Memory { get; }

    /// <summary>Settings › Agents › Shared toolkit: its switch, folders and conflicts (docs/shared-toolkit/PLAN.md).</summary>
    public ToolkitViewModel Toolkit { get; }

    /// <summary>A server is stored: the Subscriptions and Installations pages show the machine select.</summary>
    public bool HasServers => _servers.Count > 0;

    /// <summary>This computer, then each server: the machine select's options (the value is the machine's id).</summary>
    public IReadOnlyList<SelectOption> MachineOptions
    {
        get => _machineOptions;
        private set => SetList(ref _machineOptions, value);
    }

    /// <summary>The machines as <c>machines.list</c> / <c>machines.changed</c> gave them, this computer first.</summary>
    public void ShowMachines(IReadOnlyList<Machine> machines)
    {
        _allMachines = machines;
        _servers = machines.Where(machine => !machine.IsLocal).ToList();
        Machines.ShowMachines(machines);
        FolderSync.ShowMachines(machines);
        Mutagen.ShowMachines(machines);
        Raise(nameof(HasServers));
        UpdateSubscriptions();
        if (IsVersionsPage) RefreshVersions(false);
        UpdateVersions();
    }

    /// <summary>The folder mappings as <c>folders.list</c> / <c>folders.changed</c> gave them.</summary>
    public void ShowFolders(IReadOnlyList<FolderState> folders)
    {
        FolderSync.ShowFolders(folders);
    }

    /// <summary>
    ///     The settings open on <paramref name="page" /> with <paramref name="machineId" /> chosen there: the Subscriptions
    ///     or Installations page shows that machine, the Machines page selects it, the Folder sync page shows its
    ///     folders.
    /// </summary>
    public void ShowPage(SettingsPageId page, string? machineId)
    {
        switch (page)
        {
            case SettingsPageId.Subscriptions:
                ChooseSubscriptionsMachine(machineId ?? MachineIds.Local);
                break;
            case SettingsPageId.Versions:
                ChooseVersionMachine(machineId ?? MachineIds.Local);
                break;
            case SettingsPageId.Machines when machineId is not null:
                Machines.Select(machineId);
                break;
            case SettingsPageId.FolderSync when machineId is not null:
                FolderSync.Select(machineId);
                break;
        }

        SelectPage(page);
    }

    /// <summary>The Folder sync page on one of a server's folders (a card's conflict mark).</summary>
    public void ShowFolder(string machineId, string localFolder)
    {
        FolderSync.ShowFolder(machineId, localFolder);
        SelectPage(SettingsPageId.FolderSync);
    }

    private IReadOnlyList<SelectOption> MachineChoices()
    {
        return _allMachines.Select(machine => new SelectOption(machine.Id,
                machine.IsLocal ? Resources.Texts.Fill(T.ThisComputerOption, machine.Name) : machine.Name))
            .ToList();
    }

    /// <summary>A server that is not connected: "build box is not connected: unreachable" and why; empty otherwise.</summary>
    private string MachineNote(string? machineId)
    {
        return machineId is not null && _servers.FirstOrDefault(server => server.Id == machineId) is { } server
            ? MachineStates.Note(server, T, TimeZoneInfo.Local)
            : "";
    }
}
