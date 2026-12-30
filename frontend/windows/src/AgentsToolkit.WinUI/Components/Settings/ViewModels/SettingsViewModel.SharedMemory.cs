using AgentsToolkit.Domain.Agents;
using AgentsToolkit.WinUI.Components.Card.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     A subscription's switch of the common memory (docs/shared-memory/PLAN.md, decisions 4 to 6), in its sheet for one
///     of this computer: connected or not, saved by the sheet's Save. The line under it says what it does, that nothing
///     is written while shared memory is off on this computer, and for Codex that the new hooks wait for a review there.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>The switch's help for the subscription, with the switch as ticked in its sheet.</summary>
    private string MemoryConnectionHelp(AccountRow tile, bool connected)
    {
        if (_config?.SharedMemory != true) return $"{T.MemoryConnectHelp} {T.MemoryConnectOff}";

        return connected && tile.Agent == AgentKind.Codex
            ? $"{T.MemoryConnectHelp} {T.MemoryConnectCodex}"
            : T.MemoryConnectHelp;
    }
}
