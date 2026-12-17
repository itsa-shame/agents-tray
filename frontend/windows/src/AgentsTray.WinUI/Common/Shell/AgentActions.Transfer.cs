using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Transfer;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Components.Settings.Models;
using AgentsTray.WinUI.Components.Subscriptions.Models;
using Microsoft.Extensions.Logging;

namespace AgentsTray.WinUI.Common.Shell;

/// <summary>
///     The copy of skills, rules, MCP servers and the instructions between subscriptions of different agents
///     (docs/shared-memory/PLAN.md, T1 to T7), over the backend's <c>subscriptions.transfer*</c>. A refusal comes back
///     as its error text for the form to show.
/// </summary>
public sealed partial class AgentActions
{
    public IReadOnlyList<SubscriptionSource> SubscriptionsOn(string? machineId)
    {
        var machine = MachineIds.IsLocal(machineId) ? null : machineId;
        return State.Accounts.Accounts.Where(account => account.MachineId == machine)
            .Select(account => new SubscriptionSource(account.Id, T.AccountName(account), account.Agent))
            .ToList();
    }

    public async Task<TransferAnswer> TransferPreviewAsync(string? machineId, string? id, AgentKind agent,
        IReadOnlyList<string> sources, IReadOnlyCollection<TransferKind> kinds)
    {
        try
        {
            return new TransferAnswer(
                await backend.Subscriptions.TransferPreviewAsync(machineId ?? MachineIds.Local, id, agent, sources, kinds),
                null);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not compare with another agent's subscription");
            return new TransferAnswer(null, $"{T.ActionError}: {error.Message}");
        }
    }

    public async Task<TransferAnswer> TransferAsync(string? machineId, string id, IReadOnlyList<string> sources,
        IReadOnlyCollection<TransferKind> kinds)
    {
        try
        {
            return new TransferAnswer(
                await backend.Subscriptions.TransferAsync(machineId ?? MachineIds.Local, id, sources, kinds), null);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "accounts: could not copy from another agent's subscription");
            return new TransferAnswer(null, $"{T.ActionError}: {error.Message}");
        }
    }
}
