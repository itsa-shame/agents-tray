using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This machine's published state over the state in use: read as it stands, told when it changed.</summary>
public sealed class LocalMachineState : IMachineState
{
    public MachineState Current => new(
        _state.Accounts.Accounts, _state.Config.LaunchConfigs, _state.Config.Versions);

    private readonly AppState _state;

    public LocalMachineState(AppState state)
    {
        _state = state;
        _state.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? Changed;
}
