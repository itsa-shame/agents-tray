using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Folders.Helpers;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Folders.ViewModels;

/// <summary>
///     Settings › Machines › Folder sync (docs/remote-agents/ui.md): the server whose folders show (a select of the
///     stored servers), the table of its mappings (the folder here, its state in a few words, when its files were last
///     synchronized and from which side), "+" to copy another folder there (a folder picker, then the review), "−" to
///     stop keeping the selected one in step, and the selected mapping's details
///     (<see cref="FolderDetailsViewModel" />). A card's conflict mark and the Machines page's link open the page on
///     their mapping or server. Machines and folders come from the backend's notifications through the settings.
/// </summary>
public sealed class FolderSyncViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>A server is stored: the page has something to show; without one it says where servers are added.</summary>
    public bool HasServers => _servers.Count > 0;

    public bool HasNoServers => !HasServers;

    /// <summary>The stored servers by name: the select's options (the value is the machine's id).</summary>
    public IReadOnlyList<SelectOption> MachineOptions
    {
        get => _machineOptions;
        private set => SetList(ref _machineOptions, value);
    }

    /// <summary>The server whose folders show: the chosen one while it is stored, else the first; null without servers.</summary>
    public Machine? Selected => _servers.FirstOrDefault(server => server.Id == _selectedId) ?? _servers.FirstOrDefault();

    public object SelectedMachine => Selected?.Id ?? "";

    /// <summary>The shown server is not connected: "build box is not connected: unreachable" and why; empty otherwise.</summary>
    public string MachineNote => Selected is { } server ? MachineStates.Note(server, T, _time.LocalTimeZone) : "";

    public bool HasMachineNote => MachineNote.Length > 0;

    public IReadOnlyList<FolderRow> Rows
    {
        get => _rows;
        private set
        {
            if (SetList(ref _rows, value)) Raise(nameof(HasNoFolders));
        }
    }

    public bool HasNoFolders => Rows.Count == 0;

    /// <summary>A folder can be copied to the shown server now: it is connected.</summary>
    public bool CanMapFolder => Selected?.Connection?.IsConnected == true;

    public FolderDetailsViewModel Details { get; }

    public ICommand ChooseMachineCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand MachinesCommand { get; }

    private readonly ICommand _selectFolder;
    private readonly TimeProvider _time;
    private IReadOnlyList<SelectOption> _machineOptions = [];
    private IReadOnlyList<FolderState> _mappings = [];
    private IReadOnlyList<FolderRow> _rows = [];
    private string? _selectedFolder;
    private string? _selectedId;
    private IReadOnlyList<Machine> _servers = [];
    private Texts _texts;

    /// <param name="showMachines">Opens the Machines page (where a server is added).</param>
    /// <param name="openSheet">Opens a sheet over the settings window (the selected folder's own patterns).</param>
    /// <param name="time">The clock and the zone the times show in; the system's by default.</param>
    public FolderSyncViewModel(IFoldersActions actions, Texts texts, Action showMachines,
        Action<SheetViewModel> openSheet, TimeProvider? time = null)
    {
        _texts = texts;
        _time = time ?? TimeProvider.System;
        Details = new FolderDetailsViewModel(actions, texts, openSheet);
        _selectFolder = new RelayCommand<string>(SelectFolder);
        ChooseMachineCommand = new RelayCommand<string>(Select);
        AddCommand = new RelayCommand(() =>
        {
            if (CanMapFolder && Selected is { } server) _ = actions.MapFolderAsync(server.Id);
        });
        MachinesCommand = new RelayCommand(showMachines);
    }

    /// <summary>The machines as <c>machines.list</c> / <c>machines.changed</c> gave them; the servers among them show.</summary>
    public void ShowMachines(IReadOnlyList<Machine> machines)
    {
        _servers = machines.Where(machine => !machine.IsLocal).ToList();
        Show();
    }

    /// <summary>The mappings as <c>folders.list</c> / <c>folders.changed</c> gave them.</summary>
    public void ShowFolders(IReadOnlyList<FolderState> folders)
    {
        _mappings = folders;
        ShowRows();
    }

    /// <summary>The page shows a server's folders (the Machines page's link, the select).</summary>
    public void Select(string machineId)
    {
        if (_selectedId == machineId) return;

        _selectedId = machineId;
        _selectedFolder = null;
        Show();
    }

    /// <summary>The page shows a server's mapping (a conflict mark on the card was clicked).</summary>
    public void ShowFolder(string machineId, string localFolder)
    {
        _selectedId = machineId;
        _selectedFolder = localFolder;
        Show();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        Show();
    }

    /// <summary>The page is shown again: the times ("2m ago") are counted from now.</summary>
    public void Refresh()
    {
        ShowRows();
    }

    private void SelectFolder(string localFolder)
    {
        _selectedFolder = localFolder;
        ShowRows();
    }

    private void Show()
    {
        MachineOptions = _servers.Select(server => new SelectOption(server.Id, server.Name)).ToList();
        Raise(nameof(HasServers));
        Raise(nameof(HasNoServers));
        Raise(nameof(Selected));
        Raise(nameof(SelectedMachine));
        Raise(nameof(MachineNote));
        Raise(nameof(HasMachineNote));
        Raise(nameof(CanMapFolder));
        ShowRows();
    }

    private void ShowRows()
    {
        var now = _time.GetUtcNow();
        var zone = _time.LocalTimeZone;
        var mine = Selected is { } server ? _mappings.Where(folder => folder.MachineId == server.Id).ToList() : [];
        var selected = mine.FirstOrDefault(folder => folder.LocalFolder == _selectedFolder) ?? mine.FirstOrDefault();
        Rows = mine.Select(folder =>
            {
                var status = FolderStates.Status(folder, T);
                return new FolderRow(folder.LocalFolder, folder.ServerFolder, status.Text, status.Level,
                    FolderTimes.SyncedShort(folder, T, now, zone), ReferenceEquals(folder, selected), _selectFolder);
            })
            .ToList();
        Details.Show(selected, T, now, zone);
    }
}
