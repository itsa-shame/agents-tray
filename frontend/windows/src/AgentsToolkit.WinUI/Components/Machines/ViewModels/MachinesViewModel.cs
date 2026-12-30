using System.Windows.Input;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Machines.ViewModels;

/// <summary>
///     Settings › Machines (docs/remote-agents/ui.md), like an IDE's table settings: the machines table (this computer
///     first, each server with its address and state; "+ − ✎" add, remove and rename a server), then the selected
///     server's details — its connection with the problem worded and when it is tried again, address, key and build,
///     Update (in its sheet, which shows the run's steps; docs/settings-sheets/PLAN.md) and Clean…, and links to its
///     subscriptions, agents' CLIs and folders on their pages. Machines come from the backend's notifications through
///     the shell.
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

    /// <summary>The server's part of the shared memory, in a line.</summary>
    public string MemoryText => MachineStates.MemoryText(Selected, T);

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

    /// <summary>Update…: a server that can be updated, or whose update ran in this opening (its sheet shows the run).</summary>
    public bool CanOpenUpdate => CanUpdate || (IsServerSelected && ShowsUpdate);

    public string SubscriptionsLink => Texts.Fill(T.MachineSubscriptionsLink, Selected.Name);

    public string InstallsLink => Texts.Fill(T.MachineInstallsLink, Selected.Name);

    public string FoldersLink => Texts.Fill(T.MachineFoldersLink, Selected.Name);

    /// <summary>An update of the selected server, its steps in the update's sheet.</summary>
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
    /// <summary>Update…: the update's sheet.</summary>
    public ICommand UpdateCommand { get; }

    /// <summary>The sheet's Update: this tray's build on the server.</summary>
    public ICommand RunUpdateCommand { get; }
    public ICommand CleanCommand { get; }
    public ICommand SubscriptionsCommand { get; }
    public ICommand InstallsCommand { get; }
    public ICommand FoldersCommand { get; }

    private readonly IMachinesActions _actions;
    private readonly Action<SheetViewModel> _openSheet;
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

    /// <param name="showPage">
    ///     Opens another settings page with a machine chosen on it (Subscriptions, Installations, Folder sync).
    /// </param>
    /// <param name="openSheet">Opens a sheet over the settings window.</param>
    public MachinesViewModel(IMachinesActions actions, Texts texts, Action<SettingsPageId, string?> showPage,
        Action<SheetViewModel> openSheet)
    {
        _actions = actions;
        _openSheet = openSheet;
        _texts = texts;
        _showPage = showPage;
        UpdateRun = new RunViewModel(texts);
        _select = new RelayCommand<string>(Select);
        _rename = new RelayCommand<string>(StartRename);
        _renameEditor = new RenameEditor(() => _ = SaveRenameAsync(), CancelRename);
        AddCommand = new RelayCommand(actions.OpenAddMachine);
        RemoveCommand = new RelayCommand(() =>
        {
            if (CanRemove) _ = actions.RemoveAsync(Selected);
        });
        RenameCommand = new RelayCommand(() => StartRename(Selected.Id));
        UpdateCommand = new RelayCommand(() =>
        {
            if (CanOpenUpdate) _openSheet(new UpdateSheetViewModel(this, T));
        });
        RunUpdateCommand = new RelayCommand(() => _ = UpdateAsync());
        CleanCommand = new RelayCommand(() =>
        {
            if (CanClean) actions.OpenClean(Selected);
        });
        SubscriptionsCommand = new RelayCommand(() => _showPage(SettingsPageId.Subscriptions, Selected.Id));
        InstallsCommand = new RelayCommand(() => _showPage(SettingsPageId.Versions, Selected.Id));
        FoldersCommand = new RelayCommand(() => _showPage(SettingsPageId.FolderSync, Selected.Id));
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
        Raise(nameof(Selected));
        Raise(nameof(IsServerSelected));
        Raise(nameof(IsLocalSelected));
        Raise(nameof(ConnectionText));
        Raise(nameof(ProblemText));
        Raise(nameof(HasProblem));
        Raise(nameof(AddressText));
        Raise(nameof(KeyText));
        Raise(nameof(BuildText));
        Raise(nameof(MemoryText));
        Raise(nameof(UpdateHelp));
        Raise(nameof(HasUpdateHelp));
        Raise(nameof(SubscriptionsLink));
        Raise(nameof(InstallsLink));
        Raise(nameof(FoldersLink));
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
        Raise(nameof(CanOpenUpdate));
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

    /// <summary>Update: this tray's build on the server with the key; its steps in the update's sheet.</summary>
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
