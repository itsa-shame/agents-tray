using System.Windows.Input;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Machines;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Mvvm;
using AgentsTray.WinUI.Components.Folders.ViewModels;
using AgentsTray.WinUI.Components.Machines.Helpers;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Machines.ViewModels;

/// <summary>
///     Settings › Machines (docs/remote-agents/ui.md), like an IDE's table settings: the machines table (this computer
///     first, each server with its address and state; "+ − ✎" add, remove and rename a server), then the selected
///     server's details — its connection with the problem worded and when it is tried again, address, key and build,
///     Update (inline, its steps under it) and Clean…, links to its subscriptions and agents' CLIs on their pages — and
///     its folders (<see cref="MachinesViewModel" />.Folders). Machines and folders come from the backend's
///     notifications through the shell.
/// </summary>
public sealed partial class MachinesViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public IReadOnlyList<MachineRow> Rows
    {
        get => _rows;
        private set => SetList(ref _rows, value);
    }

    /// <summary>The machine the details show: the chosen one while it is listed, else this computer.</summary>
    public Machine Selected => _machines.FirstOrDefault(machine => machine.Id == _selectedId) ??
                               _machines.FirstOrDefault() ?? Machine.Local("");

    public bool IsServerSelected => !Selected.IsLocal;

    public bool IsLocalSelected => Selected.IsLocal;

    public bool CanRemove => IsServerSelected && !UpdateRun.IsRunning;

    public bool CanRename => IsServerSelected && _renaming is null;

    public string ConnectionText => MachineStates.StateText(Selected, T);

    public string? ProblemText => MachineStates.ProblemText(Selected, T, TimeZoneInfo.Local);

    public bool HasProblem => ProblemText is not null;

    public string AddressText => MachineStates.Address(Selected.Endpoint);

    public string KeyText => Selected.Endpoint?.IdentityFile ?? T.MachineKeyAgent;

    public string BuildText => Selected.KnownBuild ?? Selected.Connection?.Build ?? T.MachineBuildUnknown;

    /// <summary>The server part is of another build: what Update does about it; empty otherwise.</summary>
    public string UpdateHelp => MachineStates.NeedsUpdate(Selected)
        ? Texts.Fill(T.UpdateHelp, Selected.Connection?.Build ?? Selected.KnownBuild ?? "?", _actions.ThisBuild)
        : "";

    public bool HasUpdateHelp => UpdateHelp.Length > 0;

    /// <summary>Update reaches the server with the key: connected, or connected enough to see another build.</summary>
    public bool CanUpdate => IsServerSelected && !UpdateRun.IsRunning &&
                             Selected.Connection?.State is MachineConnectionState.Connected
                                 or MachineConnectionState.NeedsUpdate;

    public bool CanClean => IsServerSelected && !UpdateRun.IsRunning;

    /// <summary>A folder can be copied to the selected server now: it is connected.</summary>
    public bool CanMapFolder => IsServerSelected && Selected.Connection?.IsConnected == true;

    public string SubscriptionsLink => Texts.Fill(T.MachineSubscriptionsLink, Selected.Name);

    public string InstallsLink => Texts.Fill(T.MachineInstallsLink, Selected.Name);

    /// <summary>An update of the selected server, its steps under the details.</summary>
    public RunViewModel UpdateRun { get; }

    public string UpdateDoneText
    {
        get => _updateDoneText;
        private set
        {
            if (Set(ref _updateDoneText, value)) Raise(nameof(HasUpdateDone));
        }
    }

    public bool HasUpdateDone => UpdateDoneText.Length > 0 && ShowsUpdate;

    /// <summary>The selected server's update ran in this opening: its steps show under the details.</summary>
    public bool ShowsUpdate => UpdateRun.HasStarted && _updateMachineId == Selected.Id;

    public ICommand AddCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand UpdateCommand { get; }
    public ICommand CleanCommand { get; }
    public ICommand SubscriptionsCommand { get; }
    public ICommand InstallsCommand { get; }

    private readonly IMachinesActions _actions;
    private readonly RenameEditor _renameEditor;
    private readonly ICommand _rename;
    private readonly ICommand _select;
    private readonly Action<SettingsPageId, string?> _showPage;
    private IReadOnlyList<Machine> _machines = [];
    private string? _renaming;
    private IReadOnlyList<MachineRow> _rows = [];
    private string? _selectedId;
    private Texts _texts;
    private string? _updateMachineId;
    private string _updateDoneText = "";

    /// <param name="showPage">Opens another settings page with a machine chosen on it (Subscriptions, Installations).</param>
    public MachinesViewModel(IMachinesActions actions, IFoldersActions folders, Texts texts,
        Action<SettingsPageId, string?> showPage)
    {
        _actions = actions;
        _texts = texts;
        _showPage = showPage;
        UpdateRun = new RunViewModel(texts);
        FolderDetails = new FolderDetailsViewModel(folders, texts);
        _folders = folders;
        _select = new RelayCommand<string>(Select);
        _rename = new RelayCommand<string>(StartRename);
        _selectFolder = new RelayCommand<string>(SelectFolder);
        _renameEditor = new RenameEditor(() => _ = SaveRenameAsync(), CancelRename);
        AddCommand = new RelayCommand(actions.OpenAddMachine);
        RemoveCommand = new RelayCommand(() =>
        {
            if (CanRemove) _ = actions.RemoveAsync(Selected);
        });
        RenameCommand = new RelayCommand(() => StartRename(Selected.Id));
        UpdateCommand = new RelayCommand(() => _ = UpdateAsync());
        CleanCommand = new RelayCommand(() =>
        {
            if (CanClean) actions.OpenClean(Selected);
        });
        SubscriptionsCommand = new RelayCommand(() => _showPage(SettingsPageId.Subscriptions, Selected.Id));
        InstallsCommand = new RelayCommand(() => _showPage(SettingsPageId.Versions, Selected.Id));
        AddFolderCommand = new RelayCommand(() =>
        {
            if (IsServerSelected) _ = _folders.MapFolderAsync(Selected.Id);
        });
        actions.Progress += UpdateRun.Apply;
        UpdateRun.PropertyChanged += (_, _) =>
        {
            RaiseActions();
            Raise(nameof(ShowsUpdate));
        };
    }

    /// <summary>The machines as <c>machines.list</c> / <c>machines.changed</c> gave them, this computer first.</summary>
    public void ShowMachines(IReadOnlyList<Machine> machines)
    {
        _machines = machines;
        if (_renaming is { } id && machines.All(machine => machine.Id != id)) _renaming = null;
        Show();
    }

    /// <summary>The page shows <paramref name="machineId" /> (a tile's or a session's machine, a new server).</summary>
    public void Select(string machineId)
    {
        if (_selectedId == machineId) return;

        _selectedId = machineId;
        _selectedFolder = null;
        CancelRename();
        UpdateDoneText = "";
        Show();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        UpdateRun.ShowTexts(texts);
        Show();
    }

    /// <summary>Esc: a rename in progress stops. True when there was one.</summary>
    public bool CancelEditing()
    {
        var editing = _renaming is not null;
        CancelRename();
        return editing;
    }

    private void Show()
    {
        Rows = _machines.Select(machine => new MachineRow(machine.Id,
                machine.IsLocal ? $"{T.ThisComputer} ({machine.Name})" : machine.Name,
                machine.IsLocal ? "" : MachineStates.Address(machine.Endpoint),
                MachineStates.StateText(machine, T), LevelOf(machine), machine.Id == Selected.Id,
                machine.Id == _renaming, machine.Id == _renaming ? _renameEditor : null, T, _select, _rename))
            .ToList();
        ShowFolderRows();
        Raise(nameof(Selected));
        Raise(nameof(IsServerSelected));
        Raise(nameof(IsLocalSelected));
        Raise(nameof(ConnectionText));
        Raise(nameof(ProblemText));
        Raise(nameof(HasProblem));
        Raise(nameof(AddressText));
        Raise(nameof(KeyText));
        Raise(nameof(BuildText));
        Raise(nameof(UpdateHelp));
        Raise(nameof(HasUpdateHelp));
        Raise(nameof(SubscriptionsLink));
        Raise(nameof(InstallsLink));
        Raise(nameof(ShowsUpdate));
        Raise(nameof(HasUpdateDone));
        RaiseActions();
    }

    private void RaiseActions()
    {
        Raise(nameof(CanRemove));
        Raise(nameof(CanRename));
        Raise(nameof(CanUpdate));
        Raise(nameof(CanClean));
        Raise(nameof(CanMapFolder));
    }

    private static StateLevel LevelOf(Machine machine)
    {
        return machine.IsLocal ? StateLevel.Normal : machine.Connection?.State switch
        {
            MachineConnectionState.Connected => StateLevel.Normal,
            MachineConnectionState.Connecting => StateLevel.Busy,
            MachineConnectionState.Unreachable => StateLevel.Critical,
            _ => StateLevel.Caution
        };
    }

    private void StartRename(string id)
    {
        if (_machines.FirstOrDefault(machine => machine.Id == id) is not { IsLocal: false } machine) return;

        _selectedId = id;
        _renaming = id;
        _renameEditor.Name = machine.Name;
        _renameEditor.Error = null;
        Show();
    }

    private async Task SaveRenameAsync()
    {
        if (_renaming is not { } id) return;

        if (Machine.CheckedName(_renameEditor.Name) is null)
        {
            _renameEditor.Error = T.MachineNameInvalid;
            return;
        }

        var error = await _actions.RenameAsync(id, _renameEditor.Name);
        // Left (Esc, another row) while the backend saved it.
        if (_renaming != id) return;

        _renameEditor.Error = error;
        if (error is null) CancelRename();
    }

    private void CancelRename()
    {
        if (_renaming is null) return;

        _renaming = null;
        _renameEditor.Error = null;
        Show();
    }

    /// <summary>Update: this tray's build on the server with the key; its steps under the details.</summary>
    private async Task UpdateAsync()
    {
        if (!CanUpdate) return;

        var machine = Selected;
        var run = "update-" + Guid.NewGuid().ToString("N");
        _updateMachineId = machine.Id;
        UpdateDoneText = "";
        UpdateRun.Start(run, RunSteps.Update());
        MachineRunOutcome outcome;
        try
        {
            outcome = await _actions.UpdateAsync(run, machine.Id);
        }
        catch (Protocol.BackendException error)
        {
            outcome = MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.Failed, error.Message));
        }

        UpdateRun.End(outcome.Failure);
        if (outcome.Succeeded) UpdateDoneText = Texts.Fill(T.UpdateDone, outcome.Machine?.Name ?? machine.Name);
        Show();
    }
}
