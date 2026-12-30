using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     A machine's published state, read without a call. A change is saved first, then published: <see cref="Changed" />
///     fires after <see cref="Current" /> is the new value.
/// </summary>
public interface IMachineState
{
    MachineState Current { get; }

    event EventHandler? Changed;
}
