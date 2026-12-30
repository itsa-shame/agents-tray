using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Models;

namespace AgentsToolkit.WinUI.Components.Settings.Helpers;

/// <summary>What Settings › Agents › Subscriptions decides from the scan and the tiles.</summary>
public static class SubscriptionRules
{
    /// <summary>
    ///     The agent's own login on <paramref name="machine" /> (null: this computer): Claude always; the main Codex or
    ///     Antigravity subscription (not the others, which have folders of their own). This computer: its scan, or the main
    ///     subscription's tile. A server: its part of the scan only, since a server's accounts carry every agent's main
    ///     subscription, signed in or not ("+" then signs it in instead of adding another subscription).
    /// </summary>
    public static bool IsSignedIn(AgentKind agent, string? machine, IReadOnlyList<AgentKind> signedInHere,
        SessionsSnapshot? scan, IReadOnlyList<AccountRow> tiles)
    {
        if (agent == AgentKind.Claude) return true;
        if (machine is not null) return scan?.SignedInOn(machine).Contains(agent) ?? false;

        return signedInHere.Contains(agent) ||
               tiles.Any(tile => tile.Agent == agent && tile.MachineId is null && tile.Id == AgentKinds.LoginId(agent));
    }
}
