using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.MachineHost.Remote;

/// <summary>
///     The other end's published state as it last came: with the welcome, then with each <c>machine.state.changed</c>
///     (a notification that came before the welcome was read is the newer of the two and stays).
/// </summary>
internal sealed class RemoteMachineState : IMachineState
{
    public MachineState Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    private readonly Lock _gate = new();
    private MachineState _current = new([], LaunchConfigs.None, AgentVersionPrefs.None);
    private bool _published;

    public event EventHandler? Changed;

    /// <summary>The state the welcome carried.</summary>
    public void Welcomed(MachineState state)
    {
        lock (_gate)
        {
            if (_published) return;

            _current = state;
        }
    }

    /// <summary>The state a notification carried.</summary>
    public void Published(MachineState state)
    {
        lock (_gate)
        {
            _current = state;
            _published = true;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
