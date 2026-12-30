using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Backend.Machines;

/// <summary>
///     Tells when the stored servers changed (<c>machines.changed</c>): they are not on <c>state.changed</c>
///     (WireOmissions), so a client that shows them hears of a setup, a clean or a remove here.
/// </summary>
public sealed class MachinesWatch
{
    /// <summary>Raised on the thread that saved the change.</summary>
    public event EventHandler<MachinesChange>? Changed;

    private readonly Lock _gate = new();
    private readonly Func<IReadOnlyList<Machine>> _list;
    private StoredMachines _last;

    /// <param name="list">The machines as <c>machines.list</c> gives them.</param>
    public MachinesWatch(AppState state, Func<IReadOnlyList<Machine>> list)
    {
        _list = list;
        _last = state.Config.Machines;
        state.Changed += (_, _) => OnChanged(state.Config.Machines);
    }

    private void OnChanged(StoredMachines servers)
    {
        lock (_gate)
        {
            if (servers == _last) return;

            _last = servers;
        }

        Changed?.Invoke(this, new MachinesChange(_list()));
    }
}
