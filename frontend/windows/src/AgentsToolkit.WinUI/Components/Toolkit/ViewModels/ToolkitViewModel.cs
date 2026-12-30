using System.Windows.Input;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     Settings › Agents › Shared toolkit (docs/shared-toolkit/PLAN.md): the switch, what the toolkit holds, every
///     subscription with its own check box (connected or not), and the conflicts that wait for a choice, as
///     <c>toolkit.info</c> and <c>toolkit.changed</c> tell them. Turning it on opens the first merge in a sheet; ticking a
///     subscription while it is on opens that subscription's merge; the switch and the boxes save at once.
/// </summary>
public sealed partial class ToolkitViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public bool HasInfo => _info is not null;

    public bool IsEnabled => _info?.Enabled == true;

    public bool CanToggle => HasInfo && !_busy;

    public string CountsText => _info is { } info ? ToolkitWords.Counts(T, info.Counts) : "";

    public string LastPassText => _info switch
    {
        { Busy: true } => T.ToolkitBusy,
        { LastPass: { } at } => ToolkitWords.When(at),
        _ => T.ToolkitNever
    };

    public IReadOnlyList<ToolkitSubscriptionRow> Subscriptions
    {
        get => _subscriptions;
        private set => SetList(ref _subscriptions, value);
    }

    /// <summary>The open conflicts, a line each.</summary>
    public string ConflictsText => _info is { } info
        ? string.Join(Environment.NewLine, info.Conflicts.Select(conflict => ToolkitWords.Conflict(T, conflict, _folderName)))
        : "";

    public bool HasConflicts => _info?.Conflicts.Count > 0;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public ICommand ToggleCommand { get; }

    public ICommand ResolveCommand { get; }

    private readonly IToolkitActions _actions;
    private readonly Func<string, string> _folderName;
    private readonly Action<SheetViewModel> _openSheet;
    private IReadOnlyList<AccountRow> _accounts = [];
    private bool _busy;
    private string? _error;
    private ToolkitInfo? _info;
    private IReadOnlyList<ToolkitSubscriptionRow> _subscriptions = [];
    private Texts _texts;

    public ToolkitViewModel(IToolkitActions actions, Texts texts, Action<SheetViewModel> openSheet,
        Func<string, string> folderName)
    {
        _actions = actions;
        _texts = texts;
        _openSheet = openSheet;
        _folderName = folderName;
        ToggleCommand = new RelayCommand(() => _ = ToggleAsync());
        ResolveCommand = new RelayCommand(OpenResolve);
        AllChangesCommand = new RelayCommand(() => OpenHistory(null));
        ClearHistoryCommand = new RelayCommand(OpenClear);
    }

    /// <summary>The page came up: the toolkit as the backend has it now.</summary>
    public void Refresh()
    {
        _ = ReadAsync();
    }

    /// <summary><c>toolkit.changed</c>, or an answer.</summary>
    public void Show(ToolkitInfo info)
    {
        _info = info;
        Error = info.Error;
        RaiseAll();
        ShowHistoryOf(info);
    }

    /// <summary>The subscriptions changed: every machine's, with their switches.</summary>
    public void ShowSubscriptions(IReadOnlyList<AccountRow> accounts)
    {
        _accounts = accounts;
        RaiseSubscriptions();
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        RaiseAll();
        ReloadHistory();
    }

    /// <summary>The toolkit as the backend has it now; a refusal shows under the switch.</summary>
    public async Task ReadAsync()
    {
        try
        {
            Show(await _actions.ToolkitInfoAsync());
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>On: the first merge in its sheet. Off: at once; every folder keeps what it holds.</summary>
    private async Task ToggleAsync()
    {
        if (!IsEnabled)
        {
            Open(new ToolkitMergeSheetViewModel(_actions, T, ToolkitSheetMode.Enable, _folderName));
            return;
        }

        _busy = true;
        Raise(nameof(CanToggle));
        try
        {
            Show(await _actions.DisableToolkitAsync());
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            _busy = false;
            Raise(nameof(CanToggle));
        }
    }

    private void OpenResolve()
    {
        if (_info is not { Conflicts.Count: > 0 } info) return;

        Open(new ToolkitMergeSheetViewModel(_actions, T, ToolkitSheetMode.Resolve, _folderName)
        {
            Open = info.Conflicts
        });
    }

    /// <summary>A box ticked while the toolkit is on joins its folder in a sheet; anything else saves at once.</summary>
    private void Toggle(ToolkitSubscriptionRow row)
    {
        if (!row.IsChecked && IsEnabled)
        {
            Open(new ToolkitMergeSheetViewModel(_actions, T, ToolkitSheetMode.Join, _folderName)
            {
                MachineId = row.MachineId, AccountId = row.AccountId, JoiningName = row.Text
            });
            return;
        }

        _ = SaveAsync(row);
    }

    private void Open(ToolkitMergeSheetViewModel sheet)
    {
        _openSheet(sheet);
        sheet.Start();
    }

    private void Open(ToolkitHistorySheetViewModel sheet)
    {
        _openSheet(sheet);
        sheet.Start();
    }

    private async Task SaveAsync(ToolkitSubscriptionRow row)
    {
        Error = await _actions.SetSharedToolkitAsync(row.MachineId, row.AccountId, !row.IsChecked);
    }

    private void RaiseSubscriptions()
    {
        var folders = _info?.Folders ?? [];
        Subscriptions = _accounts.Select(account =>
        {
            var id = $"{account.MachineId ?? "local"}/{account.Id}";
            var folder = folders.FirstOrDefault(info => info.Folder == id);
            var foreign = account.MachineId is { } machine && (_info?.Foreign.Contains(machine) ?? false);
            var note = folder switch
            {
                _ when foreign => T.ToolkitForeign,
                { Unread: { } why } => Texts.Fill(T.ToolkitUnread, why),
                { Failed: > 0 } => Texts.Fill(T.ToolkitFailed, folder.Failed),
                _ => null
            };
            return new ToolkitSubscriptionRow(account.MachineId, account.Id, _folderName(id), account.SharedToolkit, note,
                Toggle);
        }).ToList();
    }

    private void RaiseAll()
    {
        Raise(nameof(HasInfo));
        Raise(nameof(IsEnabled));
        Raise(nameof(CanToggle));
        Raise(nameof(CountsText));
        Raise(nameof(LastPassText));
        Raise(nameof(ConflictsText));
        Raise(nameof(HasConflicts));
        RaiseSubscriptions();
    }
}
