using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Components.Card.Models;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page's copy to another agent (docs/shared-memory/PLAN.md, T1, T2 and T7): the toolbar opens the form
///     under the table for the selected subscription, which picks a subscription of another agent on the same machine
///     and lists what the ticked kinds would change there before anything is written. A new subscription's form asks
///     the same preview for the subscriptions ticked as its sources.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>A subscription is selected and its machine has one of another agent to copy into.</summary>
    public bool CanTransfer => _transferKey is null && SelectedTile is { } tile && TransferTargets(tile).Count > 0;

    public bool ShowTransferForm => _transferKey is not null;

    /// <summary>The copy to another agent under the table.</summary>
    public TransferEditor Transfer { get; }

    public ICommand TransferCommand { get; }

    private static readonly TransferKind[] AllKinds = Enum.GetValues<TransferKind>();

    /// <summary>What a new subscription takes from the subscriptions ticked as its sources.</summary>
    private static readonly TransferKind[] NewFolderKinds =
        [TransferKind.Skills, TransferKind.Rules, TransferKind.Servers];

    private string? _transferKey;
    private string? _transferTarget;

    /// <summary>Opens the copy from the selected subscription; its only possible target is chosen at once.</summary>
    private void StartTransfer()
    {
        if (SelectedTile is not { } tile || TransferTargets(tile) is not { Count: > 0 } targets) return;

        StopSubscriptionEdits();
        SubscriptionsError = null;
        _transferKey = tile.Key;
        _transferTarget = null;
        Transfer.Open(T, Texts.Fill(T.TransferTitle, tile.Name),
            targets.Select(target => new SelectOption(target.Key, SourceText(target))).ToList());
        UpdateSubscriptions();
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
            // The form was closed or another target chosen meanwhile.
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

    /// <summary>
    ///     What the sources would copy into a new subscription of the agent on the machine shown, a change to a line;
    ///     null when the backend could not tell.
    /// </summary>
    private async Task<IReadOnlyList<string>?> PreviewAddSourcesAsync(AgentKind agent, IReadOnlyList<string> sources)
    {
        var machine = ShownSubscriptionsMachine;
        var answer = await _actions.TransferPreviewAsync(machine, null, agent, sources, NewFolderKinds);
        return answer.Report?.Changes
            .SelectMany(change => T.TransferLines(change, agent, id => SourceName(machine, id), sources.Count > 1))
            .ToList();
    }

    /// <summary>The subscriptions of the machine a new one can take from, as the form's check boxes.</summary>
    private IReadOnlyList<(string Id, string Text)> AddSources(string? machine)
    {
        return _tiles.Where(tile => tile.MachineId == machine).Select(tile => (tile.Id, SourceText(tile))).ToList();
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
        Raise(nameof(ShowTransferForm));
    }
}
