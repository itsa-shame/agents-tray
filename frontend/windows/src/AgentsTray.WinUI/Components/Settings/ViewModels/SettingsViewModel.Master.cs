using System.Windows.Input;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page's master subscription: each agent's master on the machine shown is marked in the table; the
///     toolbar makes the selected subscription the master, or syncs it with the master either way (Take from / Give to)
///     in the form under the table, which lists what the ticked items change before anything is written. A Claude token
///     has no folder: it is never the master nor synced. Claude's folder form leads to the setup-token form.
/// </summary>
public sealed partial class SettingsViewModel
{
    private SyncDirection _syncDirection;
    private string? _syncKey;
    private string? _subscriptionsError;

    /// <summary>The selected subscription can be the master and is not: it can become one or be synced with it.</summary>
    public bool CanMakeMaster => SelectedTile is { CanBeMaster: true, IsMaster: false } && _syncKey is null;

    public bool CanSync => CanMakeMaster;

    public bool ShowSyncForm => _syncKey is not null;

    /// <summary>The sync with the master under the table.</summary>
    public SyncEditor Sync { get; }

    /// <summary>Why the last master change was refused; null otherwise.</summary>
    public string? SubscriptionsError
    {
        get => _subscriptionsError;
        private set
        {
            if (Set(ref _subscriptionsError, value)) Raise(nameof(HasSubscriptionsError));
        }
    }

    public bool HasSubscriptionsError => SubscriptionsError is not null;

    public ICommand MakeMasterCommand { get; }
    public ICommand TakeFromMasterCommand { get; }
    public ICommand GiveToMasterCommand { get; }

    /// <summary>Claude's folder form: a setup-token subscription instead.</summary>
    public ICommand UseTokenCommand { get; }

    private async Task MakeMasterAsync()
    {
        if (SelectedTile is not { CanBeMaster: true, IsMaster: false } tile) return;

        SubscriptionsError = await _actions.SetMasterAsync(tile.MachineId, tile.Id);
    }

    /// <summary>Opens the sync of the selected subscription with its master and asks the backend what it would change.</summary>
    private void StartSync(SyncDirection direction)
    {
        if (SelectedTile is not { CanBeMaster: true, IsMaster: false } tile) return;

        StopSubscriptionEdits();
        SubscriptionsError = null;
        _syncKey = tile.Key;
        _syncDirection = direction;
        var master = _actions.MasterName(tile.MachineId, tile.Agent);
        var (target, source) = direction == SyncDirection.FromMaster ? (tile.Name, master) : (master, tile.Name);
        Sync.Open(T,
            direction == SyncDirection.FromMaster
                ? Texts.Fill(T.SyncTitleFrom, master, tile.Name)
                : Texts.Fill(T.SyncTitleTo, tile.Name, master),
            Texts.Fill(T.SyncHelp, target, source));
        UpdateSubscriptions();
        _ = PreviewSyncAsync(tile.Key);
    }

    private async Task PreviewSyncAsync(string key)
    {
        if (Tile(key) is not { } tile) return;

        Sync.Busy = true;
        try
        {
            var answer = await _actions.SyncPreviewAsync(tile.MachineId, tile.Id, _syncDirection, null);
            // The form was closed or another sync opened meanwhile.
            if (_syncKey != key) return;

            if (answer.Report is { } preview)
                Sync.Show(preview);
            else
                Sync.Fail(answer.Error ?? T.ActionError);
        }
        finally
        {
            Sync.Busy = false;
        }
    }

    private async Task ConfirmSyncAsync()
    {
        if (_syncKey is not { } key || Tile(key) is not { } tile || !Sync.CanApply) return;

        Sync.Busy = true;
        try
        {
            var answer = await _actions.SyncAsync(tile.MachineId, tile.Id, _syncDirection, Sync.Chosen);
            if (_syncKey != key) return;

            if (answer.Report is { } done)
                Sync.Finish(done);
            else
                Sync.Fail(answer.Error ?? T.ActionError);
        }
        finally
        {
            Sync.Busy = false;
        }
    }

    private void CancelSync()
    {
        if (_syncKey is null) return;

        _syncKey = null;
        UpdateSubscriptions();
    }

    /// <summary>From Claude's folder form to its setup-token form.</summary>
    private void UseToken()
    {
        if (!ShowFolderAddForm || AddFolder.Agent != AgentKind.Claude) return;

        StartAdd();
    }

    private void RaiseMaster()
    {
        Raise(nameof(CanMakeMaster));
        Raise(nameof(CanSync));
        Raise(nameof(ShowSyncForm));
    }
}
