using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.WinUI.Components.Machines.Helpers;
using AgentsToolkit.WinUI.Components.Subscriptions.Models;

namespace AgentsToolkit.WinUI.Components.Subscriptions.Helpers;

/// <summary>
///     What the Add subscription window reads from <see cref="MachineFacts" /> about a machine (null: this computer):
///     whether the agent is installed and signed in there, and whether the machine can be asked now. A server counts as
///     known once it is connected and its part of the scan has come.
/// </summary>
public static class WizardMachines
{
    /// <summary>A stored server by its id; null for this computer and for one no longer stored.</summary>
    public static Machine? Server(MachineFacts facts, string? machineId)
    {
        return MachineIds.IsLocal(machineId) ? null : facts.Machines.FirstOrDefault(machine => machine.Id == machineId);
    }

    /// <summary>This computer always; a server while it is connected and the scan holds its part.</summary>
    public static bool IsReady(MachineFacts facts, string? machineId)
    {
        if (MachineIds.IsLocal(machineId)) return true;

        return Server(facts, machineId) is { } server && MachineStates.IsAvailable(server) &&
               facts.Scan?.ServerOf(machineId) is not null;
    }

    /// <summary>Whether the agent is installed there; null while that is not known (no scan, a server not read yet).</summary>
    public static bool? IsInstalled(MachineFacts facts, string? machineId, AgentKind agent)
    {
        if (facts.Scan is not { } scan) return null;
        if (MachineIds.IsLocal(machineId)) return scan.Installed.Contains(agent);

        return IsReady(facts, machineId) ? scan.InstalledOn(machineId).Contains(agent) : null;
    }

    /// <summary>
    ///     The agent's own login there, as the scan read it: Claude always; the main Codex or Antigravity subscription
    ///     (its tile shows before the sign-in, so the tile does not count).
    /// </summary>
    public static bool IsSignedIn(MachineFacts facts, string? machineId, AgentKind agent)
    {
        return agent == AgentKind.Claude || (facts.Scan?.SignedInOn(machineId).Contains(agent) ?? false);
    }

    /// <summary>This computer's host name, from the machines; empty while they are not read yet.</summary>
    public static string LocalName(MachineFacts facts)
    {
        return facts.Machines.FirstOrDefault(machine => machine.IsLocal)?.Name ?? "";
    }
}
