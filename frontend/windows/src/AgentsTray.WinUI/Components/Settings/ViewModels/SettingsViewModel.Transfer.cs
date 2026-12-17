using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page's copy to another agent (docs/shared-memory/PLAN.md, T1, T2 and T7): the toolbar opens its sheet
///     for the selected subscription (docs/settings-sheets/PLAN.md), which picks a subscription of another agent on the
///     same machine and lists what the ticked kinds would change there before anything is written.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>A subscription is selected and its machine has one of another agent to copy into.</summary>
    public bool CanTransfer => _transferKey is null && SelectedTile is { } tile && TransferTargets(tile).Count > 0;

    /// <summary>The copy to another agent, worked in its sheet.</summary>
    public TransferEditor Transfer { get; }

    public ICommand TransferCommand { get; }

    private static readonly IReadOnlyList<TransferKind> AllKinds = TransferEditor.Offered;

    private string? _transferKey;
    private string? _transferTarget;

    /// <summary>Opens the copy from the selected subscription in its sheet; its only possible target is chosen at once.</summary>
    private void StartTransfer()
    {
        if (SelectedTile is not { } tile || TransferTargets(tile) is not { Count: > 0 } targets) return;

        CloseSheet();
        StopSubscriptionEdits();
        SubscriptionsError = null;
        _transferKey = tile.Key;
        _transferTarget = null;
        Transfer.Open(T, Texts.Fill(T.TransferTitle, tile.Name),
            targets.Select(target => new SelectOption(target.Key, SourceText(target))).ToList());
        UpdateSubscriptions();
        OpenSheet(new TransferSheetViewModel(Transfer, T));
        if (targets.Count == 1) ChooseTransferTarget(targets[0].Key);
    }

    private void ChooseTransferTarget(string key)
    {
        if (_transferKey is not { } sourceKey || Tile(sourceKey) is not { } source || Tile(key) is not { } target) return;

        _transferTarget = key;
        // Both by name and agent: the main subscriptions of two agents are both "Main".
        var help = Texts.Fill(T.TransferHelp, SourceText(source), SourceText(target), AgentKinds.DisplayName(target.Agent));
        Transfer.Aim(key, help, kind => T.TransferKindName(kind, source.Agent, target.Agent));
        _ = PreviewTransferAsync(sourceKey, key);
    }

    private async Task PreviewTransferAsync(string sourceKey, string targetKey)
    {
        if (Tile(sourceKey) is not { } source || Tile(targetKey) is not { } target) return;

        Transfer.Busy = true;
        try
        {
            var answer = await _actions.TransferPreviewAsync(target.MachineId, target.Id, target.Agent, [source.Id],
                AllKinds);
            // The sheet was closed or another target chosen meanwhile.
            if (_transferKey != sourceKey || _transferTarget != targetKey) return;

            if (answer.Report is { } preview)
                Transfer.Show(preview, change => T.TransferLines(change, target.Agent,
                    id => SourceName(target.MachineId, id), false));
            else
                Transfer.Fail(answer.Error ?? T.ActionError);
        }
        finally
        {
            Transfer.Busy = false;
        }
    }

    private async Task ConfirmTransferAsync()
    {
        if (_transferKey is not { } sourceKey || _transferTarget is not { } targetKey || !Transfer.CanApply ||
            Tile(sourceKey) is not { } source || Tile(targetKey) is not { } target) return;

        Transfer.Busy = true;
        try
        {
            var answer = await _actions.TransferAsync(target.MachineId, target.Id, [source.Id], Transfer.Chosen);
            if (_transferKey != sourceKey || _transferTarget != targetKey) return;

            if (answer.Report is { } done)
                Transfer.Finish(done);
            else
                Transfer.Fail(answer.Error ?? T.ActionError);
        }
        finally
        {
            Transfer.Busy = false;
        }
    }

    private void CancelTransfer()
    {
        if (_transferKey is null) return;

        _transferKey = null;
        _transferTarget = null;
        UpdateSubscriptions();
    }

    /// <summary>The subscriptions of the other agents on the subscription's machine.</summary>
    private List<AccountRow> TransferTargets(AccountRow source)
    {
        return _tiles.Where(tile => tile.MachineId == source.MachineId && tile.Agent != source.Agent).ToList();
    }

    /// <summary>"Work (Codex)".</summary>
    private string SourceText(AccountRow tile)
    {
        return Texts.Fill(T.AddSourceName, tile.Name, AgentKinds.DisplayName(tile.Agent));
    }

    private string SourceName(string? machine, string id)
    {
        return _tiles.FirstOrDefault(tile => tile.MachineId == machine && tile.Id == id) is { } tile
            ? SourceText(tile)
            : id;
    }

    private void RaiseTransfer()
    {
        Raise(nameof(CanTransfer));
    }
}
