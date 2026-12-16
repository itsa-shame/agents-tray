using System.Windows.Input;
using AgentsTray.Domain.Agents;

namespace AgentsTray.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The agents page's shared memory switch (docs/shared-memory/PLAN.md, decisions 4 to 6): the selected subscription
///     of this computer is connected to the common memory or not. The switch saves at once, as the master buttons do;
///     the line under it says what it does, that nothing is written while shared memory is off on this computer, and
///     for Codex that the new hooks wait for a review there.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>The selected subscription is this computer's: it has the switch.</summary>
    public bool ShowMemoryConnection => SelectedTile is { MachineId: null };

    public bool IsMemoryConnected => SelectedTile?.SharedMemory == true;

    public string MemoryConnectionHelp
    {
        get
        {
            if (_config?.SharedMemory != true) return $"{T.MemoryConnectHelp} {T.MemoryConnectOff}";

            return IsMemoryConnected && SelectedTile?.Agent == AgentKind.Codex
                ? $"{T.MemoryConnectHelp} {T.MemoryConnectCodex}"
                : T.MemoryConnectHelp;
        }
    }

    public ICommand ToggleMemoryConnectionCommand { get; }

    private async Task ToggleMemoryConnectionAsync()
    {
        if (SelectedTile is not { MachineId: null } tile) return;

        SubscriptionsError = await _actions.SetSharedMemoryAsync(tile.MachineId, tile.Id, !tile.SharedMemory);
    }

    private void RaiseMemoryConnection()
    {
        Raise(nameof(ShowMemoryConnection));
        Raise(nameof(IsMemoryConnected));
        Raise(nameof(MemoryConnectionHelp));
    }
}
